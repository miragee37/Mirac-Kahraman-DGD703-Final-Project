// [M3] Sisli gece + sis dalgası (SUNUCU yetkili, görünüş her istemcide yerel).
// Sisli gece: Gece 2 her zaman, Kalın Sis değiştiricisi, sonsuz modda %35. Gece başında "Sis bastı" telgrafı; sis ilk ~2 dk'da
// koyulaşır, gemi geçişine doğru biraz daha artar. Posta gemisi geçerken (pencere) sis düdüğü son 8 sn içinde ötmemişse
// sessizlik sayacı dolar → gemi kayalara biner (Ship.MailTick). 60 sn kala telgraf + HUD hedefi.
// Sis dalgası: sisli gecenin %55'inde denizden sis seti gelir (telgraf + alçak gürleme), ~90 sn yoğunluk tavan yapar,
// +2–3 hortlak doğar (sis çekilince dağılır). Demo (tek gece): %60'ta küçük tadımlık dalga (+1 hortlak, ~40 sn).
// [OLAY YÖNETMENİ] Dalga zamanı gelince EventDirector'a BÜYÜK talep; DebugStartWaveServer (test) yönetmeni atlar.
// API (sonraki kurulumlar): FogManager.IsFoggy, FogLevel (0..1), HornSoundedRecently, SoundHornServer() (otomatik/martı düdüğü).
using System.Collections.Generic;
using Fener.AI;
using Fener.Audio;
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    [DefaultExecutionOrder(60)] // NightManager.LateUpdate'in (Kalın Sis ×1.8) ardından sis yoğunluğunu yazar
    public class FogManager : NetworkBehaviour
    {
        public static FogManager Instance { get; private set; }

        [Header("Sisli gece")]
        [Tooltip("Sonsuz modda bir gecenin sisli olma olasılığı")] [Range(0f, 1f)] [SerializeField] float endlessFogChance = 0.35f;
        [Tooltip("Sis bu kadar sn'de tam koyulaşır")] [SerializeField] float fogRampSeconds = 120f;
        [Tooltip("Tam sisli gecede yoğunluk çarpanı (gece sisinin üstüne)")] [SerializeField] float fogDensityBoost = 2.2f;
        [Tooltip("Düdük 'yakında öttü' sayılma süresi (sn)")] [SerializeField] float hornRecentSeconds = 8f;
        [Tooltip("Geçiş penceresinde toplam bu kadar sn düdük susarsa gemi kayalara biner")] [SerializeField] float silentFailSeconds = 10f;

        [Header("Sis dalgası")]
        [Tooltip("Sisli gecede dalga anı (gecenin oranı)")] [SerializeField] float waveAt = 0.55f;
        [Tooltip("Demoda tadımlık dalga anı (gecenin oranı)")] [SerializeField] float demoWaveAt = 0.6f;
        [Tooltip("Uyarıdan sonra sis setinin gelişi (sn)")] [SerializeField] float waveRollIn = 20f;
        [Tooltip("Yoğun sis süresi (sn)")] [SerializeField] float waveHold = 90f;
        [Tooltip("Demoda yoğun sis süresi (sn)")] [SerializeField] float demoWaveHold = 40f;
        [Tooltip("Sis çekilme süresi (sn)")] [SerializeField] float waveRecede = 25f;
        [Tooltip("Dalgada yoğunluk çarpanı (ek)")] [SerializeField] float waveDensityBoost = 3.0f;
        [Tooltip("Sis dalgasında ek hortlak (min, max)")] [SerializeField] Vector2Int waveWraiths = new Vector2Int(2, 3);
        [Tooltip("[Olay yönetmeni] Dalga talebi kuyrukta en çok bu kadar bekler (sn)")] [SerializeField] float waveQueueWait = 300f;

        readonly NetworkVariable<bool> m_Foggy = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_Base = new NetworkVariable<float>(0f);   // 0..1 gece sisi
        readonly NetworkVariable<float> m_Wave = new NetworkVariable<float>(0f);   // 0..1 dalga
        readonly NetworkVariable<double> m_LastHorn = new NetworkVariable<double>(-1000.0);

        FogHornCrank m_Horn;
        // sunucu
        bool m_ForceFog, m_WaveDone, m_WaveIsTaster, m_StartTold;
        float m_WaveT = -1f, m_WaveHoldNow;
        int m_WaveWant;
        readonly List<NetworkObject> m_WaveWraiths = new List<NetworkObject>();
        readonly HashSet<ulong> m_WarnedShips = new HashSet<ulong>();
        float m_DangerToastCd;
        // istemci görünüşü
        DayNightLighting m_Lighting; float m_LightSearch; float m_ShownBase, m_ShownWave; bool m_Touched;

        // ---------------------------------------------------------------- API
        /// <summary>Bu gece sisli mi (herkeste).</summary>
        public static bool IsFoggy => Instance != null && Instance.IsSpawned && Instance.m_Foggy.Value;
        /// <summary>Sis seviyesi 0..1 (gece sisi + dalga; herkeste).</summary>
        public static float FogLevel => Instance != null && Instance.IsSpawned ? Mathf.Clamp01(Instance.m_Base.Value * 0.6f + Instance.m_Wave.Value * 0.4f) : 0f;
        /// <summary>Sis dalgası sürüyor mu (0..1 yoğunluk).</summary>
        public static float WaveLevel => Instance != null && Instance.IsSpawned ? Instance.m_Wave.Value : 0f;
        /// <summary>Düdük son ~8 sn içinde öttü mü (herkeste).</summary>
        public static bool HornSoundedRecently => Instance != null && Instance.IsSpawned && Instance.NetworkManager != null
            && Instance.NetworkManager.ServerTime.Time - Instance.m_LastHorn.Value < Instance.hornRecentSeconds;
        /// <summary>Geçiş için sis şartı sağlanıyor mu (sis yoksa ya da düdük yakında öttüyse true).</summary>
        public static bool HornOkForPass => !IsFoggy || HornSoundedRecently;
        public static float SilentFailSeconds => Instance != null ? Instance.silentFailSeconds : 10f;
        public FogHornCrank Horn => m_Horn;

        /// <summary>SUNUCU: düdüğü bir kez öttür (ses + ağız buharı herkeste) ve "yakında öttü" sayacını yenile.
        /// El düdüğü her körük vuruşunda, ileride otomatik düdük / martı düdüğü de bunu çağırır.</summary>
        public void SoundHornServer()
        {
            if (!IsServer || !IsSpawned) return;
            m_LastHorn.Value = NetworkManager.ServerTime.Time;
            if (m_Horn != null) m_Horn.BlastServer();
        }

        /// <summary>[M3 martı düdüğü] SUNUCU: yalnız "yakında öttü" sayacını yenile (ses/buhar başka düdükten, el düdüğü ötmez).</summary>
        public void MarkHornServer()
        {
            if (!IsServer || !IsSpawned) return;
            m_LastHorn.Value = NetworkManager.ServerTime.Time;
        }

        /// <summary>SUNUCU test kancası: sisi zorla aç/kapat (gece içinde).</summary>
        public void DebugForceFogServer(bool on)
        {
            if (!IsServer) return;
            m_ForceFog = on;
            m_Foggy.Value = on;
            m_Base.Value = on ? 1f : 0f;
            if (!on) m_LastHorn.Value = -1000.0;
        }

        /// <summary>SUNUCU test kancası: sis dalgasını şimdi başlat.</summary>
        public void DebugStartWaveServer(bool taster) { if (IsServer) StartWaveServer(taster); }

        // [M6] Büyük Final perde 2: sis seti adayı kaplar (gece sisi + tam dalga, düdük gerekir), dalga çekilince sis de kalkar.
        float m_FinaleFogT0 = -1f, m_FinaleFogFade;
        /// <summary>[M6] Final sisi sürüyor mu (sunucu).</summary>
        public bool FinaleFogActive => m_FinaleFogT0 >= 0f;
        /// <summary>[M6] SUNUCU: final sis perdesini başlat (telgrafı FinaleDirector atar). Zaten sisliyse yalnız dalga.</summary>
        public bool StartFinaleFogServer()
        {
            if (!IsServer || !IsSpawned || m_WaveT >= 0f) return false;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            if (!m_Foggy.Value) { m_FinaleFogT0 = nm.NightElapsed; m_FinaleFogFade = 0f; m_Foggy.Value = true; m_StartTold = true; m_WarnedShips.Clear(); }
            StartWaveServer(false);
            return true;
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; m_Horn = GetComponent<FogHornCrank>(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            RestoreFog();
        }

        public override void OnDestroy()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        void HandleNightStarted()
        {
            var nm = NightManager.Instance;
            bool fog = false;
            if (nm != null)
            {
                if (nm.NightIndex == 1) fog = true;                                   // Gece 2: sis
                else if (nm.IsEndless) fog = Random.value < endlessFogChance;         // sonsuz: rastgele
                if (nm.ActiveModifier == ModifierType.ThickFog) fog = true;           // Kalın Sis değiştiricisi
            }
            if (m_ForceFog) fog = true;
            m_Foggy.Value = fog;
            m_FinaleFogT0 = -1f; // [M6]
            m_Base.Value = 0f; m_Wave.Value = 0f;
            m_LastHorn.Value = -1000.0;
            m_WaveDone = false; m_WaveT = -1f; m_StartTold = false;
            m_WarnedShips.Clear(); m_WaveWraiths.Clear();
            if (fog) Debug.Log("[FENER] Sisli gece");
        }

        void HandleNightEnded(bool success)
        {
            m_Foggy.Value = false; m_ForceFog = false; m_FinaleFogT0 = -1f;
            m_Base.Value = 0f; m_Wave.Value = 0f; m_WaveT = -1f;
            m_WaveWraiths.Clear(); m_WarnedShips.Clear();
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float dt = Time.deltaTime;
            float el = nm.NightElapsed, dur = Mathf.Max(1f, nm.NightDuration);

            if (m_Foggy.Value)
            {
                if (!m_StartTold && el > 6f)
                {
                    m_StartTold = true;
                    Telegraph("fog.tg.start");
                    nm.BroadcastToast(Loc.Pack("fog.toast.start"), ToastKind.Warning);
                }
                // gece sisi: ilk ~2 dk'da koyulaşır, gece ilerledikçe hafifçe artar (0.85 → 1)
                float b = Mathf.SmoothStep(0f, 1f, el / Mathf.Max(1f, fogRampSeconds)) * Mathf.Lerp(0.85f, 1f, el / dur);
                if (m_ForceFog) b = 1f;
                if (m_FinaleFogT0 >= 0f && !m_ForceFog) // [M6] final sisi: 25 sn'de gelir, dalga bitince 30 sn'de kalkar
                {
                    b = Mathf.SmoothStep(0f, 1f, (el - m_FinaleFogT0) / 25f);
                    if (m_WaveT < 0f) { m_FinaleFogFade += dt / 30f; b *= 1f - Mathf.Clamp01(m_FinaleFogFade); }
                    if (m_FinaleFogFade >= 1f) { m_FinaleFogT0 = -1f; m_Foggy.Value = false; b = 0f; m_LastHorn.Value = -1000.0; }
                }
                WriteIfChanged(m_Base, b);
                ShipWarnings(nm, dt);
            }

            // sis dalgası: sisli gecede %55; demoda (tek gece) tadımlık %60
            // [OLAY YÖNETMENİ] zamanı gelince BÜYÜK (öncelikli) talep; sığmazsa kuyrukta bekler, izin gelince dalga başlar
            if (!m_WaveDone && m_WaveT < 0f)
            {
                bool taster = false, due = false;
                if (m_Foggy.Value && !m_ForceFog && el >= waveAt * dur && el < waveAt * dur + 60f) due = true;
                else if (!m_Foggy.Value && Demo.IsDemo && nm.NightIndex == 0 && el >= demoWaveAt * dur && el < demoWaveAt * dur + 60f) { due = true; taster = true; }
                if (due)
                {
                    m_WaveDone = true; // bu gece bir kez istenir
                    EventDirector.Request(EventKind.FogWave, EventSize.Big,
                        () => { var n = NightManager.Instance; if (n == null || !n.IsNight || m_WaveT >= 0f) return false; StartWaveServer(taster); return true; },
                        () => m_WaveT >= 0f, waveQueueWait, 10, () => Debug.Log("[FENER] Sis dalgası bu gece sığmadı (yönetmen)"));
                }
            }
            if (m_WaveT >= 0f) TickWave(dt);
        }

        void ShipWarnings(NightManager nm, float dt)
        {
            m_DangerToastCd -= dt;
            float warn = GameBalance.Current.mailWarnSeconds;
            foreach (var s in Ship.All)
            {
                if (s == null || !s.IsSpawned || !s.IsMail || s.State != ShipState.Sailing) continue;
                float eta = s.EtaSeconds;
                if (eta < warn && eta > 0f && m_WarnedShips.Add(s.NetworkObjectId))
                {
                    Telegraph("fog.tg.ship");
                    nm.BroadcastToast(Loc.Pack("fog.toast.ship"), ToastKind.Warning);
                }
                // pencere açıkken düdük susuyorsa yüksek sesle hatırlat
                float half = GameBalance.Current.mailWindowSeconds * 0.5f;
                if (eta < half + 2f && s.PassElapsed + half > nm.NightElapsed && !HornSoundedRecently && m_DangerToastCd <= 0f)
                {
                    m_DangerToastCd = 9f;
                    nm.BroadcastToast(Loc.Pack("fog.toast.silent"), ToastKind.Danger);
                }
            }
        }

        void StartWaveServer(bool taster)
        {
            if (m_WaveT >= 0f) return;
            m_WaveT = 0f; m_WaveIsTaster = taster; m_WaveDone = true;
            m_WaveHoldNow = taster ? demoWaveHold : waveHold;
            m_WaveWant = taster ? 1 : Random.Range(waveWraiths.x, waveWraiths.y + 1);
            m_WaveWraiths.Clear();
            var nm = NightManager.Instance;
            Telegraph(taster ? "fog.tg.waveSmall" : "fog.tg.wave");
            if (nm != null) nm.BroadcastToast(Loc.Pack("fog.toast.wave"), ToastKind.Warning);
            WaveRumbleRpc();
            Debug.Log($"[FENER] Sis dalgası geliyor ({(taster ? "tadımlık" : "tam")})");
        }

        void TickWave(float dt)
        {
            m_WaveT += dt;
            float t = m_WaveT, a = waveRollIn, h = m_WaveHoldNow, r = waveRecede;
            float peak = m_WaveIsTaster ? 0.6f : 1f;
            float w;
            if (t < a) w = Mathf.SmoothStep(0f, 1f, t / a);
            else if (t < a + h) w = 1f;
            else w = 1f - Mathf.SmoothStep(0f, 1f, (t - a - h) / r);
            WriteIfChanged(m_Wave, Mathf.Clamp01(w) * peak);

            // hortlaklar sis setinin içinden gelir (gelişin sonunda, aralıklı)
            int want = m_WaveWant;
            if (t >= a * 0.7f && m_WaveWraiths.Count < want && t < a + h)
            {
                float step = 6f;
                if (t >= a * 0.7f + m_WaveWraiths.Count * step)
                {
                    var sd = SpawnDirector.Instance;
                    var fw = sd != null ? sd.SpawnWraithServer() : null;
                    if (fw != null) m_WaveWraiths.Add(fw.NetworkObject);
                    else m_WaveWraiths.Add(null); // doğamadıysa sayaç ilerlesin
                }
            }
            if (t >= a + h + r)
            {
                m_WaveT = -1f;
                WriteIfChanged(m_Wave, 0f);
                // sis çekilince dalganın getirdiği hortlaklar dağılır
                foreach (var no in m_WaveWraiths) if (no != null && no.IsSpawned) no.Despawn(true);
                m_WaveWraiths.Clear();
                var nm = NightManager.Instance;
                if (nm != null) nm.BroadcastToast(Loc.Pack("fog.toast.waveGone"), ToastKind.Info);
                Debug.Log("[FENER] Sis dalgası çekildi");
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void WaveRumbleRpc() { AudioManager.Play2D("fog_rumble", 0.9f); }

        static void WriteIfChanged(NetworkVariable<float> v, float x)
        {
            if (Mathf.Abs(v.Value - x) > 0.015f || (x <= 0f && v.Value > 0f) || (x >= 1f && v.Value < 1f)) v.Value = x;
        }

        static void Telegraph(string key)
        {
            var sm = StationManager.Instance;
            if (sm != null && sm.IsSpawned) sm.TelegraphServer(Loc.Pack(key));
            else if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(key), ToastKind.Info);
        }

        // ---------------------------------------------------------------- görünüş (her istemci)
        void LateUpdate()
        {
            if (!IsSpawned) return;
            float k = 1f - Mathf.Exp(-1.5f * Time.deltaTime);
            m_ShownBase = Mathf.Lerp(m_ShownBase, m_Base.Value, k);
            m_ShownWave = Mathf.Lerp(m_ShownWave, m_Wave.Value, k);
            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;
            bool active = night && (m_ShownBase > 0.003f || m_ShownWave > 0.003f);
            if (!active) { if (m_Touched) RestoreFog(); return; }
            if (!FindLighting()) return;
            float t = Mathf.SmoothStep(0f, 1f, m_Lighting.NightBlend);
            float baseD = Mathf.Lerp(m_Lighting.DuskPreset.fogDensity, m_Lighting.NightPreset.fogDensity, t);
            Color baseC = Color.Lerp(m_Lighting.DuskPreset.fogColor, m_Lighting.NightPreset.fogColor, t);
            float mult = 1f + fogDensityBoost * m_ShownBase + waveDensityBoost * m_ShownWave;
            // Kalın Sis değiştiricisi sis yokken NightManager'da ×1.8; burada en az onun kadar
            if (nm.ActiveModifier == ModifierType.ThickFog) mult = Mathf.Max(mult, 1.8f);
            RenderSettings.fogDensity = baseD * mult;
            float lvl = Mathf.Clamp01(m_ShownBase * 0.6f + m_ShownWave * 0.5f);
            RenderSettings.fogColor = Color.Lerp(baseC, new Color(0.13f, 0.15f, 0.19f), lvl * 0.75f); // gece sisi: koyu mavi yerine soluk gri-mavi
            m_Touched = true;
        }

        bool FindLighting()
        {
            if (m_Lighting != null) return true;
            m_LightSearch -= Time.deltaTime;
            if (m_LightSearch > 0f) return false;
            m_LightSearch = 2f;
            m_Lighting = FindFirstObjectByType<DayNightLighting>();
            return m_Lighting != null;
        }

        void RestoreFog()
        {
            m_Touched = false;
            if (m_Lighting == null) return;
            m_Lighting.Apply();
            var nm = NightManager.Instance;
            if (nm != null && nm.IsNight && nm.ActiveModifier == ModifierType.ThickFog)
            {
                float t = Mathf.SmoothStep(0f, 1f, m_Lighting.NightBlend);
                RenderSettings.fogDensity = Mathf.Lerp(m_Lighting.DuskPreset.fogDensity, m_Lighting.NightPreset.fogDensity, t) * 1.8f;
            }
        }
    }
}
