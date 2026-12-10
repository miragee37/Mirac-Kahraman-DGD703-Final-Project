// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public struct PlateData
    {
        public Vector3 world; public string name; public Color color; public bool talking, ghost, occluded; public float distance;
        public bool fixedScreen; public Vector2 screen;
    }
}
