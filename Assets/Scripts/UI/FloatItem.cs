// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== uçan yazılar
    [Serializable]
    public class FloatItem
    {
        public Text text;
        [NonSerialized] public Vector3 world; [NonSerialized] public float age; [NonSerialized] public bool live; [NonSerialized] public Color color;
        [NonSerialized] public bool fixedScreen; [NonSerialized] public Vector2 screen;
    }
}
