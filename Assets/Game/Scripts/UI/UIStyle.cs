// Arayüz ortak stili: palet, işletim sistemi fontları (çalışma anında yüklenir, projeye font dosyası KOPYALANMAZ),
// arayüz sesleri, el ile ilerletilebilen arayüz saati (önizleme/ekran görüntüsü için) ve küçük yay (spring) yardımcısı.
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public static class UIColors
    {
        static Color H(int h, float a = 1f) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);
        public static readonly Color Paper = H(0xE9DFC7);
        public static readonly Color PaperWarm = H(0xEFE2BE);
        public static readonly Color PaperShade = H(0xCDBF9F);
        public static readonly Color Ink = H(0x2A2620);
        public static readonly Color InkSoft = H(0x3B352C);
        public static readonly Color InkFaded = H(0x6A6152);
        public static readonly Color InkBlue = H(0x26304F);
        public static readonly Color StampRed = H(0xB3362C);
        public static readonly Color StampRedDark = H(0x8E2420);
        public static readonly Color GoodInk = H(0x3C5A36);
        public static readonly Color Brass = H(0xB88A3E);
        public static readonly Color BrassLight = H(0xEBC97F);
        public static readonly Color BrassInk = H(0x2E1F0C);
        public static readonly Color Night = H(0x141A2E);
        public static readonly Color NightMid = H(0x26304F);
        public static readonly Color Warm = H(0xFFC867);
        public static readonly Color Orange = H(0xFF9E3D);
        public static readonly Color Ghost = H(0x7FE3E0);
        public static readonly Color Telegram = H(0xEADDB0);
        public static readonly Color Kraft = H(0xB18E5E);
        public static readonly Color Ruled = H(0x6F86A8);
        public static readonly Color Clear = new Color(1, 1, 1, 0);
        public static Color A(Color c, float a) { c.a = a; return c; }
    }

    public enum FontRole { Heading = 0, Body = 1, Numbers = 2, Typewriter = 3, Hand = 4, Stamp = 5 }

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

    /// <summary>Arayüz animasyon saati. Manual=true iken bileşenler kendi Update'leriyle ilerlemez; önizleme Advance ile ilerletir.</summary>
    public static class UIClock
    {
        public static bool Manual;
        /// <summary>Önizleme/test: kökteki tüm etkin UIWidget'ları verilen süre kadar ilerletir.</summary>
        public static void Advance(GameObject root, float seconds, float dt = 1f / 30f)
        {
            if (root == null) return;
            float t = 0f;
            while (t < seconds - 1e-4f)
            {
                float step = Mathf.Min(dt, seconds - t);
                foreach (var w in root.GetComponentsInChildren<UIWidget>(false)) if (w != null && w.gameObject.activeInHierarchy) w.Tick(step);
                t += step;
            }
            Canvas.ForceUpdateCanvases();
        }
    }

    /// <summary>Kritik sönümlü olmayan yay: ibreler, damga, kâğıt geçişleri.</summary>
    public struct Spring
    {
        public float value, velocity;
        public Spring(float v) { value = v; velocity = 0f; }
        /// <param name="freq">Hz</param><param name="damping">0..1 (1 = kritik)</param>
        public float Step(float target, float freq, float damping, float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            float w = freq * 2f * Mathf.PI;
            float f = 1f + 2f * dt * damping * w;
            float oo = w * w, hoo = dt * oo, hhoo = dt * hoo;
            float detInv = 1f / (f + hhoo);
            float detX = f * value + dt * velocity + hhoo * target;
            float detV = velocity + hoo * (target - value);
            value = detX * detInv; velocity = detV * detInv;
            return value;
        }
    }

    public static class UIUtil
    {
        public static float EaseOutBack(float t, float s = 1.4f) { t = Mathf.Clamp01(t) - 1f; return t * t * ((s + 1f) * t + s) + 1f; }
        public static float EaseOutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
        public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static void SetAlpha(Graphic g, float a) { if (g == null) return; var c = g.color; c.a = a; g.color = c; }
        public static void SetActive(Component c, bool on) { if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }
        public static void SetActive(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }
        /// <summary>Kararlı sözde rastgele (kâğıt eğimleri için).</summary>
        public static float Rand(int seed, float min, float max) { uint h = (uint)(seed * 2654435761u); h ^= h >> 13; h *= 1274126177u; return Mathf.Lerp(min, max, (h & 0xFFFF) / 65535f); }
    }
}
