// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class PromptView
    {
        public PromptRow main;
        public PromptRow secondary;
        public string MainText { get; set; } = "";
        public string SecondaryText { get; set; } = "";
        public float Hold01 { get; set; }
        public bool Actionable { get; set; } = true;
        public void Step(float dt, Sprite mouseL, Sprite mouseR)
        {
            main?.Set(MainText, Hold01, Actionable, mouseL, mouseR);
            secondary?.Set(SecondaryText, 0f, false, mouseL, mouseR); // [v0.15.2] ikincil satırda tuş nabzı yok (actionable yalnız nabzı etkiler)
            main?.Step(dt); secondary?.Step(dt);
        }
    }
}
