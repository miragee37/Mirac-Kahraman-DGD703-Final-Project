// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public static class UIUtil
    {
        public static float EaseOutBack(float t, float s = 1.4f) { t = Mathf.Clamp01(t) - 1f; return t * t * ((s + 1f) * t + s) + 1f; }
        public static float EaseOutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static void SetAlpha(Graphic g, float a) { if (g == null) return; var c = g.color; c.a = a; g.color = c; }
        public static void SetActive(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        public static void SetActive(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        /// <summary>Kararlı sözde rastgele (kâğıt eğimleri için).</summary>
        public static float Rand(int seed, float min, float max) { uint h = (uint)(seed * 2654435761u); h ^= h >> 13; h *= 1274126177u; return Mathf.Lerp(min, max, (h & 0xFFFF) / 65535f); }
    }
}
