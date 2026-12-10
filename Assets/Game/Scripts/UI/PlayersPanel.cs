// Bekçi listesi (Tab): renk, ad, kaptan/sen/hayalet etiketi, konuşma, gecikme (ms), sustur, kaptan için "At".
using System;
using System.Collections.Generic;
using Fener.Network;
using Fener.Player;
using Fener.Voice;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class PlayerRow
    {
        public RectTransform root;
        public Image swatch;
        public Image ghostIcon;
        public Text name;
        public Text tags;
        public Image speaker;
        public Text ping;
        public Button muteButton;
        public Text muteText;
        public Button kickButton;
        [NonSerialized] public ulong clientId;
    }

    public class PlayersPanel : UIScreen
    {
        public PlayerRow[] rows;
        public Text hint;
        public ConfirmDialog confirm;

        public struct DemoPlayer { public string name; public int color; public bool host, you, ghost, talking, muted; public int ping; }
        public List<DemoPlayer> demo;
        float m_Time;

        protected override void OnInit()
        {
            if (rows == null) return;
            foreach (var r in rows)
            {
                var row = r;
                if (row.muteButton != null) row.muteButton.onClick.AddListener(() =>
                {
                    bool m = !VoicePlayback.IsMuted(row.clientId);
                    VoicePlayback.SetMuted(row.clientId, m);
                    UISound.Click();
                });
                if (row.kickButton != null) row.kickButton.onClick.AddListener(() =>
                {
                    var p = PlayerController.Get(row.clientId);
                    string n = p != null ? p.Nickname : ("#" + row.clientId);
                    ulong id = row.clientId;
                    UISound.Click();
                    if (confirm != null) confirm.Ask(UIStrings.F(UIStrings.PlayersKickConfirm, n), () => { if (ConnectionManager.Instance != null) ConnectionManager.Instance.Kick(id); }, UIStrings.PlayersKick);
                    else if (ConnectionManager.Instance != null) ConnectionManager.Instance.Kick(id);
                });
            }
        }

        static int RttTo(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return -1;
            var t = nm.NetworkConfig.NetworkTransport as UnityTransport;
            if (t == null) return -1;
            try
            {
                if (nm.IsServer) return clientId == NetworkManager.ServerClientId ? 0 : (int)t.GetCurrentRtt(clientId);
                if (clientId == nm.LocalClientId) return (int)t.GetCurrentRtt(NetworkManager.ServerClientId);
            }
            catch { }
            return -1;
        }

        protected override void Step(float dt)
        {
            if (rows == null) return;
            m_Time += dt;
            var list = new List<(ulong id, string name, int color, bool host, bool you, bool ghost, bool talking, bool muted, int ping)>();
            if (demo != null)
            {
                ulong i = 0;
                foreach (var d in demo) list.Add((i++, d.name, d.color, d.host, d.you, d.ghost, d.talking, d.muted, d.ping));
            }
            else
            {
                var local = PlayerController.Local;
                foreach (var p in PlayerController.All)
                {
                    if (p == null || !p.IsSpawned) continue;
                    bool host = p.OwnerClientId == NetworkManager.ServerClientId;
                    list.Add((p.OwnerClientId, p.Nickname, p.ColorIndex, host, p == local, p.IsGhost, p.IsTalking, VoicePlayback.IsMuted(p.OwnerClientId), RttTo(p.OwnerClientId)));
                }
                list.Sort((a, b) => a.id.CompareTo(b.id));
            }
            var netm = NetworkManager.Singleton;
            bool iAmHost = demo != null ? demo.Exists(d => d.you && d.host) : (netm != null && netm.IsServer);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null || r.root == null) continue;
                bool on = i < list.Count;
                UIUtil.SetActive(r.root, on);
                if (!on) continue;
                var e = list[i];
                r.clientId = e.id;
                if (r.swatch != null) { UIUtil.SetActive(r.swatch, !e.ghost); r.swatch.color = PlayerCosmetics.GetColor(e.color); }
                if (r.ghostIcon != null) UIUtil.SetActive(r.ghostIcon, e.ghost);
                if (r.name != null) { r.name.text = e.name; r.name.color = e.ghost ? UIColors.InkBlue : UIColors.Ink; }
                if (r.tags != null)
                {
                    string t = "";
                    if (e.host) t += UIStrings.PlayersHost;
                    if (e.you) t += (t.Length > 0 ? " · " : "") + UIStrings.PlayersYou;
                    if (e.ghost) t += (t.Length > 0 ? " · " : "") + UIStrings.PlayersGhost;
                    r.tags.text = UIStrings.Upper(t);
                }
                if (r.speaker != null)
                {
                    UIUtil.SetActive(r.speaker, e.talking && !e.muted);
                    float p = 1f + Mathf.Abs(Mathf.Sin(m_Time * 9f + i)) * 0.15f;
                    r.speaker.rectTransform.localScale = new Vector3(p, p, 1f);
                }
                if (r.ping != null) r.ping.text = e.ping >= 0 ? UIStrings.F(UIStrings.PlayersPing, e.ping) : UIStrings.PlayersNoPing;
                if (r.muteButton != null)
                {
                    UIUtil.SetActive(r.muteButton, !e.you);
                    if (r.muteText != null) { r.muteText.text = e.muted ? UIStrings.PlayersUnmute : UIStrings.PlayersMute; r.muteText.color = e.muted ? UIColors.StampRed : UIColors.InkSoft; }
                }
                if (r.kickButton != null) UIUtil.SetActive(r.kickButton, iAmHost && !e.you);
            }
        }
    }
}
