// Oyuncu / çekirdek ses tarifleri: adımlar, zıplama, düşme, "uff", eşya etkileşimi, çarpmalar, alet sesleri,
// hayalet sesleri, ping, diriliş, el sallama, arayüz tıkları, oyuncu katıldı/ayrıldı.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        // ------------------------------------------------------------------ footsteps
        public static Clip FootstepSand(int v)
        {
            var r = Rng(100 + v);
            float p = 1f + 0.07f * (v - 1.5f) / 1.5f;
            float dur = 0.24f;
            var body = NoiseHitF(r, dur, NoiseColor.Pink, FType.LP, t => 1100f * p - t * 2500f, 0.7f, Perc(0.006f, 0.04f));
            var crunch = Grains(0.16f, 70, r, rr =>
            {
                float d = Rnd(rr, 0.002f, 0.006f);
                var g = White(d, rr);
                Filter(g, FType.BP, Rnd(rr, 1800f, 4800f) * p, 1.4f);
                return Env(g, Perc(0.0003f, d * 0.3f));
            }, t => Exp(-t / 0.045f), 0.7f);
            var th = Thump(dur, 130f * p, 80f, 0.04f, 0.025f, 0.003f);
            HP1(body, 120f);
            var o = Sum(Nz(body, 0.9f), Nz(crunch, 0.5f), Nz(th, 0.22f));
            Filter(o, FType.LP, 7000f);
            return M(o);
        }

        public static Clip FootstepWood(int v)
        {
            var r = Rng(200 + v);
            float baseF = 170f + v * 17f;
            var o = Buf(0.32f);
            var heel = WoodKnock(r, baseF, 0.25f);
            var toe = WoodKnock(r, baseF * 1.12f, 0.2f, 0.8f);
            var hollow = NoiseHit(r, 0.12f, NoiseColor.Pink, FType.BP, 380f + v * 25f, 2.2f, 0.002f, 0.03f);
            var scuff = NoiseHit(r, 0.05f, NoiseColor.White, FType.BP, 3000f, 1f, 0.004f, 0.008f);
            o = Mix(o, Nz(heel), 0f, 1f);
            o = Mix(o, Nz(hollow), 0f, 0.5f);
            o = Mix(o, Nz(toe), 0.035f + v * 0.004f, 0.45f);
            o = Mix(o, Nz(scuff), 0.03f, 0.12f);
            Filter(o, FType.LP, 6000f);
            return M(o);
        }

        public static Clip FootstepStone(int v)
        {
            var r = Rng(300 + v);
            float p = 1f + 0.06f * (v - 1.5f);
            var o = Buf(0.22f);
            var click = NoiseHit(r, 0.03f, NoiseColor.White, FType.HP, 2800f * p, 0.7f, 0.0003f, 0.0025f);
            var knock = NoiseHit(r, 0.06f, NoiseColor.Pink, FType.BP, 1100f * p, 1.4f, 0.0005f, 0.012f);
            var low = Thump(0.1f, 150f * p, 95f, 0.02f, 0.018f);
            var ring = ModalHit(0.1f, 880f * p, new[] { 1f, 1.83f, 3.07f }, new[] { 1f, 0.6f, 0.35f }, new[] { 0.012f, 0.009f, 0.006f }, r, 0.05f);
            var grit = Grains(0.07f, 22, r, rr => Env(Filter(White(0.003f, rr), FType.HP, 3500f), Perc(0.0002f, 0.0008f)), t => Exp(-t / 0.03f));
            o = Mix(o, Nz(click), 0, 0.55f);
            o = Mix(o, Nz(knock), 0, 0.8f);
            o = Mix(o, Nz(low), 0, 0.5f);
            o = Mix(o, Nz(ring), 0, 0.18f);
            o = Mix(o, Nz(grit), 0.008f, 0.22f);
            return M(o);
        }

        // ------------------------------------------------------------------ body
        public static Clip Jump()
        {
            var r = Rng(1);
            var whoosh = NoiseHitF(r, 0.32f, NoiseColor.Pink, FType.BP, ExpSweep(450f, 1700f, 0.2f), 1.6f, AR(0.04f, 0.04f, 0.14f));
            var push = Thump(0.12f, 130f, 70f, 0.04f, 0.03f);
            var boing = Env(Osc(Wave.Sine, 0.2f, ExpSweep(230f, 560f, 0.13f)), Perc(0.004f, 0.05f));
            var boing2 = Env(Osc(Wave.Triangle, 0.2f, ExpSweep(460f, 1120f, 0.13f)), Perc(0.004f, 0.035f));
            var o = Sum(Nz(whoosh, 0.7f), Nz(push, 0.55f), Nz(boing, 0.3f), Nz(boing2, 0.08f));
            return M(o);
        }

        public static Clip Land()
        {
            var r = Rng(2);
            var th = Thump(0.35f, 120f, 45f, 0.08f, 0.07f, 0.001f);
            var puff = NoiseHit(r, 0.25f, NoiseColor.Pink, FType.LP, 1300f, 0.8f, 0.002f, 0.05f);
            var sand = Grains(0.16f, 40, r, rr => Env(Filter(White(0.004f, rr), FType.BP, Rnd(rr, 2000f, 5000f), 1.2f), Perc(0.0003f, 0.0012f)), t => Exp(-t / 0.05f));
            var o = Sum(Nz(th, 1f), Nz(puff, 0.6f), Nz(sand, 0.22f));
            return M(Drive(o, 1.4f));
        }

        public static Clip Ragdoll()
        {
            var r = Rng(3);
            var o = Buf(0.7f);
            // Gövde çarpması
            var thud = Sum(Nz(Thump(0.3f, 95f, 42f, 0.08f, 0.08f, 0.001f)), Nz(NoiseHit(r, 0.2f, NoiseColor.Pink, FType.LP, 650f, 0.9f, 0.001f, 0.05f), 0.7f));
            // Çizgi film "UFF": u ünlüsü, düşen perde, sonda f sürtünmesi
            var voice = Formant(0.42f, Pts(0f, 245f, 0.045f, 285f, 0.38f, 150f), t => Vowel.Lerp(Vowel.O, Vowel.U, t / 0.15f), r, 0.12f, 1.12f, 0.015f, 0.1f);
            Env(voice, AR(0.012f, 0.2f, 0.17f));
            var f = NoiseHitF(r, 0.2f, NoiseColor.White, FType.BP, Const(4200f), 0.8f, AR(0.03f, 0.04f, 0.12f));
            var hsound = NoiseHitF(r, 0.06f, NoiseColor.White, FType.BP, Const(1500f), 1f, AR(0.01f, 0.01f, 0.03f));
            o = Mix(o, Nz(thud), 0f, 0.75f);
            o = Mix(o, Nz(hsound), 0.0f, 0.08f);
            o = Mix(o, Nz(voice), 0.015f, 1f);
            o = Mix(o, Nz(f), 0.3f, 0.12f);
            return M(o);
        }

        // ------------------------------------------------------------------ items
        public static Clip Grab()
        {
            var r = Rng(4);
            var cloth = NoiseHitF(r, 0.09f, NoiseColor.Pink, FType.BP, ExpSweep(1500f, 3200f, 0.06f), 1.1f, AR(0.008f, 0.012f, 0.05f));
            var pop = Env(Osc(Wave.Sine, 0.08f, ExpSweep(320f, 640f, 0.035f)), Perc(0.002f, 0.022f));
            var tick = Click(r, 2600f, 0.0012f);
            var o = Buf(0.16f);
            o = Mix(o, Nz(cloth), 0, 0.5f);
            o = Mix(o, Nz(pop), 0.012f, 0.7f);
            o = Mix(o, Nz(tick), 0.012f, 0.25f);
            return M(o);
        }

        /// <summary>[POLISH] Çalılığa girince yaprak hışırtısı: üst üste binen kısa pembe gürültü fırçalamaları + ince dal çıtırtıları.</summary>
        public static Clip BushRustle()
        {
            var r = Rng(61);
            var o = Buf(0.55f);
            float[] at = { 0f, 0.07f, 0.16f, 0.27f };
            for (int i = 0; i < at.Length; i++)
            {
                var brush = NoiseHitF(r, 0.2f, NoiseColor.Pink, FType.BP, ExpSweep(1800f + i * 260f, 3600f - i * 200f, 0.16f), 1.4f, AR(0.02f, 0.05f, 0.12f));
                o = Mix(o, Nz(brush), at[i], 0.42f - i * 0.06f);
                var twig = Click(r, 3200f + i * 400f, 0.0015f);
                o = Mix(o, Nz(twig), at[i] + 0.03f, 0.12f);
            }
            return M(o);
        }

        /// <summary>[POLISH] Fotoğraf modu: mekanik deklanşör (iki tık + kısa perde hışırtısı).</summary>
        public static Clip PhotoShutter()
        {
            var r = Rng(73);
            var o = Buf(0.3f);
            o = Mix(o, Nz(Click(r, 2400f, 0.002f)), 0f, 0.7f);
            o = Mix(o, Nz(NoiseHitF(r, 0.07f, NoiseColor.White, FType.BP, ExpSweep(5000f, 2500f, 0.06f), 1.2f, AR(0.003f, 0.01f, 0.05f))), 0.004f, 0.35f);
            o = Mix(o, Nz(Click(r, 1700f, 0.003f)), 0.085f, 0.6f);
            o = Mix(o, Nz(Env(Osc(Wave.Sine, 0.05f, ExpSweep(500f, 260f, 0.04f)), Perc(0.002f, 0.03f))), 0.085f, 0.35f);
            return M(o);
        }

        public static Clip Throw()
        {
            var r = Rng(5);
            var w = NoiseHitF(r, 0.42f, NoiseColor.Pink, FType.BP, Pts(0f, 500f, 0.13f, 2300f, 0.38f, 700f), 2.2f, AR(0.08f, 0.03f, 0.25f));
            var w2 = NoiseHitF(r, 0.42f, NoiseColor.White, FType.BP, Pts(0f, 1200f, 0.13f, 4800f, 0.38f, 1500f), 3f, AR(0.08f, 0.03f, 0.2f));
            var low = Env(Osc(Wave.Sine, 0.3f, ExpSweep(160f, 90f, 0.25f)), AR(0.06f, 0.02f, 0.15f));
            var o = Sum(Nz(w, 0.8f), Nz(w2, 0.25f), Nz(low, 0.3f));
            return M(o);
        }

        public static Clip Drop()
        {
            var r = Rng(6);
            var o = Buf(0.45f);
            var hit = Sum(Nz(Thump(0.2f, 150f, 70f, 0.05f, 0.045f)), Nz(NoiseHit(r, 0.12f, NoiseColor.Pink, FType.LP, 1100f, 0.8f, 0.001f, 0.03f), 0.6f), Nz(WoodKnock(r, 260f, 0.15f, 0.6f), 0.35f));
            o = Mix(o, hit, 0f, 1f);
            o = Mix(o, Copy(hit), 0.13f, 0.32f);
            o = Mix(o, Copy(hit), 0.21f, 0.1f);
            return M(o);
        }

        public static Clip ImpactWood()
        {
            var r = Rng(7);
            var modes = Nz(ModalHit(0.5f, 235f, WoodR, WoodA, new[] { 0.1f, 0.065f, 0.04f, 0.025f, 0.015f }, r, 0.02f));
            var tr = Nz(NoiseHit(r, 0.04f, NoiseColor.White, FType.BP, 2000f, 0.8f, 0.0003f, 0.004f), 0.6f);
            var th = Nz(Thump(0.2f, 130f, 80f, 0.03f, 0.04f), 0.6f);
            var hollow = Nz(NoiseHit(r, 0.15f, NoiseColor.Pink, FType.BP, 420f, 2.5f, 0.001f, 0.04f), 0.35f);
            var o = Sum(modes, tr, th, hollow);
            return M(Rev(Drive(o, 1.3f), 0.35f, 0.5f, 0.08f, 0.25f));
        }

        public static Clip ImpactMetal()
        {
            var r = Rng(8);
            var modes = Nz(ModalHit(1.4f, 410f, MetalR, MetalA, MetalD, r, 0.01f));
            var tr = Nz(NoiseHit(r, 0.03f, NoiseColor.White, FType.HP, 3000f, 0.7f, 0.0002f, 0.003f), 0.5f);
            var th = Nz(Thump(0.15f, 220f, 120f, 0.02f, 0.025f), 0.45f);
            var o = Sum(modes, tr, th);
            var b = Nz(ModalHit(0.6f, 410f * 1.03f, MetalR, MetalA, new[] { 0.3f, 0.2f, 0.15f, 0.1f, 0.08f, 0.05f, 0.03f }, r, 0.01f), 0.25f);
            o = Mix(o, b, 0.11f, 1f);
            return M(Rev(o, 0.4f, 0.4f, 0.07f, 0.3f));
        }

        public static Clip ImpactGlass()
        {
            var r = Rng(9);
            var modes = Nz(ModalHit(0.9f, 1850f, GlassR, GlassA, GlassD, r, 0.01f));
            var tr = Nz(NoiseHit(r, 0.02f, NoiseColor.White, FType.HP, 4500f, 0.7f, 0.0002f, 0.0018f), 0.55f);
            var th = Nz(Thump(0.06f, 500f, 300f, 0.01f, 0.01f), 0.2f);
            return M(Rev(Sum(modes, tr, th), 0.3f, 0.3f, 0.08f, 0.3f));
        }

        public static Clip BreakGlass()
        {
            var r = Rng(10);
            var o = Buf(1.4f);
            var hit = Nz(ModalHit(0.5f, 1700f, GlassR, GlassA, new[] { 0.12f, 0.1f, 0.08f, 0.06f, 0.04f }, r), 0.6f);
            var crash = Nz(NoiseHit(r, 0.5f, NoiseColor.White, FType.HP, 1800f, 0.7f, 0.0005f, 0.07f), 0.9f);
            var crunch = Nz(NoiseHit(r, 0.2f, NoiseColor.Pink, FType.BP, 850f, 1.2f, 0.0005f, 0.035f), 0.45f);
            var shards = Grains(1.0f, 55, r, rr => Nz(Tinkle(rr, 2500f, 8500f, Rnd(rr, 0.02f, 0.07f)), Rnd(rr, 0.3f, 1f)), t => Exp(-t / 0.22f), 0.3f);
            var debris = Grains(0.6f, 80, r, rr => Env(Filter(White(0.004f, rr), FType.HP, 4000f), Perc(0.0002f, 0.001f)), t => Exp(-t / 0.15f));
            o = Mix(o, crash, 0, 1f);
            o = Mix(o, hit, 0, 1f);
            o = Mix(o, crunch, 0, 1f);
            o = Mix(o, Nz(shards), 0.02f, 0.5f);
            o = Mix(o, Nz(debris), 0.01f, 0.25f);
            return M(Rev(o, 0.45f, 0.4f, 0.1f, 0.4f));
        }

        public static Clip LanternClick()
        {
            var r = Rng(11);
            var o = Buf(0.18f);
            Func<float, float[]> clk = p => Sum(
                Nz(Click(r, 3600f * p, 0.0012f, 1.8f)),
                Nz(ModalHit(0.06f, 2100f * p, new[] { 1f, 1.62f, 2.48f }, new[] { 1f, 0.6f, 0.4f }, new[] { 0.012f, 0.009f, 0.006f }), 0.5f));
            o = Mix(o, Nz(clk(1f)), 0f, 1f);
            o = Mix(o, Nz(clk(0.82f)), 0.03f, 0.55f);
            o = Mix(o, Nz(Thump(0.05f, 300f, 200f, 0.01f, 0.008f)), 0f, 0.3f);
            return M(o);
        }

        public static Clip FlareIgnite()
        {
            var r = Rng(12);
            var o = Buf(1.5f);
            var strike = NoiseHitF(r, 0.16f, NoiseColor.White, FType.BP, ExpSweep(2500f, 5500f, 0.12f), 1.6f, AR(0.01f, 0.07f, 0.06f));
            var strikeGr = Grains(0.12f, 25, r, rr => Env(Filter(White(0.003f, rr), FType.HP, 3000f), Perc(0.0002f, 0.0008f)));
            var whoosh = NoiseHitF(r, 0.8f, NoiseColor.Pink, FType.LP, ExpSweep(300f, 7000f, 0.18f), 1.2f, AR(0.05f, 0.12f, 0.5f));
            var pop = Thump(0.12f, 190f, 80f, 0.04f, 0.04f);
            var sizzle = White(1.2f, r);
            Filter(sizzle, FType.BP, 4200f, 0.8f);
            var crack = Grains(1.2f, 90, r, rr => Env(Filter(White(0.004f, rr), FType.HP, 2000f), Perc(0.0002f, Rnd(rr, 0.0005f, 0.002f))), null, 0.8f);
            Env(sizzle, t => Clamp01(t / 0.15f) * (0.55f + 0.45f * Exp(-t / 0.3f)) * (1f - SmoothStep((t - 0.8f) / 0.4f)));
            Env(crack, t => 1f - SmoothStep((t - 0.6f) / 0.6f));
            o = Mix(o, Nz(strike), 0f, 0.6f);
            o = Mix(o, Nz(strikeGr), 0f, 0.3f);
            o = Mix(o, Nz(whoosh), 0.08f, 1f);
            o = Mix(o, Nz(pop), 0.09f, 0.55f);
            o = Mix(o, Nz(sizzle), 0.2f, 0.32f);
            o = Mix(o, Nz(crack), 0.2f, 0.25f);
            return M(o);
        }

        /// <summary>Fişek cızırtısı döngüsü (4 sn, dairesel).</summary>
        public static Clip FlareLoop()
        {
            var r = Rng(13);
            float L = 4f; int n = N(L);
            var hiss = NoiseLoop(NoiseColor.White, n, r);
            Circ(hiss, x => { Filter(x, FType.BP, 3300f, 0.7f); Filter(x, FType.LP, 9000f); });
            var air = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(air, x => Filter(x, FType.HP, 1500f));
            var flutter = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(flutter, x => Filter(x, FType.LP, 280f));
            // yavaş titreşim (dairesel rastgele modülasyon)
            var mod = NoiseLoop(NoiseColor.White, n, r);
            Circ(mod, x => { Filter(x, FType.LP, 7f); Filter(x, FType.LP, 7f); });
            Nz(mod, 1f);
            var o = new float[n];
            Nz(hiss); Nz(air); Nz(flutter);
            for (int i = 0; i < n; i++)
            {
                float m = 0.78f + 0.22f * mod[i];
                o[i] = (hiss[i] * 0.6f + air[i] * 0.25f) * m + flutter[i] * 0.3f * (0.7f + 0.3f * m);
            }
            for (int k = 0; k < 70; k++)
            {
                var c = Nz(Env(Filter(White(0.006f, r), FType.HP, Rnd(r, 1200f, 3500f)), Perc(0.0002f, Rnd(r, 0.0004f, 0.0025f))), Rnd(r, 0.2f, 0.9f));
                MixCirc(o, c, r.Next(n), 0.6f);
            }
            return ML(o);
        }

        public static Clip WrenchHit()
        {
            var r = Rng(14);
            var modes = Nz(ModalHit(1.0f, 310f, new[] { 1f, 2.61f, 4.3f, 6.1f, 8.7f, 11.2f, 1.53f }, new[] { 1f, 0.7f, 0.5f, 0.35f, 0.25f, 0.15f, 0.4f },
                new[] { 0.32f, 0.24f, 0.17f, 0.12f, 0.08f, 0.05f, 0.25f }, r, 0.01f));
            var tr = Nz(NoiseHit(r, 0.05f, NoiseColor.Pink, FType.BP, 1600f, 0.8f, 0.0003f, 0.006f), 0.7f);
            var body = Nz(Thump(0.2f, 160f, 90f, 0.03f, 0.04f), 0.6f);
            var o = Sum(modes, tr, body);
            return M(Rev(Drive(o, 1.6f), 0.4f, 0.4f, 0.08f, 0.3f));
        }

        /// <summary>[TELGRAF+OMUZ] Telgraf: mors anahtarı tıkları + 820 Hz sinüs bipleri ("-.-. ...").</summary>
        public static Clip Telegraph()
        {
            var r = Rng(91);
            var o = Buf(1.1f);
            float[] st = { 0f, 0.20f, 0.30f, 0.50f, 0.66f, 0.76f, 0.86f };
            float[] ln = { 0.15f, 0.05f, 0.15f, 0.05f, 0.05f, 0.05f, 0.12f };
            for (int i = 0; i < st.Length; i++)
            {
                var tone = Env(Osc(Wave.Sine, ln[i] + 0.03f, 820f), AR(0.004f, ln[i] - 0.004f, 0.02f));
                o = Mix(o, Nz(tone), st[i], 0.5f);
                o = Mix(o, Nz(Click(r, 2300f, 0.0016f)), st[i], 0.55f);
                o = Mix(o, Nz(Click(r, 1500f, 0.0012f)), st[i] + ln[i], 0.3f);
            }
            return M(Rev(o, 0.2f, 0.5f, 0.06f, 0.12f));
        }

        /// <summary>[TELGRAF+OMUZ] Omuz darbesi: kalın gövde çarpışması + kısa çizgi film "ıhh" (vurulan).</summary>
        public static Clip Oof()
        {
            var r = Rng(92);
            var o = Buf(0.55f);
            var thud = Sum(Nz(Thump(0.22f, 120f, 55f, 0.05f, 0.06f, 0.001f)), Nz(NoiseHit(r, 0.12f, NoiseColor.Pink, FType.LP, 900f, 0.9f, 0.001f, 0.035f), 0.6f));
            var voice = Formant(0.3f, Pts(0f, 300f, 0.04f, 330f, 0.28f, 190f), t => Vowel.Lerp(Vowel.A, Vowel.U, t / 0.2f), r, 0.18f, 1.15f, 0.015f, 0.12f);
            Env(voice, AR(0.01f, 0.13f, 0.14f));
            o = Mix(o, Nz(thud), 0f, 0.8f);
            o = Mix(o, Nz(voice), 0.03f, 0.9f);
            return M(o);
        }

        public static Clip Slap()
        {
            var r = Rng(15);
            var crack = Nz(NoiseHit(r, 0.05f, NoiseColor.White, FType.HP, 1300f, 0.7f, 0.0004f, 0.011f));
            var skin = Nz(NoiseHit(r, 0.1f, NoiseColor.Pink, FType.BP, 950f, 0.9f, 0.0008f, 0.028f), 0.65f);
            var smack = Nz(Thump(0.08f, 190f, 90f, 0.02f, 0.022f), 0.35f);
            var o = Sum(crack, skin, smack);
            return M(Rev(Drive(o, 1.8f), 0.35f, 0.5f, 0.12f, 0.25f));
        }

        // ------------------------------------------------------------------ ghost
        public static Clip GhostWhoosh()
        {
            var r = Rng(16);
            var a = NoiseHitF(r, 1.0f, NoiseColor.Pink, FType.BP, Pts(0f, 300f, 0.45f, 1400f, 1.0f, 450f), 5f, AR(0.3f, 0.1f, 0.55f));
            var b = NoiseHitF(r, 1.0f, NoiseColor.Pink, FType.BP, Pts(0f, 620f, 0.45f, 2900f, 1.0f, 900f), 6f, AR(0.3f, 0.1f, 0.55f));
            var tone = Env(Osc(Wave.Sine, 1.0f, Vibrato(Pts(0f, 520f, 0.45f, 880f, 1.0f, 480f), 6f, 0.3f)), AR(0.35f, 0.1f, 0.5f));
            var o = Sum(Nz(a, 0.8f), Nz(b, 0.35f), Nz(tone, 0.12f));
            return M(Rev(o, 0.75f, 0.5f, 0.3f, 1.0f, 0.03f));
        }

        public static Clip GhostBoo()
        {
            var r = Rng(17);
            var o = Buf(1.1f);
            var plos = NoiseHit(r, 0.05f, NoiseColor.Pink, FType.LP, 450f, 0.8f, 0.0008f, 0.012f);
            Func<float, float> pitch = Vibrato(Pts(0f, 140f, 0.08f, 195f, 0.55f, 175f, 0.95f, 115f), 5.5f, 0.45f, 0.15f);
            var v1 = Formant(1.0f, pitch, t => Vowel.Lerp(Vowel.O, Vowel.U, t / 0.25f), r, 0.3f, 0.95f, 0.012f, 0.15f);
            var v2 = Formant(1.0f, t => pitch(t) * 2.008f, t => Vowel.Lerp(Vowel.O, Vowel.U, t / 0.25f), r, 0.4f, 1.05f, 0.012f, 0f);
            Env(v1, AR(0.03f, 0.5f, 0.38f));
            Env(v2, AR(0.08f, 0.45f, 0.4f));
            o = Mix(o, Nz(plos), 0f, 0.4f);
            o = Mix(o, Nz(v1), 0.012f, 1f);
            o = Mix(o, Nz(v2), 0.012f, 0.25f);
            return M(Rev(o, 0.8f, 0.45f, 0.32f, 1.1f, 0.03f));
        }

        public static Clip GhostPush()
        {
            var r = Rng(18);
            var w = NoiseHitF(r, 0.55f, NoiseColor.Pink, FType.BP, Pts(0f, 250f, 0.12f, 750f, 0.5f, 300f), 1.3f, AR(0.05f, 0.05f, 0.3f));
            var low = Env(Osc(Wave.Sine, 0.4f, ExpSweep(95f, 55f, 0.3f)), Perc(0.015f, 0.12f));
            var air = NoiseHitF(r, 0.5f, NoiseColor.White, FType.HP, Const(2500f), 0.7f, AR(0.06f, 0.02f, 0.25f));
            var o = Sum(Nz(w, 0.8f), Nz(low, 0.7f), Nz(air, 0.15f));
            return M(Rev(o, 0.7f, 0.5f, 0.22f, 0.7f));
        }

        // ------------------------------------------------------------------ signals
        static float[] FmBell(float f, float dur, float decay, float ratio = 3.5f, float index = 2f)
        {
            var b = FM(dur, Const(f), ratio, t => index * Exp(-t / (decay * 0.5f)));
            return Env(b, Perc(0.0015f, decay));
        }

        public static Clip Ping()
        {
            var o = Buf(0.7f);
            var a = Sum(Nz(FmBell(1318.5f, 0.5f, 0.18f, 2f, 1.2f)), Nz(Env(Osc(Wave.Sine, 0.5f, 2637f), Perc(0.001f, 0.08f)), 0.2f));
            var b = Sum(Nz(FmBell(1975.5f, 0.7f, 0.35f, 2f, 1.2f)), Nz(Env(Osc(Wave.Sine, 0.7f, 3951f), Perc(0.001f, 0.1f)), 0.15f));
            o = Mix(o, Nz(a), 0f, 0.7f);
            o = Mix(o, Nz(b), 0.075f, 1f);
            o = Echo(o, 0.13f, 0.3f, 0.28f, 5000f, 0.6f);
            return M(o);
        }

        public static Clip Revive()
        {
            var r = Rng(19);
            var o = Buf(2.2f);
            string[] notes = { "C5", "E5", "G5", "C6", "E6", "G6" };
            for (int i = 0; i < notes.Length; i++)
                o = Mix(o, Nz(FmBell(Hz(notes[i]), 1.2f, 0.55f, 3.5f, 1.6f)), 0.06f * i, 0.55f + 0.06f * i);
            var pad = Unison(Wave.Saw, 1.6f, Const(Hz("C4")), 5, 14f, r);
            var pad2 = Unison(Wave.Saw, 1.6f, Const(Hz("G4")), 5, 14f, r);
            var p = Sum(pad, pad2);
            Filter(p, FType.LP, ExpSweep(300f, 3500f, 0.7f), 1.5f);
            Env(p, AR(0.5f, 0.3f, 0.8f));
            var whoosh = NoiseHitF(r, 1.0f, NoiseColor.Pink, FType.BP, ExpSweep(400f, 6000f, 0.7f), 2f, AR(0.5f, 0.05f, 0.3f));
            o = Mix(o, Nz(p), 0f, 0.35f);
            o = Mix(o, Nz(whoosh), 0f, 0.25f);
            return M(Rev(o, 0.75f, 0.4f, 0.35f, 1.3f, 0.02f));
        }

        public static Clip EmoteWave()
        {
            var r = Rng(20);
            var o = Buf(0.7f);
            var w1 = Env(Osc(Wave.Sine, 0.16f, Vibrato(ExpSweep(950f, 1500f, 0.1f), 9f, 0.15f)), AR(0.015f, 0.08f, 0.06f));
            var w2 = Env(Osc(Wave.Sine, 0.26f, Vibrato(Pts(0f, 1250f, 0.08f, 1850f, 0.26f, 1500f), 8f, 0.2f)), AR(0.015f, 0.15f, 0.09f));
            var h1 = Env(Osc(Wave.Sine, 0.16f, ExpSweep(1900f, 3000f, 0.1f)), AR(0.015f, 0.08f, 0.06f));
            var br = NoiseHitF(r, 0.5f, NoiseColor.White, FType.BP, Const(2000f), 1.5f, AR(0.02f, 0.3f, 0.1f));
            o = Mix(o, Nz(w1), 0f, 0.8f);
            o = Mix(o, Nz(h1), 0f, 0.06f);
            o = Mix(o, Nz(w2), 0.19f, 1f);
            o = Mix(o, Nz(br), 0f, 0.04f);
            return M(Echo(o, 0.11f, 0.25f, 0.2f, 4000f, 0.3f));
        }

        // ------------------------------------------------------------------ UI
        public static Clip UiClick()
        {
            var r = Rng(21);
            var tone = Env(Osc(Wave.Sine, 0.06f, ExpSweep(1900f, 1300f, 0.02f)), Perc(0.0006f, 0.012f));
            var body = Env(Osc(Wave.Sine, 0.05f, 620f), Perc(0.0008f, 0.009f));
            var tick = Click(r, 5000f, 0.0007f, 0.8f);
            return M(Sum(Nz(tone, 0.8f), Nz(body, 0.35f), Nz(tick, 0.3f)));
        }

        public static Clip UiHover()
        {
            var tone = Env(Osc(Wave.Sine, 0.05f, ExpSweep(2300f, 2700f, 0.02f)), AR(0.002f, 0.004f, 0.025f));
            var sub = Env(Osc(Wave.Sine, 0.05f, 1150f), AR(0.002f, 0.002f, 0.02f));
            return M(Sum(Nz(tone, 0.8f), Nz(sub, 0.2f)));
        }

        /// <summary>Daktilo tuşu "tak": metal kol vuruşu + tahta gövde + hafif mekanizma tıkırtısı.</summary>
        public static Clip UiType()
        {
            var r = Rng(24);
            var o = Buf(0.14f);
            var strike = Sum(Nz(Click(r, 3800f, 0.0008f, 1.2f)),
                Nz(ModalHit(0.08f, 1750f, new[] { 1f, 1.77f, 2.69f, 4.1f }, new[] { 1f, 0.6f, 0.4f, 0.25f }, new[] { 0.012f, 0.009f, 0.006f, 0.004f }, r, 0.02f), 0.6f));
            var body = Sum(Nz(Thump(0.06f, 260f, 170f, 0.01f, 0.012f)), Nz(NoiseHit(r, 0.05f, NoiseColor.Pink, FType.BP, 900f, 1.2f, 0.0005f, 0.008f), 0.7f));
            var rattle = Grains(0.05f, 5, r, rr => Nz(Click(rr, Rnd(rr, 2500f, 5000f), 0.0005f)), null, 0.6f);
            o = Mix(o, Nz(strike), 0f, 0.8f);
            o = Mix(o, Nz(body), 0.002f, 0.6f);
            o = Mix(o, Nz(rattle), 0.012f, 0.15f);
            return M(Rev(o, 0.25f, 0.6f, 0.06f, 0.12f));
        }

        /// <summary>Lastik mühür "tok": yumuşak gövde vuruşu + lastik sıkışması + kâğıt şaplağı.</summary>
        public static Clip UiStamp()
        {
            var r = Rng(25);
            var o = Buf(0.4f);
            var thud = Thump(0.25f, 150f, 70f, 0.04f, 0.05f, 0.002f);
            var squish = NoiseHit(r, 0.08f, NoiseColor.Pink, FType.BP, 420f, 1.6f, 0.002f, 0.02f);
            var slap = NoiseHit(r, 0.04f, NoiseColor.White, FType.HP, 1800f, 0.7f, 0.0004f, 0.006f);
            var desk = WoodKnock(r, 190f, 0.25f, 0.9f);
            o = Mix(o, Nz(thud), 0f, 1f);
            o = Mix(o, Nz(squish), 0f, 0.5f);
            o = Mix(o, Nz(slap), 0.003f, 0.35f);
            o = Mix(o, Nz(desk), 0.004f, 0.4f);
            return M(Rev(Drive(o, 1.3f), 0.3f, 0.6f, 0.07f, 0.2f));
        }

        /// <summary>Kâğıt hışırtısı: çıtırtı taneleri + bant geçiren sürtünme.</summary>
        public static Clip UiPaper()
        {
            var r = Rng(26);
            float dur = 0.45f;
            var bed = Noise(NoiseColor.Pink, dur, r);
            Filter(bed, FType.BP, t => 2600f + 1200f * Sin(TAU * 7f * t), 0.9f);
            Env(bed, t => AR(0.05f, 0.18f, 0.2f)(t) * (0.7f + 0.3f * Sin(TAU * 13f * t)));
            var crinkle = Grains(dur, 90, r, rr => Env(Filter(White(0.004f, rr), FType.BP, Rnd(rr, 2000f, 7000f), 1.5f), Perc(0.0003f, Rnd(rr, 0.0005f, 0.002f))),
                t => AR(0.05f, 0.18f, 0.2f)(t), 0.7f);
            var o = Sum(Nz(bed, 0.6f), Nz(crinkle, 0.5f));
            Filter(o, FType.LP, 9000f);
            return M(o);
        }

        static float[] Marimba(float f, float dur, Random r, float bright = 1f)
        {
            var m = Modal(dur, new[] { new Mode(f, 1f, 0.45f), new Mode(f * 3.93f, 0.35f * bright, 0.09f), new Mode(f * 9.2f, 0.12f * bright, 0.03f) });
            var mallet = NoiseHit(r, 0.02f, NoiseColor.Pink, FType.LP, 2500f + 2000f * bright, 0.7f, 0.0005f, 0.002f);
            return Sum(Nz(m), Nz(mallet, 0.15f));
        }

        public static Clip PlayerJoin()
        {
            var r = Rng(22);
            var o = Buf(0.9f);
            o = Mix(o, Nz(Marimba(Hz("G5"), 0.6f, r)), 0f, 0.75f);
            o = Mix(o, Nz(Marimba(Hz("D6"), 0.8f, r)), 0.11f, 1f);
            o = Mix(o, Nz(FmBell(Hz("D7"), 0.6f, 0.3f, 2f, 0.8f)), 0.11f, 0.12f);
            return M(Rev(o, 0.5f, 0.5f, 0.15f, 0.5f));
        }

        public static Clip PlayerLeave()
        {
            var r = Rng(23);
            var o = Buf(0.9f);
            o = Mix(o, Nz(Marimba(Hz("D6"), 0.5f, r, 0.7f)), 0f, 0.8f);
            o = Mix(o, Nz(Marimba(Hz("G5"), 0.8f, r, 0.6f)), 0.13f, 1f);
            o = Mix(o, Nz(Marimba(Hz("D5"), 0.8f, r, 0.5f)), 0.13f, 0.35f);
            return M(Rev(o, 0.5f, 0.6f, 0.15f, 0.5f));
        }
    }
}
