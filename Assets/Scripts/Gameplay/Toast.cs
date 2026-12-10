// Split from GameplayEvents.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Ekranın köşesinde beliren kısa bildirim ("Gemi selamladı! +40 akçe").</summary>
    public struct Toast
    {
        public string text;
        public ToastKind kind;
        public float time;     // Time.unscaledTime
    }
}
