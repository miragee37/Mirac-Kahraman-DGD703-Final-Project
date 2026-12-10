// [M3] Yağlayıcı + kule vinci + zipline/insan sapanı sesleri. Gıcırtılar RecipesMechanical gibi yapış-kay darbe dizisi + gövde rezonansı;
// tıklar kısa modal vuruş. Döngüler dairesel (Circ/MixCirc) + SeamRotate.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>Vinç tamburu döngüsü: dökme demir cırcır dili (tur başına 8 tık) + halat tamburda gerilir/çıtırdar + makara tıkırtısı + aks inlemesi.</summary>
        public static Clip CraneWinch(int v)
        {
            var r = Rng(4100 + v * 37);
            float L = 1.6f + 0.12f * v; int n = N(L);
            float fr = LoopFreq(1f / L, L), ph0 = (float)r.NextDouble();
            Func<float, float> load = t => { float s = Sin(PI * (fr * t + ph0)); return 0.45f + 0.55f * s * s; };
            var axle = SlipTrain(r, n, t => 30f + 18f * load(t), 0.28f, load, 0.03f);
            ResonateCirc(axle, new[] { 140f, 260f, 470f, 820f }, new[] { 7f, 8f, 9f, 10f }, new[] { 1f, 0.8f, 0.5f, 0.3f });
            var rope = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(rope, x => Filter(x, FType.BP, 900f, 0.9f));
            for (int i = 0; i < n; i++) rope[i] *= load(i * Dt);
            var stretch = SlipTrain(r, n, t => 70f + 25f * load(t), 0.35f, t => { float l = load(t); return l * l; });
            ResonateCirc(stretch, new[] { 330f, 700f, 1200f }, new[] { 5f, 6f, 7f }, new[] { 1f, 0.6f, 0.3f });
            var pawl = new float[n];
            int teeth = 8;
            for (int k = 0; k < teeth; k++)
            {
                int at = N(k * L / teeth + Rnd(r) * 0.004f);
                var hit = Nz(ModalHit(0.12f, Rnd(r, 1150f, 1300f), MetalR, MetalA, new[] { 0.05f, 0.04f, 0.03f, 0.025f, 0.02f, 0.015f, 0.01f }, r, 0.02f));
                MixCirc(pawl, hit, at, k % 2 == 0 ? 1f : 0.75f);
                MixCirc(pawl, Nz(Thump(0.08f, 210f, 150f, 0.02f, 0.02f), 0.6f), at, 0.6f);
            }
            var pulley = new float[n];
            for (int k = 0; k < 5; k++) MixCirc(pulley, Nz(WoodKnock(r, Rnd(r, 380f, 450f), 0.12f, 0.4f)), N(k * L / 5f + 0.07f), 0.5f);
            var o = new float[n];
            Nz(axle); Nz(rope); Nz(stretch); Nz(pawl); Nz(pulley);
            for (int i = 0; i < n; i++) o[i] = axle[i] * 0.45f + rope[i] * 0.2f + stretch[i] * 0.25f + pawl[i] * 0.75f + pulley[i] * 0.35f;
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.3f, 0.6f, 0.07f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(SeamRotate(o));
        }

        /// <summary>Vinç zili: küçük pirinç el çanı, iki vuruş.</summary>
        public static Clip CraneBell()
        {
            var r = Rng(4120);
            var o = Buf(2.4f);
            o = Mix(o, Nz(BellStrike(Rnd(r, 880f, 920f), 2.2f, 0.45f, 0.8f, r, 1.2f)), 0f, 0.9f);
            o = Mix(o, Nz(BellStrike(Rnd(r, 880f, 920f), 2.0f, 0.4f, 0.75f, r, 1.2f)), 0.26f, 0.75f);
            return M(Rev(o, 0.5f, 0.45f, 0.14f, 0.6f));
        }

        /// <summary>Halat kopar: lif çatırtısı → keskin "ŞAK" + kamçı vuuuş + aşağıda tahta gümlemesi.</summary>
        public static Clip RopeSnap()
        {
            var r = Rng(4130);
            var o = Buf(2.0f);
            var fibers = Grains(0.35f, 30, r, rr => Env(Filter(White(0.004f, rr), FType.BP, Rnd(rr, 1500f, 5000f), 1f), Perc(0.0002f, Rnd(rr, 0.0006f, 0.002f))), t => Clamp01(t / 0.3f), 0.8f);
            var crack = Nz(NoiseHit(r, 0.12f, NoiseColor.White, FType.HP, 1800f, 0.7f, 0.0003f, 0.02f));
            var whip = NoiseHitF(r, 0.5f, NoiseColor.Pink, FType.BP, ExpSweep(2600f, 500f, 0.35f), 1.4f, AR(0.01f, 0.08f, 0.35f));
            var thud = Nz(Thump(0.6f, 120f, 55f, 0.1f, 0.18f, 0.003f));
            o = Mix(o, Nz(fibers), 0f, 0.4f);
            o = Mix(o, crack, 0.32f, 1f);
            o = Mix(o, Nz(whip), 0.33f, 0.55f);
            o = Mix(o, thud, 1.15f, 0.8f);
            o = Mix(o, Nz(WoodKnock(r, 140f, 0.4f, 1.6f)), 1.17f, 0.6f);
            return M(Rev(Drive(o, 1.3f), 0.45f, 0.5f, 0.12f, 0.5f));
        }

        /// <summary>Gerilen halat / boş hazne uyarısı: yavaş lif inlemesi (yapış-kay) + birkaç çıtırtı.</summary>
        public static Clip RopeCreak(int v)
        {
            var r = Rng(4140 + v * 17);
            float dur = 1.1f; int n = N(dur);
            Func<float, float> fade = AR(0.08f, dur - 0.35f, 0.25f);
            var groan = SlipTrain(r, n, t => 18f + 26f * SmoothStep(t / dur), 0.4f, fade, 0.04f);
            groan = Resonate(groan, new[] { 240f, 520f, 900f, 1500f }, new[] { 6f, 7f, 8f, 9f }, new[] { 1f, 0.7f, 0.4f, 0.2f });
            var o = Buf(dur + 0.4f);
            o = Mix(o, Nz(groan), 0f, 0.85f);
            for (int k = 0; k < 4; k++)
                o = Mix(o, Nz(Env(Filter(White(0.01f, r), FType.BP, Rnd(r, 1800f, 4200f), 1f), Perc(0.0003f, 0.002f))), Rnd(r, 0.2f, dur - 0.1f), 0.35f);
            return M(Rev(o, 0.35f, 0.5f, 0.1f, 0.35f));
        }

        /// <summary>Zipline makarası döngüsü: çelik tekerlek kabloda vızıldar + kablo titreşimi + düzensiz tık (kablo ekleri).</summary>
        public static Clip ZipWhirr()
        {
            var r = Rng(4150);
            float L = 1.5f; int n = N(L);
            float f0 = LoopFreq(165f, L);
            var whine = new float[n];
            for (int i = 0; i < n; i++) { float t = i * Dt; whine[i] = Sin(TAU * f0 * t) * 0.6f + Sin(TAU * f0 * 2f * t) * 0.3f + Sin(TAU * f0 * 3.01f * t) * 0.12f; }
            var grit = SlipTrain(r, n, t => 240f, 0.5f, t => 1f, 0.05f);
            ResonateCirc(grit, new[] { 1100f, 2300f, 3800f }, new[] { 12f, 14f, 16f }, new[] { 1f, 0.6f, 0.3f });
            var hiss = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(hiss, x => Filter(x, FType.BP, 2600f, 0.6f));
            var ticks = new float[n];
            for (int k = 0; k < 6; k++) MixCirc(ticks, Nz(ModalHit(0.06f, Rnd(r, 1700f, 2100f), MetalR, MetalA, new[] { 0.03f, 0.025f, 0.02f, 0.015f, 0.01f, 0.008f, 0.006f }, r)), r.Next(n), Rnd(r, 0.4f, 1f));
            var o = new float[n];
            Nz(whine); Nz(grit); Nz(hiss); Nz(ticks);
            for (int i = 0; i < n; i++) o[i] = whine[i] * 0.35f + grit[i] * 0.3f + hiss[i] * 0.25f + ticks[i] * 0.4f;
            return ML(SeamRotate(o));
        }

        /// <summary>Can simidi tamponu: lastik "bomf" + yaylı yalpalama + kablo şangırtısı.</summary>
        public static Clip ZipBump()
        {
            var r = Rng(4160);
            var o = Buf(1.4f);
            var body = Nz(Thump(0.5f, 150f, 70f, 0.06f, 0.12f, 0.002f));
            var wob = Osc(Wave.Sine, 0.9f, t => 95f + 25f * Sin(TAU * 7f * t) * Exp(-t / 0.25f));
            Env(wob, Perc(0.005f, 0.22f));
            var slap = Nz(NoiseHit(r, 0.08f, NoiseColor.Pink, FType.BP, 700f, 0.8f, 0.0005f, 0.02f));
            var clank = Nz(ModalHit(0.6f, 520f, MetalR, MetalA, new[] { 0.3f, 0.25f, 0.2f, 0.15f, 0.12f, 0.08f, 0.05f }, r, 0.02f));
            o = Mix(o, body, 0f, 1f);
            o = Mix(o, Nz(wob), 0.01f, 0.6f);
            o = Mix(o, slap, 0f, 0.5f);
            o = Mix(o, clank, 0.02f, 0.3f);
            return M(Rev(Drive(o, 1.2f), 0.4f, 0.5f, 0.1f, 0.4f));
        }

        /// <summary>Sapan lastiği gerilir: yükselen lastik gıcırtısı (yapış-kay, perde gerginlikle artar).</summary>
        public static Clip SlingStretch()
        {
            var r = Rng(4170);
            float dur = 1.3f; int n = N(dur);
            Func<float, float> fade = AR(0.05f, dur - 0.2f, 0.15f);
            var sq = SlipTrain(r, n, t => 60f + 220f * SmoothStep(t / dur), 0.25f, fade, 0.03f);
            sq = Resonate(sq, new[] { 420f, 900f, 1600f }, new[] { 5f, 6f, 7f }, new[] { 1f, 0.55f, 0.25f });
            var o = Buf(dur + 0.3f);
            o = Mix(o, Nz(sq), 0f, 0.8f);
            o = Mix(o, Nz(WoodKnock(r, 240f, 0.2f, 0.6f)), 0f, 0.3f);
            return M(Rev(o, 0.3f, 0.5f, 0.08f, 0.3f));
        }

        /// <summary>Sapan bırakılır: kalın lastik "TWANG" (vibratolu, düşen perde) + vuuş.</summary>
        public static Clip SlingTwang()
        {
            var r = Rng(4180);
            var o = Buf(1.6f);
            var tw = Osc(Wave.Saw, 1.1f, t => (110f + 70f * Exp(-t / 0.08f)) * (1f + 0.06f * Sin(TAU * 13f * t) * Exp(-t / 0.4f)));
            Filter(tw, FType.LP, t => 300f + 2200f * Exp(-t / 0.12f), 1.2f);
            Env(tw, Perc(0.002f, 0.32f));
            var snap = Nz(NoiseHit(r, 0.05f, NoiseColor.White, FType.HP, 2500f, 0.7f, 0.0002f, 0.008f));
            var whoosh = NoiseHitF(r, 0.7f, NoiseColor.Pink, FType.BP, ExpSweep(500f, 1800f, 0.5f), 1.1f, AR(0.05f, 0.15f, 0.4f));
            o = Mix(o, Nz(tw), 0f, 0.9f);
            o = Mix(o, snap, 0f, 0.6f);
            o = Mix(o, Nz(whoosh), 0.03f, 0.45f);
            return M(Rev(Drive(o, 1.25f), 0.35f, 0.5f, 0.08f, 0.35f));
        }

        /// <summary>Saman yığınına iniş: boğuk "flumf" + kuru saman hışırtısı.</summary>
        public static Clip HayFlump()
        {
            var r = Rng(4190);
            var o = Buf(1.3f);
            var body = Nz(Thump(0.4f, 110f, 60f, 0.05f, 0.1f, 0.006f));
            var puff = Nz(NoiseHit(r, 0.3f, NoiseColor.Brown, FType.LP, 600f, 0.7f, 0.004f, 0.08f));
            var straw = Grains(0.9f, 70, r, rr => Env(Filter(White(0.01f, rr), FType.BP, Rnd(rr, 2500f, 7000f), 1.2f), Perc(0.0005f, Rnd(rr, 0.002f, 0.006f))), t => Exp(-t / 0.3f), 0.8f);
            o = Mix(o, body, 0f, 0.9f);
            o = Mix(o, puff, 0f, 0.6f);
            o = Mix(o, Nz(straw), 0.01f, 0.45f);
            return M(Rev(o, 0.3f, 0.6f, 0.06f, 0.3f));
        }

        /// <summary>Hazneye yağ dökülür: bidon ağzından "gluk gluk" kabarcıklar + akış.</summary>
        public static Clip OilGlug()
        {
            var r = Rng(4200);
            var o = Buf(1.6f);
            float t0 = 0f;
            for (int k = 0; k < 6; k++)
            {
                t0 += Rnd(r, 0.13f, 0.22f);
                o = Mix(o, Nz(Bubble(r, Rnd(r, 180f, 260f), Rnd(r, 0.03f, 0.05f), 1.6f)), t0, Rnd(r, 0.6f, 1f));
            }
            var flow = NoiseHitF(r, 1.4f, NoiseColor.Pink, FType.BP, t => 900f, 0.8f, AR(0.08f, 1.0f, 0.3f));
            o = Mix(o, Nz(flow), 0.05f, 0.25f);
            return M(Rev(o, 0.3f, 0.6f, 0.08f, 0.3f));
        }

        /// <summary>Tek yağ damlası dişliye: minik "tip".</summary>
        public static Clip OilDrip(int v)
        {
            var r = Rng(4210 + v * 5);
            var o = Buf(0.4f);
            o = Mix(o, Nz(Bubble(r, Rnd(r, 900f, 1300f), 0.012f, 1.8f)), 0f, 0.8f);
            o = Mix(o, Nz(ModalHit(0.15f, Rnd(r, 2400f, 2900f), MetalR, MetalA, new[] { 0.02f, 0.015f, 0.012f, 0.01f, 0.008f, 0.006f, 0.004f }, r)), 0.005f, 0.25f);
            return M(Rev(o, 0.25f, 0.6f, 0.06f, 0.2f));
        }
    }
}
