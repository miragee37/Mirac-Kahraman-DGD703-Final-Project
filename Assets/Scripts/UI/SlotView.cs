// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== alet yuvaları
    [Serializable]
    public class SlotView
    {
        public RectTransform root;
        public Image frame;
        public Image icon;
        public Text number;
        public RectTransform battery;
        public Image batteryFill;
        public Image lampOn;
        [Tooltip("[CEP] küçük eşya yığın adedi (x3)")] public Text count;
        [NonSerialized] public float lift;
        [NonSerialized] public float prevBattery = -1f, batteryFlash;
    }
}
