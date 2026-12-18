// Mola dosyası (Esc): Devam, Ayarlar, Oyuncular, Ana Menüye Dön (onaylı). Relay ise davet kodu + kopyala.
// [UI/UX course] SOLO (tek oyuncu) iken oyun GERÇEKTEN durur: IslandUIController mola açıkken GamePause.Set(true) çağırır
// (Time.timeScale = 0, AudioListener.pause, sunucu saatleri dondurulur). ÇEVRİMİÇİ çok oyunculuda dünya herkes için duramaz:
// oyun sürer ve not satırı "Çevrimiçi: oyun devam ediyor" der. UI ölçeksiz zamanla çalışır (UIWidget + DOTween SetUpdate(true)).
using System;
using Fener.Network;
using Unity.Netcode;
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
        [Tooltip("[UI/UX] Note line under the title: 'Game paused' (solo) / 'Online: the game keeps running' (multiplayer)")]
        public Text note;

        public event Action OnResume, OnSettings, OnPlayers, OnLeave;
        float m_CopiedTimer;
        public string DemoCode;
        /// <summary>Preview only: -1 = live, 0 = show as solo, 1 = show as online.</summary>
        [NonSerialized] public int DemoOnline = -1;

        /// <summary>[UI/UX] Can the world freeze? Solo mode, or a host that is the only connected player.</summary>
        public static bool CanFreezeWorld
        {
            get
            {
                var cm = ConnectionManager.Instance;
                if (cm == null || !cm.IsInGame) return false;
                if (cm.IsSolo) return true;
                var net = NetworkManager.Singleton;
                return net != null && net.IsServer && net.ConnectedClientsIds.Count <= 1;
            }
        }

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
            if (note != null)
            {
                bool online = DemoOnline >= 0 ? DemoOnline == 1 : !CanFreezeWorld;
                note.text = online ? UIStrings.PauseNoteOnline : UIStrings.PauseNoteSolo;
                note.color = online ? UIColors.StampRed : UIColors.A(UIColors.Ink, 0.85f);
            }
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
