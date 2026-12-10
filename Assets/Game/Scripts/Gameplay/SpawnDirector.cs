// Gece başına tohumlu yerleşim (SUNUCU): yakıt bidonu/varili, değerli eşyalar, hortlaklar (kademeli + gece yarısı +1), yengeç, martı,
// Bekçi Kuşu; kulübe rafına aletler. Gece bitince artıklar silinir, aletler rafa döner. Noktalar SpawnPoints/... gruplarından okunur.
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class SpawnDirector : MonoBehaviour
    {
        public static SpawnDirector Instance { get; private set; }

        [Tooltip("Doğurulacak ağ prefab'ları (builder doldurur)")]
        [SerializeField] GameplayPrefabs prefabs;

        [Header("Doğum noktası grupları (çocukları kullanılır). Boşsa SpawnPoints/<Ad> aranır, o da yoksa ada çevresinden rastgele.")]
        [Tooltip("SpawnPoints/Fuel")] [SerializeField] Transform fuelPoints;
        [Tooltip("SpawnPoints/Valuables")] [SerializeField] Transform valuablePoints;
        [Tooltip("SpawnPoints/Wraiths")] [SerializeField] Transform wraithPoints;
        [Tooltip("SpawnPoints/Crabs")] [SerializeField] Transform crabPoints;
        [Tooltip("SpawnPoints/Gulls (martıların döndüğü merkezler, isteğe bağlı)")] [SerializeField] Transform gullPoints;
        [Tooltip("SpawnPoints/Tools (kulübedeki aletlik rafı)")] [SerializeField] Transform toolPoints;
        [Tooltip("SpawnPoints/WreckBeach (gemi kazası enkazı)")] [SerializeField] Transform wreckBeachPoints;

        [Header("Yakıt")]
        [Tooltip("Yakıt doğumlarının varil olma olasılığı (2+ oyuncu)")]
        [Range(0f, 1f)] [SerializeField] float barrelChance = 0.25f;
        [Tooltip("Tek kişide varil olasılığı (tek kişi varili yavaşça sürükler)")]
        [Range(0f, 1f)] [SerializeField] float soloBarrelChance = 0.1f;

        [Header("Düşmanlar")]
        [Tooltip("İlk hortlağın doğma zamanı aralığı (gece başından sn)")]
        [SerializeField] Vector2 firstWraithDelay = new Vector2(25f, 40f);
        [Tooltip("Sonraki hortlaklar arası ortalama süre (sn)")]
        [SerializeField] float wraithStagger = 35f;
        [Tooltip("Hortlak hiçbir canlı oyuncuya bundan yakın doğmaz (m)")]
        [SerializeField] float minWraithSpawnDistance = 32f;
        [Tooltip("Kaç gecede bir hortlak sayısı +1 artar")]
        [SerializeField] int nightsPerExtraWraith = 2;
        [Tooltip("Yengeç: temel sayı")] [SerializeField] int crabsBase = 2;
        [Tooltip("Yengeç: gece başına artış")] [SerializeField] float crabsPerNight = 0.5f;
        [Tooltip("Yengeç: en fazla")] [SerializeField] int crabsMax = 6;
        [Tooltip("Martı: temel sayı (oyuncu sayısıyla artar)")] [SerializeField] int gullsBase = 1;
        [Tooltip("Martı: en fazla (istila dahil)")] [SerializeField] int gullsMax = 9;

        [Header("Yerleşim")]
        [Tooltip("Aynı nokta tekrar kullanılınca rastgele kayma (m)")]
        [SerializeField] float reuseJitter = 1.4f;
        [Tooltip("Nokta yoksa adanın merkezinden rastgele yarıçap (m)")]
        [SerializeField] float fallbackIslandRadius = 70f;
        [Tooltip("Zemin raycast katmanları")]
        [SerializeField] LayerMask groundMask = (1 << Layers.Default) | (1 << Layers.Environment);

        /// <summary>Test: düşmanları otomatik doğur.</summary>
        public bool AutoSpawnEnemies { get; set; } = true;
        /// <summary>Test: eşya/yakıt otomatik doğsun.</summary>
        public bool AutoSpawnItems { get; set; } = true;
        public GameplayPrefabs Prefabs { get => prefabs; set => prefabs = value; }

        readonly List<NetworkObject> m_NightObjects = new List<NetworkObject>();
        readonly List<float> m_WraithSchedule = new List<float>();
        System.Random m_Rng = new System.Random(1);
        int m_WraithTarget;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void OnEnable()
        {
            NightManager.OnNightStartedServer += HandleNightStarted;
            NightManager.OnNightEndedServer += HandleNightEnded;
            NightManager.OnHubStartedServer += HandleHub;
            NightManager.OnMidnightServer += HandleMidnight;
            PlayerController.OnPlayerSpawned += HandlePlayerSpawned;
        }

        void OnDisable()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnHubStartedServer -= HandleHub;
            NightManager.OnMidnightServer -= HandleMidnight;
            PlayerController.OnPlayerSpawned -= HandlePlayerSpawned;
        }

        static bool IsServer => NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening;

        // ---------------------------------------------------------------- olaylar
        void HandleNightStarted()
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null) return;
            m_Rng = new System.Random(nm.NightSeed);
            int pc = nm.PlayerCount;
            var b = GameBalance.Current;

            m_WaveAt = -1f;
            if (AutoSpawnItems)
            {
                // [M1] 20–25 dk'lık gece: eşya/yakıt sayısı süreyle ölçeklenir (10 dk referans). %60'ı gece başında,
                // kalanı gecenin ~%42'sinde ikinci dalga ("gelgit") olarak gelir — erken her şey toplanıp gece boşalmasın.
                float f = b.SpawnDurationFactor(nm.NightDuration);
                int valTotal = Mathf.RoundToInt(b.GetValuableCount(pc) * f);
                int fuelTotal = Mathf.RoundToInt(FuelCount(pc, nm.ActiveModifier) * f);
                int val1 = f > 1.2f ? Mathf.CeilToInt(valTotal * 0.6f) : valTotal;
                int fuel1 = f > 1.2f ? Mathf.CeilToInt(fuelTotal * 0.6f) : fuelTotal;
                SpawnFuel(pc, fuel1, 0);
                SpawnValuables(val1, nm.NightIndex, 0);
                m_WaveVal = valTotal - val1; m_WaveFuel = fuelTotal - fuel1; m_WaveValOffset = val1; m_WaveFuelOffset = fuel1; m_WavePc = pc;
                if (m_WaveVal > 0 || m_WaveFuel > 0) m_WaveAt = nm.NightDuration * 0.42f;
            }

            m_WraithSchedule.Clear();
            m_WraithTarget = WraithTargetCount(nm.NightIndex, pc, nm.ActiveModifier);
            if (AutoSpawnEnemies)
            {
                if (!Playground.IsActive) // [0.15.1] Playground'da canavar yok (hortlak + yengeç); martılar düdük denemesi için kalır
                {
                    float t = Range(firstWraithDelay.x, firstWraithDelay.y);
                    for (int i = 0; i < m_WraithTarget; i++) { m_WraithSchedule.Add(t); t += wraithStagger * Range(0.7f, 1.3f); }
                    SpawnCrabs(nm.NightIndex, pc);
                }
                SpawnGulls(pc, nm.ActiveModifier);
            }
            if (b.IsKeeperBirdFree(pc) || nm.HasUpgrade(UpgradeType.KeeperBird)) SpawnKeeperBird();
        }

        void HandleMidnight()
        {
            if (!IsServer || !AutoSpawnEnemies) return;
            var nm = NightManager.Instance;
            int extra = GameBalance.Current.wraithExtraAfterMidnight;
            float now = nm != null ? nm.NightElapsed : 0f;
            for (int i = 0; i < extra; i++) m_WraithSchedule.Add(now + 4f + i * 8f);
            if (nm != null) nm.BroadcastToast(Loc.Pack("toast.midnight"), ToastKind.Warning);
        }

        void HandleNightEnded(bool success)
        {
            if (!IsServer) return;
            m_WraithSchedule.Clear();
            CleanupNightServer();
        }

        void HandleHub()
        {
            if (!IsServer) return;
            EnsureToolsServer();
        }

        void HandlePlayerSpawned(PlayerController p)
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase == GamePhase.Hub) EnsureToolsServer();
            // [QA FIX] Gece ortası katılan: rafta boş fener yoksa yeni bir fener doğrudan eline verilir.
            else if (nm != null && nm.IsNight && p != null) StartCoroutine(GiveLateJoinerLantern(p));
        }

        System.Collections.IEnumerator GiveLateJoinerLantern(PlayerController p)
        {
            yield return new WaitForSeconds(2f); // doğum ışınlaması otursun
            if (!IsServer || p == null || !p.IsSpawned || p.Inventory == null || p.IsGhost) yield break;
            if (p.Inventory.FindTool<Lantern>() != null) yield break;
            Lantern free = null;
            foreach (var t in ToolItem.All)
                if (t is Lantern l && l.IsSpawned && !l.IsHeld && Vector3.Distance(l.transform.position, IslandAnchors.CabinToolShelf) < 4f) { free = l; break; }
            if (free == null && prefabs != null && prefabs.lantern != null)
            {
                var no = SpawnNetworkPrefab(prefabs.lantern, p.transform.position + Vector3.up * 1.2f, Quaternion.identity);
                if (no != null) free = no.GetComponent<Lantern>();
                yield return null;
            }
            if (free != null && p != null && p.IsSpawned)
            {
                bool ok = p.Inventory.TryAddServer(free);
                Debug.Log($"[FENER] Gece ortası katılana fener verildi: {p.OwnerClientId} → {ok}");
            }
        }

        // [M1] ikinci eşya/yakıt dalgası
        float m_WaveAt = -1f; int m_WaveVal, m_WaveFuel, m_WaveValOffset, m_WaveFuelOffset, m_WavePc = 1;

        void Update()
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return;
            float el = nm.NightElapsed;
            if (m_WaveAt > 0f && el >= m_WaveAt)
            {
                m_WaveAt = -1f;
                if (m_Rng == null) m_Rng = new System.Random(nm.NightSeed ^ 0x77);
                SpawnFuel(m_WavePc, m_WaveFuel, m_WaveFuelOffset);
                SpawnValuables(m_WaveVal, nm.NightIndex, m_WaveValOffset);
                nm.BroadcastToast(Loc.Pack("toast.tideLoot"), ToastKind.Info);
                Debug.Log($"[FENER] İkinci dalga: {m_WaveVal} eşya, {m_WaveFuel} yakıt");
            }
            if (m_WraithSchedule.Count == 0) return;
            for (int i = m_WraithSchedule.Count - 1; i >= 0; i--)
            {
                if (el < m_WraithSchedule[i]) continue;
                m_WraithSchedule.RemoveAt(i);
                SpawnWraithServer();
            }
        }

        // ---------------------------------------------------------------- sayılar
        public int WraithTargetCount(int nightIndex, int playerCount, ModifierType mod)
        {
            var b = GameBalance.Current;
            int n = b.GetWraithCountNight1(playerCount) + (nightsPerExtraWraith > 0 ? nightIndex / nightsPerExtraWraith : 0);
            n = Mathf.Min(n, b.wraithMax);
            if (mod == ModifierType.ThickFog) n += b.modThickFogWraiths;
            return Mathf.Max(0, n);
        }

        // ---------------------------------------------------------------- doğurma
        static int FuelCount(int pc, ModifierType mod)
        {
            var b = GameBalance.Current;
            return Mathf.RoundToInt(b.GetFuelCanCount(pc) * (mod == ModifierType.PlentyFuel ? b.modPlentyFuel : 1f));
        }

        void SpawnFuel(int pc, int count, int offset)
        {
            if (prefabs == null || prefabs.fuelCan == null || count <= 0) return;
            var pts = GetPoints(fuelPoints, "Fuel", PointKind.Fuel);
            float bc = pc <= 1 ? soloBarrelChance : barrelChance;
            for (int i = 0; i < count; i++)
            {
                var prefab = prefabs.fuelBarrel != null && m_Rng.NextDouble() < bc ? prefabs.fuelBarrel : prefabs.fuelCan;
                SpawnTracked(prefab, PickPoint(pts, offset + i) + Vector3.up * 0.4f, RandomYaw());
            }
        }

        void SpawnValuables(int count, int night, int offset = 0)
        {
            if (prefabs == null) return;
            var pts = GetPoints(valuablePoints, "Valuables", PointKind.Valuable);
            for (int i = 0; i < count; i++)
            {
                var prefab = prefabs.PickValuable(night, m_Rng, false);
                if (prefab == null) return;
                SpawnTracked(prefab, PickPoint(pts, offset + i) + Vector3.up * 0.35f, RandomYaw());
            }
        }

        /// <summary>SUNUCU: gemi kazası enkazını Enkaz Kumsalı'na saçar.</summary>
        public List<NetworkObject> SpawnWreckLootServer(int count)
        {
            var list = new List<NetworkObject>();
            if (!IsServer || prefabs == null) return list;
            var nm = NightManager.Instance;
            int night = nm != null ? nm.NightIndex : 0;
            var pts = GetPoints(wreckBeachPoints, "WreckBeach", PointKind.Wreck);
            int start = m_Rng.Next(0, Mathf.Max(1, pts.Count));
            for (int i = 0; i < count; i++)
            {
                var prefab = prefabs.PickValuable(night, m_Rng, true);
                if (prefab == null) break;
                Vector3 p = PickPoint(pts, start + i) + Vector3.up * 1.2f;
                var no = SpawnTracked(prefab, p, RandomYaw());
                if (no != null)
                {
                    list.Add(no);
                    var g = no.GetComponent<Grabbable>();
                    if (g != null) { g.MarkEnvPushServer(); g.AddImpulseServer(new Vector3(Range(-1f, 1f), 1.5f, Range(-1f, 1f)) * g.Mass, null); }
                }
            }
            return list;
        }

        void SpawnCrabs(int night, int pc)
        {
            if (prefabs == null || prefabs.crab == null) return;
            int n = Mathf.Min(crabsMax, crabsBase + Mathf.FloorToInt(night * crabsPerNight) + (pc > 2 ? 1 : 0));
            var pts = GetPoints(crabPoints, "Crabs", PointKind.Crab);
            for (int i = 0; i < n; i++)
            {
                var no = SpawnTracked(prefabs.crab, PickPoint(pts, i) + Vector3.up * 0.2f, RandomYaw());
                if (no != null) { var c = no.GetComponent<Crab>(); if (c != null) c.SetHomeServer(no.transform.position); }
            }
        }

        void SpawnGulls(int pc, ModifierType mod)
        {
            if (prefabs == null || prefabs.seagull == null) return;
            int n = gullsBase + pc / 2;
            if (mod == ModifierType.GullInvasion) n *= Mathf.Max(1, GameBalance.Current.modGullInvasionCount);
            n = Mathf.Min(n, gullsMax);
            var pts = GetPoints(gullPoints, "Gulls", PointKind.Gull);
            for (int i = 0; i < n; i++)
            {
                Vector3 c = PickPoint(pts, i);
                var no = SpawnTracked(prefabs.seagull, c + Vector3.up * 14f, RandomYaw());
                if (no != null) { var g = no.GetComponent<Seagull>(); if (g != null) g.SetHomeServer(c, (float)m_Rng.NextDouble() * 360f); }
            }
        }

        void SpawnKeeperBird()
        {
            if (prefabs == null || prefabs.keeperBird == null) return;
            PlayerController target = null;
            foreach (var p in PlayerController.All) if (p != null && !p.IsGhost) { target = p; break; }
            Vector3 pos = target != null ? target.transform.position + Vector3.up * 2.5f : IslandAnchors.CabinDoor + Vector3.up * 2.5f;
            var no = SpawnTracked(prefabs.keeperBird, pos, Quaternion.identity);
            if (no != null && target != null) { var kb = no.GetComponent<KeeperBird>(); if (kb != null) kb.SetFollowTargetServer(target.OwnerClientId); }
        }

        /// <summary>SUNUCU: bir hortlak doğur (canlılardan uzak bir noktada).</summary>
        public FogWraith SpawnWraithServer()
        {
            if (!IsServer || prefabs == null || prefabs.fogWraith == null) return null;
            if (Playground.IsActive) return null; // [0.15.1] Playground'da hortlak yok (tutulma/sis dalgası dahil)
            Vector3 p = FindWraithSpawn(minWraithSpawnDistance);
            var no = SpawnTracked(prefabs.fogWraith, p, RandomYaw());
            return no != null ? no.GetComponent<FogWraith>() : null;
        }

        /// <summary>Canlı oyunculardan en az minDist uzak, güvenli bölge dışı hortlak doğum noktası.</summary>
        public Vector3 FindWraithSpawn(float minDist)
        {
            var pts = GetPoints(wraithPoints, "Wraiths", PointKind.Wraith);
            var valid = new List<Vector3>();
            Vector3 best = pts.Count > 0 ? pts[0] : Vector3.zero; float bestD = -1f;
            foreach (var p in pts)
            {
                if (SafeZone.IsSafeFromWraiths(p)) continue;
                float d = MinDistToLiving(p);
                if (d >= minDist) valid.Add(p);
                if (d > bestD) { bestD = d; best = p; }
            }
            if (valid.Count > 0) return valid[m_Rng.Next(0, valid.Count)];
            return best;
        }

        static float MinDistToLiving(Vector3 p)
        {
            float m = float.MaxValue;
            foreach (var pc in PlayerController.All)
                if (pc != null && !pc.IsGhost) m = Mathf.Min(m, Vector3.Distance(pc.transform.position, p));
            return m;
        }

        NetworkObject SpawnTracked(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var no = SpawnNetworkPrefab(prefab, pos, rot);
            if (no != null) m_NightObjects.Add(no);
            return no;
        }

        /// <summary>SUNUCU: prefab'ı doğurup ağda yayınlar (NetworkObject yoksa uyarır).</summary>
        public static NetworkObject SpawnNetworkPrefab(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            if (prefab == null || !IsServer) return null;
            if (prefab.GetComponent<NetworkObject>() == null) { Debug.LogWarning($"[FENER] '{prefab.name}' prefab'ında NetworkObject yok, doğurulamadı."); return null; }
            var go = Instantiate(prefab, pos, rot);
            var no = go.GetComponent<NetworkObject>();
            try { no.Spawn(true); }
            catch (System.Exception e) { Debug.LogWarning($"[FENER] '{prefab.name}' doğurulamadı (NetworkManager prefab listesinde mi?): {e.Message}"); Destroy(go); return null; }
            return no;
        }

        // ---------------------------------------------------------------- temizlik / aletler
        /// <summary>SUNUCU: gece artıklarını sil (düşman, yakıt, değerli eşya), aletleri rafa döndür.</summary>
        public void CleanupNightServer()
        {
            if (!IsServer) return;
            foreach (var no in m_NightObjects) Despawn(no);
            m_NightObjects.Clear();
            // Sahneye elle konmuş / başka yoldan doğmuş artıklar
            var tmp = new List<NetworkObject>();
            foreach (var g in Grabbable.All)
                if (g != null && g.IsSpawned && (g.GetComponent<ValuableItem>() != null || g.GetComponent<FuelContainer>() != null || g.GetComponent<Firewood>() != null)) tmp.Add(g.NetworkObject);
            foreach (var w in FogWraith.All) if (w != null) tmp.Add(w.NetworkObject);
            foreach (var s in Seagull.All) if (s != null) { s.ReleaseItemServer(); tmp.Add(s.NetworkObject); }
            foreach (var c in Crab.All) if (c != null) tmp.Add(c.NetworkObject);
            foreach (var k in KeeperBird.All) if (k != null) tmp.Add(k.NetworkObject);
            foreach (var no in tmp) Despawn(no);
        }

        static void Despawn(NetworkObject no)
        {
            if (no == null || !no.IsSpawned) return;
            var g = no.GetComponent<Grabbable>();
            if (g != null) g.ReleaseAllServer();
            try { no.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Despawn: " + e.Message); }
        }

        /// <summary>SUNUCU: raf için eksik aletleri doğurur, yerdeki aletleri rafa döndürür, fenerleri şarj eder.</summary>
        public void EnsureToolsServer()
        {
            if (!IsServer || prefabs == null) return;
            // [LEFTOVERS] yük arabası ambar kapısının önünde (kalıcı, gece temizliğine girmez)
            HandCart.EnsureServer(prefabs.handCart, IslandAnchors.BarnDoor + new Vector3(-2.5f, 0.35f, 2.2f), 90f);
            var b = GameBalance.Current;
            var nm = NightManager.Instance;
            int pc = nm != null ? nm.PlayerCount : Mathf.Max(1, PlayerController.All.Count);
            var rack = GetPoints(toolPoints, "Tools", PointKind.Tool);
            int slot = 0;

            int lanterns = 0, wrenches = 0, flares = 0;
            var despawn = new List<NetworkObject>();
            var loose = new List<ToolItem>();
            foreach (var t in ToolItem.All)
            {
                if (t == null || !t.IsSpawned) continue;
                if (t is Fener.Items.Skewer) { despawn.Add(t.NetworkObject); continue; } // [ŞİŞ] rafa konmaz, silinir
                if (t is SwingTool) continue; // [M3] kazma/balta: bodrum rafı (Cellar.EnsureToolsServer)
                if (t is Lantern l) { lanterns++; l.RechargeFullServer(); l.SetOnServer(false); }
                else if (t is Wrench) wrenches++;
                else if (t is Fener.Items.Flare f)
                {
                    if (f.IsLit || f.IsSpent) { despawn.Add(f.NetworkObject); continue; }
                    flares++;
                }
                if (!t.IsHeld) loose.Add(t);
            }
            foreach (var no in despawn) Despawn(no);
            foreach (var t in loose) { t.DropServer(RackPoint(rack, slot++), RackRotation(rack, slot), Vector3.zero); }

            int wantFlares = b.flaresPerPlayer * pc + (nm != null && nm.HasUpgrade(UpgradeType.FlarePack) ? b.upgradeFlarePackCount : 0);
            for (int i = lanterns; i < Mathf.Max(1, pc); i++) SpawnNetworkPrefab(prefabs.lantern, RackPoint(rack, slot++), RackRotation(rack, slot));
            for (int i = wrenches; i < b.wrenchesPerNight; i++) SpawnNetworkPrefab(prefabs.wrench, RackPoint(rack, slot++), RackRotation(rack, slot));
            for (int i = flares; i < wantFlares; i++) SpawnNetworkPrefab(prefabs.flare, RackPoint(rack, slot++), RackRotation(rack, slot));
        }

        Vector3 RackPoint(List<Vector3> rack, int i)
        {
            if (rack.Count == 0) return IslandAnchors.CabinToolShelf + Vector3.up * 1f;
            Vector3 p = rack[i % rack.Count];
            int layer = i / rack.Count;
            return p + Vector3.up * (0.15f + 0.25f * layer);
        }

        Quaternion RackRotation(List<Vector3> rack, int i) => Quaternion.Euler(0f, 90f * (i % 2), 0f);

        // ---------------------------------------------------------------- noktalar
        enum PointKind { Fuel, Valuable, Wraith, Crab, Gull, Tool, Wreck }

        List<Vector3> GetPoints(Transform group, string name, PointKind kind)
        {
            var l = new List<Vector3>();
            if (group == null) { var go = GameObject.Find("SpawnPoints/" + name); if (go != null) group = go.transform; }
            if (group != null) foreach (Transform c in group) if (c.gameObject.activeInHierarchy) l.Add(c.position);
            if (l.Count == 0) l = FallbackPoints(kind);
            // Karıştır (tohumlu)
            for (int i = l.Count - 1; i > 0; i--) { int j = m_Rng.Next(0, i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
            return l;
        }

        Vector3 PickPoint(List<Vector3> pts, int i)
        {
            if (pts.Count == 0) return Vector3.zero;
            Vector3 basePt = pts[((i % pts.Count) + pts.Count) % pts.Count];
            Vector3 p = basePt;
            // [v0.10.1] nokta yeniden kullanılıyorsa ya da üstünde hâlâ eşya duruyorsa (gelgit dalgası) boş yer ara: üst üste doğan
            // eşyalar birbirini fırlatıp "hayalet -akçe" üretiyordu.
            bool reuse = i >= pts.Count;
            for (int tries = 0; tries < 8; tries++)
            {
                if (reuse || tries > 0)
                {
                    Vector2 r = RandomInsideCircle() * (reuseJitter * (1f + tries * 0.35f));
                    Vector3 q = basePt + new Vector3(r.x, 0f, r.y);
                    p = GroundAt(q, out var g) ? g : q;
                }
                if (!ItemNear(p)) break;
            }
            return p;
        }

        List<Vector3> FallbackPoints(PointKind kind)
        {
            var l = new List<Vector3>();
            switch (kind)
            {
                case PointKind.Tool:
                    for (int i = 0; i < 8; i++) l.Add(IslandAnchors.CabinToolShelf + new Vector3(-1f + 0.3f * i, 1.0f, 0f));
                    return l;
                case PointKind.Wreck:
                    for (int i = 0; i < 10; i++) l.Add(Ground(IslandAnchors.WreckBeach + new Vector3(Range(-7f, 7f), 0f, Range(-9f, 9f))));
                    return l;
                case PointKind.Crab:
                    for (int i = 0; i < 6; i++) l.Add(Ground((i % 2 == 0 ? IslandAnchors.CrabBeachWest : IslandAnchors.CrabBeachSouth) + new Vector3(Range(-6f, 6f), 0f, Range(-6f, 6f))));
                    return l;
                case PointKind.Gull:
                    l.Add(IslandAnchors.WreckBeach); l.Add(IslandAnchors.DockStart); l.Add(IslandAnchors.Crossroads); l.Add(IslandAnchors.BarnBase);
                    return l;
            }
            int n = kind == PointKind.Wraith ? 16 : 30;
            int guard = 0;
            while (l.Count < n && guard++ < n * 8)
            {
                Vector2 r = RandomInsideCircle() * fallbackIslandRadius;
                if (kind == PointKind.Wraith && r.magnitude < fallbackIslandRadius * 0.45f) continue;
                if (GroundAt(new Vector3(r.x, 0f, r.y), out var g) && g.y > IslandAnchors.SeaLevel + 0.4f && !SafeZone.IsSafeFromWraiths(g)) l.Add(g);
            }
            if (l.Count == 0) l.Add(Vector3.up);
            return l;
        }

        Vector3 Ground(Vector3 p) => GroundAt(p, out var g) ? g : p;

        static readonly Collider[] s_NearBuf = new Collider[8];
        /// <summary>[v0.10.1] Doğma noktasının ~0.55 m yakınında taşınabilir eşya var mı.</summary>
        public static bool ItemNear(Vector3 p)
        {
            Physics.SyncTransforms(); // aynı karede az önce doğanlar da görünsün
            int n = Physics.OverlapSphereNonAlloc(p + Vector3.up * 0.45f, 0.55f, s_NearBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
                if (s_NearBuf[k] != null && s_NearBuf[k].attachedRigidbody != null && s_NearBuf[k].attachedRigidbody.GetComponent<Fener.Items.Grabbable>() != null) return true;
            return false;
        }

        bool GroundAt(Vector3 p, out Vector3 ground)
        {
            if (Physics.Raycast(new Vector3(p.x, 80f, p.z), Vector3.down, out var hit, 200f, groundMask, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point;
                return true;
            }
            ground = p;
            return false;
        }

        float Range(float a, float b) => a + (float)m_Rng.NextDouble() * (b - a);
        Quaternion RandomYaw() => Quaternion.Euler(0f, (float)m_Rng.NextDouble() * 360f, 0f);
        Vector2 RandomInsideCircle()
        {
            float a = (float)m_Rng.NextDouble() * Mathf.PI * 2f;
            float r = Mathf.Sqrt((float)m_Rng.NextDouble());
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
    }
}
