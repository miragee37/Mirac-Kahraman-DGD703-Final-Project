// Binalar: Bekçi kulübesi (taş temel, yatay tahta duvarlar, kiremit sıralı çatı, baca, veranda, kapı kasası, pencereler, saksılar),
// ambar (dikey tahta, kapı pervazı, metal çatı; kapı kanatları DoorsGen'de) ve iskele (tahtalar, kazıklar, T platform, babalar, merdiven).
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using C = Fener.Visual.CabinSpec;

namespace Fener.EditorTools.Art
{
    public static class BuildingsGen
    {
        public static void Build()
        {
            BuildCabin();
            BuildBarn();
            BuildDock();
        }

        struct Opening { public float u0, u1, v0, v1; public Opening(float u0, float u1, float v0, float v1) { this.u0 = u0; this.u1 = u1; this.v0 = v0; this.v1 = v1; } }

        /// <summary>
        /// Yatay tahtalı duvar: origin = duvarın sol-alt-dış köşesi değil, duvar merkez hattı başlangıcı; along = duvar yönü (birim),
        /// outward = dış normal. u = duvar boyunca mesafe, v = yükseklik. Açıklıkların olduğu yerde tahta kesilir.
        /// </summary>
        static void PlankWall(MeshBuilder b, Vector3 origin, Vector3 along, Vector3 outward, float length, float height, float thick, float rowH, List<Opening> openings, Color baseCol)
        {
            int rows = Mathf.CeilToInt(height / rowH);
            Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);
            Vector3 localAlong = Quaternion.Inverse(rot) * along;
            // [Kulübe iç] Eskiden tahta uçları açıklık kenarında (u0/u1) bitiyordu = kapı pervazının / pencere dikmesinin iç yüzüyle
            // AYNI düzlemde ve aynı yöne bakıyordu -> pervaz direğinde satır satır z-fighting lekeleri. Ayrıca açıklığı kısmen kesen
            // satırlar tamamen kesiliyordu -> pencere üstü/altında ~11 cm delik (dışarısı görünüyordu).
            // Şimdi: tahta uçları pervazın/dikmenin İÇİNDE biter (TrimInset), kısmi satırların açıklık dışında kalan kısmı dolgu tahtayla kapanır
            // (dolgunun kenarı denizlik / üst kayıt içinde gizli).
            const float TrimInset = 0.03f;
            void Piece(float a0, float a1, float y0, float y1, int r)
            {
                float len = a1 - a0, hh = y1 - y0;
                if (len < 0.02f || hh < 0.012f) return;
                Vector3 c = origin + along * ((a0 + a1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f) + outward * b.Rand(-0.012f, 0.012f);
                b.Color = GenUtil.Vary(b, Color.Lerp(baseCol, r % 3 == 0 ? Pal.WoodLight : Pal.WoodDark, b.Rand(0f, 0.35f)), 0.05f);
                b.Push();
                b.TRS(c, rot, Vector3.one);
                Vector3 size = new Vector3(Mathf.Abs(localAlong.x) > 0.5f ? len : thick, hh + 0.01f, Mathf.Abs(localAlong.x) > 0.5f ? thick : len);
                b.BevelBox(Vector3.zero, size, Mathf.Min(0.035f, hh * 0.3f));
                b.Pop();
            }
            for (int r = 0; r < rows; r++)
            {
                float v0 = r * rowH, v1 = Mathf.Min(height, v0 + rowH);
                // bu satırda kesilen aralıklar (kesim pervaz içine kadar genişler)
                var cuts = new List<Vector2>();
                foreach (var o in openings)
                {
                    float b0 = o.v0 <= 0.001f ? -1f : o.v0 - TrimInset, b1 = o.v1 + TrimInset;
                    if (!(v1 > b0 + 0.001f && v0 < b1 - 0.001f)) continue;
                    float c0 = o.u0 - TrimInset, c1 = o.u1 + TrimInset;
                    cuts.Add(new Vector2(c0, c1));
                    if (v0 < b0) Piece(c0, c1, v0, b0, r);   // açıklığın altında kalan satır parçası
                    if (v1 > b1) Piece(c0, c1, b1, v1, r);   // üstünde kalan satır parçası
                }
                cuts.Sort((p, q) => p.x.CompareTo(q.x));
                float u = 0f;
                var segs = new List<Vector2>();
                foreach (var cut in cuts) { if (cut.x > u) segs.Add(new Vector2(u, cut.x)); u = Mathf.Max(u, cut.y); }
                if (u < length) segs.Add(new Vector2(u, length));
                foreach (var s in segs) Piece(s.x, s.y, v0, v1, r);
            }
        }

        static void WindowFrame(MeshBuilder b, Vector3 center, Vector3 outward, float w, float h, float wallThick, bool shutters, bool flowerBox, Color frameCol)
        {
            Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);
            b.Push();
            b.TRS(center, rot, Vector3.one);
            b.SetSlot("Main");
            b.Color = frameCol;
            float ft = 0.09f, depth = wallThick + 0.08f;
            // [Kulübe iç] parçalar artık ortak dış yüzey paylaşmaz (eskiden üst kayıt ucu = dikme dış yüzü, dikme altı = denizlik altı
            // aynı düzlemdeydi -> köşelerde titreyen lekeler): üst kayıt dikmelerin 1 cm içinde, dikmeler denizliğin 1 cm üstünde biter.
            b.BevelBox(new Vector3(-w * 0.5f - ft * 0.5f, 0.005f, 0), new Vector3(ft, h + ft * 2 - 0.01f, depth), 0.02f);
            b.BevelBox(new Vector3(w * 0.5f + ft * 0.5f, 0.005f, 0), new Vector3(ft, h + ft * 2 - 0.01f, depth), 0.02f);
            b.BevelBox(new Vector3(0, h * 0.5f + ft * 0.5f - 0.005f, 0), new Vector3(w + ft * 2 - 0.02f, ft - 0.01f, depth - 0.01f), 0.02f);
            b.BevelBox(new Vector3(0, -h * 0.5f - ft * 0.5f, 0.04f), new Vector3(w + ft * 3, ft, depth + 0.1f), 0.02f); // denizlik
            // kayıtlar (kesişimde ön yüzleri aynı düzlemde olmasın)
            b.Box(new Vector3(0, 0, 0), new Vector3(0.045f, h, 0.05f));
            b.Box(new Vector3(0, 0, 0), new Vector3(w, 0.045f, 0.044f));
            // [POLISH] gerçek cam: saydam, hafif yansımalı (içeriden dışarısı görünür). "Işıklı pencere" görünümü
            // içerideki gerçek ışıklardan + kenarlarda soluk, sıcak ışıklı perde şeritlerinden gelir (opak ışıklı cam yok).
            b.SetSlot("Glass");
            b.Color = Color.white;
            b.Box(new Vector3(0, 0, -0.01f), new Vector3(w, h, 0.012f));
            b.SetSlot("Glow");
            b.Color = Pal.Mul(Pal.Glow, 0.2f);
            float cw = w * 0.16f;
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * (w * 0.5f - cw * 0.5f), 0.02f, -wallThick * 0.5f - 0.02f), new Vector3(cw, h * 0.94f, 0.015f));
            b.Box(new Vector3(0, h * 0.5f - 0.06f, -wallThick * 0.5f - 0.02f), new Vector3(w, 0.1f, 0.015f)); // perde saçağı
            b.SetSlot("Main");
            if (shutters)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Push();
                    b.Translate(s * (w * 0.5f + ft + 0.02f), 0, wallThick * 0.5f + 0.05f);
                    b.Rotate(0, s * 18f, 0);
                    for (int k = 0; k < 3; k++)
                    {
                        b.Color = GenUtil.Vary(b, Pal.RoofTeal, 0.06f);
                        b.Box(new Vector3(s * (k + 0.5f) * (w * 0.5f / 3f), 0, 0), new Vector3(w * 0.5f / 3f - 0.015f, h + 0.1f, 0.04f));
                    }
                    b.Color = Pal.RoofTealDark;
                    b.Box(new Vector3(s * w * 0.25f, h * 0.25f, 0.025f), new Vector3(w * 0.5f, 0.06f, 0.02f));
                    b.Box(new Vector3(s * w * 0.25f, -h * 0.25f, 0.025f), new Vector3(w * 0.5f, 0.06f, 0.02f));
                    b.Pop();
                }
            }
            if (flowerBox)
            {
                b.Color = Pal.WoodDark;
                b.BevelBox(new Vector3(0, -h * 0.5f - 0.2f, wallThick * 0.5f + 0.17f), new Vector3(w + 0.1f, 0.22f, 0.24f), 0.02f);
                for (int k = 0; k < 6; k++)
                {
                    float x = Mathf.Lerp(-w * 0.45f, w * 0.45f, k / 5f);
                    b.Color = Pal.Leaf;
                    b.Icosphere(new Vector3(x, -h * 0.5f - 0.06f, wallThick * 0.5f + 0.17f), new Vector3(0.11f, 0.09f, 0.1f), 0, null);
                    b.Color = (k % 3 == 0) ? Pal.FlowerYellow : (k % 3 == 1 ? Pal.ClothRed : Pal.FlowerPurple);
                    b.Icosphere(new Vector3(x + 0.03f, -h * 0.5f + 0.03f, wallThick * 0.5f + 0.2f), new Vector3(0.05f, 0.05f, 0.05f), 0, null);
                }
            }
            b.Pop();
        }

        // ================================================================== KULÜBE
        static void BuildCabin()
        {
            var b = new MeshBuilder(21) { Jitter = 0.035f };
            var col = new MeshBuilder(22);
            float W = C.Width, D = C.Depth, F = C.FloorHeight, WH = C.WallHeight, T = C.WallThickness;
            float hx = W * 0.5f, hz = D * 0.5f;
            float top = F + WH;
            float pitch = C.RoofPitchDeg * Mathf.Deg2Rad;
            float ridge = top + 0.15f + (hz + 0.1f) * Mathf.Tan(pitch);

            // --- taş temel
            // [M3] bodrum kapağı deliği (StationAnchors.CellarHatch*): temel 4 kutuya bölünür, delikten geçen zemin tahtaları kesilir
            Vector2 hMin = Fener.Visual.StationAnchors.CellarHatchMin, hMax = Fener.Visual.StationAnchors.CellarHatchMax;
            b.Color = Pal.StoneDark;
            {
                float y0 = -0.3f, y1 = F, fx0 = -(W + 0.1f) * 0.5f, fx1 = (W + 0.1f) * 0.5f, fz0 = -(D + 0.1f) * 0.5f, fz1 = (D + 0.1f) * 0.5f;
                foreach (var (mn, mx) in new[]
                {
                    (new Vector3(fx0, y0, fz0), new Vector3(hMin.x, y1, fz1)), (new Vector3(hMax.x, y0, fz0), new Vector3(fx1, y1, fz1)),
                    (new Vector3(hMin.x, y0, fz0), new Vector3(hMax.x, y1, hMin.y)), (new Vector3(hMin.x, y0, hMax.y), new Vector3(hMax.x, y1, fz1)),
                })
                { b.BoxMinMax(mn, mx); col.BoxMinMax(mn, mx); }
            }
            StoneRing(b, W + 0.22f, D + 0.22f, -0.1f, F, 0.06f);

            // --- zemin tahtaları (X boyunca)
            int boards = Mathf.FloorToInt((D - T * 2) / 0.3f);
            for (int i = 0; i < boards; i++)
            {
                float bw = (D - T * 2) / boards;
                float z = -hz + T + (i + 0.5f) * bw;
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.06f);
                if (z > hMin.y && z < hMax.y)
                {
                    float xa = -hx + T, xb = hx - T;
                    b.BevelBox(new Vector3((xa + hMin.x) * 0.5f, F - 0.025f, z), new Vector3(hMin.x - xa, 0.06f, bw - 0.01f), 0.012f);
                    b.BevelBox(new Vector3((hMax.x + xb) * 0.5f, F - 0.025f, z), new Vector3(xb - hMax.x, 0.06f, bw - 0.01f), 0.012f);
                }
                else b.BevelBox(new Vector3(0, F - 0.025f, z), new Vector3(W - T * 2, 0.06f, bw - 0.01f), 0.012f);
            }
            // halı
            // el dokuma kilim: soluk kırmızı zemin, krem bordür, baklava motifleri, saçaklar
            Color rugRed = Pal.Mix(Pal.ClothRed, Pal.WoodDark, 0.35f);
            b.Color = rugRed;
            b.BevelBox(new Vector3(0.3f, F + 0.012f, -0.6f), new Vector3(2.6f, 0.02f, 1.8f), 0.01f);
            b.Color = Pal.Mix(Pal.Cream, Pal.Sand, 0.4f);
            b.Box(new Vector3(0.3f, F + 0.023f, -0.6f), new Vector3(2.34f, 0.006f, 1.54f));
            b.Color = rugRed;
            b.Box(new Vector3(0.3f, F + 0.026f, -0.6f), new Vector3(2.2f, 0.006f, 1.4f));
            for (int k = 0; k < 4; k++)
            {
                b.Color = k % 2 == 0 ? Pal.Mix(Pal.ClothBlue, Pal.Black, 0.3f) : Pal.Mix(Pal.Gold, Pal.Wood, 0.3f);
                b.Push(); b.Translate(-0.45f + k * 0.5f, F + 0.03f, -0.6f); b.Rotate(0, 45f, 0);
                b.Box(Vector3.zero, new Vector3(0.28f, 0.006f, 0.28f));
                b.Pop();
            }
            b.Color = Pal.Cream;
            for (int k = 0; k < 18; k++)
            {
                float x = -0.95f + k * 0.147f;
                b.Box(new Vector3(0.3f + x, F + 0.006f, -0.6f - 0.93f), new Vector3(0.025f, 0.006f, 0.07f));
                b.Box(new Vector3(0.3f + x, F + 0.006f, -0.6f + 0.93f), new Vector3(0.025f, 0.006f, 0.07f));
            }

            // --- duvarlar
            float rowH = 0.25f;
            float doorL = C.DoorX - C.DoorWidth * 0.5f + hx, doorR = C.DoorX + C.DoorWidth * 0.5f + hx;
            float winV0 = 0.95f, winV1 = 2.05f;
            var front = new List<Opening> { new Opening(doorL, doorR, 0f, C.DoorHeight), new Opening(hx - 2.7f - 0.5f, hx - 2.7f + 0.5f, winV0, winV1), new Opening(hx + 2.7f - 0.5f, hx + 2.7f + 0.5f, winV0, winV1) };
            var backOpenings = new List<Opening> { new Opening(hx - 0.4f, hx + 0.4f, 1.35f, 2.1f) };
            var west = new List<Opening> { new Opening(hz + 1.2f - 0.5f, hz + 1.2f + 0.5f, winV0, winV1) };   // u: z+hz
            var east = new List<Opening> { new Opening(hz - 1.2f - 0.5f, hz - 1.2f + 0.5f, winV0, winV1) };
            // ön (-Z) duvar: u = x + hx
            PlankWall(b, new Vector3(-hx, F, -hz + T * 0.5f), Vector3.right, Vector3.back, W, WH, T, rowH, front, Pal.Wood);
            PlankWall(b, new Vector3(-hx, F, hz - T * 0.5f), Vector3.right, Vector3.forward, W, WH, T, rowH, backOpenings, Pal.Wood);
            PlankWall(b, new Vector3(-hx + T * 0.5f, F, -hz), Vector3.forward, Vector3.left, D, WH, T, rowH, west, Pal.Wood);
            PlankWall(b, new Vector3(hx - T * 0.5f, F, -hz), Vector3.forward, Vector3.right, D, WH, T, rowH, east, Pal.Wood);
            // köşe dikmeleri
            b.Color = Pal.WoodDeep;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.BevelBox(new Vector3(sx * (hx - 0.02f), F + WH * 0.5f, sz * (hz - 0.02f)), new Vector3(0.3f, WH + 0.1f, 0.3f), 0.04f);
            // duvar üstü kiriş
            b.Color = Pal.WoodDark;
            b.BevelBox(new Vector3(0, top + 0.08f, -hz + 0.1f), new Vector3(W + 0.2f, 0.18f, 0.26f), 0.03f);
            b.BevelBox(new Vector3(0, top + 0.08f, hz - 0.1f), new Vector3(W + 0.2f, 0.18f, 0.26f), 0.03f);
            // tavan kirişleri (içeride, Z boyunca)
            for (int i = -1; i <= 1; i++)
                b.BevelBox(new Vector3(i * 2.9f, top - 0.05f, 0), new Vector3(0.18f, 0.2f, D - 0.2f), 0.03f);
            b.BevelBox(new Vector3(0, ridge - 0.35f, 0), new Vector3(W + 0.6f, 0.22f, 0.22f), 0.03f); // mahya kirişi

            // çarpışma duvarları (pencereler dolu)
            float fw0 = doorL, fw1 = W - doorR;
            col.Box(new Vector3(-hx + fw0 * 0.5f, F + WH * 0.5f, -hz + T * 0.5f), new Vector3(fw0, WH, T));
            col.Box(new Vector3(hx - fw1 * 0.5f, F + WH * 0.5f, -hz + T * 0.5f), new Vector3(fw1, WH, T));
            col.Box(new Vector3(C.DoorX, F + C.DoorHeight + (WH - C.DoorHeight) * 0.5f, -hz + T * 0.5f), new Vector3(C.DoorWidth, WH - C.DoorHeight, T));
            col.Box(new Vector3(0, F + WH * 0.5f, hz - T * 0.5f), new Vector3(W, WH, T));
            col.Box(new Vector3(-hx + T * 0.5f, F + WH * 0.5f, 0), new Vector3(T, WH, D));
            col.Box(new Vector3(hx - T * 0.5f, F + WH * 0.5f, 0), new Vector3(T, WH, D));

            // --- pencereler
            Color frame = Pal.Cream;
            WindowFrame(b, new Vector3(-2.7f, F + (winV0 + winV1) * 0.5f, -hz + T * 0.5f), Vector3.back, 1.0f, winV1 - winV0, T, true, true, frame);
            WindowFrame(b, new Vector3(2.7f, F + (winV0 + winV1) * 0.5f, -hz + T * 0.5f), Vector3.back, 1.0f, winV1 - winV0, T, true, true, frame);
            WindowFrame(b, new Vector3(0, F + (1.35f + 2.1f) * 0.5f, hz - T * 0.5f), Vector3.forward, 0.8f, 0.75f, T, false, false, frame);
            WindowFrame(b, new Vector3(-hx + T * 0.5f, F + (winV0 + winV1) * 0.5f, 1.2f), Vector3.left, 1.0f, winV1 - winV0, T, true, false, frame);
            WindowFrame(b, new Vector3(hx - T * 0.5f, F + (winV0 + winV1) * 0.5f, -1.2f), Vector3.right, 1.0f, winV1 - winV0, T, true, false, frame);

            // --- kapı kasası + içe açık kapı
            b.SetSlot("Main");
            b.Color = Pal.WoodDeep;
            float dz = -hz + T * 0.5f;
            b.BevelBox(new Vector3(C.DoorX - C.DoorWidth * 0.5f - 0.06f, F + C.DoorHeight * 0.5f, dz), new Vector3(0.12f, C.DoorHeight, T + 0.1f), 0.02f);
            b.BevelBox(new Vector3(C.DoorX + C.DoorWidth * 0.5f + 0.06f, F + C.DoorHeight * 0.5f, dz), new Vector3(0.12f, C.DoorHeight, T + 0.1f), 0.02f);
            b.BevelBox(new Vector3(C.DoorX, F + C.DoorHeight + 0.07f, dz), new Vector3(C.DoorWidth + 0.36f, 0.16f, T + 0.12f), 0.02f);
            // [Kapılar] kanat artık ayrı menteşeli mesh (DoorsGen "Door_Cabin" + HingedDoor); burada yalnız kasa

            // --- üçgen alınlıklar (doğu/batı), dikey tahtalar
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (hx - T * 0.5f);
                int n = 22;
                for (int i = 0; i < n; i++)
                {
                    float z0 = -hz + i * (D / n), z1 = z0 + D / n;
                    float zc = (z0 + z1) * 0.5f;
                    // [A-liste] düz tahta ucunun alçak (saçak tarafı) köşesi çatının içinden çıkmasın: yarım tahta genişliği kadar eğim payı
                    float hgt = (hz + 0.1f - Mathf.Abs(zc) - D / n * 0.5f) * Mathf.Tan(pitch) - 0.08f;
                    if (hgt < 0.05f) continue;
                    b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.07f);
                    b.BevelBox(new Vector3(x, top + 0.17f + hgt * 0.5f - 0.02f, zc), new Vector3(T, hgt, D / n - 0.012f), 0.02f);
                }
                // iç üçgen kaplama (tahta araları boşluk bırakmasın)
                b.Color = Pal.WoodDark;
                b.Push(); b.Translate(x - s * (T * 0.5f + 0.03f), 0, 0); b.Rotate(0, 90f, 0);
                float under = ridge - 0.1f;
                b.Extrude(new List<Vector2> { new Vector2(-hz - 0.05f, top), new Vector2(hz + 0.05f, top), new Vector2(0f, under) }, 0.05f);
                b.Pop();
                // alınlık küçük yuvarlak pencere
                b.Color = Pal.Cream;
                // [A-liste] eskiden Rotate(0,0,90) iki tarafta da -X'e uzanıyordu: doğu alınlıkta çerçeve tahtanın İÇİNE gömülüp
                // yüzeyle z-fighting yapıyordu (yarım/kırık halka). Şimdi her iki tarafta da dış yüzeyden DIŞARI (yerel +Y = dışarı) uzanır.
                b.Push(); b.Translate(x + s * (T * 0.5f - 0.02f), top + 1.15f, 0); b.Rotate(0, 0, -90f * s);
                b.Tube(Vector3.zero, 0.32f, 0.32f, 0.24f, 0.24f, 0.1f, 10);
                b.SetSlot("WindowDark"); b.Color = GenUtil.GlassWarm(0.45f, 0.5f); // [LEFTOVERS] koyu cam, soluk sıcak
                b.Cylinder(new Vector3(0, 0.035f, 0), 0.25f, 0.25f, 0.03f, 10);
                b.SetSlot("Main");
                b.Pop();
                col.Box(new Vector3(x, top + (ridge - top) * 0.35f, 0), new Vector3(T, (ridge - top) * 0.7f, D * 0.6f));
            }

            // --- çatı
            float over = 0.65f, overX = 0.55f;
            float eaveZ = hz + over;
            float slopeLen = eaveZ / Mathf.Cos(pitch);
            for (int s = -1; s <= 1; s += 2)
            {
                // alt tahta (roof deck)
                Vector3 ridgeP = new Vector3(0, ridge + 0.05f, 0);
                Vector3 eaveP = new Vector3(0, ridge + 0.05f - eaveZ * Mathf.Tan(pitch), s * eaveZ);
                Vector3 mid = (ridgeP + eaveP) * 0.5f;
                Quaternion q = Quaternion.LookRotation((eaveP - ridgeP).normalized, Vector3.up);
                b.Color = Pal.WoodDark;
                b.Push(); b.TRS(mid, q, Vector3.one);
                b.Box(new Vector3(0, -0.06f, 0), new Vector3(W + overX * 2, 0.1f, slopeLen));
                b.Pop();
                col.Push(); col.TRS(mid, q, Vector3.one);
                col.Box(new Vector3(0, 0.02f, 0), new Vector3(W + overX * 2, 0.22f, slopeLen));
                col.Pop();
                // kiremit sıraları
                int rows = Mathf.CeilToInt(slopeLen / 0.36f);
                for (int r = 0; r < rows; r++)
                {
                    float t = (r + 0.5f) / rows;
                    Vector3 p = Vector3.Lerp(eaveP, ridgeP, t);
                    float x = -hx - overX;
                    float stagger = r % 2 == 0 ? 0f : 0.25f;
                    x -= stagger;
                    while (x < hx + overX - 0.01f)
                    {
                        float w = b.Rand(0.42f, 0.58f);
                        float x0 = Mathf.Max(x, -hx - overX), x1 = Mathf.Min(x + w, hx + overX);
                        if (x1 - x0 > 0.06f)
                        {
                            Color rc = Color.Lerp(Pal.RoofTeal, Pal.RoofTealDark, b.Rand(0f, 0.8f));
                            if (b.Rand(0f, 1f) < 0.08f) rc = Color.Lerp(rc, Pal.Moss, 0.5f);
                            b.Color = rc;
                            b.Push();
                            b.TRS(p + new Vector3((x0 + x1) * 0.5f, 0, 0), q * Quaternion.Euler(-6f, b.Rand(-1.5f, 1.5f), 0), Vector3.one);
                            b.Box(new Vector3(0, 0.03f, 0.0f), new Vector3(x1 - x0 - 0.025f, 0.055f, 0.42f));
                            b.Pop();
                        }
                        x += w;
                    }
                }
                // saçak tahtası (fascia)
                b.Color = Pal.Cream;
                b.Push(); b.TRS(eaveP + q * new Vector3(0, -0.06f, 0.02f), q, Vector3.one);
                b.Box(Vector3.zero, new Vector3(W + overX * 2 + 0.05f, 0.2f, 0.06f));
                b.Pop();
                // alın tahtaları (barge)
                for (int e = -1; e <= 1; e += 2)
                {
                    b.Color = Pal.Cream;
                    b.Push(); b.TRS(mid + new Vector3(e * (hx + overX), 0, 0), q, Vector3.one);
                    b.Box(new Vector3(0, -0.02f, 0), new Vector3(0.06f, 0.22f, slopeLen + 0.05f));
                    b.Pop();
                }
            }
            // mahya kapağı
            b.Color = Pal.RoofTealDark;
            b.Push(); b.Translate(0, ridge + 0.12f, 0); b.Rotate(0, 0, 0);
            b.Rotate(45f, 0, 0);
            b.Box(Vector3.zero, new Vector3(W + overX * 2 + 0.1f, 0.22f, 0.22f));
            b.Pop();

            // --- baca (doğu duvarı dışı, taş)
            // [A-liste] Eskiden baca duvara yapışık tek gövdeydi ve çatı saçağı (x: hx..hx+0.55) ile alın tahtası bacanın içinden geçiyordu.
            // Şimdi: duvara yaslanan geniş ocak gövdesi saçak altında biter, eğimli omuzla daralır, üst baca saçağın DIŞINDA yükselir.
            float chZ = 1.3f;
            float eaveUnder = ridge + 0.05f - (Mathf.Abs(chZ) + 0.5f) * Mathf.Tan(pitch) - 0.35f; // baca hizasında saçak altı (pay ile)
            float breastTop = Mathf.Min(top + 0.4f, eaveUnder - 0.35f);
            float stX0 = hx + overX + 0.12f, stX1 = stX0 + 0.7f;          // üst baca (saçak + alın tahtası dışı)
            float bx0 = hx + 0.02f, bx1 = stX1 + 0.06f;                   // alt gövde (duvara yaslı, üst bacayı taşır)
            float chX = (stX0 + stX1) * 0.5f;
            float chTop = ridge + 0.9f;
            float y = -0.1f;
            int course = 0;
            bool stack = false;
            while (y < chTop)
            {
                float h = 0.26f;
                float x0 = stack ? stX0 : bx0, x1 = stack ? stX1 : bx1, cdz = stack ? 0.72f : 1.05f;
                float half = (x1 - x0) * 0.5f;
                for (int k = 0; k < 2; k++)
                {
                    float off = (course % 2 == 0 ? -0.22f : 0.22f) * (k == 0 ? 1 : -1);
                    b.Color = GenUtil.Vary(b, Color.Lerp(Pal.Stone, Pal.StoneDark, b.Rand(0f, 0.7f)), 0.04f);
                    b.BevelBox(new Vector3(x0 + half * (k == 0 ? 0.5f : 1.5f), y + h * 0.5f, chZ + off * 0.3f), new Vector3(half - 0.01f, h - 0.01f, cdz), 0.04f);
                }
                y += h; course++;
                if (!stack && y >= breastTop)
                {
                    // eğimli omuz (taş kapak): geniş gövdeden dar bacaya
                    b.Color = Pal.StoneDark;
                    // duvar tarafı alçak, baca tarafı yüksek (yağmur dışarı aksın değil, bacaya doğru taş omuz)
                    float sw = stX0 - bx0 + 0.1f;
                    b.Push(); b.Translate(bx0 + sw * 0.5f - 0.02f, y + 0.02f + sw * 0.5f * Mathf.Tan(22f * Mathf.Deg2Rad), chZ); b.Rotate(0f, 0f, 22f);
                    b.BevelBox(Vector3.zero, new Vector3(sw / Mathf.Cos(22f * Mathf.Deg2Rad), 0.12f, 1.1f), 0.03f);
                    b.Pop();
                    stack = true;
                    y -= 0.08f; // üst baca taşları omuz kapağının içinden başlar (arada boşluk kalmaz)
                }
            }
            b.Color = Pal.StoneDark;
            b.BevelBox(new Vector3(chX, chTop + 0.07f, chZ), new Vector3(0.86f, 0.14f, 0.88f), 0.03f);
            b.Color = Pal.RoofRedDark;
            b.Cylinder(new Vector3(chX - 0.13f, chTop + 0.14f, chZ), 0.13f, 0.11f, 0.35f, 7);
            b.Cylinder(new Vector3(chX + 0.16f, chTop + 0.14f, chZ + 0.1f), 0.11f, 0.09f, 0.25f, 7);
            // soba borusu: ocak gövdesinden duvara (içeriden görünmez, dışarıdan bağlantı hissi)
            col.Box(new Vector3((bx0 + bx1) * 0.5f, breastTop * 0.5f, chZ), new Vector3(bx1 - bx0, breastTop + 0.1f, 1.05f));
            col.Box(new Vector3(chX, (breastTop + chTop) * 0.5f, chZ), new Vector3(stX1 - stX0, chTop - breastTop, 0.72f));
            // duman çapası ArtPrefabs'ta: (chX ≈ hx+1.02, chTop+0.35, chZ)
            // [Kulübe iç] soba borusu doğu duvarından geçip bu taş ocak gövdesine girer (PropsGen.Stove: dirsek + yatay boru).
            // Soba (IslandAnchors.CabinStove) z = chZ hizasında; duvarın iç yüzünde sac yüksük halkası boru deliğini örter.
            {
                float ty = F + PropsGen.StovePipeElbowY;
                b.SetSlot("Metal");
                b.Color = Pal.MetalDark;
                b.Push(); b.Translate(hx - T - 0.03f, ty, chZ); b.Rotate(0f, 0f, 90f);   // yerel Y -> -X (odaya bakar)
                b.Cylinder(new Vector3(0f, -0.012f, 0f), 0.2f, 0.2f, 0.024f, 10);
                b.Torus(new Vector3(0f, 0.012f, 0f), 0.12f, 0.025f, 10, 3);
                b.Pop();
                b.SetSlot("Main");
            }

            // --- veranda
            float pz0 = -hz - 0.02f, pz1 = -hz - C.PorchDepth;
            int pb = 7;
            for (int i = 0; i < pb; i++)
            {
                float z = Mathf.Lerp(pz0, pz1, (i + 0.5f) / pb);
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                b.BevelBox(new Vector3(0, F - 0.03f, z), new Vector3(C.PorchHalfWidth * 2, 0.06f, (pz0 - pz1) / pb - 0.02f), 0.012f);
            }
            b.Color = Pal.WoodDark;
            b.Box(new Vector3(0, F * 0.5f - 0.05f, (pz0 + pz1) * 0.5f), new Vector3(C.PorchHalfWidth * 2 - 0.1f, F - 0.1f, (pz0 - pz1) - 0.1f));
            col.Box(new Vector3(0, F * 0.5f - 0.1f, (pz0 + pz1) * 0.5f), new Vector3(C.PorchHalfWidth * 2, F + 0.2f, pz0 - pz1));
            // basamaklar
            for (int st = 0; st < 2; st++)
            {
                float sy = F - (st + 1) * (F / 3f);
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.BevelBox(new Vector3(0, sy, pz1 - 0.18f - st * 0.3f), new Vector3(1.8f, 0.07f, 0.3f), 0.015f);
                b.Color = Pal.WoodDark;
                b.Box(new Vector3(0, sy * 0.5f - 0.03f, pz1 - 0.18f - st * 0.3f), new Vector3(1.7f, sy, 0.26f));
            }
            col.Push(); col.Translate(0, F * 0.45f, pz1 - 0.35f); col.Rotate(-38f, 0, 0);
            col.Box(Vector3.zero, new Vector3(1.9f, 0.05f, 1.0f));
            col.Pop();
            // veranda direkleri + sundurma
            float postH = 2.45f;
            b.Color = Pal.WoodDeep;
            for (int s = -1; s <= 1; s += 2)
            {
                b.BevelBox(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + postH * 0.5f, pz1 + 0.12f), new Vector3(0.16f, postH, 0.16f), 0.03f);
                col.Box(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + postH * 0.5f, pz1 + 0.12f), new Vector3(0.16f, postH, 0.16f));
                // yan korkuluk
                b.Color = Pal.Wood;
                b.Plank(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.85f, pz1 + 0.12f), new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.85f, pz0 - 0.1f), 0.08f, 0.08f, Vector3.up);
                b.Plank(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.45f, pz1 + 0.12f), new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.45f, pz0 - 0.1f), 0.05f, 0.06f, Vector3.up);
                for (int k = 1; k < 4; k++)
                {
                    float z = Mathf.Lerp(pz1 + 0.12f, pz0 - 0.1f, k / 4f);
                    b.Box(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.43f, z), new Vector3(0.05f, 0.85f, 0.05f));
                }
                b.Color = Pal.WoodDeep;
                col.Box(new Vector3(s * (C.PorchHalfWidth - 0.12f), F + 0.5f, (pz0 + pz1) * 0.5f), new Vector3(0.1f, 1.0f, pz0 - pz1));
            }
            // sundurma çatısı
            {
                Vector3 roofBack = new Vector3(0, top - 0.25f, -hz), frontE = new Vector3(0, F + postH + 0.08f, pz1 - 0.25f);
                Quaternion q = Quaternion.LookRotation((frontE - roofBack).normalized, Vector3.up);
                b.Color = Pal.WoodDark;
                b.Plank(new Vector3(-C.PorchHalfWidth - 0.1f, F + postH + 0.02f, pz1 + 0.12f), new Vector3(C.PorchHalfWidth + 0.1f, F + postH + 0.02f, pz1 + 0.12f), 0.14f, 0.16f, Vector3.up, 0.02f);
                float len = (frontE - roofBack).magnitude;
                int rr = 5;
                for (int r = 0; r < rr; r++)
                {
                    Vector3 p = Vector3.Lerp(frontE, roofBack, (r + 0.5f) / rr);
                    b.Color = GenUtil.Vary(b, r % 2 == 0 ? Pal.RoofRed : Pal.RoofRedDark, 0.05f);
                    b.Push(); b.TRS(p + Vector3.up * 0.1f, q * Quaternion.Euler(-5f, 0, 0), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(C.PorchHalfWidth * 2 + 0.4f, 0.06f, len / rr + 0.1f));
                    b.Pop();
                }
                b.Color = Pal.WoodDark;
                b.Push(); b.TRS((frontE + roofBack) * 0.5f, q, Vector3.one);
                b.Box(new Vector3(0, 0.02f, 0), new Vector3(C.PorchHalfWidth * 2 + 0.3f, 0.07f, len));
                b.Pop();
            }
            // veranda feneri (kanca + cam)
            b.Color = Pal.MetalDark;
            b.Plank(new Vector3(1.05f, F + 2.45f, -hz - 0.02f), new Vector3(1.05f, F + 2.45f, -hz - 0.35f), 0.03f, 0.03f, Vector3.up);
            b.Cylinder(new Vector3(1.05f, F + 2.05f, -hz - 0.35f), 0.1f, 0.12f, 0.06f, 6);
            b.Cone(new Vector3(1.05f, F + 2.35f, -hz - 0.35f), 0.13f, 0.12f, 6);
            b.SetSlot("Lamp"); b.Color = Pal.Glow;
            b.Cylinder(new Vector3(1.05f, F + 2.1f, -hz - 0.35f), 0.08f, 0.08f, 0.25f, 6);
            b.SetSlot("Main");

            // çatı ortadan hafif çökük, duvarlar hafif şişkin (el yapımı his)
            b.Deform(p =>
            {
                float u = Mathf.Clamp01((p.x + hx + 0.6f) / (W + 1.2f));
                if (p.y > top + 0.1f && Mathf.Abs(p.x) < hx + 0.7f) p.y -= 0.11f * Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01((p.y - top) / 0.5f);
                if (p.y > F && p.y < top && Mathf.Abs(p.z) > hz - 0.4f && Mathf.Abs(p.z) < hz + 0.4f)
                    p.z += Mathf.Sign(p.z) * 0.035f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(Mathf.Clamp01((p.y - F) / WH) * Mathf.PI);
                return p;
            });
            var info = Models.Save(b, "Cabin", "Buildings");
            Models.SaveCollider(info, col);
        }

        /// <summary>Dikdörtgen temel çevresine taş bloklar.</summary>
        static void StoneRing(MeshBuilder b, float w, float d, float y0, float y1, float protrude)
        {
            float hx = w * 0.5f, hz = d * 0.5f;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side % 2 == 0;
                float len = alongX ? w : d;
                float sgn = side < 2 ? -1 : 1;
                int rows = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / 0.3f));
                float rh = (y1 - y0) / rows;
                for (int r = 0; r < rows; r++)
                {
                    float u = r % 2 == 0 ? 0f : 0.3f;
                    if (r % 2 == 1) { BlockAt(b, alongX, sgn, hx, hz, -len * 0.5f, -len * 0.5f + 0.3f, y0 + r * rh, rh, protrude); }
                    while (u < len - 0.02f)
                    {
                        float bw = Mathf.Min(b.Rand(0.45f, 0.85f), len - u);
                        BlockAt(b, alongX, sgn, hx, hz, -len * 0.5f + u, -len * 0.5f + u + bw, y0 + r * rh, rh, protrude);
                        u += bw;
                    }
                }
            }
        }

        static void BlockAt(MeshBuilder b, bool alongX, float sgn, float hx, float hz, float u0, float u1, float y, float h, float protrude)
        {
            b.Color = GenUtil.Vary(b, Color.Lerp(Pal.StoneDark, Pal.Stone, b.Rand(0f, 0.7f)), 0.05f);
            float uc = (u0 + u1) * 0.5f, uw = u1 - u0 - 0.03f;
            Vector3 c = alongX ? new Vector3(uc, y + h * 0.5f, sgn * hz) : new Vector3(sgn * hx, y + h * 0.5f, uc);
            Vector3 s = alongX ? new Vector3(uw, h - 0.03f, protrude * 2 + 0.1f) : new Vector3(protrude * 2 + 0.1f, h - 0.03f, uw);
            b.BevelBox(c, s, 0.035f);
        }

        // ================================================================== AMBAR
        static void BuildBarn()
        {
            var b = new MeshBuilder(41) { Jitter = 0.03f };
            var col = new MeshBuilder(42);
            float L = BarnSpec.Length, W = BarnSpec.Width, H = BarnSpec.WallHeight, F = BarnSpec.FloorHeight;
            float hx = L * 0.5f, hz = W * 0.5f;
            float pitch = 42f * Mathf.Deg2Rad;
            float ridge = F + H + (hz + 0.1f) * Mathf.Tan(pitch);
            Color red = new Color(0.62f, 0.2f, 0.16f), redDark = new Color(0.46f, 0.15f, 0.12f);

            // temel + zemin
            b.Color = Pal.StoneDark;
            b.Box(new Vector3(0, F * 0.5f - 0.2f, 0), new Vector3(L + 0.2f, F + 0.4f, W + 0.2f));
            col.Box(new Vector3(0, F * 0.5f - 0.2f, 0), new Vector3(L + 0.2f, F + 0.4f, W + 0.2f));
            int boards = 26;
            for (int i = 0; i < boards; i++)
            {
                float z = -hz + (i + 0.5f) * W / boards;
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodGrey, Pal.Wood, 0.4f), 0.07f);
                b.Box(new Vector3(0, F + 0.01f, z), new Vector3(L - 0.3f, 0.04f, W / boards - 0.015f));
            }
            // dikey tahtalar (board & batten)
            void BoardWall(Vector3 start, Vector3 along, Vector3 outward, float len, float height, float doorU0, float doorU1, float doorH, bool gable)
            {
                int n = Mathf.CeilToInt(len / 0.32f);
                Quaternion rot = Quaternion.LookRotation(outward, Vector3.up);
                for (int i = 0; i < n; i++)
                {
                    float u0 = i * len / n, u1 = (i + 1) * len / n, uc = (u0 + u1) * 0.5f;
                    float y0 = 0f;
                    if (uc > doorU0 && uc < doorU1) y0 = doorH;
                    float hh = height;
                    // [A-liste] düz tahta ucunun saçak tarafı köşesi çatı sacının içinden kırmızı kare olarak çıkıyordu: yarım tahta eğim payı + sac kalınlığı
                    if (gable) hh = height + Mathf.Max(0f, (hz + 0.1f - Mathf.Abs(uc - len * 0.5f) - len / n * 0.5f) * Mathf.Tan(pitch) - 0.1f);
                    if (hh - y0 < 0.02f) continue;
                    // [Kulübe iç / A-liste] kapı kenarına binen tahta (merkezi açıklık dışında) eskiden tam boy kalıp kapı boşluğuna
                    // ~6 cm taşıyordu (pervazın da ötesine). Şimdi kapı yüksekliğine kadar pervazın içinde kesilir, üstü tam genişlik.
                    bool straddle = doorU1 > doorU0 && y0 == 0f && u1 > doorU0 && u0 < doorU1;
                    if (straddle)
                    {
                        float cu0 = uc < doorU0 ? u0 : doorU1 + 0.05f, cu1 = uc < doorU0 ? doorU0 - 0.05f : u1;
                        Board((cu0 + cu1) * 0.5f, cu1 - cu0, 0f, doorH);
                        Board(uc, u1 - u0, doorH, hh);
                    }
                    else Board(uc, u1 - u0, y0, hh);
                }
                void Board(float bc, float bw, float by0, float by1)
                {
                    if (by1 - by0 < 0.02f || bw < 0.03f) return;
                    Vector3 c = start + along * bc + Vector3.up * (F + (by0 + by1) * 0.5f);
                    b.Color = GenUtil.Vary(b, Color.Lerp(red, redDark, b.Rand(0f, 0.6f)), 0.05f);
                    b.Push(); b.TRS(c, rot, Vector3.one);
                    b.Box(Vector3.zero, new Vector3(bw - 0.01f, by1 - by0, 0.14f));
                    b.Color = redDark;
                    b.Box(new Vector3(bw * 0.5f - 0.03f, 0, 0.08f), new Vector3(0.06f, by1 - by0, 0.03f));
                    b.Pop();
                }
            }
            float dW = BarnSpec.DoorWidth, dH = BarnSpec.DoorHeight;
            BoardWall(new Vector3(-hx, 0, hz), Vector3.back, Vector3.left, W, H, hz - dW * 0.5f, hz + dW * 0.5f, dH, true);   // batı (kapılı)
            BoardWall(new Vector3(hx, 0, -hz), Vector3.forward, Vector3.right, W, H, -1, -1, 0, true);                       // doğu
            BoardWall(new Vector3(-hx, 0, -hz), Vector3.right, Vector3.back, L, H, -1, -1, 0, false);                         // güney
            BoardWall(new Vector3(hx, 0, hz), Vector3.left, Vector3.forward, L, H, -1, -1, 0, false);                         // kuzey
            // beyaz köşe ve kapı pervazları
            b.Color = Pal.Cream;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    b.Box(new Vector3(sx * (hx + 0.02f), F + H * 0.5f, sz * (hz + 0.02f)), new Vector3(0.22f, H, 0.22f));
            b.Box(new Vector3(-hx - 0.09f, F + dH + 0.08f, 0), new Vector3(0.12f, 0.16f, dW + 0.4f));
            b.Box(new Vector3(-hx - 0.09f, F + dH * 0.5f, -dW * 0.5f - 0.1f), new Vector3(0.12f, dH, 0.16f));
            b.Box(new Vector3(-hx - 0.09f, F + dH * 0.5f, dW * 0.5f + 0.1f), new Vector3(0.12f, dH, 0.16f));
            // [Kapılar] çift kanat artık ayrı menteşeli mesh'ler (DoorsGen "Door_BarnL/R" + HingedDoor)
            // samanlık kapağı
            b.Color = Pal.Cream;
            b.Box(new Vector3(-hx - 0.09f, F + H + 1.0f, 0), new Vector3(0.1f, 1.1f, 1.2f));
            b.Color = redDark;
            b.Box(new Vector3(-hx - 0.12f, F + H + 1.0f, 0), new Vector3(0.06f, 0.9f, 1.0f));
            b.Color = Pal.MetalDark;
            b.Plank(new Vector3(-hx - 0.1f, F + H + 2.05f, 0), new Vector3(-hx - 0.9f, F + H + 2.05f, 0), 0.12f, 0.12f, Vector3.up); // vinç kirişi
            // pencereler (koyu)
            for (int i = -1; i <= 1; i += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = new Vector3(i * 2.4f, F + 2.2f, s * (hz + 0.08f));
                    b.Color = Pal.Cream;
                    b.Box(c, new Vector3(0.95f, 0.75f, 0.06f));
                    // [LEFTOVERS] koyu cam; yalnız ambar lambasına (BarnLamp, yerel -5.9, 3.3, 1.9, r=6) yakın cam soluk sıcak
                    float glow = Mathf.Clamp01((1f - Vector3.Distance(c, new Vector3(-5.9f, 3.3f, 1.9f)) / 6f) * 1.6f);
                    b.Push(); b.TRS(c + new Vector3(0, 0, s * 0.02f), Quaternion.LookRotation(new Vector3(0, 0, s), Vector3.up), Vector3.one);
                    GenUtil.DarkGlassPane(b, Vector3.zero, 0.8f, 0.6f, 0.05f, glow);
                    b.Color = Pal.Cream; // kayıtlar
                    b.Box(new Vector3(0, 0, 0.03f), new Vector3(0.04f, 0.6f, 0.02f));
                    b.Box(new Vector3(0, 0, 0.03f), new Vector3(0.8f, 0.04f, 0.02f));
                    b.Pop();
                }
            // çatı (metal oluklu)
            float over = 0.5f, overX = 0.45f;
            float eaveZ = hz + over;
            float slopeLen = eaveZ / Mathf.Cos(pitch);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 ridgeP = new Vector3(0, ridge + 0.05f, 0);
                Vector3 eaveP = new Vector3(0, ridge + 0.05f - eaveZ * Mathf.Tan(pitch), s * eaveZ);
                Quaternion q = Quaternion.LookRotation((eaveP - ridgeP).normalized, Vector3.up);
                Vector3 mid = (ridgeP + eaveP) * 0.5f;
                b.Color = Pal.RoofTealDark;
                b.Push(); b.TRS(mid, q, Vector3.one);
                b.Box(new Vector3(0, -0.04f, 0), new Vector3(L + overX * 2, 0.08f, slopeLen));
                int ribs = Mathf.RoundToInt((L + overX * 2) / 0.4f);
                for (int r = 0; r <= ribs; r++)
                {
                    float x = -hx - overX + r * (L + overX * 2) / ribs;
                    b.Color = GenUtil.Vary(b, (r / 6) % 3 == 1 ? Pal.Mix(Pal.Rust, Pal.Steel, 0.5f) : Pal.Steel, 0.05f);
                    b.Box(new Vector3(x, 0.02f, 0), new Vector3(0.06f, 0.06f, slopeLen));
                }
                b.Pop();
                col.Push(); col.TRS(mid, q, Vector3.one);
                col.Box(Vector3.zero, new Vector3(L + overX * 2, 0.2f, slopeLen));
                col.Pop();
            }
            b.Color = Pal.Iron;
            b.Push(); b.Translate(0, ridge + 0.1f, 0); b.Rotate(45f, 0, 0);
            b.Box(Vector3.zero, new Vector3(L + overX * 2 + 0.05f, 0.2f, 0.2f));
            b.Pop();
            // havalandırma kubbesi
            b.Color = Pal.Cream;
            b.BoxBottom(new Vector3(0, ridge - 0.1f, 0), new Vector3(1.0f, 0.9f, 1.0f));
            b.Color = Pal.RoofTealDark;
            b.Cone(new Vector3(0, ridge + 0.8f, 0), 0.85f, 0.6f, 4, true, 45f);
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(0, ridge + 1.4f, 0), new Vector3(0, ridge + 2.2f, 0), 0.02f, 4);
            b.Plank(new Vector3(-0.35f, ridge + 2.0f, 0), new Vector3(0.35f, ridge + 2.0f, 0), 0.02f, 0.15f, Vector3.up);
            // iç direkler
            b.Color = Pal.WoodDark;
            for (int i = -1; i <= 1; i++)
            {
                b.BevelBox(new Vector3(i * 3.2f, F + H * 0.5f, 0), new Vector3(0.22f, H, 0.22f), 0.03f);
                col.Box(new Vector3(i * 3.2f, F + H * 0.5f, 0), new Vector3(0.22f, H, 0.22f));
                b.BevelBox(new Vector3(i * 3.2f, F + H - 0.1f, 0), new Vector3(0.2f, 0.2f, W - 0.2f), 0.03f);
            }
            // çarpışma duvarları
            col.Box(new Vector3(hx - 0.07f, F + H * 0.5f, 0), new Vector3(0.14f, H, W));
            col.Box(new Vector3(0, F + H * 0.5f, -hz + 0.07f), new Vector3(L, H, 0.14f));
            col.Box(new Vector3(0, F + H * 0.5f, hz - 0.07f), new Vector3(L, H, 0.14f));
            float side = (W - dW) * 0.5f;
            col.Box(new Vector3(-hx + 0.07f, F + H * 0.5f, -hz + side * 0.5f), new Vector3(0.14f, H, side));
            col.Box(new Vector3(-hx + 0.07f, F + H * 0.5f, hz - side * 0.5f), new Vector3(0.14f, H, side));
            col.Box(new Vector3(-hx + 0.07f, F + dH + (H - dH) * 0.5f, 0), new Vector3(0.14f, H - dH, dW));
            col.Box(new Vector3(-hx + 0.07f, F + H + (ridge - F - H) * 0.4f, 0), new Vector3(0.14f, (ridge - F - H) * 0.8f, W * 0.5f));
            col.Box(new Vector3(hx - 0.07f, F + H + (ridge - F - H) * 0.4f, 0), new Vector3(0.14f, (ridge - F - H) * 0.8f, W * 0.5f));

            var info = Models.Save(b, "Barn", "Buildings");
            Models.SaveCollider(info, col);
        }

        // ================================================================== İSKELE
        static void BuildDock()
        {
            var b = new MeshBuilder(51) { Jitter = 0.04f };
            var col = new MeshBuilder(52);
            float L = DockSpec.Length, W = DockSpec.Width;
            float pw = DockSpec.PlatformHalfWidth, pd = DockSpec.PlatformDepth;
            // kara rampası (z 0..+2.2, aşağı eğimli)
            float rampLen = 2.4f, rampDrop = 0.55f;
            int rampBoards = 8;
            for (int i = 0; i < rampBoards; i++)
            {
                float t = (i + 0.5f) / rampBoards;
                float z = t * rampLen, y = -t * rampDrop;
                b.Color = GenUtil.Vary(b, Color.Lerp(Pal.WoodGrey, Pal.Wood, b.Rand(0f, 0.4f)), 0.06f);
                b.Push(); b.Translate(0, y - 0.04f, z); b.Rotate(Mathf.Atan2(rampDrop, rampLen) * Mathf.Rad2Deg, b.Rand(-1f, 1f), 0);
                b.BevelBox(Vector3.zero, new Vector3(W, 0.08f, rampLen / rampBoards - 0.03f), 0.015f);
                b.Pop();
            }
            col.Push(); col.Translate(0, -rampDrop * 0.5f - 0.05f, rampLen * 0.5f); col.Rotate(Mathf.Atan2(rampDrop, rampLen) * Mathf.Rad2Deg, 0, 0);
            col.Box(Vector3.zero, new Vector3(W, 0.12f, rampLen + 0.1f));
            col.Pop();
            // ana iskele tahtaları
            float bw = 0.3f;
            int nb = Mathf.FloorToInt(L / bw);
            for (int i = 0; i < nb; i++)
            {
                float z = -(i + 0.5f) * bw;
                if (z < -L + pd) { }
                float width = (-z > L - pd) ? pw * 2 : W;
                b.Color = GenUtil.Vary(b, Color.Lerp(Pal.WoodGrey, Pal.Mix(Pal.Wood, Pal.WoodGrey, 0.5f), b.Rand(0f, 1f)), 0.07f);
                if (i % 13 == 7) b.Color = Pal.Mix(Pal.WoodGreyDark, Pal.Moss, 0.2f);
                b.Push(); b.Translate(b.Rand(-0.03f, 0.03f), -0.04f + b.Rand(-0.01f, 0.01f), z); b.Rotate(0, b.Rand(-1.2f, 1.2f), b.Rand(-0.6f, 0.6f));
                b.BevelBox(Vector3.zero, new Vector3(width - b.Rand(0f, 0.06f), 0.08f, bw - 0.035f), 0.015f);
                b.Pop();
                // çiviler
                b.Color = Pal.MetalDark;
                b.Box(new Vector3(-W * 0.35f, 0.002f, z), new Vector3(0.03f, 0.01f, 0.03f));
                b.Box(new Vector3(W * 0.35f, 0.002f, z), new Vector3(0.03f, 0.01f, 0.03f));
            }
            col.Box(new Vector3(0, -0.12f, -(L - pd) * 0.5f), new Vector3(W, 0.24f, L - pd));
            col.Box(new Vector3(0, -0.12f, -L + pd * 0.5f), new Vector3(pw * 2, 0.24f, pd));
            // kirişler
            b.Color = Pal.WoodGreyDark;
            for (int s = -1; s <= 1; s += 2)
                b.Box(new Vector3(s * (W * 0.5f - 0.2f), -0.18f, -L * 0.5f), new Vector3(0.14f, 0.2f, L));
            b.Box(new Vector3(-pw + 0.3f, -0.18f, -L + pd * 0.5f), new Vector3(0.14f, 0.2f, pd));
            b.Box(new Vector3(pw - 0.3f, -0.18f, -L + pd * 0.5f), new Vector3(0.14f, 0.2f, pd));
            // kazıklar
            void Piling(Vector3 top)
            {
                b.Color = GenUtil.Vary(b, Pal.WoodGreyDark, 0.06f);
                b.Cylinder(top + Vector3.down * 4.5f, 0.15f, 0.14f, 4.65f, 7, false, true, b.Rand(0, 50));
                b.Color = Pal.Mix(Pal.Moss, Pal.WoodGreyDark, 0.4f);
                b.Cylinder(top + Vector3.down * 1.9f, 0.165f, 0.16f, 0.6f, 7, false, false);
                b.Color = Pal.Rope;
                b.Torus(top + Vector3.down * 0.35f, 0.17f, 0.03f, 8, 4);
            }
            for (float z = -1.5f; z > -L + pd; z -= 3.2f)
                for (int s = -1; s <= 1; s += 2) Piling(new Vector3(s * (W * 0.5f + 0.05f), 0.15f, z));
            for (int s = -1; s <= 1; s += 2)
            {
                Piling(new Vector3(s * (pw + 0.05f), 0.15f, -L + pd));
                Piling(new Vector3(s * (pw + 0.05f), 0.15f, -L));
                Piling(new Vector3(s * (pw * 0.3f), 0.15f, -L - 0.08f));
            }
            // babalar
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 p = new Vector3(s * (pw - 0.35f), 0f, -L + 0.45f);
                b.Color = Pal.MetalDark;
                b.Cylinder(p, 0.16f, 0.13f, 0.4f, 8);
                b.Cylinder(p + Vector3.up * 0.4f, 0.2f, 0.2f, 0.06f, 8);
                col.Box(p + Vector3.up * 0.23f, new Vector3(0.36f, 0.46f, 0.36f));
                b.Color = Pal.Rope;
                b.Torus(p + Vector3.up * 0.15f, 0.17f, 0.035f, 8, 4);
            }
            Vector3 b2 = new Vector3(W * 0.5f - 0.2f, 0f, -11f);
            b.Color = Pal.MetalDark;
            b.Cylinder(b2, 0.13f, 0.11f, 0.35f, 8);
            b.Cylinder(b2 + Vector3.up * 0.35f, 0.17f, 0.17f, 0.05f, 8);
            // halat kangalı
            b.Color = Pal.Rope;
            for (int k = 0; k < 4; k++) b.Torus(new Vector3(-pw + 0.9f, 0.04f + k * 0.055f, -L + 1.0f), 0.32f - k * 0.02f, 0.035f, 12, 4);
            // merdiven (doğu tarafı, suya iniyor)
            b.Color = Pal.WoodGreyDark;
            float lx = pw + 0.12f, lz = -L + 2.6f;
            b.Box(new Vector3(lx, -1.3f, lz - 0.3f), new Vector3(0.07f, 2.8f, 0.07f));
            b.Box(new Vector3(lx, -1.3f, lz + 0.3f), new Vector3(0.07f, 2.8f, 0.07f));
            for (int k = 0; k < 6; k++) b.Box(new Vector3(lx, -0.3f - k * 0.42f, lz), new Vector3(0.06f, 0.05f, 0.6f));
            // can simidi direği
            b.Color = Pal.WoodGrey;
            b.Box(new Vector3(-pw + 0.25f, 0.6f, -L + 3.2f), new Vector3(0.1f, 1.2f, 0.1f));
            b.Color = Pal.White;
            b.Push(); b.Translate(-pw + 0.17f, 0.85f, -L + 3.2f); b.Rotate(0, 0, 90f);
            b.Torus(Vector3.zero, 0.28f, 0.08f, 12, 6);
            b.Pop();
            b.Color = Pal.ClothRed;
            for (int k = 0; k < 4; k++)
            {
                b.Push(); b.Translate(-pw + 0.17f, 0.85f, -L + 3.2f); b.Rotate(k * 90f + 45f, 0, 0); b.Rotate(0, 0, 90f);
                b.Torus(Vector3.zero, 0.28f, 0.085f, 3, 6, 25f);
                b.Pop();
            }
            var info = Models.Save(b, "Dock", "Buildings");
            Models.SaveCollider(info, col);
        }
    }
}
