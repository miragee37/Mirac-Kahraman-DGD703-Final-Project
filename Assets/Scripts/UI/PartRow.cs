// Split from ShopScreen.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>[GDD 2b] Tek parça satırı: ad, "sahip/gerekli", fiyat, Ismarla (ya da kısa engel sebebi).</summary>
    [Serializable]
    public class PartRow
    {
        public StationPart part;
        public RectTransform root;
        public Text name;
        public Text count;
        public Text price;
        public BrassButton buyButton;
        public Text reason;
        [Tooltip("Önizleme: sahip olunan (takılı + bekleyen)")] public int demoOwned;
        [NonSerialized] public float punchT = -1f; // [v0.15.2 JUICE] ısmarlayınca satır zıplar
        [NonSerialized] public Vector3 baseScale; [NonSerialized] public bool baseSet;
    }
}
