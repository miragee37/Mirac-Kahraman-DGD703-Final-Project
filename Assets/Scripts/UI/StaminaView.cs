// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== dayanıklılık çizgisi
    [Serializable]
    public class StaminaView
    {
        public RectTransform bar;
        public Image fill;
        public Image back;
        public float width = 320f;
        float m_Alpha, m_Idle;
        public float Value01 { get; set; } = 1f;
        public bool Exhausted { get; set; }
        public bool Visible { get; set; } = true;
        public void Step(float dt)
        {
            if (bar == null) return;
            if (Value01 < 0.995f) m_Idle = 0f; else m_Idle += dt;
            float target = Visible && m_Idle < 0.8f ? 1f : 0f;
            m_Alpha = Mathf.MoveTowards(m_Alpha, target, dt * (target > 0 ? 6f : 2f));
            UIUtil.SetActive(bar, m_Alpha > 0.01f);
            if (fill != null)
            {
                fill.rectTransform.sizeDelta = new Vector2(width * Mathf.Clamp01(Value01), fill.rectTransform.sizeDelta.y);
                fill.color = UIColors.A(Exhausted ? UIColors.StampRed : UIColors.PaperWarm, m_Alpha * 0.95f);
            }
            if (back != null) back.color = UIColors.A(UIColors.Night, m_Alpha * 0.55f);
        }
    }
}
