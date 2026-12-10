// Üreticiler için ortak geometri yardımcıları (halka dilimi prizması, kutupsal nokta, çit/korkuluk vb.).
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class GenUtil
    {
        // [LEFTOVERS] Koyu cam pencere (eski opak ışıklı sarı cam yerine). "WindowDark" malzemesi: parlak (yansıyan) koyu cam;
        // vertex rengi hem renk hem soluk ışıma. glow 0..1: arkada ışıklı oda varsa alttan sıcak iç ışık (üstte daha soluk).
        // Yerel XY düzleminde, +Z'ye (dışarı) bakar; c = camın merkezi, depth = cam kalınlığı. Üstüne soluk çapraz yansıma şeridi.
        public static Color DarkGlassColor => new Color(0.075f, 0.09f, 0.115f);
        public static Color GlassWarm(float glow, float k) => Color.Lerp(DarkGlassColor, Pal.Mul(Pal.Mix(Pal.GlowWarm, Pal.Glow, 0.45f), k), Mathf.Clamp01(glow));

        public static void DarkGlassPane(MeshBuilder b, Vector3 c, float w, float h, float depth, float glow)
        {
            b.SetSlot("WindowDark");
            Color hi = GlassWarm(glow * 0.8f, 0.28f), mid = GlassWarm(glow, 0.38f), lo = GlassWarm(glow, 0.46f);
            float third = h / 3f;
            b.Color = hi; b.Box(c + new Vector3(0, third, 0), new Vector3(w, third, depth));
            b.Color = mid; b.Box(c, new Vector3(w, third, depth));
            b.Color = lo; b.Box(c + new Vector3(0, -third, 0), new Vector3(w, third, depth));
            // soluk yansıma: soldan sağa yükselen iki eğik şerit (gökyüzü/ışın yansıması hissi)
            float z = c.z + depth * 0.5f + 0.003f, x0 = c.x - w * 0.5f, x1 = c.x + w * 0.5f;
            void Streak(float yl, float yr, float t, float amt)
            {
                b.Color = Color.Lerp(hi, new Color(0.48f, 0.56f, 0.66f), amt);
                b.QuadOut(new Vector3(x0, c.y + yl * h, z), new Vector3(x1, c.y + yr * h, z), new Vector3(x1, c.y + (yr + t) * h, z), new Vector3(x0, c.y + (yl + t) * h, z), Vector3.forward);
            }
            Streak(-0.12f, 0.24f, 0.13f, 0.2f);
            Streak(0.08f, 0.40f, 0.05f, 0.15f);
            b.SetSlot("Main");
        }

        public static Vector3 Polar(float deg, float r, float y)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        /// <summary>Halka dilimi prizması (r0..r1, a0..a1 derece, y0..y1). subdiv = yay bölme sayısı.</summary>
        public static void Sector(MeshBuilder b, float r0, float r1, float a0, float a1, float y0, float y1, int subdiv = 1, bool sides = true)
        {
            for (int s = 0; s < subdiv; s++)
            {
                float s0 = Mathf.Lerp(a0, a1, s / (float)subdiv), s1 = Mathf.Lerp(a0, a1, (s + 1) / (float)subdiv);
                Vector3 i0b = Polar(s0, r0, y0), i1b = Polar(s1, r0, y0), o0b = Polar(s0, r1, y0), o1b = Polar(s1, r1, y0);
                Vector3 i0t = Polar(s0, r0, y1), i1t = Polar(s1, r0, y1), o0t = Polar(s0, r1, y1), o1t = Polar(s1, r1, y1);
                Vector3 mid = Polar((s0 + s1) * 0.5f, 1f, 0f);
                b.QuadOut(i0t, i1t, o1t, o0t, Vector3.up);
                b.QuadOut(i0b, o0b, o1b, i1b, Vector3.down);
                b.QuadOut(o0b, o1b, o1t, o0t, mid);
                if (r0 > 0.001f) b.QuadOut(i0b, i0t, i1t, i1b, -mid);
                if (sides)
                {
                    if (s == 0) { Vector3 t0 = Polar(s0 - 90f, 1f, 0f); b.QuadOut(i0b, o0b, o0t, i0t, t0); }
                    if (s == subdiv - 1) { Vector3 t1 = Polar(s1 + 90f, 1f, 0f); b.QuadOut(i1b, i1t, o1t, o1b, t1); }
                }
            }
        }

        /// <summary>Dikdörtgen tahta paneli üzerinde rastgele renk sapmasıyla yatay tahtalar.</summary>
        public static Color Vary(MeshBuilder b, Color c, float amount)
        {
            float m = 1f + b.Rand(-amount, amount);
            return new Color(c.r * m, c.g * m, c.b * m, c.a);
        }
    }
}
