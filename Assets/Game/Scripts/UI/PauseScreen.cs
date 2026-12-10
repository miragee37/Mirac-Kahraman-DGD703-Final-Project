// Mola dosyası (Esc): oyun durmaz. Devam, Ayarlar, Oyuncular, Ana Menüye Dön (onaylı). Relay ise davet kodu + kopyala.
using System;
using Fener.Network;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class PauseScreen : UIScreen
    {
        public InkMenuItem resumeItem;
        public InkMenuItem settingsItem;
        public InkMenuItem playersItem;
        public InkMenuItem leaveItem;
        public RectTransform codeRow;
        public Text codeText;
        public Button copyButton;
        public Text copyLabel;
        public Text roomInfo;

        public event Action OnResume, OnSettings, OnPlayers, OnLeave;
        float m_CopiedTimer;
        public string DemoCode;

        protected override void OnInit()
        {
            if (resumeItem != null) resumeItem.AddListener(() => OnResume?.Invoke());
            if (settingsItem != null) settingsItem.AddListener(() => OnSettings?.Invoke());
            if (playersItem != null) playersItem.AddListener(() => OnPlayers?.Invoke());
            if (leaveItem != null) leaveItem.AddListener(() => OnLeave?.Invoke());
            if (copyButton != null) copyButton.onClick.AddListener(() =>
            {
                var cm = ConnectionManager.Instance;
                if (cm != null) cm.CopyJoinCodeToClipboard();
                m_CopiedTimer = 2f; UISound.Click();
            });
        }

        protected override void Step(float dt)
        {
            string code = DemoCode;
            var cm = ConnectionManager.Instance;
            if (string.IsNullOrEmpty(code) && cm != null) code = cm.JoinCode;
            if (codeRow != null) UIUtil.SetActive(codeRow, !string.IsNullOrEmpty(code));
            if (codeText != null) codeText.text = code ?? "";
            m_CopiedTimer -= dt;
            if (copyLabel != null) copyLabel.text = m_CopiedTimer > 0f ? UIStrings.Copied : UIStrings.Copy;
            if (roomInfo != null)
            {
                string s = "";
                if (cm != null && cm.IsInGame)
                {
                    if (cm.Mode == ConnectionMode.IP && cm.State == ConnectionState.Host) s = ConnectionManager.GetLocalIPv4() + " : " + cm.DefaultPort;
                }
                roomInfo.text = s;
            }
        }
    }
}
