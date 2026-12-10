// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class PromptRow
    {
        public RectTransform root;
        public Image background;
        public PromptSegment[] segments;
        public float gap = 22f;
        [Tooltip("Yazı rengi (zeminsiz satırda açık renk)")] public Color textColor = new Color(0.165f, 0.149f, 0.125f, 1f);
        [Tooltip("Basılı tut etiketi yazının yanında (tek satır)")] public bool inlineHold = true;
        public float padX = 18f;
        string m_Text = "";
        float m_Pop;

        static readonly Regex s_Seg = new Regex(@"\[([^\]]+)\]\s*([^\[]*)");

        public void Set(string text, float hold01, bool actionable, Sprite mouseL, Sprite mouseR)
        {
            if (root == null) return;
            bool show = !string.IsNullOrEmpty(text);
            UIUtil.SetActive(root, show);
            if (!show) { m_Text = ""; return; }
            if (text != m_Text) { m_Text = text; m_Pop = 1f; Layout(text, mouseL, mouseR); }
            // [v0.14] bilgi ipucu (etkileşimsiz) da parlak zeminde (ateş, fener) okunmalı: kâğıt hep tam opak,
            // mürekkep yalnız hafifçe açılır (eskiden zemin %57 + yazı %55 → ateş önünde silikti).
            float a = 1f; // etkileşimli/etkileşimsiz ayrımını nişangâh (HasTarget) gösterir
            m_Actionable = actionable;
            // [v0.15.2 JUICE] basılı tutma bitti (dolu halka birden boşaldı) → halka + tuş "pat"
            if (m_HoldPrev > 0.9f && hold01 < m_HoldPrev - 0.3f) m_Done = 1f;
            m_HoldPrev = hold01; m_Hold = hold01;
            if (background != null) UIUtil.SetAlpha(background, 1f);
            foreach (var s in segments)
            {
                if (s == null || s.root == null || !s.root.gameObject.activeSelf) continue;
                if (s.holdRing != null)
                {
                    bool flash = m_Done > 0.01f && hold01 <= 0.001f;
                    s.holdRing.fillAmount = flash ? 1f : hold01;
                    UIUtil.SetActive(s.holdRing, hold01 > 0.001f || flash);
                }
                if (s.label != null) s.label.color = UIColors.A(textColor, a * textColor.a);
            }
        }

        // [v0.15.2 JUICE] görünürken: ipucu yaylanarak açılır, [E] tuşu hafif nabız atar, basılı tutarken tuş içeri basılır + halka titrer,
        // bitince halka büyüyüp parlar. Kare başı ayırma yok.
        float m_Time, m_Hold, m_HoldPrev, m_Done; bool m_Actionable = true;

        public void Step(float dt)
        {
            if (root == null || !root.gameObject.activeSelf) return;
            m_Time += dt;
            m_Pop = Mathf.MoveTowards(m_Pop, 0f, dt * 4f);
            float s = Mathf.LerpUnclamped(0.86f, 1f, UIUtil.EaseOutBack(1f - m_Pop, 2.6f));
            root.localScale = new Vector3(s, s, 1f);
            m_Done = Mathf.MoveTowards(m_Done, 0f, dt * 3f);
            float done = UIUtil.EaseOutCubic(m_Done);
            foreach (var seg in segments)
            {
                if (seg == null || seg.root == null || !seg.root.gameObject.activeSelf) continue;
                if (seg.keycap != null && seg.keycap.gameObject.activeSelf)
                {
                    float pulse = m_Hold <= 0.001f && m_Actionable ? 1f + (Mathf.Sin(m_Time * 5.2f) * 0.5f + 0.5f) * 0.06f : 1f;
                    float press = 1f - 0.12f * Mathf.Clamp01(m_Hold * 4f);
                    float k = pulse * press * (1f + done * 0.22f);
                    seg.keycap.rectTransform.localScale = new Vector3(k, k, 1f);
                }
                if (seg.holdRing != null && seg.holdRing.gameObject.activeSelf)
                {
                    float r = 1f + Mathf.Sin(m_Time * 18f) * 0.03f * m_Hold + done * 0.4f;
                    seg.holdRing.rectTransform.localScale = new Vector3(r, r, 1f);
                    if (!seg.ringColorSet) { seg.ringColorSet = true; seg.ringColor = seg.holdRing.color; }
                    var rc = Color.Lerp(seg.ringColor, UIColors.Warm, done);
                    rc.a = seg.ringColor.a * (m_Hold > 0.001f ? 1f : m_Done);
                    seg.holdRing.color = rc;
                }
            }
        }

        void Layout(string text, Sprite mouseL, Sprite mouseR)
        {
            var parts = new List<(string key, string hold, string label)>();
            var ms = s_Seg.Matches(text);
            if (ms.Count == 0) parts.Add((null, null, text.Trim()));
            else
            {
                int first = ms[0].Index;
                if (first > 0) parts.Add((null, null, text.Substring(0, first).Trim()));
                foreach (Match m in ms)
                {
                    string inside = m.Groups[1].Value.Trim();
                    string key = inside, hold = null;
                    int sp = inside.IndexOf(' ');
                    if (sp > 0) { key = inside.Substring(0, sp); hold = inside.Substring(sp + 1).Trim(); }
                    parts.Add((key, hold, m.Groups[2].Value.Trim()));
                }
            }
            float x = padX;
            int n = 0;
            bool anyHold = false; foreach (var pp in parts) if (!string.IsNullOrEmpty(pp.hold)) anyHold = true;
            float ky = anyHold && !inlineHold ? 8f : 0f;
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (seg == null || seg.root == null) continue;
                bool on = i < parts.Count;
                UIUtil.SetActive(seg.root, on);
                if (!on) continue;
                n++;
                var p = parts[i];
                float w = 0f;
                bool isMouse = p.key == "LMB" || p.key == "RMB";
                bool hasKey = !string.IsNullOrEmpty(p.key);
                if (seg.keycap != null) UIUtil.SetActive(seg.keycap, hasKey && !isMouse);
                if (seg.mouse != null)
                {
                    UIUtil.SetActive(seg.mouse, isMouse);
                    if (isMouse) seg.mouse.sprite = p.key == "LMB" ? mouseL : mouseR;
                }
                float keyW = 0f;
                if (hasKey && !isMouse && seg.keycap != null)
                {
                    seg.keyText.text = p.key;
                    keyW = Mathf.Max(44f, seg.keyText.preferredWidth + 22f);
                    seg.keycap.rectTransform.sizeDelta = new Vector2(keyW, 44f);
                    seg.keycap.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, ky);
                    if (seg.holdRing != null) seg.holdRing.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, ky);
                }
                else if (isMouse) { keyW = 36f; seg.mouse.rectTransform.anchoredPosition = new Vector2(18f, ky); if (seg.holdRing != null) seg.holdRing.rectTransform.anchoredPosition = new Vector2(18f, ky); }
                w += keyW;
                if (seg.holdTag != null)
                {
                    bool h = !string.IsNullOrEmpty(p.hold) && !inlineHold;
                    UIUtil.SetActive(seg.holdTag, h);
                    if (h) { seg.holdTag.text = p.hold; seg.holdTag.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, -24f); }
                }
                if (seg.label != null)
                {
                    seg.label.text = inlineHold && !string.IsNullOrEmpty(p.hold) ? p.label + "  ·  " + p.hold : p.label;
                    float lw = seg.label.preferredWidth;
                    float lx = keyW > 0 ? keyW + 12f : 0f;
                    seg.label.rectTransform.anchoredPosition = new Vector2(lx, ky * 0.5f);
                    seg.label.rectTransform.sizeDelta = new Vector2(lw + 4f, 40f);
                    w = lx + lw;
                }
                seg.root.anchoredPosition = new Vector2(x, 0f);
                seg.root.sizeDelta = new Vector2(w, 48f);
                x += w + gap;
            }
            float total = x - gap + padX;
            if (background != null) background.rectTransform.sizeDelta = new Vector2(total + 2f, background.rectTransform.sizeDelta.y); // [POLISH] daha sıkı kutu
            // satırı ortala
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (seg == null || seg.root == null || !seg.root.gameObject.activeSelf) continue;
                seg.root.anchoredPosition -= new Vector2(total * 0.5f, 0f);
            }
        }
    }
}
