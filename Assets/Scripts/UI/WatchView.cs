// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== cep saati
    [Serializable]
    public class WatchView
    {
        public RectTransform root;
        public RectTransform hourHand;
        public RectTransform minuteHand;
        public Text nightText;
        float m_Shown = -1f;
        public float Hours { get; set; } = 22f;
        public bool Visible { get; set; } = true;

        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Visible);
            if (m_Shown < 0f || Mathf.Abs(Hours - m_Shown) > 2f) m_Shown = Hours;
            m_Shown = Mathf.MoveTowards(m_Shown, Hours, dt * 0.6f);
            float h = m_Shown % 12f;
            float m = (m_Shown - Mathf.Floor(m_Shown)) * 60f;
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0, 0, -h * 30f);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0, 0, -m * 6f);
        }
    }
}
