// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== telgraf bildirimleri
    [Serializable]
    public class ToastItem
    {
        public RectTransform root;
        public Text text;
        public Text tag;
        public Image tagBox;
        public CanvasGroup group;
        [NonSerialized] public float age, life, x, y, targetY; [NonSerialized] public bool live, leaving;
    }
}
