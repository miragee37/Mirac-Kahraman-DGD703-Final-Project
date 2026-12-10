// [v0.15.1] SEZON KAYDI — dünya kısmı (SUNUCU): kurulum noktaları (yarım kurulu dahil) + bekleyen parçalar, büyük depo seviyesi,
// kesilmiş ağaçlar (TreeFelling), mancınık sezon toplamları. Çekirdek alanlar (gece/kasa/ihtar/yükseltme/sonsuz) NightManager'da.
// Dosya/sürüm/etkinlik: Core/SeasonSave. Yükleme NightManager.TryRestoreWorldServer'dan (sahne ağ nesneleri doğunca) çağrılır.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;

namespace Fener.Gameplay
{
    public static class SeasonSaveWorld
    {
        /// <summary>Kurulacak sahne nesneleri sunucuda doğdu mu?</summary>
        public static bool WorldReady
        {
            get
            {
                var sm = StationManager.Instance;
                if (sm == null || !sm.IsSpawned) return false;
                if (SpawnDirector.Instance == null) return false;
                if (FuelDepot.Instance != null && !FuelDepot.Instance.IsSpawned) return false;
                return true;
            }
        }

        /// <summary>SUNUCU: dünya durumunu kayda yazar.</summary>
        public static void CaptureServer(SeasonSaveData d)
        {
            d.installs.Clear(); d.trees.Clear(); d.treeClearedNights.Clear();
            var sm = StationManager.Instance;
            if (sm != null && sm.IsSpawned)
            {
                // yerde duran (sandıktan çıkmış) parçalar türe göre havuz → kurulumlara paylaştırılır
                var pool = new Dictionary<StationPart, int>();
                foreach (var it in StationPartItem.All)
                {
                    if (it == null || it.Grabbable == null || !it.Grabbable.IsSpawned) continue;
                    pool.TryGetValue(it.Part, out int n); pool[it.Part] = n + 1;
                }
                foreach (var inst in sm.Installations)
                {
                    if (inst == null) continue;
                    var s = new SeasonInstallSave { id = inst.Id };
                    var sb = new System.Text.StringBuilder();
                    foreach (var p in inst.Points) sb.Append(p != null && p.IsInstalled ? '1' : '0');
                    s.points = sb.ToString();
                    foreach (var part in sm.CapturePendingServer(inst, pool)) s.pending.Add((int)part);
                    d.installs.Add(s);
                }
            }
            var depot = FuelDepot.Instance;
            d.depotLevel = depot != null ? depot.Level : 0f;
            var tf = TreeFelling.Instance;
            if (tf != null && tf.IsSpawned)
                for (int i = 0; i < tf.Count; i++) { d.trees.Add(tf.State(i)); d.treeClearedNights.Add(tf.ClearedNightsServer(i)); }
            var cat = BarrelCatapult.Instance;
            if (cat != null && cat.IsSpawned) { d.catapultHits = cat.TotalHits; d.catapultMisses = cat.TotalMisses; }
        }

        /// <summary>SUNUCU: kayıttaki dünya durumunu kurar.</summary>
        public static void ApplyServer(SeasonSaveData d)
        {
            if (d == null) return;
            var sm = StationManager.Instance;
            int installs = 0;
            if (sm != null && sm.IsSpawned && d.installs != null)
                foreach (var s in d.installs)
                {
                    if (s == null || string.IsNullOrEmpty(s.id)) continue;
                    var pending = new List<StationPart>();
                    if (s.pending != null) foreach (int v in s.pending) if (v > 0 && v < 256) pending.Add((StationPart)(byte)v);
                    sm.RestoreServer(s.id, s.points, pending);
                    installs++;
                }
            var depot = FuelDepot.Instance;
            if (depot != null && depot.IsSpawned) depot.DebugSetLevelServer(d.depotLevel);
            var tf = TreeFelling.Instance;
            if (tf != null && tf.IsSpawned && d.trees != null)
                for (int i = 0; i < tf.Count && i < d.trees.Count; i++)
                {
                    int st = d.trees[i];
                    if (st < 0 || st > 255) continue;
                    tf.RestoreServer(i, (byte)st, d.treeClearedNights != null && i < d.treeClearedNights.Count ? d.treeClearedNights[i] : 0);
                }
            var cat = BarrelCatapult.Instance;
            if (cat != null && cat.IsSpawned) cat.RestoreTotalsServer(d.catapultHits, d.catapultMisses);
            UnityEngine.Debug.Log($"[FENER] Sezon kaydı dünyası kuruldu: {installs} kurulum, depo {d.depotLevel:0}, ağaç {d.trees?.Count ?? 0}.");
        }
    }
}
