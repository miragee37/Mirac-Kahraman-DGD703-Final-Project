// Tekneler: kayık (iskelede bağlı), batı kumsalındaki yarı gömülü gemi enkazı ve ufukta geçen yük gemisi (ışıklı pencereler, seyir fenerleri).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class VehiclesGen
    {
        public static void Build()
        {
            Rowboat();
            Shipwreck();
            Ship();
        }

        /// <summary>
        /// Gövde: t = 0 (kıç, -Z) .. 1 (pruva, +Z). halfBeam(t), depth(t), sheer(t) = küpeşte yüksekliği. Kesit: θ -90..90 (iskele küpeştesi -> omurga -> sancak küpeştesi).
        /// </summary>
        static List<Vector3[]> HullRings(int stations, float length, Func<float, float> halfBeam, Func<float, float> depth, Func<float, float> sheer, int ringPts)
        {
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= stations; i++)
            {
                float t = i / (float)stations;
                float z = (t - 0.5f) * length;
                var ring = new Vector3[ringPts + 1];
                float hb = halfBeam(t), dp = depth(t), sh = sheer(t);
                for (int k = 0; k <= ringPts; k++)
                {
                    float th = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, k / (float)ringPts);
                    float c = Mathf.Cos(th);
                    ring[k] = new Vector3(Mathf.Sin(th) * hb, sh - dp * Mathf.Pow(Mathf.Max(0f, c), 0.75f), z);
                }
                rings.Add(ring);
            }
            return rings;
        }

        static void SkinHull(MeshBuilder b, List<Vector3[]> rings, Func<int, int, Color> col, Func<int, int, bool> skip = null)
        {
            for (int i = 0; i < rings.Count - 1; i++)
                for (int k = 0; k < rings[i].Length - 1; k++)
                {
                    if (skip != null && skip(i, k)) continue;
                    Vector3 a = rings[i][k], bb = rings[i][k + 1], c = rings[i + 1][k + 1], d = rings[i + 1][k];
                    Vector3 center = (a + bb + c + d) * 0.25f;
                    Vector3 outward = new Vector3(center.x, center.y - (rings[i][0].y - 0.3f), 0f);
                    b.Color = col(i, k);
                    b.QuadOut(a, bb, c, d, outward);
                }
        }

        // ------------------------------------------------------------------ kayık (pivot alt-orta: omurga y=0)
        static void Rowboat()
        {
            var b = new MeshBuilder(1701) { Jitter = 0.04f };
            b.SetSlot("DoubleSided");
            float L = 3.4f;
            var rings = HullRings(12, L,
                t => 0.64f * Mathf.Sin(Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t * 1.6f)) * Mathf.PI * 0.5f) * (1f - Mathf.Pow(Mathf.Max(0f, t - 0.55f) / 0.45f, 1.6f) * 0.97f),
                t => 0.48f - 0.12f * Mathf.Pow(Mathf.Abs(t - 0.45f) * 2f, 2f),
                t => 0.5f + 0.12f * Mathf.Pow(Mathf.Abs(t - 0.45f) * 2.1f, 2f),
                8);
            Color[] strakes = { Pal.ClothBlue, Pal.Cream, Pal.Cream, Pal.Wood, Pal.Wood, Pal.Cream, Pal.Cream, Pal.ClothBlue };
            SkinHull(b, rings, (i, k) => GenUtil.Vary(b, k == 0 || k == 7 ? Pal.ClothBlue : (k == 3 || k == 4 ? Pal.Mix(Pal.Wood, Pal.ClothRed, 0.2f) : Pal.Cream), 0.04f));
            // kıç aynası
            b.SetSlot("Main");
            b.Color = Pal.ClothBlue;
            var tr = rings[0];
            var pts = new List<Vector3>(tr);
            b.PolyOut(pts, Vector3.back);
            b.PolyOut(pts, Vector3.forward);
            // küpeşte
            b.Color = Pal.WoodDark;
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < rings.Count - 1; i++)
                {
                    int k = s == 0 ? 0 : rings[i].Length - 1;
                    b.Plank(rings[i][k] + Vector3.up * 0.02f, rings[i + 1][k] + Vector3.up * 0.02f, 0.07f, 0.05f, Vector3.up);
                }
            // oturaklar, kaburgalar, döşeme
            b.Color = Pal.WoodLight;
            foreach (float t in new[] { 0.28f, 0.6f })
            {
                int si = Mathf.RoundToInt(t * 12);
                float hb = Mathf.Abs(rings[si][0].x) - 0.05f;
                b.BevelBox(new Vector3(0, 0.36f, rings[si][0].z), new Vector3(hb * 2, 0.05f, 0.24f), 0.01f);
            }
            b.Color = Pal.Wood;
            for (int k = 0; k < 4; k++) b.Box(new Vector3(-0.21f + k * 0.14f, 0.08f, -0.1f), new Vector3(0.11f, 0.03f, 1.9f));
            b.Color = Pal.WoodDark;
            for (int i = 2; i < 11; i += 2)
                for (int k = 0; k < rings[i].Length - 1; k++)
                    b.Plank(rings[i][k] * 0.96f + Vector3.up * 0.02f, rings[i][k + 1] * 0.96f + Vector3.up * 0.02f, 0.04f, 0.03f, Vector3.forward);
            // kürekler
            b.Color = Pal.WoodLight;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new Vector3(s * 0.15f, 0.42f, -0.6f), c = new Vector3(-s * 0.3f, 0.45f, 1.1f);
                b.Rod(a, c, 0.025f, 5);
                Vector3 dir = (c - a).normalized;
                b.Push(); b.TRS(c + dir * 0.25f, Quaternion.LookRotation(dir, Vector3.up), Vector3.one);
                b.BevelBox(Vector3.zero, new Vector3(0.13f, 0.02f, 0.5f), 0.01f);
                b.Pop();
            }
            // ıskarmozlar + halat
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2) b.Torus(new Vector3(s * 0.6f, 0.58f, 0.2f), 0.04f, 0.01f, 6, 3);
            b.Color = Pal.Rope;
            b.Torus(new Vector3(0, 0.12f, 1.25f), 0.14f, 0.025f, 10, 4);
            b.Torus(new Vector3(0, 0.15f, 1.25f), 0.12f, 0.025f, 10, 4);
            b.PivotBottomCenter();
            Models.Save(b, "Rowboat", "Props");
        }

        // ------------------------------------------------------------------ enkaz
        static void Shipwreck()
        {
            var b = new MeshBuilder(1801) { Jitter = 0.06f };
            b.SetSlot("DoubleSided");
            float L = 15f;
            Func<float, float> beam = t => 2.7f * Mathf.Sin(Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t * 1.5f)) * Mathf.PI * 0.5f) * (1f - Mathf.Pow(Mathf.Max(0f, t - 0.6f) / 0.4f, 1.8f) * 0.96f);
            Func<float, float> depth = t => 3.2f - 0.6f * Mathf.Pow(Mathf.Abs(t - 0.45f) * 2f, 2f);
            Func<float, float> sheer = t => 3.4f + 0.6f * Mathf.Pow(Mathf.Max(0f, t - 0.5f) * 2f, 2f);
            var rings = HullRings(20, L, beam, depth, sheer, 12);
            var rnd = new System.Random(7);
            bool[,] holes = new bool[rings.Count, 12];
            for (int i = 0; i < rings.Count - 1; i++)
                for (int k = 0; k < 12; k++)
                {
                    float t = i / (float)(rings.Count - 1);
                    float p = t < 0.3f ? 0.75f : (t < 0.45f ? 0.35f : 0.06f);
                    if (k < 2 || k > 9) p += 0.1f;
                    holes[i, k] = rnd.NextDouble() < p;
                }
            SkinHull(b, rings, (i, k) =>
            {
                Color c = Color.Lerp(Pal.WoodGreyDark, Pal.WoodGrey, (float)rnd.NextDouble());
                if (k >= 4 && k <= 7) c = Color.Lerp(c, Pal.Mix(Pal.Moss, Pal.WoodGreyDark, 0.5f), 0.45f); // alg (alt kısım)
                return c;
            }, (i, k) => holes[i, k]);
            // kaburgalar (her istasyonda)
            b.SetSlot("Main");
            for (int i = 1; i < rings.Count - 1; i += 1)
            {
                float t = i / (float)(rings.Count - 1);
                b.Color = GenUtil.Vary(b, Pal.WoodGreyDark, 0.08f);
                for (int k = 0; k < rings[i].Length - 1; k++)
                {
                    if (t < 0.25f && (k < 3 || k > 8) && i % 2 == 0) continue; // kırık kaburgalar
                    Vector3 a = rings[i][k], c = rings[i][k + 1];
                    Vector3 inward = new Vector3(-a.x, 0, 0).normalized * 0.08f;
                    b.Plank(a + inward, c + inward, 0.16f, 0.12f, Vector3.forward);
                }
            }
            // omurga
            b.Color = Pal.WoodDeep;
            for (int i = 0; i < rings.Count - 1; i++)
            {
                int mid = rings[i].Length / 2;
                b.Plank(rings[i][mid] + Vector3.down * 0.1f, rings[i + 1][mid] + Vector3.down * 0.1f, 0.25f, 0.25f, Vector3.right);
            }
            // pruva direği (bowsprit) + kırık ana direk
            b.Color = Pal.WoodGrey;
            Vector3 bow = rings[rings.Count - 1][6];
            b.Rod(new Vector3(0, sheer(1f) - 0.2f, L * 0.5f - 0.3f), new Vector3(0, sheer(1f) + 1.4f, L * 0.5f + 3.2f), 0.14f, 6, true, 0.07f);
            b.Rod(new Vector3(0, 0.6f, 1.5f), new Vector3(0.2f, 6.2f, 1.2f), 0.24f, 7, true, 0.18f);
            b.Color = Pal.WoodGreyDark;
            b.Rod(new Vector3(-1.8f, 4.8f, 1.3f), new Vector3(1.9f, 5.1f, 1.25f), 0.08f, 5, true, 0.06f);
            // kırık uç (sivri kıymıklar)
            b.Color = Pal.WoodLight;
            b.Cone(new Vector3(0.2f, 6.2f, 1.2f), 0.18f, 0.5f, 5);
            // güverte kalıntısı (pruva tarafı)
            for (int i = 12; i < rings.Count - 2; i++)
            {
                if (i % 3 == 0) continue;
                float y = rings[i][0].y - 0.35f;
                float hb = Mathf.Abs(rings[i][1].x) * 0.95f;
                b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.08f);
                b.Box(new Vector3(0, y, rings[i][0].z), new Vector3(hb * 2, 0.08f, L / 20f - 0.06f));
            }
            // halat + zincir
            b.Color = Pal.Rope;
            b.Rod(new Vector3(0.2f, 5.5f, 1.2f), new Vector3(2.2f, sheer(0.5f), -1.0f), 0.03f, 4);
            b.Color = Pal.Rust;
            for (int k = 0; k < 8; k++) b.Torus(new Vector3(-2.0f + k * 0.12f, 0.15f, 5.8f), 0.06f, 0.018f, 6, 3);
            Models.Save(b, "Shipwreck", "Props");
        }

        // ------------------------------------------------------------------ yük gemisi (pivot = su hattı merkezi)
        static void Ship()
        {
            var b = new MeshBuilder(1901) { Jitter = 0.03f };
            float L = 46f;
            Func<float, float> beam = t => 4.2f * Mathf.Sin(Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(t * 2f)) * Mathf.PI * 0.5f) * (1f - Mathf.Pow(Mathf.Max(0f, t - 0.7f) / 0.3f, 2f) * 0.97f);
            Func<float, float> depth = t => 7.2f;
            Func<float, float> sheer = t => 4.2f + 1.4f * Mathf.Pow(Mathf.Max(0f, t - 0.75f) * 4f, 2f);
            var rings = HullRings(24, L, beam, depth, sheer, 10);
            Color hullTop = Pal.Mix(Pal.Black, Pal.ClothBlue, 0.25f), hullBottom = Pal.RoofRedDark;
            SkinHull(b, rings, (i, k) => (k >= 3 && k <= 6) ? hullBottom : hullTop);
            // güverte
            b.Color = Pal.Mix(Pal.WoodGrey, Pal.Stone, 0.4f);
            for (int i = 0; i < rings.Count - 1; i++)
            {
                var r0 = rings[i]; var r1 = rings[i + 1];
                b.QuadOut(r0[0], r1[0], r1[r1.Length - 1], r0[r0.Length - 1], Vector3.up);
            }
            b.Color = hullTop;
            b.PolyOut(new List<Vector3>(rings[0]), Vector3.back);
            // beyaz su hattı şeridi
            b.Color = Pal.White;
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < rings.Count - 1; i++)
                {
                    int k = s == 0 ? 0 : rings[i].Length - 1;
                    b.Plank(rings[i][k] + Vector3.down * 0.2f, rings[i + 1][k] + Vector3.down * 0.2f, 0.25f, 0.06f, new Vector3(rings[i][k].x, 0, 0));
                }
            // kıç köprüüstü
            float zb = -L * 0.32f;
            b.Color = Pal.White;
            b.BoxBottom(new Vector3(0, 4.2f, zb), new Vector3(7f, 2.6f, 8f));
            b.BoxBottom(new Vector3(0, 6.8f, zb - 0.5f), new Vector3(6f, 2.2f, 6f));
            b.BoxBottom(new Vector3(0, 9.0f, zb + 0.5f), new Vector3(8.5f, 1.8f, 3.2f));
            b.Color = Pal.StoneDark;
            b.BoxBottom(new Vector3(0, 10.8f, zb + 0.5f), new Vector3(8.8f, 0.2f, 3.5f));
            // pencereler (yanan)
            b.SetSlot("ShipLights");
            var rng = new System.Random(3);
            void WindowRow(float y, float z0, float z1, float x, float step, float w, float h)
            {
                for (float z = z0; z <= z1; z += step)
                {
                    bool lit = rng.NextDouble() < 0.75;
                    b.Color = lit ? Pal.Glow : Pal.Mix(Pal.ClothBlue, Pal.Black, 0.7f);
                    b.Box(new Vector3(x, y, z), new Vector3(0.05f, h, w));
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                WindowRow(5.6f, zb - 3.3f, zb + 3.3f, s * 3.52f, 1.3f, 0.6f, 0.6f);
                WindowRow(7.9f, zb - 3f, zb + 2f, s * 3.02f, 1.2f, 0.6f, 0.6f);
                WindowRow(9.9f, zb - 0.8f, zb + 1.8f, s * 4.27f, 0.9f, 0.7f, 0.8f);
            }
            for (float x = -3.6f; x <= 3.6f; x += 0.9f) { b.Color = Pal.Glow; b.Box(new Vector3(x, 9.9f, zb + 2.12f), new Vector3(0.7f, 0.8f, 0.05f)); }
            // bacası
            b.SetSlot("Main");
            b.Color = Pal.LhRed;
            b.Cylinder(new Vector3(0, 8.6f, zb - 2.2f), 1.2f, 1.05f, 4.2f, 10);
            b.Color = Pal.Black;
            b.Cylinder(new Vector3(0, 12.8f, zb - 2.2f), 1.06f, 1.05f, 0.9f, 10);
            b.Color = Pal.White;
            b.Tube(new Vector3(0, 10.6f, zb - 2.2f), 1.15f, 1.15f, 1.0f, 1.0f, 0.4f, 10);
            // ambar kapakları + konteyner/sandıklar
            Color[] cargo = { Pal.ClothRed, Pal.ClothBlue, Pal.ClothGreen, Pal.Gold, Pal.Rust };
            for (int i = 0; i < 3; i++)
            {
                float z = -2f + i * 8.5f;
                b.Color = Pal.StoneDark;
                b.BoxBottom(new Vector3(0, 4.1f, z), new Vector3(5.5f, 0.7f, 6f));
                for (int k = 0; k < 4; k++)
                {
                    b.Color = cargo[(i * 3 + k) % cargo.Length];
                    b.BoxBottom(new Vector3(-1.4f + (k % 2) * 2.8f, 4.8f + (k / 2) * 1.3f, z + (k % 2 == 0 ? -0.8f : 0.8f)), new Vector3(2.5f, 1.25f, 4.2f));
                }
            }
            // direkler + bumbalar
            b.Color = Pal.Gold;
            foreach (float z in new[] { 2.4f, 11f })
            {
                b.Cylinder(new Vector3(0, 4.2f, z), 0.3f, 0.2f, 10f, 8);
                b.Rod(new Vector3(0, 6f, z), new Vector3(0, 12f, z - 5f), 0.12f, 5);
                b.Rod(new Vector3(-2.5f, 12.5f, z), new Vector3(2.5f, 12.5f, z), 0.1f, 5);
            }
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(0, 14.2f, 11f), new Vector3(0, sheer(1f) + 0.5f, L * 0.5f - 0.5f), 0.04f, 3);
            b.Rod(new Vector3(0, 14.2f, 2.4f), new Vector3(0, 12.0f, zb + 0.5f), 0.04f, 3);
            // seyir fenerleri
            b.SetSlot("NavRed"); b.Color = Color.white;
            b.Box(new Vector3(-4.35f, 10.2f, zb + 0.5f), new Vector3(0.35f, 0.35f, 0.35f));
            b.SetSlot("NavGreen"); b.Color = Color.white;
            b.Box(new Vector3(4.35f, 10.2f, zb + 0.5f), new Vector3(0.35f, 0.35f, 0.35f));
            b.SetSlot("Lamp"); b.Color = Pal.White;
            b.Sphere(new Vector3(0, 14.4f, 11f), 0.3f, 6, 4);
            b.Sphere(new Vector3(0, 14.4f, 2.4f), 0.25f, 6, 4);
            b.Sphere(new Vector3(0, sheer(0f) + 0.6f, -L * 0.5f + 0.5f), 0.25f, 6, 4);
            // pivot: su hattı = gövde draft'ının 3 m üstü (omurga y = sheer - depth ≈ -3)
            b.Offset(new Vector3(0, -(4.2f - 3.0f) - 0f, 0) + Vector3.down * 0f);
            Models.Save(b, "Ship", "Creatures");
        }
    }
}
