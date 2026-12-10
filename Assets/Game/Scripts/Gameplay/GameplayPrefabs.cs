// Gameplay'in çalışma anında doğurduğu bütün ağ prefab'larının listesi (bidon, varil, değerli eşyalar, aletler, düşmanlar, gemi).
// Sahne kurucu bu varlığı doldurur; prefab'ların hepsi NetworkManager prefab listesine de eklenmelidir.
using System;
using System.Collections.Generic;
using Fener.Items;
using UnityEngine;

namespace Fener.Gameplay
{
    [Serializable]
    public class ValuableEntry
    {
        [Tooltip("Değerli eşya prefab'ı (NetworkObject + Grabbable + ValuableItem)")]
        public GameObject prefab;
        [Tooltip("Temel seçilme ağırlığı")]
        public float weight = 1f;
        [Tooltip("Bu geceden önce çıkmaz (0 tabanlı gece indeksi)")]
        public int minNight = 0;
        [Tooltip("Her gece ağırlığa eklenen miktar (pahalı eşyalar sonraki gecelerde daha sık)")]
        public float weightPerNight = 0f;

        public float WeightAt(int night) => prefab == null || night < minNight ? 0f : Mathf.Max(0f, weight + weightPerNight * night);
    }

    [Serializable]
    public class StationPartEntry
    {
        public StationPart part;
        public GameObject prefab;
    }

    [CreateAssetMenu(fileName = "GameplayPrefabs", menuName = "Fener/Gameplay Prefabs")]
    public class GameplayPrefabs : ScriptableObject
    {
        [Header("Yakıt")]
        [Tooltip("Yakıt bidonu (NetworkObject + Grabbable + FuelContainer, ~12 yakıt)")]
        public GameObject fuelCan;
        [Tooltip("Yakıt varili (ağır, 2 kişilik, ~35 yakıt). Boşsa sadece bidon doğar.")]
        public GameObject fuelBarrel;

        [Header("Değerli eşyalar")]
        [Tooltip("Gece adaya dağılan değerli eşyalar ve ağırlıkları")]
        public List<ValuableEntry> valuables = new List<ValuableEntry>();
        [Tooltip("Gemi kazasında kumsala vuran enkaz eşyaları. Boşsa yukarıdaki liste (pahalılara ağırlıklı) kullanılır.")]
        public List<ValuableEntry> wreckValuables = new List<ValuableEntry>();

        [Header("Aletler (kulübe rafı)")]
        [Tooltip("El Feneri (NetworkObject + Lantern)")] public GameObject lantern;
        [Tooltip("İngiliz Anahtarı (NetworkObject + Wrench)")] public GameObject wrench;
        [Tooltip("İşaret Fişeği (NetworkObject + Flare)")] public GameObject flare;
        [Tooltip("[M3] Kazma / Balta (NetworkObject + Pickaxe / Axe; bodrum rafı)")] public GameObject pickaxe, axe;

        [Header("Canlılar")]
        [Tooltip("Sis Hortlağı (NetworkObject + NetworkTransform + FogWraith)")] public GameObject fogWraith;
        [Tooltip("Martı (NetworkObject + NetworkTransform + Seagull)")] public GameObject seagull;
        [Tooltip("Yengeç (NetworkObject + NetworkTransform + Rigidbody + Crab)")] public GameObject crab;
        [Tooltip("Bekçi Kuşu (NetworkObject + NetworkTransform + KeeperBird)")] public GameObject keeperBird;

        [Header("Kamp ateşi")]
        [Tooltip("[M2] Dal (NetworkObject + Grabbable + Firewood)")] public GameObject branch;
        [Tooltip("[M2] Odun / kütük (NetworkObject + Grabbable + Firewood)")] public GameObject firewoodLog;
        [Tooltip("[ŞİŞ] Balık / sucuk şiş (NetworkObject + Skewer alet)")] public GameObject skewerFish, skewerSucuk;

        [Header("İstasyon kurulumları")]
        [Tooltip("[M2] Kit sandığı (NetworkObject + KitCrate)")] public GameObject kitCrate;
        [Tooltip("[M2] Kurulum parçaları (tür → prefab: NetworkObject + Grabbable + StationPartItem)")] public List<StationPartEntry> stationParts = new List<StationPartEntry>();

        public GameObject PartPrefab(StationPart p)
        {
            if (stationParts != null) foreach (var e in stationParts) if (e != null && e.part == p) return e.prefab;
            return null;
        }

        [Header("Deniz")]
        [Tooltip("Gemi (NetworkObject + NetworkTransform + Ship)")] public GameObject ship;

        [Header("Telgraf görevleri")]
        [Tooltip("Eski Çan telgrafında mezarlığa doğan çan (değerli eşya)")] public GameObject telegramBell;
        [Tooltip("Kuyu çıkrığı (NetworkObject + WellWinch)")] public GameObject wellWinch;
        [Tooltip("Kilitli enkaz sandığı (NetworkObject + WreckChest)")] public GameObject wreckChest;
        [Tooltip("Sandık anahtarı (NetworkObject + Grabbable)")] public GameObject chestKey;
        [Tooltip("[LEFTOVERS] İki kollu yük arabası (NetworkObject + HandCart)")] public GameObject handCart;

        /// <summary>Tüm atanmış prefab'lar (NetworkManager listesine eklemek için).</summary>
        public IEnumerable<GameObject> AllPrefabs()
        {
            var set = new HashSet<GameObject>();
            void Add(GameObject g) { if (g != null) set.Add(g); }
            Add(fuelCan); Add(fuelBarrel); Add(lantern); Add(wrench); Add(flare);
            Add(fogWraith); Add(seagull); Add(crab); Add(keeperBird); Add(ship);
            Add(telegramBell); Add(wellWinch); Add(wreckChest); Add(chestKey); Add(handCart); Add(branch); Add(firewoodLog);
            Add(kitCrate); Add(skewerFish); Add(skewerSucuk);
            Add(pickaxe); Add(axe); // [M3]
            if (stationParts != null) foreach (var e in stationParts) if (e != null) Add(e.prefab);
            if (valuables != null) foreach (var v in valuables) if (v != null) Add(v.prefab);
            if (wreckValuables != null) foreach (var v in wreckValuables) if (v != null) Add(v.prefab);
            return set;
        }

        /// <summary>Ağırlıklı rastgele değerli eşya seçer (null olabilir).</summary>
        public GameObject PickValuable(int night, System.Random rng, bool wreck)
        {
            var list = wreck && wreckValuables != null && wreckValuables.Count > 0 ? wreckValuables : valuables;
            if (list == null || list.Count == 0) return null;
            bool biasValue = wreck && (wreckValuables == null || wreckValuables.Count == 0);
            float total = 0f;
            for (int i = 0; i < list.Count; i++) total += EntryWeight(list[i], night, biasValue);
            if (total <= 0f) return null;
            double r = rng.NextDouble() * total;
            for (int i = 0; i < list.Count; i++)
            {
                float w = EntryWeight(list[i], night, biasValue);
                if (r < w) return list[i].prefab;
                r -= w;
            }
            return list[list.Count - 1].prefab;
        }

        static float EntryWeight(ValuableEntry e, int night, bool biasValue)
        {
            if (e == null) return 0f;
            float w = e.WeightAt(night);
            if (biasValue && w > 0f && e.prefab != null)
            {
                var v = e.prefab.GetComponent<ValuableItem>();
                if (v != null) w *= Mathf.Sqrt(Mathf.Max(10f, v.BaseValue) / 40f);
            }
            return w;
        }
    }
}
