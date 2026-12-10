// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>Arayüz sesleri (AudioManager id'leri). Hover/daktilo sesleri art arda yığılmasın diye kısılır.</summary>
    public static class UISound
    {
        static float s_LastHover = -1f, s_LastType = -1f, s_LastPaper = -1f, s_LastTick = -1f;
        static float Now => Time.unscaledTime;
        public static bool Muted;
        public static void Hover() { if (Muted || Now - s_LastHover < 0.05f) return; s_LastHover = Now; Sfx.PlayUI("ui_hover"); }
        public static void Click() { if (Muted) return; Sfx.PlayUI("ui_click"); }
        public static void Paper() { if (Muted || Now - s_LastPaper < 0.12f) return; s_LastPaper = Now; Sfx.PlayUI("ui_paper"); }
        public static void Stamp() { if (Muted) return; Sfx.PlayUI("ui_stamp"); }
        public static void Type() { if (Muted || Now - s_LastType < 0.045f) return; s_LastType = Now; Sfx.PlayUI("ui_type"); }
        public static void Tick() { if (Muted || Now - s_LastTick < 0.03f) return; s_LastTick = Now; Sfx.PlayUI("ui_hover"); }
        public static void Play(string id) { if (!Muted) Sfx.PlayUI(id); }
    }
}
