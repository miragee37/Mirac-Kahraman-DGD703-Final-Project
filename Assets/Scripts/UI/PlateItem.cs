// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== isim etiketleri
    [Serializable]
    public class PlateItem
    {
        public RectTransform root;
        public Image background;
        public Text name;
        public Image dot;
        public Image speaker;
        public Image ghost;
        [NonSerialized] public float alpha;
    }
}
