// [M4 UI] Dükkân kurulum ikonları (M2/M3 kit ikonlarıyla aynı dil): sepya suluboya + titrek mürekkep kontur.
// Jeneratör + lamba hattı, fişek rampası, araba rayı, yokuş kızağı. 128 tasarım ızgarası (y yukarı), doku 256.
using System.Collections.Generic;
using UnityEngine;
using static Fener.EditorTools.UIBuild.UIRaster;
using RCanvas = Fener.EditorTools.UIBuild.UIRaster.Canvas;
using Mask = Fener.EditorTools.UIBuild.UIRaster.Mask;

namespace Fener.EditorTools.UIBuild
{
    public static partial class UIGen
    {
        static readonly Color KAmber = new Color(0.95f, 0.72f, 0.3f, 0.85f);
        static readonly Color KRedPaint = new Color(0.64f, 0.27f, 0.18f, 0.8f);
        static readonly Color KMetal = new Color(0.42f, 0.45f, 0.4f, 0.55f);

        static void KitIconsM4()
        {
            KitGeneratorIcon();
            KitFlareRampIcon();
            KitRailIcon();
            KitSledIcon();
        }

        /// <summary>Tasarım ızgarasında (cx, cy) etrafında deg döndürülmüş nokta listesi (KF ölçekli).</summary>
        static List<Vector2> KRot(float cx, float cy, float deg, params float[] v)
        {
            var l = new List<Vector2>();
            float a = deg * Mathf.Deg2Rad, s = Mathf.Sin(a), co = Mathf.Cos(a);
            for (int i = 0; i + 1 < v.Length; i += 2)
            {
                float x = v[i] - cx, y = v[i + 1] - cy;
                l.Add(KV(cx + x * co - y * s, cy + x * s + y * co));
            }
            return l;
        }

        // ---------------------------------------------------------------- jeneratör: kızaklı motor, volan, depo, egzoz dumanı, kablo → yanan lamba direği
        static void KitGeneratorIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 6, 124, 9);
            var body = new Mask(KS, KS); body.Poly(KP(12, 14, 68, 14, 68, 50, 12, 50)); body.InkTexture(821, 0.35f);
            c.Composite(body, KMetal);
            var tank = new Mask(KS, KS); tank.Poly(KP(20, 50, 58, 50, 56, 62, 22, 62)); tank.InkTexture(822, 0.3f);
            c.Composite(tank, KRedPaint);
            var skid = new Mask(KS, KS); skid.Poly(KP(6, 8, 74, 8, 74, 14, 6, 14)); skid.InkTexture(823, 0.35f);
            c.Composite(skid, KWood);
            var post = new Mask(KS, KS); post.Poly(KP(104, 8, 109, 8, 108, 98, 105, 98)); post.InkTexture(824, 0.35f);
            c.Composite(post, KWood);
            var glow = new Mask(KS, KS); glow.Circle(106 * KF, 104 * KF, 16 * KF); glow.Blur(10);
            c.Composite(glow, new Color(1f, 0.82f, 0.4f, 0.55f));
            var bulb = new Mask(KS, KS); bulb.Circle(106 * KF, 104 * KF, 5.5f * KF);
            c.Composite(bulb, KAmber);
            var smoke = new Mask(KS, KS); smoke.Circle(70 * KF, 82 * KF, 6 * KF); smoke.Circle(78 * KF, 92 * KF, 8 * KF); smoke.Circle(88 * KF, 100 * KF, 6 * KF); smoke.Blur(3);
            c.Composite(smoke, new Color(0.45f, 0.43f, 0.4f, 0.35f));

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(12, 14, 12, 50, 68, 50, 68, 14, 12, 14), 2.8f * KF, 2.4f * KF, 830, 0.3f, 0.2f, 0.02f); // gövde
            Stroke(ink, KP(20, 50, 22, 62, 56, 62, 58, 50), 2.4f * KF, 2f * KF, 831, 0.3f, 0.2f, 0.02f); // depo
            KLine(ink, 36, 62, 36, 67, 2.4f, 832); KLine(ink, 32, 67, 40, 67, 2.4f, 833); // depo kapağı
            Stroke(ink, KP(6, 8, 74, 8), 2.6f * KF, 2.2f * KF, 834, 0.2f); Stroke(ink, KP(6, 14, 74, 14), 2f * KF, 1.8f * KF, 835, 0.2f);
            // volan + kollar
            Stroke(ink, KEll(36, 32, 12f, 12f, 20), 2.6f * KF, 2.2f * KF, 836, 0.3f, 0.2f, 0.02f);
            ink.Circle(36 * KF, 32 * KF, 2.4f * KF);
            for (int i = 0; i < 4; i++) { float ang = (i * 90f + 20f) * Mathf.Deg2Rad; KLine(ink, 36, 32, 36 + Mathf.Cos(ang) * 11f, 32 + Mathf.Sin(ang) * 11f, 1.6f, 837 + i, 0.1f); }
            // çekme ipi (tutamaklı)
            Stroke(ink, KP(52, 30, 58, 26, 62, 22), 1.4f * KF, 1.2f * KF, 842, 0.3f); KLine(ink, 59, 20, 65, 24, 2.6f, 843);
            // egzoz borusu + duman halkaları
            KLine(ink, 62, 50, 63, 74, 2.6f, 844); KLine(ink, 60, 74, 66, 74, 2.4f, 845);
            Stroke(ink, KEll(78, 92, 8f, 8f, 14, 60f, 300f), 1.4f * KF, 1.2f * KF, 846, 0.3f, 0.1f, 0.2f);
            // kablo (sarkık) → direk
            Stroke(ink, KP(68, 24, 82, 18, 94, 26, 104, 40), 1.8f * KF, 1.6f * KF, 847, 0.3f, 0.1f, 0.02f);
            KLine(ink, 104, 8, 105, 98, 2.6f, 848); KLine(ink, 109, 8, 108, 98, 2.6f, 849);
            Stroke(ink, KP(100, 96, 106, 98, 112, 96), 2.2f * KF, 1.8f * KF, 850, 0.2f); // lamba şapkası
            Stroke(ink, KEll(106, 104, 5.5f, 5.5f, 14), 2f * KF, 1.8f * KF, 851, 0.2f, 0.1f, 0.02f);
            // ışık çizgileri
            foreach (var ang in new[] { 30f, 90f, 150f, 200f, 340f }) { var o = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); KLine(ink, 106 + o.x * 10, 104 + o.y * 10, 106 + o.x * 16, 104 + o.y * 16, 1.4f, 852 + (int)ang, 0.1f); }
            ink.InkTexture(870, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitGenerator", Vector4.zero);
        }

        // ---------------------------------------------------------------- fişek rampası: eğik ahşap raf, 3 tüp, yükselen fişek izi, patlama yıldızı, sandık
        static void KitFlareRampIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 4, 124, 9);
            var burstGlow = new Mask(KS, KS); burstGlow.Circle(98 * KF, 100 * KF, 20 * KF); burstGlow.Blur(10);
            c.Composite(burstGlow, new Color(1f, 0.8f, 0.42f, 0.55f));
            var burst = new Mask(KS, KS); burst.Circle(98 * KF, 100 * KF, 7 * KF);
            c.Composite(burst, KAmber);
            var rack = new Mask(KS, KS); rack.Poly(KRot(40, 30, 35f, 22, 24, 66, 24, 66, 34, 22, 34)); rack.InkTexture(881, 0.35f);
            c.Composite(rack, KWood);
            var tubes = new Mask(KS, KS);
            tubes.Poly(KRot(40, 30, 35f, 26, 34, 64, 34, 64, 40, 26, 40)); // tüp demeti (tek blok)
            tubes.InkTexture(882, 0.3f);
            c.Composite(tubes, KRedPaint);
            var crate = new Mask(KS, KS); crate.Poly(KP(76, 9, 104, 9, 104, 28, 76, 28)); crate.InkTexture(883, 0.35f);
            c.Composite(crate, KWood);

            var ink = new Mask(KS, KS);
            // raf ayakları
            KLine(ink, 22, 9, 30, 30, 2.6f, 884); KLine(ink, 46, 9, 44, 40, 2.6f, 885); KLine(ink, 14, 9, 58, 9, 1.6f, 886, 0.4f);
            Stroke(ink, KRot(40, 30, 35f, 22, 24, 66, 24, 66, 34, 22, 34, 22, 24), 2.4f * KF, 2f * KF, 887, 0.3f, 0.2f, 0.02f);
            // tüpler: 3 paralel çizgi + ağız halkaları
            for (int i = 0; i < 4; i++)
            {
                var l = KRot(40, 30, 35f, 26, 34 + i * 2f, 64, 34 + i * 2f);
                Stroke(ink, l, 1.6f * KF, 1.4f * KF, 888 + i, 0.2f);
            }
            // fişek izi (kesik kavis) → patlama
            Stroke(ink, KP(66, 64, 74, 76, 84, 88, 94, 96), 1.6f * KF, 1.2f * KF, 893, 0.3f, 0.1f, 0.35f);
            for (int i = 0; i < 10; i++)
            {
                float ang = i * 36f * Mathf.Deg2Rad; var o = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float r0 = 10f, r1 = i % 2 == 0 ? 22f : 17f;
                KLine(ink, 98 + o.x * r0, 100 + o.y * r0, 98 + o.x * r1, 100 + o.y * r1, 1.8f, 894 + i, 0.15f);
            }
            // sandık (+ kapakta çapraz)
            Stroke(ink, KP(76, 9, 76, 28, 104, 28, 104, 9), 2.4f * KF, 2f * KF, 905, 0.3f, 0.2f, 0.02f);
            KLine(ink, 78, 11, 102, 26, 1.4f, 906); KLine(ink, 102, 11, 78, 26, 1.4f, 907);
            KLine(ink, 76, 18, 104, 18, 1.2f, 908, 0.4f);
            ink.InkTexture(910, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitFlareRamp", Vector4.zero);
        }

        // ---------------------------------------------------------------- araba rayı: yokuş yukarı ray + traversler, yüklü araba, kırmızı uç tamponu
        static void KitRailIcon()
        {
            var c = new RCanvas(KS, KS);
            KGround(c, 2, 126, 12);
            const float deg = 14f; // ray eğimi
            float RailY(float x) => 16f + (x - 4f) * Mathf.Tan(deg * Mathf.Deg2Rad);
            var sleepers = new Mask(KS, KS);
            for (float x = 8; x < 112; x += 13) sleepers.Poly(KRot(x, RailY(x), deg, x - 3, RailY(x) - 4, x + 3, RailY(x) - 4, x + 3, RailY(x) + 0.5f, x - 3, RailY(x) + 0.5f));
            sleepers.InkTexture(921, 0.35f);
            c.Composite(sleepers, KWood);
            // araba (kasa + yük)
            float cx = 50f, cy = RailY(cx) + 10f;
            var box = new Mask(KS, KS); box.Poly(KRot(cx, cy, deg, cx - 20, cy - 6, cx + 20, cy - 6, cx + 23, cy + 10, cx - 23, cy + 10)); box.InkTexture(922, 0.35f);
            c.Composite(box, KWood);
            var load = new Mask(KS, KS); load.Poly(KRot(cx, cy, deg, cx - 15, cy + 10, cx - 1, cy + 10, cx - 2, cy + 22, cx - 14, cy + 22)); // varil
            c.Composite(load, KRedPaint);
            var sack = new Mask(KS, KS); sack.Poly(KEll(cx + 7, cy + 17, 9f, 7f, 14)); c.Composite(sack, new Color(0.8f, 0.68f, 0.43f, 0.7f));
            // tampon
            float bx = 116f, by = RailY(bx);
            var buf = new Mask(KS, KS); buf.Poly(KP(bx - 3, by - 2, bx + 6, by - 2, bx + 6, by + 16, bx - 3, by + 16)); buf.InkTexture(923, 0.3f);
            c.Composite(buf, KRedPaint);

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(2, RailY(2), 112, RailY(112)), 2.4f * KF, 2f * KF, 924, 0.2f); // ray
            Stroke(ink, KP(2, RailY(2) - 3, 112, RailY(112) - 3), 1.4f * KF, 1.2f * KF, 925, 0.2f);
            Stroke(ink, KRot(cx, cy, deg, cx - 20, cy - 6, cx + 20, cy - 6, cx + 23, cy + 10, cx - 23, cy + 10, cx - 20, cy - 6), 2.6f * KF, 2.2f * KF, 926, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KRot(cx, cy, deg, cx - 15, cy + 10, cx - 14, cy + 22, cx - 2, cy + 22, cx - 1, cy + 10), 2f * KF, 1.8f * KF, 927, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KEll(cx + 7, cy + 17, 9f, 7f, 14, 0f, 200f), 1.8f * KF, 1.6f * KF, 928, 0.3f, 0.1f, 0.02f);
            // tekerlekler
            foreach (var wx in new[] { -12f, 12f })
            {
                var w = KRot(cx, cy, deg, cx + wx, cy - 7)[0] / KF;
                Stroke(ink, KEll(w.x, w.y, 4.6f, 4.6f, 14), 2.2f * KF, 2f * KF, 930 + (int)wx, 0.2f, 0.1f, 0.02f);
                ink.Circle(w.x * KF, w.y * KF, 1.4f * KF);
            }
            // sap (arkada, itme kolu)
            var h0 = KRot(cx, cy, deg, cx - 23, cy + 8)[0] / KF; var h1 = KRot(cx, cy, deg, cx - 34, cy + 18)[0] / KF;
            KLine(ink, h0.x, h0.y, h1.x, h1.y, 2.4f, 945); KLine(ink, h1.x - 2, h1.y - 3, h1.x + 2, h1.y + 3, 2.6f, 946);
            // tampon konturu + kiriş
            Stroke(ink, KP(bx - 3, by - 2, bx - 3, by + 16, bx + 6, by + 16, bx + 6, by - 2), 2.4f * KF, 2f * KF, 947, 0.3f, 0.2f, 0.02f);
            KLine(ink, bx - 6, by + 10, bx - 3, by + 10, 2.6f, 948); KLine(ink, bx + 6, by - 2, bx + 12, by - 6, 2f, 949);
            // hız çizgileri (araba yokuş yukarı)
            for (int i = 0; i < 3; i++) KLine(ink, 12 - i * 2, RailY(12) + 14 + i * 6, 22 - i * 2, RailY(22) + 14 + i * 6, 1.2f, 950 + i, 0.2f);
            ink.InkTexture(960, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitRail", Vector4.zero);
        }

        // ---------------------------------------------------------------- yokuş kızağı: yamaçtan inen ayaklı kızak, kırmızı atkılı bekçi, sonda saman balyası
        static void KitSledIcon()
        {
            var c = new RCanvas(KS, KS);
            const float deg = -30f; // yamaç eğimi
            float HillY(float x) => 104f + (x - 2f) * Mathf.Tan(deg * Mathf.Deg2Rad);
            var hill = new Mask(KS, KS); hill.Poly(KP(0, 0, 0, HillY(0), 100, HillY(100), 100, 0)); hill.InkTexture(971, 0.4f);
            c.Composite(hill, new Color(0.56f, 0.6f, 0.4f, 0.35f));
            var hay = new Mask(KS, KS); hay.Poly(KP(98, 6, 126, 6, 126, 30, 98, 30)); hay.InkTexture(972, 0.45f);
            c.Composite(hay, new Color(0.86f, 0.72f, 0.36f, 0.75f));
            // kızak
            float sx = 46f, sy = HillY(sx) + 8f;
            var deck = new Mask(KS, KS); deck.Poly(KRot(sx, sy, deg, sx - 18, sy - 2, sx + 16, sy - 2, sx + 16, sy + 3, sx - 18, sy + 3)); deck.InkTexture(973, 0.35f);
            c.Composite(deck, KWood);
            var scarf = new Mask(KS, KS); var sc = KRot(sx, sy, deg, sx - 2, sy + 15)[0] / KF;
            scarf.Poly(KP(sc.x - 3, sc.y, sc.x + 4, sc.y, sc.x - 12, sc.y + 6, sc.x - 13, sc.y + 2));
            c.Composite(scarf, KRedPaint);

            var ink = new Mask(KS, KS);
            Stroke(ink, KP(0, HillY(0), 30, HillY(30), 60, HillY(60), 100, HillY(100)), 2.6f * KF, 2.2f * KF, 974, 0.5f, 0.2f, 0.05f); // yamaç
            // gres izi (kesik)
            Stroke(ink, KP(4, HillY(4) + 2, 30, HillY(30) + 2), 1.2f * KF, 1f * KF, 975, 0.3f, 0.1f, 0.4f);
            // kızak: güverte + kıvrık ön uç + ayaklar
            Stroke(ink, KRot(sx, sy, deg, sx - 18, sy + 3, sx + 16, sy + 3, sx + 16, sy - 2, sx - 18, sy - 2, sx - 18, sy + 3), 2.4f * KF, 2f * KF, 976, 0.3f, 0.2f, 0.02f);
            Stroke(ink, KRot(sx, sy, deg, sx - 20, sy - 6, sx + 18, sy - 6, sx + 24, sy - 3, sx + 26, sy + 4, sx + 21, sy + 6), 2.4f * KF, 2f * KF, 977, 0.3f, 0.2f, 0.02f); // kızak demiri
            foreach (var lx in new[] { -12f, 0f, 12f }) { var a = KRot(sx, sy, deg, sx + lx, sy - 2)[0] / KF; var b = KRot(sx, sy, deg, sx + lx, sy - 6)[0] / KF; KLine(ink, a.x, a.y, b.x, b.y, 1.8f, 980 + (int)lx); }
            // oturan bekçi (kollar havada)
            var hip = KRot(sx, sy, deg, sx - 4, sy + 4)[0] / KF; var neck = KRot(sx, sy, deg, sx - 4, sy + 18)[0] / KF; var head = KRot(sx, sy, deg, sx - 4, sy + 24)[0] / KF;
            KLine(ink, hip.x, hip.y, neck.x, neck.y, 2.4f, 995);
            Stroke(ink, KEll(head.x, head.y, 4.4f, 4.4f, 14), 2f * KF, 1.8f * KF, 996, 0.2f, 0.1f, 0.02f);
            KLine(ink, neck.x, neck.y, neck.x - 6, neck.y + 10, 1.8f, 997); KLine(ink, neck.x, neck.y, neck.x + 6, neck.y + 11, 1.8f, 998);
            var knee = KRot(sx, sy, deg, sx + 8, sy + 9)[0] / KF; var foot = KRot(sx, sy, deg, sx + 14, sy + 4)[0] / KF;
            Stroke(ink, new List<Vector2> { hip * KF, knee * KF, foot * KF }, 2f * KF, 1.6f * KF, 999, 0.3f);
            // hız çizgileri (yamaç yukarısı)
            for (int i = 0; i < 3; i++) { var p = KRot(sx, sy, deg, sx - 26 - i * 3, sy + 6 + i * 6)[0] / KF; var q = KRot(sx, sy, deg, sx - 38 - i * 3, sy + 6 + i * 6)[0] / KF; KLine(ink, p.x, p.y, q.x, q.y, 1.2f, 1001 + i, 0.2f); }
            // saman balyası + sap çizgileri
            Stroke(ink, KP(98, 6, 98, 30, 126, 30, 126, 6, 98, 6), 2.4f * KF, 2f * KF, 1005, 0.4f, 0.2f, 0.02f);
            for (int i = 0; i < 4; i++) KLine(ink, 101 + i * 7, 9, 103 + i * 6, 27, 1f, 1006 + i, 0.4f);
            KLine(ink, 98, 18, 126, 19, 1.6f, 1011, 0.3f); // bağ ipi
            ink.InkTexture(1020, 0.3f);
            c.Composite(ink, KInk);
            Emit(c.ToTex(), "UI_Icon_KitSled", Vector4.zero);
        }
    }
}
