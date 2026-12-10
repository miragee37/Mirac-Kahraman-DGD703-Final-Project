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
    public class SwatchButton
    {
        public Button button;
        public Image paint;
        public Image ring;
    }
}
