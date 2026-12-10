// Split from SettingsPanel.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class SettingsTab
    {
        public Button button;
        public Image tabImage;
        public Text label;
        public RectTransform page;
    }
}
