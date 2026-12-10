// Split from UIStyle.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    /// <summary>İşletim sisteminden dinamik font: Georgia/Cambria (başlık, defter), Bahnschrift/Segoe UI (sayı, etiket),
    /// Courier New (daktilo), Segoe Print (el yazısı). Bulunamazsa yerleşik font.</summary>
    public static class FontProvider
    {
        static readonly Font[] s_Fonts = new Font[6];
        static HashSet<string> s_Installed;

        static string[] Candidates(FontRole r)
        {
            switch (r)
            {
                case FontRole.Heading: return new[] { "Georgia", "Cambria", "Constantia", "Times New Roman" };
                case FontRole.Body: return new[] { "Georgia", "Cambria", "Constantia", "Times New Roman" };
                case FontRole.Numbers: return new[] { "Bahnschrift", "Segoe UI", "Tahoma", "Arial" };
                case FontRole.Typewriter: return new[] { "Courier New", "Consolas", "Lucida Console" };
                case FontRole.Hand: return new[] { "Segoe Print", "Ink Free", "Gabriola", "Georgia" };
                case FontRole.Stamp: return new[] { "Bahnschrift", "Segoe UI", "Arial" };
            }
            return new[] { "Arial" };
        }

        static bool IsInstalled(string n)
        {
            if (s_Installed == null)
            {
                s_Installed = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                try { foreach (var f in Font.GetOSInstalledFontNames()) s_Installed.Add(f); } catch { }
            }
            return s_Installed.Count == 0 || s_Installed.Contains(n);
        }

        public static Font Get(FontRole role)
        {
            int i = (int)role;
            if (s_Fonts[i] != null) return s_Fonts[i];
            var names = new List<string>();
            foreach (var n in Candidates(role)) if (IsInstalled(n)) names.Add(n);
            Font f = null;
            if (names.Count > 0)
            {
                try { f = Font.CreateDynamicFontFromOSFont(names.ToArray(), 32); } catch { f = null; }
                if (f != null) f.name = "OS_" + names[0];
            }
            if (f == null) f = Builtin;
            s_Fonts[i] = f;
            return f;
        }

        public static string Describe(FontRole r) { var f = Get(r); return f != null ? f.name : "-"; }

        public static Font Builtin
        {
            get
            {
                Font f = null;
                try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                return f;
            }
        }

        /// <summary>Kökün altındaki tüm UIFont bileşenlerine fontu uygular.</summary>
        public static void ApplyAll(GameObject root)
        {
            if (root == null) return;
            foreach (var f in root.GetComponentsInChildren<UIFont>(true)) f.Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { for (int i = 0; i < s_Fonts.Length; i++) s_Fonts[i] = null; s_Installed = null; }
    }
}
