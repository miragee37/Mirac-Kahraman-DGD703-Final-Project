// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== kendi mikrofonum
    [Serializable]
    public class VoiceView
    {
        public RectTransform root;
        public Image mic;
        public Image slash;
        public Image[] levels;
        public RectTransform pttKey;
        public Text status;
        public bool HasMic { get; set; } = true;
        public bool Transmitting { get; set; }
        public bool PushToTalk { get; set; } = true;
        public bool Muted { get; set; }
        public float Level { get; set; }
        float m_Level;
        public void Step(float dt)
        {
            if (root == null) return;
            m_Level = Mathf.MoveTowards(m_Level, Transmitting ? Mathf.Clamp01(Level * 9f) : 0f, dt * 6f);
            bool bad = !HasMic || Muted;
            if (mic != null) mic.color = Transmitting ? UIColors.Warm : UIColors.A(UIColors.Paper, bad ? 0.45f : 0.75f);
            if (slash != null) UIUtil.SetActive(slash, bad);
            if (levels != null)
                for (int i = 0; i < levels.Length; i++)
                    if (levels[i] != null) levels[i].color = (m_Level * levels.Length > i + 0.2f) ? UIColors.Warm : UIColors.A(UIColors.Paper, 0.22f);
            if (pttKey != null) UIUtil.SetActive(pttKey, PushToTalk && HasMic && !Muted && !Transmitting);
            if (status != null)
            {
                string s = !HasMic ? UIStrings.MicNone : (Muted ? UIStrings.MicMuted : (PushToTalk && !Transmitting ? UIStrings.MicPtt : ""));
                status.text = s;
            }
        }
    }
}
