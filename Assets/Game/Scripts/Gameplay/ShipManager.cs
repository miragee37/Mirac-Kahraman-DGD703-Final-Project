// [M1] Posta gemisi yayı: gece başında ufukta belirir, bütün gece yaklaşır, finalde kayalıktan geçer (Gece 3: iki gemi).
// Gemi trafiği (SUNUCU): gece başına 2–4 küçük gemi, gecenin %6–%72'sine yayılır. Kontrol noktasında fener durumunu değerlendirir:
// yanık + dönüyor → selam (+40 akçe × kazanç çarpanı). Sönük/sıkışık → kaza. Sis düdüğü bozuk / cam isli → ek kaza riski.
using System.Collections.Generic;
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ShipManager : MonoBehaviour
    {
        public static ShipManager Instance { get; private set; }

        [Tooltip("Gemi rotası (deniz üzerinde sıralı noktalar, ShipRoutes/Main). Boşsa IslandAnchors.ShipRoute")]
        [SerializeField] Transform[] route;
        [Tooltip("Rota için noktaların ebeveyni (route boşsa çocukları kullanılır)")]
        [SerializeField] Transform routeParent;
        [Tooltip("Kontrol noktası (kayalık bölge önü). Boşsa rotanın kayalara en yakın noktası")]
        [SerializeField] Transform checkpoint;
        [Tooltip("Kazada geminin bindireceği kayalar. Boşsa IslandAnchors.ShipRocks")]
        [SerializeField] Transform rocks;
        [Tooltip("Kontrol noktası yarıçapı (m)")]
        [SerializeField] float checkpointRadius = 30f;
        [Tooltip("Gemiler gecenin bu aralığında doğar (0-1)")]
        [SerializeField] Vector2 spawnWindow = new Vector2(0.08f, 0.82f);
        [Tooltip("Sis düdüğü bozukken (fener yansa bile) kaza olasılığı")]
        [Range(0f, 1f)] [SerializeField] float fogHornCrashChance = 0.4f;
        [Tooltip("Cam isliyken (fener yansa bile) kaza olasılığı")]
        [Range(0f, 1f)] [SerializeField] float sootyCrashChance = 0.25f;
        [Tooltip("Gemi su seviyesi yüksekliği (m)")]
        [SerializeField] float shipY = 0f;

        /// <summary>Test: otomatik gemi zamanlaması.</summary>
        public bool AutoSchedule { get; set; } = true;
        /// <summary>[POSTA] Test: posta gemisini otomatik planla.</summary>
        public bool AutoMail { get; set; } = true;
        public float CheckpointRadius => checkpointRadius;

        // [M1] gecenin posta gemileri (geçiş anları, gece başından sn) ve durumları
        readonly List<float> m_MailPassTimes = new List<float>();
        readonly List<Ship> m_MailShips = new List<Ship>();
        bool m_MailSpawned, m_MailCrashed;
        int m_MailPassedCount;
        /// <summary>[M1] Bu gecenin posta gemisi geçiş anları (sunucu; test).</summary>
        public IReadOnlyList<float> MailPassTimes => m_MailPassTimes;

        readonly List<float> m_Schedule = new List<float>();
        readonly List<bool> m_ScheduleReverse = new List<bool>();
        GameObject m_ShipPrefabOverride;

        public GameObject ShipPrefab
        {
            get
            {
                if (m_ShipPrefabOverride != null) return m_ShipPrefabOverride;
                var sd = SpawnDirector.Instance;
                return sd != null && sd.Prefabs != null ? sd.Prefabs.ship : null;
            }
            set => m_ShipPrefabOverride = value;
        }

        // [M6] Büyük Final: amiral gemisinin geçiş anı (gece başından sn, -1 yok)
        float m_FlagshipPass = -1f;
        /// <summary>[M6] Bu gecenin amiral gemisi geçiş anı (sunucu; -1 yok).</summary>
        public float FlagshipPassTime => m_FlagshipPass;

        void Awake() { Instance = this; FinaleDirector.EnsureOn(gameObject); }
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

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening;

        void HandleNightStarted()
        {
            m_Schedule.Clear(); m_ScheduleReverse.Clear();
            m_MailPassTimes.Clear(); m_MailShips.Clear();
            m_MailSpawned = false; m_MailCrashed = false; m_MailPassedCount = 0; m_FlagshipPass = -1f;
            var b = GameBalance.Current;
            var nm = NightManager.Instance;
            float dur = nm != null ? nm.NightDuration : b.nightDurationSeconds;
            // [M1] posta gemisi yayı: gece başında ufukta belirir, gecenin finalinde (Gece 1–2: 16. dk ≈ 04:25) kayalıktan geçer.
            // Gece 3 / sonsuz mod: iki gemi, farklı yönlerden, ~2 dk arayla. Eski "00:30–04:30 rastgele" kuralı iptal.
            if (nm != null)
            {
                Vector2 f = b.GetMailPassFractions(nm.NightIndex);
                if (f.x > 0f) m_MailPassTimes.Add(Mathf.Clamp01(f.x) * dur);
                if (f.y > 0f) m_MailPassTimes.Add(Mathf.Clamp01(f.y) * dur);
                // [M6] Büyük Final: iki posta gemisinin ardından amiral gemisi (gecenin ~%88'i)
                if (FinaleDirector.IsFinaleIndex(nm.NightIndex) && b.finaleFlagshipFraction > 0f)
                {
                    m_FlagshipPass = Mathf.Clamp01(b.finaleFlagshipFraction) * dur;
                    m_MailPassTimes.Add(m_FlagshipPass);
                }
                m_MailPassTimes.Sort();
                if (AutoMail && m_MailPassTimes.Count > 0) nm.SetMailServer(nm.HourForElapsed(m_MailPassTimes[0]), MailState.Scheduled);
            }
            if (!AutoSchedule) return;
            // [M1] küçük bonus gemiler: 2–4 tane, gecenin %6–%72'sine yayılır, posta gemisi finaline karışmaz
            int n = Random.Range(b.shipsPerNightMin, b.shipsPerNightMax + 1);
            float a = spawnWindow.x, z = Mathf.Min(spawnWindow.y, 0.72f);
            float seg = (z - a) / Mathf.Max(1, n);
            for (int i = 0; i < n; i++)
            {
                float t = (a + seg * (i + Random.Range(0.15f, 0.85f))) * dur;
                bool clash = false;
                foreach (float mp in m_MailPassTimes) if (t > mp - 150f && t < mp + 40f) clash = true;
                if (clash) continue;
                m_Schedule.Add(t); m_ScheduleReverse.Add(Random.value < 0.4f);
            }
        }

        void HandleNightEnded(bool success)
        {
            m_Schedule.Clear(); m_ScheduleReverse.Clear(); m_MailPassTimes.Clear(); m_MailShips.Clear();
            if (!IsServer) return;
            var tmp = new List<Ship>(Ship.All);
            foreach (var s in tmp) if (s != null && s.IsSpawned) s.NetworkObject.Despawn(true);
        }

        void Update()
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float el = nm.NightElapsed;
            if (AutoMail && !m_MailSpawned && m_MailPassTimes.Count > 0 && el >= GameBalance.Current.mailAppearDelay) SpawnNightMailServer();
            // [TEMPO 0.15.5] ölçüm: posta gemisi uyarısı (geçişe mailWarnSeconds kala) bir "iş" sayılır
            if (m_TempoPrevEl > el) m_TempoPrevEl = -1f;
            float warn = GameBalance.Current.mailWarnSeconds;
            if (AutoMail) foreach (float mp in m_MailPassTimes) if (m_TempoPrevEl < mp - warn && el >= mp - warn) EventDirector.LogTempo("PostaGemisi");
            m_TempoPrevEl = el;
            if (m_Schedule.Count == 0) return;
            for (int i = m_Schedule.Count - 1; i >= 0; i--)
            {
                if (el < m_Schedule[i]) continue;
                bool rev = i < m_ScheduleReverse.Count && m_ScheduleReverse[i];
                m_Schedule.RemoveAt(i); if (i < m_ScheduleReverse.Count) m_ScheduleReverse.RemoveAt(i);
                SpawnShipServer(rev);
                EventDirector.LogTempo("BonusGemi"); // [TEMPO 0.15.5]
            }
        }
        float m_TempoPrevEl = -1f;

        /// <summary>[M1] SUNUCU: gecenin posta gemi(ler)ini ufukta çıkar + "ufukta" duyurusu.</summary>
        void SpawnNightMailServer()
        {
            m_MailSpawned = true;
            var nm = NightManager.Instance;
            if (nm == null) return;
            float now = nm.NightElapsed;
            int slot = 0;
            for (int i = 0; i < m_MailPassTimes.Count; i++)
            {
                bool flag = m_FlagshipPass > 0f && Mathf.Abs(m_MailPassTimes[i] - m_FlagshipPass) < 0.01f; // [M6]
                var s = SpawnMailArcServer(now, m_MailPassTimes[i], i % 2 == 1, flag);
                if (s != null) s.AnnouncesServer = i == 0;
                if (m_FlagshipPass > 0f) { int sl = flag ? 2 : Mathf.Min(slot++, 1); if (s != null) s.FinaleSlotServer = sl; FinaleDirector.RecordShipServer(sl, s != null ? FinaleDirector.ShipSailing : (byte)0); }
            }
            float hA = nm.HourForElapsed(m_MailPassTimes[0]);
            float hB = m_MailPassTimes.Count > 1 && m_FlagshipPass < 0f ? nm.HourForElapsed(m_MailPassTimes[1]) : -1f; // [M6] finalde duyuru yalnız 1. posta (amiral FinaleDirector'dan)
            nm.MailNoticeServer(0, hA, hB);
            Sfx.PlayNet("ship_horn", nm.LighthousePosition + Vector3.up * 30f);
            Debug.Log($"[FENER] Posta gemisi ufukta: {m_MailShips.Count} gemi, geçiş {NightManager.ClockTextForHour(hA)}{(hB > 0f ? " ve " + NightManager.ClockTextForHour(hB) : "")}");
        }

        /// <summary>[M1] SUNUCU: yay boyunca ilerleyen posta gemisi. reverse → rotanın öbür ucundan (Gece 3 ikinci gemi).</summary>
        public Ship SpawnMailArcServer(float startElapsed, float passElapsed, bool reverse) => SpawnMailArcServer(startElapsed, passElapsed, reverse, false);

        /// <summary>[M6] flagship → amiral gemisi (daha yavaş son yaklaşma, büyük görsel, uzun pencere).</summary>
        public Ship SpawnMailArcServer(float startElapsed, float passElapsed, bool reverse, bool flagship)
        {
            if (!IsServer) return null;
            var prefab = ShipPrefab;
            if (prefab == null) return null;
            var r = GetRoute();
            if (r.Length < 2) return null;
            if (reverse) System.Array.Reverse(r);
            Vector3 cp = GetCheckpoint(r);
            int ci = 0; float bd = float.MaxValue;
            for (int i = 0; i < r.Length; i++) { float d = (r[i] - cp).sqrMagnitude; if (d < bd) { bd = d; ci = i; } }
            // ufuk noktası: rota başından dışarı ve denize doğru (adadan uzağa)
            Vector3 outDir = r[0] - r[1]; outDir.y = 0f; outDir.Normalize();
            Vector3 sea = r[0]; sea.y = 0f; sea = sea.sqrMagnitude > 1f ? sea.normalized : Vector3.forward;
            Vector3 hdir = (outDir * 0.75f + sea * 0.65f).normalized;
            Vector3 horizon = r[0] + hdir * GameBalance.Current.mailHorizonDistance; horizon.y = shipY;
            var path = new Vector3[r.Length + 1];
            path[0] = horizon; for (int i = 0; i < r.Length; i++) path[i + 1] = r[i];
            Vector3 dir = path[1] - path[0]; dir.y = 0f;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, horizon, dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity);
            if (no == null) return null;
            var ship = no.GetComponent<Ship>();
            if (ship == null) { no.Despawn(true); return null; }
            ship.InitServer(this, path, path[ci + 1], RockPoint);
            var bal = GameBalance.Current;
            float spd = flagship ? bal.mailShipSpeed * Mathf.Clamp(bal.flagshipSpeedFactor, 0.2f, 1f) : bal.mailShipSpeed;
            ship.SetMailServer(spd);
            if (flagship) ship.SetFlagshipServer();
            ship.InitMailArcServer(path, 1, ci + 1, startElapsed, passElapsed, spd);
            m_MailShips.Add(ship);
            return ship;
        }

        /// <summary>[M1] Yarı yol duyurusu (duyuran gemi çağırır).</summary>
        public void OnMailHalfwayServer(Ship ship)
        {
            var nm = NightManager.Instance;
            if (nm == null || m_MailPassTimes.Count == 0) return;
            float hA = nm.HourForElapsed(m_MailPassTimes[0]);
            float hB = m_MailPassTimes.Count > 1 && m_FlagshipPass < 0f ? nm.HourForElapsed(m_MailPassTimes[1]) : -1f;
            nm.MailNoticeServer(1, hA, hB);
            Debug.Log("[FENER] Posta gemisi yarı yolda");
        }

        // ---------------------------------------------------------------- rota
        public Vector3[] GetRoute()
        {
            var pts = new List<Vector3>();
            if (route != null) foreach (var t in route) if (t != null) pts.Add(t.position);
            if (pts.Count < 2 && routeParent != null) { pts.Clear(); foreach (Transform c in routeParent) pts.Add(c.position); }
            if (pts.Count < 2) { var go = GameObject.Find("ShipRoutes/Main"); if (go != null) { pts.Clear(); foreach (Transform c in go.transform) pts.Add(c.position); } }
            if (pts.Count < 2) { pts.Clear(); pts.AddRange(IslandAnchors.ShipRoute); }
            for (int i = 0; i < pts.Count; i++) { var p = pts[i]; p.y = shipY; pts[i] = p; }
            return pts.ToArray();
        }

        public Vector3 RockPoint => rocks != null ? rocks.position : IslandAnchors.ShipRocks;

        public Vector3 GetCheckpoint(Vector3[] r)
        {
            if (checkpoint != null) return checkpoint.position;
            Vector3 rp = RockPoint; Vector3 best = r[0]; float bd = float.MaxValue;
            foreach (var p in r) { float d = Vector3.Distance(p, rp); if (d < bd) { bd = d; best = p; } }
            return best;
        }

        /// <summary>SUNUCU: yeni gemi çıkar (rotanın başından).</summary>
        public Ship SpawnShipServer() => SpawnShipServer(false);

        /// <summary>SUNUCU: yeni küçük gemi çıkar (reverse → rotanın öbür ucundan).</summary>
        public Ship SpawnShipServer(bool reverse)
        {
            if (!IsServer) return null;
            var prefab = ShipPrefab;
            if (prefab == null) return null;
            var r = GetRoute();
            if (r.Length < 2) return null;
            if (reverse) System.Array.Reverse(r);
            Vector3 dir = r[1] - r[0]; dir.y = 0f;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, r[0], dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir) : Quaternion.identity);
            if (no == null) return null;
            var ship = no.GetComponent<Ship>();
            if (ship == null) { no.Despawn(true); return null; }
            ship.InitServer(this, r, GetCheckpoint(r), RockPoint);
            return ship;
        }

        /// <summary>SUNUCU: gemi kontrol noktasında. true → kaza.</summary>
        public bool EvaluateServer(Ship ship)
        {
            var nm = NightManager.Instance;
            var lh = Lighthouse.Instance;
            bool functional = lh != null ? lh.IsBeamFunctional : (nm != null && nm.LampOn);
            if (!functional) return true;
            float risk = 1f;
            if (Breakdown.IsTypeActive(BreakdownType.FogHornBroken)) risk *= 1f - fogHornCrashChance;
            if (!FogManager.HornOkForPass) risk *= 1f - fogHornCrashChance; // [M3] sisli gecede düdük susuyorsa küçük gemiler de risk altında
            if (Breakdown.IsTypeActive(BreakdownType.SootyLens)) risk *= 1f - sootyCrashChance;
            if (Random.value > risk)
            {
                if (nm != null) nm.BroadcastToast(Loc.Pack("toast.shipLost"), ToastKind.Danger);
                return true;
            }
            int bonus = Mathf.RoundToInt(GameBalance.Current.shipSaluteBonus * (nm != null ? nm.EarningsMultiplier : 1f));
            if (nm != null)
            {
                nm.RecordShipServer(true);
                nm.AddEarningsServer(bonus, ulong.MaxValue, false);
                nm.BroadcastToast(Loc.Pack("toast.shipSalute", bonus), ToastKind.Good);
                nm.ShowFloatingTextServer(ship.transform.position + Vector3.up * 12f, Loc.Pack("fx.plus", bonus), new Color(1f, 0.82f, 0.35f));
            }
            Sfx.PlayNet(ship.HornId, ship.transform.position);
            ship.SaluteServer(bonus);
            return false;
        }

        /// <summary>[POSTA] SUNUCU: posta gemisini şimdi çıkar (test de kullanır).</summary>
        public Ship SpawnMailServer()
        {
            // [M1] eski test kancası: şimdiden 90 sn sonra geçecek kısa bir yay
            var nm = NightManager.Instance;
            if (nm == null) return null;
            float now = nm.NightElapsed;
            if (m_MailPassTimes.Count == 0) m_MailPassTimes.Add(now + 90f);
            var ship = SpawnMailArcServer(now, now + 90f, false);
            if (ship == null) return null;
            ship.AnnouncesServer = true;
            m_MailSpawned = true;
            nm.SetMailServer(nm.HourForElapsed(now + 90f), MailState.Scheduled);
            Debug.Log("[FENER] Posta gemisi yola çıktı (test)");
            return ship;
        }

        /// <summary>[M6] SUNUCU test (Playground F4): amiral gemisini şimdi çağır — lead sn sonra kayalıktan geçer.</summary>
        public Ship SpawnFlagshipServer(float lead = 120f)
        {
            var nm = NightManager.Instance;
            if (nm == null || !IsServer) return null;
            float now = nm.NightElapsed;
            var ship = SpawnMailArcServer(now, now + lead, false, true);
            if (ship == null) return null;
            ship.AnnouncesServer = false;
            ship.FinaleSlotServer = 2;
            m_MailPassTimes.Add(now + lead); m_MailPassTimes.Sort();
            m_MailSpawned = true;
            FinaleDirector.RecordShipServer(2, FinaleDirector.ShipSailing);
            if (nm.Mail != MailState.Crashed) nm.SetMailServer(nm.HourForElapsed(now + lead), MailState.Scheduled);
            FinaleDirector.AnnounceFlagshipServer(nm.HourForElapsed(now + lead));
            Debug.Log("[FENER] Amiral gemisi yola çıktı (test)");
            return ship;
        }

        public void OnMailPassedServer(Ship ship)
        {
            var nm = NightManager.Instance; var b = GameBalance.Current;
            if (nm == null) return;
            bool flag = ship != null && ship.IsFlagship; // [M6]
            int reward = Mathf.RoundToInt((flag ? b.flagshipReward : b.mailShipReward) * nm.EarningsMultiplier);
            if (ship != null) FinaleDirector.RecordShipServer(ship.FinaleSlotServer, FinaleDirector.ShipPassed);
            m_MailPassedCount++;
            // [M1] iki gemili gecede: diğeri hâlâ yoldaysa hedef ona geçer; bir gemi battıysa gece "battı" kalır
            float nextHour = -1f;
            foreach (var s in m_MailShips) if (s != null && s != ship && s.IsSpawned && s.State == ShipState.Sailing && s.PassElapsed > nm.NightElapsed - 1f) { float h = nm.HourForElapsed(s.PassElapsed); if (nextHour < 0f || h < nextHour) nextHour = h; }
            if (m_MailCrashed) { }
            else if (nextHour > 0f) nm.SetMailServer(nextHour, MailState.Scheduled);
            else nm.SetMailServer(-1f, MailState.Passed);
            nm.RecordShipServer(true);
            nm.AddEarningsServer(reward, ulong.MaxValue, false);
            nm.BroadcastToast(Loc.Pack(flag ? "fin.flagPassed" : "mail.passed", reward), ToastKind.Good);
            nm.ShowFloatingTextServer(ship.transform.position + Vector3.up * 14f, Loc.Pack("fx.plus", reward), new Color(1f, 0.82f, 0.35f));
            Sfx.PlayNet(ship.HornId, ship.transform.position); // [Ses M4–M6] amiralde derin düdük
            ship.SaluteServer(reward);
            Debug.Log($"[FENER] Posta gemisi GEÇTİ (+{reward})");
        }

        public void OnMailCrashServer(Ship ship)
        {
            var nm = NightManager.Instance;
            if (nm == null) return;
            m_MailCrashed = true;
            nm.SetMailServer(-1f, MailState.Crashed);
            bool flag = ship != null && ship.IsFlagship; // [M6]
            if (ship != null) FinaleDirector.RecordShipServer(ship.FinaleSlotServer, FinaleDirector.ShipCrashed);
            nm.BroadcastToast(Loc.Pack(flag ? "fin.flagCrashed" : "mail.crashed"), ToastKind.Danger);
            Debug.Log("[FENER] Posta gemisi KAYALARA BİNİYOR (gece başarısız sayılacak)");
        }

        /// <summary>SUNUCU: gemi kayalara bindi → enkaz.</summary>
        public void OnShipWreckedServer(Ship ship)
        {
            var nm = NightManager.Instance;
            var b = GameBalance.Current;
            if (nm != null)
            {
                nm.RecordShipServer(false);
                nm.BroadcastToast(Loc.Pack("toast.shipCrash"), ToastKind.Danger);
                nm.GrantAchievementAllServer(Achievements.ShipCrash);
            }
            int n = Random.Range(b.wreckItemsMin, b.wreckItemsMax + 1);
            if (SpawnDirector.Instance != null) SpawnDirector.Instance.SpawnWreckLootServer(n);
        }
    }
}
