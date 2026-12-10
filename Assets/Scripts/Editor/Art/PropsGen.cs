// Dekor ve mobilya: çit, mezar taşları, kuyu, lamba direği, sandık, varil, tabela, masa, sandalye, raf, soba, yatak,
// dükkân panosu, gardırop, el arabası, saman balyası, bank, bekçi defteri, çapa, şamandıra. Pivot = alt-orta.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class PropsGen
    {
        public static void Build()
        {
            Fence("Fence_Segment", 701, false);
            Fence("Fence_Broken", 702, true);
            Gravestones();
            Well();
            LampPost();
            Crate("Crate", 711, 0.8f);
            Crate("Crate_Small", 712, 0.5f);
            Barrel("Barrel", 713);
            Signpost();
            Table();
            Chair();
            Shelf();
            Stove();
            Bed();
            ShopBoard();
            Wardrobe();
            Wheelbarrow();
            HayBale();
            Bench();
            Logbook();
            Anchor();
            Buoy();
            // [QA FIX] kulübe önü / iskele başı süsü
            RopeCoil();
            Bucket();
            LobsterTrap();
            Oars();
            FishingNet();
        }

        // ------------------------------------------------------------------ kıyı süsleri (QA)
        static void RopeCoil()
        {
            var b = new MeshBuilder(901) { Jitter = 0.01f };
            for (int i = 0; i < 4; i++)
            {
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Rope : Pal.Mul(Pal.Rope, 0.86f), 0.04f);
                b.Torus(new Vector3(0, 0.045f + i * 0.075f, 0), 0.32f - i * 0.025f, 0.045f, 14, 5);
            }
            b.Color = Pal.Mul(Pal.Rope, 0.8f);
            b.Rod(new Vector3(0.3f, 0.3f, 0.05f), new Vector3(0.62f, 0.03f, 0.25f), 0.04f, 5);
            b.ApplyFakeAO(0.3f, 0.25f);
            Save(b, "RopeCoil");
        }

        static void Bucket()
        {
            var b = new MeshBuilder(902) { Jitter = 0.01f };
            b.Color = Pal.Steel;
            b.Tube(Vector3.zero, 0.17f, 0.21f, 0.15f, 0.19f, 0.36f, 10, 0f, null, false, true);
            b.Cylinder(new Vector3(0, 0.01f, 0), 0.16f, 0.16f, 0.02f, 10);
            b.Color = Pal.Iron;
            b.Torus(new Vector3(0, 0.12f, 0), 0.185f, 0.012f, 10, 4);
            b.Torus(new Vector3(0, 0.3f, 0), 0.205f, 0.012f, 10, 4);
            b.Push(); b.Translate(0, 0.36f, 0); b.Rotate(-90f, 0f, 0f);
            b.Torus(Vector3.zero, 0.2f, 0.01f, 10, 4, 180f);
            b.Pop();
            // içinde biraz su
            b.Color = Pal.Mix(Pal.BarrelBlue, Pal.Black, 0.3f);
            b.Cylinder(new Vector3(0, 0.22f, 0), 0.18f, 0.18f, 0.01f, 10, false, true);
            Save(b, "Bucket");
        }

        static void LobsterTrap()
        {
            var b = new MeshBuilder(903) { Jitter = 0.01f };
            float L = 0.9f, W = 0.55f, H = 0.4f;
            b.Color = Pal.WoodGrey;
            // taban çıtaları
            for (int i = 0; i < 4; i++) b.BoxBottom(new Vector3(-W * 0.5f + 0.06f + i * (W - 0.12f) / 3f, 0, 0), new Vector3(0.05f, 0.03f, L));
            // yarım daire kemerler
            b.Color = Pal.WoodGreyDark;
            for (int k = 0; k < 3; k++)
            {
                float z = -L * 0.5f + 0.05f + k * (L - 0.1f) / 2f;
                b.Push(); b.Translate(0, 0.03f, z); b.Rotate(-90f, 0, 0);
                b.Torus(Vector3.zero, W * 0.5f, 0.022f, 10, 4, 180f);
                b.Pop();
            }
            // üst boyuna çıtalar
            b.Color = Pal.WoodGrey;
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(20f, 160f, i / 4f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * W * 0.5f, 0.03f + Mathf.Sin(a) * Mathf.Min(H, W * 0.5f), 0);
                b.Rod(p + Vector3.back * L * 0.5f, p + Vector3.forward * L * 0.5f, 0.018f, 4);
            }
            // ağ (uçlar)
            b.Color = Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.35f);
            b.Cylinder(new Vector3(0, 0.03f, -L * 0.5f + 0.02f), W * 0.42f, W * 0.42f, 0.01f, 8);
            // şamandıra
            b.Color = Pal.LhRed;
            b.Sphere(new Vector3(W * 0.5f + 0.2f, 0.12f, 0.2f), 0.12f, 8, 5);
            b.Color = Pal.Rope;
            b.Rod(new Vector3(W * 0.5f, 0.1f, 0.15f), new Vector3(W * 0.5f + 0.12f, 0.1f, 0.2f), 0.01f, 4);
            Save(b, "LobsterTrap");
        }

        static void Oars()
        {
            var b = new MeshBuilder(904) { Jitter = 0.01f };
            for (int i = 0; i < 2; i++)
            {
                b.Push(); b.Translate(i * 0.22f, 0.04f + i * 0.05f, 0); b.Rotate(0f, i * 8f - 4f, i * 6f);
                b.Color = Pal.WoodLight;
                b.Rod(new Vector3(0, 0, -0.9f), new Vector3(0, 0, 0.55f), 0.03f, 6);
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.BevelBox(new Vector3(0, 0, 0.8f), new Vector3(0.16f, 0.025f, 0.55f), 0.01f);
                b.Color = Pal.ClothBlue;
                b.Box(new Vector3(0, 0, 1.02f), new Vector3(0.165f, 0.03f, 0.08f));
                b.Pop();
            }
            Save(b, "Oars");
        }

        static void FishingNet()
        {
            var b = new MeshBuilder(905) { Jitter = 0.04f };
            b.Color = Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.4f);
            b.Icosphere(new Vector3(0, 0.12f, 0), new Vector3(0.75f, 0.18f, 0.55f), 1, p => 0.06f * Mathf.Sin(p.x * 9f + p.z * 5f));
            b.Color = Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.25f);
            b.Icosphere(new Vector3(0.35f, 0.2f, 0.15f), new Vector3(0.38f, 0.16f, 0.3f), 1);
            b.Color = Pal.Cream;
            for (int i = 0; i < 3; i++) b.Sphere(new Vector3(-0.5f + i * 0.45f, 0.14f, -0.42f + (i % 2) * 0.1f), 0.06f, 6, 4);
            b.PivotBottomCenter();
            Save(b, "FishingNet");
        }

        static ModelInfo Save(MeshBuilder b, string name) => Models.Save(b, name, "Props");

        // ------------------------------------------------------------------
        static void Fence(string name, int seed, bool broken)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            float len = 2f;
            for (int s = 0; s < 2; s++)
            {
                if (broken && s == 1) continue;
                float x = s == 0 ? -len * 0.5f : len * 0.5f;
                b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.06f);
                b.Push(); b.Translate(x, 0, 0); b.Rotate(b.Rand(-3, 3), b.Rand(0, 20), b.Rand(-3, 3));
                b.BevelBoxBottom(new Vector3(0, -0.25f, 0), new Vector3(0.14f, 1.35f, 0.14f), 0.025f);
                b.Cone(new Vector3(0, 1.1f, 0), 0.1f, 0.12f, 4, true, 45f);
                b.Pop();
            }
            if (broken)
            {
                b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.06f);
                b.Plank(new Vector3(-len * 0.5f, 0.85f, 0.08f), new Vector3(len * 0.35f, 0.35f, 0.1f), 0.13f, 0.05f, Vector3.forward, 0.01f);
                b.Plank(new Vector3(-len * 0.5f, 0.45f, 0.08f), new Vector3(len * 0.45f, 0.05f, 0.2f), 0.12f, 0.05f, Vector3.forward, 0.01f);
                b.Color = Pal.WoodGreyDark;
                b.BevelBoxBottom(new Vector3(len * 0.5f, -0.2f, 0), new Vector3(0.14f, 0.55f, 0.14f), 0.02f);
            }
            else
            {
                for (int r = 0; r < 2; r++)
                {
                    b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodGrey, Pal.Wood, 0.3f), 0.06f);
                    float y = 0.45f + r * 0.42f + b.Rand(-0.03f, 0.03f);
                    b.Plank(new Vector3(-len * 0.5f - 0.05f, y, 0.09f), new Vector3(len * 0.5f + 0.05f, y + b.Rand(-0.04f, 0.04f), 0.09f), 0.13f, 0.05f, Vector3.forward, 0.01f);
                }
            }
            Save(b, name);
        }

        static void Gravestones()
        {
            for (int v = 0; v < 3; v++)
            {
                var b = new MeshBuilder(720 + v) { Jitter = 0.05f };
                Color stone = v == 1 ? Pal.StoneDark : Pal.Stone;
                b.Color = stone;
                if (v == 0)
                {
                    // yuvarlak tepeli
                    var poly = new List<Vector2>();
                    poly.Add(new Vector2(-0.32f, -0.2f)); poly.Add(new Vector2(0.32f, -0.2f));
                    for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; poly.Add(new Vector2(Mathf.Cos(a) * 0.32f, 0.65f + Mathf.Sin(a) * 0.32f)); }
                    b.Push(); b.Rotate(-4f, 0, 2f);
                    b.Extrude(poly, 0.14f);
                    b.Color = Pal.StoneDark;
                    b.Box(new Vector3(0, 0.62f, -0.075f), new Vector3(0.06f, 0.36f, 0.01f));
                    b.Box(new Vector3(0, 0.68f, -0.075f), new Vector3(0.24f, 0.06f, 0.01f));
                    b.Pop();
                }
                else if (v == 1)
                {
                    // haç
                    b.Push(); b.Rotate(3f, 0, -6f);
                    b.BevelBoxBottom(new Vector3(0, -0.2f, 0), new Vector3(0.16f, 1.25f, 0.14f), 0.02f);
                    b.BevelBox(new Vector3(0, 0.72f, 0), new Vector3(0.62f, 0.15f, 0.14f), 0.02f);
                    b.Pop();
                }
                else
                {
                    // alçak levha + kaide
                    b.BevelBoxBottom(new Vector3(0, -0.1f, 0), new Vector3(0.75f, 0.18f, 0.35f), 0.03f);
                    b.Push(); b.Rotate(-8f, 0, 0);
                    b.BevelBoxBottom(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.75f, 0.16f), 0.04f);
                    b.Pop();
                }
                // yosun lekeleri
                b.Color = Pal.Moss;
                b.Icosphere(new Vector3(0.12f, 0.02f, -0.1f), new Vector3(0.16f, 0.05f, 0.08f), 1);
                b.Icosphere(new Vector3(-0.15f, 0.02f, 0.05f), new Vector3(0.1f, 0.04f, 0.1f), 1);
                Save(b, "Gravestone_" + (char)('A' + v));
            }
        }

        static void Well()
        {
            var b = new MeshBuilder(730) { Jitter = 0.05f };
            // taş halka
            int sides = 12;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < sides; i++)
                {
                    float a0 = i * 360f / sides + (row % 2) * 15f, a1 = a0 + 360f / sides - 2.5f;
                    b.Color = GenUtil.Vary(b, Color.Lerp(Pal.Stone, Pal.StoneDark, b.Rand(0f, 0.7f)), 0.05f);
                    GenUtil.Sector(b, 0.72f, 1.02f, a0, a1, row * 0.28f, row * 0.28f + 0.27f, 2);
                }
            b.Color = Pal.StoneLight;
            b.Tube(new Vector3(0, 0.84f, 0), 1.06f, 1.06f, 0.68f, 0.68f, 0.1f, sides);
            // su (koyu)
            // [POLISH] kuyu bacası: koyu iç astar (çift yüzlü, uzak iç duvar her açıdan görünür) + daha derinde su
            b.SetSlot("DoubleSided");
            b.Color = Pal.Mix(Pal.StoneDark, Pal.Black, 0.55f);
            b.Cylinder(new Vector3(0, 0.04f, 0), 0.7f, 0.7f, 0.8f, sides, false, false);
            b.SetSlot("Main");
            b.Color = Pal.Mix(Pal.ClothBlue, Pal.Black, 0.65f);
            b.Cylinder(new Vector3(0, 0.04f, 0), 0.7f, 0.7f, 0.02f, sides, false, true);
            // direkler + çatı
            b.Color = Pal.WoodDark;
            for (int s = -1; s <= 1; s += 2)
                b.BevelBoxBottom(new Vector3(s * 0.95f, 0.5f, 0), new Vector3(0.14f, 1.95f, 0.14f), 0.02f);
            b.Color = Pal.Wood;
            b.Rod(new Vector3(-1.05f, 1.75f, 0), new Vector3(1.15f, 1.75f, 0), 0.07f, 6); // makara mili
            b.Color = Pal.Rope;
            b.Cylinder(new Vector3(0, 1.75f, 0), 0.1f, 0.1f, 0.01f, 6);
            b.Push(); b.Translate(-0.3f, 1.75f, 0); b.Rotate(0, 0, -90f); b.Cylinder(Vector3.zero, 0.11f, 0.11f, 0.6f, 8); b.Pop();
            // [POLISH] kova ip ekseninde (x=0), bacanın içinde, ağzın altında asılı (taş ağız alt kısmını kendiliğinden örter)
            b.Rod(new Vector3(0f, 1.66f, 0), new Vector3(0f, 0.86f, 0), 0.015f, 4);
            b.Color = Pal.MetalDark;
            b.Push(); b.Translate(0f, 0.765f, 0f); b.Rotate(-90f, 0, 0); b.Torus(Vector3.zero, 0.11f, 0.008f, 10, 3, 180f); b.Pop(); // sap
            b.Color = Pal.WoodLight;
            b.Cylinder(new Vector3(0f, 0.6f, 0), 0.1f, 0.125f, 0.19f, 10, true, false);
            b.Color = Pal.MetalDark;
            b.Tube(new Vector3(0f, 0.75f, 0), 0.122f, 0.127f, 0.1f, 0.105f, 0.025f, 10);
            b.Tube(new Vector3(0f, 0.63f, 0), 0.105f, 0.11f, 0.085f, 0.09f, 0.02f, 10);
            // kol
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(1.15f, 1.75f, 0), new Vector3(1.15f, 1.55f, -0.25f), 0.025f, 4);
            b.Color = Pal.WoodLight;
            b.Rod(new Vector3(1.15f, 1.55f, -0.25f), new Vector3(1.3f, 1.55f, -0.25f), 0.03f, 5);
            // çatı
            for (int s = -1; s <= 1; s += 2)
            {
                for (int r = 0; r < 4; r++)
                {
                    float t = (r + 0.5f) / 4f;
                    Vector3 p = Vector3.Lerp(new Vector3(0, 2.6f, 0), new Vector3(0, 2.05f, s * 0.95f), t);
                    b.Color = GenUtil.Vary(b, r % 2 == 0 ? Pal.RoofRed : Pal.RoofRedDark, 0.05f);
                    b.Push(); b.Translate(p); b.Rotate(s * 30f, 0, 0);
                    b.Box(Vector3.zero, new Vector3(2.3f, 0.05f, 0.34f));
                    b.Pop();
                }
            }
            b.Color = Pal.WoodDark;
            b.Plank(new Vector3(-1.15f, 2.6f, 0), new Vector3(1.15f, 2.6f, 0), 0.12f, 0.1f, Vector3.up);
            Save(b, "Well");
        }

        static void LampPost()
        {
            var b = new MeshBuilder(740) { Jitter = 0.03f };
            b.Color = Pal.StoneDark;
            b.BevelBoxBottom(new Vector3(0, -0.15f, 0), new Vector3(0.5f, 0.4f, 0.5f), 0.05f);
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0, 0.2f, 0), 0.12f, 0.08f, 0.3f, 8);
            b.Cylinder(new Vector3(0, 0.5f, 0), 0.06f, 0.05f, 2.4f, 8);
            b.Torus(new Vector3(0, 1.2f, 0), 0.07f, 0.02f, 8, 4);
            b.Cylinder(new Vector3(0, 2.85f, 0), 0.09f, 0.12f, 0.12f, 8);
            // fener kafası
            b.Cylinder(new Vector3(0, 2.95f, 0), 0.16f, 0.16f, 0.05f, 6);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = GenUtil.Polar(i * 60f, 0.16f, 3.0f);
                b.Rod(p, p + Vector3.up * 0.42f + p.normalized * 0.04f, 0.015f, 4);
            }
            b.Cone(new Vector3(0, 3.42f, 0), 0.26f, 0.22f, 6);
            b.Sphere(new Vector3(0, 3.68f, 0), 0.04f, 6, 3);
            b.SetSlot("Lamp");
            b.Color = Pal.Glow;
            b.Cylinder(new Vector3(0, 3.0f, 0), 0.14f, 0.17f, 0.42f, 6);
            // dal kolu (kanca süsü)
            b.SetSlot("Main");
            b.Color = Pal.MetalDark;
            b.Torus(new Vector3(0.12f, 2.6f, 0), 0.12f, 0.015f, 8, 3, 180f);
            Save(b, "LampPost");
        }

        static void Crate(string name, int seed, float size)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            float s = size, t = 0.06f;
            b.Color = Pal.WoodDark;
            b.Box(new Vector3(0, s * 0.5f, 0), new Vector3(s - 0.04f, s - 0.04f, s - 0.04f));
            // tahta yüzeyler
            for (int face = 0; face < 6; face++)
            {
                Vector3 n = face switch { 0 => Vector3.right, 1 => Vector3.left, 2 => Vector3.up, 3 => Vector3.down, 4 => Vector3.forward, _ => Vector3.back };
                Quaternion q = Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up);
                int planks = 3;
                for (int p = 0; p < planks; p++)
                {
                    b.Color = GenUtil.Vary(b, p % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                    b.Push(); b.TRS(new Vector3(0, s * 0.5f, 0) + n * (s * 0.5f - t * 0.5f), q, Vector3.one);
                    b.Box(new Vector3(0, (p - 1) * (s / planks), 0), new Vector3(s - t * 2, s / planks - 0.015f, t));
                    b.Pop();
                }
                // çerçeve
                b.Color = Pal.WoodDark;
                b.Push(); b.TRS(new Vector3(0, s * 0.5f, 0) + n * (s * 0.5f - t * 0.3f), q, Vector3.one);
                b.Box(new Vector3(0, s * 0.5f - t * 0.5f, 0.01f), new Vector3(s, t, t * 1.2f));
                b.Box(new Vector3(0, -s * 0.5f + t * 0.5f, 0.01f), new Vector3(s, t, t * 1.2f));
                b.Box(new Vector3(s * 0.5f - t * 0.5f, 0, 0.01f), new Vector3(t, s, t * 1.2f));
                b.Box(new Vector3(-s * 0.5f + t * 0.5f, 0, 0.01f), new Vector3(t, s, t * 1.2f));
                if (face >= 4) b.Plank(new Vector3(-s * 0.42f, -s * 0.42f, 0.015f), new Vector3(s * 0.42f, s * 0.42f, 0.015f), t, t, Vector3.back);
                b.Pop();
            }
            Save(b, name);
        }

        public static void BarrelShape(MeshBuilder b, float h, float r, Color wood, Color hoop, int staves = 12)
        {
            var prof = new List<Vector2>();
            int n = 6;
            prof.Add(new Vector2(0, 0));
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float bulge = Mathf.Sin(t * Mathf.PI) * 0.14f;
                prof.Add(new Vector2(r * (0.86f + bulge), t * h));
            }
            prof.Add(new Vector2(0, h));
            b.Color = wood;
            b.Lathe(prof, staves, 0, s => GenUtil.Vary(b, wood, 0.05f));
            // ızgara çizgileri: tahta aralarına koyu dikey şerit
            b.Color = Pal.Mul(wood, 0.7f);
            for (int i = 0; i < staves; i += 2)
            {
                float a = i * 360f / staves;
                for (int k = 0; k < n; k++)
                {
                    float t0 = k / (float)n, t1 = (k + 1) / (float)n;
                    Vector3 p0 = GenUtil.Polar(a, r * (0.86f + Mathf.Sin(t0 * Mathf.PI) * 0.14f) + 0.004f, t0 * h);
                    Vector3 p1 = GenUtil.Polar(a, r * (0.86f + Mathf.Sin(t1 * Mathf.PI) * 0.14f) + 0.004f, t1 * h);
                    b.Plank(p0, p1, 0.012f, 0.008f, p0.normalized + Vector3.up * 0.01f);
                }
            }
            b.Color = hoop;
            foreach (float t in new[] { 0.1f, 0.3f, 0.7f, 0.9f })
            {
                float rr = r * (0.86f + Mathf.Sin(t * Mathf.PI) * 0.14f) + 0.012f;
                b.Tube(new Vector3(0, t * h - 0.03f, 0), rr, rr, rr - 0.03f, rr - 0.03f, 0.06f, staves);
            }
            b.Color = Pal.Mul(wood, 0.85f);
            b.Cylinder(new Vector3(0, h - 0.005f, 0), r * 0.84f, r * 0.84f, 0.012f, staves, false, true);
        }

        static void Barrel(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            BarrelShape(b, 1.0f, 0.36f, Pal.Wood, Pal.MetalDark);
            Save(b, name);
        }

        static void Signpost()
        {
            var b = new MeshBuilder(750) { Jitter = 0.05f };
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(new Vector3(0, -0.3f, 0), new Vector3(0.14f, 2.6f, 0.14f), 0.02f);
            b.Cone(new Vector3(0, 2.3f, 0), 0.1f, 0.12f, 4, true, 45f);
            float[] angles = { 15f, 160f, -70f };
            float[] heights = { 1.95f, 1.62f, 1.3f };
            Color[] cols = { Pal.Cream, Pal.WoodLight, Pal.Cream };
            for (int i = 0; i < 3; i++)
            {
                b.Push(); b.Translate(0, heights[i], 0); b.Rotate(0, angles[i], b.Rand(-4, 4));
                var poly = new List<Vector2> { new Vector2(0.05f, -0.11f), new Vector2(0.85f, -0.11f), new Vector2(1.0f, 0f), new Vector2(0.85f, 0.11f), new Vector2(0.05f, 0.11f) };
                b.Color = cols[i];
                b.Push(); b.Translate(0, 0, 0.08f); b.Extrude(poly, 0.04f); b.Pop();
                b.Color = Pal.WoodDeep;
                for (int k = 0; k < 4; k++) b.Box(new Vector3(0.25f + k * 0.14f, 0, 0.105f), new Vector3(0.08f, 0.03f, 0.01f));
                b.Pop();
            }
            Save(b, "Signpost");
        }

        static void Table()
        {
            var b = new MeshBuilder(760) { Jitter = 0.05f };
            for (int i = 0; i < 4; i++)
            {
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.05f);
                b.BevelBox(new Vector3(0, 0.75f, -0.375f + i * 0.25f), new Vector3(1.6f, 0.06f, 0.24f), 0.01f);
            }
            b.Color = Pal.WoodDark;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.BevelBoxBottom(new Vector3(sx * 0.7f, 0, sz * 0.38f), new Vector3(0.08f, 0.72f, 0.08f), 0.015f);
            b.Box(new Vector3(0, 0.62f, 0.38f), new Vector3(1.35f, 0.08f, 0.04f));
            b.Box(new Vector3(0, 0.62f, -0.38f), new Vector3(1.35f, 0.08f, 0.04f));
            b.Box(new Vector3(0, 0.15f, 0), new Vector3(1.35f, 0.04f, 0.04f));
            // masa üstü: mum + kupa
            b.Color = Pal.Cream;
            b.Cylinder(new Vector3(0.55f, 0.78f, 0.15f), 0.035f, 0.035f, 0.14f, 6);
            b.SetSlot("Lamp"); b.Color = Pal.Glow;
            b.Cone(new Vector3(0.55f, 0.92f, 0.15f), 0.018f, 0.06f, 4);
            b.SetSlot("Main");
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0.55f, 0.78f, 0.15f), 0.07f, 0.07f, 0.015f, 8);
            b.Color = Pal.ClothBlue;
            b.Cylinder(new Vector3(-0.45f, 0.78f, -0.2f), 0.05f, 0.05f, 0.11f, 8);
            b.Torus(new Vector3(-0.39f, 0.84f, -0.2f), 0.03f, 0.01f, 6, 3);
            Save(b, "Table");
        }

        static void Chair()
        {
            var b = new MeshBuilder(761) { Jitter = 0.05f };
            // [A-liste] Tıknaz bekçilere göre: oturak 0.62 x 0.52 (eskisi 0.45 kare; gövde çapı 0.68 → oturak gövdenin altında kayboluyordu),
            // oturak üstü 0.475 (bankla aynı), sırtlık arkada z=+0.25 (bankın sırtlığıyla aynı ilişki → aynı oturuş pozu tutar).
            b.Color = Pal.Wood;
            b.BevelBox(new Vector3(0, 0.45f, 0), new Vector3(0.62f, 0.05f, 0.52f), 0.01f);
            b.Color = Pal.WoodDark;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.BevelBoxBottom(new Vector3(sx * 0.27f, 0, sz * 0.22f), new Vector3(0.055f, sz > 0 ? 1.05f : 0.43f, 0.055f), 0.01f);
            // bacak araları (alt kuşak)
            b.Box(new Vector3(0, 0.16f, -0.22f), new Vector3(0.5f, 0.04f, 0.035f));
            b.Box(new Vector3(0, 0.16f, 0.22f), new Vector3(0.5f, 0.04f, 0.035f));
            for (int k = 0; k < 3; k++)
            {
                b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.05f);
                b.Box(new Vector3(0, 0.64f + k * 0.13f, 0.245f), new Vector3(0.5f, 0.08f, 0.03f));
            }
            b.Color = Pal.ClothRed;
            b.BevelBox(new Vector3(0, 0.485f, -0.01f), new Vector3(0.54f, 0.03f, 0.44f), 0.012f);
            Save(b, "Chair");
        }

        static void Shelf()
        {
            var b = new MeshBuilder(762) { Jitter = 0.05f };
            float w = 1.6f, h = 1.9f, d = 0.42f;
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(new Vector3(-w * 0.5f + 0.04f, 0, 0), new Vector3(0.06f, h, d), 0.01f);
            b.BevelBoxBottom(new Vector3(w * 0.5f - 0.04f, 0, 0), new Vector3(0.06f, h, d), 0.01f);
            b.Box(new Vector3(0, h * 0.5f, d * 0.5f - 0.01f), new Vector3(w, h, 0.02f));
            for (int i = 0; i < 4; i++)
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.BevelBox(new Vector3(0, 0.1f + i * 0.58f, 0), new Vector3(w - 0.08f, 0.04f, d - 0.02f), 0.01f);
            }
            // aletlik askıları + küçük süsler
            b.Color = Pal.MetalDark;
            for (int i = 0; i < 5; i++) b.Rod(new Vector3(-0.6f + i * 0.3f, 1.72f, d * 0.5f - 0.02f), new Vector3(-0.6f + i * 0.3f, 1.75f, d * 0.5f - 0.14f), 0.012f, 4);
            b.Color = Pal.Rope;
            b.Torus(new Vector3(0.5f, 1.3f, 0.02f), 0.13f, 0.03f, 10, 4);
            b.Color = Pal.ClothGreen;
            b.Cylinder(new Vector3(-0.5f, 1.28f, 0.0f), 0.07f, 0.06f, 0.18f, 6);
            b.Color = Pal.Paper;
            for (int k = 0; k < 4; k++) b.Box(new Vector3(-0.2f + k * 0.07f, 0.84f, 0), new Vector3(0.05f, 0.26f, 0.2f));
            b.Color = Pal.ClothRed;
            b.Box(new Vector3(0.1f, 0.84f, 0), new Vector3(0.05f, 0.22f, 0.2f));
            Save(b, "Shelf");
        }

        /// <summary>Soba borusu dirsek yüksekliği (zeminden) ve soba merkezinden +Z'de bitiş mesafesi (duvar + taş ocak içine).</summary>
        public const float StovePipeElbowY = 1.75f, StovePipeRun = 0.95f;

        static void Stove()
        {
            var b = new MeshBuilder(763) { Jitter = 0.03f };
            b.SetSlot("Metal");
            b.Color = Pal.MetalDark;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.Cylinder(new Vector3(sx * 0.3f, 0, sz * 0.22f), 0.04f, 0.06f, 0.18f, 6);
            b.BevelBox(new Vector3(0, 0.55f, 0), new Vector3(0.8f, 0.75f, 0.6f), 0.05f);
            b.Color = Pal.Iron;
            b.BevelBox(new Vector3(0, 0.95f, 0), new Vector3(0.88f, 0.06f, 0.66f), 0.02f);
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(-0.18f, 0.98f, -0.02f), 0.14f, 0.14f, 0.02f, 8);
            b.Cylinder(new Vector3(0.2f, 0.98f, -0.12f), 0.11f, 0.11f, 0.02f, 8);
            // baca borusu: [Kulübe iç] eskiden 2.3 m dümdüz tavana çıkıyordu (dışarıdaki taş bacayla ilgisiz). Şimdi arka (+Z) tarafta
            // yükselir, dirsekle arkaya döner ve duvardan geçip dışarıdaki taş ocak gövdesine girer (soba arkası duvara StovePipeRun m).
            // Kulübede soba +Z'si doğu duvarına bakar (IslandLayout 90°); duvar halkası (yüksük) BuildingsGen.BuildCabin'de.
            float py = StovePipeElbowY, pz = 0.22f;
            b.Cylinder(new Vector3(0f, 0.98f, pz), 0.09f, 0.09f, py - 0.98f, 8, false, false);
            b.Torus(new Vector3(0f, 1.35f, pz), 0.1f, 0.02f, 8, 3);
            b.Sphere(new Vector3(0f, py, pz), 0.095f, 8, 4);                       // dirsek
            b.Push(); b.Translate(0f, py, pz); b.Rotate(90f, 0f, 0f);             // yerel +Y -> +Z (duvara doğru)
            b.Cylinder(Vector3.zero, 0.09f, 0.09f, StovePipeRun - pz, 8, false, true);
            b.Torus(new Vector3(0f, 0.18f, 0f), 0.1f, 0.02f, 8, 3);
            b.Pop();
            // kapak + ateş camı
            b.Color = Pal.Brass;
            b.Box(new Vector3(0.0f, 0.55f, -0.31f), new Vector3(0.42f, 0.36f, 0.02f));
            // [M4 sanat] ateş camı ayrı mesh (Stove_FireGlow → prefab çocuğu "FireGlow", söndürülebilir); altında koyu cam (sönükken görünür)
            b.SetSlot("Main");
            b.Color = Pal.Mix(GenUtil.DarkGlassColor, Pal.Black, 0.3f);
            b.Box(new Vector3(0.0f, 0.55f, -0.318f), new Vector3(0.32f, 0.24f, 0.006f));
            var glow = new MeshBuilder(7631) { Jitter = 0f };
            glow.SetSlot("Lamp"); glow.Color = Pal.GlowWarm;
            glow.Box(new Vector3(0.0f, 0.55f, -0.324f), new Vector3(0.32f, 0.24f, 0.006f));
            Save(glow, "Stove_FireGlow");
            b.SetSlot("Metal");
            b.Color = Pal.MetalDark;
            for (int k = 0; k < 3; k++) b.Box(new Vector3(-0.1f + k * 0.1f, 0.55f, -0.33f), new Vector3(0.02f, 0.26f, 0.01f));
            b.Color = Pal.Brass;
            b.Sphere(new Vector3(0.18f, 0.55f, -0.34f), 0.025f, 6, 3);
            // odun yığını
            b.SetSlot("Main");
            for (int k = 0; k < 5; k++)
            {
                b.Color = GenUtil.Vary(b, Pal.Bark, 0.08f);
                float yy = 0.07f + (k / 3) * 0.12f, x = -0.55f + (k % 3) * 0.13f + (k / 3) * 0.06f;
                b.Push(); b.Translate(x - 0.25f, yy, -0.05f); b.Rotate(90f, 0, 0);
                b.Cylinder(new Vector3(0, -0.25f, 0), 0.06f, 0.06f, 0.5f, 6);
                b.Pop();
            }
            Save(b, "Stove");
        }

        static void Bed()
        {
            var b = new MeshBuilder(764) { Jitter = 0.04f };
            float L = 2.0f, W = 1.0f;
            b.Color = Pal.WoodDark;
            b.BevelBox(new Vector3(0, 0.3f, 0), new Vector3(W, 0.14f, L), 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.BevelBoxBottom(new Vector3(-W * 0.5f + 0.05f, 0, s * (L * 0.5f - 0.05f)), new Vector3(0.1f, s > 0 ? 1.0f : 0.65f, 0.1f), 0.015f);
                b.BevelBoxBottom(new Vector3(W * 0.5f - 0.05f, 0, s * (L * 0.5f - 0.05f)), new Vector3(0.1f, s > 0 ? 1.0f : 0.65f, 0.1f), 0.015f);
                b.Color = Pal.Wood;
                b.BevelBox(new Vector3(0, s > 0 ? 0.75f : 0.5f, s * (L * 0.5f - 0.05f)), new Vector3(W - 0.1f, s > 0 ? 0.42f : 0.25f, 0.05f), 0.015f);
                b.Color = Pal.WoodDark;
            }
            b.Color = Pal.Cream;
            b.BevelBox(new Vector3(0, 0.44f, 0), new Vector3(W - 0.08f, 0.16f, L - 0.12f), 0.05f);
            b.Color = Pal.ClothBlue;
            b.BevelBox(new Vector3(0, 0.53f, -0.25f), new Vector3(W - 0.02f, 0.06f, L * 0.62f), 0.025f);
            b.Color = Pal.Cream;
            for (int k = 0; k < 4; k++) b.Box(new Vector3(-0.3f + k * 0.2f, 0.565f, -0.25f), new Vector3(0.06f, 0.01f, L * 0.62f));
            b.Color = Pal.White;
            b.BevelBox(new Vector3(0, 0.58f, L * 0.5f - 0.3f), new Vector3(0.62f, 0.12f, 0.32f), 0.05f);
            Save(b, "Bed");
        }

        static void ShopBoard()
        {
            var b = new MeshBuilder(765) { Jitter = 0.04f };
            float w = 1.6f, h = 1.1f;
            // ayaklar (duvara yaslı pano)
            b.Color = Pal.WoodDark;
            b.BevelBox(new Vector3(0, 1.45f, 0), new Vector3(w + 0.16f, h + 0.16f, 0.08f), 0.02f);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Sand, 0.4f);
            b.Box(new Vector3(0, 1.45f, -0.045f), new Vector3(w, h, 0.02f));
            // kâğıtlar
            Color[] papers = { Pal.Paper, Pal.Cream, Pal.Paper, Pal.SandLight, Pal.Paper, Pal.Cream };
            for (int i = 0; i < 6; i++)
            {
                float x = -0.55f + (i % 3) * 0.55f + b.Rand(-0.05f, 0.05f);
                float y = 1.68f - (i / 3) * 0.48f + b.Rand(-0.04f, 0.04f);
                b.Push(); b.Translate(x, y, -0.06f); b.Rotate(0, 0, b.Rand(-8, 8));
                b.Color = papers[i];
                b.Box(Vector3.zero, new Vector3(0.36f, 0.38f, 0.005f));
                b.Color = Pal.StoneDark;
                for (int k = 0; k < 3; k++) b.Box(new Vector3(0, 0.08f - k * 0.07f, -0.004f), new Vector3(0.26f - k * 0.04f, 0.02f, 0.002f));
                b.Color = i % 2 == 0 ? Pal.ClothRed : Pal.ClothGreen;
                b.Sphere(new Vector3(0, 0.16f, -0.006f), 0.02f, 5, 3);
                b.Pop();
            }
            // başlık levhası
            b.Color = Pal.RoofTeal;
            b.BevelBox(new Vector3(0, 2.15f, -0.02f), new Vector3(0.9f, 0.22f, 0.05f), 0.02f);
            b.Color = Pal.Gold;
            b.Box(new Vector3(0, 2.15f, -0.05f), new Vector3(0.7f, 0.05f, 0.01f));
            Save(b, "ShopBoard");
        }

        static void Wardrobe()
        {
            var b = new MeshBuilder(766) { Jitter = 0.04f };
            float w = 1.2f, h = 2.0f, d = 0.6f;
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(new Vector3(0, 0.08f, 0), new Vector3(w, h, d), 0.03f);
            b.Color = Pal.WoodDeep;
            b.BevelBox(new Vector3(0, h + 0.12f, 0), new Vector3(w + 0.12f, 0.1f, d + 0.08f), 0.03f);
            b.BevelBox(new Vector3(0, 0.06f, 0), new Vector3(w + 0.06f, 0.12f, d + 0.04f), 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.04f);
                b.BevelBox(new Vector3(s * w * 0.25f, 0.08f + h * 0.5f, -d * 0.5f - 0.015f), new Vector3(w * 0.5f - 0.05f, h - 0.1f, 0.03f), 0.015f);
                b.Color = Pal.WoodLight;
                b.BevelBox(new Vector3(s * w * 0.25f, 0.08f + h * 0.68f, -d * 0.5f - 0.035f), new Vector3(w * 0.5f - 0.2f, h * 0.45f, 0.015f), 0.01f);
                b.BevelBox(new Vector3(s * w * 0.25f, 0.08f + h * 0.22f, -d * 0.5f - 0.035f), new Vector3(w * 0.5f - 0.2f, h * 0.3f, 0.015f), 0.01f);
                b.Color = Pal.Brass;
                b.Sphere(new Vector3(s * 0.06f, 0.08f + h * 0.5f, -d * 0.5f - 0.05f), 0.03f, 6, 3);
            }
            // üstünde şapka kutusu
            b.Color = Pal.ClothRed;
            b.Cylinder(new Vector3(-0.25f, h + 0.17f, 0), 0.2f, 0.2f, 0.2f, 10);
            b.Color = Pal.Cream;
            b.Cylinder(new Vector3(-0.25f, h + 0.37f, 0), 0.21f, 0.21f, 0.04f, 10);
            Save(b, "Wardrobe");
        }

        static void Wheelbarrow()
        {
            var b = new MeshBuilder(767) { Jitter = 0.04f };
            // kasa
            b.Color = Pal.Mix(Pal.ClothGreen, Pal.Steel, 0.3f);
            var prof = new List<Vector2> { new Vector2(-0.55f, 0.75f), new Vector2(0.65f, 0.75f), new Vector2(0.45f, 0.35f), new Vector2(-0.35f, 0.35f) };
            b.Push(); b.Translate(0, 0, 0); b.Rotate(0, 90f, 0);
            // yan duvarlar
            for (int s = -1; s <= 1; s += 2) { b.Push(); b.Translate(0, 0, s * 0.33f); b.Extrude(prof, 0.04f); b.Pop(); }
            b.Pop();
            b.Box(new Vector3(0, 0.36f, 0.05f), new Vector3(0.66f, 0.04f, 0.8f));
            b.Push(); b.Translate(0, 0.55f, 0.55f); b.Rotate(-30f, 0, 0); b.Box(Vector3.zero, new Vector3(0.66f, 0.45f, 0.04f)); b.Pop();
            b.Push(); b.Translate(0, 0.55f, -0.45f); b.Rotate(25f, 0, 0); b.Box(Vector3.zero, new Vector3(0.66f, 0.42f, 0.04f)); b.Pop();
            // kollar
            b.Color = Pal.Wood;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Plank(new Vector3(s * 0.25f, 0.3f, 0.75f), new Vector3(s * 0.32f, 0.55f, -1.05f), 0.06f, 0.06f, Vector3.up, 0.01f);
                b.Color = Pal.MetalDark;
                b.Rod(new Vector3(s * 0.28f, 0.33f, -0.4f), new Vector3(s * 0.28f, 0f, -0.45f), 0.025f, 4);
                b.Color = Pal.Wood;
            }
            // tekerlek
            b.Color = Pal.MetalDark;
            b.Push(); b.Translate(0, 0.22f, 0.72f); b.Rotate(0, 0, 90f);
            b.Torus(Vector3.zero, 0.19f, 0.045f, 12, 5);
            b.Color = Pal.Iron;
            b.Cylinder(new Vector3(0, -0.04f, 0), 0.05f, 0.05f, 0.08f, 6);
            for (int i = 0; i < 6; i++) b.Rod(Vector3.zero, GenUtil.Polar(i * 60f, 0.17f, 0f), 0.012f, 3);
            b.Pop();
            Save(b, "Wheelbarrow");
        }

        static void HayBale()
        {
            var b = new MeshBuilder(768) { Jitter = 0.08f };
            b.Color = Pal.GrassDry;
            b.BevelBox(new Vector3(0, 0.25f, 0), new Vector3(1.0f, 0.5f, 0.55f), 0.07f);
            b.Color = Pal.Mix(Pal.GrassDry, Pal.Sand, 0.4f);
            for (int i = 0; i < 8; i++)
                b.Plank(new Vector3(b.Rand(-0.5f, 0.5f), 0.5f, b.Rand(-0.25f, 0.25f)), new Vector3(b.Rand(-0.5f, 0.5f), 0.52f, b.Rand(-0.25f, 0.25f)), 0.02f, 0.015f, Vector3.up);
            b.Color = Pal.Rope;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new Vector3(s * 0.25f, 0.505f, 0), new Vector3(0.03f, 0.01f, 0.57f));
                b.Box(new Vector3(s * 0.25f, 0.25f, 0.28f), new Vector3(0.03f, 0.5f, 0.01f));
                b.Box(new Vector3(s * 0.25f, 0.25f, -0.28f), new Vector3(0.03f, 0.5f, 0.01f));
            }
            Save(b, "HayBale");
        }

        static void Bench()
        {
            var b = new MeshBuilder(769) { Jitter = 0.05f };
            for (int i = 0; i < 3; i++)
            {
                b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.06f);
                b.BevelBox(new Vector3(0, 0.45f, -0.14f + i * 0.14f), new Vector3(1.6f, 0.05f, 0.12f), 0.01f);
            }
            for (int i = 0; i < 2; i++)
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.06f);
                b.Push(); b.Translate(0, 0.72f + i * 0.17f, 0.24f); b.Rotate(-12f, 0, 0);
                b.BevelBox(Vector3.zero, new Vector3(1.6f, 0.11f, 0.04f), 0.01f);
                b.Pop();
            }
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Plank(new Vector3(s * 0.65f, 0f, -0.18f), new Vector3(s * 0.65f, 0.45f, -0.15f), 0.05f, 0.05f, Vector3.forward);
                b.Plank(new Vector3(s * 0.65f, 0f, 0.2f), new Vector3(s * 0.65f, 0.95f, 0.3f), 0.05f, 0.05f, Vector3.forward);
                b.Plank(new Vector3(s * 0.65f, 0.6f, -0.2f), new Vector3(s * 0.65f, 0.62f, 0.26f), 0.05f, 0.04f, Vector3.up);
            }
            Save(b, "Bench");
        }

        static void Logbook()
        {
            var b = new MeshBuilder(770) { Jitter = 0.03f };
            b.Color = Pal.Mix(Pal.ClothRed, Pal.WoodDark, 0.4f);
            b.BevelBox(new Vector3(0, 0.03f, 0), new Vector3(0.34f, 0.06f, 0.26f), 0.01f);
            b.Color = Pal.Paper;
            b.Box(new Vector3(0.01f, 0.03f, 0), new Vector3(0.32f, 0.045f, 0.24f));
            b.Color = Pal.Gold;
            b.Box(new Vector3(0, 0.061f, 0), new Vector3(0.18f, 0.003f, 0.04f));
            b.Color = Pal.ClothRed;
            b.Box(new Vector3(0.05f, 0.04f, -0.14f), new Vector3(0.02f, 0.005f, 0.08f));
            // tüy kalem + mürekkep
            b.Color = Pal.Black;
            b.Cylinder(new Vector3(0.3f, 0, 0.05f), 0.04f, 0.035f, 0.06f, 6);
            b.Color = Pal.White;
            b.Plank(new Vector3(0.3f, 0.05f, 0.05f), new Vector3(0.36f, 0.25f, 0.12f), 0.04f, 0.005f, Vector3.right);
            Save(b, "Logbook");
        }

        static void Anchor()
        {
            var b = new MeshBuilder(771) { Jitter = 0.04f };
            b.Color = Pal.Mix(Pal.Rust, Pal.Iron, 0.4f);
            b.Push(); b.Translate(0, 0.1f, 0); b.Rotate(0, 0, 80f);
            b.Rod(new Vector3(0, -0.8f, 0), new Vector3(0, 0.8f, 0), 0.07f, 6);
            b.Torus(new Vector3(0, 0.95f, 0) , 0.15f, 0.04f, 8, 4);
            b.Rod(new Vector3(-0.5f, 0.55f, 0), new Vector3(0.5f, 0.55f, 0), 0.05f, 6);
            b.Torus(new Vector3(0, -0.4f, 0), 0.5f, 0.06f, 10, 5, 180f);
            b.Push(); b.Rotate(0, 0, 180f); b.Pop();
            b.Pop();
            Save(b, "Anchor");
        }

        static void Buoy()
        {
            var b = new MeshBuilder(772) { Jitter = 0.04f };
            var prof = new List<Vector2> { new Vector2(0, -0.5f), new Vector2(0.45f, -0.35f), new Vector2(0.55f, 0f), new Vector2(0.5f, 0.25f), new Vector2(0.2f, 0.45f), new Vector2(0, 0.5f) };
            b.Lathe(prof, 10, 0, s => s % 2 == 0 ? Pal.LhRed : Pal.LhWhite);
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(0, 0.45f, 0), new Vector3(0, 1.3f, 0), 0.04f, 5);
            b.Torus(new Vector3(0, 1.35f, 0), 0.12f, 0.025f, 8, 3);
            b.SetSlot("Flare");
            b.Color = Color.white;
            b.Sphere(new Vector3(0, 1.45f, 0), 0.08f, 6, 4);
            Save(b, "Buoy");
        }
    }
}
