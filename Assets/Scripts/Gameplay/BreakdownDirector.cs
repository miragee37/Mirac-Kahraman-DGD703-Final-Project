// Arıza zamanlayıcısı (SUNUCU): gece boyunca rastgele aralıklarla arıza çıkarır (aynı anda en fazla 2).
// Sıklık geceyle artar; Fırtına sıklaştırır; "Yağlı Dişliler" dişli arızası olasılığını %40 azaltır. HUD listesi: Breakdown.All.
// [OLAY YÖNETMENİ] Zamanlayıcı dolunca arızayı doğrudan açmaz: EventDirector'a KÜÇÜK talep açar (sığmazsa kuyruk). TriggerServer /
// TriggerRandomServer (test/zorla) yönetmeni atlar; TryRandomNowServer (yıldırım) yalnız küçük slot boşsa açar.
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class BreakdownDirector : MonoBehaviour
    {
        public static BreakdownDirector Instance { get; private set; }

        // [TEMPO 0.15.5] ilk arıza gecikmesi (eski firstBreakdownDelay = 45) → GameBalance.breakdownFirstDelay/Jitter
        [Tooltip("Her gece aralığı bu oranda kısaltır (0.1 = %10), en fazla yarıya kadar")]
        [SerializeField] float intervalShrinkPerNight = 0.1f;
        [Tooltip("Fırtına değiştiricisinde aralık çarpanı")]
        [SerializeField] float stormIntervalMultiplier = 0.75f;
        [Tooltip("Seçilme ağırlıkları: Dişli, Cam, Sızıntı, Sis Düdüğü")]
        [SerializeField] float[] typeWeights = { 1f, 1f, 1f, 0.8f };
        [Tooltip("Şafağa bu kadar sn kala yeni arıza çıkmaz")]
        [SerializeField] float noBreakdownBeforeDawn = 30f;

        /// <summary>Test: otomatik arıza çıkarma açık mı?</summary>
        public bool AutoSchedule { get; set; } = true;
        /// <summary>Bir sonraki arızaya kalan sn (sunucu, bilgi amaçlı).</summary>
        public float SecondsUntilNext => m_Next;

        float m_Next = -1f;
        readonly List<Breakdown> m_Candidates = new List<Breakdown>();
        readonly List<float> m_Weights = new List<float>();

        public static IReadOnlyList<Breakdown> All => Breakdown.All;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            NightManager.OnNightStartedServer += HandleNightStarted;
            NightManager.OnNightEndedServer += HandleNightEnded;
        }

        void OnDisable()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
        }

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        void HandleNightStarted()
        {
            foreach (var b in Breakdown.All) if (b != null) b.ResetServer();
            // [TEMPO 0.15.5] ilk arıza GameBalance'tan (25–37 sn); eski sahne alanı firstBreakdownDelay (45 + 0..20) kullanılmıyor
            var gb = GameBalance.Current;
            m_Next = Mathf.Max(5f, gb.breakdownFirstDelay) + Random.Range(0f, Mathf.Max(0f, gb.breakdownFirstJitter));
        }

        static int MaxActive { get { var nm = NightManager.Instance; return GameBalance.Current.MaxBreakdowns(nm != null ? nm.PlayerCount : 1); } }

        void HandleNightEnded(bool success)
        {
            foreach (var b in Breakdown.All) if (b != null) b.ResetServer();
            m_Next = -1f;
        }

        float NextInterval()
        {
            var b = GameBalance.Current;
            var nm = NightManager.Instance;
            int night = nm != null ? nm.NightIndex : 0;
            float scale = Mathf.Max(0.5f, 1f - intervalShrinkPerNight * night);
            if (nm != null && nm.ActiveModifier == ModifierType.Storm) scale *= stormIntervalMultiplier;
            // [TEMPO 0.15.5] daha çok el = daha çok iş; gece ilerledikçe hafifçe sıklaşır
            scale *= b.BreakdownPlayerScale(nm != null ? nm.PlayerCount : 1);
            if (nm != null && nm.NightDuration > 0f)
                scale *= Mathf.Lerp(1f, Mathf.Clamp(b.breakdownLateNightFactor, 0.3f, 1.5f), Mathf.Clamp01(nm.NightElapsed / nm.NightDuration));
            return Random.Range(b.breakdownIntervalMin, b.breakdownIntervalMax) * scale;
        }

        void Update()
        {
            if (!IsServer || !AutoSchedule) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || m_Next < 0f) return;
            m_Next -= Time.deltaTime;
            if (m_Next > 0f) return;
            m_Next = NextInterval();
            if (nm.SecondsUntilDawn < noBreakdownBeforeDawn) return;
            if (m_Ticket != null && m_Ticket.IsQueued) return; // [OLAY YÖNETMENİ] önceki talep hâlâ sırada
            if (Breakdown.ActiveCount >= MaxActive) { m_Next = Mathf.Min(m_Next, 15f); return; }
            // [OLAY YÖNETMENİ] küçük bakım talebi: sığmazsa kuyrukta bekler (en çok queueWait sn), sonra düşer
            Breakdown opened = null;
            m_Ticket = EventDirector.Request(EventKind.Breakdown, EventSize.Small,
                () => { opened = StartDirected(); return opened != null; },
                () => opened != null && opened.IsActive, queueWait, 0, null, false, maxBreakdownSlot);
        }

        [Tooltip("[Olay yönetmeni] Arıza talebi kuyrukta en çok bu kadar bekler (sn)")]
        [SerializeField] float queueWait = 120f;
        [Tooltip("[Olay yönetmeni] Onarılmayan arıza en çok bu kadar sn 'küçük talep' slotunu tutar")]
        [SerializeField] float maxBreakdownSlot = 240f;
        EventTicket m_Ticket;

        /// <summary>Yönetmen izin verince: rastgele arıza aç; ticket arıza onarılınca biter.</summary>
        Breakdown StartDirected()
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || nm.SecondsUntilDawn < noBreakdownBeforeDawn) return null;
            if (Breakdown.ActiveCount >= MaxActive) return null;
            return TriggerRandomServer();
        }

        /// <summary>SUNUCU: yönetmen küçük slotu ŞİMDİ veriyorsa rastgele arıza aç (kuyruk yok; ör. yıldırım fenere düşünce). Açıldı mı?</summary>
        public bool TryRandomNowServer()
        {
            if (!IsServer) return false;
            Breakdown opened = null;
            bool ok = EventDirector.TryStartNow(EventKind.Breakdown, EventSize.Small,
                () => { opened = TriggerRandomServer(); return opened != null; },
                () => opened != null && opened.IsActive, false, maxBreakdownSlot);
            return ok;
        }

        /// <summary>SUNUCU: rastgele (ağırlıklı) bir arıza başlat.</summary>
        public Breakdown TriggerRandomServer()
        {
            if (!IsServer) return null;
            var nm = NightManager.Instance;
            m_Candidates.Clear(); m_Weights.Clear();
            float total = 0f;
            foreach (var b in Breakdown.All)
            {
                if (b == null || !b.IsSpawned || b.IsActive) continue;
                // [M3] iskeledeki "Sis Düdüğü Bozuk" arızası emekli: sis düdüğü artık fener düzlüğündeki el düdüğü (FogHornCrank).
                // Rastgele havuzdan çıktı; TriggerServer (test/olay) ile hâlâ açılabilir.
                if (b.Type == BreakdownType.FogHornBroken) continue;
                int ti = (int)b.Type;
                float w = typeWeights != null && ti < typeWeights.Length ? typeWeights[ti] : 1f;
                if (b.Type == BreakdownType.GearJam && nm != null && nm.HasUpgrade(UpgradeType.OiledGears))
                    w *= 1f - GameBalance.Current.oiledGearsReduction;
                if (b.Type == BreakdownType.GearJam) w *= Oiler.GearJamWeightMultiplier; // [M3] yağlayıcı kurulumu
                if (w <= 0f) continue;
                m_Candidates.Add(b); m_Weights.Add(w); total += w;
            }
            if (m_Candidates.Count == 0) return null;
            float r = Random.value * total;
            for (int i = 0; i < m_Candidates.Count; i++)
            {
                if (r < m_Weights[i] || i == m_Candidates.Count - 1)
                {
                    m_Candidates[i].ActivateServer();
                    return m_Candidates[i];
                }
                r -= m_Weights[i];
            }
            return null;
        }

        /// <summary>SUNUCU: belirli türde arıza başlat (test / olay).</summary>
        public Breakdown TriggerServer(BreakdownType type)
        {
            if (!IsServer) return null;
            if (Breakdown.ActiveCount >= MaxActive) return null;
            var b = Breakdown.Find(type);
            if (b == null || b.IsActive) return null;
            return b.ActivateServer() ? b : null;
        }
    }
}
