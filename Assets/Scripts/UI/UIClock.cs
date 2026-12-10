// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>Arayüz animasyon saati. Manual=true iken bileşenler kendi Update'leriyle ilerlemez; önizleme Advance ile ilerletir.</summary>
    public static class UIClock
    {
        public static bool Manual;
        /// <summary>Önizleme/test: kökteki tüm etkin UIWidget'ları verilen süre kadar ilerletir.</summary>
        public static void Advance(GameObject root, float seconds, float dt = 1f / 30f)
        {
            if (root == null) return;
            float t = 0f;
            while (t < seconds - 1e-4f)
            {
                float step = Mathf.Min(dt, seconds - t);
                foreach (var w in root.GetComponentsInChildren<UIWidget>(false)) if (w != null && w.gameObject.activeInHierarchy) w.Tick(step);
                t += step;
            }
            Canvas.ForceUpdateCanvases();
        }
    }
}
