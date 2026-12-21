// Arayüz için prosedürel sprite'lar (Assets/Art/UI): eski kâğıt panel (9-slice), kırmızı mühür halkası, pirinç plaka buton
// (normal/hover/pressed), tuş kapağı, gösterge kadranı + ibre, cep saati kadranı + akrep/yelkovan, "BEACON KEEPERS" amblemi.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class UITextures
    {
        public const string Folder = "Assets/Art/UI";
        public static readonly Dictionary<string, Object> All = new Dictionary<string, Object>();

        static readonly Color Paper = Hex(0xE9DFC7), Ink = Hex(0x2A2620), StampRed = Hex(0xB3362C), Brass = Hex(0xB88A3E), BrassDark = Hex(0x7A5A26), BrassLight = Hex(0xE8C27A);
        static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, 1f);

        // ------------------------------------------------------------------ basit raster tuval
        class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;
            public Canvas(int w, int h, Color fill) { W = w; H = h; Px = new Color[w * h]; for (int i = 0; i < Px.Length; i++) Px[i] = fill; }
            public void Blend(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                int i = y * W + x;
                var d = Px[i];
                float outA = a + d.a * (1f - a);
                if (outA < 1e-5f) { Px[i] = new Color(0, 0, 0, 0); return; }
                Px[i] = new Color((c.r * a + d.r * d.a * (1 - a)) / outA, (c.g * a + d.g * d.a * (1 - a)) / outA, (c.b * a + d.b * d.a * (1 - a)) / outA, outA);
            }
            public Texture2D ToTex()
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.SetPixels(Px); t.Apply();
                return t;
            }
        }

        /// <summary>Mürekkep maskesi (0..1) — damga tarzı çizimler için; Erase ile delik açılır.</summary>
        class Mask
        {
            public readonly int W, H; public readonly float[] A;
            public Mask(int w, int h) { W = w; H = h; A = new float[w * h]; }
            void Set(int x, int y, float v, bool erase)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int i = y * W + x;
                A[i] = erase ? Mathf.Min(A[i], 1f - v) : Mathf.Max(A[i], v);
            }
            public void Circle(float cx, float cy, float r, bool erase = false)
            {
                for (int y = (int)(cy - r - 2); y <= cy + r + 2; y++)
                    for (int x = (int)(cx - r - 2); x <= cx + r + 2; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Set(x, y, Mathf.Clamp01(r - d + 0.5f), erase);
                    }
            }
            public void Ring(float cx, float cy, float r0, float r1, bool erase = false)
            {
                for (int y = (int)(cy - r1 - 2); y <= cy + r1 + 2; y++)
                    for (int x = (int)(cx - r1 - 2); x <= cx + r1 + 2; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Set(x, y, Mathf.Clamp01(Mathf.Min(d - r0, r1 - d) + 0.5f), erase);
                    }
            }
            public void Line(Vector2 a, Vector2 b, float thick, bool erase = false)
            {
                float r = thick * 0.5f;
                int x0 = (int)(Mathf.Min(a.x, b.x) - r - 2), x1 = (int)(Mathf.Max(a.x, b.x) + r + 2);
                int y0 = (int)(Mathf.Min(a.y, b.y) - r - 2), y1 = (int)(Mathf.Max(a.y, b.y) + r + 2);
                Vector2 ab = b - a; float l2 = Mathf.Max(1e-5f, ab.sqrMagnitude);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                        float d = (a + ab * t - p).magnitude;
                        Set(x, y, Mathf.Clamp01(r - d + 0.5f), erase);
                    }
            }
            public void Poly(IList<Vector2> pts, bool erase = false)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var p in pts) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
                for (int y = (int)minY - 1; y <= maxY + 1; y++)
                    for (int x = (int)minX - 1; x <= maxX + 1; x++)
                    {
                        // 2x2 süper örnekleme
                        float cov = 0f;
                        for (int s = 0; s < 4; s++)
                        {
                            Vector2 p = new Vector2(x + 0.25f + (s % 2) * 0.5f, y + 0.25f + (s / 2) * 0.5f);
                            if (Inside(pts, p)) cov += 0.25f;
                        }
                        if (cov > 0f) Set(x, y, cov, erase);
                    }
            }
            static bool Inside(IList<Vector2> poly, Vector2 p)
            {
                bool c = false;
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                    if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
                return c;
            }
            /// <summary>Damga pürüzü: gürültüyle mürekkep boşlukları.</summary>
            public void Grunge(int seed, float amount)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float n = Mathf.PerlinNoise(x * 0.045f + seed, y * 0.045f + seed * 0.3f);
                        float n2 = Mathf.PerlinNoise(x * 0.21f + seed * 1.7f, y * 0.21f);
                        float m = Mathf.Lerp(1f, Mathf.Clamp01(0.55f + n * 0.6f), amount);
                        if (n2 > 0.72f) m *= Mathf.Lerp(1f, 0.25f, amount);
                        A[y * W + x] *= m;
                    }
            }
            public Texture2D ToTex(Color c)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                var px = new Color[W * H];
                for (int i = 0; i < px.Length; i++) px[i] = new Color(c.r, c.g, c.b, Mathf.Clamp01(A[i]) * c.a);
                t.SetPixels(px); t.Apply();
                return t;
            }
        }

        static float Fbm(float x, float y, int seed)
        {
            float s = 0, a = 0.5f, f = 1f;
            for (int i = 0; i < 5; i++) { s += a * Mathf.PerlinNoise(x * f + seed * 13.1f, y * f + seed * 7.3f); f *= 2.03f; a *= 0.5f; }
            return s;
        }

        static void SaveSprite(Texture2D tex, string name, Vector4 border, Vector2? pivot = null)
        {
            ArtIO.EnsureFolder(Folder);
            string path = Folder + "/" + name + ".png";
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            int maxSize = Fener.EditorTools.UIBuild.UIRaster.FitMaxSize(tex.width, tex.height);
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.maxTextureSize = maxSize;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            if (pivot.HasValue) { settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = pivot.Value; }
            else settings.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            All["UI_" + name.Replace("UI_", "")] = sprite;
        }

        /// <summary>Sadece amblemi yeniden üretir (ad değişikliği). Batch: -executeMethod Fener.EditorTools.Art.UITextures.EmblemBatch</summary>
        public static void EmblemBatch()
        {
            int code = 0;
            try { Emblem(); AssetDatabase.SaveAssets(); Debug.Log("[FENER] Amblem yeniden üretildi."); }
            catch (System.Exception e) { Debug.LogError("[FENER] Amblem hatası: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void BuildAll()
        {
            All.Clear();
            PaperPanel();
            StampRing();
            BrassButtons();
            Keycap();
            Gauge();
            PocketWatch();
            Emblem();
        }

        // ------------------------------------------------------------------ eski kâğıt panel
        static void PaperPanel()
        {
            int S = 256;
            var c = new Canvas(S, S, new Color(0, 0, 0, 0));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // kenara uzaklık + yırtık kenar gürültüsü
                    float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y));
                    float tear = 3f + Fbm(x * 0.09f, y * 0.09f, 3) * 7f + (Mathf.PerlinNoise(x * 0.6f, y * 0.6f) - 0.5f) * 2.5f;
                    float alpha = Mathf.Clamp01(edge - tear + 1f);
                    if (alpha <= 0f) continue;
                    float n = Fbm(x * 0.03f, y * 0.03f, 1);
                    float fiber = Mathf.PerlinNoise(x * 0.9f, y * 0.08f) * 0.04f;
                    Color col = Paper * (0.92f + n * 0.12f - fiber);
                    // kenar koyulaşması (yanık/eskime)
                    float burn = 1f - Mathf.Clamp01((edge - tear) / 22f);
                    col = Color.Lerp(col, Hex(0x9C7A4A), burn * burn * 0.65f);
                    // lekeler
                    float stain = Fbm(x * 0.018f + 40f, y * 0.018f, 5);
                    if (stain > 0.62f) col = Color.Lerp(col, Hex(0xB89868), Mathf.Clamp01((stain - 0.62f) * 5f) * 0.35f);
                    float ring = Mathf.Abs(Mathf.Sqrt((x - 190f) * (x - 190f) + (y - 70f) * (y - 70f)) - 34f);
                    if (ring < 2.5f) col = Color.Lerp(col, Hex(0xA88A5C), (1f - ring / 2.5f) * 0.25f); // kahve fincanı izi
                    col.a = alpha;
                    c.Px[y * S + x] = col;
                }
            SaveSprite(c.ToTex(), "UI_Panel_Paper", new Vector4(44, 44, 44, 44));
        }

        // ------------------------------------------------------------------ mühür halkası
        static void StampRing()
        {
            int S = 256; float cx = 128, cy = 128;
            var m = new Mask(S, S);
            m.Ring(cx, cy, 108, 122);
            m.Ring(cx, cy, 92, 96);
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                Star(m, new Vector2(cx + Mathf.Cos(a) * 102f, cy + Mathf.Sin(a) * 102f), 4.5f, a);
            }
            m.Grunge(11, 0.75f);
            SaveSprite(m.ToTex(StampRed), "UI_Stamp_Ring", Vector4.zero);
        }

        static void Star(Mask m, Vector2 c, float r, float rot)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float a = rot + i * Mathf.PI / 5f;
                float rr = i % 2 == 0 ? r : r * 0.45f;
                pts.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr);
            }
            m.Poly(pts);
        }

        // ------------------------------------------------------------------ pirinç butonlar
        static void BrassButtons()
        {
            BrassButton("UI_Button_BrassNormal", 1f, false);
            BrassButton("UI_Button_BrassHover", 1.15f, false);
            BrassButton("UI_Button_BrassPressed", 0.82f, true);
        }

        static void BrassButton(string name, float bright, bool pressed)
        {
            int W = 256, H = 88; float rad = 16f, inset = 3f;
            var c = new Canvas(W, H, new Color(0, 0, 0, 0));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(rad + inset - x, x - (W - 1 - rad - inset)));
                    float dy = Mathf.Max(0, Mathf.Max(rad + inset - y, y - (H - 1 - rad - inset)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - rad;
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a <= 0) continue;
                    float v = y / (float)(H - 1);
                    if (pressed) v = 1f - v;
                    Color col = Color.Lerp(BrassDark, BrassLight, Mathf.SmoothStep(0f, 1f, v * 0.9f + 0.05f));
                    col = Color.Lerp(col, Brass, 0.35f);
                    // fırçalanmış metal çizgileri + patina
                    col *= 0.94f + Mathf.PerlinNoise(x * 0.02f, y * 1.3f) * 0.1f;
                    float pat = Fbm(x * 0.04f, y * 0.04f, 9);
                    if (pat > 0.66f) col = Color.Lerp(col, Hex(0x5E7A5A), (pat - 0.66f) * 1.6f);
                    // pah: dış kenar
                    float bevel = Mathf.Clamp01(-d / 6f);
                    float edgeLight = pressed ? (y < H * 0.5f ? 1.15f : 0.85f) : (y > H * 0.5f ? 1.2f : 0.8f);
                    col *= Mathf.Lerp(edgeLight, 1f, bevel);
                    if (-d < 2f) col *= 0.6f;
                    col *= bright;
                    col.a = a;
                    c.Px[y * W + x] = col;
                }
            // vida başları
            foreach (var p in new[] { new Vector2(14, 14), new Vector2(W - 15, 14), new Vector2(14, H - 15), new Vector2(W - 15, H - 15) })
            {
                for (int y = -6; y <= 6; y++)
                    for (int x = -6; x <= 6; x++)
                    {
                        float d = Mathf.Sqrt(x * x + y * y);
                        if (d > 5.5f) continue;
                        Color s = Color.Lerp(BrassDark, BrassLight, (y + 6) / 12f) * bright;
                        if (Mathf.Abs(x - y) < 1.2f) s *= 0.45f; // yarık
                        c.Blend((int)p.x + x, (int)p.y + y, s, Mathf.Clamp01(5.5f - d));
                    }
            }
            SaveSprite(c.ToTex(), name, new Vector4(30, 30, 30, 30));
        }

        // ------------------------------------------------------------------ tuş kapağı
        static void Keycap()
        {
            int S = 64; float rad = 9f;
            var c = new Canvas(S, S, new Color(0, 0, 0, 0));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float Rd(float ix, float iy, float r, float x0, float y0, float x1, float y1)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(x0 + r - ix, ix - (x1 - r)));
                        float dy = Mathf.Max(0, Mathf.Max(y0 + r - iy, iy - (y1 - r)));
                        return Mathf.Sqrt(dx * dx + dy * dy) - r;
                    }
                    float outer = Rd(x, y, rad, 2, 2, S - 3, S - 3);
                    if (outer > 0.5f) continue;
                    float top = Rd(x, y, rad - 3, 7, 11, S - 8, S - 5);
                    Color col = top < 0 ? Hex(0xEFE6D2) * (0.97f + (y / (float)S) * 0.05f) : Hex(0xB9AD93) * (0.75f + (y / (float)S) * 0.3f);
                    if (top >= 0 && top < 1.2f) col *= 0.85f;
                    col = Color.Lerp(col, Ink, Mathf.Clamp01(outer + 1.5f) * 0.6f);
                    col.a = Mathf.Clamp01(0.5f - outer);
                    c.Px[y * S + x] = col;
                }
            SaveSprite(c.ToTex(), "UI_Frame_Keycap", new Vector4(18, 18, 18, 18));
        }

        // ------------------------------------------------------------------ gösterge
        static void Gauge()
        {
            int S = 256; float cx = 128, cy = 128;
            var c = new Canvas(S, S, new Color(0, 0, 0, 0));
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (d > 124f) continue;
                    Color col;
                    if (d > 106f)
                    {
                        float t = (d - 106f) / 18f;
                        col = Color.Lerp(BrassLight, BrassDark, Mathf.Abs(t - 0.4f) * 1.6f) * (0.85f + 0.3f * ((y - x) / (float)S + 0.5f));
                    }
                    else
                    {
                        col = Paper * (0.94f + Fbm(x * 0.04f, y * 0.04f, 2) * 0.1f);
                        col = Color.Lerp(col, Hex(0x9C7A4A), Mathf.Clamp01((d - 88f) / 18f) * 0.35f);
                    }
                    col.a = Mathf.Clamp01(124.5f - d);
                    c.Px[y * S + x] = col;
                }
            // ölçek: 240°, soldan (210°) sağa (-30°)
            var m = new Mask(S, S);
            for (int i = 0; i <= 40; i++)
            {
                float a = (210f - i * 6f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float len = i % 10 == 0 ? 18f : (i % 5 == 0 ? 12f : 7f);
                m.Line(new Vector2(cx, cy) + dir * (98f - len), new Vector2(cx, cy) + dir * 98f, i % 10 == 0 ? 4f : 2f);
            }
            var red = new Mask(S, S);
            for (float a = 210f; a > 180f; a -= 0.5f)
            {
                float r = a * Mathf.Deg2Rad;
                red.Circle(cx + Mathf.Cos(r) * 80f, cy + Mathf.Sin(r) * 80f, 4f);
            }
            Composite(c, red, StampRed);
            Composite(c, m, Ink);
            // merkez göbeği
            for (int y = -12; y <= 12; y++) for (int x = -12; x <= 12; x++) { float d = Mathf.Sqrt(x * x + y * y); if (d < 11.5f) c.Blend((int)cx + x, (int)cy + y, Color.Lerp(BrassLight, BrassDark, (d / 11.5f)), Mathf.Clamp01(11.5f - d)); }
            SaveSprite(c.ToTex(), "UI_Gauge_Dial", Vector4.zero);
            // ibre (pivot alt kısımda)
            var n = new Canvas(32, 128, new Color(0, 0, 0, 0));
            var nm = new Mask(32, 128);
            nm.Poly(new List<Vector2> { new Vector2(13, 16), new Vector2(19, 16), new Vector2(16.6f, 124), new Vector2(15.4f, 124) });
            nm.Poly(new List<Vector2> { new Vector2(12, 16), new Vector2(20, 16), new Vector2(18, 2), new Vector2(14, 2) });
            Composite(n, nm, Hex(0x8E2420));
            for (int y = -7; y <= 7; y++) for (int x = -7; x <= 7; x++) { float d = Mathf.Sqrt(x * x + y * y); if (d < 6.5f) n.Blend(16 + x, 16 + y, Ink, Mathf.Clamp01(6.5f - d)); }
            SaveSprite(n.ToTex(), "UI_Gauge_Needle", Vector4.zero, new Vector2(0.5f, 16f / 128f));
        }

        static void Composite(Canvas c, Mask m, Color col)
        {
            for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) { float a = m.A[y * m.W + x]; if (a > 0) c.Blend(x, y, col, a); }
        }

        // ------------------------------------------------------------------ cep saati
        static void PocketWatch()
        {
            int S = 256; float cx = 128, cy = 120;
            var c = new Canvas(S, S, new Color(0, 0, 0, 0));
            // kurma kolu (taç)
            var crown = new Mask(S, S);
            crown.Circle(cx, cy + 122f, 10f);
            crown.Line(new Vector2(cx, cy + 104f), new Vector2(cx, cy + 116f), 8f);
            crown.Ring(cx, cy + 134f, 6f, 10f);
            Composite(c, crown, BrassDark);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (d > 112f) continue;
                    Color col;
                    if (d > 96f) col = Color.Lerp(BrassLight, BrassDark, Mathf.Abs((d - 96f) / 16f - 0.35f) * 1.5f) * (0.9f + 0.2f * ((y - x) / (float)S + 0.5f));
                    else
                    {
                        col = Hex(0xF2EAD6) * (0.95f + Fbm(x * 0.05f, y * 0.05f, 4) * 0.07f);
                        col = Color.Lerp(col, Hex(0xB89868), Mathf.Clamp01((d - 82f) / 14f) * 0.25f);
                    }
                    col.a = Mathf.Clamp01(112.5f - d);
                    c.Blend(x, y, col, col.a);
                }
            var m = new Mask(S, S);
            m.Ring(cx, cy, 86f, 87.5f);
            m.Ring(cx, cy, 24f, 25f);
            for (int i = 0; i < 60; i++)
            {
                float a = (90f - i * 6f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                bool hour = i % 5 == 0, big = i % 15 == 0;
                float len = big ? 16f : (hour ? 11f : 4f);
                m.Line(new Vector2(cx, cy) + dir * (85f - len), new Vector2(cx, cy) + dir * 85f, big ? 5f : (hour ? 3f : 1.5f));
            }
            // gece bölümü (22:00-06:00) hafif lacivert yay
            var night = new Mask(S, S);
            for (float h = 22f; h <= 30f; h += 0.05f)
            {
                float a = (90f - (h % 12f) * 30f) * Mathf.Deg2Rad;
                night.Circle(cx + Mathf.Cos(a) * 60f, cy + Mathf.Sin(a) * 60f, 3f);
            }
            Composite(c, night, new Color(0.15f, 0.19f, 0.31f, 0.55f));
            Composite(c, m, Ink);
            SaveSprite(c.ToTex(), "UI_Gauge_PocketWatch", Vector4.zero, new Vector2(0.5f, cy / S));
            // akrep ve yelkovan
            foreach (var (name, len, w) in new[] { ("UI_Gauge_WatchHandHour", 56f, 6f), ("UI_Gauge_WatchHandMinute", 80f, 4f) })
            {
                var hc = new Canvas(24, 112, new Color(0, 0, 0, 0));
                var hm = new Mask(24, 112);
                hm.Line(new Vector2(12, 12), new Vector2(12, 12 + len), w);
                hm.Circle(12, 12 + len * 0.72f, w * 1.1f);
                hm.Circle(12, 12 + len * 0.72f, w * 0.5f, true);
                hm.Circle(12, 12, 5f);
                Composite(hc, hm, Ink);
                SaveSprite(hc.ToTex(), name, Vector4.zero, new Vector2(0.5f, 12f / 112f));
            }
        }

        // ------------------------------------------------------------------ amblem
        static readonly Dictionary<char, Vector2[][]> Glyphs = new Dictionary<char, Vector2[][]>
        {
            { 'F', new[] { L(0,0, 0,1), L(0,1, 0.6f,1), L(0,0.55f, 0.45f,0.55f) } },
            { 'E', new[] { L(0,0, 0,1), L(0,1, 0.6f,1), L(0,0.53f, 0.45f,0.53f), L(0,0, 0.6f,0) } },
            { 'N', new[] { L(0,0, 0,1, 0.6f,0, 0.6f,1) } },
            { 'R', new[] { L(0,0, 0,1, 0.42f,1, 0.6f,0.88f, 0.6f,0.66f, 0.42f,0.53f, 0,0.53f), L(0.3f,0.53f, 0.62f,0) } },
            { 'B', new[] { L(0,0, 0,1, 0.42f,1, 0.57f,0.88f, 0.57f,0.66f, 0.42f,0.54f, 0,0.54f), L(0.42f,0.54f, 0.62f,0.42f, 0.62f,0.13f, 0.47f,0, 0,0) } },
            { 'K', new[] { L(0,0, 0,1), L(0.6f,1, 0,0.42f), L(0.2f,0.6f, 0.62f,0) } },
            { 'Ç', new[] { L(0.62f,0.82f, 0.45f,1, 0.17f,1, 0,0.8f, 0,0.2f, 0.17f,0, 0.45f,0, 0.62f,0.18f), L(0.32f,0, 0.32f,-0.12f, 0.2f,-0.22f) } },
            { 'İ', new[] { L(0.3f,0, 0.3f,1), L(0.1f,0, 0.5f,0), L(0.1f,1, 0.5f,1), L(0.3f,1.18f, 0.3f,1.24f) } },
            { 'L', new[] { L(0,1, 0,0, 0.58f,0) } },
            { 'P', new[] { L(0,0, 0,1, 0.44f,1, 0.6f,0.87f, 0.6f,0.65f, 0.44f,0.52f, 0,0.52f) } },
            { 'I', new[] { L(0.31f,0, 0.31f,1), L(0.11f,0, 0.51f,0), L(0.11f,1, 0.51f,1) } },
            { 'T', new[] { L(0,1, 0.62f,1), L(0.31f,1, 0.31f,0) } },
            { '!', new[] { L(0.31f,1, 0.31f,0.32f), L(0.31f,0.07f, 0.31f,0.0f) } },
            { 'A', new[] { L(0,0, 0.31f,1, 0.62f,0), L(0.12f,0.38f, 0.5f,0.38f) } },
            { 'C', new[] { L(0.62f,0.82f, 0.45f,1, 0.17f,1, 0,0.8f, 0,0.2f, 0.17f,0, 0.45f,0, 0.62f,0.18f) } },
            { 'O', new[] { L(0.17f,0, 0.45f,0, 0.62f,0.2f, 0.62f,0.8f, 0.45f,1, 0.17f,1, 0,0.8f, 0,0.2f, 0.17f,0) } },
            { 'S', new[] { L(0.6f,0.84f, 0.44f,1, 0.16f,1, 0.02f,0.86f, 0.02f,0.66f, 0.16f,0.54f, 0.46f,0.46f, 0.6f,0.34f, 0.6f,0.14f, 0.46f,0, 0.16f,0, 0,0.16f) } },
        };
        static Vector2[] L(params float[] v) { var r = new Vector2[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new Vector2(v[i * 2], v[i * 2 + 1]); return r; }

        static void ArcText(Mask m, string text, Vector2 c, float radius, float size, float centerDeg, float spacingDeg, float stroke)
        {
            float start = centerDeg + (text.Length - 1) * spacingDeg * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (!Glyphs.TryGetValue(ch, out var strokes)) continue;
                float th = (start - i * spacingDeg) * Mathf.Deg2Rad;
                Vector2 up = new Vector2(Mathf.Cos(th), Mathf.Sin(th));
                Vector2 tan = new Vector2(Mathf.Sin(th), -Mathf.Cos(th));
                foreach (var s in strokes)
                    for (int k = 0; k < s.Length - 1; k++)
                    {
                        Vector2 P(Vector2 g) => c + up * (radius + (g.y - 0.5f) * size) + tan * (g.x - 0.31f) * size;
                        m.Line(P(s[k]), P(s[k + 1]), stroke);
                    }
            }
        }

        static void Emblem()
        {
            int S = 512; Vector2 C = new Vector2(256, 256);
            var m = new Mask(S, S);
            m.Ring(C.x, C.y, 236, 250);
            m.Ring(C.x, C.y, 188, 194);
            ArcText(m, "BEACON KEEPERS", C, 214f, 23f, 90f, 11.6f, 4.6f); // ad: Beacon Keepers (2026-11-26, dilden bağımsız)
            for (int i = 0; i < 5; i++) Star(m, C + new Vector2(Mathf.Cos((235f + i * 17.5f) * Mathf.Deg2Rad), Mathf.Sin((235f + i * 17.5f) * Mathf.Deg2Rad)) * 214f, 8f, 0.3f + i);
            // çapraz İngiliz anahtarları
            foreach (var s in new[] { 1, -1 })
            {
                Vector2 a = C + new Vector2(-122f * s, -118f), b = C + new Vector2(118f * s, 112f);
                m.Line(a, b, 18f);
                Vector2 dir = (b - a).normalized;
                foreach (var (end, d) in new[] { (a, -dir), (b, dir) })
                {
                    m.Circle(end.x, end.y, 26f);
                    var hole = end + d * 12f;
                    m.Circle(hole.x, hole.y, 14f, true);
                    m.Line(end + d * 10f, end + d * 27f, 16f, true);
                }
            }
            // fener silüeti: önce etrafını sil
            var towerOuter = new List<Vector2> { C + new Vector2(-52, -132), C + new Vector2(52, -132), C + new Vector2(36, 62), C + new Vector2(-36, 62) };
            m.Poly(new List<Vector2> { C + new Vector2(-64, -140), C + new Vector2(64, -140), C + new Vector2(50, 135), C + new Vector2(-50, 135) }, true);
            m.Poly(towerOuter);
            for (int i = 0; i < 4; i++) // çizgiler (boş bantlar)
            {
                float y0 = -100 + i * 44, y1 = y0 + 16;
                float w0 = Mathf.Lerp(52, 36, (y0 + 132) / 194f) - 7, w1 = Mathf.Lerp(52, 36, (y1 + 132) / 194f) - 7;
                m.Poly(new List<Vector2> { C + new Vector2(-w0, y0), C + new Vector2(w0, y0), C + new Vector2(w1, y1), C + new Vector2(-w1, y1) }, true);
            }
            m.Poly(new List<Vector2> { C + new Vector2(-12, -132), C + new Vector2(12, -132), C + new Vector2(12, -100), C + new Vector2(-12, -100) }, true); // kapı
            m.Poly(new List<Vector2> { C + new Vector2(-56, 62), C + new Vector2(56, 62), C + new Vector2(56, 72), C + new Vector2(-56, 72) }); // balkon
            for (int i = -2; i <= 2; i++) m.Line(C + new Vector2(i * 24, 72), C + new Vector2(i * 24, 84), 4f);
            m.Line(C + new Vector2(-56, 84), C + new Vector2(56, 84), 4f);
            m.Poly(new List<Vector2> { C + new Vector2(-30, 72), C + new Vector2(30, 72), C + new Vector2(30, 112), C + new Vector2(-30, 112) }); // lamba odası
            m.Circle(C.x, C.y + 92, 11f, true); // ışık
            m.Circle(C.x, C.y + 92, 6f);
            m.Poly(new List<Vector2> { C + new Vector2(-36, 112), C + new Vector2(36, 112), C + new Vector2(0, 140) }); // kubbe
            m.Line(C + new Vector2(0, 138), C + new Vector2(0, 160), 4f);
            // ışın hatları
            foreach (var s in new[] { 1, -1 })
                for (int k = -1; k <= 1; k++)
                    m.Line(C + new Vector2(s * 44, 92 + k * 6), C + new Vector2(s * 176, 92 + k * 26), 4f);
            // dalgalar (alt)
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 9; i++)
                {
                    float x = -150 + i * 36 + row * 18, y = -160 - row * 18;
                    for (float t = 0; t < 1f; t += 0.08f)
                        m.Line(C + new Vector2(x + t * 36, y + Mathf.Sin(t * Mathf.PI * 2f) * 5f), C + new Vector2(x + (t + 0.08f) * 36, y + Mathf.Sin((t + 0.08f) * Mathf.PI * 2f) * 5f), 4f);
                }
            // dış halkanın dışında kalanları temizle
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float d = (new Vector2(x, y) - C).magnitude; if (d > 252) m.A[y * S + x] = 0f; else if (d > 202 && d < 236) { } }
            m.Grunge(23, 0.55f);
            SaveSprite(m.ToTex(StampRed), "UI_Icon_Emblem", Vector4.zero);
            // koyu mürekkep versiyonu (açık zemin üzerinde başlık için)
            var m2 = new Mask(S, S);
            System.Array.Copy(m.A, m2.A, m.A.Length);
            SaveSprite(m2.ToTex(Hex(0x26304F)), "UI_Icon_EmblemNavy", Vector4.zero);
        }
    }
}
