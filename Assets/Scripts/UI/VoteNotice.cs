// Split from VoteBoard.cs (one type per file).
using System;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class VoteNotice
    {
        public RectTransform root;
        public Button voteButton;
        public Text title;
        public Text description;
        public Text votes;
        public Image mineCircle;
        public Text mineText;
        public Button hostButton;
        public Text hostText;
        public RectTransform hostStamp;
        [NonSerialized] public float lift, hover;
    }
}
