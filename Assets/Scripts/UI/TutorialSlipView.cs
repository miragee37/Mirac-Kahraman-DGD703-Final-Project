// Split from FirstNightGuide.cs (one type per file).
using System;
using Fener.Core;
using Fener.AI;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>HUD'daki talimat fişi (UIBuilder kurar).</summary>
    [Serializable]
    public class TutorialSlipView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text title, step, body, skip;
        public RectTransform stamp;
        public Text stampText;
        [NonSerialized] public bool Visible;
        [NonSerialized] public bool Done;
        float m_T, m_Pop, m_StampT;
        Vector2 m_Base; bool m_HasBase;

        /// <summary>titleText/skipText null → ilk gece rehberinin başlığı ve atlama yazısı ([EĞİTİM] kulübe eğitimi kendi metnini verir).</summary>
        public void Set(string stepText, string bodyText, bool done, string titleText = null, string skipText = null)
        {
            if (root == null) return;
            if (body != null && body.text != bodyText) { body.text = bodyText; m_Pop = 1f; }
            if (step != null) step.text = stepText ?? "";
            if (done && !Done) m_StampT = 0f;
            Done = done;
            if (stamp != null) UIUtil.SetActive(stamp, done);
            if (title != null) title.text = titleText ?? UIStrings.TutTitle;
            if (skip != null) { skip.text = skipText ?? UIStrings.TutSkip; UIUtil.SetActive(skip, !done); }
        }

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_HasBase) { m_Base = root.anchoredPosition; m_HasBase = true; }
            m_T = Mathf.MoveTowards(m_T, Visible ? 1f : 0f, dt * (Visible ? 2.6f : 3.5f));
            bool show = m_T > 0.001f;
            UIUtil.SetActive(root, show);
            if (!show) return;
            float e = Visible ? UIUtil.EaseOutBack(m_T, 1.2f) : UIUtil.EaseOutCubic(m_T);
            root.anchoredPosition = m_Base + new Vector2(Mathf.Lerp(-560f, 0f, e), 0f);
            if (group != null) group.alpha = Mathf.Clamp01(m_T * 1.4f);
            m_Pop = Mathf.MoveTowards(m_Pop, 0f, dt * 3f);
            if (body != null) body.rectTransform.localScale = Vector3.one * (1f + UIUtil.EaseInCubic(m_Pop) * 0.06f);
            if (stamp != null && Done)
            {
                m_StampT = Mathf.MoveTowards(m_StampT, 1f, dt * 3f);
                float k = Mathf.LerpUnclamped(2.2f, 1f, UIUtil.EaseOutBack(m_StampT, 2.2f));
                stamp.localScale = Vector3.one * k * 0.7f;
            }
        }
    }
}
