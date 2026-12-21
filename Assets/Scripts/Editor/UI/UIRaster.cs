// Arayüz dokuları için küçük raster araç seti: RGBA tuval, alfa maskesi, el çizimi mürekkep fırçası, gürültü, bulanıklık, sprite kaydı.
// Sadece editörde kullanılır (UIGen). Hiçbir dış kütüphane yok.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.UIBuild
{
    public static class UIRaster
    {
        public static Color Hex(int h, float a = 1f) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f, a);

        public static float Fbm(float x, float y, int seed, int oct = 5)
        {
            float s = 0, a = 0.5f, f = 1f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f + seed * 13.17f + 7.1f, y * f + seed * 7.31f + 3.3f); f *= 2.03f; a *= 0.5f; }
            return s;
        }

        /// <summary>0..1 hash.</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        // ------------------------------------------------------------------ tuval
        public class Canvas
        {
            public readonly int W, H;
            public readonly Color[] Px;
            public Canvas(int w, int h) : this(w, h, new Color(0, 0, 0, 0)) { }
            public Canvas(int w, int h, Color fill) { W = w; H = h; Px = new Color[w * h]; for (int i = 0; i < Px.Length; i++) Px[i] = fill; }
            public Color Get(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? new Color(0, 0, 0, 0) : Px[y * W + x];
            public void Set(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
            /// <summary>"Over" karışımı (düz alfa).</summary>
            public void Blend(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                a = Mathf.Clamp01(a * c.a);
                int i = y * W + x;
                var d = Px[i];
                float outA = a + d.a * (1f - a);
                if (outA < 1e-5f) { Px[i] = new Color(0, 0, 0, 0); return; }
                Px[i] = new Color((c.r * a + d.r * d.a * (1 - a)) / outA, (c.g * a + d.g * d.a * (1 - a)) / outA, (c.b * a + d.b * d.a * (1 - a)) / outA, outA);
            }
            /// <summary>Rengi çarpar (mürekkep / kir) ama alfayı korur.</summary>
            public void Multiply(int x, int y, Color c, float a)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
                int i = y * W + x; var d = Px[i];
                Px[i] = new Color(Mathf.Lerp(d.r, d.r * c.r, a), Mathf.Lerp(d.g, d.g * c.g, a), Mathf.Lerp(d.b, d.b * c.b, a), d.a);
            }
            public void Composite(Mask m, Color c, float strength = 1f)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float a = m.A[y * m.W + x]; if (a > 0) Blend(x, y, c, a * strength); }
            }
            /// <summary>Maskeyi kâğıda "basılmış mürekkep" olarak uygular: rengi çarparak koyulaştırır.</summary>
            public void InkInto(Mask m, Color c, float strength = 1f)
            {
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float a = m.A[y * m.W + x]; if (a > 0) Blend(x, y, c, a * strength); }
            }
            public Texture2D ToTex()
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.SetPixels(Px); t.Apply();
                return t;
            }
        }

        // ------------------------------------------------------------------ maske
        public class Mask
        {
            public readonly int W, H; public readonly float[] A;
            public Mask(int w, int h) { W = w; H = h; A = new float[w * h]; }
            public float Get(int x, int y) => (x < 0 || y < 0 || x >= W || y >= H) ? 0f : A[y * W + x];
            public void Put(int x, int y, float v, bool erase = false)
            {
                if (x < 0 || y < 0 || x >= W || y >= H || v <= 0f) return;
                int i = y * W + x;
                A[i] = erase ? Mathf.Min(A[i], 1f - v) : Mathf.Max(A[i], v);
            }
            public void Add(int x, int y, float v)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                int i = y * W + x; A[i] = Mathf.Clamp01(A[i] + v);
            }
            public void Circle(float cx, float cy, float r, float strength = 1f, bool erase = false)
            {
                for (int y = (int)(cy - r - 2); y <= cy + r + 2; y++)
                    for (int x = (int)(cx - r - 2); x <= cx + r + 2; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Put(x, y, Mathf.Clamp01(r - d + 0.5f) * strength, erase);
                    }
            }
            public void Ring(float cx, float cy, float r0, float r1, bool erase = false)
            {
                for (int y = (int)(cy - r1 - 2); y <= cy + r1 + 2; y++)
                    for (int x = (int)(cx - r1 - 2); x <= cx + r1 + 2; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Put(x, y, Mathf.Clamp01(Mathf.Min(d - r0, r1 - d) + 0.5f), erase);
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
                        Put(x, y, Mathf.Clamp01(r - d + 0.5f), erase);
                    }
            }
            public void RoundRect(float x0, float y0, float x1, float y1, float rad, float strength = 1f, bool erase = false)
            {
                for (int y = (int)y0 - 2; y <= y1 + 2; y++)
                    for (int x = (int)x0 - 2; x <= x1 + 2; x++)
                    {
                        float d = RoundRectDist(x + 0.5f, y + 0.5f, x0, y0, x1, y1, rad);
                        Put(x, y, Mathf.Clamp01(0.5f - d) * strength, erase);
                    }
            }
            public void Poly(IList<Vector2> pts, bool erase = false)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var p in pts) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
                for (int y = (int)minY - 1; y <= maxY + 1; y++)
                    for (int x = (int)minX - 1; x <= maxX + 1; x++)
                    {
                        float cov = 0f;
                        for (int s = 0; s < 4; s++)
                        {
                            Vector2 p = new Vector2(x + 0.25f + (s % 2) * 0.5f, y + 0.25f + (s / 2) * 0.5f);
                            if (Inside(pts, p)) cov += 0.25f;
                        }
                        if (cov > 0f) Put(x, y, cov, erase);
                    }
            }
            static bool Inside(IList<Vector2> poly, Vector2 p)
            {
                bool c = false;
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                    if (((poly[i].y > p.y) != (poly[j].y > p.y)) && (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)) c = !c;
                return c;
            }
            /// <summary>Lastik damga pürüzü.</summary>
            public void Grunge(int seed, float amount, float scale = 0.045f)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float n = Mathf.PerlinNoise(x * scale + seed, y * scale + seed * 0.3f);
                        float n2 = Mathf.PerlinNoise(x * scale * 4.6f + seed * 1.7f, y * scale * 4.6f);
                        float m = Mathf.Lerp(1f, Mathf.Clamp01(0.5f + n * 0.7f), amount);
                        if (n2 > 0.70f) m *= Mathf.Lerp(1f, 0.2f, amount);
                        A[y * W + x] *= m;
                    }
            }
            /// <summary>Kuru fırça / kâğıt dokusu yüzünden mürekkep yoğunluğu dalgalanması.</summary>
            public void InkTexture(int seed, float amount)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x; if (A[i] <= 0f) continue;
                        float n = Mathf.PerlinNoise(x * 0.35f + seed, y * 0.35f + seed * 2.1f);
                        float f = Mathf.PerlinNoise(x * 0.9f + seed * 0.7f, y * 0.12f);
                        A[i] *= Mathf.Lerp(1f, 0.72f + n * 0.4f - f * 0.12f, amount);
                    }
            }
            public void Blur(int radius)
            {
                if (radius <= 0) return;
                var tmp = new float[A.Length];
                for (int y = 0; y < H; y++)
                {
                    float acc = 0; int cnt = 0;
                    for (int x = -radius; x < W + radius; x++)
                    {
                        int xa = x + radius, xr = x - radius - 1;
                        if (xa >= 0 && xa < W) { acc += A[y * W + xa]; cnt++; }
                        if (xr >= 0 && xr < W) { acc -= A[y * W + xr]; cnt--; }
                        if (x >= 0 && x < W) tmp[y * W + x] = cnt > 0 ? acc / (radius * 2 + 1) : 0f;
                    }
                }
                for (int x = 0; x < W; x++)
                {
                    float acc = 0;
                    for (int y = -radius; y < H + radius; y++)
                    {
                        int ya = y + radius, yr = y - radius - 1;
                        if (ya >= 0 && ya < H) acc += tmp[ya * W + x];
                        if (yr >= 0 && yr < H) acc -= tmp[yr * W + x];
                        if (y >= 0 && y < H) A[y * W + x] = acc / (radius * 2 + 1);
                    }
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

        public static float RoundRectDist(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float dx = Mathf.Max(0, Mathf.Max(x0 + r - px, px - (x1 - r)));
            float dy = Mathf.Max(0, Mathf.Max(y0 + r - py, py - (y1 - r)));
            float inside = Mathf.Min(0f, Mathf.Max(Mathf.Max(x0 + r - px, px - (x1 - r)), Mathf.Max(y0 + r - py, py - (y1 - r))));
            return Mathf.Sqrt(dx * dx + dy * dy) - r + inside;
        }

        // ------------------------------------------------------------------ el çizimi fırça
        /// <summary>Catmull-Rom ile yumuşatılmış, kalınlığı değişen, titrek mürekkep çizgisi.</summary>
        public static void Stroke(Mask m, IList<Vector2> ctrl, float w0, float w1, int seed, float wobble = 0.6f, float pressureNoise = 0.25f, float taper = 0.18f)
        {
            var pts = Smooth(ctrl, 10);
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += (pts[i] - pts[i - 1]).magnitude;
            if (total < 0.01f) return;
            float acc = 0f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i], b = pts[i + 1];
                float seg = (b - a).magnitude;
                int steps = Mathf.Max(1, Mathf.CeilToInt(seg / 0.6f));
                Vector2 n = seg > 0.001f ? new Vector2(-(b - a).y, (b - a).x) / seg : Vector2.up;
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    Vector2 p = Vector2.Lerp(a, b, t);
                    float u = (acc + seg * t) / total;
                    float w = Mathf.Lerp(w0, w1, u);
                    // uçlarda incelme
                    float tp = Mathf.Min(Mathf.Clamp01(u / taper), Mathf.Clamp01((1f - u) / taper));
                    w *= Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0f, 1f, tp));
                    w *= 1f + (Mathf.PerlinNoise(u * 9f + seed, seed * 0.37f) - 0.5f) * 2f * pressureNoise;
                    p += n * (Mathf.PerlinNoise(u * 14f + seed * 3.1f, 1.7f) - 0.5f) * 2f * wobble;
                    m.Circle(p.x, p.y, Mathf.Max(0.35f, w * 0.5f));
                }
                acc += seg;
            }
        }

        public static List<Vector2> Smooth(IList<Vector2> c, int sub)
        {
            var r = new List<Vector2>();
            if (c.Count < 3) { r.AddRange(c); return r; }
            for (int i = 0; i < c.Count - 1; i++)
            {
                Vector2 p0 = c[Mathf.Max(0, i - 1)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(c.Count - 1, i + 2)];
                for (int s = 0; s < sub; s++)
                {
                    float t = s / (float)sub, t2 = t * t, t3 = t2 * t;
                    r.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            r.Add(c[c.Count - 1]);
            return r;
        }

        public static List<Vector2> P(params float[] v) { var r = new List<Vector2>(); for (int i = 0; i + 1 < v.Length; i += 2) r.Add(new Vector2(v[i], v[i + 1])); return r; }

        // ------------------------------------------------------------------ kayıt
        public static readonly Dictionary<string, Sprite> Saved = new Dictionary<string, Sprite>();

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Smallest power of two (32..2048) that holds the image's largest side: small icons don't need a 2048 max size.</summary>
        public static int FitMaxSize(int width, int height)
        {
            int largest = Mathf.Max(width, height), size = 32;
            while (size < largest && size < 2048) size *= 2;
            return size;
        }

        public static Sprite Save(Texture2D tex, string folder, string name, Vector4 border, Vector2? pivot = null, bool repeat = false, bool mips = false)
        {
            EnsureFolder(folder);
            string path = folder + "/" + name + ".png";
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            int maxSize = FitMaxSize(tex.width, tex.height);
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.maxTextureSize = maxSize;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = mips;
            imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = border;
            if (pivot.HasValue) { settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = pivot.Value; }
            else settings.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Saved[name] = sprite;
            return sprite;
        }
    }
}
