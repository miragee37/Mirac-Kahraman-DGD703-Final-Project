// [M5 kod] GECE 4 "AY TUTULMASI / Kör Gece" (GDD §3 5 GECE ÖNERİSİ). SUNUCU yetkili; tutulma miktarı NetworkVariable (EclipseState),
// görünüş her istemcide yerel: yumuşatılmış değer %1 adımlarla Fener.Visual.EclipseVisual.SetAmount(0..1)'e (sanat) verilir; ek görseller
// IEclipseVisual uygulayarak ya da EclipseManager.VisualAmount / OnVisualAmount ile bağlanabilir.
// Eğri (25 dk'lık gecede): ilk 3 dk normal → 2 dk'da ay söner → zifiri → gecenin %70'inden itibaren 2 dk'da ay kısmen geri gelir (%45
// karanlık kalır; posta gemisi finali yarı aydınlık). Kısa (test) gecede oranlarla küçülür.
// HORTLAK İSTİLASI: karanlık ≥ %60 iken oyuncu sayısına göre EK hortlak (solo 1, 2 kişi 2, 3 kişi 2, 4 kişi 3), 20–30 sn arayla,
// oyunculardan uzakta (SpawnDirector.SpawnWraithServer: ≥32 m, güvenli bölge dışı) doğar; ay geri gelince (< %50) birer birer çekilir.
// Işık zaten güvenli bölge: fener ışını, el feneri, kamp ateşi, jeneratör lambaları (LightSource) hortlağı dondurur.
// Hangi gece: Gece 4 (NightIndex 3) her zaman; sonsuz modda %20 (fırtına/sis yoksa). Playground: F4 "Tutulma aç/kapa" (DebugToggleServer).
using System;
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[M5] Tutulma görseli (sanat): 0 = normal ay, 1 = zifiri. EclipseManager her istemcide yumuşatılmış değeri verir.</summary>
    public interface IEclipseVisual { void SetAmount(float amount01); }

    public class EclipseManager : NetworkBehaviour
    {
        public static EclipseManager Instance { get; private set; }
        /// <summary>Kör Gece'nin 0 tabanlı gece indeksi (Gece 4).</summary>
        public const int EclipseNightIndex = 3;

        [Header("Eğri (25 dk'lık gece için; kısa gecede oranla küçülür)")]
        [Tooltip("Gece başından tutulma başlangıcı (sn)")] [SerializeField] float startAt = 180f;
        [Tooltip("Ayın sönme süresi (sn)")] [SerializeField] float fadeSeconds = 120f;
        [Tooltip("Ayın kısmen geri gelmeye başladığı an (gecenin oranı)")] [Range(0f, 1f)] [SerializeField] float returnAt = 0.70f;
        [Tooltip("Geri gelişte kalan karanlık (0..1)")] [Range(0f, 1f)] [SerializeField] float returnAmount = 0.45f;
        [Tooltip("Sonsuz modda tutulmalı gece olasılığı (fırtına/sis yoksa)")] [Range(0f, 1f)] [SerializeField] float endlessChance = 0.2f;

        [Header("Hortlak istilası")]
        [Tooltip("Tam karanlıkta EK hortlak (1,2,3,4 oyuncu)")] [SerializeField] int[] extraWraiths = { 1, 2, 2, 3 };
        [Tooltip("İstila bu karanlıkta başlar")] [Range(0f, 1f)] [SerializeField] float invadeAt = 0.6f;
        [Tooltip("Ek hortlaklar bu karanlığın altında çekilir")] [Range(0f, 1f)] [SerializeField] float retreatBelow = 0.5f;
        [Tooltip("Ek hortlak doğumları arası (sn, min-max)")] [SerializeField] Vector2 spawnGap = new Vector2(20f, 30f);
        [Tooltip("Toplam hortlak tavanı (gece + istila)")] [SerializeField] int totalWraithCap = 8;

        // EclipseState: 0 = ay normal, 1 = zifiri (sunucu yazar)
        readonly NetworkVariable<float> m_Amount = new NetworkVariable<float>(0f);
        readonly NetworkVariable<bool> m_Night = new NetworkVariable<bool>(false); // bu gece tutulmalı mı

        // sunucu
        bool m_Decided, m_Forced, m_ForcedOn, m_ToldStart, m_ToldDark, m_ToldReturn;
        float m_DecideT, m_SpawnT, m_RetireT, m_DarkSeconds;
        readonly List<FogWraith> m_Extras = new List<FogWraith>();
        // istemci
        float m_Shown;
        readonly List<IEclipseVisual> m_Visuals = new List<IEclipseVisual>();
        float m_VisualSearch;

        // ---------------------------------------------------------------- API
        /// <summary>Bu gece tutulmalı mı (herkeste).</summary>
        public static bool IsEclipseNight => Instance != null && Instance.IsSpawned && Instance.m_Night.Value;
        /// <summary>Tutulma miktarı 0..1 (ağ değeri, herkeste).</summary>
        public static float Amount => Instance != null && Instance.IsSpawned ? Instance.m_Amount.Value : 0f;
        /// <summary>Yumuşatılmış görsel değer 0..1 (sanat bunu da okuyabilir).</summary>
        public static float VisualAmount => Instance != null ? Instance.m_Shown : 0f;
        /// <summary>Her istemcide: görsel değer değişti (sanat dinleyebilir).</summary>
        public static event Action<float> OnVisualAmount;
        /// <summary>SUNUCU: bu gece zifiri karanlıkta (≥ %90) geçen sn (rapor).</summary>
        public float DarkSecondsServer => m_DarkSeconds;
        public int ExtraWraithCount { get { m_Extras.RemoveAll(w => w == null || !w.IsSpawned); return m_Extras.Count; } }

        /// <summary>SUNUCU (Playground/test): tutulmayı zorla aç/kapat. Açıkken eğri yerine hızlıca zifiri olur.</summary>
        public void DebugToggleServer()
        {
            if (!IsServer) return;
            bool on = !(m_Forced ? m_ForcedOn : m_Night.Value && m_Amount.Value > 0.3f);
            DebugSetServer(on);
        }

        public void DebugSetServer(bool on)
        {
            if (!IsServer) return;
            m_Forced = true; m_ForcedOn = on; m_Decided = true;
            m_Night.Value = on || m_Night.Value;
            if (on) { m_ToldStart = true; Telegraph("ecl.tg.dark"); Toast("ecl.toast.dark", ToastKind.Warning); m_ToldDark = true; }
            else Toast("ecl.toast.return", ToastKind.Info);
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
                NightManager.OnRunResetServer += HandleReset;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnRunResetServer -= HandleReset;
            ApplyVisual(0f);
            ApplyAudio(0f);
        }

        public override void OnDestroy()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnRunResetServer -= HandleReset;
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        void HandleNightStarted()
        {
            HandleReset();
            m_DecideT = 1f; // fırtına/sis kararı aynı olayda verilir (sıra belirsiz) → 1 sn sonra karar
        }

        void HandleNightEnded(bool success)
        {
            // rapor NightManager.EndNightServer içinde (bu olaydan önce) okundu
            HandleReset();
        }

        void HandleReset()
        {
            m_Decided = false; m_Forced = false; m_ForcedOn = false;
            m_ToldStart = m_ToldDark = m_ToldReturn = false;
            m_DarkSeconds = 0f; m_SpawnT = 0f; m_RetireT = 0f;
            m_Extras.Clear();
            if (IsServer && IsSpawned) { m_Night.Value = false; m_Amount.Value = 0f; }
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            ClientTick(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) { if (m_Amount.Value != 0f) m_Amount.Value = 0f; return; }

            if (!m_Decided)
            {
                m_DecideT -= dt;
                if (m_DecideT > 0f) return;
                m_Decided = true;
                bool on = nm.NightIndex == EclipseNightIndex
                          || (nm.IsEndless && !StormManager.IsStormy && !FogManager.IsFoggy && UnityEngine.Random.value < endlessChance);
                if (Playground.IsActive) on = false; // playground: yalnız F4 ile
                m_Night.Value = on;
                if (on)
                {
                    Telegraph("ecl.tg.start");
                    Toast("ecl.toast.start", ToastKind.Info);
                    m_ToldStart = true;
                    Debug.Log("[FENER] Kör Gece: ay tutulması bu gece");
                }
            }

            float target = m_Night.Value ? CurveAt(nm.NightElapsed, nm.NightDuration) : 0f;
            if (m_Forced) target = Mathf.MoveTowards(m_Amount.Value, m_ForcedOn ? 1f : 0f, dt / 8f);
            if (Mathf.Abs(target - m_Amount.Value) >= 0.005f || (target == 0f && m_Amount.Value != 0f) || (target >= 1f && m_Amount.Value < 1f)) m_Amount.Value = target;

            float a = m_Amount.Value;
            if (a >= 0.9f) m_DarkSeconds += dt;

            // duyurular
            if (m_Night.Value && !m_Forced)
            {
                if (!m_ToldDark && a >= 0.85f) { m_ToldDark = true; Telegraph("ecl.tg.dark"); Toast("ecl.toast.dark", ToastKind.Warning); }
                if (m_ToldDark && !m_ToldReturn && nm.NightElapsed >= returnAt * nm.NightDuration) { m_ToldReturn = true; Toast("ecl.toast.return", ToastKind.Info); }
            }

            Invasion(nm, a, dt);
        }

        /// <summary>Gece başından sn → tutulma 0..1.</summary>
        public float CurveAt(float elapsed, float dur)
        {
            dur = Mathf.Max(30f, dur);
            float scale = Mathf.Min(1f, dur / 1500f);
            float s = startAt * scale, f = Mathf.Max(5f, fadeSeconds * scale);
            float r = returnAt * dur;
            if (elapsed < s) return 0f;
            if (elapsed < s + f) return Mathf.SmoothStep(0f, 1f, (elapsed - s) / f);
            if (elapsed < r) return 1f;
            return Mathf.Lerp(1f, returnAmount, Mathf.SmoothStep(0f, 1f, (elapsed - r) / f));
        }

        void Invasion(NightManager nm, float a, float dt)
        {
            m_Extras.RemoveAll(w => w == null || !w.IsSpawned);
            int pc = nm.PlayerCount;
            int full = extraWraiths != null && extraWraiths.Length > 0 ? extraWraiths[Mathf.Clamp(pc - 1, 0, extraWraiths.Length - 1)] : 1;
            int want = a >= invadeAt ? Mathf.Max(1, Mathf.RoundToInt(full * Mathf.InverseLerp(invadeAt, 1f, a) + 0.49f)) : 0;
            if (a < retreatBelow) want = 0;
            else if (a < invadeAt) want = Mathf.Min(m_Extras.Count, full); // ara bölge: yeni doğmaz, mevcutlar kalır

            if (m_Extras.Count < want && SpawnDirector.Instance != null && SpawnDirector.Instance.AutoSpawnEnemies)
            {
                m_SpawnT -= dt;
                if (m_SpawnT <= 0f)
                {
                    m_SpawnT = UnityEngine.Random.Range(spawnGap.x, spawnGap.y);
                    if (FogWraith.All.Count < totalWraithCap)
                    {
                        var w = SpawnDirector.Instance.SpawnWraithServer();
                        if (w != null) { m_Extras.Add(w); Debug.Log($"[FENER] Kör Gece: ek hortlak ({m_Extras.Count}/{want}, toplam {FogWraith.All.Count})"); }
                    }
                }
            }
            else if (m_Extras.Count <= want) m_SpawnT = Mathf.Min(m_SpawnT, 6f); // ilk ek hortlak karardıktan ~6 sn sonra

            if (m_Extras.Count > want)
            {
                m_RetireT -= dt;
                if (m_RetireT <= 0f)
                {
                    m_RetireT = 4f;
                    var w = m_Extras[m_Extras.Count - 1];
                    m_Extras.RemoveAt(m_Extras.Count - 1);
                    if (w != null && w.IsSpawned) w.RetireServer();
                }
            }
        }

        static void Telegraph(string key)
        {
            var sm = StationManager.Instance;
            if (sm != null && sm.IsSpawned) sm.TelegraphServer(Loc.Pack(key));
            else if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(key), ToastKind.Info);
        }

        static void Toast(string key, ToastKind kind) { var nm = NightManager.Instance; if (nm != null) nm.BroadcastToast(Loc.Pack(key), kind); }

        // ---------------------------------------------------------------- istemci görünüşü
        void ClientTick(float dt)
        {
            float target = m_Amount.Value;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) target = 0f;
            float k = 1f - Mathf.Exp(-1.2f * dt);
            m_Shown = Mathf.Abs(target - m_Shown) < 0.002f ? target : Mathf.Lerp(m_Shown, target, k);
            ApplyVisual(m_Shown); // %1 eşikli
            ApplyAudio(m_Shown);
        }

        // ---- [Ses M4–M6] ay sönerken alçak uğultu (2B ambiyans katmanı, karanlıkla) + istila yoğunlaşınca 2B işaret
        float m_AudioLayer = -1f; bool m_SurgeArmed = true;
        void ApplyAudio(float v)
        {
            float want = v < 0.05f ? 0f : Mathf.Round(Mathf.Lerp(0.15f, 1f, Mathf.InverseLerp(0.05f, 1f, v)) * 20f) / 20f;
            if (!Mathf.Approximately(want, m_AudioLayer))
            {
                m_AudioLayer = want;
                Fener.Audio.AmbienceController.SetExtraLayer("amb_eclipse_drone", want);
            }
            if (m_SurgeArmed && v >= invadeAt) { m_SurgeArmed = false; Fener.Audio.AudioManager.Play2D("eclipse_surge"); }
            else if (!m_SurgeArmed && v < retreatBelow - 0.05f) m_SurgeArmed = true;
        }

        void ApplyVisual(float v)
        {
            // sanat: Fener.Visual.EclipseVisual.SetAmount (statik; her çağrı ışığı yeniden uygular → %1 adımlarla çağır)
            if (Mathf.Abs(v - m_LastApplied) < 0.01f && !(v == 0f && m_LastApplied != 0f) && !(v >= 1f && m_LastApplied < 1f)) return;
            m_LastApplied = v;
            try { EclipseVisual.SetAmount(v); } catch (Exception e) { Debug.LogException(e); }
            // ek görseller (IEclipseVisual uygulayan sahne bileşenleri; 30 sn'de bir aranır)
            if (Time.unscaledTime >= m_VisualSearch)
            {
                m_VisualSearch = Time.unscaledTime + 30f;
                m_Visuals.Clear();
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (mb is IEclipseVisual ev) m_Visuals.Add(ev);
            }
            for (int i = m_Visuals.Count - 1; i >= 0; i--)
            {
                var ev = m_Visuals[i];
                if (ev == null || (ev is UnityEngine.Object o && o == null)) { m_Visuals.RemoveAt(i); continue; }
                try { ev.SetAmount(v); } catch (Exception e) { Debug.LogException(e); m_Visuals.RemoveAt(i); }
            }
            try { OnVisualAmount?.Invoke(v); } catch (Exception e) { Debug.LogException(e); }
        }
        float m_LastApplied;
    }
}
