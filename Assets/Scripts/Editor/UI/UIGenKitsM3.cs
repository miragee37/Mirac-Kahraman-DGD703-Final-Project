// [M3 UI] Dükkân kurulum ikonları (el çizimi, M2 kit ikonlarıyla aynı dil): sepya suluboya + titrek mürekkep kontur.
// Vinç, zipline/sapan, yağlayıcı, otomatik düdük, martı düdüğü. 128 tasarım ızgarası (y yukarı), doku 256.
using System.Collections.Generic;
using UnityEngine;
using static Fener.EditorTools.UIBuild.UIRaster;
using RCanvas = Fener.EditorTools.UIBuild.UIRaster.Canvas;
using Mask = Fener.EditorTools.UIBuild.UIRaster.Mask;

namespace Fener.EditorTools.UIBuild
{
    public static partial class UIGen
    {
        static readonly Color KInk = new Color(0.16f, 0.14f, 0.12f, 0.95f);
        static readonly Color KWood = new Color(0.55f, 0.41f, 0.26f, 0.62f);
        static readonly Color KShadow = new Color(0.2f, 0.16f, 0.1f, 0.2f);

        static void KitIconsM3()
        {
            KitCraneIcon();
            KitZiplineIcon();
            KitOilerIcon();
            KitAutoHornIcon();
            KitGullHornIcon();
        }

        static List<Vector2> KEll(float cx, float cy, float rx, float ry, int n = 20, float a0 = 0f, float a1 = 360f)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; l.Add(KV(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry)); }
            return l;
        }
        static void KLine(Mask ink, float x0, float y0, float x1, float y1, float w, int seed, float wob = 0.3f)
            => Stroke(ink, KP(x0, y0, x1, y1), w * KF, w * 0.85f * KF, seed, wob);
        static void KGround(RCanvas c, float x0, float x1, float y)
        {
            var g = new Mask(KS, KS); g.Poly(KP(x0, y - 4, x1, y - 4, x1 - 6, y + 4, x0 + 6, y + 4)); g.Blur(6);
            c.Composite(g, KShadow);
        }

        // ---------------------------------------------------------------- kule vinci: uçurum + direk + bom + halat + sepet
        static void KitCraneIcon()
        {
            var c = new RCanvas(KS, KS);
            var rock = new Mask(KS, KS); rock.Poly(KP(2, 4, 50, 4, 54, 40, 50, 70, 44, 78, 2, 80)); rock.InkTexture(601, 0.45f);
            c.Composite(rock, new Color(0.46f, 0.43f, 0.38f, 0.5f));
            var sand = new Mask(KS, KS); sand.Poly(KP(50, 2, 126, 2, 126, 12, 52, 10)); sand.InkTexture(602, 0.4f);
            c.Composite(sand, new Color(0.8f, 0.68f, 0.43f, 0.5f));
            var wood = new Mask(KS, KS);
            wood.Poly(KP(29, 78, 36, 78, 35, 118, 30, 118));
            wood.Poly(KP(32, 114, 104, 110, 104, 115, 32, 119));
            wood.InkTexture(603, 0.35f);
            c.Composite(wood, KWood);
            var basket = new Mask(KS, KS); basket.Poly(KP(88, 22, 114, 22, 118, 38, 84, 38));
            c.Composite(basket, new Color(0.66f, 0.5f, 0.28f, 0.75f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(2, 80, 26, 79, 44, 78, 50, 71, 54, 52, 52, 30, 50, 4), 3f * KF, 2.4f * KF, 610, 0.6f, 0.25f, 0.05f); // uçurum kenarı
            Stroke(ink, KP(52, 10, 90, 11, 126, 12), 1.8f * KF, 1.4f * KF, 611, 0.5f, 0.2f, 0.1f); // kumsal
            KLine(ink, 29, 78, 30, 118, 2.8f, 612); KLine(ink, 36, 78, 35, 118, 2.8f, 613);
            KLine(ink, 31, 119, 104, 115, 2.6f, 614); KLine(ink, 32, 114, 104, 110, 2.6f, 615); KLine(ink, 104, 110, 104, 115, 2.2f, 616, 0.1f);
            KLine(ink, 35, 92, 62, 114, 2.4f, 617); // destek
            KLine(ink, 33, 119, 54, 126, 1.6f, 618); KLine(ink, 54, 126, 100, 116, 1.4f, 619); // gergi teli
            Stroke(ink, KEll(102, 108, 3.6f, 3.6f, 14), 2.2f * KF, 2f * KF, 620, 0.2f, 0.1f, 0.02f); // makara
            KLine(ink, 102, 105, 101.5f, 46, 1.6f, 621, 0.5f); // halat
            Stroke(ink, KP(101.5f, 46, 104, 42, 101, 39), 2f * KF, 1.6f * KF, 622, 0.2f); // kanca
            KLine(ink, 101, 39, 88, 38, 1.4f, 623); KLine(ink, 101, 39, 114, 38, 1.4f, 624);
            Stroke(ink, KP(84, 38, 118, 38), 2.6f * KF, 2.4f * KF, 625, 0.2f); Stroke(ink, KP(84, 38, 88, 22, 114, 22, 118, 38), 2.8f * KF, 2.4f * KF, 626, 0.3f, 0.2f, 0.02f);
            for (int i = 0; i < 4; i++) KLine(ink, 92 + i * 7, 23, 90 + i * 8, 37, 1.2f, 627 + i, 0.3f); // hasır örgü
            KLine(ink, 87, 30, 116, 30, 1.2f, 632, 0.3f);
            // tambur + kol (direğin dibinde)
            Stroke(ink, KEll(43, 86, 6f, 6f, 16), 2.6f * KF, 2.2f * KF, 633, 0.3f, 0.2f, 0.02f);
            ink.Circle(43 * KF, 86 * KF, 1.6f * KF);
            KLine(ink, 43, 86, 52, 93, 2f, 634); KLine(ink, 52, 93, 55, 91, 2.4f, 635);
            ink.InkTexture(640, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitCrane", Vector4.zero);
        }

        // ---------------------------------------------------------------- zipline + insan sapanı: kule, kablo, asılı bekçi, Y sapan
        static void KitZiplineIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 4, 124, 8);
            var wood = new Mask(KS, KS);
            wood.Poly(KP(8, 8, 13, 8, 18, 106, 14, 106)); wood.Poly(KP(26, 8, 31, 8, 20, 106, 16, 106));
            wood.Poly(KP(6, 98, 30, 98, 30, 103, 6, 103));
            wood.Poly(KP(118, 8, 122, 8, 122, 34, 118, 34));
            wood.Poly(KP(38, 8, 42, 8, 42, 22, 38, 22)); // sapan sapı
            wood.InkTexture(651, 0.35f);
            c.Composite(wood, KWood);
            // kablo (hafif sarkık): kuleden (18,104) direğe (120,32)
            Vector2 a = new Vector2(18, 104), b = new Vector2(120, 32), mid = (a + b) * 0.5f + new Vector2(0, -7);
            Vector2 Q(float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
            var cable = new List<Vector2>(); for (int i = 0; i <= 12; i++) cable.Add(Q(i / 12f) * KF);
            // asılı bekçi (kırmızı atkı = bekçi mavisi değil, sepya üstünde okunur)
            Vector2 tr = Q(0.55f);
            var scarf = new Mask(KS, KS); scarf.Poly(new[] { (tr + new Vector2(-4, -17)) * KF, (tr + new Vector2(4, -17)) * KF, (tr + new Vector2(10, -14)) * KF, (tr + new Vector2(-3, -21)) * KF });
            c.Composite(scarf, new Color(0.64f, 0.27f, 0.18f, 0.85f));

            var ink = new Mask(KS, KS);
            Stroke(ink, cable, 1.8f * KF, 1.6f * KF, 652, 0.25f, 0.1f, 0.02f);
            KLine(ink, 8, 8, 14, 106, 2.6f, 653); KLine(ink, 31, 8, 20, 106, 2.6f, 654);
            KLine(ink, 6, 98, 30, 98, 2.2f, 655); KLine(ink, 6, 103, 30, 103, 2.2f, 656);
            KLine(ink, 12, 40, 27, 64, 1.8f, 657); KLine(ink, 27, 40, 13, 64, 1.8f, 658); // çapraz kuşak
            KLine(ink, 118, 8, 118, 34, 2.4f, 659); KLine(ink, 122, 8, 122, 34, 2.4f, 660);
            // makara + kollar + bekçi
            Stroke(ink, KEll(tr.x, tr.y + 1f, 4f, 3f, 12), 2.2f * KF, 2f * KF, 661, 0.2f, 0.1f, 0.02f);
            KLine(ink, tr.x - 1, tr.y - 1, tr.x - 4, tr.y - 10, 1.8f, 662); KLine(ink, tr.x + 1, tr.y - 1, tr.x + 3, tr.y - 10, 1.8f, 663);
            Stroke(ink, KEll(tr.x - 1f, tr.y - 14f, 4.2f, 4.4f, 14), 2f * KF, 1.8f * KF, 664, 0.2f, 0.1f, 0.02f); // baş
            KLine(ink, tr.x - 1, tr.y - 18, tr.x - 3, tr.y - 34, 2.4f, 665); // gövde
            Stroke(ink, KP(tr.x - 3, tr.y - 34, tr.x + 4, tr.y - 41, tr.x + 10, tr.y - 40), 2f * KF, 1.6f * KF, 666, 0.3f); // bacaklar (öne savrulmuş)
            Stroke(ink, KP(tr.x - 3, tr.y - 34, tr.x - 1, tr.y - 43, tr.x + 5, tr.y - 46), 2f * KF, 1.6f * KF, 667, 0.3f);
            for (int i = 0; i < 3; i++) KLine(ink, tr.x - 12 - i * 2, tr.y + 6 + i * 5, tr.x - 20 - i * 3, tr.y + 10 + i * 5, 1.2f, 668 + i, 0.2f); // hız çizgileri
            // Y sapan (yerde, solda)
            KLine(ink, 38, 8, 38, 22, 2.2f, 672); KLine(ink, 42, 8, 42, 22, 2.2f, 673);
            Stroke(ink, KP(40, 22, 34, 30, 32, 38), 3f * KF, 2.6f * KF, 674, 0.3f); Stroke(ink, KP(40, 22, 47, 30, 50, 38), 3f * KF, 2.6f * KF, 675, 0.3f);
            Stroke(ink, KP(32, 38, 38, 28, 44, 27, 50, 38), 1.4f * KF, 1.2f * KF, 676, 0.3f, 0.1f, 0.02f); // lastik
            ink.InkTexture(680, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitZipline", Vector4.zero);
        }

        // ---------------------------------------------------------------- yağlayıcı: pompalı yağdanlık + damla + dişli dişi
        static void KitOilerIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 10, 118, 10);
            var tin = new Mask(KS, KS);
            tin.Poly(KEll(48, 14, 30, 6, 16, 180f, 360f));
            tin.Poly(KP(18, 14, 78, 14, 70, 46, 26, 46));
            tin.Poly(KEll(48, 46, 22, 10, 16, 0f, 180f));
            tin.InkTexture(701, 0.35f);
            c.Composite(tin, new Color(0.5f, 0.53f, 0.48f, 0.55f));
            var shine = new Mask(KS, KS); shine.Poly(KP(28, 18, 33, 18, 31, 42, 28, 42)); shine.Blur(2);
            c.Composite(shine, new Color(0.96f, 0.9f, 0.76f, 0.6f));
            // dişli (sağ altta, kısmen)
            var gear = new Mask(KS, KS); gear.Circle(104 * KF, 24 * KF, 15 * KF);
            for (int i = 0; i < 8; i++) { float ang = i * 45f * Mathf.Deg2Rad; var p = new Vector2(104, 24) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 17f; gear.Circle(p.x * KF, p.y * KF, 3.6f * KF); }
            gear.Circle(104 * KF, 24 * KF, 5 * KF, 1f, true);
            c.Composite(gear, new Color(0.36f, 0.33f, 0.3f, 0.55f));
            // yağ damlası (amber)
            var drop = new Mask(KS, KS);
            Vector2 dp = new Vector2(108, 62);
            drop.Circle(dp.x * KF, dp.y * KF, 3.6f * KF); drop.Poly(new[] { (dp + new Vector2(-3.1f, 1.6f)) * KF, (dp + new Vector2(3.1f, 1.6f)) * KF, (dp + new Vector2(0.2f, 9f)) * KF });
            drop.Circle(110 * KF, 45 * KF, 2.2f * KF);
            c.Composite(drop, new Color(0.78f, 0.5f, 0.18f, 0.9f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KEll(48, 14, 30, 6, 16, 180f, 360f), 2.8f * KF, 2.4f * KF, 702, 0.3f, 0.2f, 0.02f);
            KLine(ink, 18, 14, 26, 46, 2.8f, 703); KLine(ink, 78, 14, 70, 46, 2.8f, 704);
            Stroke(ink, KEll(48, 46, 22, 10, 16, 0f, 180f), 2.6f * KF, 2.2f * KF, 705, 0.3f, 0.2f, 0.02f);
            KLine(ink, 26, 46, 70, 46, 1.6f, 706);
            KLine(ink, 18.5f, 24, 76, 24, 1.3f, 707, 0.4f); // kutu dikişi
            // pompa düğmesi + sap
            KLine(ink, 48, 56, 48, 64, 2.6f, 708); Stroke(ink, KEll(48, 66, 5f, 2.4f, 12), 2.2f * KF, 2f * KF, 709, 0.2f, 0.1f, 0.02f);
            Stroke(ink, KP(20, 40, 8, 40, 6, 26, 18, 22), 2.6f * KF, 2.2f * KF, 710, 0.3f); // sap
            // ince uzun ağız
            Stroke(ink, KP(66, 44, 86, 58, 104, 74), 3f * KF, 1.6f * KF, 711, 0.25f, 0.15f, 0.02f);
            Stroke(ink, KP(62, 38, 84, 54, 104, 71), 1.6f * KF, 1.2f * KF, 712, 0.25f, 0.15f, 0.02f);
            // dişli konturu
            Stroke(ink, KEll(104, 24, 15f, 15f, 20, 100f, 260f), 2.2f * KF, 2f * KF, 713, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KEll(104, 24, 5f, 5f, 12), 1.8f * KF, 1.6f * KF, 714, 0.2f, 0.1f, 0.02f);
            ink.InkTexture(720, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitOiler", Vector4.zero);
        }

        // ---------------------------------------------------------------- otomatik düdük: saat kadranı + körük + boru ağzı + ses çizgileri
        static void KitAutoHornIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 8, 120, 10);
            var box = new Mask(KS, KS); box.Poly(KP(14, 10, 62, 10, 62, 46, 14, 46)); box.InkTexture(731, 0.35f);
            c.Composite(box, KWood);
            var face = new Mask(KS, KS); face.Circle(38 * KF, 78 * KF, 24 * KF);
            c.Composite(face, new Color(0.97f, 0.93f, 0.84f, 0.95f));
            var brass = new Mask(KS, KS); brass.Poly(KP(62, 70, 62, 84, 118, 106, 118, 48));
            brass.InkTexture(732, 0.3f);
            c.Composite(brass, new Color(0.74f, 0.57f, 0.28f, 0.6f));
            var bel = new Mask(KS, KS); bel.Poly(KP(64, 12, 104, 12, 100, 40, 68, 40)); bel.InkTexture(733, 0.4f);
            c.Composite(bel, new Color(0.42f, 0.3f, 0.2f, 0.55f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KEll(38, 78, 24f, 24f, 24), 3f * KF, 2.6f * KF, 734, 0.35f, 0.2f, 0.02f);
            for (int i = 0; i < 12; i++) { float ang = i * 30f * Mathf.Deg2Rad; var o = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var p0 = new Vector2(38, 78) + o * 18f; var p1 = new Vector2(38, 78) + o * (i % 3 == 0 ? 13f : 15.5f); KLine(ink, p0.x, p0.y, p1.x, p1.y, 1.6f, 735 + i, 0.1f); }
            KLine(ink, 38, 78, 38, 94, 2.6f, 750); KLine(ink, 38, 78, 48, 72, 2.2f, 751); ink.Circle(38 * KF, 78 * KF, 2.2f * KF);
            // anahtar (kurma kolu) tepede
            KLine(ink, 38, 102, 38, 110, 2.4f, 752); Stroke(ink, KP(30, 114, 38, 110, 46, 114), 2.6f * KF, 2.2f * KF, 753, 0.3f);
            // kutu
            Stroke(ink, KP(14, 10, 14, 46, 62, 46, 62, 10), 2.6f * KF, 2.2f * KF, 754, 0.3f, 0.2f, 0.02f);
            KLine(ink, 18, 32, 58, 32, 1.2f, 755, 0.4f);
            // körük (zikzak kenarlı)
            Stroke(ink, KP(64, 12, 104, 12), 2.4f * KF, 2.2f * KF, 756, 0.2f); Stroke(ink, KP(68, 40, 100, 40), 2.4f * KF, 2.2f * KF, 757, 0.2f);
            Stroke(ink, KP(64, 12, 70, 19, 63, 26, 70, 33, 68, 40), 1.8f * KF, 1.6f * KF, 758, 0.2f, 0.1f, 0.02f);
            Stroke(ink, KP(104, 12, 98, 19, 105, 26, 98, 33, 100, 40), 1.8f * KF, 1.6f * KF, 759, 0.2f, 0.1f, 0.02f);
            KLine(ink, 84, 40, 80, 62, 2f, 760); // körükten boruya
            // boru ağzı
            Stroke(ink, KP(62, 84, 118, 106), 2.6f * KF, 2.2f * KF, 761, 0.3f); Stroke(ink, KP(62, 70, 118, 48), 2.6f * KF, 2.2f * KF, 762, 0.3f);
            Stroke(ink, KEll(118, 77, 4.5f, 29f, 16), 2.4f * KF, 2f * KF, 763, 0.3f, 0.2f, 0.02f);
            // ses çizgileri (kesik yaylar)
            foreach (var r in new[] { 8f, 14f }) Stroke(ink, KEll(118, 77, r, r * 1.6f, 6, -32f, 32f), 1.6f * KF, 1.2f * KF, 764 + (int)r, 0.3f, 0.1f, 0.3f);
            ink.InkTexture(770, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitAutoHorn", Vector4.zero);
        }

        // ---------------------------------------------------------------- martı düdüğü: martı puarı gagalıyor, pirinç korna
        static void KitGullHornIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 6, 122, 10);
            var box = new Mask(KS, KS); box.Poly(KP(8, 10, 46, 10, 46, 48, 8, 48)); box.InkTexture(781, 0.35f);
            c.Composite(box, KWood);
            var bulb = new Mask(KS, KS); bulb.Circle(60 * KF, 62 * KF, 12 * KF);
            c.Composite(bulb, new Color(0.64f, 0.27f, 0.18f, 0.88f));
            var brass = new Mask(KS, KS); brass.Poly(KP(70, 58, 70, 66, 120, 84, 120, 40)); brass.InkTexture(782, 0.3f);
            c.Composite(brass, new Color(0.74f, 0.57f, 0.28f, 0.6f));
            var gullW = new Mask(KS, KS); gullW.Poly(KEll(28, 66, 17f, 10f, 18)); gullW.Circle(42 * KF, 78 * KF, 7.5f * KF);
            c.Composite(gullW, new Color(0.97f, 0.95f, 0.9f, 0.95f));
            var wing = new Mask(KS, KS); wing.Poly(KP(14, 68, 34, 70, 30, 62, 12, 62)); c.Composite(wing, new Color(0.55f, 0.56f, 0.58f, 0.75f));
            var beak = new Mask(KS, KS); beak.Poly(KP(47, 80, 58, 74, 46, 75)); c.Composite(beak, new Color(0.88f, 0.62f, 0.2f, 0.95f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(8, 10, 8, 48, 46, 48, 46, 10), 2.6f * KF, 2.2f * KF, 783, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KEll(27, 30, 8f, 8f, 16), 2f * KF, 1.8f * KF, 784, 0.3f, 0.1f, 0.02f); // kulübe deliği
            // martı
            Stroke(ink, KEll(28, 66, 17f, 10f, 20, 200f, 380f), 2.6f * KF, 2.2f * KF, 785, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KP(11, 64, 2, 70, 12, 70), 2.2f * KF, 1.8f * KF, 786, 0.3f); // kuyruk
            Stroke(ink, KEll(42, 78, 7.5f, 7.5f, 16), 2.4f * KF, 2f * KF, 787, 0.3f, 0.2f, 0.02f);
            ink.Circle(44 * KF, 80 * KF, 1.6f * KF); // göz
            Stroke(ink, KP(14, 68, 34, 70, 30, 62), 1.8f * KF, 1.6f * KF, 788, 0.3f);
            Stroke(ink, KP(47, 80, 58, 74, 46, 75), 1.8f * KF, 1.6f * KF, 789, 0.2f, 0.1f, 0.02f);
            KLine(ink, 24, 57, 22, 48, 1.8f, 790); KLine(ink, 32, 57, 33, 48, 1.8f, 791); // bacaklar kulübede
            // puar + korna
            Stroke(ink, KEll(60, 62, 12f, 12f, 18), 2.6f * KF, 2.2f * KF, 792, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KP(70, 66, 120, 84), 2.4f * KF, 2f * KF, 793, 0.3f); Stroke(ink, KP(70, 58, 120, 40), 2.4f * KF, 2f * KF, 794, 0.3f);
            Stroke(ink, KEll(120, 62, 4f, 22f, 16), 2.2f * KF, 1.8f * KF, 795, 0.3f, 0.2f, 0.02f);
            KLine(ink, 88, 30, 88, 10, 2.4f, 796); KLine(ink, 80, 10, 96, 10, 2.4f, 797); // ayak
            // "HONK" yerine çarpma yıldızı (gagalama)
            foreach (var ang in new[] { 20f, 70f, 120f }) { var o = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); KLine(ink, 60 + o.x * 16, 74 + o.y * 16, 60 + o.x * 22, 74 + o.y * 22, 1.6f, 798 + (int)ang, 0.1f); }
            ink.InkTexture(810, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitGullHorn", Vector4.zero);
        }
    }
}
