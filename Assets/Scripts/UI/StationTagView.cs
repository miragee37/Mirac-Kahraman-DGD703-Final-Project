// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== [M3 UI] istasyon etiketi (kota fişinin altında)
    // Gece: tek satır "İstasyon 3/7" + kurulum başına minik kutu (boş / kısmen = nokta / tamam = tik).
    // Parça takılınca ya da kurulum bitince ~5 sn açılıp tam listeyi (2 sütun) gösterir; kulübede hep açık.
    // Hepsi kurulunca "İstasyon tamam!" gösterir, sonra söner ve bir daha görünmez (yeni sezonda kurulumlar sıfırlanırsa döner).
    [Serializable]
    public class StationTagView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text title;
        [Tooltip("Açık liste: kurulum başına kutu, tik, ad, fosforlu kalem")] public Image[] boxes;
        public Image[] ticks;
        public Text[] labels;
        public Image[] highlights;
        [Tooltip("Kısa hâl: kurulum başına minik kutu + işaret (nokta/tik)")] public Image[] miniBoxes;
        public Image[] miniMarks;
        public Sprite markPartial, markDone;
        public Color highlightColor = new Color(1f, 0.76f, 0.16f, 0.8f);
        public float highlightHold = 2.6f, highlightFade = 1.4f;
        [Tooltip("Takılınca açık kalma süresi (sn)")] public float expandSeconds = 5f;
        [Tooltip("Hepsi bitince 'İstasyon tamam!' süresi (sn)")] public float doneHold = 4.5f;
        public float compactHeight = 46f, topHeight = 40f, rowHeight = 26f, baseHeight = 82f;

        public struct Item { public string name; public int installed, total; }
        Item[] m_Items = new Item[12];
        float[] m_Hl;
        int m_Count;
        float m_Time, m_Pulse, m_Rot, m_H = -1f, m_ExpandUntil = -99f, m_DoneAt = -1f;
        bool m_Init, m_SeenIncomplete;
        public bool Visible { get; set; }
        [Tooltip("Kulübe: liste hep açık")] public bool Hub { get; set; }
        /// <summary>Etiketin temel boyun (82) altına taşan kısmı, kendi yerel biriminde (bildirim şeridini aşağı itmek için).</summary>
        public float ExtraHeight => root != null && root.gameObject.activeSelf ? Mathf.Max(0f, m_H - baseHeight) : 0f;

        int Slots => labels != null ? Mathf.Min(m_Items.Length, labels.Length) : 0;
        public void SetCount(int n) { m_Count = Mathf.Clamp(n, 0, Slots); }
        public void SetItem(int i, string name, int installed, int total) { if (i >= 0 && i < m_Items.Length) m_Items[i] = new Item { name = name, installed = installed, total = total }; }

        void EnsureHl() { if (m_Hl == null || m_Hl.Length != m_Items.Length) { m_Hl = new float[m_Items.Length]; for (int i = 0; i < m_Hl.Length; i++) m_Hl[i] = -99f; } }

        /// <summary>Nokta takıldı (küçük) / kurulum tamamlandı (büyük): liste açılır, satıra fosforlu kalem, etiket zıplar.</summary>
        public void Flash(int i, bool big)
        {
            EnsureHl();
            if (i >= 0 && i < m_Hl.Length) m_Hl[i] = m_Time;
            m_ExpandUntil = m_Time + expandSeconds + (big ? 1f : 0f);
            m_Pulse = big ? 1.5f : 1f;
            if (Application.isPlaying) UISound.Paper();
        }

        /// <summary>Önizleme: i. satır t sn önce vurgulanmış (liste açık).</summary>
        public void PreviewFlash(int i, float t) { EnsureHl(); if (i >= 0 && i < m_Hl.Length) m_Hl[i] = m_Time - t; m_ExpandUntil = m_Time + expandSeconds; }
        /// <summary>Önizleme: hepsi az önce bitti ("İstasyon tamam!" anı).</summary>
        public void PreviewDone(float t) { m_SeenIncomplete = true; m_DoneAt = m_Time - t; m_Pulse = 0.6f; }

        bool Done(int i) => m_Items[i].total > 0 && m_Items[i].installed >= m_Items[i].total;

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_Init) { m_Init = true; m_Rot = root.localEulerAngles.z > 180f ? root.localEulerAngles.z - 360f : root.localEulerAngles.z; BaseScale = root.localScale.x; }
            m_Time += dt;
            EnsureHl();
            int doneN = 0; for (int i = 0; i < m_Count; i++) if (Done(i)) doneN++;
            bool allDone = m_Count > 0 && doneN >= m_Count;
            if (m_Count > 0 && !allDone) { m_SeenIncomplete = true; m_DoneAt = -1f; }
            else if (allDone && m_DoneAt < 0f) m_DoneAt = m_SeenIncomplete ? m_Time : -999f;
            float sinceDone = allDone ? m_Time - m_DoneAt : -1f;
            float alpha = allDone ? Mathf.Clamp01(1f - (sinceDone - doneHold) / 0.8f) : 1f;
            bool show = Visible && m_Count > 0 && alpha > 0.001f;
            UIUtil.SetActive(root, show);
            if (!show) { m_H = -1f; return; }
            if (group != null) group.alpha = alpha;
            bool flourish = allDone && sinceDone < doneHold + 0.8f;
            bool expanded = flourish || Hub || m_Time < m_ExpandUntil;
            int rows = (m_Count + 1) / 2;
            float target = expanded ? topHeight + rows * rowHeight + 18f : compactHeight;
            m_H = m_H < 0f ? target : Mathf.Lerp(m_H, target, Application.isPlaying ? 1f - Mathf.Exp(-10f * dt) : 1f);
            root.sizeDelta = new Vector2(root.sizeDelta.x, m_H);
            if (title != null)
            {
                title.text = flourish ? Fener.Core.Loc.T("st.hudDone") : expanded ? Fener.Core.Loc.F("st.hud", doneN, m_Count) : Fener.Core.Loc.F("st.hudShort", doneN, m_Count);
                title.color = flourish ? UIColors.GoodInk : UIColors.InkSoft;
            }
            bool mini = !expanded && m_H < compactHeight + 8f;
            for (int i = 0; i < (miniBoxes != null ? miniBoxes.Length : 0); i++)
            {
                bool on = mini && i < m_Count;
                Image b = miniBoxes[i], mk = miniMarks != null && i < miniMarks.Length ? miniMarks[i] : null;
                if (b != null) UIUtil.SetActive(b, on);
                if (mk == null) continue;
                var it = m_Items[i];
                bool part = it.installed > 0 && !Done(i);
                UIUtil.SetActive(mk, on && (part || Done(i)));
                if (on && (part || Done(i)))
                {
                    mk.sprite = Done(i) ? markDone : markPartial;
                    mk.color = Done(i) ? UIColors.GoodInk : UIColors.A(UIColors.Ink, 0.85f);
                    float k = Done(i) ? 1.15f : Mathf.Lerp(0.32f, 0.6f, it.total > 0 ? (float)it.installed / it.total : 0f);
                    mk.rectTransform.localScale = new Vector3(k, k, 1f);
                    var bp = b != null ? b.rectTransform.anchoredPosition : mk.rectTransform.anchoredPosition;
                    mk.rectTransform.anchoredPosition = Done(i) ? bp + new Vector2(2f, 3f) : bp; // tik kutudan taşar (elle atılmış gibi), nokta ortada
                }
                if (b != null) b.color = Done(i) ? UIColors.A(UIColors.GoodInk, 0.9f) : UIColors.A(UIColors.Ink, 0.75f);
            }
            for (int i = 0; i < Slots; i++)
            {
                int r = i / 2;
                bool on = expanded && i < m_Count && m_H >= topHeight + (r + 1) * rowHeight - 4f;
                var l = labels[i];
                Image b = boxes != null && i < boxes.Length ? boxes[i] : null, t = ticks != null && i < ticks.Length ? ticks[i] : null, h = highlights != null && i < highlights.Length ? highlights[i] : null;
                if (l != null) UIUtil.SetActive(l, on);
                if (b != null) UIUtil.SetActive(b, on);
                if (!on) { if (t != null) UIUtil.SetActive(t, false); if (h != null) UIUtil.SetActive(h, false); continue; }
                var it = m_Items[i];
                bool done = Done(i);
                if (l != null) { l.text = done ? it.name : it.name + " " + it.installed + "/" + it.total; l.color = done ? UIColors.GoodInk : UIColors.Ink; }
                if (t != null) UIUtil.SetActive(t, done);
                if (b != null) b.color = done ? UIColors.A(UIColors.GoodInk, 0.9f) : UIColors.A(UIColors.Ink, 0.8f);
                if (h != null)
                {
                    float age = m_Time - m_Hl[i];
                    float a = age < 0f ? 0f : (age <= highlightHold ? 1f : Mathf.Clamp01(1f - (age - highlightHold) / Mathf.Max(0.01f, highlightFade)));
                    UIUtil.SetActive(h, a > 0.001f);
                    if (a > 0.001f && l != null)
                    {
                        h.fillAmount = UIUtil.EaseOutCubic(Mathf.Clamp01(age / 0.35f));
                        h.color = UIColors.A(highlightColor, highlightColor.a * a);
                        var hr = h.rectTransform; var lr = l.rectTransform;
                        hr.sizeDelta = new Vector2(Mathf.Min(lr.sizeDelta.x, l.preferredWidth) + 18f, hr.sizeDelta.y);
                    }
                }
            }
            if (flourish && sinceDone < 0.05f) m_Pulse = 1.6f;
            m_Pulse = Mathf.MoveTowards(m_Pulse, 0f, dt * 2.2f);
            float kk = 1f + Mathf.Sin(m_Pulse * 9f) * m_Pulse * 0.05f;
            root.localScale = new Vector3(kk, kk, 1f) * BaseScale;
            root.localRotation = Quaternion.Euler(0, 0, m_Rot + Mathf.Sin(m_Pulse * 12f) * m_Pulse * 1.6f);
        }

        /// <summary>Kurulumda verilen ölçek (ilk karede okunur).</summary>
        public float BaseScale { get; private set; } = 1f;
    }
}
