// [M4] Fırtına (SUNUCU yetkili, NetworkVariable → geç katılan doğru görür; görünüş/ses her istemcide yerel: StormManagerVisuals.cs).
// Fırtınalı gece: Gece 3 her zaman, "Fırtına" değiştiricisi, sonsuz modda %30. Evreler (gece tohumundan): toplanma (rüzgâr artar, bulut)
// → [orta → TEPE (sağanak, sert esinti, şimşek) → DURGUN (ilke E "slop time")] döngüsü; posta gemisi geçerken (≈75 sn önce → 20 sn sonra)
// FİNAL tepesi. Uyarılar (ilke C): gece başında telgraf "FIRTINA GELİYOR" + bildirim, her tepeden 20 sn önce bildirim + uzak gürleme,
// yıldırım düşmeden 2.6 sn önce yerde vızıltı + mavi kıvılcım (+ yakındaki oyuncuya kırmızı uyarı).
// Oynanış: esinti açıktaki oyuncuları/eşyaları hafif iter (iç mekân/çatı altı hariç); yıldırım fenere ya da bir ağaca düşer → yakındaki
// açıktaki oyuncular devrilir (fenerde arıza çıkabilir, ağaçtan odun düşer); yağmur çatısız kamp ateşini hızla söndürür.
// [OLAY YÖNETMENİ] Her tepe EventDirector'dan BÜYÜK izin ister (izin yoksa tepe ötelenir, 150 sn'de gelmezse orta evreye döner);
// yıldırım anlık tehlike (TryInstant), fenere düşünce arıza yalnız küçük slot boşsa. Debug*Server yolları yönetmeni atlar.
// Soğuk barı: PlayerCold.cs (yerel, sahipte) — bayılma isteği burada doğrulanır.
// API: StormManager.IsStormy, Intensity (0..1), Gust (0..1), WindDir, Phase, IsRaining, static OnLightning(nokta, yere düştü mü),
//      IsIndoors(pos), IsCovered(pos), ServerCold(clientId); WarmthSources (PlayerCold.cs). Test: DebugForceStormServer, DebugStrikeServer.
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum StormPhase : byte { None = 0, BuildUp = 1, Moderate = 2, Peak = 3, Lull = 4, Final = 5 }

    [DefaultExecutionOrder(70)] // FogManager (60) sis yoğunluğunu yazdıktan sonra fırtına karartmasını uygular
    public partial class StormManager : NetworkBehaviour
    {
        public static StormManager Instance { get; private set; }
        /// <summary>Herkeste: şimşek çaktı (nokta, true = yere/fenere/ağaca düştü, false = uzak gökte çakma).</summary>
        public static event Action<Vector3, bool> OnLightning;

        [Header("Fırtınalı gece")]
        [Tooltip("Sonsuz modda bir gecenin fırtınalı olma olasılığı")] [Range(0f, 1f)] [SerializeField] float endlessStormChance = 0.3f;
        [Tooltip("Toplanma evresi (gecenin oranı)")] [SerializeField] float buildUpFraction = 0.1f;
        [Tooltip("Orta evre süresi (sn)")] [SerializeField] Vector2 moderateSeconds = new Vector2(40f, 80f);
        [Tooltip("Tepe süresi (sn)")] [SerializeField] Vector2 peakSeconds = new Vector2(60f, 100f);
        [Tooltip("Durgun pencere süresi (sn)")] [SerializeField] Vector2 lullSeconds = new Vector2(60f, 95f);
        [Tooltip("Tepeden kaç sn önce uyarı")] [SerializeField] float peakWarnSeconds = 20f;
        [Tooltip("Posta gemisi geçişinden kaç sn önce final tepesi başlar / kaç sn sonra biter")] [SerializeField] Vector2 finalLeadTail = new Vector2(75f, 20f);

        [Header("Rüzgâr")]
        [Tooltip("Esinti aralığı (sn)")] [SerializeField] Vector2 gustInterval = new Vector2(6f, 14f);
        [Tooltip("Esinti süresi (sn)")] [SerializeField] Vector2 gustDuration = new Vector2(2.5f, 4f);
        [Tooltip("Tam esintide açıktaki oyuncuya ivme (m/sn²)")] [SerializeField] float gustPlayerAccel = 2.4f;
        [Tooltip("Tam esintide yerdeki eşyaya kuvvet (N) — hafif dal savrulur, ağır boru kıpırdamaz")] [SerializeField] float gustItemForce = 7f;

        [Header("Şimşek")]
        [Tooltip("Uzak çakma aralığı (sn)")] [SerializeField] Vector2 flashInterval = new Vector2(8f, 20f);
        [Tooltip("Yıldırım düşme aralığı (sn, tepede)")] [SerializeField] Vector2 strikeInterval = new Vector2(40f, 75f);
        [Tooltip("Düşmeden önce uyarı (sn)")] [SerializeField] float strikeWarnSeconds = 2.6f;
        [Tooltip("Devirme yarıçapı (m)")] [SerializeField] float strikeRadius = 5f;
        [Tooltip("Yıldırımın fenere düşme olasılığı (yoksa ağaç)")] [Range(0f, 1f)] [SerializeField] float lighthouseStrikeChance = 0.45f;
        [Tooltip("Fenere düşünce arıza olasılığı")] [Range(0f, 1f)] [SerializeField] float lighthouseBreakdownChance = 0.35f;
        [Tooltip("Ağaca düşünce odun düşme olasılığı")] [Range(0f, 1f)] [SerializeField] float treeLogChance = 0.6f;

        [Header("Yağmur")]
        [Tooltip("Tam sağanakta çatısız kamp ateşi ek sönme süresi (sn / tam seviye)")] [SerializeField] float rainDrainSeconds = 140f;

        readonly NetworkVariable<bool> m_Stormy = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_Intensity = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_Gust = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_WindYaw = new NetworkVariable<float>(235f);
        readonly NetworkVariable<byte> m_Phase = new NetworkVariable<byte>(0);

        // ---------------------------------------------------------------- API
        public static bool IsStormy => Instance != null && Instance.IsSpawned && Instance.m_Stormy.Value;
        /// <summary>Fırtına şiddeti 0..1 (fırtına yoksa 0; herkeste).</summary>
        public static float Intensity => IsStormy ? Instance.m_Intensity.Value : 0f;
        /// <summary>Anlık esinti 0..1.</summary>
        public static float Gust => IsStormy ? Instance.m_Gust.Value : 0f;
        public static StormPhase Phase => IsStormy ? (StormPhase)Instance.m_Phase.Value : StormPhase.None;
        /// <summary>Rüzgârın estiği yön (yatay birim vektör).</summary>
        public static Vector3 WindDir { get { float y = Instance != null && Instance.IsSpawned ? Instance.m_WindYaw.Value : 235f; return Quaternion.Euler(0f, y, 0f) * Vector3.forward; } }
        public static bool IsRaining => Intensity > 0.15f;

        static readonly RaycastHit[] s_Hit = new RaycastHit[1];
        /// <summary>Nokta iç mekânda mı (kulübe/kule güvenli bölgesi, ses bölgesi, bodrum)?</summary>
        public static bool IsIndoors(Vector3 pos)
        {
            if (StationAnchors.InsideCellar(pos)) return true;
            if (SafeZone.IsInAny(pos + Vector3.up * 0.3f, out _)) return true;
            return AudioZone.Find(pos + Vector3.up * 0.5f) != null;
        }
        /// <summary>Nokta yağmur/rüzgârdan korunuyor mu (iç mekân ya da tepesinde çatı/kaya)?</summary>
        public static bool IsCovered(Vector3 pos)
        {
            if (IsIndoors(pos)) return true;
            return Physics.RaycastNonAlloc(pos + Vector3.up * 1.2f, Vector3.up, s_Hit, 30f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore) > 0;
        }

        // sunucu
        struct Seg { public StormPhase ph; public float a, b; }
        readonly List<Seg> m_Segs = new List<Seg>();
        readonly HashSet<int> m_Warned = new HashSet<int>();
        readonly HashSet<ulong> m_FinalShips = new HashSet<ulong>();
        readonly Dictionary<ulong, float> m_ColdServer = new Dictionary<ulong, float>();
        System.Random m_Rng = new System.Random(3);
        bool m_ForceStorm, m_StartTold, m_FireRainTold;
        float m_ForceIntensity = -1f, m_Cur, m_YawDrift, m_YawServer = 235f;
        float m_GustTimer = 8f, m_GustT = -1f, m_GustDur, m_GustPeak;
        float m_FlashTimer = 10f, m_StrikeTimer = 30f, m_StrikeAt = -1f;
        Vector3 m_StrikePoint, m_StrikeGround; bool m_StrikeLighthouse; GameObject m_StrikeTree;
        float m_FireCoverT; bool m_FireCovered;
        readonly List<Transform> m_Trees = new List<Transform>();
        readonly Dictionary<Grabbable, float> m_ItemCoverT = new Dictionary<Grabbable, float>();
        readonly HashSet<Grabbable> m_ItemCovered = new HashSet<Grabbable>();

        /// <summary>SUNUCU: oyuncunun son raporlanan soğuğu (0..1).</summary>
        public float ServerCold(ulong clientId) => m_ColdServer.TryGetValue(clientId, out var v) ? v : 0f;

        // ---------------------------------------------------------------- test kancaları
        /// <summary>SUNUCU: fırtınayı zorla aç/kapat. intensity ≥ 0 ise şiddet sabitlenir (yoksa çizelge).</summary>
        public void DebugForceStormServer(bool on, float intensity = -1f)
        {
            if (!IsServer) return;
            m_ForceStorm = on;
            m_ForceIntensity = on ? intensity : -1f;
            if (on && !m_Stormy.Value) { BuildSchedule(); m_StartTold = true; }
            m_Stormy.Value = on;
            if (!on) { m_Cur = 0f; m_Intensity.Value = 0f; m_Gust.Value = 0f; m_Phase.Value = 0; m_GustT = -1f; m_StrikeAt = -1f; }
            else if (intensity >= 0f) { m_Cur = intensity; m_Intensity.Value = intensity; }
        }

        /// <summary>SUNUCU: şimdi (uyarılı) yıldırım düşür. lighthouse=false → en yakın ağaç.</summary>
        public void DebugStrikeServer(bool lighthouse) { if (IsServer) BeginStrike(lighthouse); }

        // [M6] Büyük Final perde 3: fırtına ŞİMDİ toplanır → orta → TEPE (senaryo izni hazır) → durgun → orta, gecenin sonuna dek;
        // amiral gemisi geçişinde mevcut "final tepesi" kuralı (posta gemisi ±) devreye girer.
        float m_FinaleBusyUntil = -1f;
        /// <summary>[M6] Final fırtınasının ilk tepesi sürüyor mu (senaryo talebi bu bitince slotu bırakır).</summary>
        public bool FinaleStormBusy { get { var nm = NightManager.Instance; return m_Stormy.Value && nm != null && nm.IsNight && nm.NightElapsed < m_FinaleBusyUntil; } }
        /// <summary>[M6] SUNUCU: final fırtınasını başlat (telgrafı FinaleDirector atar). Zaten fırtınalıysa false.</summary>
        public bool StartFinaleStormServer()
        {
            if (!IsServer || !IsSpawned || m_Stormy.Value) return false;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            float el = nm.NightElapsed, dur = Mathf.Max(el + 60f, nm.NightDuration);
            m_Segs.Clear(); m_Warned.Clear(); m_PeakGranted.Clear(); m_PeakTicket = null; m_PeakTicketIdx = -1; m_FinalShips.Clear();
            float t = el;
            void Add(StormPhase ph, float len) { m_Segs.Add(new Seg { ph = ph, a = t, b = t + len }); t += len; }
            Add(StormPhase.BuildUp, 40f);
            Add(StormPhase.Moderate, 35f);
            m_PeakGranted.Add(m_Segs.Count); // tepe senaryonun: yönetmene ayrıca sorulmaz
            Add(StormPhase.Peak, RandIn(peakSeconds));
            m_FinaleBusyUntil = t;
            Add(StormPhase.Lull, RandIn(lullSeconds));
            Add(StormPhase.Moderate, Mathf.Max(30f, dur + 60f - t));
            m_StartTold = true; m_FireRainTold = false;
            m_Cur = Mathf.Max(m_Cur, 0.05f);
            m_Stormy.Value = true; m_Phase.Value = (byte)StormPhase.BuildUp;
            m_GustTimer = 8f; m_FlashTimer = 6f; m_StrikeTimer = 30f;
            Debug.Log("[FENER] Büyük Final: fırtına perdesi başladı");
            return true;
        }
        public bool StrikePending => m_StrikeAt >= 0f;
        /// <summary>[QA 0.15.1] SUNUCU: bu oturumda düşen yıldırım sayısı (test: belirli bir uyarının düştüğünü doğrulamak için).</summary>
        public int StrikeCountServer { get; private set; }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
            }
            m_Gust.OnValueChanged += HandleGustChanged;
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            m_Gust.OnValueChanged -= HandleGustChanged;
            RestoreVisuals();
        }

        public override void OnDestroy()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            RestoreVisuals();
            DestroyRain();
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        void HandleNightStarted()
        {
            var nm = NightManager.Instance;
            bool storm = false;
            if (nm != null)
            {
                if (nm.NightIndex == 2) storm = true;                                  // Gece 3: fırtına + soğuk
                else if (nm.IsEndless) storm = UnityEngine.Random.value < endlessStormChance;
                if (nm.ActiveModifier == ModifierType.Storm) storm = true;             // Fırtına değiştiricisi
                m_Rng = new System.Random(nm.NightSeed ^ 0x57A2);
            }
            if (m_ForceStorm) storm = true;
            m_Stormy.Value = storm;
            m_Cur = 0f; m_Intensity.Value = 0f; m_Gust.Value = 0f; m_Phase.Value = (byte)(storm ? StormPhase.BuildUp : StormPhase.None);
            m_YawServer = 200f + (float)m_Rng.NextDouble() * 70f; // çoğunlukla denizden (güney-batı) eser
            m_WindYaw.Value = m_YawServer; m_YawDrift = 0f;
            m_StartTold = false; m_FireRainTold = false; m_GustT = -1f; m_StrikeAt = -1f; m_StormFells = 0; m_StrikeFell = -1;
            m_GustTimer = 8f; m_FlashTimer = 12f; m_StrikeTimer = 25f;
            m_Warned.Clear(); m_FinalShips.Clear(); m_ColdServer.Clear(); m_Trees.Clear(); m_FireCoverT = 0f;
            if (storm) { BuildSchedule(); Debug.Log("[FENER] Fırtınalı gece"); }
        }

        void HandleNightEnded(bool success)
        {
            m_Stormy.Value = false; m_ForceStorm = false; m_ForceIntensity = -1f; m_FinaleBusyUntil = -1f;
            m_Cur = 0f; m_Intensity.Value = 0f; m_Gust.Value = 0f; m_Phase.Value = 0;
            m_GustT = -1f; m_StrikeAt = -1f;
        }

        void BuildSchedule()
        {
            m_Segs.Clear(); m_Warned.Clear(); m_PeakGranted.Clear(); m_PeakTicket = null; m_PeakTicketIdx = -1;
            var nm = NightManager.Instance;
            float dur = nm != null ? Mathf.Max(60f, nm.NightDuration) : 1200f;
            float t = Mathf.Max(60f, buildUpFraction * dur);
            m_Segs.Add(new Seg { ph = StormPhase.BuildUp, a = 0f, b = t });
            int k = 0;
            while (t < dur && k < 64)
            {
                StormPhase ph = k % 3 == 0 ? StormPhase.Moderate : k % 3 == 1 ? StormPhase.Peak : StormPhase.Lull;
                Vector2 range = ph == StormPhase.Moderate ? moderateSeconds : ph == StormPhase.Peak ? peakSeconds : lullSeconds;
                float len = Mathf.Lerp(range.x, range.y, (float)m_Rng.NextDouble());
                m_Segs.Add(new Seg { ph = ph, a = t, b = t + len });
                t += len; k++;
            }
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            float dt = Time.deltaTime;
            if (IsSpawned && IsServer) ServerTick(dt);
            if (IsSpawned) { try { PlayerCold.Tick(dt); } catch (Exception e) { Debug.LogException(e); } }
            if (IsSpawned) Fener.UI.ColdGauge.Ensure();
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || !m_Stormy.Value) return;
            float el = nm.NightElapsed;

            if (!m_StartTold && el > 6f)
            {
                m_StartTold = true;
                Telegraph("storm.tg.start");
                nm.BroadcastToast(Loc.Pack("storm.toast.start"), ToastKind.Warning);
            }

            // çizelge → hedef şiddet
            StormPhase ph = StormPhase.Moderate; float target = 0.5f; int idx = -1;
            for (int i = 0; i < m_Segs.Count; i++) if (el >= m_Segs[i].a && el < m_Segs[i].b) { idx = i; break; }
            if (idx >= 0)
            {
                var s = m_Segs[idx]; ph = s.ph;
                switch (ph)
                {
                    case StormPhase.BuildUp: target = Mathf.Lerp(0.05f, 0.45f, Mathf.InverseLerp(s.a, s.b, el)); break;
                    case StormPhase.Moderate: target = 0.5f; break;
                    case StormPhase.Peak: target = 1f; break;
                    case StormPhase.Lull: target = 0.18f; break;
                }
                // [OLAY YÖNETMENİ] sonraki tepe BÜYÜK talep: izin gelene dek mevcut evre uzar (tepe ötelenir)
                if (idx + 1 < m_Segs.Count && m_Segs[idx + 1].ph == StormPhase.Peak && !m_PeakGranted.Contains(idx + 1)
                    && m_Segs[idx + 1].a - el <= peakWarnSeconds + 1f && m_ForceIntensity < 0f)
                    GatePeak(idx, dt);
                // sonraki tepe için uyarı
                if (idx + 1 < m_Segs.Count && m_Segs[idx + 1].ph == StormPhase.Peak && m_Segs[idx + 1].a - el <= peakWarnSeconds && m_Warned.Add(idx + 1))
                {
                    nm.BroadcastToast(Loc.Pack("storm.toast.peakSoon"), ToastKind.Warning);
                    DistantThunderRpc(FarSkyPoint(), 0.9f);
                }
            }
            // posta gemisi: final tepesi
            foreach (var sh in Ship.All)
            {
                if (sh == null || !sh.IsSpawned || !sh.IsMail || sh.PassElapsed < 0f) continue;
                if (sh.State != ShipState.Sailing && sh.State != ShipState.Passed) continue;
                float d = sh.PassElapsed - el;
                if (d <= finalLeadTail.x && d >= -finalLeadTail.y)
                {
                    ph = StormPhase.Final; target = 1f;
                    if (m_FinalShips.Add(sh.NetworkObjectId))
                    {
                        Telegraph("storm.tg.final");
                        nm.BroadcastToast(Loc.Pack("storm.toast.final"), ToastKind.Danger);
                    }
                }
            }
            if (m_ForceIntensity >= 0f) { target = m_ForceIntensity; ph = target >= 0.8f ? StormPhase.Peak : target <= 0.2f ? StormPhase.Lull : StormPhase.Moderate; }

            byte pb = (byte)ph;
            if (pb != m_Phase.Value)
            {
                if (ph == StormPhase.Lull && m_ForceIntensity < 0f) nm.BroadcastToast(Loc.Pack("storm.toast.lull"), ToastKind.Info);
                if (ph == StormPhase.Peak || ph == StormPhase.Final) { m_FireRainTold = false; m_StrikeTimer = Mathf.Min(m_StrikeTimer, RandIn(new Vector2(12f, 25f))); }
                m_Phase.Value = pb;
            }

            m_Cur = Mathf.MoveTowards(m_Cur, target, dt * (target > m_Cur ? 0.06f : 0.04f));
            WriteIfChanged(m_Intensity, m_Cur);

            // rüzgâr yönü yavaşça salınır
            m_YawDrift += dt;
            m_YawServer += Mathf.Sin(m_YawDrift * 0.05f) * dt * 0.8f;
            if (Mathf.Abs(Mathf.DeltaAngle(m_YawServer, m_WindYaw.Value)) > 1f) m_WindYaw.Value = m_YawServer;

            TickGusts(dt);
            TickLightning(dt, nm);
            TickRain(dt, nm);
        }

        float RandIn(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)m_Rng.NextDouble());

        // ---------------------------------------------------------------- [OLAY YÖNETMENİ] tepe kapısı
        [Header("Olay yönetmeni")]
        [Tooltip("Tepe izni en çok bu kadar sn beklenir; gelmezse o tepe orta evreye döner")] [SerializeField] float peakQueueWait = 150f;
        readonly HashSet<int> m_PeakGranted = new HashSet<int>();
        EventTicket m_PeakTicket; int m_PeakTicketIdx = -1;

        void GatePeak(int idx, float dt)
        {
            int k = idx + 1;
            if (m_PeakTicket == null || m_PeakTicket.IsFinished || m_PeakTicketIdx != k)
            {
                m_PeakTicketIdx = k;
                m_PeakTicket = EventDirector.Request(EventKind.StormPeak, EventSize.Big,
                    () => { m_PeakGranted.Add(k); return true; },
                    () =>
                    {
                        var n = NightManager.Instance;
                        return m_Stormy.Value && n != null && n.IsNight && k < m_Segs.Count && n.NightElapsed < m_Segs[k].b;
                    },
                    peakQueueWait, 5,
                    () =>
                    {
                        if (k < m_Segs.Count && m_Segs[k].ph == StormPhase.Peak) { var s = m_Segs[k]; s.ph = StormPhase.Moderate; m_Segs[k] = s; }
                        Debug.Log("[FENER] Fırtına tepesi sığmadı → orta evre (yönetmen)");
                    },
                    true, peakSeconds.y + peakWarnSeconds + 30f);
            }
            if (m_PeakGranted.Contains(k) || m_PeakTicket.IsFinished) return;
            // izin yok: mevcut evreyi uzat, sonraki tüm evreleri ötele
            var cur = m_Segs[idx]; cur.b += dt; m_Segs[idx] = cur;
            for (int i = k; i < m_Segs.Count; i++) { var s = m_Segs[i]; s.a += dt; s.b += dt; m_Segs[i] = s; }
        }

        void TickGusts(float dt)
        {
            if (m_GustT < 0f)
            {
                if (m_Cur < 0.4f) { if (m_Gust.Value > 0f) m_Gust.Value = 0f; return; }
                m_GustTimer -= dt * Mathf.Lerp(0.7f, 1.4f, m_Cur);
                if (m_GustTimer > 0f) return;
                m_GustTimer = RandIn(gustInterval);
                m_GustT = 0f; m_GustDur = RandIn(gustDuration);
                m_GustPeak = Mathf.Clamp01(m_Cur * Mathf.Lerp(0.7f, 1f, (float)m_Rng.NextDouble()));
                GustRpc(m_GustPeak);
            }
            m_GustT += dt;
            float up = 0.7f, down = 0.8f, t = m_GustT;
            float g = t < up ? Mathf.SmoothStep(0f, 1f, t / up) : t < m_GustDur - down ? 1f : 1f - Mathf.SmoothStep(0f, 1f, (t - (m_GustDur - down)) / down);
            g = Mathf.Clamp01(g) * m_GustPeak;
            if (t >= m_GustDur) { m_GustT = -1f; g = 0f; }
            WriteIfChanged(m_Gust, g);
        }

        void FixedUpdate()
        {
            if (!IsSpawned) return;
            float g = Gust;
            if (g <= 0.02f) return;
            Vector3 w = WindDir;
            float fdt = Time.fixedDeltaTime;
            // yerel oyuncu (sahip-otoriter hareket): açıktaysa hafif itilir
            var p = PlayerController.Local;
            if (p != null && p.IsSpawned && !p.IsGhost && !p.IsSeated && !p.ExternalControl && PlayerCold.LocalExposed)
                p.AddVelocityLocal(w * gustPlayerAccel * g * fdt);
            if (!IsServer) return;
            float now = Time.time;
            foreach (var it in Grabbable.All)
            {
                if (it == null || !it.IsSpawned || it.IsHeld || it.IsExternallyControlled) continue;
                var rb = it.Body; if (rb == null || rb.isKinematic) continue;
                if (!m_ItemCoverT.TryGetValue(it, out float next) || now >= next)
                {
                    m_ItemCoverT[it] = now + 1.5f + UnityEngine.Random.value;
                    Vector3 ip = it.transform.position;
                    if (IsCovered(ip) || ip.y < IslandAnchors.SeaLevel + 0.2f) m_ItemCovered.Add(it); else m_ItemCovered.Remove(it);
                }
                if (m_ItemCovered.Contains(it)) continue;
                rb.AddForce(w * gustItemForce * g, ForceMode.Force);
            }
        }

        // ---------------------------------------------------------------- şimşek
        Vector3 FarSkyPoint()
        {
            float a = (float)m_Rng.NextDouble() * Mathf.PI * 2f;
            float d = Mathf.Lerp(250f, 1100f, (float)m_Rng.NextDouble());
            return new Vector3(Mathf.Cos(a) * d, 90f + (float)m_Rng.NextDouble() * 60f, Mathf.Sin(a) * d);
        }

        void TickLightning(float dt, NightManager nm)
        {
            if (m_Cur > 0.55f)
            {
                m_FlashTimer -= dt * Mathf.Lerp(0.6f, 1.3f, m_Cur);
                if (m_FlashTimer <= 0f) { m_FlashTimer = RandIn(flashInterval); var pt = FarSkyPoint(); FlashRpc(pt); }
            }
            var ph = (StormPhase)m_Phase.Value;
            if (m_StrikeAt < 0f && (ph == StormPhase.Peak || ph == StormPhase.Final) && m_Cur > 0.8f)
            {
                m_StrikeTimer -= dt * (ph == StormPhase.Final ? 1.4f : 1f);
                // [OLAY YÖNETMENİ] yıldırım = anlık tehlike: başka bir şey yeni patladıysa birkaç sn sonra tekrar dener
                if (m_StrikeTimer <= 0f && !EventDirector.TryInstant(EventKind.Lightning, true)) m_StrikeTimer = 6f;
                else if (m_StrikeTimer <= 0f)
                {
                    m_StrikeTimer = RandIn(strikeInterval);
                    float lhChance = ph == StormPhase.Final ? Mathf.Min(0.8f, lighthouseStrikeChance + 0.25f) : lighthouseStrikeChance;
                    bool lh = m_Rng.NextDouble() < lhChance;
                    BeginStrike(lh, lh ? -1 : PickFellTree());
                }
            }
            if (m_StrikeAt >= 0f && Time.time >= m_StrikeAt) { m_StrikeAt = -1f; DoStrikeServer(nm); }
        }

        // [AĞAÇ DEVİRME] yıldırım fırtına ağacını patikaya devirir (TreeFelling; devrik gövde yolu kapatır, baltayla kalkar)
        [Header("Yıldırımla ağaç devirme")]
        [Tooltip("Ağaca düşen yıldırımın bir fırtına ağacını devirme olasılığı")] [Range(0f, 1f)] [SerializeField] float stormFellChance = 0.5f;
        [Tooltip("Gece başına en çok devrilen ağaç")] [SerializeField] int maxStormFellsPerNight = 2;
        int m_StormFells, m_StrikeFell = -1;

        /// <summary>Devrilecek fırtına ağacı (yoksa -1): olasılık, gece sınırı, final sessizliği.</summary>
        int PickFellTree()
        {
            var tf = TreeFelling.Instance;
            if (tf == null || !tf.IsSpawned || m_StormFells >= maxStormFellsPerNight || EventDirector.InFinalQuiet) return -1;
            if (m_Rng.NextDouble() >= stormFellChance) return -1;
            return tf.PickStandingStormTree(m_Rng);
        }

        void BeginStrike(bool lighthouse, int fellTree = -1)
        {
            if (m_StrikeAt >= 0f) return;
            m_StrikeTree = null; m_StrikeFell = -1;
            var tfl = TreeFelling.Instance;
            if (!lighthouse && fellTree >= 0 && tfl != null && tfl.Tree(fellTree) != null)
            {
                var tr = tfl.Tree(fellTree);
                m_StrikeFell = fellTree;
                m_StrikeGround = tfl.TreePos(fellTree);
                float top = m_StrikeGround.y + 6f;
                foreach (var r in tr.GetComponentsInChildren<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) top = Mathf.Max(top, r.bounds.max.y);
                m_StrikePoint = new Vector3(m_StrikeGround.x, top, m_StrikeGround.z);
                m_StrikeLighthouse = false;
                m_StrikeAt = Time.time + strikeWarnSeconds;
                WarnStrikeRpc(m_StrikePoint, m_StrikeGround, strikeWarnSeconds);
                Debug.Log($"[FENER] Yıldırım uyarısı: fırtına ağacı {fellTree + 1} (devrilecek)");
                return;
            }
            if (!lighthouse)
            {
                var tree = PickTree();
                if (tree == null) lighthouse = true;
                else
                {
                    m_StrikeTree = tree.gameObject;
                    m_StrikeGround = tree.position;
                    float top = tree.position.y + 6f;
                    foreach (var r in tree.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
                    m_StrikePoint = new Vector3(tree.position.x, top, tree.position.z);
                }
            }
            if (lighthouse)
            {
                m_StrikePoint = IslandAnchors.LighthouseBeamPivot + Vector3.up * 3.5f; // paratoner / kubbe
                m_StrikeGround = IslandAnchors.LighthouseBase;
            }
            m_StrikeLighthouse = lighthouse;
            m_StrikeAt = Time.time + strikeWarnSeconds;
            WarnStrikeRpc(m_StrikePoint, m_StrikeGround, strikeWarnSeconds);
            Debug.Log($"[FENER] Yıldırım uyarısı: {(lighthouse ? "fener" : "ağaç")} @ {m_StrikeGround}");
        }

        Transform PickTree()
        {
            if (m_Trees.Count == 0)
            {
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                {
                    string n = t.name;
                    if (!(n.StartsWith("PineTree") || n.StartsWith("DeadTree") || n.StartsWith("Tree_"))) continue;
                    if (t.parent != null && (t.parent.name.StartsWith("PineTree") || t.parent.name.StartsWith("DeadTree") || t.parent.name.StartsWith("Tree_"))) continue;
                    m_Trees.Add(t);
                }
                if (m_Trees.Count == 0) return null;
            }
            // dram için: canlı bir oyuncuya 12–40 m uzaklıktaki ağaçlar öncelikli
            var near = new List<Transform>();
            foreach (var t in m_Trees)
            {
                if (t == null) continue;
                foreach (var p in PlayerController.All)
                {
                    if (p == null || p.IsGhost) continue;
                    Vector3 d = p.transform.position - t.position; d.y = 0f;
                    float m = d.magnitude;
                    if (m > 12f && m < 40f) { near.Add(t); break; }
                }
            }
            var pool = near.Count > 0 ? near : m_Trees;
            for (int i = 0; i < 6; i++) { var t = pool[m_Rng.Next(pool.Count)]; if (t != null) return t; }
            return null;
        }

        void DoStrikeServer(NightManager nm)
        {
            StrikeCountServer++;
            StrikeRpc(m_StrikePoint, m_StrikeGround, m_StrikeLighthouse);
            int zapped = 0;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost || p.Ragdoll == null) continue;
                Vector3 pos = p.transform.position;
                Vector3 dTop = pos - m_StrikePoint;
                Vector3 dG = pos - m_StrikeGround; dG.y = 0f;
                bool hit = dTop.magnitude <= strikeRadius + 2f || (dG.magnitude <= strikeRadius && Mathf.Abs(pos.y - m_StrikeGround.y) < 4f);
                if (!hit || IsIndoors(pos)) continue;
                Vector3 away = dG.sqrMagnitude > 0.01f ? dG.normalized : UnityEngine.Random.insideUnitSphere;
                away.y = 0f;
                p.Ragdoll.KnockdownServer(away.normalized * 6f + Vector3.up * 4.5f, 2.6f);
                zapped++;
                if (nm != null) nm.BroadcastToast(Loc.Pack("storm.toast.zapped", p.Nickname), ToastKind.Warning);
            }
            if (m_StrikeLighthouse)
            {
                bool broke = false;
                if (m_Rng.NextDouble() < lighthouseBreakdownChance && BreakdownDirector.Instance != null)
                {
                    // [OLAY YÖNETMENİ] yalnız küçük talep slotu şimdi boşsa arıza (yoksa sadece "fenere düştü")
                    try { broke = BreakdownDirector.Instance.TryRandomNowServer(); } catch (Exception e) { Debug.LogException(e); }
                }
                if (nm != null) nm.BroadcastToast(Loc.Pack(broke ? "storm.toast.lighthouseBroke" : "storm.toast.lighthouseHit"), broke ? ToastKind.Danger : ToastKind.Warning);
            }
            else if (m_StrikeFell >= 0)
            {
                bool felled = false;
                var tf = TreeFelling.Instance;
                if (tf != null && !EventDirector.InFinalQuiet)
                {
                    try { felled = tf.StormFellServer(m_StrikeFell); } catch (Exception e) { Debug.LogException(e); }
                }
                if (felled) { m_StormFells++; Debug.Log($"[FENER] Yıldırım fırtına ağacını devirdi ({m_StormFells}/{maxStormFellsPerNight})"); }
                m_StrikeFell = -1;
            }
            else
            {
                bool log = m_Rng.NextDouble() < treeLogChance;
                var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
                if (log && pf != null && pf.firewoodLog != null)
                {
                    Vector3 side = Quaternion.Euler(0f, (float)m_Rng.NextDouble() * 360f, 0f) * Vector3.forward * 1.6f;
                    Vector3 at = m_StrikeGround + side + Vector3.up * 0.6f;
                    try { SpawnDirector.SpawnNetworkPrefab(pf.firewoodLog, at, Quaternion.Euler(0f, (float)m_Rng.NextDouble() * 360f, 0f)); } catch (Exception e) { Debug.LogException(e); }
                }
                if (nm != null && log) nm.BroadcastToast(Loc.Pack("storm.toast.treeHit"), ToastKind.Info);
            }
            Debug.Log($"[FENER] Yıldırım düştü ({(m_StrikeLighthouse ? "fener" : "ağaç")}), devrilen {zapped}");
        }

        // ---------------------------------------------------------------- yağmur → kamp ateşi
        void TickRain(float dt, NightManager nm)
        {
            var fire = Campfire.Instance;
            if (fire == null || !fire.IsSpawned || !fire.IsLit || m_Cur < 0.3f) return;
            m_FireCoverT -= dt;
            if (m_FireCoverT <= 0f) { m_FireCoverT = 5f; m_FireCovered = IsCovered(fire.Center + Vector3.up * 0.3f); }
            if (m_FireCovered) return;
            float k = Mathf.Pow(Mathf.InverseLerp(0.3f, 1f, m_Cur), 1.5f);
            if (k <= 0f) return;
            if (!m_FireRainTold && m_Cur > 0.75f) { m_FireRainTold = true; nm.BroadcastToast(Loc.Pack("storm.toast.fireRain"), ToastKind.Warning); }
            bool outNow = fire.DrainServer(dt * k / Mathf.Max(10f, rainDrainSeconds));
            if (outNow || (fire.Level < 0.05f && m_Cur > 0.6f))
            {
                fire.Extinguish();
                nm.BroadcastToast(Loc.Pack("storm.toast.fireOut"), ToastKind.Warning);
                Debug.Log("[FENER] Yağmur kamp ateşini söndürdü");
            }
        }

        // ---------------------------------------------------------------- soğuk (sahip → sunucu)
        /// <summary>Sahip: soğuğu sunucuya bildir (saniyede en çok bir; rapor/test için).</summary>
        public void ReportColdLocal(float v) { if (IsSpawned) ReportColdRpc((byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f)); }
        /// <summary>Sahip: soğuktan bayılma isteği (sunucu doğrular).</summary>
        public void RequestFaintLocal() { if (IsSpawned) FaintRpc(); }

        [Rpc(SendTo.Server)]
        void ReportColdRpc(byte v, RpcParams rp = default) { m_ColdServer[rp.Receive.SenderClientId] = v / 255f; }

        [Rpc(SendTo.Server)]
        void FaintRpc(RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            var p = PlayerController.Get(id);
            var nm = NightManager.Instance;
            if (p == null || p.IsGhost || p.Life == null || nm == null || !nm.IsNight) return;
            // doğrulama: fırtınalı gece ya da oyuncu denizde (deniz seviyesine yakın) + son rapor yüksek
            bool plausible = m_Stormy.Value && (ServerCold(id) > 0.85f || p.transform.position.y < IslandAnchors.SeaLevel + 0.6f);
            if (!plausible) { Debug.Log($"[FENER] Soğuk bayılma isteği reddedildi ({p.Nickname})"); return; }
            p.Life.KnockOutServer("cold");
            m_ColdServer[id] = 0f;
            nm.BroadcastToast(Loc.Pack("storm.toast.fainted", p.Nickname), ToastKind.Warning);
            Debug.Log($"[FENER] {p.Nickname} soğuktan bayıldı");
        }

        // ---------------------------------------------------------------- yardımcılar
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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnLightning = null; }

        static void RaiseLightning(Vector3 p, bool strike) { try { OnLightning?.Invoke(p, strike); } catch (Exception e) { Debug.LogException(e); } }
    }
}
