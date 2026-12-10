// [OLAY YÖNETMENİ] GDD §3 ÇEKİRDEK DÖNGÜ v3 madde 8: TÜM gece taleplerini tek yerden planlar (SUNUCU, ağ durumu yok — yalnız sunucuda yaşar).
// Sistemler (arıza, telgraf, kaya düşmesi, sis dalgası, fırtına tepesi, kurulum uyarıları, şimşek, dev dalga) kendi zamanlayıcıları
// "zamanı geldi" dediğinde doğrudan başlatmaz, buraya sorar:
//   EventDirector.Request(kind, size, start, isActive, maxWait, priority, onDropped, allowInFinal) → EventTicket
//     start() true dönerse talep "çalışıyor" sayılır; isActive() false olunca (ya da ticket.End()) biter → sakin pencere başlar.
//     Sığmayan talep kuyruğa girer (öncelik, sonra yaş sırası); maxWait sn içinde başlayamazsa düşer (onDropped).
//   EventDirector.TryInstant(kind, allowInFinal) → anlık tehlikeler (şimşek, dev dalga): kuyruk yok, slot tutmaz, sakin pencere açmaz.
//   EventDirector.CanStart(size) → bilgi amaçlı.
// Kurallar ([TEMPO 0.15.5], değerler GameBalance "Olay yönetmeni" başlığında): (a) aynı anda 1 BÜYÜK + N KÜÇÜK (1–2P: 2, 3–4P: 3),
// toplam en çok tempoMaxConcurrent (3); küçük işler (arıza, telgraf, kurulum uyarısı) büyük olay sürerken de gelir; (b) BÜYÜK olay bitince
// yeni BÜYÜK olaya 20–60 sn sakin pencere (solo 50, 4P 30), küçük iş bitince küçüklere kısa ara (solo 15 → 4P 6 sn), diğer türe crossGap;
// iki talep aynı anda patlamaz (startGap); kurulum uyarısı slotu ≤ tempoInstallWarningHold sn tutar; (d) posta gemisi geçişinden önceki 120 sn
// + geçiş penceresi boyunca yeni talep açılmaz (allowInFinal hariç); (f) kuyruk. Talep "takılı kalırsa" maxRun sn sonra slot boşalır.
// Test/zorla-başlat: sistemlerin Debug*/TriggerServer yolları yönetmeni ATLAR; ayrıca EventDirector.Bypass = true her talebi anında başlatır.
// Yönetmen yoksa / sunucu değilse Request start()'ı doğrudan çağırır (eski davranış).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum EventSize : byte { Big = 0, Small = 1, Instant = 2 }
    public enum EventKind : byte { Breakdown = 0, Telegram = 1, Rockfall = 2, FogWave = 3, StormPeak = 4, Lightning = 5, RogueWave = 6, InstallWarning = 7, Other = 8, Sos = 9 /* [M5] Kör Gece telsiz SOS → enkaz avı */ }

    public sealed class EventTicket
    {
        public enum TicketState : byte { Queued, Running, Done, Dropped }
        static int s_NextId = 1;

        public readonly int Id = s_NextId++;
        public EventKind Kind { get; internal set; }
        public EventSize Size { get; internal set; }
        public TicketState State { get; internal set; }
        public bool IsQueued => State == TicketState.Queued;
        public bool IsRunning => State == TicketState.Running;
        /// <summary>Bitti, düştü ya da hiç başlayamadı — yeni talep açılabilir.</summary>
        public bool IsFinished => State == TicketState.Done || State == TicketState.Dropped;
        /// <summary>start() çağrıldı ve true döndü.</summary>
        public bool Started { get; internal set; }

        internal Func<bool> start, isActive;
        internal Action onDropped;
        internal float maxWait, maxRun, queuedAt, startedAt;
        internal int priority;
        internal bool allowInFinal;

        /// <summary>Talep bitti (sistem kendisi bildirir; isActive verildiyse gerek yok).</summary>
        public void End() { var d = EventDirector.Instance; if (d != null) d.EndInternal(this); else if (!IsFinished) State = TicketState.Done; }
    }

    [DefaultExecutionOrder(-50)]
    public class EventDirector : MonoBehaviour
    {
        public static EventDirector Instance { get; private set; }
        /// <summary>Test: true iken her talep kurallara bakmadan anında başlar.</summary>
        public static bool Bypass;
        /// <summary>[PLAYGROUND] true iken (Bypass değilse) hiçbir talep/anlık tehlike başlamaz: olaylar yalnız elle (zorla yollar).</summary>
        public static bool Suppress;

        // [TEMPO 0.15.5] sakin pencere / aralar / slot sayıları artık GameBalance "[TEMPO 0.15.5] Olay yönetmeni" başlığında (tek yer).
        // Eski: aynı türde 45–90 sn sakin pencere (KÜÇÜK dahil), tek küçük slot, crossGap/startGap 20 sn, telgraf BÜYÜK → "boş dolaşma".
        [Header("Aralar")]
        [Tooltip("İki anlık tehlike (şimşek/dev dalga) arası en az (sn)")] [SerializeField] float instantGap = 25f;
        [Tooltip("Bir talep başladıktan sonra anlık tehlike için bekleme (sn)")] [SerializeField] float instantAfterStart = 12f;
        [Header("Final")]
        [Tooltip("Posta gemisi geçişinden önce sessizlik (sn)")] [SerializeField] float finalQuietSeconds = 120f;
        [Tooltip("Geçişten sonra sessizliğin sürdüğü ek süre (geçiş penceresinin yarısına eklenir, sn)")] [SerializeField] float finalTail = 5f;
        [Tooltip("[M6] Büyük Final gecesinde ara posta gemilerinden önce sessizlik (sn); amiral gemisi finalQuietSeconds")] [SerializeField] float finaleMailQuietSeconds = 45f;
        [Header("Güvenlik")]
        [Tooltip("Varsayılan: çalışan talep bu kadar sn sonra slotu bırakır")] [SerializeField] float defaultMaxRun = 300f;
        [Tooltip("Şafağa bu kadar sn kala kuyruk boşaltılır (yeni talep yok)")] [SerializeField] float noneBeforeDawn = 30f;

        readonly List<EventTicket> m_Queue = new List<EventTicket>();
        EventTicket m_Big;
        readonly List<EventTicket> m_Small = new List<EventTicket>(); // [TEMPO 0.15.5] birden çok küçük slot (oyuncu sayısıyla)
        float m_BigFreeAt, m_SmallFreeAt, m_LastStart = -999f, m_LastInstant = -999f;
        float m_Now;

        // ---------------------------------------------------------------- bilgi
        public EventTicket RunningBig => m_Big;
        public EventTicket RunningSmall => m_Small.Count > 0 ? m_Small[0] : null;
        public int RunningSmallCount => m_Small.Count;
        /// <summary>[TEMPO] Şu an yönetmen slotunda çalışan iş sayısı (büyük + küçük).</summary>
        public int RunningCount => (m_Big != null ? 1 : 0) + m_Small.Count;
        public int QueuedCount => m_Queue.Count;
        /// <summary>Şu an final öncesi sessizlikte mi?</summary>
        public static bool InFinalQuiet => Instance != null && Instance.ComputeFinalQuiet();

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

        static EventDirector Ensure()
        {
            if (Instance != null) return Instance;
            if (!IsServer) return null;
            var go = new GameObject("EventDirector");
            return go.AddComponent<EventDirector>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            NightManager.OnNightStartedServer += HandleReset;
            NightManager.OnNightEndedServer += HandleNightEnded;
            NightManager.OnRunResetServer += HandleReset;
        }

        void OnDisable()
        {
            NightManager.OnNightStartedServer -= HandleReset;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnRunResetServer -= HandleReset;
        }

        void HandleNightEnded(bool success) { LogTempoSummary(); HandleReset(); }

        void HandleReset()
        {
            foreach (var t in m_Queue) t.State = EventTicket.TicketState.Dropped;
            m_Queue.Clear();
            if (m_Big != null) m_Big.State = EventTicket.TicketState.Done;
            foreach (var s in m_Small) if (s != null) s.State = EventTicket.TicketState.Done;
            m_Big = null; m_Small.Clear();
            m_BigFreeAt = m_SmallFreeAt = 0f; m_LastStart = -999f; m_LastInstant = -999f;
            s_TempoStarts.Clear();
        }

        // ---------------------------------------------------------------- [TEMPO 0.15.5] ölçüm kancası (host log'u)
        static readonly List<float> s_TempoStarts = new List<float>();

        /// <summary>SUNUCU: bir "yapılacak iş" başladı → `[FENER] TEMPO: t=… olay=… (aktif N)`. Yönetmen dışı işler (bonus gemi,
        /// posta gemisi uyarısı) de buradan yazar. Gece özetinde sayılır.</summary>
        public static void LogTempo(string what)
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float t = nm.NightElapsed;
            s_TempoStarts.Add(t);
            int active = Instance != null ? Instance.RunningCount : 0;
            Debug.Log($"[FENER] TEMPO: t={t:F0} olay={what} (aktif {active})");
        }

        void LogTempoSummary()
        {
            if (s_TempoStarts.Count == 0) { Debug.Log("[FENER] TEMPO ÖZET: iş 0"); return; }
            s_TempoStarts.Sort();
            float sum = 0f, max = 0f;
            for (int i = 1; i < s_TempoStarts.Count; i++) { float g = s_TempoStarts[i] - s_TempoStarts[i - 1]; sum += g; if (g > max) max = g; }
            int n = s_TempoStarts.Count;
            float avg = n > 1 ? sum / (n - 1) : 0f;
            Debug.Log($"[FENER] TEMPO ÖZET: iş {n}, ilk t={s_TempoStarts[0]:F0}, ort boşluk {avg:F0} sn, en uzun {max:F0} sn");
        }

        // ---------------------------------------------------------------- API
        /// <summary>SUNUCU: talep aç. Kurallar izin veriyorsa start() hemen çağrılır, yoksa kuyruğa girer.
        /// isActive: talebin sürdüğünü söyler (false → biter). maxWait: kuyrukta en çok bekleme (≤0: yalnız şimdi).
        /// priority: büyük önce. allowInFinal: final sessizliğinde de açılabilir.</summary>
        public static EventTicket Request(EventKind kind, EventSize size, Func<bool> start, Func<bool> isActive = null,
            float maxWait = 180f, int priority = 0, Action onDropped = null, bool allowInFinal = false, float maxRun = -1f)
        {
            var t = new EventTicket
            {
                Kind = kind, Size = size, start = start, isActive = isActive, onDropped = onDropped,
                maxWait = maxWait, priority = priority, allowInFinal = allowInFinal, State = EventTicket.TicketState.Queued,
            };
            // [PLAYGROUND] kendiliğinden olay yok (F4 menüsünün zorla yolları yönetmeni zaten atlar)
            if (Suppress && !Bypass) { t.State = EventTicket.TicketState.Dropped; return t; }
            var d = Ensure();
            if (d == null || Bypass || size == EventSize.Instant)
            {
                // yönetmen yok (istemci / test sahnesi) ya da zorla: eski davranış
                bool ok = SafeStart(t);
                t.State = ok && d != null && size != EventSize.Instant ? EventTicket.TicketState.Running : EventTicket.TicketState.Done;
                if (t.IsRunning) d.Occupy(t, true);
                return t;
            }
            t.maxRun = maxRun > 0f ? maxRun : d.defaultMaxRun;
            // [TEMPO 0.15.5] kurulum uyarısı (yağ/yay/halat/tıkanma/boru) uyarıyı verdikten sonra slotu uzun tutmasın (iş sürer, slot boşalır)
            if (kind == EventKind.InstallWarning) t.maxRun = Mathf.Min(t.maxRun, Mathf.Max(10f, GameBalance.Current.tempoInstallWarningHold));
            t.queuedAt = d.m_Now;
            if (d.Allowed(t) && !d.HasHigherQueued(t)) { d.Begin(t); return t; }
            if (maxWait <= 0f) { t.State = EventTicket.TicketState.Dropped; return t; }
            d.m_Queue.Add(t);
            Debug.Log($"[FENER] Olay yönetmeni: {kind} ({size}) kuyruğa girdi (kuyruk {d.m_Queue.Count})");
            return t;
        }

        /// <summary>SUNUCU: şimdi başlayabiliyorsa başlat, yoksa hiç (kuyruk yok). Başladı mı?</summary>
        public static bool TryStartNow(EventKind kind, EventSize size, Func<bool> start, Func<bool> isActive = null, bool allowInFinal = false, float maxRun = -1f)
        {
            return Request(kind, size, start, isActive, 0f, 100, null, allowInFinal, maxRun).Started;
        }

        /// <summary>[M6] SUNUCU: SENARYO talebi (Büyük Final perdeleri). Zamanı senaryo belirler: sakin pencere / startGap / kuyruk yok,
        /// BÜYÜK slotu tutar; slotta başka büyük talep çalışıyorsa slotu bırakır (o sistem kendi işini sürdürür, yalnız yeni büyük talep açılmaz).
        /// Final sessizliğine (allowInFinal değilse), şafak sınırına ve Suppress'e uyar → o an olmazsa Dropped döner (çağıran sonra tekrar dener).</summary>
        public static EventTicket Scenario(EventKind kind, Func<bool> start, Func<bool> isActive = null, float maxRun = -1f, bool allowInFinal = false)
        {
            var t = new EventTicket
            {
                Kind = kind, Size = EventSize.Big, start = start, isActive = isActive,
                maxWait = 0f, priority = 1000, allowInFinal = allowInFinal, State = EventTicket.TicketState.Queued,
            };
            if (Suppress && !Bypass) { t.State = EventTicket.TicketState.Dropped; return t; }
            var d = Ensure();
            if (d == null || Bypass)
            {
                bool ok = SafeStart(t);
                t.State = ok && d != null ? EventTicket.TicketState.Running : EventTicket.TicketState.Done;
                if (t.IsRunning) d.Occupy(t, true);
                return t;
            }
            t.maxRun = maxRun > 0f ? maxRun : d.defaultMaxRun;
            t.queuedAt = d.m_Now;
            var nm = NightManager.Instance;
            if ((nm != null && nm.IsNight && nm.SecondsUntilDawn < d.noneBeforeDawn) || (!allowInFinal && d.ComputeFinalQuiet()))
            { t.State = EventTicket.TicketState.Dropped; return t; }
            bool started = SafeStart(t);
            if (!started) { t.State = EventTicket.TicketState.Done; return t; }
            if (d.m_Big != null && d.m_Big.IsRunning)
            {
                Debug.Log($"[FENER] Olay yönetmeni: senaryo {kind} için {d.m_Big.Kind} büyük slotu bıraktı");
                d.m_Big.State = EventTicket.TicketState.Done;
            }
            d.m_Big = null;
            d.Occupy(t, false);
            Debug.Log($"[FENER] Olay yönetmeni: SENARYO {kind} başladı");
            return t;
        }

        /// <summary>[M6] SUNUCU: önümüzdeki sn boyunca yeni BÜYÜK talep başlamasın (senaryo perdesine yer aç).</summary>
        public static void HoldBig(float seconds)
        {
            var d = Instance;
            if (d == null || seconds <= 0f) return;
            d.m_BigFreeAt = Mathf.Max(d.m_BigFreeAt, d.m_Now + seconds);
        }

        /// <summary>SUNUCU: anlık tehlike (şimşek, dev dalga) şimdi olabilir mi? true dönerse kaydedildi say.</summary>
        public static bool TryInstant(EventKind kind, bool allowInFinal = false)
        {
            if (Suppress && !Bypass) return false; // [PLAYGROUND]
            var d = Ensure();
            if (d == null || Bypass) return true;
            if (d.m_Now - d.m_LastInstant < d.instantGap) return false;
            if (d.m_Now - d.m_LastStart < d.instantAfterStart) return false;
            if (!allowInFinal && d.ComputeFinalQuiet()) return false;
            d.m_LastInstant = d.m_Now;
            return true;
        }

        /// <summary>Bu boyutta yeni bir talep şimdi başlayabilir mi (bilgi / sistem ön kontrolü)?</summary>
        public static bool CanStart(EventSize size, bool allowInFinal = false)
        {
            if (Suppress && !Bypass) return false; // [PLAYGROUND]
            var d = Instance;
            if (d == null || Bypass) return true;
            return d.Allowed(new EventTicket { Size = size, allowInFinal = allowInFinal });
        }

        // ---------------------------------------------------------------- iç
        static bool SafeStart(EventTicket t)
        {
            bool ok;
            if (t.start == null) ok = true;
            else
            {
                try { ok = t.start(); }
                catch (Exception e) { Debug.LogException(e); ok = false; }
            }
            t.Started = ok;
            return ok;
        }

        bool HasHigherQueued(EventTicket t)
        {
            foreach (var q in m_Queue) if (q.Size == t.Size && q.priority >= t.priority) return true;
            return false;
        }

        static int PlayerCount { get { var nm = NightManager.Instance; return nm != null ? Mathf.Max(1, nm.PlayerCount) : 1; } }

        bool Allowed(EventTicket t)
        {
            var nm = NightManager.Instance;
            var b = GameBalance.Current;
            if (nm != null && nm.IsNight && nm.SecondsUntilDawn < noneBeforeDawn) return false;
            if (!t.allowInFinal && ComputeFinalQuiet()) return false;
            if (m_Now - m_LastStart < b.tempoStartGap) return false;
            // [TEMPO 0.15.5] toplam yığılma sınırı (büyük + küçük): kaos ama boğulma değil
            if (t.Size != EventSize.Instant && RunningCount >= Mathf.Max(1, b.tempoMaxConcurrent)) return false;
            if (t.Size == EventSize.Big) return m_Big == null && m_Now >= m_BigFreeAt;
            // [TEMPO 0.15.5] küçük işler büyük olay sürerken de gelir; slot sayısı oyuncu sayısıyla artar
            if (t.Size == EventSize.Small) return m_Small.Count < b.TempoSmallSlots(PlayerCount) && m_Now >= m_SmallFreeAt;
            return true;
        }

        void Begin(EventTicket t)
        {
            m_Queue.Remove(t);
            bool ok = SafeStart(t);
            if (!ok) { t.State = EventTicket.TicketState.Done; return; }
            Occupy(t, false);
        }

        void Occupy(EventTicket t, bool forced)
        {
            t.State = EventTicket.TicketState.Running;
            t.startedAt = m_Now;
            if (t.maxRun <= 0f) t.maxRun = defaultMaxRun;
            m_LastStart = m_Now;
            // zorla başlayan da slotu tutar (doluysa eskisinin üstüne yazmaz: eskisi kendi bitişini bekler)
            if (t.Size == EventSize.Big) { if (m_Big == null || !forced) m_Big = t; }
            else if (t.Size == EventSize.Small) { if (!forced || m_Small.Count < GameBalance.Current.TempoSmallSlots(PlayerCount)) m_Small.Add(t); }
            Debug.Log($"[FENER] Olay yönetmeni: {t.Kind} ({t.Size}) BAŞLADI{(forced ? " (zorla)" : "")} @ {m_Now:F0}");
            LogTempo(t.Kind.ToString());
        }

        internal void EndInternal(EventTicket t)
        {
            if (t == null || t.IsFinished) return;
            if (t.IsQueued) { m_Queue.Remove(t); t.State = EventTicket.TicketState.Dropped; return; }
            t.State = EventTicket.TicketState.Done;
            var b = GameBalance.Current;
            float calm = 0f;
            if (t == m_Big)
            {
                // [TEMPO 0.15.5] sakin pencere yalnız BÜYÜK olaydan sonra yeni BÜYÜK olaya (nefes); küçük işlere kısa ara
                calm = BigCalmSeconds();
                m_Big = null;
                m_BigFreeAt = Mathf.Max(m_BigFreeAt, m_Now + calm);
                m_SmallFreeAt = Mathf.Max(m_SmallFreeAt, m_Now + b.tempoCrossGap);
            }
            else if (m_Small.Remove(t))
            {
                calm = SmallGapSeconds();
                m_SmallFreeAt = Mathf.Max(m_SmallFreeAt, m_Now + calm);
                m_BigFreeAt = Mathf.Max(m_BigFreeAt, m_Now + b.tempoCrossGap);
            }
            Debug.Log($"[FENER] Olay yönetmeni: {t.Kind} ({t.Size}) bitti → {calm:F0} sn ara");
        }

        static float PlayerLerp01 => Mathf.Clamp01((PlayerCount - 1) / 3f);

        float BigCalmSeconds()
        {
            var b = GameBalance.Current;
            float c = Mathf.Lerp(b.tempoBigCalmSolo, b.tempoBigCalmFull, PlayerLerp01) + UnityEngine.Random.Range(-b.tempoBigCalmJitter, b.tempoBigCalmJitter);
            return Mathf.Clamp(c, b.tempoBigCalmClamp.x, Mathf.Max(b.tempoBigCalmClamp.x, b.tempoBigCalmClamp.y));
        }

        float SmallGapSeconds()
        {
            var b = GameBalance.Current;
            return Mathf.Max(0f, Mathf.Lerp(b.tempoSmallGapSolo, b.tempoSmallGapFull, PlayerLerp01));
        }

        bool ComputeFinalQuiet()
        {
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return false;
            float el = nm.NightElapsed;
            bool finale = FinaleDirector.IsFinaleIndex(nm.NightIndex);
            foreach (var s in Ship.All)
            {
                if (s == null || !s.IsSpawned || !s.IsMail || s.PassElapsed <= 0f) continue;
                if (s.State != ShipState.Sailing) continue;
                float tail = s.WindowSeconds * 0.5f + finalTail; // [M6] amiral gemisinin penceresi daha uzun
                // [M6] Büyük Final: tam 2 dk sessizlik amiral gemisinden önce; ara posta gemileri kısa sessizlik (perdelere yer kalsın)
                float quiet = finale && !s.IsFlagship ? finaleMailQuietSeconds : finalQuietSeconds;
                float d = s.PassElapsed - el;
                if (d <= quiet && d >= -tail) return true;
            }
            return false;
        }

        void Update()
        {
            if (!IsServer) return;
            m_Now += Time.deltaTime;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;

            // çalışanlar: bitti mi?
            CheckRunning(m_Big);
            for (int i = m_Small.Count - 1; i >= 0; i--) if (i < m_Small.Count) CheckRunning(m_Small[i]);

            if (m_Queue.Count == 0) return;
            // eskiyenleri at
            for (int i = m_Queue.Count - 1; i >= 0; i--)
            {
                var q = m_Queue[i];
                if (q.IsFinished) { m_Queue.RemoveAt(i); continue; }
                if (m_Now - q.queuedAt > q.maxWait)
                {
                    m_Queue.RemoveAt(i);
                    q.State = EventTicket.TicketState.Dropped;
                    Debug.Log($"[FENER] Olay yönetmeni: {q.Kind} ({q.Size}) {q.maxWait:F0} sn bekledi, düştü");
                    try { q.onDropped?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
            // en öncelikli + en eski uygun talebi başlat (karede en çok bir)
            EventTicket best = null;
            foreach (var q in m_Queue)
            {
                if (!Allowed(q)) continue;
                if (best == null || q.priority > best.priority || (q.priority == best.priority && q.queuedAt < best.queuedAt)) best = q;
            }
            if (best != null) Begin(best);
        }

        void CheckRunning(EventTicket t)
        {
            if (t == null || !t.IsRunning) { if (t != null && t.IsFinished) Release(t); return; }
            float age = m_Now - t.startedAt;
            bool over = age > t.maxRun;
            if (!over && t.isActive != null && age > 0.5f)
            {
                try { over = !t.isActive(); } catch (Exception e) { Debug.LogException(e); over = true; }
            }
            if (over) EndInternal(t);
        }

        // dışarıdan End() ile kapanmış ama slotta duran ticket
        void Release(EventTicket t)
        {
            if (t == m_Big) m_Big = null;
            m_Small.Remove(t);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; Bypass = false; s_TempoStarts.Clear(); }
    }
}
