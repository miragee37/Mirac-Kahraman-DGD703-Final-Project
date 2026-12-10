// Split from GameplayPrefabs.cs (one type per file).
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
}
