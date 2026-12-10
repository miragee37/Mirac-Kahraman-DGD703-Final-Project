// Split from WardrobePanel.cs (one type per file).
using System;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class HatButton
    {
        public Button button;
        public Image icon;
        public Image ring;
        public RectTransform lockStamp;
        [NonSerialized] public bool hovered;
    }
}
