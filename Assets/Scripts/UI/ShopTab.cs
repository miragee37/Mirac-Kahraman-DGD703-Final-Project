// Split from ShopScreen.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>[M3 UI] Kâğıt dizin sekmesi.</summary>
    [Serializable]
    public class ShopTab
    {
        public Button button;
        public Image tabImage;
        public Text label;
    }
}
