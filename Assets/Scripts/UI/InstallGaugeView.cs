// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== [M3 UI] kurulum göstergesi (vinç, sapan, yay, yağ)
    // Mancınık fişiyle aynı kâğıt: üstte "Sepet: sarılıyor" + sağda değer, ortada mürekkep çubuk (iki uçta küçük ad,
    // isteğe bağlı kırmızı eşik çentiği), altta tek satır ipucu. Yalnız ilgili kurulumla etkileşirken/bakarken.
    [Serializable]
    public class InstallGaugeView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text label, value, lowEnd, highEnd, hint;
        public Image fill;
        public RectTransform threshold;
        public float barWidth = 380f;
        float m_A, m_Shown = -1f, m_ThX; bool m_ThSet;
        public bool Visible { get; set; }
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
        public bool ValueAlarm { get; set; }
        public string Low { get; set; } = "";
        public string High { get; set; } = "";
        public string Hint { get; set; } = "";
        public float Fill01 { get; set; }
        [Tooltip("<0 = çentik yok")] public float Threshold01 { get; set; } = -1f;

        public void Step(float dt)
        {
            if (root == null) return;
            m_A = Mathf.MoveTowards(m_A, Visible ? 1f : 0f, dt * 6f);
            UIUtil.SetActive(root, m_A > 0.001f);
            if (m_A <= 0.001f) { m_Shown = -1f; return; }
            if (group != null) group.alpha = m_A;
            if (!Visible) return; // sönerken son değerler kalsın
            float f = Mathf.Clamp01(Fill01);
            m_Shown = m_Shown < 0f ? f : Mathf.Lerp(m_Shown, f, Application.isPlaying ? 1f - Mathf.Exp(-10f * dt) : 1f);
            if (label != null) label.text = Label;
            if (value != null) { value.text = Value; value.color = ValueAlarm ? UIColors.StampRed : UIColors.Ink; }
            if (lowEnd != null) lowEnd.text = Low;
            if (highEnd != null) highEnd.text = High;
            if (hint != null) hint.text = Hint;
            if (fill != null) { fill.fillAmount = m_Shown; fill.color = ValueAlarm ? UIColors.A(UIColors.StampRed, 0.85f) : UIColors.A(UIColors.Ink, 0.75f); }
            if (threshold != null)
            {
                if (!m_ThSet) { m_ThSet = true; m_ThX = threshold.anchoredPosition.x; }
                bool th = Threshold01 >= 0f;
                UIUtil.SetActive(threshold, th);
                if (th) threshold.anchoredPosition = new Vector2(m_ThX + Threshold01 * barWidth, threshold.anchoredPosition.y);
            }
        }

        public static string Pct(float v01) { int p = Mathf.RoundToInt(Mathf.Clamp01(v01) * 100f); return Fener.Core.Loc.IsTurkish ? "%" + p : p + "%"; }
    }
}
