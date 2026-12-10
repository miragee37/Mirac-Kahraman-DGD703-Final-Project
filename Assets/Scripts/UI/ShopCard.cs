// Split from ShopScreen.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class ShopCard
    {
        public RectTransform root;
        public Image icon;
        public Text title;
        public Text description;
        public Text price;
        public BrassButton buyButton;
        public RectTransform ownedStamp;
        public Text reason;
        [NonSerialized] public float stampT = -1f;
        [NonSerialized] public UpgradeType upgrade;
        [NonSerialized] public float punchT = -1f; // [v0.15.2 JUICE] satın alınca kart zıplar
        [NonSerialized] public Vector3 baseScale; [NonSerialized] public bool baseSet;
    }
}
