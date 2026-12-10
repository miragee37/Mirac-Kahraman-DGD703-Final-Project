// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== hayalet güçleri
    [Serializable]
    public class GhostSlotView
    {
        public RectTransform root;
        public Image cooldown;
        public Text seconds;
        public Text label;
    }
}
