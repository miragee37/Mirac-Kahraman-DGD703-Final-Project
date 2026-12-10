// Arayüz tercihleri: HUD boyutu (%70–120, varsayılan %90, kaydedilir) ve "Arayüzü gizle" (F1; ekran görüntüsü / video için, kaydedilmez).
using System;
using UnityEngine;

namespace Fener.UI
{
    public static class UIPrefs
    {
        const string KeyScale = "fener.uiScale";
        static float s_Scale = -1f;
        static bool s_Hide;
        public static event Action OnChanged;

        public static float HudScale
        {
            get { if (s_Scale < 0f) s_Scale = Mathf.Clamp(PlayerPrefs.GetFloat(KeyScale, 0.9f), 0.7f, 1.2f); return s_Scale; }
            set { float v = Mathf.Clamp(value, 0.7f, 1.2f); if (Mathf.Approximately(v, HudScale)) return; s_Scale = v; PlayerPrefs.SetFloat(KeyScale, v); PlayerPrefs.Save(); OnChanged?.Invoke(); }
        }

        public static bool HideHud
        {
            get => s_Hide;
            set { if (s_Hide == value) return; s_Hide = value; OnChanged?.Invoke(); }
        }

        public static void ResetToDefaults() { HudScale = 0.9f; HideHud = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Scale = -1f; s_Hide = false; OnChanged = null; }
    }
}
