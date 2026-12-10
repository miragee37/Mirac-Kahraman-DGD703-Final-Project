// Ada arazisinin analitik yükseklik fonksiyonu (editördeki mesh üreticisi ve oyun kodu aynı formülü kullanır).
// Height(x,z) = yumuşak analitik yükseklik, MeshHeight(x,z) = üretilen üçgen mesh ile birebir aynı yükseklik.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Visual
{
    public static class IslandShape
    {
        public const float SeaLevel = 0f;
        public const float GridMin = -130f;
        public const float Cell = 2f;
        public const int GridCells = 130;              // 130 * 2 m = 260 m
        public const float PlateauHeight = 12f;
        public const float PathHalfWidth = 1.7f;
        public const float PathFalloff = 3.5f;

        /// <summary>Patika düğümü: x,z konum; h = NaN ise yükseklik araziden otomatik alınır.</summary>
        public struct PathNode
        {
            public float x, z, h;
            public PathNode(float x, float z, float h = float.NaN) { this.x = x; this.z = z; this.h = h; }
        }

        static readonly PathNode[][] PathDefs =
        {
            // 0: Ana patika: kulübe verandası -> orman -> rampa -> deniz feneri
            new[]
            {
                new PathNode(0f, -76.5f), new PathNode(5f, -78f), new PathNode(9.5f, -73f), new PathNode(10.5f, -61f),
                new PathNode(7f, -47f), new PathNode(2f, -32f), new PathNode(0f, -18f), new PathNode(6f, -4f),
                new PathNode(14f, 10f), new PathNode(21f, 21f), new PathNode(26f, 30f), new PathNode(24.5f, 39f, 7.4f),
                new PathNode(18.5f, 46.5f, 10.4f), new PathNode(11.5f, 52.5f, 12f), new PathNode(5f, 58.5f, 12f), new PathNode(0f, 63.5f, 12f),
            },
            // 1: Doğu: kavşak -> ambar
            new[] { new PathNode(0f, -18f), new PathNode(16f, -14f), new PathNode(32f, -8f), new PathNode(45f, -2f), new PathNode(54f, 3f) },
            // 2: Batı: kavşak -> enkaz kumsalı
            new[] { new PathNode(0f, -18f), new PathNode(-14f, -16f), new PathNode(-30f, -12f), new PathNode(-46f, -8f), new PathNode(-60f, -6f), new PathNode(-68f, -5f) },
            // 3: Mezarlık
            new[] { new PathNode(6f, -4f), new PathNode(-6f, 8f), new PathNode(-18f, 20f), new PathNode(-27f, 28f) },
            // 4: İskeleye
            new[] { new PathNode(0f, -76.5f), new PathNode(0f, -81f) },
        };

        struct Seg { public Vector2 a, b; public float ha, hb; }
        static List<Seg> _segs;
        static readonly object _lock = new object();

        public static int PathCount => PathDefs.Length;

        /// <summary>Patika düğümleri (dünya XZ, yükseklik dahil Vector3).</summary>
        public static Vector3[] GetPath(int index)
        {
            EnsurePaths();
            var defs = PathDefs[index];
            var r = new Vector3[defs.Length];
            for (int i = 0; i < defs.Length; i++)
                r[i] = new Vector3(defs[i].x, Height(defs[i].x, defs[i].z), defs[i].z);
            return r;
        }

        static void EnsurePaths()
        {
            if (_segs != null) return;
            lock (_lock)
            {
                if (_segs != null) return;
                var list = new List<Seg>();
                foreach (var path in PathDefs)
                {
                    var hs = new float[path.Length];
                    for (int i = 0; i < path.Length; i++)
                        hs[i] = float.IsNaN(path[i].h) ? HeightNoPath(path[i].x, path[i].z) : path[i].h;
                    for (int i = 0; i < path.Length - 1; i++)
                        list.Add(new Seg { a = new Vector2(path[i].x, path[i].z), b = new Vector2(path[i + 1].x, path[i + 1].z), ha = hs[i], hb = hs[i + 1] });
                }
                _segs = list;
            }
        }

        static float Gauss(float x, float w) => Mathf.Exp(-(x * x) / (w * w));
        static float AngDiff(float a, float b) { float d = Mathf.Repeat(a - b + Mathf.PI, Mathf.PI * 2f) - Mathf.PI; return d; }
        static float Smooth(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
        static float Noise(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);

        /// <summary>Kıyı yarıçapı (açıya göre).</summary>
        public static float CoastRadius(float ang)
        {
            float r = 96f + 4f * Mathf.Sin(3f * ang + 1.3f) + 2.5f * Mathf.Sin(5f * ang + 0.4f) + 1.4f * Mathf.Sin(9f * ang + 2.1f) + 3f * Mathf.Sin(2f * ang + 0.7f);
            float south = -Mathf.PI * 0.5f;
            r -= 12f * Gauss(AngDiff(ang, south), 0.28f);                  // güney koy
            r += 6f * Gauss(AngDiff(ang, south - 0.58f), 0.17f);           // koy burunları
            r += 6f * Gauss(AngDiff(ang, south + 0.58f), 0.17f);
            r += 3f * Gauss(AngDiff(ang, Mathf.PI), 0.35f);                // batı kumsalı çıkıntısı
            return r;
        }

        /// <summary>Kıyıya işaretli uzaklık (metre). Pozitif = kara içi.</summary>
        public static float CoastDistance(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float ang = Mathf.Atan2(z, x);
            return CoastRadius(ang) - r + (Noise(x, z, 0.035f, 31.7f, 12.3f) - 0.5f) * 15f + (Noise(x, z, 0.018f, 2.2f, 41.3f) - 0.5f) * 12f + (Noise(x, z, 0.11f, 3.3f, 8.8f) - 0.5f) * 2.5f;
        }

        /// <summary>Kuzey kayalık düzlüğü maskesi (0..1).</summary>
        public static float PlateauMask(float x, float z)
        {
            float ex = x / 40f, ez = (z - 74f) / 30f;
            float e = Mathf.Sqrt(ex * ex + ez * ez) + (Noise(x, z, 0.08f, 5.5f, 1.2f) - 0.5f) * 0.22f;
            return 1f - Smooth(0.84f, 1.0f, e);
        }

        static float BaseHeight(float x, float z)
        {
            float d = CoastDistance(x, z);
            float ang = Mathf.Atan2(z, x);
            float west = Gauss(AngDiff(ang, Mathf.PI), 0.45f);
            float h;
            if (d < 0f)
            {
                float slope = Mathf.Lerp(0.22f, 0.12f, west);
                h = -12f * (1f - Mathf.Exp(d * slope / 12f));
            }
            else
            {
                float beachSlope = Mathf.Lerp(0.13f, 0.065f, west);
                float beach = d * beachSlope;
                float hills = Noise(x, z, 0.022f, 3.1f, 7.7f) * 3.4f + Noise(x, z, 0.06f, 1.7f, 9.1f) * 0.9f;
                float inland = 1.6f + (d - 12f) * 0.03f + hills * Smooth(10f, 32f, d);
                h = Mathf.Lerp(beach, Mathf.Max(beach * 0.6f, inland), Smooth(6f, 22f, d));
            }
            // rampa omzu (düzlüğün güneydoğusu)
            float sx = x - 25f, sz = z - 37f;
            h += 4.5f * Mathf.Exp(-(sx * sx + sz * sz) / (13f * 13f)) * Smooth(0f, 8f, d);

            // kuzey düzlüğü
            float pm = PlateauMask(x, z) * Smooth(0f, 7f, d);
            if (pm > 0f)
            {
                float ph = PlateauHeight + (Noise(x, z, 0.05f, 9.3f, 2.2f) - 0.4f) * 1.6f;
                h = Mathf.Lerp(h, ph, pm);
            }
            return h;
        }

        static float RectPad(float x, float z, float cx, float cz, float hx, float hz, float blend)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x - cx) - hx);
            float dz = Mathf.Max(0f, Mathf.Abs(z - cz) - hz);
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            return 1f - Smooth(0f, blend, dist);
        }

        static float CirclePad(float x, float z, float cx, float cz, float r, float blend)
        {
            float dist = Mathf.Max(0f, Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) - r);
            return 1f - Smooth(0f, blend, dist);
        }

        public const float CabinPadHeight = 1.5f;
        public const float BarnPadHeight = 3.0f;

        static float HeightNoPath(float x, float z)
        {
            float h = BaseHeight(x, z);
            h = Mathf.Lerp(h, CabinPadHeight, RectPad(x, z, 0f, -70f, 7.5f, 6.5f, 6f));
            h = Mathf.Lerp(h, PlateauHeight, CirclePad(x, z, 0f, 70f, 12f, 5f));
            h = Mathf.Lerp(h, BarnPadHeight, RectPad(x, z, 62f, 4f, 8f, 7f, 7f));
            return h;
        }

        /// <summary>En yakın patikaya uzaklık ve o noktadaki patika yüksekliği.</summary>
        public static float PathDistance(float x, float z, out float pathHeight)
        {
            EnsurePaths();
            float best = float.MaxValue; pathHeight = 0f;
            var p = new Vector2(x, z);
            for (int i = 0; i < _segs.Count; i++)
            {
                var s = _segs[i];
                Vector2 ab = s.b - s.a;
                float t = Mathf.Clamp01(Vector2.Dot(p - s.a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                float dd = (s.a + ab * t - p).sqrMagnitude;
                if (dd < best) { best = dd; pathHeight = Mathf.Lerp(s.ha, s.hb, t); }
            }
            return Mathf.Sqrt(best);
        }

        public static float PathDistance(float x, float z) => PathDistance(x, z, out _);

        /// <summary>Patika yüzeyi maskesi (1 = patikanın ortası).</summary>
        public static float PathMask(float x, float z)
        {
            float d = PathDistance(x, z);
            return 1f - Smooth(PathHalfWidth * 0.6f, PathHalfWidth + 0.5f, d);
        }

        /// <summary>Analitik (yumuşak) arazi yüksekliği.</summary>
        public static float Height(float x, float z)
        {
            float h = HeightNoPath(x, z);
            float d = PathDistance(x, z, out float ph);
            float w = 1f - Smooth(PathHalfWidth, PathHalfWidth + PathFalloff, d);
            if (w > 0f) h = Mathf.Lerp(h, ph, w);
            return h;
        }

        static float GridHeight(int i, int j) => Height(GridMin + i * Cell, GridMin + j * Cell);

        /// <summary>Üretilen arazi mesh'iyle birebir aynı yükseklik (üçgen interpolasyonu). Nesne yerleştirmek için kullanın.</summary>
        public static float MeshHeight(float x, float z)
        {
            float fx = (x - GridMin) / Cell, fz = (z - GridMin) / Cell;
            int i = Mathf.Clamp(Mathf.FloorToInt(fx), 0, GridCells - 1);
            int j = Mathf.Clamp(Mathf.FloorToInt(fz), 0, GridCells - 1);
            float u = Mathf.Clamp01(fx - i), v = Mathf.Clamp01(fz - j);
            float a = GridHeight(i, j), b = GridHeight(i + 1, j), c = GridHeight(i, j + 1), d = GridHeight(i + 1, j + 1);
            if (((i + j) & 1) == 0)
            {
                // köşegen a-d
                if (v >= u) return a + (d - c) * u + (c - a) * v;   // üçgen a,c,d
                return a + (b - a) * u + (d - b) * v;              // üçgen a,d,b
            }
            else
            {
                // köşegen b-c
                if (u + v <= 1f) return a + (b - a) * u + (c - a) * v; // üçgen a,c,b
                return d + (c - d) * (1f - u) + (b - d) * (1f - v);    // üçgen b,c,d
            }
        }

        /// <summary>Arazi normali (yaklaşık, analitik yükseklikten).</summary>
        public static Vector3 Normal(float x, float z, float e = 0.75f)
        {
            float hl = Height(x - e, z), hr = Height(x + e, z), hd = Height(x, z - e), hu = Height(x, z + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        /// <summary>Nokta kara üzerinde ve deniz seviyesinin üstünde mi?</summary>
        public static bool IsLand(float x, float z, float minHeight = 0.5f) => Height(x, z) > minHeight;
    }
}
