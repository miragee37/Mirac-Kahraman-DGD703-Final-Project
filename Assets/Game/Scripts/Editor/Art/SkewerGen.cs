// [Easter egg sanat] Ateş başında ŞİŞ: hasır şiş sepeti (kamp ateşi oturaklarının arasında) + elde tutulan şişler (balık / sucuk).
// Her şiş prefab'ı: Stick (ortak çubuk) + Raw / Cooked / Burnt (yemek, AYRI mesh çocukları: kod SetActive ile birini açar) +
// Grip (tutma noktası, çubuğun sapı) + Tip (yemeğin merkezi, ateşe uzatılan uç) + SmokePoint (yanık duman çapası).
// Şiş yerel ekseni: +Z = çubuk boyu (kök = sap ucu, z 0 → 0.94 m), +Y yukarı. Konum: Fener.Visual.StationAnchors.SkewerBasket.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class SkewerGen
    {
        public const float StickLen = 0.94f;
        public const float FoodY = 0.008f;     // çubuk ekseninin yemek kısmındaki yüksekliği
        public const float FoodZ = 0.72f;      // yemeğin merkezi (Tip)
        public static readonly Vector3 GripLocal = new Vector3(0f, 0f, 0.09f);
        public static Vector3 TipLocal => new Vector3(0f, FoodY, FoodZ);
        public static readonly string[] States = { "Raw", "Cooked", "Burnt" };

        static readonly Color EmberA = new Color(0.72f, 0.16f, 0.03f), EmberB = new Color(1f, 0.46f, 0.08f);

        public static void Build()
        {
            Models.Save(Stick(1700), "Skewer_Stick", "Items", false, 180f, 0.01f);
            for (int s = 0; s < 3; s++)
            {
                Models.Save(Fish(1710 + s, s), "Skewer_Fish_" + States[s], "Items", true, 70f, 0.01f);
                Models.Save(Sucuk(1720 + s, s), "Skewer_Sucuk_" + States[s], "Items", true, 60f, 0.01f);
            }
            Basket();
        }

        // ================================================================== çubuk (kabuklu dal, ip sarılı sap, yontulmuş uç)
        static MeshBuilder Stick(int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.05f };
            Vector3 p0 = new Vector3(0f, 0f, 0f), p1 = new Vector3(0.007f, 0.004f, 0.28f), p2 = new Vector3(0f, FoodY, 0.52f), p3 = new Vector3(0f, FoodY, 0.86f);
            b.Color = GenUtil.Vary(b, Pal.Bark, 0.05f);
            b.Rod(p0, p1, 0.013f, 6, true, 0.012f); b.Sphere(p1, 0.012f, 6, 3);
            b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Bark, Pal.WoodLight, 0.25f), 0.05f);
            b.Rod(p1, p2, 0.012f, 6, false, 0.0105f); b.Sphere(p2, 0.0105f, 6, 3);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Cream, 0.15f);                     // kabuğu soyulmuş kısım (yemeğin geçtiği yer)
            b.Rod(p2, p3, 0.0095f, 6, false);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Black, 0.35f);                     // ateşe değen uç hafif isli
            b.Rod(p3, new Vector3(0f, FoodY, StickLen), 0.0095f, 6, false, 0.0015f);
            b.Color = Pal.WoodLight; b.Push(); b.Rotate(-90f, 0, 0); b.Cylinder(new Vector3(0, -0.002f, 0), 0.0125f, 0.0125f, 0.003f, 6); b.Pop(); // kesik sap ucu
            // budak + kısa kırık dal
            b.Color = Pal.BarkDark;
            Vector3 k = Vector3.Lerp(p1, p2, 0.35f);
            b.Rod(k, k + new Vector3(0.03f, 0.014f, 0.02f), 0.005f, 4, true, 0.003f);
            b.Sphere(Vector3.Lerp(p0, p1, 0.75f) + new Vector3(-0.011f, 0.003f, 0f), 0.005f, 4, 2);
            // ip sarılı sap (düzensiz sarım)
            for (int i = 0; i < 6; i++)
            {
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Rope : Pal.Mul(Pal.Rope, 0.84f), 0.04f);
                float z = 0.04f + i * 0.019f + b.Rand(-0.003f, 0.003f);
                b.Push(); b.Translate(0.0002f * i, 0.0001f * i, z); b.Rotate(90f + b.Rand(-9f, 9f), 0f, 0f);
                b.Torus(Vector3.zero, 0.0135f, 0.0035f, 8, 3); b.Pop();
            }
            b.Color = Pal.Rope; b.Rod(new Vector3(0.012f, -0.004f, 0.15f), new Vector3(0.02f, -0.03f, 0.17f), 0.0025f, 3); // sarkan ip ucu
            return b;
        }

        // ================================================================== BALIK (baş uca doğru, çubuk ağızdan girer)
        static void Embers(MeshBuilder b, System.Func<float, float, Vector3> surf, int n)
        {
            b.SetSlot("Lamp");
            for (int i = 0; i < n; i++)
            {
                b.Color = Color.Lerp(EmberA, EmberB, b.Rand(0f, 1f));
                Vector3 p = surf(b.Rand(-0.85f, 0.85f), b.Rand(0f, 360f));
                float r = b.Rand(0.004f, 0.0085f);
                b.Icosphere(p, new Vector3(r, r * 0.8f, r * 1.3f), 0);
            }
            b.SetSlot("Main");
        }

        static MeshBuilder Fish(int seed, int state)
        {
            var b = new MeshBuilder(seed) { Jitter = state == 2 ? 0.14f : 0.05f };
            const float RX = 0.031f, RY = 0.052f, RZ = 0.115f;
            float shrink = state == 0 ? 1f : (state == 1 ? 0.96f : 0.9f);
            Color back, side, belly, fin;
            switch (state)
            {
                case 0: back = new Color(0.40f, 0.47f, 0.55f); side = new Color(0.72f, 0.74f, 0.76f); belly = new Color(0.94f, 0.82f, 0.80f); fin = new Color(0.55f, 0.58f, 0.62f); break;
                case 1: back = new Color(0.50f, 0.29f, 0.11f); side = new Color(0.78f, 0.52f, 0.22f); belly = new Color(0.90f, 0.68f, 0.34f); fin = new Color(0.40f, 0.22f, 0.08f); break;
                default: back = new Color(0.07f, 0.065f, 0.065f); side = new Color(0.12f, 0.105f, 0.1f); belly = new Color(0.2f, 0.18f, 0.17f); fin = new Color(0.05f, 0.05f, 0.05f); break;
            }
            float Taper(float t) => (1f - 0.62f * Mathf.Pow(Mathf.Clamp01(-t), 1.4f)) * (1f - 0.18f * Mathf.Pow(Mathf.Clamp01(t), 2f));

            var body = new MeshBuilder(seed + 50) { Jitter = b.Jitter };
            body.SetSlot(state == 1 ? "Glossy" : "Main");
            body.Icosphere(Vector3.zero, new Vector3(RX, RY, RZ) * shrink, 3,
                d => state == 2 ? 1f + 0.08f * (Mathf.PerlinNoise(d.x * 7f + 3f, d.z * 7f + d.y * 5f) - 0.5f) : 1f,
                (fc, n) =>
                {
                    float up = n.y;
                    Color c = up > 0.35f ? back : (up < -0.4f ? belly : side);
                    if (up > 0.1f && up <= 0.35f) c = Color.Lerp(side, back, 0.5f);
                    float sp = Mathf.PerlinNoise(fc.x * 300f + 1.3f, fc.z * 260f + fc.y * 200f);
                    if (state == 0)
                    {
                        if (up > 0.3f && sp > 0.74f) c = Pal.Mul(back, 0.75f);                                   // sırt benekleri
                        if (Mathf.Abs(up) < 0.12f) c = Color.Lerp(c, new Color(0.9f, 0.6f, 0.64f), 0.55f);         // pembe yan çizgi
                    }
                    else if (state == 1)
                    {
                        float band = Mathf.Repeat(fc.z / 0.034f + fc.y / 0.05f, 1f);                             // ızgara izi: yanlarda çapraz kömür çizgileri
                        if (band < 0.16f && Mathf.Abs(n.x) > 0.55f) c = Color.Lerp(c, new Color(0.3f, 0.15f, 0.05f), 0.75f);
                        if (sp > 0.8f) c = Color.Lerp(c, new Color(1f, 0.85f, 0.5f), 0.3f);                      // yağ parlaması
                    }
                    else
                    {
                        if (sp > 0.62f) c = Color.Lerp(c, new Color(0.42f, 0.4f, 0.38f), 0.7f);                  // kül lekeleri
                        if (sp < 0.2f) c = new Color(0.03f, 0.03f, 0.035f);
                    }
                    return c;
                });
            body.Deform(p =>
            {
                float t = p.z / (RZ * shrink);
                float s = Taper(t);
                return new Vector3(p.x * s, p.y * s - 0.006f * Mathf.Clamp01(-t), p.z + (state == 2 ? 0.004f : 0f));
            });
            b.Push(); b.Translate(0f, FoodY, FoodZ); b.Append(body);
            b.SetSlot(state == 1 ? "Glossy" : "Main");

            // kuyruk (çatal), sırt yüzgeci, göğüs yüzgeçleri
            float tz = -RZ * shrink + 0.012f, tl = state == 2 ? 0.032f : 0.05f;
            b.Color = fin;
            b.DoubleTri(new Vector3(0, 0.002f, tz), new Vector3(0, 0.045f * shrink, tz - tl), new Vector3(0, 0.012f, tz - tl * 0.62f));
            b.DoubleTri(new Vector3(0, -0.002f, tz), new Vector3(0, -0.012f, tz - tl * 0.62f), new Vector3(0, -0.04f * shrink, tz - tl * 0.95f));
            b.DoubleTri(new Vector3(0, 0.002f, tz), new Vector3(0, 0.012f, tz - tl * 0.62f), new Vector3(0, -0.012f, tz - tl * 0.62f));
            if (state != 2 || seed % 2 == 0)
            {
                float dh = state == 2 ? 0.014f : 0.024f;
                b.DoubleTri(new Vector3(0, RY * shrink * 0.9f, -0.035f), new Vector3(0, RY * shrink * 0.92f + dh, -0.005f), new Vector3(0, RY * shrink * 0.85f, 0.04f));
                b.DoubleTri(new Vector3(0, RY * shrink * 0.9f, -0.035f), new Vector3(0, RY * shrink * 0.75f + dh * 0.6f, -0.05f), new Vector3(0, RY * shrink * 0.92f + dh, -0.005f));
            }
            foreach (int sx in new[] { -1, 1 })
            {
                float px = sx * RX * shrink * 0.85f;
                b.DoubleTri(new Vector3(px, -0.018f, 0.045f), new Vector3(px + sx * 0.016f, -0.034f, 0.012f), new Vector3(px + sx * 0.004f, -0.03f, 0.04f));
                // solungaç kapağı çizgisi
                b.Color = state == 0 ? new Color(0.62f, 0.38f, 0.42f) : (state == 1 ? new Color(0.34f, 0.18f, 0.07f) : Pal.Black);
                b.Push(); b.Translate(sx * RX * shrink * 0.83f, 0.004f, 0.058f * shrink); b.Rotate(0f, sx * 12f, 8f);
                b.Box(Vector3.zero, new Vector3(0.004f, 0.05f * shrink, 0.005f)); b.Pop();
                // göz: çiğ = parlak koyu bebek; pişmiş = beyaz (pişmiş balık gözü); yanık = kül grisi + kömür
                b.SetSlot(state == 0 ? "Glossy" : "Main");
                Vector3 eye = new Vector3(sx * RX * shrink * 0.66f, 0.016f, 0.084f * shrink);
                b.Color = state == 0 ? new Color(0.9f, 0.86f, 0.62f) : (state == 1 ? new Color(0.93f, 0.9f, 0.84f) : new Color(0.35f, 0.33f, 0.31f));
                b.Sphere(eye, 0.0095f, 7, 4);
                b.Color = state == 1 ? new Color(0.6f, 0.58f, 0.52f) : Pal.Black;
                b.Sphere(eye + new Vector3(sx * 0.0062f, 0.001f, 0.002f), 0.005f, 6, 3);
                b.SetSlot(state == 1 ? "Glossy" : "Main");
                b.Color = fin;
            }
            // ağız: çubuk çıkar
            b.Color = state == 0 ? new Color(0.62f, 0.4f, 0.42f) : (state == 1 ? new Color(0.36f, 0.19f, 0.07f) : Pal.Black);
            b.Push(); b.Rotate(90f, 0f, 0f); b.Torus(new Vector3(0f, RZ * shrink * 0.97f, 0f), 0.0125f, 0.0035f, 8, 3); b.Pop();
            if (state == 2)
                Embers(b, (t, a) =>
                {
                    float ar = a * Mathf.Deg2Rad, e = Mathf.Sqrt(Mathf.Max(0.05f, 1f - t * t)) * Taper(t);
                    return new Vector3(Mathf.Cos(ar) * RX * shrink * e, Mathf.Sin(ar) * RY * shrink * e, t * RZ * shrink);
                }, 11);
            b.Pop();
            return b;
        }

        // ================================================================== SUCUK (üç kalın dilim, kesik yüzünde yağ benekleri)
        static MeshBuilder Sucuk(int seed, int state)
        {
            var b = new MeshBuilder(seed) { Jitter = state == 2 ? 0.14f : 0.05f };
            Color casing, inside, fat;
            switch (state)
            {
                case 0: casing = new Color(0.78f, 0.27f, 0.26f); inside = new Color(0.92f, 0.46f, 0.44f); fat = new Color(0.98f, 0.92f, 0.86f); break;
                case 1: casing = new Color(0.58f, 0.29f, 0.09f); inside = new Color(0.72f, 0.36f, 0.14f); fat = new Color(0.98f, 0.78f, 0.42f); break;
                default: casing = new Color(0.075f, 0.065f, 0.065f); inside = new Color(0.14f, 0.09f, 0.08f); fat = new Color(0.38f, 0.36f, 0.34f); break;
            }
            string slot = state == 1 ? "Glossy" : "Main";
            const float R = 0.022f, L = 0.058f;
            float[] zs = { FoodZ - 0.074f, FoodZ, FoodZ + 0.074f };
            for (int i = 0; i < zs.Length; i++)
            {
                float r = R * (state == 2 ? 0.88f : (state == 1 ? 0.95f : 1f)) * b.Rand(0.94f, 1.04f), len = L * b.Rand(0.9f, 1.05f) * (state == 2 ? 0.9f : 1f);
                b.Push(); b.Translate(0f, FoodY, zs[i]); b.Rotate(b.Rand(-7f, 7f), b.Rand(-8f, 8f), b.Rand(0f, 360f)); b.Rotate(90f, 0f, 0f);
                b.Translate(0f, -len * 0.5f, 0f);
                b.SetSlot(slot);
                var prof = new List<Vector2> { new Vector2(0f, 0f), new Vector2(r * 0.86f, 0f), new Vector2(r, len * 0.16f), new Vector2(r * 1.02f, len * 0.5f), new Vector2(r, len * 0.84f), new Vector2(r * 0.86f, len), new Vector2(0f, len) };
                b.Lathe(prof, 10, b.Rand(0f, 36f), k => k == 0 || k == prof.Count - 2 ? GenUtil.Vary(b, inside, 0.05f) : GenUtil.Vary(b, k == 1 || k == prof.Count - 3 ? Pal.Mul(casing, state == 1 ? 0.75f : 0.88f) : casing, 0.05f));
                // kesik yüzlerde yağ/baharat benekleri
                foreach (float ey in new[] { -0.0012f, len + 0.0012f })
                    for (int k = 0; k < 6; k++)
                    {
                        b.Color = k % 3 == 2 ? Pal.Mul(inside, 0.6f) : fat;
                        Vector3 p = GenUtil.Polar(b.Rand(0f, 360f), b.Rand(0.003f, r * 0.7f), ey);
                        b.Box(p, new Vector3(b.Rand(0.003f, 0.006f), 0.0015f, b.Rand(0.003f, 0.005f)));
                    }
                // kabuk: pişince çatlak/kabarcık, çiğde ince bağ izi
                if (state == 1)
                {
                    b.Color = new Color(0.25f, 0.07f, 0.03f);
                    for (int k = 0; k < 3; k++) { b.Push(); b.Rotate(0f, b.Rand(0f, 360f), 0f); b.Box(new Vector3(r * 0.98f, len * b.Rand(0.3f, 0.7f), 0f), new Vector3(0.004f, len * 0.35f, 0.006f)); b.Pop(); }
                    b.Color = new Color(1f, 0.78f, 0.45f);
                    b.Push(); b.Rotate(0f, b.Rand(0f, 360f), 0f); b.Sphere(new Vector3(r * 0.96f, len * 0.55f, 0f), 0.004f, 5, 3); b.Pop(); // yağ damlası
                }
                b.Pop();
            }
            if (state == 2)
                Embers(b, (t, a) => new Vector3(0f, FoodY, FoodZ + t * 0.1f) + Quaternion.Euler(0f, 0f, a) * new Vector3(R * 0.86f, 0f, 0f), 12);
            return b;
        }

        // ================================================================== HASIR ŞİŞ SEPETİ (pivot = zemin ortası; yerel -Z ateşe bakar)
        public static readonly Vector3 BasketTakePoint = new Vector3(0f, 0.42f, 0f);

        static void Basket()
        {
            var b = new MeshBuilder(1730) { Jitter = 0.07f };
            const float H = 0.3f, R0 = 0.2f, R1 = 0.235f, SX = 1.14f;
            float Rad(float y) => Mathf.Lerp(R0, R1, y / H);
            // taban
            b.Color = Pal.Mix(Pal.Rope, Pal.WoodDark, 0.5f);
            b.Push(); b.Scale(new Vector3(SX, 1f, 1f)); b.Cylinder(new Vector3(0, -0.01f, 0), R0 - 0.005f, R0, 0.03f, 14); b.Pop();
            // örgü sıraları (iki ton, sıra sıra kayık)
            int rows = 10;
            for (int i = 0; i < rows; i++)
            {
                float y = 0.025f + i * (H - 0.03f) / (rows - 1);
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Rope : Pal.Mix(Pal.Rope, Pal.WoodLight, 0.55f), 0.06f);
                b.Push(); b.Scale(new Vector3(SX, 1f, 1f)); b.Rotate(0f, i * 11f + b.Rand(-4f, 4f), 0f);
                b.Torus(new Vector3(0, y, 0), Rad(y), 0.0165f, 16, 4); b.Pop();
            }
            // dikey çubuklar (örgü iskeleti; dışta görünür)
            for (int i = 0; i < 14; i++)
            {
                float a = i * 360f / 14f + b.Rand(-3f, 3f);
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Rope, Pal.WoodDark, 0.4f), 0.05f);
                Vector3 lo = GenUtil.Polar(a, R0 + 0.014f, 0.01f), hi = GenUtil.Polar(a, R1 + 0.014f, H - 0.01f);
                lo.x *= SX; hi.x *= SX;
                b.Rod(lo, hi, 0.0065f, 4);
            }
            // kalın kenar (burgulu iki halat)
            b.Color = Pal.Mix(Pal.Rope, Pal.WoodDark, 0.35f);
            b.Push(); b.Scale(new Vector3(SX, 1f, 1f)); b.Torus(new Vector3(0, H + 0.008f, 0), R1, 0.022f, 18, 5);
            b.Color = Pal.Mul(Pal.Rope, 0.9f); b.Torus(new Vector3(0, H + 0.02f, 0), R1 - 0.005f, 0.012f, 18, 4); b.Pop();
            // sap: X boyunca kemer, iki burgulu kol
            foreach (float off in new[] { -0.008f, 0.008f })
            {
                b.Color = GenUtil.Vary(b, off < 0 ? Pal.Mix(Pal.Rope, Pal.WoodDark, 0.4f) : Pal.Rope, 0.04f);
                b.Push(); b.Translate(0f, H + 0.01f, off); b.Rotate(-90f, 0f, 0f); b.Rotate(0f, b.Rand(-3f, 3f), 0f);
                b.Torus(Vector3.zero, R1 * SX - 0.01f, 0.011f, 16, 4, 180f); b.Pop();
            }
            // sap ortasında ip sarımı
            for (int k = 0; k < 4; k++)
            {
                b.Color = GenUtil.Vary(b, Pal.ClothRed, 0.05f);
                float ang = (78f + k * 8f) * Mathf.Deg2Rad, rr = R1 * SX - 0.01f;
                Vector3 c = new Vector3(Mathf.Cos(ang) * rr, H + 0.01f + Mathf.Sin(ang) * rr, 0f);
                b.Push(); b.Translate(c); b.Rotate(0f, 0f, ang * Mathf.Rad2Deg); b.Torus(Vector3.zero, 0.017f, 0.0045f, 8, 3); b.Pop();
            }
            // içte kareli bez (buruşuk), bir köşesi kenardan sarkar
            Color ck0 = Pal.ClothRed, ck1 = Pal.Cream;
            b.Icosphere(new Vector3(0f, H - 0.06f, 0.02f), new Vector3(R0 * SX * 0.95f, 0.05f, R0 * 0.92f), 1,
                d => 1f + 0.22f * (Mathf.PerlinNoise(d.x * 3f + 5f, d.z * 3f) - 0.5f),
                (fc, n) => ((Mathf.FloorToInt(fc.x * 26f) + Mathf.FloorToInt(fc.z * 26f)) & 1) == 0 ? ck0 : ck1);
            for (int k = 0; k < 3; k++)
            {
                b.Color = k % 2 == 0 ? ck0 : ck1;
                b.Push(); b.Translate(-0.05f + k * 0.045f, H + 0.005f - k * 0.004f, -(R1 + 0.02f)); b.Rotate(-62f - k * 6f, b.Rand(-6f, 6f), 0f);
                b.Box(new Vector3(0f, 0f, -0.05f), new Vector3(0.05f, 0.005f, 0.11f)); b.Pop();
            }
            // şişler: dört balık + üç sucuk, sap uçları bezin içinde, yemekleri dışa doğru eğik
            var defs = new (Vector2 xz, float tiltDeg, float dirDeg, bool fish)[]
            {
                (new Vector2(-0.09f, 0.05f), 20f, 150f, true), (new Vector2(0.07f, 0.06f), 17f, 40f, true), (new Vector2(-0.02f, -0.07f), 24f, 265f, true), (new Vector2(0.1f, -0.05f), 14f, 320f, true),
                (new Vector2(0.0f, 0.0f), 8f, 90f, false), (new Vector2(-0.11f, -0.04f), 27f, 205f, false), (new Vector2(0.03f, 0.1f), 22f, 95f, false),
            };
            for (int i = 0; i < defs.Length; i++)
            {
                var d = defs[i];
                Vector3 lean = GenUtil.Polar(d.dirDeg, Mathf.Sin(d.tiltDeg * Mathf.Deg2Rad), Mathf.Cos(d.tiltDeg * Mathf.Deg2Rad));
                Quaternion q = Quaternion.LookRotation(lean, Vector3.forward) * Quaternion.Euler(0f, 0f, i * 53f);
                b.Push(); b.TRS(new Vector3(d.xz.x, 0.06f, d.xz.y), q, Vector3.one);
                b.Append(Stick(1740 + i));
                b.Append(d.fish ? Fish(1760 + i, 0) : Sucuk(1760 + i, 0));
                b.Pop();
            }
            Models.Save(b, "SkewerBasket", "Props", false, 180f, 0.12f);
        }

        // ================================================================== PREFAB'LAR
        public static void BuildPrefabs()
        {
            string props = ArtIO.EnvPrefabRoot + "/Props";
            string vis = ArtIO.EnvPrefabRoot + "/Visual";
            {
                var root = ArtPrefabs.MeshObject("SkewerBasket", Models.Get("SkewerBasket"));
                var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.17f, 0f); bc.size = new Vector3(0.6f, 0.34f, 0.52f);
                var tp = new GameObject("TakePoint"); tp.transform.SetParent(root.transform, false); tp.transform.localPosition = BasketTakePoint;
                ArtPrefabs.SaveEnv(root, props);
            }
            foreach (var kind in new[] { "Fish", "Sucuk" })
            {
                string name = "Item_Skewer" + kind;
                var root = new GameObject(name);
                ArtPrefabs.MeshObject("Stick", Models.Get("Skewer_Stick"), root.transform);
                for (int s = 0; s < 3; s++)
                {
                    var go = ArtPrefabs.MeshObject(States[s], Models.Get("Skewer_" + kind + "_" + States[s]), root.transform);
                    go.SetActive(s == 0);
                }
                void Empty(string n, Vector3 p) { var e = new GameObject(n); e.transform.SetParent(root.transform, false); e.transform.localPosition = p; }
                Empty("Grip", GripLocal);
                Empty("Tip", TipLocal);
                Empty("SmokePoint", TipLocal + new Vector3(0f, 0.06f, 0f));
                var c = root.AddComponent<CapsuleCollider>(); c.direction = 2; c.center = new Vector3(0f, 0f, StickLen * 0.5f); c.height = StickLen; c.radius = 0.06f;
                ArtPrefabs.All[name] = ArtIO.SavePrefab(root, vis);
            }
        }
    }
}
