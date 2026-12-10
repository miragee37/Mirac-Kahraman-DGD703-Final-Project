// Yaratıklar: Sis Hortlağı (pelerin + ayrı parlayan gözler), martı (gövde + 2 kanat), yengeç (gövde + 2 kıskaç + 2 bacak grubu),
// bekçi kuşu (yuvarlak yardımcı kuş + fener), hayalet oyuncu (ruh gövdesi + kuyruk). Hareketli parçaların pivotu eklem noktasıdır.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class CreaturesGen
    {
        public static void Build()
        {
            Wraith();
            Seagull();
            Crab();
            KeeperBird();
            GhostWisp();
        }

        static ModelInfo Save(MeshBuilder b, string name, bool smooth = false) => Models.Save(b, name, "Creatures", smooth, 70f);

        // ------------------------------------------------------------------ Sis Hortlağı (pivot = ayak hizası, +Z ileri)
        static void Wraith()
        {
            var b = new MeshBuilder(1201) { Jitter = 0.05f };
            b.SetSlot("WraithBody");
            Color cloth = new Color(0.78f, 0.82f, 0.95f);
            Color clothDark = new Color(0.5f, 0.55f, 0.7f);
            var prof = new List<Vector2>
            {
                new Vector2(0.62f, 0.12f), new Vector2(0.52f, 0.55f), new Vector2(0.4f, 1.1f), new Vector2(0.32f, 1.55f),
                new Vector2(0.36f, 1.85f), new Vector2(0.38f, 1.98f), new Vector2(0.3f, 2.1f), new Vector2(0.24f, 2.2f),
                new Vector2(0.27f, 2.32f), new Vector2(0.26f, 2.46f), new Vector2(0.19f, 2.6f), new Vector2(0.08f, 2.72f), new Vector2(0f, 2.76f)
            };
            b.Push(); b.Scale(new Vector3(1f, 1f, 0.85f));
            b.Lathe(prof, 14, 0, s => GenUtil.Vary(b, s < 3 ? clothDark : cloth, 0.06f));
            // içi (alt açık kalmasın diye iç yüz)
            b.Color = Pal.Black;
            b.Lathe(new List<Vector2> { new Vector2(0f, 1.6f), new Vector2(0.6f, 0.13f) }, 14);
            // yırtık etek dişleri
            int teeth = 18;
            for (int i = 0; i < teeth; i++)
            {
                float a0 = i * 360f / teeth, a1 = (i + 1) * 360f / teeth, am = (a0 + a1) * 0.5f + b.Rand(-5f, 5f);
                float len = b.Rand(0.15f, 0.45f);
                Vector3 p0 = GenUtil.Polar(a0, 0.62f, 0.12f), p1 = GenUtil.Polar(a1, 0.62f, 0.12f);
                Vector3 tip = GenUtil.Polar(am, 0.66f + b.Rand(0f, 0.08f), 0.12f - len);
                b.Color = GenUtil.Vary(b, clothDark, 0.08f);
                b.DoubleTri(p0, tip, p1);
            }
            b.Pop();
            // yüz boşluğu (kapüşon içi, koyu)
            b.Color = Pal.Black;
            b.Icosphere(new Vector3(0, 2.36f, 0.14f), new Vector3(0.17f, 0.2f, 0.1f), 1);
            // kollar: omuzdan sarkan uzun yenler
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = new Vector3(s * 0.34f, 1.92f, 0.02f);
                Vector3 el = new Vector3(s * 0.46f, 1.45f, 0.18f);
                Vector3 wr = new Vector3(s * 0.42f, 1.05f, 0.34f);
                b.Color = cloth;
                b.Rod(sh, el, 0.11f, 7, true, 0.12f);
                b.Rod(el, wr, 0.12f, 7, false, 0.16f);
                // yırtık yen ucu
                for (int k = 0; k < 5; k++)
                {
                    float a = k * 72f;
                    Vector3 o = Quaternion.FromToRotation(Vector3.up, (wr - el).normalized) * GenUtil.Polar(a, 0.15f, 0f);
                    b.Color = clothDark;
                    b.DoubleTri(wr + o, wr + o * 0.4f + (wr - el).normalized * 0.22f + Vector3.down * 0.05f, wr + Quaternion.AngleAxis(60f, (wr - el).normalized) * o);
                }
                // pençe parmaklar
                b.Color = new Color(0.35f, 0.38f, 0.45f);
                for (int f = 0; f < 3; f++)
                {
                    Vector3 fb = wr + (wr - el).normalized * 0.08f + new Vector3((f - 1) * 0.04f, 0, 0);
                    b.Rod(fb, fb + new Vector3(s * 0.02f + (f - 1) * 0.03f, -0.22f, 0.06f), 0.018f, 4, true, 0.004f);
                }
            }
            // omuzdaki pelerin yakası (sivri)
            b.Color = clothDark;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f + 22f;
                Vector3 p0 = GenUtil.Polar(a - 20f, 0.33f, 2.02f), p1 = GenUtil.Polar(a + 20f, 0.33f, 2.02f);
                Vector3 tip = GenUtil.Polar(a, 0.46f, 1.8f);
                b.Push(); b.Scale(new Vector3(1f, 1f, 0.85f)); b.DoubleTri(p0, tip, p1); b.Pop();
            }
            b.Deform(Hunch);
            Save(b, "Wraith_Body");
            var e = new MeshBuilder(1202) { Jitter = 0f };
            e.SetSlot("WraithEyes");
            e.Color = Color.white;
            for (int s = -1; s <= 1; s += 2)
            {
                e.Push(); e.Translate(s * 0.07f, 2.38f, 0.215f); e.Rotate(0, 0, s * -15f);
                e.Icosphere(Vector3.zero, new Vector3(0.035f, 0.022f, 0.015f), 1);
                e.Pop();
            }
            e.Deform(Hunch);
            Save(e, "Wraith_Eyes");
        }

        /// <summary>Hortlak kamburu: üst gövde öne ve aşağı eğilir.</summary>
        static Vector3 Hunch(Vector3 p)
        {
            float k = Mathf.Max(0f, p.y - 1.25f);
            p.z += k * k * 0.36f;
            p.y -= k * k * 0.1f;
            return p;
        }

        // ------------------------------------------------------------------ Martı (pivot gövde merkezi; kanat pivotu omuz)
        static void Seagull()
        {
            var b = new MeshBuilder(1301) { Jitter = 0.03f };
            // gövde (Z ileri)
            b.Color = Pal.White;
            b.Icosphere(new Vector3(0, 0, 0), new Vector3(0.11f, 0.11f, 0.22f), 1);
            b.Color = Pal.StoneLight;
            b.Icosphere(new Vector3(0, 0.04f, -0.03f), new Vector3(0.095f, 0.07f, 0.18f), 1);
            // kafa
            b.Color = Pal.White;
            b.Icosphere(new Vector3(0, 0.09f, 0.2f), new Vector3(0.075f, 0.075f, 0.08f), 1);
            // gaga
            b.Color = Pal.Gold;
            b.Push(); b.Translate(0, 0.08f, 0.27f); b.Rotate(90f, 0, 0);
            b.Cone(Vector3.zero, 0.025f, 0.1f, 5);
            b.Pop();
            b.Color = Pal.ClothRed;
            b.Box(new Vector3(0, 0.068f, 0.32f), new Vector3(0.012f, 0.012f, 0.012f));
            // gözler (kızgın kaşlı!)
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = Pal.Black;
                b.Icosphere(new Vector3(s * 0.058f, 0.115f, 0.235f), Vector3.one * 0.016f, 0);
                b.Color = Pal.StoneDark;
                b.Push(); b.Translate(s * 0.05f, 0.14f, 0.24f); b.Rotate(0, 0, s * 20f);
                b.Box(Vector3.zero, new Vector3(0.04f, 0.01f, 0.02f));
                b.Pop();
            }
            // kuyruk
            b.Color = Pal.StoneDark;
            b.Push(); b.Translate(0, 0.03f, -0.22f);
            b.Extrude(new List<Vector2> { new Vector2(-0.07f, 0f), new Vector2(0.07f, 0f), new Vector2(0.03f, 0.12f), new Vector2(-0.03f, 0.12f) }, 0.015f);
            b.Pop();
            b.Push(); b.Translate(0, 0.03f, -0.22f); b.Rotate(-80f, 0, 0);
            b.Extrude(new List<Vector2> { new Vector2(-0.07f, 0f), new Vector2(0.07f, 0f), new Vector2(0.04f, 0.12f), new Vector2(-0.04f, 0.12f) }, 0.015f);
            b.Pop();
            // ayaklar
            b.Color = Pal.Copper;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rod(new Vector3(s * 0.04f, -0.08f, 0.0f), new Vector3(s * 0.045f, -0.18f, 0.01f), 0.01f, 4);
                b.Extrude(new List<Vector2> { new Vector2(s * 0.045f - 0.03f, 0.05f), new Vector2(s * 0.045f + 0.03f, 0.05f), new Vector2(s * 0.045f, -0.01f) }, 0.01f);
            }
            Save(b, "Seagull_Body");
            for (int side = -1; side <= 1; side += 2)
            {
                var w = new MeshBuilder(1302 + side) { Jitter = 0.03f };
                // XZ düzleminde kanat, +X yönünde (sağ) / -X (sol); pivot omuz
                var poly = new List<Vector2> { new Vector2(0f, 0.08f), new Vector2(0.2f, 0.07f), new Vector2(0.38f, 0.02f), new Vector2(0.48f, -0.06f), new Vector2(0.3f, -0.07f), new Vector2(0.12f, -0.09f), new Vector2(0f, -0.07f) };
                w.Push(); w.Rotate(90f, 0, 0); w.Scale(new Vector3(side, 1f, 1f));
                w.Color = Pal.StoneLight;
                w.Extrude(poly, 0.02f);
                w.Color = Pal.Black;
                w.Push(); w.Translate(0, 0, 0.002f);
                w.Extrude(new List<Vector2> { new Vector2(0.36f, 0.025f), new Vector2(0.48f, -0.06f), new Vector2(0.33f, -0.065f) }, 0.024f);
                w.Pop();
                w.Pop();
                Save(w, side < 0 ? "Seagull_WingL" : "Seagull_WingR");
            }
        }

        // ------------------------------------------------------------------ Yengeç
        static void Crab()
        {
            Color shell = new Color(0.88f, 0.33f, 0.2f), shellDark = new Color(0.68f, 0.22f, 0.14f), belly = new Color(0.98f, 0.82f, 0.6f);
            var b = new MeshBuilder(1401) { Jitter = 0.04f };
            b.Icosphere(new Vector3(0, 0.12f, 0), new Vector3(0.2f, 0.08f, 0.15f), 1,
                d => 1f + (d.z > 0.6f ? -0.08f : 0f), (fc, n) => n.y > 0.2f ? (Mathf.PerlinNoise(fc.x * 30, fc.z * 30) > 0.6f ? shellDark : shell) : belly);
            // göz sapları
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = shellDark;
                b.Rod(new Vector3(s * 0.05f, 0.17f, 0.11f), new Vector3(s * 0.07f, 0.26f, 0.13f), 0.012f, 4);
                b.Color = Pal.White;
                b.Icosphere(new Vector3(s * 0.07f, 0.27f, 0.13f), Vector3.one * 0.025f, 1);
                b.Color = Pal.Black;
                b.Icosphere(new Vector3(s * 0.072f, 0.275f, 0.152f), Vector3.one * 0.012f, 0);
            }
            b.Color = shellDark;
            b.Box(new Vector3(0, 0.1f, 0.15f), new Vector3(0.06f, 0.015f, 0.02f));
            Save(b, "Crab_Body");
            for (int side = -1; side <= 1; side += 2)
            {
                // kıskaç: pivot = gövdeye bağlandığı yer (gövdede (±0.17, 0.12, 0.08))
                var c = new MeshBuilder(1402 + side) { Jitter = 0.04f };
                c.Color = shell;
                Vector3 a0 = Vector3.zero, a1 = new Vector3(side * 0.08f, 0.02f, 0.08f);
                c.Rod(a0, a1, 0.025f, 5, true, 0.03f);
                c.Icosphere(a1 + new Vector3(side * 0.03f, 0.01f, 0.07f), new Vector3(0.05f, 0.04f, 0.075f), 1);
                c.Color = shellDark;
                c.Push(); c.Translate(a1 + new Vector3(side * 0.03f, 0.03f, 0.13f)); c.Rotate(-15f, 0, 0);
                c.Cone(Vector3.zero, 0.025f, 0.07f, 5); c.Pop();
                c.Push(); c.Translate(a1 + new Vector3(side * 0.04f, -0.01f, 0.13f)); c.Rotate(70f, 0, 0);
                c.Cone(Vector3.zero, 0.02f, 0.07f, 5); c.Pop();
                Save(c, side < 0 ? "Crab_ClawL" : "Crab_ClawR");
                // bacak grubu: 3 bacak (pivot gövde merkezi)
                var l = new MeshBuilder(1404 + side) { Jitter = 0.04f };
                l.Color = shellDark;
                for (int k = 0; k < 3; k++)
                {
                    float z = 0.04f - k * 0.06f;
                    Vector3 root = new Vector3(side * 0.15f, 0.11f, z);
                    Vector3 knee = new Vector3(side * 0.27f, 0.16f, z - 0.02f);
                    Vector3 foot = new Vector3(side * 0.34f, 0.0f, z - 0.04f);
                    l.Rod(root, knee, 0.017f, 4, true, 0.015f);
                    l.Rod(knee, foot, 0.014f, 4, true, 0.006f);
                }
                Save(l, side < 0 ? "Crab_LegsL" : "Crab_LegsR");
            }
        }

        // ------------------------------------------------------------------ Bekçi kuşu (fenerli küçük yardımcı)
        static void KeeperBird()
        {
            var b = new MeshBuilder(1501) { Jitter = 0.03f };
            Color back = Pal.Mix(Pal.ClothBlue, Pal.Black, 0.25f);
            b.Icosphere(Vector3.zero, new Vector3(0.14f, 0.13f, 0.15f), 2, null, (fc, n) => n.z > 0.25f && fc.y < 0.06f ? Pal.Cream : back);
            // gaga
            b.Color = new Color(1f, 0.55f, 0.15f);
            b.Push(); b.Translate(0, 0.0f, 0.14f); b.Rotate(90f, 0, 0); b.Cone(Vector3.zero, 0.035f, 0.07f, 5); b.Pop();
            // gözler
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = Pal.White;
                b.Icosphere(new Vector3(s * 0.06f, 0.05f, 0.11f), Vector3.one * 0.032f, 1);
                b.Color = Pal.Black;
                b.Icosphere(new Vector3(s * 0.062f, 0.05f, 0.136f), Vector3.one * 0.017f, 0);
                b.Color = Pal.Blush;
                b.Icosphere(new Vector3(s * 0.09f, -0.01f, 0.1f), new Vector3(0.022f, 0.012f, 0.01f), 0);
            }
            // minik kırmızı-beyaz fener şapkası
            b.Color = Pal.LhRed;
            b.Cylinder(new Vector3(0, 0.11f, 0), 0.05f, 0.045f, 0.03f, 8);
            b.Color = Pal.LhWhite;
            b.Cylinder(new Vector3(0, 0.14f, 0), 0.045f, 0.04f, 0.03f, 8);
            b.Color = Pal.LhRed;
            b.Cone(new Vector3(0, 0.17f, 0), 0.045f, 0.04f, 8);
            // kuyruk tüyleri
            b.Color = back;
            b.Push(); b.Translate(0, 0.02f, -0.14f); b.Rotate(-60f, 0, 0);
            b.Extrude(new List<Vector2> { new Vector2(-0.04f, 0f), new Vector2(0.04f, 0f), new Vector2(0.0f, 0.09f) }, 0.015f);
            b.Pop();
            // ayaklar + asılı fener
            b.Color = new Color(1f, 0.55f, 0.15f);
            for (int s = -1; s <= 1; s += 2) b.Rod(new Vector3(s * 0.04f, -0.11f, 0), new Vector3(s * 0.045f, -0.16f, 0.01f), 0.008f, 4);
            b.Color = Pal.Rope;
            b.Rod(new Vector3(0, -0.16f, 0.01f), new Vector3(0, -0.24f, 0.01f), 0.005f, 3);
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Cylinder(new Vector3(0, -0.33f, 0.01f), 0.035f, 0.035f, 0.015f, 6);
            b.Cone(new Vector3(0, -0.255f, 0.01f), 0.04f, 0.025f, 6);
            b.SetSlot("Lamp");
            b.Color = Pal.Glow;
            b.Cylinder(new Vector3(0, -0.315f, 0.01f), 0.028f, 0.028f, 0.06f, 6);
            Save(b, "KeeperBird_Body");
            for (int side = -1; side <= 1; side += 2)
            {
                var w = new MeshBuilder(1502 + side) { Jitter = 0.03f };
                w.Color = Pal.Mul(back, 0.85f);
                w.Icosphere(new Vector3(side * 0.07f, -0.02f, -0.01f), new Vector3(0.075f, 0.02f, 0.06f), 1);
                Save(w, side < 0 ? "KeeperBird_WingL" : "KeeperBird_WingR"); // pivot = omuz (gövde yanında)
            }
        }

        // ------------------------------------------------------------------ Hayalet oyuncu ruhu (yumuşak gölgeli)
        static void GhostWisp()
        {
            var b = new MeshBuilder(1601) { Jitter = 0f };
            b.SetSlot("Ghost");
            b.Color = Color.white;
            // kafa+gövde damlası (pivot = gövde merkezi, şapka bağlantısı (0, 0.33, 0))
            var prof = new List<Vector2> { new Vector2(0f, -0.25f), new Vector2(0.16f, -0.22f), new Vector2(0.26f, -0.12f), new Vector2(0.3f, 0.02f), new Vector2(0.28f, 0.16f), new Vector2(0.22f, 0.27f), new Vector2(0.12f, 0.33f), new Vector2(0f, 0.35f) };
            b.Lathe(prof, 16);
            // gözler (koyu boşluk)
            b.Color = new Color(0.15f, 0.25f, 0.35f);
            for (int s = -1; s <= 1; s += 2) b.Icosphere(new Vector3(s * 0.09f, 0.08f, 0.255f), new Vector3(0.04f, 0.06f, 0.025f), 1);
            b.Icosphere(new Vector3(0, -0.04f, 0.27f), new Vector3(0.04f, 0.03f, 0.02f), 1);
            // minik kollar
            b.Color = Color.white;
            for (int s = -1; s <= 1; s += 2) b.Icosphere(new Vector3(s * 0.3f, -0.05f, 0.05f), new Vector3(0.07f, 0.05f, 0.06f), 1);
            Save(b, "Ghost_Body", true);
            // kuyruk (pivot = bağlantı noktası, gövde altı (0,-0.2,0); arkaya ve aşağı kıvrılır)
            var t = new MeshBuilder(1602) { Jitter = 0f };
            t.SetSlot("Ghost");
            t.Color = Color.white;
            int segs = 7;
            Vector3 prev = Vector3.zero;
            for (int i = 1; i <= segs; i++)
            {
                float f = i / (float)segs;
                Vector3 p = new Vector3(Mathf.Sin(f * 3.5f) * 0.08f, -f * 0.32f + f * f * 0.12f, -f * 0.45f);
                float r0 = Mathf.Lerp(0.17f, 0.02f, (i - 1) / (float)segs), r1 = Mathf.Lerp(0.17f, 0.02f, f);
                t.Rod(prev, p, r0, 10, i == segs, r1);
                prev = p;
            }
            Save(t, "Ghost_Tail", true);
        }
    }
}
