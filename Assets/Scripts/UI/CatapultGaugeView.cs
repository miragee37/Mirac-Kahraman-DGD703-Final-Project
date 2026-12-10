// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== [M2 UI] mancınık nişan / gerginlik okuması
    [Serializable]
    public class CatapultGaugeView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text aimText;
        public Text powerText;
        public RectTransform aimMarker;
        public float aimHalfWidth = 64f;
        public Image[] pips;
        public Sprite pipFull, pipEmpty;
        float m_A, m_Shown, m_BaseX; bool m_BaseSet;
        public bool Visible { get; set; }
        public float Aim { get; set; }
        public float AimLimit { get; set; } = 25f;
        public int Power { get; set; } = 3;

        public void Step(float dt)
        {
            if (root == null) return;
            m_A = Mathf.MoveTowards(m_A, Visible ? 1f : 0f, dt * 6f);
            UIUtil.SetActive(root, m_A > 0.001f);
            if (m_A <= 0.001f) return;
            if (group != null) group.alpha = m_A;
            m_Shown = Mathf.Lerp(m_Shown, Aim, Application.isPlaying ? 1f - Mathf.Exp(-12f * dt) : 1f);
            int deg = Mathf.RoundToInt(Mathf.Abs(Aim));
            string dir = deg == 0 ? Fener.Core.Loc.T("cat.center") : deg + "° " + Fener.Core.Loc.T(Aim > 0f ? "cat.right" : "cat.left");
            if (aimText != null) aimText.text = Fener.Core.Loc.T("cat.gaugeAim") + ": " + dir;
            if (powerText != null) powerText.text = Fener.Core.Loc.T("cat.gaugeTension") + ": " + Power + "/" + (pips != null ? pips.Length : 5);
            if (aimMarker != null)
            {
                if (!m_BaseSet) { m_BaseSet = true; m_BaseX = aimMarker.anchoredPosition.x; }
                aimMarker.anchoredPosition = new Vector2(m_BaseX + Mathf.Clamp(m_Shown / Mathf.Max(1f, AimLimit), -1f, 1f) * aimHalfWidth, aimMarker.anchoredPosition.y);
            }
            if (pips != null)
                for (int i = 0; i < pips.Length; i++)
                {
                    if (pips[i] == null) continue;
                    bool full = i < Power;
                    pips[i].sprite = full ? pipFull : pipEmpty;
                    pips[i].color = full ? UIColors.A(UIColors.Ink, 0.9f) : UIColors.A(UIColors.Ink, 0.75f);
                    pips[i].rectTransform.localScale = full ? new Vector3(0.78f, 0.78f, 1f) : Vector3.one;
                }
        }
    }
}
