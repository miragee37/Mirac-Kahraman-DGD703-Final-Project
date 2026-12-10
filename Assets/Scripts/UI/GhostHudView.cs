// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class GhostHudView
    {
        public RectTransform root;
        public GhostSlotView[] powers;
        public RectTransform banner;
        public Image vignette;
        float m_V, m_Time;
        public float[] Cooldown01 = new float[3];
        public float[] CooldownSeconds = new float[3];
        public bool Active { get; set; }

        public void Step(float dt)
        {
            m_Time += dt;
            m_V = Mathf.MoveTowards(m_V, Active ? 1f : 0f, dt * 1.6f);
            if (vignette != null)
            {
                UIUtil.SetActive(vignette, m_V > 0.01f);
                vignette.color = UIColors.A(UIColors.Ghost, m_V * (0.42f + Mathf.Sin(m_Time * 1.3f) * 0.05f));
            }
            if (root != null) UIUtil.SetActive(root, Active);
            if (banner != null) UIUtil.SetActive(banner, Active);
            if (!Active || powers == null) return;
            for (int i = 0; i < powers.Length; i++)
            {
                var p = powers[i]; if (p == null) continue;
                float c = i < Cooldown01.Length ? Cooldown01[i] : 0f;
                if (p.cooldown != null) p.cooldown.fillAmount = c;
                if (p.seconds != null) { bool on = c > 0.001f; UIUtil.SetActive(p.seconds, on); if (on) p.seconds.text = Mathf.CeilToInt(CooldownSeconds[i]).ToString(); }
                if (p.label != null) p.label.color = c > 0.001f ? UIColors.A(UIColors.Paper, 0.55f) : UIColors.Paper;
            }
        }
    }
}
