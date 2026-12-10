// Doğa: 3 çam varyasyonu, 2 kuru ağaç, 5 kaya (gürültülü icosphere, üstü yosunlu), çalılar, çimen öbekleri, mantar, kütük, devrik gövde.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class NatureGen
    {
        public static void Build()
        {
            Pine("PineTree_A", 101, 9.5f, 5, 2.6f, 1.6f);
            Pine("PineTree_B", 102, 7.0f, 4, 3.2f, 1.2f);
            Pine("PineTree_C", 103, 4.2f, 3, 1.9f, 0.8f);
            Pine("PineTree_D", 104, 11.5f, 7, 2.2f, 2.4f);
            Pine("PineTree_E", 105, 8.0f, 5, 2.9f, 1.4f);
            DeadTree("DeadTree_A", 201, 6.5f, 4);
            DeadTree("DeadTree_B", 202, 3.6f, 2);
            Rock("Rock_A", 301, new Vector3(1.6f, 1.2f, 1.4f), 2, 0.22f, 0.25f);
            Rock("Rock_B", 302, new Vector3(2.6f, 0.75f, 1.8f), 2, 0.18f, 0.35f);
            Rock("Rock_C", 303, new Vector3(1.5f, 3.6f, 1.4f), 2, 0.25f, 0.2f);
            RockCluster("Rock_D", 304);
            Rock("Rock_E", 305, new Vector3(5.5f, 4.0f, 4.8f), 2, 0.28f, 0.22f);
            Bush("Bush_A", 401, false);
            Bush("Bush_B", 402, true);
            GrassTuft("Grass_A", 501, 14, 0.45f, Pal.GrassDark, Pal.GrassLight, null);
            GrassTuft("Grass_B", 502, 12, 0.38f, Pal.GrassDark, Pal.LeafLight, new[] { Pal.FlowerYellow, Pal.FlowerWhite, Pal.FlowerPurple });
            GrassTuft("Grass_Beach", 503, 16, 0.6f, Pal.GrassDry, Pal.SandLight, null);
            Mushrooms("Mushrooms", 601);
            Stump("Stump", 602);
            FallenLog("Log_Fallen", 603);
            Pebbles("Pebbles_A", 604, false);
            Pebbles("Pebbles_Beach", 605, true);
            Wildflowers("Flowers_Patch", 606);
            Driftwood("Driftwood", 607);
            Shells("Shells", 608);
        }

        static void Pebbles(string name, int seed, bool beach)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.08f };
            int n = beach ? 9 : 7;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = GenUtil.Polar(b.Rand(0, 360), b.Rand(0f, 0.45f), 0f);
                float s = b.Rand(0.04f, 0.13f);
                Color c = beach ? Color.Lerp(Pal.StoneLight, Pal.RockWarm, b.Rand(0f, 1f)) : Color.Lerp(Pal.Stone, Pal.StoneDark, b.Rand(0f, 1f));
                b.Color = c;
                b.Icosphere(p + Vector3.up * s * 0.25f, new Vector3(s, s * b.Rand(0.45f, 0.7f), s * b.Rand(0.7f, 1f)), 0, d => 1f + (Mathf.PerlinNoise(d.x * 3 + i, d.z * 3) - 0.5f) * 0.4f);
            }
            Models.Save(b, name, "Nature");
        }

        static void Wildflowers(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            Color[] heads = { Pal.Mix(Pal.FlowerWhite, Pal.Sand, 0.3f), Pal.Mix(Pal.FlowerPurple, Pal.StoneLight, 0.45f), Pal.Mix(Pal.FlowerYellow, Pal.GrassDry, 0.45f), Pal.Mix(Pal.Berry, Pal.WoodGrey, 0.5f) };
            b.SetSlot("Grass");
            for (int i = 0; i < 10; i++)
            {
                Vector3 r = GenUtil.Polar(b.Rand(0, 360), b.Rand(0f, 0.35f), 0f);
                float h = b.Rand(0.12f, 0.3f);
                Vector3 side = GenUtil.Polar(b.Rand(0, 360), 0.03f, 0f);
                b.Color = Pal.GrassDark;
                b.Tri(r - side, r + Vector3.up * h * 0.7f + GenUtil.Polar(b.Rand(0, 360), 0.05f, 0f), r + side);
            }
            b.SetSlot("Main");
            for (int i = 0; i < 9; i++)
            {
                Vector3 r = GenUtil.Polar(b.Rand(0, 360), b.Rand(0f, 0.35f), 0f);
                float h = b.Rand(0.15f, 0.32f);
                Vector3 top = r + Vector3.up * h + GenUtil.Polar(b.Rand(0, 360), 0.03f, 0f);
                b.Color = Pal.GrassDark;
                b.Rod(r, top, 0.006f, 3, false);
                b.Color = heads[b.RandInt(0, heads.Length)];
                for (int k = 0; k < 5; k++) b.Icosphere(top + GenUtil.Polar(k * 72f, 0.022f, 0f), new Vector3(0.018f, 0.008f, 0.018f), 0);
                b.Color = Pal.Mix(Pal.FlowerYellow, Pal.Wood, 0.3f);
                b.Icosphere(top + Vector3.up * 0.006f, Vector3.one * 0.012f, 0);
            }
            Models.Save(b, name, "Nature");
        }

        static void Driftwood(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.07f };
            Color bleached = Pal.Mix(Pal.WoodGrey, Pal.SandLight, 0.4f);
            Vector3 p = new Vector3(-1.1f, 0.12f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 np = p + new Vector3(0.6f, b.Rand(-0.03f, 0.05f), b.Rand(-0.18f, 0.18f));
                b.Color = GenUtil.Vary(b, bleached, 0.06f);
                b.Rod(p, np, Mathf.Lerp(0.14f, 0.07f, i / 4f), 6, true, Mathf.Lerp(0.14f, 0.07f, (i + 1) / 4f));
                p = np;
            }
            b.Color = Pal.Mul(bleached, 0.9f);
            b.Rod(new Vector3(-0.4f, 0.15f, 0.02f), new Vector3(-0.1f, 0.5f, 0.35f), 0.05f, 5, true, 0.02f);
            b.Rod(new Vector3(-1.1f, 0.12f, 0f), new Vector3(-1.45f, 0.08f, -0.2f), 0.09f, 5, true, 0.03f);
            Models.Save(b, name, "Nature");
        }

        static void Shells(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = GenUtil.Polar(i * 120f + b.Rand(-30, 30), b.Rand(0.1f, 0.35f), 0f);
                b.Push(); b.Translate(c); b.Rotate(0, b.Rand(0, 360), 0);
                // tarak kabuğu: yelpaze kaburgalar
                for (int k = 0; k < 7; k++)
                {
                    b.Color = k % 2 == 0 ? Pal.Mix(Pal.Cream, Pal.Blush, 0.3f) : Pal.Mix(Pal.Cream, Pal.Sand, 0.4f);
                    float a = -60f + k * 20f;
                    b.Rod(Vector3.up * 0.01f, GenUtil.Polar(a + 90f, 0.08f, 0.02f), 0.012f, 3, true, 0.016f);
                }
                b.Pop();
            }
            // deniz yıldızı
            b.Color = Pal.Mix(Pal.Copper, Pal.ClothRed, 0.3f);
            Vector3 sc = new Vector3(0.25f, 0.01f, -0.25f);
            for (int k = 0; k < 5; k++) b.Rod(sc, sc + GenUtil.Polar(k * 72f + 10f, 0.1f, 0f), 0.022f, 4, true, 0.006f);
            Models.Save(b, name, "Nature");
        }

        static float N3(Vector3 p, float f, float seed)
        {
            return (Mathf.PerlinNoise(p.x * f + seed, p.y * f + seed * 0.7f) + Mathf.PerlinNoise(p.y * f + seed * 1.3f, p.z * f + 3.1f) + Mathf.PerlinNoise(p.z * f + 7.7f, p.x * f + seed * 0.3f)) / 3f;
        }

        // ------------------------------------------------------------------ çam
        static void Pine(string name, int seed, float height, int tiers, float baseRadius, float trunkVisible)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            // gövde
            b.SetSlot("Main");
            b.Color = Pal.Bark;
            float trunkR = 0.14f + height * 0.02f;
            b.Cylinder(new Vector3(0, -0.3f, 0), trunkR * 1.25f, trunkR * 0.5f, height * 0.75f, 6, false, true, b.Rand(0, 60));
            // kök çıkıntıları
            b.Color = Pal.BarkDark;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + b.Rand(-20, 20);
                Vector3 d = GenUtil.Polar(a, 1f, 0f);
                b.Rod(d * trunkR * 0.6f + Vector3.up * 0.25f, d * (trunkR * 2.6f) + Vector3.down * 0.05f, trunkR * 0.35f, 4, true, trunkR * 0.15f);
            }
            // katmanlar
            b.SetSlot("Foliage");
            float foliageStart = trunkVisible;
            float span = height - foliageStart;
            float tierH = span / tiers * 1.55f;
            for (int t = 0; t < tiers; t++)
            {
                float f = t / (float)(tiers - 1);
                float y0 = foliageStart + f * (span - tierH * 0.75f);
                float r = Mathf.Lerp(baseRadius, baseRadius * 0.32f, f) * b.Rand(0.9f, 1.1f);
                float h = tierH * Mathf.Lerp(1f, 0.75f, f) * (t == tiers - 1 ? 1.45f : 1f);
                int sides = 7 + (t % 2);
                Color top = t % 2 == 0 ? Pal.Pine : Pal.PineLight;
                Color under = Pal.PineDark;
                var prof = new List<Vector2>
                {
                    new Vector2(0f, y0 + h * 0.18f),
                    new Vector2(r * 0.85f, y0 - h * 0.04f),
                    new Vector2(r, y0 + h * 0.06f),
                    new Vector2(r * 0.6f, y0 + h * 0.48f),
                    new Vector2(0f, y0 + h)
                };
                b.Push();
                // eğimi katmanın kendi tabanı etrafında uygula (ağaç dibinde değil; aksi halde üst katmanlar kayıyordu)
                b.Translate(0, y0, 0);
                b.Rotate(b.Rand(-5f, 5f), b.Rand(0f, 360f), b.Rand(-5f, 5f));
                b.Translate(0, -y0, 0);
                b.Lathe(prof, sides, 0f, s => s == 0 ? under : (s == 1 ? Pal.Mix(top, under, 0.35f) : (s == 2 ? top : Pal.Mix(top, Pal.PineLight, 0.3f))));
                b.Pop();
            }
            // tepe
            b.Color = Pal.PineLight;
            // tepe: son katman uzatıldı (ayrı koni yok — kopuk görünüyordu)
            var info = Models.Save(b, name, "Nature");
            // çarpışma: gövde kapsülü prefab'da (CapsuleCollider)
        }

        // ------------------------------------------------------------------ kuru ağaç
        static void DeadTree(string name, int seed, float height, int branches)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            b.Color = Pal.WoodGrey;
            float r = 0.2f + height * 0.015f;
            // kıvrık gövde: segmentler
            Vector3 p = new Vector3(0, -0.3f, 0);
            Vector3 dir = Vector3.up;
            int segs = 5;
            var points = new List<Vector3> { p };
            for (int i = 0; i < segs; i++)
            {
                dir = (dir + new Vector3(b.Rand(-0.3f, 0.3f), 0, b.Rand(-0.3f, 0.3f))).normalized;
                dir.y = Mathf.Max(dir.y, 0.75f); dir.Normalize();
                Vector3 np = p + dir * (height / segs);
                float r0 = Mathf.Lerp(r, r * 0.25f, i / (float)segs), r1 = Mathf.Lerp(r, r * 0.25f, (i + 1) / (float)segs);
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodGrey : Pal.WoodGreyDark, 0.05f);
                b.Rod(p, np, r0, 6, true, r1);
                points.Add(np);
                p = np;
            }
            // dallar
            for (int k = 0; k < branches; k++)
            {
                int idx = 2 + k % (segs - 2);
                Vector3 bp = Vector3.Lerp(points[idx], points[idx + 1], b.Rand(0.1f, 0.6f));
                Vector3 bd = (GenUtil.Polar(b.Rand(0, 360), 1f, 0f) + Vector3.up * b.Rand(0.4f, 1.0f)).normalized;
                float len = height * b.Rand(0.25f, 0.4f);
                Vector3 be = bp + bd * len;
                float br = r * 0.35f;
                b.Color = Pal.WoodGreyDark;
                b.Rod(bp, be, br, 5, true, br * 0.3f);
                // alt dal
                Vector3 sd = (bd + GenUtil.Polar(b.Rand(0, 360), 0.8f, 0f) + Vector3.up * 0.3f).normalized;
                Vector3 sp = Vector3.Lerp(bp, be, 0.6f);
                b.Rod(sp, sp + sd * len * 0.45f, br * 0.45f, 4, true, br * 0.12f);
            }
            // kökler
            b.Color = Pal.WoodGreyDark;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = GenUtil.Polar(i * 72f + b.Rand(-15, 15), 1f, 0f);
                b.Rod(d * r * 0.4f + Vector3.up * 0.3f, d * r * 3.2f + Vector3.down * 0.1f, r * 0.4f, 4, true, r * 0.12f);
            }
            Models.Save(b, name, "Nature");
        }

        // ------------------------------------------------------------------ kayalar
        public static Color RockColor(Vector3 n, float noise, bool mossy)
        {
            Color c = Color.Lerp(Pal.RockBlue, Pal.RockBlueDark, noise);
            if (noise > 0.62f) c = Color.Lerp(c, Pal.Stone, 0.5f);
            if (mossy && n.y > 0.55f) c = Color.Lerp(c, Color.Lerp(Pal.Moss, Pal.GrassDark, noise), Mathf.Clamp01((n.y - 0.55f) * 3.5f));
            return c;
        }

        static void Rock(string name, int seed, Vector3 size, int subdiv, float noiseAmp, float flatBottom)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            float s = seed * 1.37f;
            Vector3 radius = size * 0.5f;
            b.Icosphere(new Vector3(0, radius.y * 0.7f, 0), radius, subdiv,
                d =>
                {
                    float n = N3(d * 1.6f, 1.0f, s) - 0.5f;
                    float n2 = N3(d * 4f, 1.0f, s + 9f) - 0.5f;
                    float disp = 1f + n * noiseAmp * 2f + n2 * noiseAmp * 0.6f;
                    // düz taban
                    if (d.y < -0.3f) disp *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((-d.y - 0.3f) * 2.5f));
                    return disp;
                },
                (fc, n) => RockColor(n, Mathf.PerlinNoise(fc.x * 1.3f + s, fc.z * 1.3f + fc.y), true));
            b.PivotBottomCenter();
            b.Offset(new Vector3(0, -size.y * 0.08f, 0)); // biraz gömülü
            Models.Save(b, name, "Nature");
        }

        static void RockCluster(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.06f };
            for (int i = 0; i < 4; i++)
            {
                float s = seed + i * 3.3f;
                Vector3 c = i == 0 ? Vector3.zero : GenUtil.Polar(i * 120f + b.Rand(-20, 20), b.Rand(0.7f, 1.1f), 0f);
                Vector3 r = (i == 0 ? new Vector3(0.75f, 0.6f, 0.7f) : new Vector3(0.4f, 0.32f, 0.38f) * b.Rand(0.8f, 1.2f));
                b.Icosphere(c + Vector3.up * r.y * 0.6f, r, 1,
                    d => 1f + (N3(d * 2f, 1f, s) - 0.5f) * 0.5f,
                    (fc, n) => RockColor(n, Mathf.PerlinNoise(fc.x * 2f + s, fc.z * 2f), true));
            }
            b.PivotBottomCenter();
            b.Offset(new Vector3(0, -0.08f, 0));
            Models.Save(b, name, "Nature");
        }

        // ------------------------------------------------------------------ çalılar
        static void Bush(string name, int seed, bool berries)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.07f };
            b.SetSlot("Foliage");
            int blobs = berries ? 5 : 4;
            var centers = new List<(Vector3 c, Vector3 r)>();
            for (int i = 0; i < blobs; i++)
            {
                Vector3 c = i == 0 ? new Vector3(0, 0.55f, 0) : GenUtil.Polar(i * 360f / (blobs - 1) + b.Rand(-25, 25), b.Rand(0.45f, 0.65f), b.Rand(0.35f, 0.5f));
                Vector3 r = (i == 0 ? new Vector3(0.65f, 0.55f, 0.65f) : new Vector3(0.45f, 0.4f, 0.45f)) * b.Rand(0.85f, 1.15f);
                centers.Add((c, r));
                float s = seed + i * 2.1f;
                b.Icosphere(c, r, 1, d => 1f + (N3(d * 2.5f, 1f, s) - 0.5f) * 0.45f,
                    (fc, n) =>
                    {
                        float t = Mathf.Clamp01(n.y * 0.5f + 0.5f);
                        Color col = Color.Lerp(Pal.Mix(Pal.Leaf, Pal.PineDark, 0.5f), Pal.LeafLight, t * t);
                        return berries ? Color.Lerp(col, Pal.GrassDark, 0.2f) : col;
                    });
            }
            if (berries)
            {
                b.SetSlot("Main");
                for (int i = 0; i < 14; i++)
                {
                    var (c, r) = centers[b.RandInt(0, centers.Count)];
                    Vector3 d = new Vector3(b.Rand(-1f, 1f), b.Rand(-0.1f, 1f), b.Rand(-1f, 1f)).normalized;
                    b.Color = i % 4 == 0 ? Pal.FlowerWhite : Pal.Berry;
                    b.Icosphere(c + Vector3.Scale(d, r) * 0.98f, Vector3.one * 0.06f, 0);
                }
            }
            b.PivotBottomCenter();
            b.Offset(new Vector3(0, -0.1f, 0));
            Models.Save(b, name, "Nature");
        }

        // ------------------------------------------------------------------ çimen
        static void GrassTuft(string name, int seed, int blades, float height, Color baseC, Color tipC, Color[] flowers)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.08f };
            b.SetSlot("Grass");
            for (int i = 0; i < blades; i++)
            {
                float a = b.Rand(0, 360);
                float r = b.Rand(0f, 0.18f);
                Vector3 root = GenUtil.Polar(a, r, -0.02f);
                Vector3 lean = GenUtil.Polar(a + b.Rand(-30, 30), b.Rand(0.08f, 0.22f), 0f);
                float h = height * b.Rand(0.6f, 1.15f);
                float w = b.Rand(0.035f, 0.06f);
                Vector3 side = GenUtil.Polar(a + 90f + b.Rand(-30, 30), w, 0f);
                Vector3 mid = root + lean * 0.4f + Vector3.up * h * 0.55f;
                Vector3 tip = root + lean + Vector3.up * h;
                b.Color = baseC;
                b.Quad(root - side, mid - side * 0.7f, mid + side * 0.7f, root + side);
                b.Color = Color.Lerp(baseC, tipC, 0.8f);
                b.Tri(mid - side * 0.7f, tip, mid + side * 0.7f);
            }
            if (flowers != null)
            {
                b.SetSlot("Main");
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = GenUtil.Polar(b.Rand(0, 360), b.Rand(0.03f, 0.15f), height * b.Rand(0.8f, 1.1f));
                    b.Color = Pal.GrassDark;
                    b.Rod(new Vector3(p.x * 0.7f, 0, p.z * 0.7f), p, 0.008f, 3, false);
                    b.Color = flowers[i % flowers.Length];
                    b.Icosphere(p, new Vector3(0.05f, 0.03f, 0.05f), 0);
                    b.Color = Pal.FlowerYellow;
                    b.Icosphere(p + Vector3.up * 0.02f, Vector3.one * 0.018f, 0);
                }
            }
            Models.Save(b, name, "Nature");
        }

        static void Mushrooms(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = i == 0 ? Vector3.zero : GenUtil.Polar(i * 120f + b.Rand(-30, 30), b.Rand(0.1f, 0.22f), 0f);
                float h = b.Rand(0.08f, 0.2f) * (i == 0 ? 1.4f : 1f);
                b.Color = Pal.Cream;
                b.Cylinder(p, 0.025f, 0.02f, h, 6);
                b.Color = i % 2 == 0 ? Pal.ClothRed : Pal.Mix(Pal.Wood, Pal.ClothRed, 0.3f);
                var prof = new List<Vector2> { new Vector2(0, h - 0.01f), new Vector2(h * 0.45f, h - 0.005f), new Vector2(h * 0.38f, h + h * 0.18f), new Vector2(0, h + h * 0.32f) };
                b.Push(); b.Translate(p); b.Lathe(prof, 8); b.Pop();
                b.Color = Pal.White;
                for (int k = 0; k < 3; k++) b.Icosphere(p + GenUtil.Polar(k * 120f + i * 40f, h * 0.22f, h * 1.24f), Vector3.one * 0.012f, 0);
            }
            Models.Save(b, name, "Nature");
        }

        static void Stump(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            b.Color = Pal.Bark;
            b.Cylinder(new Vector3(0, -0.15f, 0), 0.42f, 0.36f, 0.6f, 8, false, false);
            b.Color = Pal.WoodLight;
            b.Cylinder(new Vector3(0, 0.45f, 0), 0.36f, 0.33f, 0.02f, 8, false, true);
            b.Color = Pal.Wood;
            b.Tube(new Vector3(0, 0.455f, 0), 0.24f, 0.24f, 0.2f, 0.2f, 0.02f, 8);
            b.Color = Pal.BarkDark;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = GenUtil.Polar(i * 72f + 10f, 1f, 0f);
                b.Rod(d * 0.25f + Vector3.up * 0.2f, d * 0.75f + Vector3.down * 0.08f, 0.12f, 4, true, 0.04f);
            }
            b.Color = Pal.Moss;
            b.Icosphere(new Vector3(0.25f, 0.42f, -0.15f), new Vector3(0.18f, 0.06f, 0.14f), 1);
            Models.Save(b, name, "Nature");
        }

        static void FallenLog(string name, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            b.Color = Pal.Bark;
            b.Push(); b.Translate(-1.6f, 0.32f, 0); b.Rotate(0, 0, -90f);
            b.Cylinder(Vector3.zero, 0.34f, 0.28f, 3.2f, 8, false, false);
            b.Pop();
            b.Color = Pal.WoodLight;
            b.Push(); b.Translate(-1.6f, 0.32f, 0); b.Rotate(0, 0, 90f);
            b.Cylinder(Vector3.zero, 0.34f, 0.34f, 0.01f, 8, false, true);
            b.Pop();
            b.Push(); b.Translate(1.6f, 0.32f, 0); b.Rotate(0, 0, -90f);
            b.Cylinder(Vector3.zero, 0.28f, 0.28f, 0.01f, 8, false, true);
            b.Pop();
            b.Color = Pal.Moss;
            for (int i = 0; i < 4; i++)
                b.Icosphere(new Vector3(-1.2f + i * 0.8f, 0.6f, b.Rand(-0.1f, 0.1f)), new Vector3(0.3f, 0.08f, 0.22f), 1);
            b.Color = Pal.WoodGrey;
            b.Rod(new Vector3(0.4f, 0.5f, 0.15f), new Vector3(0.8f, 1.1f, 0.5f), 0.06f, 4, true, 0.02f);
            Models.Save(b, name, "Nature");
        }
    }
}
