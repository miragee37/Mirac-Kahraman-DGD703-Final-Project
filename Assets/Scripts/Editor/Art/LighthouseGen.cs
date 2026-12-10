// Deniz feneri: taş kaide, kırmızı-beyaz çizgili konik kule, kapı kasası (kanat DoorsGen'de), pencereler, iç spiral merdiven (yürünebilir rampa
// çarpışması), balkon + korkuluk, camlı lamba odası, kubbe, paratoner ve ayrı dönen mercek mesh'i. Ölçüler LighthouseSpec'ten.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using L = Fener.Visual.LighthouseSpec;

namespace Fener.EditorTools.Art
{
    public static class LighthouseGen
    {
        static float OuterR(float y) => Mathf.Lerp(L.TowerBaseRadius, L.TowerTopRadius, Mathf.InverseLerp(L.PlinthHeight, L.TowerTop, y));
        static float InnerR(float y) => OuterR(y) - L.WallThickness;
        const float DoorAngle = -90f;
        static float SideDeg => 360f / L.TowerSides;
        static float TowerOffset => DoorAngle - SideDeg * 0.5f;

        public static void Build()
        {
            var b = new MeshBuilder(11) { Jitter = 0.03f };
            var c = new MeshBuilder(12);

            BuildPlinth(b, c);
            BuildTower(b, c);
            BuildDoor(b);
            BuildWindows(b);
            BuildStairs(b, c);
            BuildDeck(b, c);
            BuildLampRoom(b, c);

            var info = Models.Save(b, "Lighthouse", "Buildings");
            Models.SaveCollider(info, c);
            BuildLens();
        }

        // ------------------------------------------------------------------ kaide
        static void BuildPlinth(MeshBuilder b, MeshBuilder c)
        {
            b.SetSlot("Main");
            b.Color = Pal.StoneDark;
            b.Cylinder(new Vector3(0, -0.9f, 0), L.PlinthRadius, L.PlinthRadius, 0.9f + L.PlinthHeight, 8, false, true, 22.5f);
            c.Cylinder(new Vector3(0, -0.9f, 0), L.PlinthRadius, L.PlinthRadius, 0.9f + L.PlinthHeight, 8, false, true, 22.5f);
            // taş blok dokusu: kaide yüzünde hafif çıkıntılı bloklar
            for (int side = 0; side < 8; side++)
            {
                float a0 = 22.5f + side * 45f, a1 = a0 + 45f;
                Vector3 p0 = GenUtil.Polar(a0, L.PlinthRadius, 0), p1 = GenUtil.Polar(a1, L.PlinthRadius, 0);
                Vector3 dir = (p1 - p0).normalized;
                Vector3 nrm = GenUtil.Polar((a0 + a1) * 0.5f, 1f, 0f);
                float len = (p1 - p0).magnitude;
                for (int row = 0; row < 2; row++)
                {
                    float y = -0.2f + row * 0.3f;
                    float x = row % 2 == 0 ? 0f : 0.35f;
                    while (x < len - 0.1f)
                    {
                        float w = Mathf.Min(b.Rand(0.6f, 1.1f), len - x);
                        Vector3 center = p0 + dir * (x + w * 0.5f) + nrm * 0.03f + Vector3.up * (y + 0.14f);
                        b.Color = GenUtil.Vary(b, Color.Lerp(Pal.StoneDark, Pal.Stone, b.Rand(0f, 0.6f)), 0.05f);
                        b.Push();
                        b.TRS(center, Quaternion.LookRotation(nrm, Vector3.up), Vector3.one);
                        b.BevelBox(Vector3.zero, new Vector3(w - 0.05f, 0.26f, 0.08f), 0.03f);
                        b.Pop();
                        x += w;
                    }
                }
            }
            // giriş basamağı (güney)
            b.Color = Pal.Stone;
            b.Push(); b.Translate(0, 0, -L.PlinthRadius - 0.35f);
            b.BevelBox(new Vector3(0, 0.1f, 0), new Vector3(2.2f, 0.2f, 0.7f), 0.04f);
            b.Pop();
            // çarpışma: kaideye çıkan rampa
            c.Push(); c.Translate(0, 0, -L.PlinthRadius - 0.2f); c.Rotate(-20f, 0, 0);
            c.Box(new Vector3(0, -0.05f, 0), new Vector3(2.4f, 0.1f, 1.4f));
            c.Pop();
            // iç zemin taş karoları (hafif renk mozaiği)
            for (int ring = 0; ring < 3; ring++)
            {
                float r0 = L.ColumnRadius + ring * 1.1f, r1 = Mathf.Min(InnerR(L.PlinthHeight) + 0.05f, r0 + 1.1f);
                int segs = 8 + ring * 6;
                for (int s = 0; s < segs; s++)
                {
                    b.Color = GenUtil.Vary(b, (s + ring) % 2 == 0 ? Pal.StoneLight : Pal.Stone, 0.04f);
                    GenUtil.Sector(b, r0, r1, s * 360f / segs, (s + 1) * 360f / segs, L.PlinthHeight - 0.02f, L.PlinthHeight + 0.01f, 1, false);
                }
            }
            // kule dibi taş etek
            b.Color = Pal.StoneDark;
            b.Tube(new Vector3(0, L.PlinthHeight, 0), OuterR(L.PlinthHeight) + 0.12f, OuterR(L.PlinthHeight + 0.5f) + 0.12f, OuterR(L.PlinthHeight) - 0.01f, OuterR(L.PlinthHeight + 0.5f) - 0.01f, 0.5f, L.TowerSides, TowerOffset, j => j == 0);
        }

        // ------------------------------------------------------------------ kule
        static void BuildTower(MeshBuilder b, MeshBuilder c)
        {
            float y0 = L.PlinthHeight, y1 = L.TowerTop;
            int bands = 6;
            float bandH = (y1 - y0) / bands;
            Color plaster = Pal.Mix(Pal.Cream, Pal.StoneLight, 0.35f);
            var cuts = new List<float> { y0, y0 + L.DoorHeight };
            for (int i = 1; i <= bands; i++) cuts.Add(y0 + i * bandH);
            cuts.Sort();
            for (int k = 0; k < cuts.Count - 1; k++)
            {
                float a = cuts[k], bb = cuts[k + 1];
                if (bb - a < 0.01f) continue;
                int band = Mathf.Clamp(Mathf.FloorToInt(((a + bb) * 0.5f - y0) / bandH), 0, bands - 1);
                Color outer = band % 2 == 0 ? Pal.LhWhite : Pal.LhRed;
                bool doorBand = bb <= y0 + L.DoorHeight + 0.001f;
                WallRing(b, a, bb, outer, plaster, doorBand);
            }
            // bant araları ince silme (çıkıntı)
            b.Color = Pal.Mix(Pal.LhWhite, Pal.StoneLight, 0.5f);
            for (int i = 1; i < bands; i++)
            {
                float y = y0 + i * bandH;
                b.Tube(new Vector3(0, y - 0.06f, 0), OuterR(y) + 0.06f, OuterR(y) + 0.06f, OuterR(y) - 0.02f, OuterR(y) - 0.02f, 0.12f, L.TowerSides, TowerOffset);
            }
            // çarpışma duvarları
            c.Tube(new Vector3(0, y0, 0), OuterR(y0), OuterR(y0 + L.DoorHeight), InnerR(y0), InnerR(y0 + L.DoorHeight), L.DoorHeight, L.TowerSides, TowerOffset, j => j == 0);
            c.Tube(new Vector3(0, y0 + L.DoorHeight, 0), OuterR(y0 + L.DoorHeight), OuterR(y1), InnerR(y0 + L.DoorHeight), InnerR(y1), y1 - y0 - L.DoorHeight, L.TowerSides, TowerOffset);

            // merkez sütun
            b.Color = plaster;
            b.Cylinder(new Vector3(0, L.PlinthHeight, 0), L.ColumnRadius, L.ColumnRadius, L.DeckTop - L.PlinthHeight, 10, false, false);
            c.Cylinder(new Vector3(0, L.PlinthHeight, 0), L.ColumnRadius, L.ColumnRadius, L.DeckTop - L.PlinthHeight + 0.9f, 10);
            // balkon altı konsollar
            b.Color = Pal.LhRedDark;
            for (int i = 0; i < 16; i++)
            {
                float ang = TowerOffset + (i + 0.5f) * SideDeg;
                Vector3 dir = GenUtil.Polar(ang, 1f, 0f);
                Vector3 tangent = GenUtil.Polar(ang + 90f, 1f, 0f);
                float rOut = OuterR(L.TowerTop) * Mathf.Cos(SideDeg * 0.5f * Mathf.Deg2Rad) - 0.05f;
                b.Push();
                // yerel X = radyal, Y = yukarı, Z = teğet
                b.TRS(dir * rOut + Vector3.up * (L.TowerTop - 0.55f), Quaternion.LookRotation(tangent, Vector3.up), Vector3.one);
                var prof = new List<Vector2> { new Vector2(0f, -0.6f), new Vector2(0.25f, -0.35f), new Vector2(0.7f, 0.05f), new Vector2(1.45f, 0.35f), new Vector2(1.45f, 0.55f), new Vector2(0f, 0.55f) };
                b.Extrude(prof, 0.22f);
                b.Pop();
            }
        }

        static List<Vector2> ConvertProfile(List<Vector2> p)
        {
            // (radyal, y) -> extrude XY düzlemi: x = -radyal (Rotate 90 sonrası +Z'ye eşlenir)
            var r = new List<Vector2>();
            foreach (var v in p) r.Add(new Vector2(-v.x, v.y));
            return r;
        }

        static void WallRing(MeshBuilder b, float ya, float yb, Color outer, Color inner, bool doorGap)
        {
            int n = L.TowerSides;
            for (int j = 0; j < n; j++)
            {
                if (doorGap && j == 0) continue;
                float a0 = TowerOffset + j * SideDeg, a1 = a0 + SideDeg;
                Vector3 mid = GenUtil.Polar((a0 + a1) * 0.5f, 1f, 0f);
                Vector3 ob0 = GenUtil.Polar(a0, OuterR(ya), ya), ob1 = GenUtil.Polar(a1, OuterR(ya), ya);
                Vector3 ot0 = GenUtil.Polar(a0, OuterR(yb), yb), ot1 = GenUtil.Polar(a1, OuterR(yb), yb);
                Vector3 ib0 = GenUtil.Polar(a0, InnerR(ya), ya), ib1 = GenUtil.Polar(a1, InnerR(ya), ya);
                Vector3 it0 = GenUtil.Polar(a0, InnerR(yb), yb), it1 = GenUtil.Polar(a1, InnerR(yb), yb);
                b.Color = outer; b.QuadOut(ob0, ob1, ot1, ot0, mid);
                b.Color = inner; b.QuadOut(ib0, it0, it1, ib1, -mid);
                if (doorGap)
                {
                    b.Color = Pal.StoneLight;
                    if (j == 1) b.QuadOut(ob0, ot0, it0, ib0, GenUtil.Polar(a0 - 90f, 1f, 0f));
                    if (j == n - 1) b.QuadOut(ob1, ib1, it1, ot1, GenUtil.Polar(a1 + 90f, 1f, 0f));
                }
            }
            if (yb >= L.TowerTop - 0.001f)
            {
                b.Color = Pal.StoneDark;
                for (int j = 0; j < n; j++)
                {
                    float a0 = TowerOffset + j * SideDeg, a1 = a0 + SideDeg;
                    b.QuadOut(GenUtil.Polar(a0, OuterR(yb), yb), GenUtil.Polar(a1, OuterR(yb), yb), GenUtil.Polar(a1, InnerR(yb), yb), GenUtil.Polar(a0, InnerR(yb), yb), Vector3.up);
                }
            }
        }

        // ------------------------------------------------------------------ kapı
        static void BuildDoor(MeshBuilder b)
        {
            float y0 = L.PlinthHeight;
            float r = OuterR(y0) + 0.05f;
            float halfW = Mathf.Sin(SideDeg * 0.5f * Mathf.Deg2Rad) * OuterR(y0);
            Vector3 front = GenUtil.Polar(DoorAngle, 1f, 0f);
            Vector3 right = Vector3.Cross(Vector3.up, front).normalized;
            Vector3 basePos = front * (Mathf.Cos(SideDeg * 0.5f * Mathf.Deg2Rad) * OuterR(y0)) + Vector3.up * y0;
            // taş kasa
            b.SetSlot("Main");
            b.Color = Pal.StoneLight;
            b.Push();
            b.TRS(basePos, Quaternion.LookRotation(front, Vector3.up), Vector3.one);
            b.BevelBox(new Vector3(-halfW - 0.12f, L.DoorHeight * 0.5f, 0.05f), new Vector3(0.28f, L.DoorHeight + 0.1f, 0.25f), 0.04f);
            b.BevelBox(new Vector3(halfW + 0.12f, L.DoorHeight * 0.5f, 0.05f), new Vector3(0.28f, L.DoorHeight + 0.1f, 0.25f), 0.04f);
            b.BevelBox(new Vector3(0, L.DoorHeight + 0.15f, 0.05f), new Vector3(halfW * 2 + 0.6f, 0.32f, 0.3f), 0.05f);
            // kilit taşı
            b.Color = Pal.Stone;
            b.BevelBox(new Vector3(0, L.DoorHeight + 0.2f, 0.12f), new Vector3(0.3f, 0.42f, 0.25f), 0.04f);
            // kapı üstü küçük saçak
            b.Color = Pal.LhRedDark;
            // [A-liste] saçak havada duruyordu: arka kenarı kulenin (yukarı doğru içe eğilen) duvarına değmiyor, kilit taşının
            // 0.2 m üstünde süzülüyordu. Şimdi arka kenar duvarın içine gömülü, alt yüzü kilit taşına yakın, iki dökme demir konsolla taşınır.
            // (yerel +Z = dışarı; Rotate(+18) ön kenarı aşağı indirir: yağmur duvardan dışarı akar)
            b.Push(); b.Translate(0, L.DoorHeight + 0.5f, 0.25f); b.Rotate(18f, 0, 0);
            b.BevelBox(Vector3.zero, new Vector3(halfW * 2 + 0.9f, 0.08f, 1.0f), 0.02f);
            b.Pop();
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2)
            {
                float bx = s * (halfW + 0.3f);
                b.Plank(new Vector3(bx, L.DoorHeight - 0.05f, -0.2f), new Vector3(bx, L.DoorHeight + 0.37f, 0.5f), 0.05f, 0.04f, Vector3.right);
                b.Plank(new Vector3(bx, L.DoorHeight + 0.6f, -0.2f), new Vector3(bx, L.DoorHeight + 0.38f, 0.5f), 0.05f, 0.04f, Vector3.right);
            }
            // [Kapılar] kanat artık ayrı menteşeli mesh (DoorsGen "Door_Lighthouse" + HingedDoor)
            b.Pop();
        }

        // ------------------------------------------------------------------ pencereler
        static void BuildWindows(MeshBuilder b)
        {
            var wins = new (float ang, float y)[] { (DoorAngle + 135f, 5.6f), (DoorAngle - 120f, 9.4f), (DoorAngle + 45f, 12.8f), (DoorAngle + 180f, 16.2f), (DoorAngle - 45f, 18.9f), (DoorAngle, 7.2f) };
            foreach (var (ang, y) in wins)
            {
                // en yakın yüz ortasına hizala
                float sideIdx = Mathf.Round((ang - TowerOffset - SideDeg * 0.5f) / SideDeg);
                float a = TowerOffset + (sideIdx + 0.5f) * SideDeg;
                Vector3 n = GenUtil.Polar(a, 1f, 0f);
                float apothem = Mathf.Cos(SideDeg * 0.5f * Mathf.Deg2Rad);
                Vector3 pos = n * (OuterR(y) * apothem) + Vector3.up * y;
                Vector3 posIn = n * (InnerR(y) * apothem) + Vector3.up * y;
                float tilt = Mathf.Atan2(L.TowerBaseRadius - L.TowerTopRadius, L.TowerTop - L.PlinthHeight) * Mathf.Rad2Deg;
                b.Push();
                b.TRS(pos, Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(-tilt, 0, 0), Vector3.one);
                b.SetSlot("Main");
                b.Color = Pal.MetalDark;
                b.BevelBox(new Vector3(0, 0, 0.02f), new Vector3(0.78f, 1.08f, 0.12f), 0.03f);
                b.Color = Pal.StoneLight;
                b.BevelBox(new Vector3(0, -0.6f, 0.09f), new Vector3(0.95f, 0.1f, 0.26f), 0.03f); // denizlik
                b.BevelBox(new Vector3(0, 0.6f, 0.06f), new Vector3(0.9f, 0.12f, 0.18f), 0.03f);
                // [LEFTOVERS] opak sarı ışıklı cam yerine koyu cam; sıcaklık kulenin iç lambalarına (y≈3.5 r7, y≈14 r8) uzaklıkla
                float glow = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(y - 3.5f) / 7f), Mathf.Clamp01(1f - Mathf.Abs(y - 14f) / 8f));
                GenUtil.DarkGlassPane(b, new Vector3(0, 0, 0.085f), 0.6f, 0.9f, 0.02f, glow * 0.85f);
                b.Color = Pal.MetalDark;
                b.Box(new Vector3(0, 0, 0.1f), new Vector3(0.05f, 0.92f, 0.02f));
                b.Box(new Vector3(0, 0.05f, 0.1f), new Vector3(0.62f, 0.05f, 0.02f));
                b.Pop();
                // içeriden koyu cam
                b.Push();
                b.TRS(posIn, Quaternion.LookRotation(-n, Vector3.up), Vector3.one);
                b.Color = Pal.Mix(Pal.ClothBlue, Pal.Black, 0.5f);
                b.Box(new Vector3(0, 0, 0.012f), new Vector3(0.6f, 0.9f, 0.02f));
                b.Color = Pal.WoodDark;
                b.BevelBox(new Vector3(0, -0.5f, 0.06f), new Vector3(0.8f, 0.07f, 0.14f), 0.02f);
                b.Pop();
            }
        }

        // ------------------------------------------------------------------ merdiven
        public static int StairSteps => Mathf.RoundToInt(L.StairRise / 0.21f);

        static void BuildStairs(MeshBuilder b, MeshBuilder c)
        {
            int n = StairSteps;
            float dA = L.StairTurns * 360f / n;
            float dy = L.StairRise / n;
            b.SetSlot("Main");
            for (int i = 0; i < n; i++)
            {
                float a0 = L.StairStartAngle + i * dA, a1 = a0 + dA + 0.6f;
                float top = L.PlinthHeight + (i + 0.5f) / n * L.StairRise;
                float rOut = InnerR(top) - 0.02f;
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.05f);
                GenUtil.Sector(b, L.ColumnRadius - 0.02f, rOut, a0, a1, top - 0.09f, top, 2);
                // basamak altı demir konsol
                b.Color = Pal.MetalDark;
                float am = (a0 + a1) * 0.5f;
                Vector3 p0 = GenUtil.Polar(am, L.ColumnRadius, top - 0.09f), p1 = GenUtil.Polar(am, rOut - 0.05f, top - 0.09f);
                b.Plank(p0 + Vector3.down * 0.04f, p1 + Vector3.down * 0.02f, 0.05f, 0.06f, Vector3.up);
            }
            // sütun tarafı küpeşte (helis)
            b.Color = Pal.Brass;
            float railR = L.ColumnRadius + 0.13f;
            int railSeg = n * 2;
            Vector3 prev = Vector3.zero;
            for (int k = 0; k <= railSeg; k++)
            {
                float t = k / (float)railSeg;
                float ang = L.StairStartAngle + t * L.StairTurns * 360f;
                float y = L.PlinthHeight + t * L.StairRise + 0.85f;
                Vector3 p = GenUtil.Polar(ang, railR, y);
                if (k > 0) b.Rod(prev, p, 0.025f, 5, false);
                prev = p;
                if (k % 4 == 0 && k < railSeg)
                {
                    b.Color = Pal.MetalDark;
                    b.Rod(GenUtil.Polar(ang, railR, y - 0.85f), p, 0.016f, 4, false);
                    b.Color = Pal.Brass;
                }
            }
            // çarpışma: basamak burunlarından geçen helis rampa (+ altında kalınlık)
            int seg = n * 2;
            float start = L.StairStartAngle;
            for (int k = 0; k < seg; k++)
            {
                float t0 = k / (float)seg, t1 = (k + 1) / (float)seg;
                float aa = start + t0 * L.StairTurns * 360f, ab = start + t1 * L.StairTurns * 360f;
                float ya = L.PlinthHeight + t0 * L.StairRise, yb = L.PlinthHeight + t1 * L.StairRise;
                float ra = InnerR(ya) - 0.02f, rb = InnerR(yb) - 0.02f;
                Vector3 i0 = GenUtil.Polar(aa, L.ColumnRadius, ya), o0 = GenUtil.Polar(aa, ra, ya);
                Vector3 i1 = GenUtil.Polar(ab, L.ColumnRadius, yb), o1 = GenUtil.Polar(ab, rb, yb);
                c.QuadOut(i0, i1, o1, o0, Vector3.up);
                c.QuadOut(i0 + Vector3.down * 0.15f, o0 + Vector3.down * 0.15f, o1 + Vector3.down * 0.15f, i1 + Vector3.down * 0.15f, Vector3.down);
            }

            // [LEFTOVERS] Son kat: sütun dibindeki iç şeritte döşeme kenarı + mercek kaidesi/korkuluğu (r ≤ 1.12) kafaya geliyordu.
            // Son ~yarım turda iç şeride ikinci küpeşte + ince duvar collider'ı: oyuncu dış şeritten (r ≥ ~1.55) çıkar, tavana değmez.
            float wallR = 1.12f, wallStart = L.StairEndAngle - L.StairHoleSpan - 30f;
            float StairY(float ang) => L.PlinthHeight + (ang - start) / (L.StairTurns * 360f) * L.StairRise;
            int wseg = 28;
            Vector3 prevRail = Vector3.zero;
            for (int k = 0; k <= wseg; k++)
            {
                float a = Mathf.Lerp(wallStart, L.StairEndAngle, k / (float)wseg);
                float y = StairY(a);
                Vector3 rp = GenUtil.Polar(a, wallR, y + 0.9f);
                b.Color = Pal.Brass;
                if (k > 0) b.Rod(prevRail, rp, 0.025f, 5, false);
                if (k % 3 == 0) { b.Color = Pal.MetalDark; b.Rod(GenUtil.Polar(a, wallR, y), rp, 0.016f, 4, false); }
                prevRail = rp;
                if (k == wseg) break;
                float a1 = Mathf.Lerp(wallStart, L.StairEndAngle, (k + 1) / (float)wseg);
                float ya = y - 0.2f, yb = StairY(a1) - 0.2f, top = L.DeckTop + 2.6f;
                foreach (float rr in new[] { wallR - 0.03f, wallR + 0.03f })
                {
                    Vector3 p0 = GenUtil.Polar(a, rr, ya), p1 = GenUtil.Polar(a1, rr, yb), p2 = GenUtil.Polar(a1, rr, top), p3 = GenUtil.Polar(a, rr, top);
                    Vector3 outw = GenUtil.Polar((a + a1) * 0.5f, rr > wallR ? 1f : -1f, 0f);
                    c.QuadOut(p0, p1, p2, p3, outw);
                }
            }
        }

        // ------------------------------------------------------------------ balkon / döşeme
        static bool InHole(float angCenter)
        {
            float end = L.StairEndAngle;
            float d = Mathf.Repeat(end - angCenter, 360f);
            return d < L.StairHoleSpan;
        }

        static void BuildDeck(MeshBuilder b, MeshBuilder c)
        {
            int segs = 48;
            float[] radii = { L.ColumnRadius, 1.6f, InnerR(L.TowerTop) + 0.02f, OuterR(L.TowerTop), L.DeckRadius };
            float y0 = L.TowerTop, y1 = L.DeckTop;
            for (int s = 0; s < segs; s++)
            {
                float a0 = s * 360f / segs, a1 = (s + 1) * 360f / segs;
                float am = (a0 + a1) * 0.5f;
                for (int r = 0; r < radii.Length - 1; r++)
                {
                    bool hole = InHole(am) && r < 2;
                    if (hole) continue;
                    b.Color = GenUtil.Vary(b, r >= 3 ? Pal.Iron : (((s + r) % 2 == 0) ? Pal.Stone : Pal.StoneLight), 0.04f);
                    if (r < 3) b.Color = GenUtil.Vary(b, (s % 2 == 0) ? Pal.WoodLight : Pal.Wood, 0.04f);
                    GenUtil.Sector(b, radii[r], radii[r + 1], a0, a1, y0, y1, 1, true);
                    GenUtil.Sector(c, radii[r], radii[r + 1], a0, a1, y0, y1, 1, true);
                }
            }
            // boşluk kenarı korkuluğu (-52.5° kenarı; varış kenarı açık)
            float holeStart = L.StairEndAngle - L.StairHoleSpan;
            b.Color = Pal.MetalDark;
            Vector3 r0 = GenUtil.Polar(holeStart, L.ColumnRadius + 0.1f, y1), r1 = GenUtil.Polar(holeStart, InnerR(L.TowerTop) - 0.05f, y1);
            b.Rod(r0 + Vector3.up * 1.0f, r1 + Vector3.up * 1.0f, 0.03f, 5);
            b.Rod(r0 + Vector3.up * 0.5f, r1 + Vector3.up * 0.5f, 0.02f, 4);
            for (int i = 0; i <= 3; i++)
            {
                Vector3 p = Vector3.Lerp(r0, r1, i / 3f);
                b.Rod(p, p + Vector3.up * 1.0f, 0.025f, 5);
            }
            c.Plank(r0 + Vector3.up * 0.55f, r1 + Vector3.up * 0.55f, 0.1f, 1.1f, Vector3.up);

            // balkon korkuluğu
            int posts = 32;
            b.Color = Pal.MetalDark;
            for (int i = 0; i < posts; i++)
            {
                float a = i * 360f / posts, an = (i + 1) * 360f / posts;
                Vector3 p = GenUtil.Polar(a, L.RailRadius, y1), pn = GenUtil.Polar(an, L.RailRadius, y1);
                b.Rod(p, p + Vector3.up * L.RailHeight, 0.035f, 5);
                b.Rod(p + Vector3.up * L.RailHeight, pn + Vector3.up * L.RailHeight, 0.04f, 5, false);
                b.Rod(p + Vector3.up * L.RailHeight * 0.5f, pn + Vector3.up * L.RailHeight * 0.5f, 0.022f, 4, false);
                b.Rod(p + Vector3.up * 0.08f, pn + Vector3.up * 0.08f, 0.02f, 4, false);
            }
            b.Color = Pal.Brass;
            for (int i = 0; i < posts; i += 4)
                b.Sphere(GenUtil.Polar(i * 360f / posts, L.RailRadius, y1 + L.RailHeight + 0.05f), 0.06f, 6, 3);
            c.Tube(new Vector3(0, y1, 0), L.RailRadius + 0.06f, L.RailRadius + 0.06f, L.RailRadius - 0.06f, L.RailRadius - 0.06f, L.RailHeight, 32);
            // balkon dış kenarı silme
            b.Color = Pal.LhRedDark;
            b.Tube(new Vector3(0, y0 - 0.12f, 0), L.DeckRadius + 0.06f, L.DeckRadius + 0.06f, L.DeckRadius - 0.3f, L.DeckRadius - 0.3f, 0.14f, 48);
        }

        // ------------------------------------------------------------------ lamba odası
        const float LampDoorAngle = -90f;

        static void BuildLampRoom(MeshBuilder b, MeshBuilder c)
        {
            int n = L.LampRoomSides;
            float side = 360f / n;
            float off = LampDoorAngle - side * 0.5f;
            float y0 = L.DeckTop;
            float R = L.LampRoomRadius, Ri = R - 0.15f;
            float yPar = y0 + L.LampRoomParapet, yGlass = y0 + L.LampRoomGlassTop;
            const float doorH = 2.15f;
            bool IsDoor(int j) => j == 0;

            // parapet (alt metal duvar)
            b.SetSlot("Main");
            b.Color = Pal.LhRed;
            b.Tube(new Vector3(0, y0, 0), R, R, Ri, Ri, L.LampRoomParapet, n, off, IsDoor);
            // parapet panelleri (perçinli görünüm)
            b.Color = Pal.LhRedDark;
            for (int j = 1; j < n; j++)
            {
                float am = off + (j + 0.5f) * side;
                Vector3 nrm = GenUtil.Polar(am, 1f, 0f);
                b.Push();
                b.TRS(nrm * (R * Mathf.Cos(side * 0.5f * Mathf.Deg2Rad) + 0.02f) + Vector3.up * (y0 + 0.5f), Quaternion.LookRotation(nrm, Vector3.up), Vector3.one);
                b.BevelBox(Vector3.zero, new Vector3(1.05f, 0.62f, 0.04f), 0.02f);
                b.Pop();
            }
            // camlar + kayıtlar
            for (int j = 0; j < n; j++)
            {
                float a0 = off + j * side, a1 = a0 + side;
                float yb = IsDoor(j) ? y0 + doorH : yPar;
                Vector3 g00 = GenUtil.Polar(a0, R - 0.07f, yb), g01 = GenUtil.Polar(a1, R - 0.07f, yb);
                Vector3 g10 = GenUtil.Polar(a0, R - 0.07f, yGlass), g11 = GenUtil.Polar(a1, R - 0.07f, yGlass);
                b.SetSlot("Glass");
                b.Color = Color.white;
                b.QuadOut(g00, g01, g11, g10, GenUtil.Polar((a0 + a1) * 0.5f, 1f, 0f));
                b.SetSlot("Main");
                b.Color = Pal.MetalDark;
                // dikey kayıt (köşede)
                Vector3 m0 = GenUtil.Polar(a0, R - 0.07f, y0 + (IsDoor(j) || IsDoor((j - 1 + n) % n) ? 0f : L.LampRoomParapet));
                b.Rod(m0, GenUtil.Polar(a0, R - 0.07f, yGlass), 0.05f, 5);
                // yatay ara kayıt
                float ym = (yPar + yGlass) * 0.5f;
                if (!IsDoor(j)) b.Rod(GenUtil.Polar(a0, R - 0.07f, ym), GenUtil.Polar(a1, R - 0.07f, ym), 0.025f, 4, false);
                b.Rod(GenUtil.Polar(a0, R - 0.07f, yb), GenUtil.Polar(a1, R - 0.07f, yb), 0.035f, 4, false);
            }
            // kapı çerçevesi
            {
                float a0 = off, a1 = off + side;
                b.Color = Pal.MetalDark;
                b.Rod(GenUtil.Polar(a0, R - 0.07f, y0), GenUtil.Polar(a0, R - 0.07f, y0 + doorH), 0.06f, 5);
                b.Rod(GenUtil.Polar(a1, R - 0.07f, y0), GenUtil.Polar(a1, R - 0.07f, y0 + doorH), 0.06f, 5);
            }
            // korniş + kubbe
            b.Color = Pal.MetalDark;
            b.Tube(new Vector3(0, yGlass, 0), R + 0.12f, R + 0.3f, 0.3f, 0.3f, 0.22f, n, off);
            var dome = new List<Vector2>
            {
                new Vector2(R + 0.3f, yGlass + 0.22f), new Vector2(R + 0.1f, yGlass + 0.5f), new Vector2(R - 0.45f, yGlass + 0.95f),
                new Vector2(R - 1.3f, yGlass + 1.35f), new Vector2(0.6f, yGlass + 1.55f), new Vector2(0.32f, yGlass + 1.62f), new Vector2(0f, yGlass + 1.62f)
            };
            b.Lathe(dome, n, off, s => s < 1 ? Pal.LhRedDark : Pal.LhRed);
            // dome altı kapatma
            b.Color = Pal.MetalDark;
            b.Lathe(new List<Vector2> { new Vector2(0f, yGlass + 0.21f), new Vector2(R + 0.29f, yGlass + 0.21f) }, n, off);
            b.Color = Pal.Mix(Pal.LhWhite, Pal.StoneLight, 0.4f);
            b.Lathe(new List<Vector2> { new Vector2(R - 0.05f, yGlass + 0.02f), new Vector2(0f, yGlass + 0.02f) }, n, off); // tavan (içeriden)
            // havalandırma topu + paratoner
            float yTop = yGlass + 1.62f;
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0, yTop, 0), 0.22f, 0.18f, 0.25f, 8);
            b.Color = Pal.LhRed;
            b.Sphere(new Vector3(0, yTop + 0.55f, 0), 0.38f, 10, 6);
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0, yTop + 0.88f, 0), 0.12f, 0.06f, 0.2f, 6);
            b.Color = Pal.Copper;
            b.Rod(new Vector3(0, yTop + 1.0f, 0), new Vector3(0, yTop + 3.0f, 0), 0.035f, 5, true, 0.015f);
            b.Sphere(new Vector3(0, yTop + 2.3f, 0), 0.07f, 6, 3);
            // rüzgâr gülü okları
            b.Color = Pal.MetalDark;
            b.Plank(new Vector3(-0.5f, yTop + 1.9f, 0), new Vector3(0.5f, yTop + 1.9f, 0), 0.02f, 0.02f, Vector3.up);
            b.Plank(new Vector3(0, yTop + 1.9f, -0.5f), new Vector3(0, yTop + 1.9f, 0.5f), 0.02f, 0.02f, Vector3.up);

            // kaide (mercek ayağı) — sütunun üstü
            b.Color = Pal.Iron;
            var ped = new List<Vector2> { new Vector2(0f, y0), new Vector2(0.62f, y0), new Vector2(0.55f, y0 + 0.12f), new Vector2(0.32f, y0 + 0.25f), new Vector2(0.3f, L.LensCenterHeight - 1.05f), new Vector2(0.55f, L.LensCenterHeight - 0.92f), new Vector2(0.7f, L.LensCenterHeight - 0.85f), new Vector2(0f, L.LensCenterHeight - 0.85f) };
            b.Lathe(ped, 10);
            b.Color = Pal.Brass;
            b.Tube(new Vector3(0, L.LensCenterHeight - 0.95f, 0), 0.72f, 0.72f, 0.6f, 0.6f, 0.08f, 12);

            // [QA FIX] Mercek korkuluğu: oyuncu (ve kamera) merceğin dibine girip ekranı merceğe gömmesin.
            const float railR = 1.12f;
            b.Color = Pal.Brass;
            b.Torus(new Vector3(0, y0 + 0.95f, 0), railR, 0.035f, 20, 5);
            b.Torus(new Vector3(0, y0 + 0.5f, 0), railR, 0.025f, 20, 5);
            for (int k = 0; k < 6; k++) b.Rod(GenUtil.Polar(k * 60f + 15f, railR, y0), GenUtil.Polar(k * 60f + 15f, railR, y0 + 0.97f), 0.03f, 5);

            // çarpışma: lamba odası duvarı (kapı boşluklu) + kaide + mercek korkuluğu (kamera yüksekliğinin üstüne kadar)
            c.Tube(new Vector3(0, y0, 0), R, R, Ri, Ri, L.LampRoomGlassTop, n, off, IsDoor);
            c.Cylinder(new Vector3(0, y0, 0), 0.65f, 0.65f, L.LensCenterHeight - 0.85f - y0, 10);
            c.Cylinder(new Vector3(0, y0, 0), railR, railR, 2.6f, 12);
            c.Cylinder(new Vector3(0, yGlass, 0), R + 0.3f, R + 0.3f, 0.25f, n, true, true, off);
        }

        // ------------------------------------------------------------------ mercek (ayrı mesh, pivot = merkez)
        static void BuildLens()
        {
            var b = new MeshBuilder(31) { Jitter = 0.02f };
            float R = 0.68f, H = 0.8f;
            // Fresnel halkaları: zikzak profil
            b.SetSlot("LensGlass");
            b.Color = Color.white;
            var prof = new List<Vector2>();
            prof.Add(new Vector2(0.0f, -H));
            int rings = 9;
            for (int i = 0; i <= rings; i++)
            {
                float y = Mathf.Lerp(-H + 0.05f, H - 0.05f, i / (float)rings);
                float bulge = Mathf.Cos(y / H * Mathf.PI * 0.5f);
                prof.Add(new Vector2(R * (0.72f + 0.28f * bulge), y));
                if (i < rings) prof.Add(new Vector2(R * (0.62f + 0.28f * bulge), y + (2 * H - 0.1f) / rings * 0.55f));
            }
            prof.Add(new Vector2(0.0f, H));
            b.Lathe(prof, 16);
            // ön/arka "boğa gözü" paneller (ışın yönleri +Z ve -Z)
            b.SetSlot("LensGlass");
            for (int side = 0; side < 2; side++)
            {
                b.Push();
                b.Rotate(side == 0 ? -90f : 90f, 0, 0);
                b.Translate(0, R * 0.92f, 0);
                for (int k = 0; k < 4; k++)
                    b.Cylinder(new Vector3(0, k * 0.02f, 0), 0.5f - k * 0.11f, 0.45f - k * 0.11f, 0.03f, 16);
                b.Pop();
            }
            // pirinç çerçeve
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Tube(new Vector3(0, -H - 0.06f, 0), R + 0.04f, R + 0.04f, R - 0.12f, R - 0.12f, 0.1f, 16);
            b.Tube(new Vector3(0, H - 0.04f, 0), R + 0.04f, R + 0.04f, R - 0.12f, R - 0.12f, 0.1f, 16);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f + 22.5f;
                b.Rod(GenUtil.Polar(a, R + 0.02f, -H), GenUtil.Polar(a, R + 0.02f, H), 0.022f, 4);
            }
            b.Cone(new Vector3(0, H + 0.06f, 0), 0.35f, 0.25f, 10);
            b.Sphere(new Vector3(0, H + 0.36f, 0), 0.06f, 6, 3);
            // lamba çekirdeği
            b.SetSlot("LampCore");
            b.Color = Color.white;
            b.Sphere(Vector3.zero, 0.2f, 10, 6);
            b.Cylinder(new Vector3(0, -0.45f, 0), 0.05f, 0.05f, 0.3f, 6);
            Models.Save(b, "Lighthouse_Lens", "Buildings");
        }
    }
}
