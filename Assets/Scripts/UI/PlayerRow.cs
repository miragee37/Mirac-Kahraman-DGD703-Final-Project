// Split from PlayersPanel.cs (one type per file).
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
}
