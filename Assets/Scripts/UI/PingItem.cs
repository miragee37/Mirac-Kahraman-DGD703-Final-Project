// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== işaret iğneleri
    [Serializable]
    public class PingItem
    {
        public RectTransform root;
        public Image fill;
        public Image line;
        public Image pulse;
        public Text distance;
        public RectTransform arrow;
        [NonSerialized] public Vector3 world; [NonSerialized] public float age; [NonSerialized] public bool live; [NonSerialized] public Color color;
        [NonSerialized] public bool fixedScreen; [NonSerialized] public Vector2 screen; [NonSerialized] public float fixedDist;
    }
}
