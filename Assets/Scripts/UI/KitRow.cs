// Split from ShopScreen.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>[GDD 2b] Kurulum bloğu: ikon, ad, açıklama, "x/y takılı", çift etiketi, parça satırları, KURULDU damgası.</summary>
    [Serializable]
    public class KitRow
    {
        public string id;
        public RectTransform root;
        public Image icon;
        public Text title;
        public Text description;
        public Text tag;
        public Text parts;
        public RectTransform builtStamp;
        [Tooltip("[DEMO VİTRİNİ] Demoda kilitli kurulum: Ismarla sütununun yerinde kırmızı TAM SÜRÜMDE damgası")] public RectTransform fullStamp;
        public PartRow[] partRows;
        [NonSerialized] public float stampT = -1f;
    }
}
