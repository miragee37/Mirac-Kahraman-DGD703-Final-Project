// [M5 sanat] Gece 4 "Kör Gece" (ay tutulması): TELSİZ KULÜBESİ (kazıklı tahta baraka, kafes anten direği + kırmızı lamba, içeride masa üstünde
// kadranlı lambalı telsiz, patikadan taş basamaklı iz + işaret direği), ENKAZ AVI (4 kıyı noktasında kırık kaburga / omurga / sandık / varil /
// yırtık yelken yığınları + LootSpot'lar), DEĞERLİ EŞYALAR (gümüş pusula, gemi çanı, pirinç dürbün, altın külçe sandığı — 2 kişilik).
// Sadece görsel + collider + adlı çocuk/pivot; oynanış/ağ kodu bunların üstüne kurulur. Tutulma ışığı: Fener.Visual.EclipseVisual (çalışma zamanı).
// Konumlar/adlar: Fener.Visual.StationAnchors "[M5 sanat]". Prefab şeması: docs/progress/README.md "M5 sanat".
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class M5Gen
    {
        static readonly Color Tar = Pal.Mix(Pal.WoodDeep, Pal.Black, 0.38f);
        static readonly Color Tin = Pal.Mix(Pal.Steel, Pal.StoneDark, 0.35f);
        static readonly Color Bakelite = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.45f);
        static readonly Color Algae = Pal.Mix(Pal.PineDark, Pal.Black, 0.35f);
        static readonly Color Silver = Pal.Mix(Pal.Steel, Pal.White, 0.45f);
        static readonly Color Bronze = Pal.Mix(Pal.Brass, Pal.Copper, 0.35f);
        static Color Ink => Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);

        static float F => StationAnchors.RadioHutFloorLocal;
        static float HX => StationAnchors.RadioHutWidth * 0.5f;
        static float HZ => StationAnchors.RadioHutDepth * 0.5f;
        /// <summary>Kapı önü basamak sayısı (zemin → taban).</summary>
        static int s_Steps; static float s_StepGround;
        static (Vector3 pos, Quaternion rot) s_TrailSign;

        public static void Build()
        {
            RadioHut();
            RadioSet();
            Trail();
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++) WreckSite(i);
            SilverCompass();
            ShipBell();
            Spyglass();
            GoldIngotCrate();
        }

        // ================================================================== yardımcılar
        static Vector3 HutRoot => StationAnchors.RadioHutPos;
        static float HutYaw => StationAnchors.RadioHutYaw;
        static float GL(float x, float z) => StationGen.GroundLocal(HutRoot, HutYaw, new Vector2(x, z));

        /// <summary>a → c duvar hattı boyunca dikey tahtalar. top(t) = tahta tepesi (t 0..1), gap(t) → (alt, üst) boşluk (yoksa null).</summary>
        static void BoardWall(MeshBuilder b, Vector2 a, Vector2 c, float bottom, System.Func<float, float> top, System.Func<float, Vector2?> gap, Color baseCol, float outward)
        {
            Vector2 d = c - a; float len = d.magnitude; Vector2 dir = d / len;
            float ang = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
            float s = 0f; int i = 0;
            while (s < len - 0.02f)
            {
                float w = Mathf.Min(b.Rand(0.17f, 0.26f), len - s);
                float t = (s + w * 0.5f) / len;
                Vector2 m = a + dir * (s + w * 0.5f);
                float tp = top(t) + b.Rand(-0.03f, 0.02f);
                var g = gap(t);
                b.Color = GenUtil.Vary(b, i % 3 == 0 ? Pal.Mix(baseCol, Pal.WoodGrey, 0.35f) : baseCol, 0.07f);
                void Seg(float y0, float y1)
                {
                    if (y1 - y0 < 0.04f) return;
                    b.Push(); b.Translate(new Vector3(m.x, (y0 + y1) * 0.5f, m.y)); b.Rotate(0, ang, b.Rand(-1.2f, 1.2f));
                    b.BevelBox(new Vector3(0, 0, outward * b.Rand(0f, 0.012f)), new Vector3(w - 0.012f, y1 - y0, 0.05f), 0.008f);
                    b.Pop();
                }
                if (g.HasValue) { Seg(bottom, g.Value.x); Seg(g.Value.y, tp); }
                else Seg(bottom, tp);
                s += w; i++;
            }
        }

        static void Bucket(MeshBuilder b, Vector3 p, Color c)
        {
            b.SetSlot("Metal"); b.Color = c;
            b.Tube(p, 0.13f, 0.15f, 0.115f, 0.135f, 0.26f, 10);
            b.Cylinder(p + new Vector3(0, 0.005f, 0), 0.13f, 0.13f, 0.02f, 10);
            b.SetSlot("Main");
        }

        static void Crate(MeshBuilder b, Vector3 c, Vector3 size, float yaw, Color col, bool broken = false)
        {
            b.Push(); b.Translate(c); b.Rotate(0, yaw, 0);
            int n = 4; float h = size.y / n;
            for (int k = 0; k < n; k++)
            {
                if (broken && k == n - 1) continue;
                b.Color = GenUtil.Vary(b, col, 0.08f);
                b.BevelBox(new Vector3(0, -size.y * 0.5f + h * (k + 0.5f), 0), new Vector3(size.x, h - 0.012f, size.z), 0.01f);
            }
            b.Color = Pal.Mul(col, 0.72f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                b.Box(new Vector3(sx * (size.x * 0.5f - 0.025f), 0, sz * (size.z * 0.5f - 0.025f)), new Vector3(0.06f, size.y + 0.01f, 0.06f));
            if (broken)
            {
                b.Color = Pal.Mix(Pal.GrassDry, Pal.Rope, 0.5f); // pakette saman
                b.Box(new Vector3(0, size.y * 0.5f - h * 0.8f, 0), new Vector3(size.x * 0.85f, 0.08f, size.z * 0.85f));
                b.Color = GenUtil.Vary(b, col, 0.08f);
                b.Push(); b.Translate(size.x * 0.4f, size.y * 0.5f + 0.02f, 0); b.Rotate(0, 0, -38f); b.BevelBox(new Vector3(0, 0, 0), new Vector3(size.x * 0.6f, 0.04f, size.z * 0.28f), 0.008f); b.Pop();
            }
            b.Pop();
        }

        static void BarrelShape(MeshBuilder b, float r, float h, Color wood)
        {
            var prof = new List<Vector2> { new Vector2(0, 0), new Vector2(r * 0.86f, 0), new Vector2(r, h * 0.5f), new Vector2(r * 0.86f, h), new Vector2(0, h) };
            b.Color = GenUtil.Vary(b, wood, 0.06f);
            b.Lathe(prof, 12, 0, s => GenUtil.Vary(b, s % 2 == 0 ? wood : Pal.Mul(wood, 0.9f), 0.05f));
            b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.5f);
            foreach (float y in new[] { 0.12f, 0.88f }) b.Tube(new Vector3(0, h * y - 0.02f, 0), r * 0.97f, r * 0.97f, r * 0.9f, r * 0.9f, 0.04f, 12);
            b.SetSlot("Main");
        }

        // ---- tabela ikonu: anten + dalgalar (yazı yok: ART_BIBLE)
        static void IconRadio(MeshBuilder b)
        {
            b.Color = Ink;
            b.Box(new Vector3(-0.02f, -0.01f, 0), new Vector3(0.016f, 0.14f, 0.004f));
            b.Push(); b.Translate(-0.02f, -0.08f, 0); b.Rotate(0, 0, 22f); b.Box(new Vector3(0, 0.035f, 0), new Vector3(0.012f, 0.08f, 0.004f)); b.Pop();
            b.Push(); b.Translate(-0.02f, -0.08f, 0); b.Rotate(0, 0, -22f); b.Box(new Vector3(0, 0.035f, 0), new Vector3(0.012f, 0.08f, 0.004f)); b.Pop();
            b.Color = Pal.LhRed; b.Box(new Vector3(-0.02f, 0.07f, 0.001f), new Vector3(0.03f, 0.03f, 0.004f));
            b.Color = Ink;
            for (int k = 0; k < 3; k++)
            {
                float r = 0.04f + k * 0.03f;
                foreach (float a in new[] { -35f, 0f, 35f }) { b.Push(); b.Translate(-0.02f, 0.07f, 0.001f); b.Rotate(0, 0, a); b.Box(new Vector3(r, 0, 0), new Vector3(0.01f, 0.022f, 0.004f)); b.Pop(); }
            }
        }

        // ================================================================== TELSİZ KULÜBESİ (kabuk + iç + anten)
        static void RadioHut()
        {
            var b = new MeshBuilder(5101) { Jitter = 0.04f };
            b.SetSlot("Main");
            float f = F, hx = HX, hz = HZ, fh = StationAnchors.RadioHutFrontH, bh = StationAnchors.RadioHutBackH;
            float dx0 = StationAnchors.RadioDoorX - StationAnchors.RadioDoorWidth * 0.5f, dx1 = StationAnchors.RadioDoorX + StationAnchors.RadioDoorWidth * 0.5f, dh = StationAnchors.RadioDoorHeight;
            float TopZ(float z) => f + Mathf.Lerp(bh, fh, (z + hz) / (2f * hz));   // tek eğimli çatı: arka yüksek

            // ---- kazıklar (taş + ahşap) ve taban kirişi
            foreach (var p in new[] { new Vector2(-hx, -hz), new Vector2(hx, -hz), new Vector2(-hx, hz), new Vector2(hx, hz), new Vector2(0f, -hz), new Vector2(0f, hz) })
            {
                Vector2 q = new Vector2(p.x * 0.94f, p.y * 0.92f);
                float g = GL(q.x, q.y);
                b.Color = GenUtil.Vary(b, Pal.Stone, 0.08f);
                b.Push(); b.Translate(q.x, g - 0.12f, q.y); b.Rotate(0, b.Rand(0, 90f), 0);
                b.BevelBox(new Vector3(0, 0.1f, 0), new Vector3(0.42f, 0.24f, 0.38f), 0.05f); b.Pop();
                b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.06f);
                float h = Mathf.Max(0.05f, f - 0.12f - (g + 0.1f));
                b.BevelBox(new Vector3(q.x, g + 0.1f + h * 0.5f, q.y), new Vector3(0.16f, h, 0.16f), 0.02f);
            }
            b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.05f);
            b.BevelBox(new Vector3(0, f - 0.09f, -hz + 0.05f), new Vector3(2 * hx + 0.1f, 0.16f, 0.16f), 0.02f);
            b.BevelBox(new Vector3(0, f - 0.09f, hz - 0.05f), new Vector3(2 * hx + 0.1f, 0.16f, 0.16f), 0.02f);
            b.BevelBox(new Vector3(-hx + 0.05f, f - 0.09f, 0), new Vector3(0.16f, 0.16f, 2 * hz), 0.02f);
            b.BevelBox(new Vector3(hx - 0.05f, f - 0.09f, 0), new Vector3(0.16f, 0.16f, 2 * hz), 0.02f);
            // ---- döşeme
            for (float x = -hx + 0.02f; x < hx - 0.02f;)
            {
                float w = Mathf.Min(b.Rand(0.2f, 0.28f), hx - 0.02f - x);
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodGrey, Pal.Wood, 0.4f), 0.07f);
                b.Box(new Vector3(x + w * 0.5f, f - 0.025f, 0), new Vector3(w - 0.01f, 0.05f, 2 * hz - 0.04f));
                x += w;
            }
            // ---- duvarlar (dikey tahta) — kapı ön duvarda, pencere sağ (+X) duvarda
            Color wall = Pal.Mix(Pal.WoodGrey, Pal.RoofTeal, 0.18f);   // tuzdan solmuş, eski yeşilimsi boya
            BoardWall(b, new Vector2(-hx, -hz), new Vector2(hx, -hz), f, t => f + bh, t => null, wall, -1f);   // arka
            BoardWall(b, new Vector2(hx, hz), new Vector2(-hx, hz), f, t => f + fh, t =>
            {
                float x = Mathf.Lerp(hx, -hx, t);
                return x > dx0 - 0.02f && x < dx1 + 0.02f ? new Vector2(f - 1f, f + dh) : (Vector2?)null;
            }, wall, 1f);                                                                                           // ön
            BoardWall(b, new Vector2(-hx, hz), new Vector2(-hx, -hz), f, t => TopZ(Mathf.Lerp(hz, -hz, t)), t => null, wall, -1f); // sol
            BoardWall(b, new Vector2(hx, -hz), new Vector2(hx, hz), f, t => TopZ(Mathf.Lerp(-hz, hz, t)), t =>
            {
                float z = Mathf.Lerp(-hz, hz, t);
                return Mathf.Abs(z) < 0.36f ? new Vector2(f + 1.0f, f + 1.58f) : (Vector2?)null;
            }, wall, 1f);                                                                                           // sağ (pencere)
            // köşe dikmeleri + üst kuşak
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                { float top = TopZ(sz * hz); b.BevelBox(new Vector3(sx * (hx + 0.02f), (f + top) * 0.5f, sz * (hz + 0.02f)), new Vector3(0.12f, top - f, 0.12f), 0.015f); }
            // kapı kasası + üst lento
            b.Color = GenUtil.Vary(b, Pal.LhWhite, 0.05f) * 0.85f;
            foreach (float x in new[] { dx0 - 0.04f, dx1 + 0.04f }) b.BevelBox(new Vector3(x, f + dh * 0.5f, hz + 0.04f), new Vector3(0.09f, dh, 0.06f), 0.01f);
            b.BevelBox(new Vector3((dx0 + dx1) * 0.5f, f + dh + 0.05f, hz + 0.04f), new Vector3(dx1 - dx0 + 0.24f, 0.1f, 0.07f), 0.01f);
            // pencere: kasa + koyu cam + çapraz kayıt
            b.Color = GenUtil.Vary(b, Pal.LhWhite, 0.05f) * 0.85f;
            b.Push(); b.Translate(hx + 0.035f, f + 1.29f, 0f); b.Rotate(0, 90f, 0);
            b.Box(new Vector3(0, 0.31f, 0), new Vector3(0.82f, 0.07f, 0.06f)); b.Box(new Vector3(0, -0.31f, 0), new Vector3(0.86f, 0.08f, 0.08f));
            b.Box(new Vector3(-0.38f, 0, 0), new Vector3(0.07f, 0.62f, 0.06f)); b.Box(new Vector3(0.38f, 0, 0), new Vector3(0.07f, 0.62f, 0.06f));
            b.Box(new Vector3(0, 0, 0.01f), new Vector3(0.7f, 0.035f, 0.03f)); b.Box(new Vector3(0, 0, 0.01f), new Vector3(0.035f, 0.55f, 0.03f));
            GenUtil.DarkGlassPane(b, new Vector3(0, 0, -0.01f), 0.7f, 0.55f, 0.02f, 0.08f);
            b.SetSlot("Main");
            // kırık kepenk (tek kanat, açık sarkık)
            b.Color = GenUtil.Vary(b, Pal.Mix(Pal.RoofTeal, Pal.WoodGrey, 0.4f), 0.05f);
            b.Push(); b.Translate(0.42f, -0.05f, 0.04f); b.Rotate(0, -20f, -8f); b.BevelBox(new Vector3(0.2f, 0, 0), new Vector3(0.4f, 0.6f, 0.035f), 0.008f); b.Pop();
            b.Pop();

            // ---- çatı: kirişler + oluklu teneke (bir levha paslı yama), kenarda katran kâğıdı
            float pitch = Mathf.Atan2(bh - fh, 2f * hz) * Mathf.Rad2Deg;
            float midY = f + (bh + fh) * 0.5f + 0.06f;
            b.Push(); b.Translate(0, midY, 0); b.Rotate(pitch, 0, 0);
            float rl = 2f * hz / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.8f;
            b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.05f);
            for (int k = 0; k < 5; k++) b.BevelBox(new Vector3(-hx + 0.05f + k * (2f * hx - 0.1f) / 4f, -0.06f, 0.05f), new Vector3(0.09f, 0.11f, rl), 0.012f);
            float sheetW = (2f * hx + 0.7f) / 4f;
            for (int k = 0; k < 4; k++)
            {
                float x = -hx - 0.35f + sheetW * (k + 0.5f);
                Color c = k == 2 ? Pal.Mix(Pal.Rust, Tin, 0.35f) : GenUtil.Vary(b, Tin, 0.06f);
                b.SetSlot("Metal"); b.Color = c;
                b.Push(); b.Translate(x, 0.01f + k * 0.006f, 0.05f + b.Rand(-0.04f, 0.04f)); b.Rotate(0, b.Rand(-1.5f, 1.5f), b.Rand(-1f, 1f));
                b.Box(Vector3.zero, new Vector3(sheetW + 0.05f, 0.015f, rl));
                b.Color = Pal.Mul(c, 1.08f);
                for (int r = 0; r < 5; r++) b.Box(new Vector3(-sheetW * 0.5f + sheetW * (r + 0.5f) / 5f, 0.016f, 0), new Vector3(0.035f, 0.022f, rl));
                if (k == 2) { b.Color = Pal.Mul(Pal.Rust, 0.7f); b.Box(new Vector3(0.05f, 0.03f, -0.3f), new Vector3(0.4f, 0.01f, 0.5f)); }
                b.Pop();
            }
            b.SetSlot("Main");
            b.Color = Tar; // ön ve arka kenar pervazı
            b.Box(new Vector3(0, -0.01f, rl * 0.5f), new Vector3(2f * hx + 0.75f, 0.09f, 0.05f));
            b.Box(new Vector3(0, -0.01f, -rl * 0.5f), new Vector3(2f * hx + 0.75f, 0.09f, 0.05f));
            // çatıya yatırılmış taşlar (rüzgâr) + izolatör
            b.Color = GenUtil.Vary(b, Pal.StoneDark, 0.08f);
            b.Icosphere(new Vector3(-0.9f, 0.08f, 0.6f), new Vector3(0.14f, 0.08f, 0.12f), 1);
            b.Icosphere(new Vector3(1.1f, 0.08f, -0.4f), new Vector3(0.12f, 0.07f, 0.11f), 1);
            b.Pop();
            Vector3 roofIns = new Vector3(-hx + 0.25f, TopZ(-hz + 0.3f) + 0.25f, -hz + 0.3f);
            b.Color = Pal.WoodDeep; b.Rod(roofIns + Vector3.down * 0.28f, roofIns, 0.025f, 5);
            b.Color = Pal.Porcelain; b.Cylinder(roofIns, 0.04f, 0.03f, 0.07f, 8);

            // ---- kapı önü basamakları (zemin → taban)
            float gd = GL(StationAnchors.RadioDoorX, hz + 0.5f);
            float rise = f - gd; s_StepGround = gd;
            s_Steps = Mathf.Clamp(Mathf.RoundToInt(rise / 0.2f) - 1, 0, 5);
            for (int k = 0; k < s_Steps; k++)
            {
                float top = f - rise * (k + 1) / (s_Steps + 1);
                float z = hz + 0.17f + k * 0.3f;
                float g = GL(StationAnchors.RadioDoorX, z + 0.15f);
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.06f);
                b.BevelBox(new Vector3(StationAnchors.RadioDoorX, top - 0.03f, z + 0.15f), new Vector3(StationAnchors.RadioDoorWidth + 0.1f, 0.06f, 0.32f), 0.01f);
                b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.06f);
                foreach (int sx in new[] { -1, 1 }) b.Box(new Vector3(StationAnchors.RadioDoorX + sx * 0.55f, (top + g - 0.1f) * 0.5f, z + 0.15f), new Vector3(0.06f, Mathf.Max(0.05f, top - g + 0.1f), 0.3f));
            }
            // ---- sökük kapı kanadı: dışarıda duvara yaslı (menteşeleri kopmuş)
            {
                float gx = GL(dx0 - 0.75f, hz + 0.32f);
                b.Push(); b.Translate(dx0 - 0.75f, gx, hz + 0.3f); b.Rotate(-12f, 4f, 3f);
                for (int k = 0; k < 5; k++) { b.Color = GenUtil.Vary(b, Pal.Mix(Pal.RoofTeal, Pal.WoodGrey, 0.45f), 0.07f); b.BevelBox(new Vector3(-0.4f + k * 0.2f, 0.98f, 0), new Vector3(0.19f, 1.96f - (k == 3 ? 0.25f : 0f), 0.04f), 0.006f); }
                b.Color = Pal.WoodDark; b.Box(new Vector3(0, 0.45f, 0.03f), new Vector3(0.95f, 0.1f, 0.03f)); b.Box(new Vector3(0, 1.5f, 0.03f), new Vector3(0.95f, 0.1f, 0.03f));
                b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.6f); b.Box(new Vector3(-0.42f, 1.5f, 0.05f), new Vector3(0.22f, 0.04f, 0.01f)); b.SetSlot("Main");
                b.Pop();
            }

            // ---- İÇ: masa, tabure, raf + aküler, harita, yatak sandığı
            float tz = -hz + 0.45f, tx = StationAnchors.RadioSetLocal.x, top0 = f + 0.8f;
            b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
            b.BevelBox(new Vector3(tx + 0.15f, top0 - 0.025f, tz), new Vector3(1.75f, 0.05f, 0.72f), 0.01f);
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                b.Box(new Vector3(tx + 0.15f + sx * 0.78f, f + 0.39f, tz + sz * 0.3f), new Vector3(0.06f, 0.78f, 0.06f));
            b.Box(new Vector3(tx + 0.15f, f + 0.2f, tz - 0.3f), new Vector3(1.5f, 0.05f, 0.03f));
            // masa üstü: kulaklık, telgraf anahtarı, seyir defteri, kurşun kalem, maşrapa
            b.Color = Bakelite;
            b.Push(); b.Translate(tx + 0.55f, top0 + 0.04f, tz + 0.08f); b.Rotate(0, 20f, 0); b.Torus(Vector3.zero, 0.09f, 0.008f, 10, 3, 180f); b.Pop();
            b.Push(); b.Translate(tx + 0.55f, top0, tz + 0.08f); b.Rotate(0, 20f, 0);
            b.Cylinder(new Vector3(-0.09f, 0, 0), 0.04f, 0.04f, 0.03f, 10); b.Cylinder(new Vector3(0.09f, 0, 0), 0.04f, 0.04f, 0.03f, 10); b.Pop();
            b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.04f); b.Box(new Vector3(tx + 0.7f, top0 + 0.015f, tz + 0.25f), new Vector3(0.16f, 0.03f, 0.1f));
            b.SetSlot("Metal"); b.Color = Pal.Brass;
            b.Push(); b.Translate(tx + 0.7f, top0 + 0.05f, tz + 0.25f); b.Rotate(0, 0, 6f); b.Box(Vector3.zero, new Vector3(0.13f, 0.012f, 0.02f)); b.Pop();
            b.Color = Bakelite; b.Cylinder(new Vector3(tx + 0.76f, top0 + 0.055f, tz + 0.25f), 0.018f, 0.018f, 0.015f, 8);
            b.SetSlot("Main");
            b.Color = Pal.Mix(Pal.ClothBlue, Pal.Black, 0.3f); b.Box(new Vector3(tx - 0.55f, top0 + 0.02f, tz + 0.12f), new Vector3(0.26f, 0.04f, 0.19f));
            b.Color = Pal.Paper; b.Box(new Vector3(tx - 0.55f, top0 + 0.043f, tz + 0.12f), new Vector3(0.24f, 0.006f, 0.17f));
            b.Color = Pal.FlowerYellow; b.Push(); b.Translate(tx - 0.45f, top0 + 0.05f, tz + 0.2f); b.Rotate(0, 30f, 90f); b.Cylinder(Vector3.zero, 0.006f, 0.006f, 0.15f, 5); b.Pop();
            b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Cream, Pal.Steel, 0.3f); b.Tube(new Vector3(tx + 0.88f, top0, tz - 0.12f), 0.045f, 0.045f, 0.038f, 0.038f, 0.1f, 10); b.SetSlot("Main");
            // tabure
            Vector3 st = new Vector3(tx + 0.55f, f, tz + 0.55f);
            b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.05f); b.Cylinder(st + new Vector3(0, 0.46f, 0), 0.19f, 0.19f, 0.04f, 10);
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            for (int k = 0; k < 3; k++) { float a = k * 120f * Mathf.Deg2Rad; b.Rod(st + new Vector3(Mathf.Cos(a) * 0.15f, 0.46f, Mathf.Sin(a) * 0.15f), st + new Vector3(Mathf.Cos(a) * 0.21f, 0f, Mathf.Sin(a) * 0.21f), 0.022f, 5); }
            // sol duvar rafı: aküler, yedek lambalar (cam), tel makarası
            float sx0 = -hx + 0.2f;
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            foreach (float y in new[] { 1.15f, 1.6f }) b.BevelBox(new Vector3(sx0, f + y, -0.2f), new Vector3(0.3f, 0.035f, 1.3f), 0.008f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = new Vector3(sx0, f + 1.17f, -0.65f + k * 0.28f);
                b.Color = Pal.Mix(Pal.Black, Pal.ClothGreen, 0.25f); b.BevelBox(p + new Vector3(0, 0.12f, 0), new Vector3(0.2f, 0.24f, 0.22f), 0.015f);
                b.SetSlot("Metal"); b.Color = k == 1 ? Pal.LhRed : Pal.Steel;
                b.Cylinder(p + new Vector3(0.03f, 0.24f, 0.06f), 0.018f, 0.018f, 0.035f, 6); b.Cylinder(p + new Vector3(0.03f, 0.24f, -0.06f), 0.018f, 0.018f, 0.035f, 6);
                b.SetSlot("Main");
            }
            b.SetSlot("Glass"); b.Color = Color.white;
            for (int k = 0; k < 3; k++) b.Sphere(new Vector3(sx0, f + 1.68f + 0.035f, -0.75f + k * 0.12f), 0.035f, 7, 4, new Vector3(1f, 1.6f, 1f));
            b.SetSlot("Main");
            b.Color = Pal.Copper; b.Push(); b.Translate(sx0, f + 1.72f, 0.2f); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.09f, 0.035f, 10, 5); b.Pop();
            b.Color = Pal.WoodDeep; b.Push(); b.Translate(sx0 - 0.02f, f + 1.72f, 0.2f); b.Rotate(0, 0, 90f); b.Cylinder(new Vector3(0, -0.06f, 0), 0.06f, 0.06f, 0.12f, 8); b.Pop();
            // arka duvarda harita (kıyı çizgisi + kırmızı iğneler) ve takvim kâğıdı
            b.Color = Pal.Mix(Pal.Paper, Pal.Sand, 0.3f);
            b.Push(); b.Translate(tx - 0.05f, f + 1.62f, -hz + 0.05f); b.Rotate(0, 0, 2.5f);
            b.Box(Vector3.zero, new Vector3(0.78f, 0.52f, 0.006f));
            b.Color = Pal.Mix(Pal.ClothBlue, Pal.Paper, 0.45f); b.Box(new Vector3(0.12f, -0.02f, 0.004f), new Vector3(0.5f, 0.44f, 0.002f));
            b.Color = Pal.Mix(Pal.Grass, Pal.Paper, 0.35f); b.Box(new Vector3(-0.06f, 0.02f, 0.006f), new Vector3(0.26f, 0.22f, 0.002f));
            b.Color = Ink; for (int k = 0; k < 5; k++) b.Box(new Vector3(0.12f + k * 0.04f, 0.1f - k * 0.045f, 0.008f), new Vector3(0.03f, 0.006f, 0.002f));
            b.Color = Pal.ClothRed; foreach (var pp in new[] { new Vector2(0.28f, -0.1f), new Vector2(0.18f, 0.14f), new Vector2(-0.22f, -0.15f) }) b.Sphere(new Vector3(pp.x, pp.y, 0.012f), 0.012f, 5, 3);
            b.Pop();
            b.Color = Pal.Paper; b.Push(); b.Translate(tx + 0.72f, f + 1.45f, -hz + 0.05f); b.Rotate(0, 0, -4f); b.Box(Vector3.zero, new Vector3(0.22f, 0.3f, 0.005f));
            b.Color = Pal.LhRed; b.Box(new Vector3(0, 0.12f, 0.004f), new Vector3(0.22f, 0.05f, 0.002f));
            b.Color = Ink; for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) b.Box(new Vector3(-0.075f + c * 0.05f, 0.05f - r * 0.05f, 0.004f), new Vector3(0.025f, 0.02f, 0.002f));
            b.Pop();
            // ön sağ köşe: sandık + gaz bidonu
            Crate(b, new Vector3(hx - 0.42f, f + 0.25f, hz - 0.4f), new Vector3(0.6f, 0.5f, 0.5f), 8f, Pal.Wood);
            b.SetSlot("Metal"); b.Color = Pal.FuelRed; b.BevelBox(new Vector3(hx - 0.3f, f + 0.2f, hz - 1.0f), new Vector3(0.18f, 0.4f, 0.3f), 0.03f); b.SetSlot("Main");
            // tavandan sarkan sönük gaz lambası (ışık "HutLamp" prefab'da, kapalı)
            Vector3 lampP = HutLampLocal;
            b.Color = Pal.MetalDark; b.Rod(lampP + Vector3.up * 0.22f, new Vector3(lampP.x, TopZ(lampP.z) - 0.02f, lampP.z), 0.006f, 4);
            b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.3f);
            b.Cylinder(lampP + new Vector3(0, -0.13f, 0), 0.07f, 0.07f, 0.03f, 8); b.Cone(lampP + new Vector3(0, 0.1f, 0), 0.08f, 0.1f, 8);
            b.SetSlot("Glass"); b.Color = Color.white; b.Cylinder(lampP + new Vector3(0, -0.1f, 0), 0.05f, 0.05f, 0.2f, 8);
            b.SetSlot("Main");

            // ---- ANTEN DİREĞİ: üç ayaklı kafes, çapraz bağlar, dipol çubuğu, gergi telleri, besleme kablosu çatıya
            Vector3 mb = StationAnchors.RadioMastLocalXZ; float mg = GL(mb.x, mb.z), H = StationAnchors.RadioMastHeight;
            Vector3 Leg(int k, float y) { float r = Mathf.Lerp(0.26f, 0.07f, y / H); float a = (k * 120f + 15f) * Mathf.Deg2Rad; return new Vector3(mb.x + Mathf.Cos(a) * r, mg + y, mb.z + Mathf.Sin(a) * r); }
            b.Color = GenUtil.Vary(b, Pal.StoneDark, 0.06f); b.BevelBox(new Vector3(mb.x, mg + 0.05f, mb.z), new Vector3(0.75f, 0.25f, 0.75f), 0.05f);
            b.SetSlot("Metal");
            Color mast = Pal.Mix(Pal.Iron, Pal.Rust, 0.35f);
            for (int k = 0; k < 3; k++) { b.Color = GenUtil.Vary(b, mast, 0.05f); b.Rod(Leg(k, 0.05f), Leg(k, H), 0.024f, 5); }
            int seg = 11;
            for (int s = 0; s < seg; s++)
            {
                float y0 = 0.3f + s * (H - 0.6f) / seg, y1 = 0.3f + (s + 1) * (H - 0.6f) / seg;
                b.Color = Pal.Mul(mast, 0.9f);
                for (int k = 0; k < 3; k++)
                {
                    if (s == 6 && k == 1) continue; // bir bağ kopuk
                    b.Rod(Leg(k, y0), Leg((k + 1) % 3, y1), 0.011f, 4, false);
                    b.Rod(Leg(k, y1), Leg((k + 1) % 3, y1), 0.011f, 4, false);
                }
            }
            Vector3 mt = new Vector3(mb.x, mg + H, mb.z);
            b.Color = Pal.Iron; b.Rod(mt, mt + Vector3.up * 0.9f, 0.02f, 5);
            b.Push(); b.Translate(mt + Vector3.up * 0.55f); b.Rotate(0, 35f, 0);
            b.Rod(new Vector3(-0.9f, 0, 0), new Vector3(0.9f, 0, 0), 0.014f, 4);
            b.SetSlot("Main"); b.Color = Pal.Porcelain;
            foreach (float x in new[] { -0.2f, 0.2f }) b.Cylinder(new Vector3(x, -0.035f, 0), 0.03f, 0.03f, 0.07f, 6);
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            foreach (float x in new[] { -0.9f, 0.9f }) b.Rod(new Vector3(x, 0, 0), new Vector3(x * 1.02f, -0.5f, 0), 0.01f, 4); // dipol uçları aşağı sarkık
            b.Pop();
            // tepe lambası kafesi (cam "MastLightGlow" ayrı çocuk)
            b.Color = Pal.MetalDark; b.Cylinder(mt + Vector3.up * 0.9f, 0.07f, 0.07f, 0.03f, 8);
            for (int k = 0; k < 4; k++) { float a = k * 90f * Mathf.Deg2Rad; b.Rod(mt + new Vector3(Mathf.Cos(a) * 0.07f, 0.93f, Mathf.Sin(a) * 0.07f), mt + new Vector3(Mathf.Cos(a) * 0.07f, 1.08f, Mathf.Sin(a) * 0.07f), 0.006f, 3); }
            b.Cone(mt + Vector3.up * 1.08f, 0.09f, 0.07f, 8);
            b.SetSlot("Main");
            // gergi telleri (3) + kazıklar
            Vector3 gTop = new Vector3(mb.x, mg + H * 0.72f, mb.z);
            foreach (float a in new[] { 150f, 235f, 75f })
            {
                float ar = a * Mathf.Deg2Rad; Vector2 gx = new Vector2(mb.x + Mathf.Cos(ar) * 3.1f, mb.z + Mathf.Sin(ar) * 3.1f);
                Vector3 anchor = new Vector3(gx.x, GL(gx.x, gx.y) + 0.12f, gx.y);
                b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Steel, Pal.Iron, 0.4f); b.Rod(gTop, anchor, 0.006f, 3, false); b.SetSlot("Main");
                b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.05f); b.Rod(anchor + Vector3.down * 0.35f, anchor + new Vector3(0, 0.1f, 0), 0.035f, 5);
            }
            // besleme kablosu: direk → çatı izolatörü → duvar
            StationGen.SaggyRope(b, new Vector3(mb.x + 0.1f, mg + 4.6f, mb.z), roofIns, 0.45f, 0.01f);
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.25f);
            b.Rod(roofIns, new Vector3(roofIns.x, roofIns.y - 0.35f, -hz - 0.03f), 0.01f, 4);
            // dipte kırmızı-beyaz uyarı levhası (yazısız) + yarı gömülü kova
            b.Color = Pal.LhWhite; b.Push(); b.Translate(mb.x + 0.27f, mg + 1.0f, mb.z); b.Rotate(0, 90f, 45f); b.Box(Vector3.zero, new Vector3(0.22f, 0.22f, 0.01f));
            b.Color = Pal.LhRed; b.Box(new Vector3(0, 0, 0.006f), new Vector3(0.15f, 0.15f, 0.005f)); b.Pop();
            Bucket(b, new Vector3(hx + 0.4f, GL(hx + 0.4f, -hz + 0.3f) - 0.04f, -hz + 0.3f), Pal.Mix(Pal.Steel, Pal.Rust, 0.4f));
            Models.Save(b, "RadioHut", "Buildings");
        }

        static Vector3 HutLampLocal => new Vector3(0.35f, F + StationAnchors.RadioHutFrontH - 0.35f, 0.1f);

        // ================================================================== TELSİZ CİHAZI + kadran ibresi + kadran ışığı + direk lambası camı
        static void RadioSet()
        {
            // RadioSet: pivot = taban ortası, ön = +Z. Ahşap kasa, bakalit ön panel, kadran camı, düğmeler, hoparlör ızgarası, üstte lamba tüpleri.
            var b = new MeshBuilder(5111) { Jitter = 0.03f };
            b.SetSlot("Main");
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f);
            b.BevelBox(new Vector3(0, 0.2f, 0), new Vector3(0.66f, 0.4f, 0.34f), 0.025f);
            b.Color = Pal.Mul(Pal.WoodDark, 0.8f); b.Box(new Vector3(0, 0.012f, 0), new Vector3(0.68f, 0.024f, 0.36f));
            b.Color = Bakelite; b.Box(new Vector3(0, 0.21f, 0.166f), new Vector3(0.6f, 0.34f, 0.012f));
            Vector3 dc = StationAnchors.RadioDialLocalInSet;
            // kadran: pirinç çerçeve + krem yüz + taksimat
            b.SetSlot("Metal"); b.Color = Pal.Brass;
            b.Push(); b.Translate(dc.x, dc.y, 0.175f); b.Rotate(90f, 0, 0); b.Torus(Vector3.zero, 0.092f, 0.012f, 18, 4); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.Mix(Pal.Cream, Pal.FlowerYellow, 0.2f);
            b.Push(); b.Translate(dc.x, dc.y, 0.173f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, 0.084f, 0.084f, 0.002f, 18, false, true); b.Pop();
            b.Color = Ink;
            for (int k = -7; k <= 7; k++)
            {
                float a = k * 10f; bool big = k % 7 == 0 || k == 0;
                b.Push(); b.Translate(dc.x, dc.y, 0.1755f); b.Rotate(0, 0, -a);
                b.Box(new Vector3(0, big ? 0.064f : 0.069f, 0), new Vector3(0.004f, big ? 0.022f : 0.012f, 0.001f)); b.Pop();
            }
            b.Color = Pal.LhRed; // tehlike / SOS bandı
            b.Push(); b.Translate(dc.x, dc.y, 0.1755f); b.Rotate(0, 0, -55f); b.Box(new Vector3(0, 0.075f, 0), new Vector3(0.03f, 0.008f, 0.001f)); b.Pop();
            b.SetSlot("Glass"); b.Color = Color.white;
            b.Push(); b.Translate(dc.x, dc.y, 0.184f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, 0.086f, 0.086f, 0.004f, 18, false, true); b.Pop();
            // düğmeler (bakalit, pirinç halkalı) + mandal şalter + küçük gösterge lambası yuvası
            foreach (var kp in new[] { new Vector2(0.17f, 0.29f), new Vector2(0.17f, 0.13f), new Vector2(0.06f, 0.08f) })
            {
                float r = kp.y > 0.2f ? 0.042f : kp.x < 0.1f ? 0.026f : 0.036f;
                b.SetSlot("Metal"); b.Color = Pal.Brass;
                b.Push(); b.Translate(kp.x, kp.y, 0.172f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, r + 0.008f, r + 0.008f, 0.006f, 12); b.Pop();
                b.SetSlot("Main"); b.Color = Bakelite * 1.25f;
                b.Push(); b.Translate(kp.x, kp.y, 0.176f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, r, r * 0.86f, 0.032f, 10); b.Color = Pal.Cream; b.Box(new Vector3(0, 0.033f, -r * 0.6f), new Vector3(0.006f, 0.002f, r * 0.6f)); b.Pop();
            }
            b.SetSlot("Metal"); b.Color = Pal.Steel;
            b.Push(); b.Translate(0.25f, 0.075f, 0.174f); b.Rotate(-30f, 0, 0); b.Rod(Vector3.zero, new Vector3(0, 0.045f, 0), 0.006f, 4); b.Pop();
            b.Color = Pal.Brass; b.Push(); b.Translate(0.25f, 0.29f, 0.17f); b.Rotate(90f, 0, 0); b.Tube(Vector3.zero, 0.02f, 0.02f, 0.013f, 0.013f, 0.012f, 10); b.Pop();
            // hoparlör ızgarası (sol alt) + pirinç isim levhası (yazısız)
            b.SetSlot("Main"); b.Color = Pal.Mix(Pal.ClothGreen, Pal.Black, 0.55f); b.Box(new Vector3(-0.1f, 0.075f, 0.172f), new Vector3(0.3f, 0.09f, 0.002f));
            b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.04f); for (int k = 0; k < 4; k++) b.Box(new Vector3(-0.1f, 0.04f + k * 0.023f, 0.176f), new Vector3(0.32f, 0.008f, 0.006f));
            b.SetSlot("Metal"); b.Color = Pal.Brass; b.Box(new Vector3(-0.1f, 0.355f, 0.173f), new Vector3(0.16f, 0.022f, 0.003f));
            // üst: havalandırma ızgarası + 3 lamba tüpü + taşıma kulpu
            b.Color = Pal.MetalDark; b.Box(new Vector3(0.05f, 0.403f, -0.02f), new Vector3(0.44f, 0.006f, 0.22f));
            b.SetSlot("Glass"); b.Color = Color.white;
            for (int k = 0; k < 3; k++) b.Sphere(new Vector3(-0.08f + k * 0.12f, 0.45f, -0.06f), 0.032f, 8, 4, new Vector3(1f, 1.7f, 1f));
            b.SetSlot("Metal"); b.Color = Pal.MetalDark;
            for (int k = 0; k < 3; k++) b.Cylinder(new Vector3(-0.08f + k * 0.12f, 0.4f, -0.06f), 0.036f, 0.036f, 0.02f, 8);
            b.Color = Pal.Steel; b.Rod(new Vector3(-0.27f, 0.4f, 0.05f), new Vector3(-0.27f, 0.47f, 0.05f), 0.008f, 4); b.Rod(new Vector3(-0.27f, 0.47f, 0.05f), new Vector3(-0.15f, 0.47f, 0.05f), 0.008f, 4); b.Rod(new Vector3(-0.15f, 0.47f, 0.05f), new Vector3(-0.15f, 0.4f, 0.05f), 0.008f, 4);
            // mikrofon (masa ayaklı, sağda) + arkadan çıkan kablolar
            b.Color = Pal.MetalDark; b.Cylinder(new Vector3(0.43f, 0f, 0.08f), 0.06f, 0.05f, 0.025f, 10);
            b.Rod(new Vector3(0.43f, 0.02f, 0.08f), new Vector3(0.42f, 0.22f, 0.1f), 0.008f, 4);
            b.Color = Pal.Steel; b.Push(); b.Translate(0.42f, 0.26f, 0.1f); b.Rotate(70f, 0, 0); b.Cylinder(new Vector3(0, -0.04f, 0), 0.032f, 0.036f, 0.08f, 10); b.Color = Pal.MetalDark; for (int k = 0; k < 3; k++) b.Torus(new Vector3(0, -0.02f + k * 0.022f, 0), 0.037f, 0.004f, 10, 3); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.2f);
            b.Rod(new Vector3(0.1f, 0.12f, -0.17f), new Vector3(0.15f, 0.0f, -0.26f), 0.008f, 4);
            b.Rod(new Vector3(-0.2f, 0.3f, -0.17f), new Vector3(-0.35f, 0.38f, -0.24f), 0.008f, 4);
            Models.Save(b, "RadioSet", "Props", false, 180f, 0.25f);

            // RadioDial: pivot = kadran merkezi, ibre +Y'yi gösterir (yerel Z etrafında döner)
            var d = new MeshBuilder(5112) { Jitter = 0f };
            d.SetSlot("Main"); d.Color = Pal.ClothRed;
            d.Box(new Vector3(0, 0.032f, 0.004f), new Vector3(0.004f, 0.075f, 0.0015f));
            d.TriOut(new Vector3(-0.004f, 0.068f, 0.004f), new Vector3(0.004f, 0.068f, 0.004f), new Vector3(0, 0.078f, 0.004f), Vector3.forward);
            d.SetSlot("Metal"); d.Color = Pal.Brass; d.Push(); d.Rotate(90f, 0, 0); d.Cylinder(new Vector3(0, -0.002f, 0), 0.01f, 0.008f, 0.009f, 8); d.Pop();
            Models.Save(d, "RadioDial", "Props", false, 180f, 0.01f);

            // DialGlow: kadranın arkasından yanan sıcak ışık (açılınca kadran yüzü parlar)
            var g = new MeshBuilder(5113) { Jitter = 0f };
            g.SetSlot("Lamp"); g.Color = Pal.Glow;
            g.Push(); g.Rotate(90f, 0, 0); g.Cylinder(new Vector3(0, 0.0005f, 0), 0.08f, 0.08f, 0.0015f, 18, false, true); g.Pop();
            g.Box(new Vector3(0.35f, 0.05f, 0.002f), new Vector3(0.02f, 0.02f, 0.002f)); // gösterge lambası (sağ üst yuva)
            Models.Save(g, "RadioDialGlow", "Props", false, 180f, 0.01f);

            // MastLightGlow: direk tepesindeki kırmızı lamba camı (kod yakınca açar)
            var m = new MeshBuilder(5114) { Jitter = 0f };
            m.SetSlot("Lamp"); m.Color = new Color(1f, 0.22f, 0.15f);
            m.Sphere(new Vector3(0, 0.08f, 0), 0.06f, 8, 5, new Vector3(1f, 1.3f, 1f));
            Models.Save(m, "RadioMastGlow", "Props", false, 180f, 0.01f);
        }

        // ================================================================== İZ: patika → kulübe kapısı taş basamaklar + işaret direği (kulübe yerel uzayı)
        static void Trail()
        {
            var b = new MeshBuilder(5121) { Jitter = 0.05f };
            b.SetSlot("Main");
            Vector3 ts = Quaternion.Inverse(Quaternion.Euler(0, HutYaw, 0)) * (StationAnchors.RadioTrailStart - HutRoot);
            Vector2 a = new Vector2(StationAnchors.RadioDoorX, HZ + 0.6f + s_Steps * 0.3f), c = new Vector2(ts.x, ts.z);
            float len = Vector2.Distance(a, c); Vector2 dir = (c - a) / len, side = new Vector2(-dir.y, dir.x);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 1.15f));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, c, i / (float)n) + side * (Mathf.Sin(i * 1.7f) * 0.3f + b.Rand(-0.12f, 0.12f));
                float g = GL(p.x, p.y);
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Stone, Pal.Moss, 0.15f), 0.1f);
                b.Push(); b.Translate(p.x, g - 0.04f, p.y); b.Rotate(b.Rand(-3f, 3f), b.Rand(0, 360f), b.Rand(-3f, 3f));
                b.Cylinder(Vector3.zero, b.Rand(0.24f, 0.32f), b.Rand(0.2f, 0.28f), 0.09f, 6); b.Pop();
            }
            // işaret direği: iz başında, patikaya bakar
            Vector2 sp = c - dir * 0.6f + side * 1.1f;
            Vector3 sb = new Vector3(sp.x, GL(sp.x, sp.y), sp.y);
            s_TrailSign = StationGen.SignBoard(b, sb, new Vector3(dir.x, 0, dir.y), 1.05f, IconRadio);
            // direğe dolanmış tel + kırmızı bez (dikkat çeksin)
            b.Color = Pal.Copper; b.Push(); b.Translate(sb + Vector3.up * 0.55f); b.Torus(Vector3.zero, 0.07f, 0.008f, 10, 3); b.Pop();
            b.Color = Pal.ClothRed; b.Push(); b.Translate(sb + Vector3.up * 0.3f); b.Rotate(0, 30f, -30f); b.Box(new Vector3(0.09f, 0, 0), new Vector3(0.18f, 0.05f, 0.012f)); b.Pop();
            Models.Save(b, "RadioHut_Trail", "Environment");
        }

        // ================================================================== ENKAZ YIĞINLARI (kök = su kıyısı, +Z karaya)
        static void WreckSite(int i)
        {
            var b = new MeshBuilder(5200 + i * 17) { Jitter = 0.05f };
            b.SetSlot("Main");
            Vector3 root = StationAnchors.WreckSitePos(i); float yaw = StationAnchors.WreckSiteYaw(i);
            float G(float x, float z) => StationGen.GroundLocal(root, yaw, new Vector2(x, z));
            float sea = -root.y;   // deniz seviyesi (yerel)
            float side = i % 2 == 0 ? 1f : -1f;
            // omurga (yarı gömülü, denize doğru uzanır)
            Vector3 k0 = new Vector3(side * 0.6f, 0, 0.8f), k1 = new Vector3(side * -0.4f, 0, -4.6f);
            k0.y = G(k0.x, k0.z) + 0.05f; k1.y = Mathf.Min(G(k1.x, k1.z) + 0.25f, sea - 0.1f);
            Color old = Pal.Mix(Pal.WoodGreyDark, Pal.WoodDeep, 0.35f);
            b.Color = GenUtil.Vary(b, old, 0.06f);
            b.Plank(k0, k1, 0.3f, 0.26f, Vector3.up, 0.03f);
            // kaburgalar: omurgadan iki yana kavis, bazıları kırık; dipleri yosunlu
            int ribs = 5;
            for (int r = 0; r < ribs; r++)
            {
                float t = (r + 0.6f) / (ribs + 0.4f);
                Vector3 kp = Vector3.Lerp(k0, k1, t) + Vector3.up * 0.1f;
                Vector3 axis = (k1 - k0).normalized; Vector3 lat = Vector3.Cross(Vector3.up, axis).normalized;
                foreach (float sgn in new[] { -1f, 1f })
                {
                    if ((r + i) % 4 == 1 && sgn > 0) continue;               // eksik kaburga
                    float span = 1.2f + 0.25f * Mathf.Sin(r * 1.9f + i);
                    float rise = 1.5f + b.Rand(-0.3f, 0.35f) - (r == ribs - 1 ? 0.6f : 0f);
                    int segs = (r + (sgn > 0 ? 1 : 0) + i) % 3 == 0 ? 3 : 5; // kırık uçlu
                    Vector3 prev = kp;
                    for (int s = 1; s <= segs; s++)
                    {
                        float u = s / 5f;
                        Vector3 p = kp + lat * sgn * span * Mathf.Sin(u * Mathf.PI * 0.5f) + Vector3.up * rise * (1f - Mathf.Cos(u * Mathf.PI * 0.5f)) * 1.1f + axis * b.Rand(-0.04f, 0.04f);
                        b.Color = GenUtil.Vary(b, s == 1 ? Pal.Mix(old, Algae, 0.55f) : old, 0.07f);
                        b.Plank(prev, p, 0.13f, 0.1f, axis, 0.015f);
                        prev = p;
                    }
                }
            }
            // gövde kaplaması parçası: kaburgalara yaslı birkaç tahta (bir yanda)
            {
                Vector3 axis = (k1 - k0).normalized; Vector3 lat = Vector3.Cross(Vector3.up, axis).normalized * -side;
                for (int s = 0; s < 4; s++)
                {
                    float u = 0.35f + s * 0.17f; Vector3 off = lat * 1.15f * Mathf.Sin(u * Mathf.PI * 0.5f) + Vector3.up * (0.25f + s * 0.24f);
                    Vector3 pa = Vector3.Lerp(k0, k1, 0.18f) + off, pb = Vector3.Lerp(k0, k1, 0.62f + b.Rand(-0.08f, 0.08f)) + off;
                    b.Color = GenUtil.Vary(b, s == 0 ? Pal.Mix(Pal.ClothRed, old, 0.45f) : Pal.Mix(old, Pal.WoodGrey, 0.3f), 0.07f);
                    b.Plank(pa, pb, 0.22f, 0.05f, lat, 0.01f);
                }
            }
            // kum üstü: sandık(lar), varil(ler), halat, yosun, kıyıya vurmuş tahta
            WreckProps(side, out var c1, out var c2, out var br);
            Crate(b, new Vector3(c1.x, G(c1.x, c1.y) + 0.24f, c1.y), new Vector3(0.62f, 0.5f, 0.5f), 20f + i * 31f, Pal.Mix(Pal.Wood, Pal.WoodGrey, 0.3f), i % 2 == 1);
            b.Push(); b.Translate(c2.x, G(c2.x, c2.y) + 0.24f, c2.y); b.Rotate(90f, 30f + i * 50f, 0f); b.Translate(0, -0.4f, 0);
            BarrelShape(b, 0.27f, 0.8f, Pal.Mix(Pal.WoodDark, Pal.WoodGrey, 0.3f)); b.Pop();
            if (i != 2) { b.Push(); b.Translate(br.x, G(br.x, br.y) - 0.04f, br.y); b.Rotate(4f, i * 40f, 0); BarrelShape(b, 0.25f, 0.72f, Pal.Mix(Pal.BarrelBlue, Pal.WoodGrey, 0.4f)); b.Pop(); }
            b.Color = Pal.Rope;
            b.Push(); b.Translate(side * 0.9f, G(side * 0.9f, 0.4f) + 0.04f, 0.4f); for (int k = 0; k < 3; k++) b.Torus(new Vector3(0, k * 0.03f, 0), 0.22f - k * 0.04f, 0.025f, 12, 3); b.Pop();
            for (int k = 0; k < 7; k++)
            {
                Vector2 p = new Vector2(b.Rand(-3f, 3f), b.Rand(-1f, 1.2f));
                b.Color = GenUtil.Vary(b, Algae, 0.12f);
                b.Push(); b.Translate(p.x, G(p.x, p.y) + 0.01f, p.y); b.Rotate(0, b.Rand(0, 360f), 0);
                b.Box(new Vector3(0, 0, 0), new Vector3(b.Rand(0.4f, 0.9f), 0.02f, b.Rand(0.06f, 0.14f))); b.Pop();
            }
            for (int k = 0; k < 2; k++)
            {
                Vector2 p = new Vector2(side * b.Rand(-2.6f, 2.6f), b.Rand(2.3f, 3.6f));
                b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.08f);
                b.Push(); b.Translate(p.x, G(p.x, p.y) + 0.03f, p.y); b.Rotate(0, b.Rand(0, 180f), b.Rand(-4f, 4f));
                b.BevelBox(Vector3.zero, new Vector3(b.Rand(1.0f, 1.8f), 0.05f, 0.2f), 0.01f); b.Pop();
            }
            // her yığına bir "imza" silüet
            if (i == 0 || i == 3)
            {
                // kırık direk + yırtık yelken (kumda yatık direğin üstüne serili)
                Vector3 m0 = new Vector3(side * -2.4f, 0, -0.6f); m0.y = G(m0.x, m0.z) - 0.1f;
                Vector3 m1 = m0 + Quaternion.Euler(0, side * 25f, 0) * new Vector3(0.4f, 2.4f, -1.4f);
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodDark, Pal.WoodGrey, 0.4f), 0.05f); b.Rod(m0, m1, 0.11f, 7, true, 0.08f);
                b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.6f); b.Torus(m0 + (m1 - m0) * 0.55f, 0.11f, 0.02f, 8, 3);
                b.SetSlot("DoubleSided");
                Vector3 top = m1 + Vector3.down * 0.1f, low = new Vector3(m0.x + side * 1.6f, 0, m0.z + 0.6f); low.y = G(low.x, low.z) + 0.05f;
                Vector3 mid = Vector3.Lerp(m0, m1, 0.35f), farL = new Vector3(m0.x + side * 1.1f, 0, m0.z - 1.3f); farL.y = Mathf.Max(G(farL.x, farL.z), sea) + 0.06f;
                Color cloth = Pal.Mix(Pal.Cream, Pal.SandWet, 0.35f);
                b.Color = GenUtil.Vary(b, cloth, 0.05f); b.Tri(top, low, mid); b.Tri(top, mid, low);
                b.Color = GenUtil.Vary(b, Pal.Mul(cloth, 0.92f), 0.05f); b.Tri(mid, low, farL); b.Tri(mid, farL, low);
                b.Color = Pal.Mix(Pal.ClothRed, cloth, 0.4f); // yama
                Vector3 pc = (top + low + mid) / 3f + Vector3.up * 0.01f; b.Tri(pc, pc + (low - pc) * 0.35f, pc + (top - pc) * 0.3f); b.Tri(pc, pc + (top - pc) * 0.3f, pc + (low - pc) * 0.35f);
                b.SetSlot("Main");
                StationGen.SaggyRope(b, m1, low + Vector3.up * 0.05f, 0.25f, 0.012f);
            }
            else if (i == 1)
            {
                // yarı gömülü dümen dolabı
                Vector3 wc = new Vector3(side * 2.5f, 0, 1.3f); wc.y = G(wc.x, wc.z) + 0.25f;
                b.Push(); b.Translate(wc); b.Rotate(0, 30f, 72f);
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.Torus(Vector3.zero, 0.5f, 0.045f, 16, 4);
                b.Cylinder(new Vector3(0, -0.05f, 0), 0.1f, 0.1f, 0.1f, 8);
                for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); b.Rod(d * 0.08f, d * (k == 5 ? 0.4f : 0.7f), 0.022f, 5); }
                b.SetSlot("Metal"); b.Color = Pal.Brass; b.Cylinder(new Vector3(0, 0.05f, 0), 0.06f, 0.06f, 0.02f, 8); b.SetSlot("Main");
                b.Pop();
            }
            else
            {
                // ters dönmüş filika yarısı (kırık kıç)
                Vector3 bc = new Vector3(side * 2.6f, 0, 1.1f); bc.y = G(bc.x, bc.z) - 0.05f;
                b.Push(); b.Translate(bc); b.Rotate(0, side * 70f, 180f);
                var prof = new List<Vector2> { new Vector2(0.02f, -0.45f), new Vector2(0.55f, -0.38f), new Vector2(0.75f, -0.12f), new Vector2(0.78f, 0f) };
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.LhWhite, Pal.WoodGrey, 0.4f), 0.05f);
                b.Push(); b.Scale(new Vector3(1f, 1f, 2.1f)); b.Lathe(prof, 12, 0, s => s == 2 ? Pal.Mix(Pal.ClothBlue, Pal.WoodGrey, 0.35f) : Pal.Mix(Pal.LhWhite, Pal.WoodGrey, 0.4f), 200f); b.Pop();
                b.Color = Pal.WoodDeep; b.Box(new Vector3(0, -0.47f, 0), new Vector3(0.1f, 0.06f, 3.0f));
                b.Pop();
            }
            // kıyıya vurmuş fener/fener camı yok; küçük şişe + sandık kapağı
            b.SetSlot("Glass"); b.Color = Color.white;
            Vector2 bp = new Vector2(side * 0.5f, 3.0f);
            b.Push(); b.Translate(bp.x, G(bp.x, bp.y) + 0.05f, bp.y); b.Rotate(0, 40f, 90f); b.Cylinder(Vector3.zero, 0.045f, 0.045f, 0.2f, 8); b.Cylinder(new Vector3(0, 0.2f, 0), 0.045f, 0.018f, 0.08f, 8); b.Pop();
            b.SetSlot("Main");
            Models.Save(b, "WreckSite_" + i, "Environment");
        }

        // ================================================================== DEĞERLİ EŞYALAR (pivot = sınır kutusu merkezi)
        static void SaveItem(MeshBuilder b, string name) { b.PivotCenter(); Models.Save(b, name, "Items"); }

        /// <summary>Gümüş pusula: açık kapaklı küçük maun kutuda, yalpa çemberli (kardan) gümüş pusula. ~0.26 × 0.2 × 0.26.</summary>
        static void SilverCompass()
        {
            var b = new MeshBuilder(5301) { Jitter = 0.02f };
            b.SetSlot("Main");
            Color mahogany = Pal.Mix(Pal.WoodDeep, Pal.LhRedDark, 0.3f);
            b.Color = mahogany; b.BevelBox(new Vector3(0, 0.055f, 0), new Vector3(0.26f, 0.11f, 0.26f), 0.012f);
            b.Color = Pal.Mul(mahogany, 1.15f); b.Box(new Vector3(0, 0.108f, 0), new Vector3(0.23f, 0.006f, 0.23f));
            // açık kapak (menteşe arkada), içinde gümüş levha
            b.Push(); b.Translate(0, 0.11f, -0.13f); b.Rotate(-100f, 0, 0);
            b.Color = mahogany; b.BevelBox(new Vector3(0, 0.015f, 0.13f), new Vector3(0.26f, 0.03f, 0.26f), 0.01f);
            b.SetSlot("Metal"); b.Color = Pal.Mul(Silver, 0.9f); b.Box(new Vector3(0, 0.032f, 0.13f), new Vector3(0.18f, 0.003f, 0.18f));
            b.Color = Pal.Brass; b.Box(new Vector3(0, 0.035f, 0.13f), new Vector3(0.05f, 0.002f, 0.05f));
            b.Pop();
            // yalpa çemberi + kase
            b.SetSlot("Metal"); b.Color = Silver;
            b.Torus(new Vector3(0, 0.13f, 0), 0.105f, 0.01f, 18, 4);
            b.Push(); b.Translate(0, 0.13f, 0); b.Rotate(-90f, 0, 0); b.Torus(Vector3.zero, 0.1f, 0.007f, 16, 3, 180f); b.Pop();
            foreach (int s in new[] { -1, 1 }) b.Cylinder(new Vector3(s * 0.11f, 0.11f, 0), 0.016f, 0.016f, 0.04f, 6);
            var bowl = new List<Vector2> { new Vector2(0, 0.065f), new Vector2(0.06f, 0.07f), new Vector2(0.09f, 0.1f), new Vector2(0.095f, 0.15f), new Vector2(0.09f, 0.16f) };
            b.Lathe(bowl, 16);
            b.SetSlot("Main"); b.Color = Pal.Cream; b.Cylinder(new Vector3(0, 0.15f, 0), 0.086f, 0.086f, 0.003f, 16, false, true);
            b.Color = Ink;
            for (int k = 0; k < 8; k++) { b.Push(); b.Translate(0, 0.1535f, 0); b.Rotate(0, k * 45f, 0); b.Box(new Vector3(0, 0, 0.068f), new Vector3(0.005f, 0.001f, k % 2 == 0 ? 0.025f : 0.014f)); b.Pop(); }
            b.Push(); b.Translate(0, 0.155f, 0); b.Rotate(0, 35f, 0);
            b.Color = Pal.ClothRed; b.TriOut(new Vector3(-0.012f, 0, 0), new Vector3(0.012f, 0, 0), new Vector3(0, 0, 0.07f), Vector3.up);
            b.Color = Pal.White; b.TriOut(new Vector3(0.012f, 0, 0), new Vector3(-0.012f, 0, 0), new Vector3(0, 0, -0.07f), Vector3.up);
            b.Pop();
            b.SetSlot("Glass"); b.Color = Color.white; b.Cylinder(new Vector3(0, 0.162f, 0), 0.09f, 0.09f, 0.004f, 16, false, true);
            SaveItem(b, "Item_SilverCompass");
        }

        /// <summary>Gemi çanı: tunç çan, pirinç asma boyunduruğu, örgülü ip tokmak bağı. ~0.36 × 0.5.</summary>
        static void ShipBell()
        {
            var b = new MeshBuilder(5302) { Jitter = 0.02f };
            b.SetSlot("Metal");
            var prof = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.17f, 0f), new Vector2(0.18f, 0.02f), new Vector2(0.165f, 0.06f), new Vector2(0.13f, 0.13f), new Vector2(0.115f, 0.22f), new Vector2(0.11f, 0.29f), new Vector2(0.09f, 0.32f), new Vector2(0f, 0.33f) };
            b.Lathe(prof, 18, 0, s => s <= 1 ? Pal.Mix(Bronze, Pal.White, 0.15f) : s == 5 ? Pal.Mix(Bronze, Pal.Moss, 0.25f) : Bronze);
            b.Color = Pal.Mul(Bronze, 0.4f); b.Cylinder(new Vector3(0, 0.003f, 0), 0.165f, 0.165f, 0.004f, 18, false, true);
            b.Color = Pal.Mul(Bronze, 1.1f);
            b.Tube(new Vector3(0, 0.07f, 0), 0.158f, 0.15f, 0.14f, 0.13f, 0.018f, 18);
            b.Tube(new Vector3(0, 0.24f, 0), 0.118f, 0.116f, 0.1f, 0.1f, 0.014f, 18);
            // boyunduruk (U) + taç
            b.Color = Pal.Brass;
            b.Cylinder(new Vector3(0, 0.33f, 0), 0.04f, 0.035f, 0.05f, 10);
            b.Push(); b.Translate(0, 0.38f, 0); b.Rotate(-90f, 0, 0); b.Torus(Vector3.zero, 0.08f, 0.018f, 12, 4, 180f); b.Pop();
            b.Rod(new Vector3(-0.08f, 0.38f, 0), new Vector3(-0.08f, 0.33f, 0), 0.018f, 6);
            b.Rod(new Vector3(0.08f, 0.38f, 0), new Vector3(0.08f, 0.33f, 0), 0.018f, 6);
            b.Rod(new Vector3(-0.12f, 0.33f, 0), new Vector3(0.12f, 0.33f, 0), 0.016f, 6);
            // tokmak + ip
            b.Color = Pal.Mul(Bronze, 0.8f); b.Sphere(new Vector3(0, -0.02f, 0), 0.035f, 8, 4); b.Rod(new Vector3(0, -0.02f, 0), new Vector3(0, 0.12f, 0), 0.01f, 5);
            b.SetSlot("Main"); b.Color = Pal.Mix(Pal.Rope, Pal.Cream, 0.3f);
            for (int k = 0; k < 4; k++) b.Sphere(new Vector3(0.01f * (k % 2), -0.07f - k * 0.032f, 0), 0.02f, 6, 3);
            b.Color = Pal.ClothRed; b.Cylinder(new Vector3(0, -0.21f, 0), 0.026f, 0.012f, 0.04f, 8);
            SaveItem(b, "Item_ShipBell");
        }

        /// <summary>Pirinç dürbün (açılmış, 3 kademeli), deri sargı, mercek kapağı ipte sarkık. Yerel X = boy (~0.78).</summary>
        static void Spyglass()
        {
            var b = new MeshBuilder(5303) { Jitter = 0.02f };
            b.SetSlot("Metal");
            void Tube(float x0, float x1, float r, Color c) { b.Color = c; b.Push(); b.Translate(x0, 0, 0); b.Rotate(0, 0, -90f); b.Cylinder(Vector3.zero, r, r, x1 - x0, 14); b.Pop(); }
            void Ring(float x, float r, Color c) { b.Color = c; b.Push(); b.Translate(x, 0, 0); b.Rotate(0, 0, -90f); b.Cylinder(new Vector3(0, -0.012f, 0), r, r, 0.024f, 14); b.Pop(); }
            Tube(-0.39f, -0.05f, 0.048f, Pal.Brass);
            Tube(-0.05f, 0.18f, 0.04f, Pal.Mix(Pal.Brass, Pal.Gold, 0.25f));
            Tube(0.18f, 0.37f, 0.032f, Pal.Mix(Pal.Brass, Pal.Gold, 0.4f));
            Ring(-0.39f, 0.056f, Pal.Mul(Pal.Brass, 0.85f)); Ring(-0.05f, 0.052f, Pal.Mul(Pal.Brass, 0.85f)); Ring(0.18f, 0.044f, Pal.Mul(Pal.Brass, 0.85f));
            Tube(0.37f, 0.4f, 0.022f, Pal.Mul(Pal.Brass, 0.7f));     // göz merceği
            b.SetSlot("Main"); Tube(-0.33f, -0.12f, 0.052f, Pal.Mix(Pal.WoodDeep, Pal.LhRedDark, 0.25f)); // deri sargı
            b.Color = Pal.Mix(Pal.Rope, Pal.WoodDeep, 0.3f); for (int k = 0; k < 6; k++) { b.Push(); b.Translate(-0.31f + k * 0.035f, 0, 0); b.Rotate(0, 0, -90f); b.Torus(Vector3.zero, 0.053f, 0.004f, 12, 3); b.Pop(); }
            b.SetSlot("Glass"); b.Color = Color.white; b.Push(); b.Translate(-0.392f, 0, 0); b.Rotate(0, 0, 90f); b.Cylinder(Vector3.zero, 0.044f, 0.044f, 0.004f, 14, false, true); b.Pop();
            // sarkan mercek kapağı
            b.SetSlot("Metal"); b.Color = Pal.Mul(Pal.Brass, 0.8f);
            b.Push(); b.Translate(-0.36f, -0.1f, 0.03f); b.Rotate(10f, 0, 80f); b.Tube(Vector3.zero, 0.056f, 0.056f, 0.05f, 0.05f, 0.03f, 12); b.Cylinder(Vector3.zero, 0.056f, 0.056f, 0.005f, 12); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.Rope; b.Rod(new Vector3(-0.37f, -0.045f, 0.01f), new Vector3(-0.36f, -0.08f, 0.03f), 0.004f, 3);
            SaveItem(b, "Item_SpyglassBrass");
        }

        /// <summary>Altın külçe sandığı (2 kişilik): demir kuşaklı ahşap sandık, kapağı kaymış, içinde dizili külçeler, iki uçta ip kulp. ~1.05 × 0.62 × 0.62.</summary>
        static void GoldIngotCrate()
        {
            var b = new MeshBuilder(5304) { Jitter = 0.04f };
            b.SetSlot("Main");
            float w = 1.0f, d = 0.6f, h = 0.5f;
            Color wood = Pal.Mix(Pal.WoodDark, Pal.WoodGrey, 0.2f);
            // yan tahtalar
            for (int k = 0; k < 3; k++)
            {
                float y = 0.06f + k * 0.15f + 0.075f;
                b.Color = GenUtil.Vary(b, wood, 0.08f); b.BevelBox(new Vector3(0, y, d * 0.5f - 0.02f), new Vector3(w, 0.145f, 0.04f), 0.008f);
                b.Color = GenUtil.Vary(b, wood, 0.08f); b.BevelBox(new Vector3(0, y, -d * 0.5f + 0.02f), new Vector3(w, 0.145f, 0.04f), 0.008f);
                b.Color = GenUtil.Vary(b, wood, 0.08f); b.BevelBox(new Vector3(w * 0.5f - 0.02f, y, 0), new Vector3(0.04f, 0.145f, d - 0.08f), 0.008f);
                b.Color = GenUtil.Vary(b, wood, 0.08f); b.BevelBox(new Vector3(-w * 0.5f + 0.02f, y, 0), new Vector3(0.04f, 0.145f, d - 0.08f), 0.008f);
            }
            b.Color = Pal.Mul(wood, 0.85f); b.Box(new Vector3(0, 0.03f, 0), new Vector3(w, 0.06f, d));
            // ayaklar/kızaklar
            b.Color = Pal.Mul(wood, 0.7f); foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.36f, 0.0f, 0), new Vector3(0.1f, 0.05f, d + 0.04f));
            // demir kuşaklar + perçin
            b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.3f);
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                b.Box(new Vector3(x, h * 0.5f + 0.03f, d * 0.5f + 0.004f), new Vector3(0.06f, h + 0.02f, 0.012f));
                b.Box(new Vector3(x, h * 0.5f + 0.03f, -d * 0.5f - 0.004f), new Vector3(0.06f, h + 0.02f, 0.012f));
            }
            b.Box(new Vector3(0, h + 0.02f, d * 0.5f + 0.004f), new Vector3(w + 0.02f, 0.04f, 0.012f));
            b.Color = Pal.Brass; b.BevelBox(new Vector3(0, h - 0.06f, d * 0.5f + 0.012f), new Vector3(0.09f, 0.11f, 0.014f), 0.005f); // kilit dili
            // külçeler (3 sıra × 4, üst kat 3)
            Color gold = Pal.Mix(Pal.Gold, Pal.Brass, 0.15f);
            for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++)
            {
                b.Color = GenUtil.Vary(b, gold, 0.05f);
                IngotBar(b, new Vector3(-0.32f + c * 0.21f, h - 0.08f, -0.17f + r * 0.17f), c % 2 == 0 ? 0f : 180f);
            }
            for (int c = 0; c < 3; c++) { b.Color = GenUtil.Vary(b, Pal.Mix(gold, Pal.White, 0.12f), 0.04f); IngotBar(b, new Vector3(-0.21f + c * 0.21f, h - 0.02f, -0.02f + (c - 1) * 0.06f), 90f + c * 7f); }
            b.SetSlot("Main");
            // kaymış kapak (yarı açık) + kırık tahta
            b.Push(); b.Translate(-0.32f, h + 0.07f, 0.04f); b.Rotate(0, -9f, 6f);
            for (int k = 0; k < 4; k++) { if (k == 2) continue; b.Color = GenUtil.Vary(b, wood, 0.08f); b.BevelBox(new Vector3(0, 0, -0.225f + k * 0.15f), new Vector3(w * 0.72f, 0.04f, 0.145f), 0.008f); }
            b.Color = Pal.Mul(wood, 0.8f); b.Box(new Vector3(-0.25f, -0.03f, 0), new Vector3(0.06f, 0.03f, d)); b.Box(new Vector3(0.22f, -0.03f, 0), new Vector3(0.06f, 0.03f, d));
            b.Pop();
            // ip kulplar (GripA / GripB)
            b.Color = Pal.Rope;
            foreach (int s in new[] { -1, 1 }) { b.Push(); b.Translate(s * (w * 0.5f + 0.02f), h * 0.6f, 0); b.Rotate(0, s * 90f, 0); b.Torus(Vector3.zero, 0.09f, 0.017f, 10, 3, 180f); b.Pop(); }
            SaveItem(b, "Item_GoldIngotCrate");
        }

        /// <summary>Enkaz yığınındaki sandık / yatık varil / dik varil yerel XZ (mesh ve collider ortak; hepsi kuru kumda, LootSpot'ların önünde).</summary>
        static void WreckProps(float side, out Vector2 c1, out Vector2 c2, out Vector2 br)
        { c1 = new Vector2(side * -1.6f, 2.1f); c2 = new Vector2(side * 1.9f, 2.6f); br = new Vector2(side * -0.4f, 3.0f); }

        static void IngotBar(MeshBuilder b, Vector3 c, float yaw)
        {
            // yamuk prizma (alt geniş, üst dar)
            b.Push(); b.Translate(c); b.Rotate(0, yaw, 0);
            float lx = 0.095f, lz = 0.05f, ux = 0.075f, uz = 0.035f, hh = 0.05f;
            Vector3 a0 = new Vector3(-lx, 0, -lz), a1 = new Vector3(lx, 0, -lz), a2 = new Vector3(lx, 0, lz), a3 = new Vector3(-lx, 0, lz);
            Vector3 t0 = new Vector3(-ux, hh, -uz), t1 = new Vector3(ux, hh, -uz), t2 = new Vector3(ux, hh, uz), t3 = new Vector3(-ux, hh, uz);
            b.QuadOut(t0, t1, t2, t3, Vector3.up);
            b.QuadOut(a0, a1, t1, t0, Vector3.back); b.QuadOut(a2, a3, t3, t2, Vector3.forward);
            b.QuadOut(a1, a2, t2, t1, Vector3.right); b.QuadOut(a3, a0, t0, t3, Vector3.left);
            b.Pop();
        }

        // ================================================================== PREFAB'LAR
        static GameObject Ch(Transform p, string n, Vector3 pos) => StationGen.Child(p, n, pos, Quaternion.identity);
        static GameObject Ch(Transform p, string n, Vector3 pos, Quaternion rot) => StationGen.Child(p, n, pos, rot);
        static GameObject Mc(string model, string n, Transform p, Vector3 pos, bool shadows = true) => StationGen.MeshChild(model, n, p, pos, shadows);
        static BoxCollider Bx(Transform p, string n, Vector3 c, Vector3 s, Quaternion? rot = null)
        {
            var g = Ch(p, n, c, rot ?? Quaternion.identity);
            var b = g.AddComponent<BoxCollider>(); b.size = s; return b;
        }

        public static void BuildPrefabs()
        {
            string vis = ArtIO.EnvPrefabRoot + "/Visual";
            Color warm = new Color(1f, 0.72f, 0.42f);
            float f = F, hx = HX, hz = HZ, fh = StationAnchors.RadioHutFrontH, bh = StationAnchors.RadioHutBackH;
            float dx0 = StationAnchors.RadioDoorX - StationAnchors.RadioDoorWidth * 0.5f, dx1 = StationAnchors.RadioDoorX + StationAnchors.RadioDoorWidth * 0.5f, dh = StationAnchors.RadioDoorHeight;

            // ---- TELSİZ KULÜBESİ
            {
                var root = ArtPrefabs.MeshObject(StationAnchors.RadioHutName, Models.Get("RadioHut"));
                var cols = Ch(root.transform, "Colliders", Vector3.zero).transform;
                Bx(cols, "Floor", new Vector3(0, f - 0.08f, 0), new Vector3(2 * hx, 0.16f, 2 * hz));
                Bx(cols, "WallBack", new Vector3(0, f + bh * 0.5f, -hz), new Vector3(2 * hx + 0.1f, bh, 0.1f));
                Bx(cols, "WallLeft", new Vector3(-hx, f + bh * 0.5f, 0), new Vector3(0.1f, bh, 2 * hz));
                Bx(cols, "WallRight", new Vector3(hx, f + bh * 0.5f, 0), new Vector3(0.1f, bh, 2 * hz));
                Bx(cols, "WallFrontL", new Vector3((-hx + dx0) * 0.5f, f + fh * 0.5f, hz), new Vector3(dx0 + hx, fh, 0.1f));
                Bx(cols, "WallFrontR", new Vector3((dx1 + hx) * 0.5f, f + fh * 0.5f, hz), new Vector3(hx - dx1, fh, 0.1f));
                Bx(cols, "DoorHeader", new Vector3((dx0 + dx1) * 0.5f, f + (dh + fh) * 0.5f, hz), new Vector3(dx1 - dx0, fh - dh, 0.1f));
                float pitch = Mathf.Atan2(bh - fh, 2f * hz) * Mathf.Rad2Deg;
                Bx(cols, "Roof", new Vector3(0, f + (bh + fh) * 0.5f + 0.06f, 0.05f), new Vector3(2 * hx + 0.7f, 0.1f, 2f * hz / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.8f), Quaternion.Euler(pitch, 0, 0));
                Vector3 sl = StationAnchors.RadioSetLocal;
                Bx(cols, "Table", new Vector3(sl.x + 0.15f, f + 0.4f, -hz + 0.45f), new Vector3(1.75f, 0.8f, 0.72f));
                Bx(cols, "CornerCrate", new Vector3(hx - 0.42f, f + 0.25f, hz - 0.4f), new Vector3(0.6f, 0.5f, 0.5f));
                Bx(cols, "Shelf", new Vector3(-hx + 0.2f, f + 1.4f, -0.2f), new Vector3(0.3f, 0.6f, 1.3f));
                for (int k = 0; k < s_Steps; k++)
                {
                    float rise = f - s_StepGround, top = f - rise * (k + 1) / (s_Steps + 1), z = hz + 0.17f + k * 0.3f + 0.15f;
                    Bx(cols, "Step_" + k, new Vector3(StationAnchors.RadioDoorX, (top + s_StepGround - 0.3f) * 0.5f, z), new Vector3(StationAnchors.RadioDoorWidth + 0.1f, top - s_StepGround + 0.3f, 0.3f));
                }
                Vector3 mb = StationAnchors.RadioMastLocalXZ; float mg = GL(mb.x, mb.z);
                var mastCol = Ch(cols, "Mast", new Vector3(mb.x, mg, mb.z)).AddComponent<CapsuleCollider>();
                mastCol.radius = 0.3f; mastCol.height = StationAnchors.RadioMastHeight; mastCol.center = new Vector3(0, StationAnchors.RadioMastHeight * 0.5f, 0);

                // telsiz: RadioSet / RadioDial / DialGlow / RadioLight
                var set = Mc("RadioSet", StationAnchors.RadioSetName, root.transform, sl);
                var dial = Mc("RadioDial", StationAnchors.RadioDialName, set.transform, StationAnchors.RadioDialLocalInSet + new Vector3(0, 0, 0.0f), false);
                Mc("RadioDialGlow", "DialGlow", set.transform, StationAnchors.RadioDialLocalInSet + new Vector3(0, 0, -0.0025f), false).SetActive(false);
                ArtPrefabs.AddLight(set.transform, "RadioLight", new Vector3(0, 0.3f, 0.35f), LightType.Point, new Color(1f, 0.68f, 0.35f), 1.2f, 3.2f).enabled = false;
                _ = dial;
                Ch(root.transform, StationAnchors.RadioUseName, StationAnchors.RadioUseLocal, Quaternion.Euler(0, 180f, 0));
                // tavan lambası (kod isterse yakar)
                ArtPrefabs.AddLight(root.transform, "HutLamp", HutLampLocal + new Vector3(0, -0.05f, 0), LightType.Point, warm, 1.6f, 5.5f).enabled = false;
                // anten: tepe lambası camı + ışığı (kapalı; kod SOS/bulunduğunda yakıp söndürür)
                var ant = Ch(root.transform, "Antenna", new Vector3(mb.x, mg, mb.z));
                var mastTop = Ch(ant.transform, "MastTop", new Vector3(0, StationAnchors.RadioMastHeight + 0.9f, 0));
                Mc("RadioMastGlow", "MastLightGlow", mastTop.transform, Vector3.zero, false).SetActive(false);
                ArtPrefabs.AddLight(mastTop.transform, "MastLight", new Vector3(0, 0.1f, 0), LightType.Point, new Color(1f, 0.25f, 0.18f), 2.5f, 9f).enabled = false;
                // iz + işaret direği
                var trail = Mc("RadioHut_Trail", "Trail", root.transform, Vector3.zero);
                Ch(trail.transform, "SignText", s_TrailSign.pos, s_TrailSign.rot);
                ArtPrefabs.SaveEnv(root, vis);
            }
            // ---- ENKAZ YIĞINLARI
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++)
            {
                Vector3 wr = StationAnchors.WreckSitePos(i); float wy = StationAnchors.WreckSiteYaw(i);
                var root = ArtPrefabs.MeshObject(StationAnchors.WreckSitePrefix + i, Models.Get("WreckSite_" + i));
                var cols = Ch(root.transform, "Colliders", Vector3.zero).transform;
                float side = i % 2 == 0 ? 1f : -1f;
                float G(float x, float z) => StationGen.GroundLocal(wr, wy, new Vector2(x, z));
                WreckProps(side, out var c1, out var c2, out var br);
                Bx(cols, "Crate", new Vector3(c1.x, G(c1.x, c1.y) + 0.24f, c1.y), new Vector3(0.62f, 0.5f, 0.5f), Quaternion.Euler(0, 20f + i * 31f, 0));
                Bx(cols, "BarrelLying", new Vector3(c2.x, G(c2.x, c2.y) + 0.27f, c2.y), new Vector3(0.5f, 0.5f, 0.8f), Quaternion.Euler(0, 30f + i * 50f, 0));
                if (i != 2) { var bc = Ch(cols, "Barrel", new Vector3(br.x, G(br.x, br.y) - 0.04f, br.y)).AddComponent<CapsuleCollider>(); bc.radius = 0.26f; bc.height = 0.72f; bc.center = new Vector3(0, 0.36f, 0); }
                Vector3 k0 = new Vector3(side * 0.6f, 0, 0.8f), k1 = new Vector3(side * -0.4f, 0, -4.6f);
                k0.y = G(k0.x, k0.z) + 0.05f; k1.y = Mathf.Min(G(k1.x, k1.z) + 0.25f, -wr.y - 0.1f);
                Bx(cols, "Keel", (k0 + k1) * 0.5f, new Vector3(0.3f, 0.3f, Vector3.Distance(k0, k1)), Quaternion.LookRotation(k1 - k0, Vector3.up));
                Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0, wy, 0));
                for (int k = 0; k < StationAnchors.LootSpotsPerSite; k++)
                    Ch(root.transform, StationAnchors.LootSpotPrefix + k, inv * (StationAnchors.LootSpotPos(i, k) - wr) + Vector3.up * 0.05f);
                ArtPrefabs.SaveEnv(root, vis);
            }
            // ---- değerli eşyalar (görsel; kökte collider yok — PrefabFactory ValDef col türüyle ekler)
            void Item(string model, params (string, Vector3)[] anchors)
            {
                var go = ArtPrefabs.MeshObject(model, Models.Get(model));
                foreach (var (n, p) in anchors) Ch(go.transform, n, p);
                ArtPrefabs.All[model] = ArtIO.SavePrefab(go, vis);
            }
            Item("Item_SilverCompass", ("Grip", new Vector3(0, 0.02f, 0)));
            Item("Item_ShipBell", ("Grip", new Vector3(0, 0.17f, 0)));
            Item("Item_SpyglassBrass", ("Grip", new Vector3(-0.2f, 0, 0)));
            var crate = Models.Get("Item_GoldIngotCrate").mesh.bounds;
            Item("Item_GoldIngotCrate", ("GripA", new Vector3(crate.min.x - 0.02f, 0.02f, 0)), ("GripB", new Vector3(crate.max.x + 0.02f, 0.02f, 0)));
        }
    }
}
