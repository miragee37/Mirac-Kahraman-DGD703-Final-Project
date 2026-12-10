// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== etkileşim ipucu
    [Serializable]
    public class PromptSegment
    {
        public RectTransform root;
        public Image keycap;
        public Text keyText;
        public Image mouse;
        public Text holdTag;
        public Text label;
        public Image holdRing;
        [NonSerialized] public bool ringColorSet; // [v0.15.2 JUICE] halkanın asıl rengi (parıltıdan sonra geri döner)
        [NonSerialized] public Color ringColor;
    }
}
