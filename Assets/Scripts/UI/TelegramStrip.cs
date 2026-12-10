// Bağlantı durumu telgraf şeridi: "TELGRAF: BAĞLANILIYOR... STOP" — harfler daktilo gibi akar, şerit aşağıdan kayar.
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class TelegramStrip : UIWidget
    {
        public RectTransform strip;
        public Text text;
        [Tooltip("Harf/sn")] public float typeSpeed = 55f;
        public float hiddenY = -160f;

        string m_Full = "";
        int m_Shown;
        float m_Acc, m_Hold, m_T;
        bool m_Persistent;
        Vector2 m_Pos; bool m_PosSet;

        public void Show(string status, bool persistent = false, float hold = 7f)
        {
            EnsureInit();
            if (string.IsNullOrEmpty(status)) return;
            string s = UIStrings.TelegramPrefix + ": " + UIStrings.Upper(status.Trim().TrimEnd('.', '!')) + "  " + UIStrings.TelegramStop;
            if (s != m_Full) { m_Full = s; m_Shown = 0; m_Acc = 0f; }
            m_Persistent = persistent; m_Hold = hold;
        }

        public void ShowImmediate(string status) { Show(status, true); m_Shown = m_Full.Length; m_T = 1f; Step(0f); }

        public void Clear() { m_Persistent = false; m_Hold = 0f; }

        protected override void Step(float dt)
        {
            if (strip == null) return;
            if (!m_PosSet) { m_Pos = strip.anchoredPosition; m_PosSet = true; }
            if (!m_Persistent) m_Hold -= dt;
            bool on = !string.IsNullOrEmpty(m_Full) && (m_Persistent || m_Hold > 0f);
            m_T = Mathf.MoveTowards(m_T, on ? 1f : 0f, dt * (on ? 4f : 2.5f));
            float e = on ? UIUtil.EaseOutBack(m_T, 1.2f) : UIUtil.EaseOutCubic(m_T);
            strip.anchoredPosition = new Vector2(m_Pos.x, Mathf.LerpUnclamped(m_Pos.y + hiddenY, m_Pos.y, e));
            UIUtil.SetActive(strip, m_T > 0.001f);
            if (m_Shown < m_Full.Length && m_T > 0.5f)
            {
                m_Acc += dt * typeSpeed;
                while (m_Acc >= 1f && m_Shown < m_Full.Length) { m_Acc -= 1f; if (m_Full[m_Shown] != ' ') UISound.Type(); m_Shown++; }
            }
            if (text != null) text.text = m_Full.Substring(0, Mathf.Min(m_Shown, m_Full.Length));
        }
    }
}
