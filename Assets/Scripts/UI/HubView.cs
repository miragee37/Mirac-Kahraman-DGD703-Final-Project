// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== kulübe şeridi
    [Serializable]
    public class HubView
    {
        public RectTransform root;
        public Text title;
        public Text ready;
        public Text hint;
        public Text leading;
        public Image[] readyTicks;
        public Image[] readyPeople;
        public RectTransform codeSlip;
        public Text codeText;
        public bool Active { get; set; }
        public string Title { get; set; } = "";
        public int ReadyCount { get; set; }
        public int PlayerCount { get; set; } = 1;
        public string Hint { get; set; } = "";
        public string Leading { get; set; } = "";
        public string JoinCode { get; set; } = "";
        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Active);
            if (codeSlip != null) UIUtil.SetActive(codeSlip, Active && !string.IsNullOrEmpty(JoinCode));
            if (!Active) return;
            if (title != null) title.text = Title;
            if (ready != null) ready.text = UIStrings.F(UIStrings.HubReady, ReadyCount, PlayerCount);
            if (hint != null) hint.text = Hint;
            if (leading != null) { leading.text = Leading; UIUtil.SetActive(leading, !string.IsNullOrEmpty(Leading)); }
            if (readyPeople != null)
                for (int i = 0; i < readyPeople.Length; i++)
                {
                    bool exists = i < PlayerCount;
                    if (readyPeople[i] != null) { UIUtil.SetActive(readyPeople[i], exists); readyPeople[i].color = i < ReadyCount ? UIColors.Ink : UIColors.A(UIColors.Ink, 0.3f); }
                    if (readyTicks != null && i < readyTicks.Length && readyTicks[i] != null) UIUtil.SetActive(readyTicks[i], exists && i < ReadyCount);
                }
            if (codeText != null) codeText.text = JoinCode;
        }
    }
}
