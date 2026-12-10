// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== uyarı şeridi
    [Serializable]
    public class BannerView
    {
        public RectTransform root;
        public Text text;
        public Image background;
        float m_T, m_Time, m_Hold;
        string m_Current = "";
        public float Scale { get; set; } = 1f;
        public void Show(string s, float holdSeconds)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (s != m_Current) { if (m_Hold <= 0f) m_T = 0f; m_Current = s; }
            m_Hold = Mathf.Max(m_Hold, holdSeconds);
        }
        public void Step(float dt)
        {
            if (root == null) return;
            m_Time += dt;
            m_Hold -= dt;
            bool on = m_Hold > 0f && !string.IsNullOrEmpty(m_Current);
            m_T = Mathf.MoveTowards(m_T, on ? 1f : 0f, dt * (on ? 5f : 3f));
            UIUtil.SetActive(root, m_T > 0.01f);
            if (m_T <= 0.01f) { if (!on) m_Current = ""; return; }
            if (text != null) text.text = m_Current;
            float s = Mathf.LerpUnclamped(1.25f, 1f, UIUtil.EaseOutBack(m_T, 2.2f)) * Scale;
            root.localScale = new Vector3(s, s, 1f);
            root.localRotation = Quaternion.Euler(0, 0, -1.5f + Mathf.Sin(m_Time * 30f) * (1f - m_T) * 3f);
            var cg = root.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = m_T;
        }
    }
}
