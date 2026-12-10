// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== nişangâh + fırlatma yayı
    [Serializable]
    public class CrosshairView
    {
        public RectTransform dot;
        public Image chargeArc;
        public Image chargeBack;
        float m_Size = 12f;
        public bool HasTarget { get; set; }
        public float Charge01 { get; set; }
        public bool Visible { get; set; } = true;
        public void Step(float dt)
        {
            if (dot == null) return;
            UIUtil.SetActive(dot, Visible);
            m_Size = Mathf.MoveTowards(m_Size, HasTarget ? 17f : 12f, dt * 60f);
            dot.sizeDelta = new Vector2(m_Size, m_Size);
            bool charging = Charge01 > 0.001f && Visible;
            if (chargeArc != null) { UIUtil.SetActive(chargeArc, charging); chargeArc.fillAmount = Charge01 * 0.5f; chargeArc.color = Color.Lerp(UIColors.BrassLight, UIColors.Orange, Charge01); }
            if (chargeBack != null) UIUtil.SetActive(chargeBack, charging);
        }
    }
}
