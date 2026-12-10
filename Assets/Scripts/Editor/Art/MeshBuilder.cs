// Düz gölgeli (flat shaded) low-poly mesh kurucu: kutu, pahlı kutu, silindir/koni, torna (lathe), icosphere + gürültü,
// ekstrüzyon, tahta, torus; matris yığını, yüz başına vertex rengi, alt-mesh (malzeme slotu) desteği.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public class MeshBuilder
    {
        readonly List<Vector3> _v = new List<Vector3>(4096);
        readonly List<Vector3> _n = new List<Vector3>(4096);
        readonly List<Color32> _c = new List<Color32>(4096);
        readonly List<Vector2> _uv = new List<Vector2>(4096);
        readonly List<string> _slotNames = new List<string>();
        readonly List<List<int>> _slotTris = new List<List<int>>();
        int _slot;
        Matrix4x4 _m = Matrix4x4.identity;
        bool _flip;
        readonly Stack<Matrix4x4> _stack = new Stack<Matrix4x4>();
        readonly System.Random _rng;

        /// <summary>Şu an eklenen yüzlerin rengi (sRGB).</summary>
        public Color Color = Color.white;
        /// <summary>Yüz başına parlaklık sapması (0.04 = %4).</summary>
        public float Jitter = 0.035f;
        /// <summary>Yüz başına UV (opsiyonel). Ayarlanırsa mesh'e UV0 yazılır.</summary>
        public Vector2 CurrentUV = Vector2.zero;
        public bool WriteUV;

        public MeshBuilder(int seed = 1)
        {
            _rng = new System.Random(seed);
            SetSlot("Main");
        }

        public int VertexCount => _v.Count;
        public IReadOnlyList<string> Slots => _slotNames;
        public System.Random Rng => _rng;
        public float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        public int RandInt(int a, int bExclusive) => _rng.Next(a, bExclusive);

        // ------------------------------------------------------------------ slotlar & renk
        public MeshBuilder SetSlot(string name)
        {
            int i = _slotNames.IndexOf(name);
            if (i < 0) { _slotNames.Add(name); _slotTris.Add(new List<int>()); i = _slotNames.Count - 1; }
            _slot = i;
            return this;
        }

        public MeshBuilder C(Color c) { Color = c; return this; }

        Color32 FaceColor()
        {
            float j = Jitter > 0f ? 1f + ((float)_rng.NextDouble() * 2f - 1f) * Jitter : 1f;
            var c = Color;
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * j * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * j * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * j * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
        }

        // ------------------------------------------------------------------ matris yığını
        public Matrix4x4 Matrix { get => _m; set { _m = value; _flip = _m.determinant < 0f; } }
        public void Push() => _stack.Push(_m);
        public void Pop() { Matrix = _stack.Pop(); }
        public MeshBuilder Translate(Vector3 t) { Matrix = _m * Matrix4x4.Translate(t); return this; }
        public MeshBuilder Translate(float x, float y, float z) => Translate(new Vector3(x, y, z));
        public MeshBuilder Rotate(Quaternion q) { Matrix = _m * Matrix4x4.Rotate(q); return this; }
        public MeshBuilder Rotate(float x, float y, float z) => Rotate(Quaternion.Euler(x, y, z));
        public MeshBuilder Scale(Vector3 s) { Matrix = _m * Matrix4x4.Scale(s); return this; }
        public MeshBuilder Scale(float s) => Scale(new Vector3(s, s, s));
        public MeshBuilder TRS(Vector3 t, Quaternion r, Vector3 s) { Matrix = _m * Matrix4x4.TRS(t, r, s); return this; }

        // ------------------------------------------------------------------ temel üçgenler
        /// <summary>Üçgen (Unity önyüzü: önden bakınca saat yönü). Normal yüzden hesaplanır.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 wa = _m.MultiplyPoint3x4(a), wb = _m.MultiplyPoint3x4(b), wc = _m.MultiplyPoint3x4(c);
            if (_flip) { var t = wb; wb = wc; wc = t; }
            EmitWorld(wa, wb, wc, FaceColor());
        }

        void EmitWorld(Vector3 a, Vector3 b, Vector3 c, Color32 col)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float mag = n.magnitude;
            if (mag < 1e-10f) return; // dejenere
            n /= mag;
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(n); _n.Add(n); _n.Add(n);
            _c.Add(col); _c.Add(col); _c.Add(col);
            _uv.Add(CurrentUV); _uv.Add(CurrentUV); _uv.Add(CurrentUV);
            var tris = _slotTris[_slot];
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }

        /// <summary>Üçgen; yönü "outward" ipucuna göre otomatik düzeltilir (yerel uzayda).</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, outward) < 0f) Tri(a, c, b); else Tri(a, b, c);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(n, outward) < 0f) { Tri(a, c, b); Tri(a, d, c); }
            else { Tri(a, b, c); Tri(a, c, d); }
        }

        /// <summary>Dışbükey çokgen (fan).</summary>
        public void PolyOut(IList<Vector3> pts, Vector3 outward)
        {
            for (int i = 1; i < pts.Count - 1; i++) TriOut(pts[0], pts[i], pts[i + 1], outward);
        }

        public void DoubleQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Quad(a, b, c, d); Quad(a, d, c, b); }
        public void DoubleTri(Vector3 a, Vector3 b, Vector3 c) { Tri(a, b, c); Tri(a, c, b); }

        // ------------------------------------------------------------------ kutular
        public void Box(Vector3 center, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 p(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            QuadOut(p(1, -1, -1), p(1, 1, -1), p(1, 1, 1), p(1, -1, 1), Vector3.right);
            QuadOut(p(-1, -1, -1), p(-1, -1, 1), p(-1, 1, 1), p(-1, 1, -1), Vector3.left);
            QuadOut(p(-1, 1, -1), p(-1, 1, 1), p(1, 1, 1), p(1, 1, -1), Vector3.up);
            QuadOut(p(-1, -1, -1), p(1, -1, -1), p(1, -1, 1), p(-1, -1, 1), Vector3.down);
            QuadOut(p(-1, -1, 1), p(1, -1, 1), p(1, 1, 1), p(-1, 1, 1), Vector3.forward);
            QuadOut(p(-1, -1, -1), p(-1, 1, -1), p(1, 1, -1), p(1, -1, -1), Vector3.back);
        }

        /// <summary>Alt-orta pivotlu kutu (y=bottom).</summary>
        public void BoxBottom(Vector3 bottomCenter, Vector3 size) => Box(bottomCenter + new Vector3(0, size.y * 0.5f, 0), size);
        public void BoxMinMax(Vector3 min, Vector3 max) => Box((min + max) * 0.5f, max - min);

        /// <summary>Kenarları pahlı kutu (26 yüz).</summary>
        public void BevelBox(Vector3 center, Vector3 size, float bevel)
        {
            Vector3 h = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            if (bevel <= 0.0005f) { Box(center, size); return; }
            Vector3 i = h - Vector3.one * bevel; // iç kutu
            // 6 ana yüz
            for (int axis = 0; axis < 3; axis++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                    Vector3 Corner(float u, float v)
                    {
                        Vector3 r = Vector3.zero;
                        r[axis] = s * h[axis]; r[a1] = u * i[a1]; r[a2] = v * i[a2];
                        return center + r;
                    }
                    Vector3 outw = Vector3.zero; outw[axis] = s;
                    QuadOut(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1), outw);
                }
            // 12 kenar
            for (int axis = 0; axis < 3; axis++) // kenar boyunca uzanan eksen
            {
                int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                for (int s1 = -1; s1 <= 1; s1 += 2)
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        Vector3 P(float along, bool onA1)
                        {
                            Vector3 r = Vector3.zero;
                            r[axis] = along * i[axis];
                            r[a1] = s1 * (onA1 ? h[a1] : i[a1]);
                            r[a2] = s2 * (onA1 ? i[a2] : h[a2]);
                            return center + r;
                        }
                        Vector3 outw = Vector3.zero; outw[a1] = s1; outw[a2] = s2;
                        QuadOut(P(-1, true), P(1, true), P(1, false), P(-1, false), outw);
                    }
            }
            // 8 köşe
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Vector3 a = center + new Vector3(sx * h.x, sy * i.y, sz * i.z);
                        Vector3 b = center + new Vector3(sx * i.x, sy * h.y, sz * i.z);
                        Vector3 c = center + new Vector3(sx * i.x, sy * i.y, sz * h.z);
                        TriOut(a, b, c, new Vector3(sx, sy, sz));
                    }
        }

        public void BevelBoxBottom(Vector3 bottomCenter, Vector3 size, float bevel) => BevelBox(bottomCenter + new Vector3(0, size.y * 0.5f, 0), size, bevel);

        /// <summary>İki nokta arasında tahta/kiriş (genişlik "side" yönünde, kalınlık "up" yönünde).</summary>
        public void Plank(Vector3 a, Vector3 b, float width, float thickness, Vector3 up, float bevel = 0f)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-5f) return;
            Vector3 f = dir / len;
            if (Mathf.Abs(Vector3.Dot(f, up.normalized)) > 0.99f) up = Mathf.Abs(f.y) > 0.9f ? Vector3.forward : Vector3.up;
            Quaternion q = Quaternion.LookRotation(f, up);
            Push();
            TRS((a + b) * 0.5f, q, Vector3.one);
            if (bevel > 0f) BevelBox(Vector3.zero, new Vector3(width, thickness, len), bevel);
            else Box(Vector3.zero, new Vector3(width, thickness, len));
            Pop();
        }

        /// <summary>İki nokta arasında N kenarlı silindir çubuk.</summary>
        public void Rod(Vector3 a, Vector3 b, float radius, int sides = 6, bool caps = true, float radiusB = -1f)
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 1e-5f) return;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, dir / len);
            Push();
            TRS(a, q, Vector3.one);
            Cylinder(Vector3.zero, radius, radiusB < 0f ? radius : radiusB, len, sides, caps, caps);
            Pop();
        }

        // ------------------------------------------------------------------ dönel şekiller
        /// <summary>Silindir/koni: taban merkezi baseCenter, +Y yukarı.</summary>
        public void Cylinder(Vector3 baseCenter, float r0, float r1, float height, int sides, bool capBottom = true, bool capTop = true, float angleOffsetDeg = 0f)
        {
            var prof = new List<Vector2>();
            if (capBottom) prof.Add(new Vector2(0f, 0f));
            prof.Add(new Vector2(r0, 0f));
            prof.Add(new Vector2(r1, height));
            if (capTop && r1 > 0f) prof.Add(new Vector2(0f, height));
            Push();
            Translate(baseCenter);
            Lathe(prof, sides, angleOffsetDeg);
            Pop();
        }

        public void Cone(Vector3 baseCenter, float r, float height, int sides, bool capBottom = true, float angleOffsetDeg = 0f)
            => Cylinder(baseCenter, r, 0f, height, sides, capBottom, false, angleOffsetDeg);

        /// <summary>
        /// Torna (lathe): profil (r, y) noktaları, eksenin alt ucundan dış yüzeyi takip ederek üst uca doğru sıralı olmalı.
        /// segColor: profil segmenti başına renk (opsiyonel).
        /// </summary>
        public void Lathe(IList<Vector2> profile, int sides, float angleOffsetDeg = 0f, Func<int, Color> segColor = null, float arcDeg = 360f)
        {
            float off = angleOffsetDeg * Mathf.Deg2Rad;
            float arc = arcDeg * Mathf.Deg2Rad;
            Color keep = Color;
            for (int s = 0; s < profile.Count - 1; s++)
            {
                Vector2 p0 = profile[s], p1 = profile[s + 1];
                if (segColor != null) Color = segColor(s);
                float dr = p1.x - p0.x, dy = p1.y - p0.y;
                for (int j = 0; j < sides; j++)
                {
                    float a0 = off + arc * j / sides, a1 = off + arc * (j + 1) / sides;
                    float am = (a0 + a1) * 0.5f;
                    Vector3 hint = new Vector3(Mathf.Cos(am) * dy, -dr, Mathf.Sin(am) * dy);
                    Vector3 v00 = new Vector3(Mathf.Cos(a0) * p0.x, p0.y, Mathf.Sin(a0) * p0.x);
                    Vector3 v01 = new Vector3(Mathf.Cos(a1) * p0.x, p0.y, Mathf.Sin(a1) * p0.x);
                    Vector3 v10 = new Vector3(Mathf.Cos(a0) * p1.x, p1.y, Mathf.Sin(a0) * p1.x);
                    Vector3 v11 = new Vector3(Mathf.Cos(a1) * p1.x, p1.y, Mathf.Sin(a1) * p1.x);
                    if (p0.x < 1e-5f) TriOut(v00, v11, v10, hint);
                    else if (p1.x < 1e-5f) TriOut(v00, v01, v10, hint);
                    else QuadOut(v00, v01, v11, v10, hint);
                }
            }
            Color = keep;
        }

        /// <summary>Kalın halka/boru duvarı (iç ve dış yüzey + üst/alt kapak). skip(j) true ise o kenar atlanır (kapı boşluğu).</summary>
        public void Tube(Vector3 baseCenter, float rOut0, float rOut1, float rIn0, float rIn1, float height, int sides, float angleOffsetDeg = 0f, Func<int, bool> skip = null, bool capTop = true, bool capBottom = true, bool sideCaps = true)
        {
            float off = angleOffsetDeg * Mathf.Deg2Rad;
            for (int j = 0; j < sides; j++)
            {
                if (skip != null && skip(j)) continue;
                float a0 = off + Mathf.PI * 2f * j / sides, a1 = off + Mathf.PI * 2f * (j + 1) / sides;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 dm = (d0 + d1).normalized;
                Vector3 up = Vector3.up * height;
                Vector3 ob0 = baseCenter + d0 * rOut0, ob1 = baseCenter + d1 * rOut0, ot0 = baseCenter + d0 * rOut1 + up, ot1 = baseCenter + d1 * rOut1 + up;
                Vector3 ib0 = baseCenter + d0 * rIn0, ib1 = baseCenter + d1 * rIn0, it0 = baseCenter + d0 * rIn1 + up, it1 = baseCenter + d1 * rIn1 + up;
                QuadOut(ob0, ob1, ot1, ot0, dm);
                QuadOut(ib0, it0, it1, ib1, -dm);
                if (capTop) QuadOut(ot0, ot1, it1, it0, Vector3.up);
                if (capBottom) QuadOut(ob0, ib0, ib1, ob1, Vector3.down);
                if (sideCaps && skip != null)
                {
                    int prev = (j - 1 + sides) % sides, next = (j + 1) % sides;
                    Vector3 t0 = Vector3.Cross(Vector3.up, d0), t1 = Vector3.Cross(Vector3.up, d1);
                    // cross(up, d) = azalan açı yönü
                    if (skip(prev)) QuadOut(ob0, ot0, it0, ib0, t0);
                    if (skip(next)) QuadOut(ob1, ib1, it1, ot1, -t1);
                }
            }
        }

        public void Sphere(Vector3 center, float radius, int sides = 8, int rings = 5, Vector3? scale = null)
        {
            var prof = new List<Vector2>();
            for (int i = 0; i <= rings; i++)
            {
                float t = Mathf.PI * i / rings - Mathf.PI * 0.5f;
                prof.Add(new Vector2(Mathf.Cos(t) * radius, Mathf.Sin(t) * radius));
            }
            prof[0] = new Vector2(0, -radius); prof[rings] = new Vector2(0, radius);
            Push();
            Translate(center);
            if (scale.HasValue) Scale(scale.Value);
            Lathe(prof, sides);
            Pop();
        }

        public void Torus(Vector3 center, float majorR, float minorR, int segU = 12, int segV = 6, float arcDeg = 360f)
        {
            float arc = arcDeg * Mathf.Deg2Rad;
            for (int i = 0; i < segU; i++)
            {
                float u0 = arc * i / segU, u1 = arc * (i + 1) / segU;
                for (int j = 0; j < segV; j++)
                {
                    float v0 = Mathf.PI * 2f * j / segV, v1 = Mathf.PI * 2f * (j + 1) / segV;
                    Vector3 P(float u, float v) => center + new Vector3(Mathf.Cos(u) * (majorR + Mathf.Cos(v) * minorR), Mathf.Sin(v) * minorR, Mathf.Sin(u) * (majorR + Mathf.Cos(v) * minorR));
                    float um = (u0 + u1) * 0.5f, vm = (v0 + v1) * 0.5f;
                    Vector3 hint = new Vector3(Mathf.Cos(um) * Mathf.Cos(vm), Mathf.Sin(vm), Mathf.Sin(um) * Mathf.Cos(vm));
                    QuadOut(P(u0, v0), P(u1, v0), P(u1, v1), P(u0, v1), hint);
                }
            }
        }

        // ------------------------------------------------------------------ icosphere
        static readonly Dictionary<int, (List<Vector3> v, List<int> t)> _icoCache = new Dictionary<int, (List<Vector3>, List<int>)>();

        public static (List<Vector3> v, List<int> t) IcoData(int subdiv)
        {
            if (_icoCache.TryGetValue(subdiv, out var cached)) return (new List<Vector3>(cached.v), cached.t);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;
            var tris = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                       3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int idx)) return idx;
                    verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                    mid[key] = verts.Count - 1;
                    return verts.Count - 1;
                }
                var nt = new List<int>();
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = nt;
            }
            _icoCache[subdiv] = (verts, tris);
            return (new List<Vector3>(verts), tris);
        }

        /// <summary>
        /// Gürültüyle bozulmuş icosphere. displace(dir) yarıçap çarpanı döner; colorFn(faceCenter, faceNormal) yüz rengi (null = Color).
        /// </summary>
        public void Icosphere(Vector3 center, Vector3 radius, int subdiv, Func<Vector3, float> displace = null, Func<Vector3, Vector3, Color> colorFn = null)
        {
            var (verts, tris) = IcoData(subdiv);
            var pts = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                float d = displace != null ? displace(verts[i]) : 1f;
                pts[i] = center + Vector3.Scale(verts[i] * d, radius);
            }
            Color keep = Color;
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = pts[tris[i]], b = pts[tris[i + 1]], c = pts[tris[i + 2]];
                Vector3 fc = (a + b + c) / 3f;
                Vector3 outward = fc - center;
                if (colorFn != null)
                {
                    Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                    if (Vector3.Dot(n, outward) < 0) n = -n;
                    Color = colorFn(fc, n);
                }
                TriOut(a, b, c, outward);
            }
            Color = keep;
        }

        // ------------------------------------------------------------------ ekstrüzyon
        /// <summary>XY düzlemindeki çokgeni Z boyunca (-depth/2..+depth/2) ekstrüde eder. Çokgen içbükey olabilir (kulak kırpma).</summary>
        public void Extrude(IList<Vector2> poly, float depth, Color? sideColor = null)
        {
            var tri = Triangulate(poly);
            float hz = depth * 0.5f;
            for (int i = 0; i < tri.Count; i += 3)
            {
                Vector2 a = poly[tri[i]], b = poly[tri[i + 1]], c = poly[tri[i + 2]];
                TriOut(new Vector3(a.x, a.y, hz), new Vector3(b.x, b.y, hz), new Vector3(c.x, c.y, hz), Vector3.forward);
                TriOut(new Vector3(a.x, a.y, -hz), new Vector3(b.x, b.y, -hz), new Vector3(c.x, c.y, -hz), Vector3.back);
            }
            Color keep = Color;
            if (sideColor.HasValue) Color = sideColor.Value;
            float area = SignedArea(poly);
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 p0 = poly[i], p1 = poly[(i + 1) % poly.Count];
                Vector2 e = p1 - p0;
                Vector2 n2 = area > 0 ? new Vector2(e.y, -e.x) : new Vector2(-e.y, e.x);
                QuadOut(new Vector3(p0.x, p0.y, -hz), new Vector3(p1.x, p1.y, -hz), new Vector3(p1.x, p1.y, hz), new Vector3(p0.x, p0.y, hz), new Vector3(n2.x, n2.y, 0));
            }
            Color = keep;
        }

        public static float SignedArea(IList<Vector2> p)
        {
            float a = 0;
            for (int i = 0; i < p.Count; i++) { var q0 = p[i]; var q1 = p[(i + 1) % p.Count]; a += q0.x * q1.y - q1.x * q0.y; }
            return a * 0.5f;
        }

        public static List<int> Triangulate(IList<Vector2> poly)
        {
            var result = new List<int>();
            int n = poly.Count;
            if (n < 3) return result;
            var idx = new List<int>();
            bool ccw = SignedArea(poly) > 0;
            for (int i = 0; i < n; i++) idx.Add(ccw ? i : n - 1 - i);
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i - 1 + idx.Count) % idx.Count], i1 = idx[i], i2 = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[i0], b = poly[i1], c = poly[i2];
                    if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) <= 1e-7f) continue; // reflex
                    bool inside = false;
                    for (int k = 0; k < idx.Count; k++)
                    {
                        int ik = idx[k];
                        if (ik == i0 || ik == i1 || ik == i2) continue;
                        if (PointInTri(poly[ik], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    result.Add(i0); result.Add(i1); result.Add(i2);
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped)
                {
                    // ear bulunamadı: en dejenere (doğrusal) köşeyi at ve devam et
                    int best = -1; float bestAbs = float.MaxValue;
                    for (int i = 0; i < idx.Count; i++)
                    {
                        Vector2 a = poly[idx[(i - 1 + idx.Count) % idx.Count]], bb = poly[idx[i]], c = poly[idx[(i + 1) % idx.Count]];
                        float cr = Mathf.Abs((bb.x - a.x) * (c.y - a.y) - (bb.y - a.y) * (c.x - a.x));
                        if (cr < bestAbs) { bestAbs = cr; best = i; }
                    }
                    if (best < 0 || bestAbs > 1e-4f) break;
                    idx.RemoveAt(best);
                }
            }
            if (idx.Count == 3) { result.Add(idx[0]); result.Add(idx[1]); result.Add(idx[2]); }
            return result;
        }

        static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        // ------------------------------------------------------------------ birleştirme
        /// <summary>Başka bir mesh'in üçgenlerini (mevcut matris + renk ile) ekler. useMeshColors = mesh'in kendi renkleri.</summary>
        public void AppendMesh(Mesh mesh, bool useMeshColors = true)
        {
            var verts = mesh.vertices;
            var cols = mesh.colors32;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var t = mesh.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (useMeshColors && cols != null && cols.Length == verts.Length) Color = cols[t[i]];
                    Tri(verts[t[i]], verts[t[i + 1]], verts[t[i + 2]]);
                }
            }
        }

        public void Append(MeshBuilder other)
        {
            for (int s = 0; s < other._slotNames.Count; s++)
            {
                SetSlot(other._slotNames[s]);
                var tris = other._slotTris[s];
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = _m.MultiplyPoint3x4(other._v[tris[i]]), b = _m.MultiplyPoint3x4(other._v[tris[i + 1]]), c = _m.MultiplyPoint3x4(other._v[tris[i + 2]]);
                    if (_flip) { var tmp = b; b = c; c = tmp; }
                    EmitWorld(a, b, c, other._c[tris[i]]);
                }
            }
            SetSlot("Main");
        }

        // ------------------------------------------------------------------ çıktı
        /// <summary>Mesh üretir. smooth = aynı konumdaki vertex normallerini ortalar (hayalet gibi yumuşak şekiller için).</summary>
        public Mesh Build(string name, bool smooth = false, float smoothAngle = 180f)
        {
            var mesh = new Mesh { name = name };
            // Boş slotları çıkar
            // alt-mesh sırası = slotun ilk kullanıldığı sıra (ilk çizilen slot = submesh 0)
            var usedSlots = new List<int>();
            for (int s = 0; s < _slotTris.Count; s++) if (_slotTris[s].Count > 0) usedSlots.Add(s);
            usedSlots.Sort((a, c) => _slotTris[a][0].CompareTo(_slotTris[c][0]));
            mesh.indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            var normals = smooth ? SmoothNormals(smoothAngle) : _n;
            mesh.SetVertices(_v);
            mesh.SetNormals(normals);
            mesh.SetColors(_c);
            if (WriteUV) mesh.SetUVs(0, _uv);
            mesh.subMeshCount = Mathf.Max(1, usedSlots.Count);
            for (int k = 0; k < usedSlots.Count; k++) mesh.SetTriangles(_slotTris[usedSlots[k]], k, false);
            mesh.RecalculateBounds();
            _builtSlots = new List<string>();
            foreach (var s in usedSlots) _builtSlots.Add(_slotNames[s]);
            return mesh;
        }

        List<string> _builtSlots = new List<string>();
        /// <summary>Son Build() çağrısındaki alt-mesh sırası (slot adları).</summary>
        public List<string> BuiltSlots => _builtSlots;

        List<Vector3> SmoothNormals(float angleDeg)
        {
            float cos = Mathf.Cos(angleDeg * Mathf.Deg2Rad);
            var groups = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < _v.Count; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(_v[i].x * 1000f), Mathf.RoundToInt(_v[i].y * 1000f), Mathf.RoundToInt(_v[i].z * 1000f));
                if (!groups.TryGetValue(key, out var l)) groups[key] = l = new List<int>();
                l.Add(i);
            }
            var res = new List<Vector3>(_n);
            foreach (var g in groups.Values)
                foreach (int i in g)
                {
                    Vector3 sum = Vector3.zero;
                    foreach (int j in g) if (Vector3.Dot(_n[i], _n[j]) >= cos) sum += _n[j];
                    res[i] = sum.normalized;
                }
            return res;
        }

        /// <summary>Çarpışma mesh'i: vertex'ler birleştirilir, renk/normal yazılmaz.</summary>
        public Mesh BuildCollider(string name)
        {
            var map = new Dictionary<Vector3Int, int>();
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (var list in _slotTris)
                for (int i = 0; i < list.Count; i++)
                {
                    var p = _v[list[i]];
                    var key = new Vector3Int(Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f), Mathf.RoundToInt(p.z * 500f));
                    if (!map.TryGetValue(key, out int idx)) { idx = verts.Count; verts.Add(p); map[key] = idx; }
                    tris.Add(idx);
                }
            // dejenere üçgenleri at
            var clean = new List<int>();
            for (int i = 0; i < tris.Count; i += 3)
                if (tris[i] != tris[i + 1] && tris[i + 1] != tris[i + 2] && tris[i] != tris[i + 2]) { clean.Add(tris[i]); clean.Add(tris[i + 1]); clean.Add(tris[i + 2]); }
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetTriangles(clean, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public Bounds ComputeBounds()
        {
            if (_v.Count == 0) return new Bounds();
            var b = new Bounds(_v[0], Vector3.zero);
            foreach (var p in _v) b.Encapsulate(p);
            return b;
        }

        /// <summary>Tüm vertex'leri bir fonksiyonla deforme eder (kambur, çökük çatı vb.); yüz normalleri yeniden hesaplanır.</summary>
        public void Deform(Func<Vector3, Vector3> f)
        {
            for (int i = 0; i < _v.Count; i++) _v[i] = f(_v[i]);
            for (int i = 0; i + 2 < _v.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(_v[i + 1] - _v[i], _v[i + 2] - _v[i]).normalized;
                _n[i] = _n[i + 1] = _n[i + 2] = n;
            }
        }

        /// <summary>
        /// Sahte ortam kapatması: alt kısımlar ve aşağı bakan yüzler koyulaşır, üst kenarlar hafif açılır, gölgeler maviye kayar.
        /// height = koyulaşmanın etkili olduğu yükseklik (m).
        /// </summary>
        public void ApplyFakeAO(float height = 0.6f, float strength = 0.3f)
        {
            if (_v.Count == 0) return;
            var bnd = ComputeBounds();
            float minY = bnd.min.y, maxY = bnd.max.y;
            for (int i = 0; i + 2 < _v.Count; i += 3)
            {
                float cy = (_v[i].y + _v[i + 1].y + _v[i + 2].y) / 3f;
                float t = Mathf.Clamp01((cy - minY) / Mathf.Max(0.01f, height));
                float ao = Mathf.Lerp(1f - strength, 1f, t * t * (3f - 2f * t));
                float ny = _n[i].y;
                if (ny < -0.3f) ao *= 1f - strength * 0.5f;
                float top = Mathf.Clamp01((cy - minY) / Mathf.Max(0.01f, maxY - minY));
                if (ny > 0.5f && top > 0.85f) ao *= 1.05f;
                for (int k = 0; k < 3; k++)
                {
                    Color32 c = _c[i + k];
                    // koyulaşan kısım maviye kayar
                    float blue = (1f - ao) * 0.35f;
                    float r = c.r * ao * (1f - blue * 0.6f), g = c.g * ao * (1f - blue * 0.3f), bl = c.b * ao * (1f + blue * 0.4f);
                    _c[i + k] = new Color32((byte)Mathf.Clamp(r, 0, 255), (byte)Mathf.Clamp(g, 0, 255), (byte)Mathf.Clamp(bl, 0, 255), c.a);
                }
            }
        }

        /// <summary>Tüm vertex'leri kaydırır (pivot düzeltme).</summary>
        public void Offset(Vector3 d) { for (int i = 0; i < _v.Count; i++) _v[i] += d; }

        /// <summary>Pivotu alt-ortaya taşır.</summary>
        public void PivotBottomCenter()
        {
            var b = ComputeBounds();
            Offset(new Vector3(-b.center.x, -b.min.y, -b.center.z));
        }

        /// <summary>Pivotu sınır kutusunun merkezine taşır.</summary>
        public void PivotCenter()
        {
            var b = ComputeBounds();
            Offset(-b.center);
        }

        public void Clear()
        {
            _v.Clear(); _n.Clear(); _c.Clear(); _uv.Clear();
            foreach (var l in _slotTris) l.Clear();
            Matrix = Matrix4x4.identity; _stack.Clear();
        }
    }
}
