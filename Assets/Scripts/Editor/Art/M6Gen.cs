// [M6 sanat] Gece 5 "Büyük Final": AMİRAL GEMİSİ (Ship_Flagship) — posta gemisinin (VehiclesGen.Ship) 1.6 katı yolcu gemisi:
// lacivert gövde + iki sıra yanan lomboz, üç katlı beyaz üst yapı (yüzlerce yanan pencere), köprüüstü + kanatlar, iki eğik şirket bacası,
// üç direk (cundalı), bayraklarla donanmış (dressed overall) ampullü flama dizileri, kıçta sancak, pruvada büyük projektör + ışık konisi.
// FİNAL SÜSÜ (FinalDecor, varsayılan kapalı): iskelede direkler arası flama + ampul dizileri; fenerde balkon çelengi, yere inen bayrak dizileri, kapı üstü çelenk.
// Sadece görsel; adlar Fener.Visual.StationAnchors "[M6 sanat]". Prefab şeması: docs/progress/README.md "M6 sanat".
using System;
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public static class M6Gen
    {
        // ---- gövde birimi (posta gemisiyle aynı ölçü) → metre: × S; su hattı gövde biriminde y = WaterU (posta gemisi: Offset -1.2)
        const float S = StationAnchors.FlagshipScaleVsMail;
        const float WaterU = 1.2f;
        const float L = 46f, Depth = 7.2f;
        static float Beam(float t) => 4.2f * Mathf.Sin(Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(t * 2f)) * Mathf.PI * 0.5f) * (1f - Mathf.Pow(Mathf.Max(0f, t - 0.7f) / 0.3f, 2f) * 0.97f);
        static float Sheer(float t) => 4.2f + 1.8f * Mathf.Pow(Mathf.Max(0f, t - 0.75f) * 4f, 2f);
        static float TZ(float z) => z / L + 0.5f;
        static float SheerZ(float z) => Sheer(TZ(z));
        /// <summary>Gövde birimi → prefab yereli (metre, pivot su hattı).</summary>
        static Vector3 U(Vector3 u) => new Vector3(u.x * S, (u.y - WaterU) * S, u.z * S);
        /// <summary>Gövde kesitinde y yüksekliğindeki yarı genişlik (analitik; mesh'in dışına hafif taşar).</summary>
        static float HullX(float z, float y)
        {
            float t = TZ(z), hb = Beam(t), sh = Sheer(t);
            float c = Mathf.Pow(Mathf.Clamp01((sh - y) / Depth), 1f / 0.75f);
            return Mathf.Sin(Mathf.Acos(c)) * hb;
        }

        // ---- yerleşim (gövde birimi)
        const float DeckA = 4.2f, DeckATop = 6.6f, DeckBTop = 8.8f, BoatDeck = 8.92f;
        static readonly float[] FunnelZ = { 1.0f, -5.0f };
        const float FunnelH = 6.2f, FunnelRake = 8f;
        static readonly Vector3 ForeTop = new Vector3(0f, 21f, 14.5f), MainTop = new Vector3(0f, 23.5f, -9.5f), MizzenTop = new Vector3(0f, 18.5f, -19f);
        static readonly Vector3 JackTop = new Vector3(0f, 8.3f, 22.2f), EnsignTop = new Vector3(0f, 8.8f, -22.6f);
        static readonly Vector3 SpotFront = new Vector3(0f, 6.75f, 20.25f);
        static Vector3 FunnelTop(int i) => new Vector3(0f, BoatDeck + FunnelH * Mathf.Cos(FunnelRake * Mathf.Deg2Rad), FunnelZ[i] - FunnelH * Mathf.Sin(FunnelRake * Mathf.Deg2Rad));

        static readonly Color[] FlagCols = { Pal.ClothRed, Pal.LhWhite, Pal.ClothBlue, Pal.FlowerYellow, Pal.ClothGreen, Pal.LhRed, Pal.Cream };
        static System.Random s_Rng;

        public static void Build()
        {
            Flagship();
            DockDecor();
            LighthouseDecor();
        }

        // ================================================================== yardımcılar
        static List<Vector3[]> HullRings(int stations, float length, Func<float, float> halfBeam, Func<float, float> depth, Func<float, float> sheer, int ringPts)
        {
            var rings = new List<Vector3[]>();
            for (int i = 0; i <= stations; i++)
            {
                float t = i / (float)stations, z = (t - 0.5f) * length;
                var ring = new Vector3[ringPts + 1];
                float hb = halfBeam(t), dp = depth(t), sh = sheer(t);
                for (int k = 0; k <= ringPts; k++)
                {
                    float th = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, k / (float)ringPts);
                    ring[k] = new Vector3(Mathf.Sin(th) * hb, sh - dp * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(th)), 0.75f), z);
                }
                rings.Add(ring);
            }
            return rings;
        }

        static void Win(MeshBuilder b, Vector3 c, Vector3 size, float lit)
        {
            bool on = s_Rng.NextDouble() < lit;
            b.Color = on ? (s_Rng.NextDouble() < 0.3 ? Pal.Mix(Pal.Glow, Pal.GlowWarm, 0.45f) : Pal.Glow) : Pal.Mix(Pal.ClothBlue, Pal.Black, 0.72f);
            b.Box(c, size);
        }
        static void RowX(MeshBuilder b, float x, float y, float z0, float z1, float step, float w, float h, float lit = 0.86f)
        { for (float z = z0; z <= z1 + 0.001f; z += step) Win(b, new Vector3(x, y, z), new Vector3(0.07f, h, w), lit); }
        static void RowZ(MeshBuilder b, float z, float y, float x0, float x1, float step, float w, float h, float lit = 0.86f)
        { for (float x = x0; x <= x1 + 0.001f; x += step) Win(b, new Vector3(x, y, z), new Vector3(w, h, 0.07f), lit); }

        /// <summary>Sarkık ip + aşağı sarkan flamalar (üçgen / dikdörtgen işaret bayrağı) + aralarda ampuller.</summary>
        static void Bunting(MeshBuilder b, Vector3 a, Vector3 c, float sag, float spacing, float fw, float fh, float ropeR, float bulbR, int seed, Color rope)
        {
            Vector3 P(float t) => Vector3.Lerp(a, c, t) + Vector3.down * sag * 4f * t * (1f - t);
            float len = Vector3.Distance(a, c);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / spacing));
            b.SetSlot("Main"); b.Color = rope;
            int rs = Mathf.Max(6, n / 2);
            for (int i = 0; i < rs; i++) b.Rod(P(i / (float)rs), P((i + 1) / (float)rs), ropeR, 4, false);
            b.SetSlot("DoubleSided");
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n; Vector3 p = P(t);
                Vector3 d = P(Mathf.Min(1f, t + 0.01f)) - P(Mathf.Max(0f, t - 0.01f)); d.y *= 0.35f; d = d.normalized * fw * 0.5f;
                Vector3 side = Vector3.Cross(Vector3.up, d).normalized;
                Vector3 dn = Vector3.down * fh + side * fh * b.Rand(-0.18f, 0.18f);
                Color col = GenUtil.Vary(b, FlagCols[(i * 3 + seed) % FlagCols.Length], 0.05f);
                b.Color = col;
                if ((i + seed) % 4 == 0)
                {   // dikdörtgen işaret bayrağı, iki renk
                    Vector3 m = (p - d) + dn * 0.7f, mid = p + dn * 0.35f;
                    b.Quad(p - d, p + d, p + d + dn * 0.35f, p - d + dn * 0.35f);
                    b.Color = Pal.Mix(FlagCols[(i * 3 + seed + 2) % FlagCols.Length], col, 0.1f);
                    b.Quad(p - d + dn * 0.35f, p + d + dn * 0.35f, p + d + dn * 0.7f, m);
                    _ = mid;
                }
                else b.Tri(p - d, p + d, p + dn);
            }
            if (bulbR > 0f)
            {
                b.SetSlot("Lamp");
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n;
                    b.Color = i % 3 == 1 ? Pal.Mix(Pal.Glow, Pal.GlowWarm, 0.5f) : Pal.Glow;
                    b.Sphere(P(t) + Vector3.down * bulbR * 1.4f, bulbR, 6, 4);
                }
            }
            b.SetSlot("Main");
        }

        /// <summary>Dalgalanan bayrak: hoist = gönder üst noktası, dir = uçuş yönü (yatay), taper = uca doğru daralma (flama).</summary>
        static void Flag(MeshBuilder b, Vector3 hoist, Vector3 dir, float len, float h, int segs, int rows, Func<float, float, Color> col, float amp, float taper = 0f)
        {
            b.SetSlot("DoubleSided");
            dir.y = 0f; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            Vector3 Pt(float u, float v)
            {
                float hh = h * (1f - taper * u);
                float vv = (v - 0.5f) * hh + h * 0.5f;   // daralma ortaya doğru
                return hoist + dir * u * len + Vector3.down * vv + side * Mathf.Sin(u * Mathf.PI * 1.7f + v * 0.4f) * amp * u + Vector3.down * u * u * h * 0.12f;
            }
            for (int s = 0; s < segs; s++)
                for (int r = 0; r < rows; r++)
                {
                    float u0 = s / (float)segs, u1 = (s + 1) / (float)segs, v0 = r / (float)rows, v1 = (r + 1) / (float)rows;
                    b.Color = col((u0 + u1) * 0.5f, (v0 + v1) * 0.5f);
                    b.Quad(Pt(u0, v0), Pt(u1, v0), Pt(u1, v1), Pt(u0, v1));
                }
            b.SetSlot("Main");
        }

        // ================================================================== AMİRAL GEMİSİ
        static void Flagship()
        {
            var b = new MeshBuilder(6101) { Jitter = 0.025f };
            s_Rng = new System.Random(61);
            b.Push(); b.Scale(S);
            b.SetSlot("Main");

            // ---- gövde: lacivert borda, su hattı altı koyu kırmızı
            var rings = HullRings(28, L, Beam, t => Depth, Sheer, 12);
            Color navy = Pal.Mix(Pal.Black, Pal.ClothBlue, 0.3f), red = Pal.RoofRedDark;
            for (int i = 0; i < rings.Count - 1; i++)
                for (int k = 0; k < rings[i].Length - 1; k++)
                {
                    Vector3 a = rings[i][k], bb = rings[i][k + 1], c = rings[i + 1][k + 1], d = rings[i + 1][k];
                    Vector3 center = (a + bb + c + d) * 0.25f;
                    b.Color = center.y < WaterU + 0.3f ? red : navy;
                    b.QuadOut(a, bb, c, d, new Vector3(center.x, center.y - (rings[i][0].y - 0.3f), 0f));
                }
            b.Color = navy; b.PolyOut(new List<Vector3>(rings[0]), Vector3.back);
            // güverte (tik)
            for (int i = 0; i < rings.Count - 1; i++)
            {
                var r0 = rings[i]; var r1 = rings[i + 1];
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodLight, Pal.WoodGrey, 0.35f), 0.05f);
                b.QuadOut(r0[0], r1[0], r1[r1.Length - 1], r0[r0.Length - 1], Vector3.up);
            }
            // küpeşte: beyaz şerit + altın çizgi; su hattında beyaz "boot-top" çizgisi
            for (int s = 0; s < 2; s++)
                for (int i = 0; i < rings.Count - 1; i++)
                {
                    int k = s == 0 ? 0 : rings[i].Length - 1;
                    Vector3 o = new Vector3(rings[i][k].x, 0, 0);
                    b.Color = Pal.White; b.Plank(rings[i][k] + Vector3.down * 0.18f, rings[i + 1][k] + Vector3.down * 0.18f, 0.3f, 0.07f, o);
                    b.Color = Pal.Brass; b.Plank(rings[i][k] + Vector3.down * 0.62f, rings[i + 1][k] + Vector3.down * 0.62f, 0.1f, 0.05f, o);
                }
            for (int s = -1; s <= 1; s += 2)
                for (float z = -22.4f; z < 21.5f; z += 0.9f)
                {
                    float z1 = Mathf.Min(z + 0.9f, 21.6f), y = WaterU + 0.42f;
                    Vector3 p0 = new Vector3(s * (HullX(z, y) + 0.02f), y, z), p1 = new Vector3(s * (HullX(z1, y) + 0.02f), y, z1);
                    b.Color = Pal.LhWhite; b.Plank(p0, p1, 0.16f, 0.05f, new Vector3(s, 0, 0));
                }
            // pruva: çapa + loca (iki yanda)
            for (int s = -1; s <= 1; s += 2)
            {
                float z = 19.2f, y = 4.7f; float x = s * (HullX(z, y) + 0.05f);
                b.SetSlot("Metal"); b.Color = Pal.MetalDark;
                b.Push(); b.Translate(x, y, z); b.Rotate(0, s * -28f, 0);
                b.Cylinder(new Vector3(0, -0.15f, 0), 0.32f, 0.32f, 0.3f, 8);
                b.Box(new Vector3(0, -0.75f, 0), new Vector3(0.12f, 1.1f, 0.14f));
                b.Box(new Vector3(0, -1.28f, 0), new Vector3(0.12f, 0.12f, 0.9f));
                b.Pop(); b.SetSlot("Main");
            }

            // ---- lombozlar (iki sıra, iki borda)
            b.SetSlot("ShipLights");
            for (int s = -1; s <= 1; s += 2)
                foreach (float y in new[] { 3.45f, 2.5f })
                    for (float z = -19.6f; z <= 15.8f; z += 0.85f)
                    {
                        if (y < 3f && (z > 12.5f || z < -18f)) continue;
                        Win(b, new Vector3(s * (HullX(z, y) + 0.02f), y, z), new Vector3(0.14f, 0.28f, 0.28f), 0.8f);
                    }
            b.SetSlot("Main");

            // ---- üst yapı: A güvertesi (gezinti), B güvertesi, köprüüstü + kanatlar, dümen evi, kıç köşk
            Color white = Pal.Mix(Pal.White, Pal.Cream, 0.25f), cream = Pal.Cream, roof = Pal.Mix(Pal.StoneDark, Pal.Black, 0.2f);
            b.Color = white; b.BevelBox(new Vector3(0, DeckA + 1.2f, -3f), new Vector3(7.4f, 2.4f, 24f), 0.08f);
            b.Color = cream; b.BoxBottom(new Vector3(0, DeckATop, -3f), new Vector3(7.9f, 0.14f, 24.5f));
            b.Color = white; b.BevelBox(new Vector3(0, DeckATop + 1.1f, -3f), new Vector3(6.6f, 2.2f, 20f), 0.08f);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.WoodGrey, 0.4f); b.BoxBottom(new Vector3(0, DeckBTop, -3f), new Vector3(6.95f, 0.12f, 20.3f));   // filika güvertesi: tik
            b.Color = Pal.Mix(Pal.WoodDark, Pal.WoodGrey, 0.4f);
            for (float x = -3.1f; x <= 3.11f; x += 0.46f) b.Box(new Vector3(x, BoatDeck + 0.005f, -3f), new Vector3(0.03f, 0.01f, 20.1f));
            b.Color = white; for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 3.44f, BoatDeck + 0.12f, -3f), new Vector3(0.08f, 0.22f, 20.3f));   // beyaz pervaz
            // gezinti güvertesi korkuluğu (A tavanında)
            b.Color = white;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new Vector3(s * 3.88f, DeckATop + 0.75f, -3f), new Vector3(0.06f, 0.06f, 24.2f));
                b.Box(new Vector3(s * 3.88f, DeckATop + 0.42f, -3f), new Vector3(0.04f, 0.04f, 24.2f));
                for (float z = -15f; z <= 9.01f; z += 1.2f) b.Box(new Vector3(s * 3.88f, DeckATop + 0.4f, z), new Vector3(0.05f, 0.75f, 0.05f));
            }
            // köprüüstü (kanatlar bordadan taşar) + dümen evi
            b.Color = white; b.BevelBox(new Vector3(0, BoatDeck + 0.95f, 6.0f), new Vector3(9.2f, 1.9f, 3.6f), 0.06f);
            b.Color = roof; b.BoxBottom(new Vector3(0, BoatDeck + 1.9f, 6.0f), new Vector3(9.6f, 0.16f, 4.0f));
            b.Color = white; b.BevelBox(new Vector3(0, BoatDeck + 2.06f + 0.6f, 5.6f), new Vector3(3.4f, 1.2f, 2.4f), 0.05f);
            b.Color = roof; b.BoxBottom(new Vector3(0, BoatDeck + 3.26f, 5.6f), new Vector3(3.7f, 0.12f, 2.7f));
            // kıç köşk
            b.Color = white; b.BevelBox(new Vector3(0, BoatDeck + 0.85f, -11.8f), new Vector3(4.2f, 1.7f, 2.6f), 0.05f);
            b.Color = roof; b.BoxBottom(new Vector3(0, BoatDeck + 1.7f, -11.8f), new Vector3(4.5f, 0.12f, 2.9f));
            // ön güverte: ambar kapağı + vantilatör ağızları
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.BevelBox(new Vector3(0, DeckA + 0.3f, 12.2f), new Vector3(3.2f, 0.6f, 3.0f), 0.05f);
            b.Color = Pal.Mix(Pal.ClothGreen, Pal.Black, 0.35f); b.Box(new Vector3(0, DeckA + 0.62f, 12.2f), new Vector3(3.0f, 0.06f, 2.8f));
            foreach (var vp in new[] { new Vector3(-1.9f, DeckA, 10.2f), new Vector3(1.9f, DeckA, 10.2f), new Vector3(-2.4f, BoatDeck, -1.9f), new Vector3(2.4f, BoatDeck, -1.9f) })
            {
                b.Color = white; b.Cylinder(vp, 0.22f, 0.22f, 1.3f, 8);
                b.Push(); b.Translate(vp + Vector3.up * 1.45f); b.Rotate(90f, 0, 0);
                b.Cylinder(new Vector3(0, -0.2f, 0), 0.34f, 0.42f, 0.5f, 10, true, false);
                b.Color = Pal.LhRed; b.Cylinder(new Vector3(0, 0.29f, 0), 0.36f, 0.36f, 0.02f, 10);
                b.Pop();
            }

            // ---- pencereler (yanan)
            b.SetSlot("ShipLights");
            for (int s = -1; s <= 1; s += 2)
            {
                RowX(b, s * 3.72f, DeckA + 1.25f, -14.4f, 8.4f, 0.8f, 0.5f, 0.6f);
                RowX(b, s * 3.32f, DeckATop + 1.15f, -12.5f, 6.5f, 0.8f, 0.55f, 0.65f);
                RowX(b, s * 4.62f, BoatDeck + 1.05f, 4.6f, 7.4f, 0.7f, 0.48f, 0.7f, 0.95f);
                RowX(b, s * 2.12f, BoatDeck + 0.9f, -12.8f, -10.8f, 0.66f, 0.45f, 0.55f);
                RowX(b, s * 1.72f, BoatDeck + 2.7f, 4.8f, 6.4f, 0.55f, 0.4f, 0.55f, 1f);
            }
            RowZ(b, 9.03f, DeckA + 1.25f, -3.0f, 3.0f, 0.75f, 0.5f, 0.6f);
            RowZ(b, 7.03f, DeckATop + 1.15f, -2.7f, 2.7f, 0.75f, 0.55f, 0.65f);
            RowZ(b, 7.82f, BoatDeck + 1.05f, -4.2f, 4.2f, 0.6f, 0.46f, 0.75f, 0.97f);
            RowZ(b, 6.82f, BoatDeck + 2.7f, -1.2f, 1.2f, 0.6f, 0.45f, 0.55f, 1f);
            RowZ(b, -15.03f, DeckA + 1.25f, -3.0f, 3.0f, 0.75f, 0.5f, 0.6f);
            RowZ(b, -13.03f, DeckATop + 1.15f, -2.6f, 2.6f, 0.75f, 0.55f, 0.65f);
            b.SetSlot("Main");

            // ---- iki eğik şirket bacası (kırmızı, beyaz bant, siyah başlık)
            foreach (float fz in FunnelZ)
            {
                b.Color = roof; b.Cylinder(new Vector3(0, BoatDeck, fz), 1.62f, 1.52f, 0.3f, 14);
                b.Push(); b.Translate(0, BoatDeck, fz); b.Rotate(-FunnelRake, 0, 0); b.Scale(new Vector3(0.86f, 1f, 1f));
                b.Color = Pal.LhRed; b.Cylinder(Vector3.zero, 1.42f, 1.3f, 5.0f, 14);
                b.Color = Pal.LhWhite; b.Tube(new Vector3(0, 3.25f, 0), 1.37f, 1.36f, 1.3f, 1.3f, 0.5f, 14);
                b.Color = Pal.Black; b.Cylinder(new Vector3(0, 5.0f, 0), 1.31f, 1.29f, 1.2f, 14, true, false);
                b.Color = Pal.Mix(Pal.Black, Pal.MetalDark, 0.4f); b.Cylinder(new Vector3(0, 6.15f, 0), 1.12f, 1.12f, 0.04f, 14);
                b.Pop();
                // düdük borusu (ön baca önünde)
                if (fz > 0f) { b.SetSlot("Metal"); b.Color = Pal.Brass; b.Rod(new Vector3(0, BoatDeck + 4f, fz + 1.35f), new Vector3(0, BoatDeck + 6.4f, fz + 1.05f), 0.09f, 6); b.SetSlot("Main"); }
            }

            // ---- filikalar (B tavanında, matafora ile)
            foreach (float z in new[] { -11.5f, -8.0f, -2.4f })
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = new Vector3(s * 2.95f, BoatDeck + 0.95f, z);
                    b.Color = Pal.White; b.Sphere(c, 1f, 10, 5, new Vector3(0.6f, 0.48f, 1.32f));
                    b.Color = Pal.Mix(Pal.White, Pal.ClothBlue, 0.25f); b.Box(c + new Vector3(0, -0.05f, 0), new Vector3(1.18f, 0.08f, 2.2f)); // borda şeridi
                    b.Color = Pal.Mix(Pal.ClothRed, Pal.GlowWarm, 0.35f); b.BevelBox(c + new Vector3(0, 0.12f, 0), new Vector3(1.0f, 0.2f, 2.3f), 0.06f);
                    b.Color = roof; foreach (float dz2 in new[] { -0.55f, 0.55f }) b.Box(c + new Vector3(0, -0.6f, dz2), new Vector3(0.5f, 0.5f, 0.12f)); // beşik
                    b.SetSlot("Metal"); b.Color = Pal.Iron;
                    foreach (float dz in new[] { -0.95f, 0.95f })
                    {
                        Vector3 foot = new Vector3(s * 3.25f, BoatDeck, z + dz), top = new Vector3(s * 3.3f, BoatDeck + 1.6f, z + dz), tip = new Vector3(s * 2.9f, BoatDeck + 1.75f, z + dz);
                        b.Rod(foot, top, 0.06f, 5); b.Rod(top, tip, 0.05f, 5);
                        b.Rod(tip, c + new Vector3(0, 0.3f, dz * 0.9f), 0.015f, 3, false);
                    }
                    b.SetSlot("Main");
                }

            // ---- direkler + seren + gabya + çarmıhlar
            Color mastCol = Pal.Mix(Pal.Gold, Pal.WoodLight, 0.45f);
            void Mast(Vector3 top, float baseY, float yard1, float w1, float yard2, float w2, float deckEdgeY, float deckEdgeX)
            {
                Vector3 bs = new Vector3(0, baseY, top.z);
                b.Color = mastCol; b.Rod(bs, top, 0.24f, 8, true, 0.11f);
                b.Color = Pal.Mul(mastCol, 0.85f);
                b.Rod(new Vector3(-w1 * 0.5f, yard1, top.z), new Vector3(w1 * 0.5f, yard1, top.z), 0.09f, 5, true, 0.05f);
                if (w2 > 0f) b.Rod(new Vector3(-w2 * 0.5f, yard2, top.z), new Vector3(w2 * 0.5f, yard2, top.z), 0.07f, 5, true, 0.04f);
                b.Color = Pal.Gold; b.Sphere(top + Vector3.up * 0.12f, 0.17f, 6, 4);
                b.SetSlot("Metal"); b.Color = Pal.MetalDark;
                float sy = Mathf.Lerp(baseY, top.y, 0.72f);
                for (int s = -1; s <= 1; s += 2)
                    foreach (float dz in new[] { -0.6f, -1.9f, -3.2f })
                        b.Rod(new Vector3(0, sy, top.z), new Vector3(s * deckEdgeX, deckEdgeY, top.z + dz), 0.03f, 3, false);
                b.SetSlot("Main");
            }
            Mast(ForeTop, SheerZ(ForeTop.z), 17.2f, 6.4f, 0f, 0f, SheerZ(ForeTop.z) + 0.1f, HullX(ForeTop.z - 1.9f, 4.3f) - 0.15f);
            Mast(MainTop, BoatDeck, 19.5f, 7.6f, 15.6f, 5.2f, BoatDeck, 3.3f);
            Mast(MizzenTop, DeckA, 15.0f, 5.2f, 0f, 0f, DeckA + 0.1f, HullX(MizzenTop.z - 1.9f, 4.2f) - 0.15f);
            // gözcü sepeti (fore)
            b.Color = Pal.Mix(Pal.WoodDark, mastCol, 0.3f); b.Tube(new Vector3(0, 14.2f, ForeTop.z), 0.62f, 0.62f, 0.52f, 0.52f, 0.7f, 10);
            b.Cylinder(new Vector3(0, 14.15f, ForeTop.z), 0.62f, 0.62f, 0.08f, 10);
            // cunda + sancak gönderi
            b.Color = Pal.Mix(Pal.WoodLight, Pal.LhWhite, 0.3f);
            b.Rod(new Vector3(0, SheerZ(JackTop.z) - 0.1f, JackTop.z), JackTop, 0.09f, 6, true, 0.05f);
            b.Rod(new Vector3(0, DeckA + 0.05f, EnsignTop.z), EnsignTop, 0.1f, 6, true, 0.06f);
            b.Color = Pal.Gold; b.Sphere(JackTop + Vector3.up * 0.1f, 0.12f, 6, 4); b.Sphere(EnsignTop + Vector3.up * 0.1f, 0.13f, 6, 4);
            // ana stay'ler (düz, ince)
            b.SetSlot("Metal"); b.Color = Pal.MetalDark;
            b.Rod(ForeTop + Vector3.down * 0.3f, new Vector3(0, 6.0f, 22.9f), 0.03f, 3, false);
            b.Rod(ForeTop + Vector3.down * 0.4f, MainTop + Vector3.down * 0.6f, 0.03f, 3, false);
            b.Rod(MainTop + Vector3.down * 0.6f, MizzenTop + Vector3.down * 0.4f, 0.03f, 3, false);
            b.Rod(MizzenTop + Vector3.down * 0.4f, new Vector3(0, 4.4f, -22.9f), 0.03f, 3, false);
            b.SetSlot("Main");

            // ---- bayraklarla donanma: pruva → fore → main → mizzen → kıç (ampullü)
            Color ropeCol = Pal.Mix(Pal.Rope, Pal.WoodDark, 0.35f);
            Bunting(b, JackTop, ForeTop + Vector3.down * 0.15f, 0.7f, 0.78f, 0.55f, 0.72f, 0.025f, 0.15f, 0, ropeCol);
            Bunting(b, ForeTop + Vector3.down * 0.15f, MainTop + Vector3.down * 0.2f, 1.7f, 0.78f, 0.55f, 0.72f, 0.025f, 0.15f, 2, ropeCol);
            Bunting(b, MainTop + Vector3.down * 0.2f, MizzenTop + Vector3.down * 0.15f, 1.3f, 0.78f, 0.55f, 0.72f, 0.025f, 0.15f, 4, ropeCol);
            Bunting(b, MizzenTop + Vector3.down * 0.15f, EnsignTop, 0.6f, 0.78f, 0.55f, 0.72f, 0.025f, 0.15f, 1, ropeCol);
            // seren uçlarından küpeşteye yan diziler (silüete "üçgen" donanma)
            for (int s = -1; s <= 1; s += 2)
            {
                Bunting(b, new Vector3(s * 3.1f, 17.2f, ForeTop.z), new Vector3(s * (HullX(19.5f, 4.6f) - 0.1f), SheerZ(19.5f) + 0.05f, 19.5f), 0.5f, 0.8f, 0.5f, 0.66f, 0.022f, 0.14f, 3 + s, ropeCol);
                Bunting(b, new Vector3(s * 2.5f, 15f, MizzenTop.z), new Vector3(s * (HullX(-21.6f, 4.3f) - 0.1f), DeckA + 0.05f, -21.6f), 0.4f, 0.8f, 0.5f, 0.66f, 0.022f, 0.14f, 5 + s, ropeCol);
            }

            // ---- bayraklar (aft'a, -Z yönüne uçar)
            Flag(b, EnsignTop + Vector3.down * 0.15f, Vector3.back, 3.0f, 1.9f, 8, 3, (u, v) => u < 0.32f && v < 0.5f ? Pal.ClothBlue : (v < 0.34f || v > 0.66f ? Pal.LhRed : Pal.LhWhite), 0.28f);
            Flag(b, MainTop + Vector3.down * 0.05f, Vector3.back, 2.4f, 1.5f, 6, 4, (u, v) => Mathf.Abs(u - 0.5f) * 1.6f + Mathf.Abs(v - 0.5f) < 0.36f ? Pal.LhWhite : Pal.ClothBlue, 0.22f);
            Flag(b, ForeTop + Vector3.down * 0.05f, Vector3.back, 5.2f, 0.75f, 10, 1, (u, v) => u < 0.18f ? Pal.LhWhite : Pal.ClothRed, 0.35f, 0.9f);
            Flag(b, MizzenTop + Vector3.down * 0.05f, Vector3.back, 4.2f, 0.65f, 9, 1, (u, v) => u < 0.18f ? Pal.LhWhite : Pal.ClothRed, 0.3f, 0.9f);
            Flag(b, JackTop + Vector3.down * 0.1f, Vector3.back, 1.3f, 0.85f, 4, 3, (u, v) => (Mathf.Abs(v - 0.5f) < 0.17f || Mathf.Abs(u - 0.35f) < 0.1f) ? Pal.LhWhite : Pal.LhRed, 0.1f);

            // ---- pruva projektörü (kaide, çatal, tambur, pirinç halka) — cam ayrı "Lamp" yüzü
            {
                float dz = SpotFront.z - 0.75f, gy = SheerZ(dz);
                b.Color = roof; b.Cylinder(new Vector3(0, gy - 0.05f, dz), 1.35f, 1.35f, 0.22f, 12);
                b.SetSlot("Metal"); b.Color = Pal.LhWhite * 0.92f;
                for (int k = 0; k < 10; k++) { float a = k * 36f * Mathf.Deg2Rad; b.Rod(new Vector3(Mathf.Cos(a) * 1.28f, gy + 0.15f, dz + Mathf.Sin(a) * 1.28f), new Vector3(Mathf.Cos(a) * 1.28f, gy + 0.95f, dz + Mathf.Sin(a) * 1.28f), 0.035f, 4); }
                b.Push(); b.Translate(0, gy + 0.95f, dz); b.Torus(Vector3.zero, 1.28f, 0.04f, 16, 3); b.Pop();
                b.Color = Pal.MetalDark; b.Cylinder(new Vector3(0, gy + 0.15f, dz), 0.34f, 0.28f, SpotFront.y - 0.85f - gy, 8);
                b.Color = Pal.Iron;
                foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.86f, SpotFront.y - 0.35f, dz), new Vector3(0.1f, 1.05f, 0.4f));
                b.Box(new Vector3(0, SpotFront.y - 0.9f, dz), new Vector3(1.82f, 0.12f, 0.4f));
                b.Push(); b.Translate(0, SpotFront.y, dz); b.Rotate(90f, 0, 0);   // tambur ekseni +Z
                b.Color = Pal.Mix(Pal.LhWhite, Pal.Steel, 0.3f); b.Cylinder(new Vector3(0, -0.75f, 0), 0.62f, 0.76f, 1.45f, 14);
                b.Color = Pal.MetalDark; b.Cylinder(new Vector3(0, -0.98f, 0), 0.36f, 0.62f, 0.24f, 12);
                b.Color = Pal.Brass; b.Torus(new Vector3(0, 0.72f, 0), 0.74f, 0.07f, 16, 4);
                b.Pop();
                b.SetSlot("Lamp"); b.Color = Pal.Mix(Pal.White, Pal.Glow, 0.35f);
                b.Push(); b.Translate(0, SpotFront.y, dz); b.Rotate(90f, 0, 0); b.Cylinder(new Vector3(0, 0.66f, 0), 0.66f, 0.66f, 0.06f, 14); b.Pop();
                b.SetSlot("Main");
            }

            // ---- seyir fenerleri + direk tepe lambaları
            b.SetSlot("NavRed"); b.Color = Color.white; b.Box(new Vector3(-4.66f, BoatDeck + 1.35f, 7.55f), new Vector3(0.36f, 0.36f, 0.36f));
            b.SetSlot("NavGreen"); b.Color = Color.white; b.Box(new Vector3(4.66f, BoatDeck + 1.35f, 7.55f), new Vector3(0.36f, 0.36f, 0.36f));
            b.SetSlot("Lamp"); b.Color = Pal.White;
            b.Sphere(ForeTop + new Vector3(0, -1.2f, 0.25f), 0.3f, 6, 4);
            b.Sphere(MainTop + new Vector3(0, -1.6f, 0.25f), 0.3f, 6, 4);
            b.Sphere(MizzenTop + new Vector3(0, -1.0f, 0.25f), 0.26f, 6, 4);
            b.Sphere(new Vector3(0, DeckA + 1.0f, -22.8f), 0.26f, 6, 4);
            // güverte boyunca ampul dizisi (A güvertesi saçağı, iki yanda) — gece silüeti
            b.Color = Pal.Glow;
            for (int s = -1; s <= 1; s += 2) for (float z = -14.8f; z <= 8.81f; z += 0.6f) b.Sphere(new Vector3(s * 3.96f, DeckATop - 0.05f, z), 0.09f, 5, 3);
            b.SetSlot("Main");

            b.Pop();
            b.Offset(new Vector3(0, -WaterU * S, 0));
            Models.Save(b, StationAnchors.FlagshipVisualName, "Creatures", false, 180f, 1.2f);
        }

        // ================================================================== FİNAL SÜSÜ — iskele (iskele yereli: kara ucu, deck y=0, -Z denize)
        static readonly Color DecorRope = Pal.Mix(Pal.Rope, Pal.WoodDark, 0.3f);
        static void Pole(MeshBuilder b, Vector3 basePt, float top)
        {
            b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodLight, Pal.LhWhite, 0.25f), 0.05f);
            b.Rod(basePt + Vector3.down * 0.55f, new Vector3(basePt.x, top, basePt.z), 0.055f, 6, true, 0.04f);
            b.Color = Pal.Brass; b.Sphere(new Vector3(basePt.x, top + 0.05f, basePt.z), 0.075f, 6, 4);
            b.Color = Pal.Rope;
            foreach (float y in new[] { -0.3f, 0.12f }) b.Torus(basePt + Vector3.up * y, 0.075f, 0.022f, 8, 3);
            // küçük kırmızı-beyaz kurdele (direk başı)
            b.SetSlot("DoubleSided"); b.Color = Pal.LhRed;
            Vector3 t = new Vector3(basePt.x, top - 0.1f, basePt.z);
            b.Tri(t, t + new Vector3(0.04f, -0.45f, 0.06f), t + new Vector3(-0.05f, -0.38f, -0.02f));
            b.Color = Pal.LhWhite; b.Tri(t, t + new Vector3(-0.06f, -0.5f, 0.02f), t + new Vector3(0.02f, -0.42f, -0.07f));
            b.SetSlot("Main");
        }

        static float s_PoleTop = 3.05f;
        static Vector3[] DockPoles(int side)
        {
            float px = DockSpec.Width * 0.5f + 0.13f, L = DockSpec.Length, pd = DockSpec.PlatformDepth, ex = DockSpec.PlatformHalfWidth + 0.1f;
            return new[] { new Vector3(side * px, 0f, -0.4f), new Vector3(side * px, 0f, -7.9f), new Vector3(side * px, 0f, -L + pd + 1.3f), new Vector3(side * ex, 0f, -L + pd), new Vector3(side * ex, 0f, -L + 0.15f) };
        }

        static void DockDecor()
        {
            var b = new MeshBuilder(6201) { Jitter = 0.04f };
            b.SetSlot("Main");
            var left = DockPoles(-1); var right = DockPoles(1);
            foreach (var p in left) Pole(b, p, s_PoleTop);
            foreach (var p in right) Pole(b, p, s_PoleTop);
            Vector3 T(Vector3 p) => new Vector3(p.x, s_PoleTop - 0.12f, p.z);
            int seed = 0;
            for (int i = 0; i < left.Length - 1; i++)
            {
                Bunting(b, T(left[i]), T(left[i + 1]), 0.42f, 0.52f, 0.3f, 0.4f, 0.012f, 0.045f, seed++, DecorRope);
                Bunting(b, T(right[i]), T(right[i + 1]), 0.42f, 0.52f, 0.3f, 0.4f, 0.012f, 0.045f, seed++, DecorRope);
            }
            // karşıdan karşıya: giriş kemeri, platform başı, iskele ucu
            Bunting(b, T(left[0]) + Vector3.up * 0.08f, T(right[0]) + Vector3.up * 0.08f, 0.25f, 0.42f, 0.3f, 0.42f, 0.012f, 0.045f, 3, DecorRope);
            Bunting(b, T(left[3]), T(right[3]), 0.5f, 0.52f, 0.3f, 0.4f, 0.012f, 0.045f, 5, DecorRope);
            Bunting(b, T(left[4]), T(right[4]), 0.5f, 0.52f, 0.3f, 0.4f, 0.012f, 0.045f, 6, DecorRope);
            // giriş kemeri tepesinde küçük çelenk
            Wreath(b, new Vector3(0, s_PoleTop - 0.45f, -0.4f), 0.32f, 0.07f, Vector3.forward);
            Models.Save(b, StationAnchors.FinalDecorDockName, "Props", false, 180f, 0.3f);
        }

        /// <summary>Yuvarlak çam çelengi (normal = yüz yönü), altta kırmızı fiyonk + kurdele uçları.</summary>
        static void Wreath(MeshBuilder b, Vector3 c, float r, float blob, Vector3 normal)
        {
            Quaternion q = Quaternion.LookRotation(normal, Vector3.up);
            int n = Mathf.Max(12, Mathf.RoundToInt(r * 2f * Mathf.PI / (blob * 0.9f)));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector3 p = c + q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                b.Color = GenUtil.Vary(b, i % 3 == 0 ? Pal.Pine : Pal.PineDark, 0.08f);
                b.Icosphere(p, Vector3.one * blob * b.Rand(1.0f, 1.3f), 0);
                if (i % 4 == 1) { b.Color = Pal.Berry; b.Sphere(p + q * new Vector3(0, 0, blob * 0.9f), blob * 0.35f, 5, 3); }
            }
            // fiyonk (alt)
            Vector3 k = c + q * new Vector3(0, -r, blob * 0.9f);
            b.Color = Pal.ClothRed;
            b.Push(); b.Translate(k); b.Rotate(q);
            b.Box(Vector3.zero, new Vector3(blob * 1.1f, blob * 1.1f, blob * 0.7f));
            b.SetSlot("DoubleSided");
            float w = r * 0.55f;
            b.Tri(Vector3.zero, new Vector3(-w, w * 0.45f, 0), new Vector3(-w, -w * 0.45f, 0));
            b.Tri(Vector3.zero, new Vector3(w, -w * 0.45f, 0), new Vector3(w, w * 0.45f, 0));
            b.Tri(Vector3.zero, new Vector3(-w * 0.45f, -w * 1.3f, 0.01f), new Vector3(-w * 0.15f, -w * 1.2f, 0.01f));
            b.Tri(Vector3.zero, new Vector3(w * 0.15f, -w * 1.2f, 0.01f), new Vector3(w * 0.45f, -w * 1.3f, 0.01f));
            b.SetSlot("Main");
            b.Pop();
        }

        // ================================================================== FİNAL SÜSÜ — fener (fener yereli: kule tabanı ortası, kapı -Z)
        static readonly float[] DressAngles = { 45f, 135f, 225f, 315f };
        static float s_LhR(int i) => 13f;
        static Vector3 DressGround(int i)
        {
            Vector3 lb = IslandAnchors.LighthouseBase;
            float a = DressAngles[i] * Mathf.Deg2Rad; Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (float r = s_LhR(i); r > 7f; r -= 0.5f)
            {
                Vector3 w = lb + dir * r;
                float gy = IslandShape.MeshHeight(w.x, w.z) - lb.y;
                if (gy > -1.2f) return new Vector3(dir.x * r, gy, dir.z * r);
            }
            return new Vector3(dir.x * 7f, 0f, dir.z * 7f);
        }

        static void LighthouseDecor()
        {
            var b = new MeshBuilder(6301) { Jitter = 0.04f };
            b.SetSlot("Main");
            float railY = LighthouseSpec.DeckTop + LighthouseSpec.RailHeight - 0.02f, rr = LighthouseSpec.RailRadius + 0.07f;
            int posts = 16;
            Vector3 RP(float deg) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * rr, railY, Mathf.Sin(a) * rr); }
            // balkon çelengi: korkuluk boyunca sarkık çam kolu + ampuller + her direkte kırmızı fiyonk
            for (int k = 0; k < posts; k++)
            {
                float a0 = k * 360f / posts + 11.25f, a1 = (k + 1) * 360f / posts + 11.25f;
                Vector3 p0 = RP(a0), p1 = RP(a1);
                int n = 14;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    Vector3 h = Vector3.Lerp(p0, p1, t); h.y = 0f; h = h.normalized;   // yatay dış normal
                    Vector3 p = h * rr + Vector3.up * (railY - 0.42f * 4f * t * (1f - t));
                    b.Color = GenUtil.Vary(b, i % 3 == 0 ? Pal.Pine : Pal.PineDark, 0.08f);
                    b.Icosphere(p, Vector3.one * b.Rand(0.085f, 0.12f), 0);
                    if (i % 3 == 2) { b.SetSlot("Lamp"); b.Color = Pal.Glow; b.Sphere(p + h * 0.11f + Vector3.down * 0.05f, 0.055f, 5, 3); b.SetSlot("Main"); }
                }
                // fiyonk
                Vector3 nrm = new Vector3(p0.x, 0, p0.z).normalized; Vector3 bp = p0 + nrm * 0.12f;
                b.Color = Pal.ClothRed;
                b.Push(); b.Translate(bp); b.Rotate(Quaternion.LookRotation(nrm, Vector3.up));
                b.Box(Vector3.zero, new Vector3(0.09f, 0.09f, 0.06f));
                b.SetSlot("DoubleSided");
                b.Tri(Vector3.zero, new Vector3(-0.2f, 0.09f, 0), new Vector3(-0.2f, -0.09f, 0));
                b.Tri(Vector3.zero, new Vector3(0.2f, -0.09f, 0), new Vector3(0.2f, 0.09f, 0));
                b.Tri(Vector3.zero, new Vector3(-0.1f, -0.42f, 0.01f), new Vector3(-0.02f, -0.4f, 0.01f));
                b.Tri(Vector3.zero, new Vector3(0.02f, -0.4f, 0.01f), new Vector3(0.1f, -0.42f, 0.01f));
                b.SetSlot("Main");
                b.Pop();
            }
            // balkondan yere 4 bayrak dizisi (köşegenler; kapı -Z'yi kesmez) + yer kazıkları
            for (int i = 0; i < DressAngles.Length; i++)
            {
                Vector3 top = RP(DressAngles[i]) + Vector3.up * 0.04f, g = DressGround(i);
                Vector3 stake = g + Vector3.up * 0.45f;
                Bunting(b, top, stake, 1.1f, 0.78f, 0.45f, 0.6f, 0.016f, 0.07f, i * 2, DecorRope);
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.Rod(g + Vector3.down * 0.3f, stake + Vector3.up * 0.05f, 0.05f, 5, true, 0.035f);
                b.Color = GenUtil.Vary(b, Pal.StoneDark, 0.08f); b.Icosphere(g + new Vector3(0.12f, 0.02f, 0.1f), new Vector3(0.2f, 0.12f, 0.17f), 1);
            }
            // kapı üstünde çelenk (kule yüzeyine yaslı)
            float wy = LighthouseSpec.PlinthHeight + LighthouseSpec.DoorHeight + 1.4f;   // kapı saçağının üstünde kalsın
            float tr = Mathf.Lerp(LighthouseSpec.TowerBaseRadius, LighthouseSpec.TowerTopRadius, (wy - LighthouseSpec.PlinthHeight) / (LighthouseSpec.TowerTop - LighthouseSpec.PlinthHeight));
            Wreath(b, new Vector3(0, wy, -tr - 0.16f), 0.55f, 0.11f, Vector3.back);
            Models.Save(b, StationAnchors.FinalDecorLighthouseName, "Props", false, 180f, 0.3f);
        }

        // ================================================================== PREFAB'LAR
        public static void BuildPrefabs()
        {
            string vis = ArtIO.EnvPrefabRoot + "/Visual";
            ArtIO.EnsureFolder(vis);
            // ---- AMİRAL GEMİSİ (Ship_Visual sözleşmesi: ilk çocuk Hull, DeckLight)
            {
                var root = new GameObject(StationAnchors.FlagshipVisualName);
                var hull = ArtPrefabs.MeshObject(StationAnchors.FlagshipHullName, Models.Get(StationAnchors.FlagshipVisualName), root.transform);
                hull.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                Color warm = new Color(1f, 0.75f, 0.45f);
                ArtPrefabs.AddLight(root.transform, StationAnchors.FlagshipDeckLightName, U(new Vector3(0, 11.5f, -6f)), LightType.Point, warm, 8f, 40f);
                ArtPrefabs.AddLight(root.transform, StationAnchors.FlagshipDeckLightForeName, U(new Vector3(0, 9.5f, 11f)), LightType.Point, warm, 5f, 26f);
                // pruva projektörü: ışık + hacim konisi (hafif aşağı, ileri)
                var spot = ArtPrefabs.AddLight(root.transform, StationAnchors.FlagshipSpotlightName, U(SpotFront + new Vector3(0, 0, 0.1f)), LightType.Spot, new Color(1f, 0.92f, 0.75f), 40f, 120f);
                spot.spotAngle = 16f; spot.innerSpotAngle = 6f;
                spot.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
                var beam = ArtPrefabs.MeshObject(StationAnchors.FlagshipBeamName, Models.Get("Beam_Cone"), root.transform);
                var br = beam.GetComponent<MeshRenderer>();
                br.sharedMaterial = ArtMaterials.Get("Mat_LightBeam"); br.shadowCastingMode = ShadowCastingMode.Off; br.receiveShadows = false;
                beam.transform.localPosition = U(SpotFront + new Vector3(0, 0, 0.05f));
                beam.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
                beam.transform.localScale = new Vector3(4.2f, 4.2f, 52f);
                // boş noktalar
                void Pt(string n, Vector3 u) { var g = new GameObject(n); g.transform.SetParent(root.transform, false); g.transform.localPosition = U(u); }
                Pt(StationAnchors.FlagshipSmokeForeName, FunnelTop(0) + Vector3.up * 0.1f);
                Pt(StationAnchors.FlagshipSmokeAftName, FunnelTop(1) + Vector3.up * 0.1f);
                Pt(StationAnchors.FlagshipMastTopNames[0], ForeTop + Vector3.up * 0.3f);
                Pt(StationAnchors.FlagshipMastTopNames[1], MainTop + Vector3.up * 0.3f);
                Pt(StationAnchors.FlagshipMastTopNames[2], MizzenTop + Vector3.up * 0.3f);
                Pt(StationAnchors.FlagshipBowName, new Vector3(0, Sheer(1f), L * 0.5f));
                Pt(StationAnchors.FlagshipSternName, new Vector3(0, Sheer(0f), -L * 0.5f));
                ArtPrefabs.All[root.name] = ArtIO.SavePrefab(root, vis);
            }
            // ---- FİNAL SÜSÜ (kök dünya orijininde; çocuklar iskele / fener köklerinde)
            {
                var root = new GameObject(StationAnchors.FinalDecorName);
                var dock = ArtPrefabs.MeshObject(StationAnchors.FinalDecorDockName, Models.Get(StationAnchors.FinalDecorDockName), root.transform);
                dock.transform.localPosition = IslandAnchors.DockStart;
                dock.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var lh = ArtPrefabs.MeshObject(StationAnchors.FinalDecorLighthouseName, Models.Get(StationAnchors.FinalDecorLighthouseName), root.transform);
                lh.transform.localPosition = IslandAnchors.LighthouseBase;
                lh.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                ArtPrefabs.SaveEnv(root, vis);
            }
        }
    }
}
