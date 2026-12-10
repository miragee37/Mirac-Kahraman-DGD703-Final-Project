// Oynanış ses tarifleri: para, teslim, yakıt, kol/cırcır, silme, vana, çanlar, kornalar, dalga, gemi kazası,
// arıza alarmı, lamba, uyarılar, satın alma, sting'ler ve jingle'lar.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        static float[] CashBell(Random r, float f = 2100f, float decayMul = 1f)
        {
            var b = ModalHit(1.6f, f, new[] { 1f, 2.02f, 2.76f, 3.9f, 5.43f, 1.5f }, new[] { 1f, 0.45f, 0.6f, 0.28f, 0.18f, 0.3f },
                new[] { 0.9f * decayMul, 0.55f * decayMul, 0.5f * decayMul, 0.33f * decayMul, 0.22f * decayMul, 0.6f * decayMul }, r, 0.003f);
            var strike = Click(r, 6000f, 0.0012f, 0.8f);
            return Sum(Nz(b), Nz(strike, 0.3f));
        }

        static float[] CoinTinks(Random r, float dur, int count) =>
            Grains(dur, count, r, rr => Nz(Tinkle(rr, 3000f, 7000f, Rnd(rr, 0.03f, 0.09f)), Rnd(rr, 0.4f, 1f)), t => Exp(-t / (dur * 0.5f)), 0.3f);

        public static Clip Coin()
        {
            var r = Rng(40);
            var o = Buf(1.5f);
            // "ka": çekmece mekanizması
            var clunk = Sum(Nz(NoiseHit(r, 0.08f, NoiseColor.Pink, FType.BP, 650f, 1f, 0.0005f, 0.014f)), Nz(Thump(0.1f, 170f, 100f, 0.02f, 0.03f), 0.6f));
            var rattle = Grains(0.06f, 7, r, rr => Nz(Tinkle(rr, 2500f, 4500f, 0.01f)), null, 0.4f);
            o = Mix(o, Nz(clunk), 0f, 0.7f);
            o = Mix(o, Nz(rattle), 0.005f, 0.3f);
            // "ching": zil
            o = Mix(o, CashBell(r), 0.06f, 1f);
            o = Mix(o, Nz(CoinTinks(r, 0.35f, 6)), 0.09f, 0.22f);
            return M(Rev(o, 0.45f, 0.45f, 0.1f, 0.5f));
        }

        public static Clip Deposit()
        {
            var r = Rng(41);
            var o = Buf(1.0f);
            var thunk = WoodKnock(r, 150f, 0.3f, 1.2f);
            o = Mix(o, Nz(thunk), 0f, 0.9f);
            o = Mix(o, Nz(Thump(0.25f, 110f, 55f, 0.05f, 0.06f)), 0f, 0.6f);
            o = Mix(o, Nz(CoinTinks(r, 0.3f, 7)), 0.02f, 0.3f);
            o = Mix(o, Nz(Marimba(Hz("C6"), 0.5f, r)), 0.08f, 0.45f);
            o = Mix(o, Nz(Marimba(Hz("G6"), 0.7f, r)), 0.16f, 0.5f);
            return M(Rev(o, 0.5f, 0.5f, 0.12f, 0.5f));
        }

        public static Clip FuelPour()
        {
            var r = Rng(42);
            float dur = 2.0f;
            var stream = Noise(NoiseColor.Pink, dur, r);
            Filter(stream, FType.BP, t => 950f + 250f * Sin(TAU * 2.3f * t) + 120f * Sin(TAU * 5.1f * t), 0.9f);
            var spl = White(dur, r);
            Filter(spl, FType.HP, 2800f);
            var o = Sum(Nz(stream, 0.45f), Nz(spl, 0.08f));
            // kabarcıklar
            float tt = 0.05f;
            while (tt < dur - 0.25f)
            {
                o = Mix(o, Nz(Bubble(r, Rnd(r, 280f, 650f), Rnd(r, 0.015f, 0.035f), Rnd(r, 1.2f, 1.6f)), Rnd(r, 0.35f, 0.8f)), tt, 0.6f);
                if (r.NextDouble() < 0.6) o = Mix(o, Nz(Bubble(r, Rnd(r, 900f, 1700f), Rnd(r, 0.006f, 0.012f), 1.3f), 0.4f), tt + Rnd(r, 0.01f, 0.06f), 0.5f);
                tt += Rnd(r, 0.06f, 0.16f);
            }
            // bidondan "gulp" (hava girişi)
            for (float g = 0.25f; g < dur - 0.4f; g += Rnd(r, 0.32f, 0.45f))
            {
                var gulp = Env(Osc(Wave.Sine, 0.12f, ExpSweep(170f, 260f, 0.07f)), Perc(0.006f, 0.035f));
                o = Mix(o, Nz(gulp), g, 0.55f);
            }
            Env(o, AR(0.06f, dur - 0.4f, 0.3f));
            return M(Rev(o, 0.3f, 0.5f, 0.08f, 0.3f));
        }

        // [v0.13] RatchetClick / CrankRatchet → RecipesMechanical.cs

        /// <summary>Cam silme döngüsü: 4 bez darbesi (1.6 sn, dairesel).</summary>
        public static Clip Wipe()
        {
            var r = Rng(44);
            float L = 1.6f; int n = N(L);
            var o = new float[n];
            int strokes = 4; float sl = L / strokes;
            var base1 = NoiseLoop(NoiseColor.Pink, n, r);
            var base2 = NoiseLoop(NoiseColor.White, n, r);
            Circ(base1, x => Filter(x, FType.BP, t =>
            {
                float u = (t % sl) / sl; int k = (int)((t % L) / sl);
                return k % 2 == 0 ? Lerp(1100f, 2300f, u) : Lerp(2300f, 1200f, u);
            }, 1.3f));
            Circ(base2, x => Filter(x, FType.HP, 4000f));
            Nz(base1); Nz(base2);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt; float u = (t % sl) / sl;
                float e = Sin(PI * u); e *= e;
                o[i] = base1[i] * e * 0.8f + base2[i] * e * 0.12f;
            }
            // hafif cam gıcırtısı (2 darbede)
            for (int k = 0; k < strokes; k += 2)
            {
                var sq = Env(Osc(Wave.Sine, sl * 0.7f, Vibrato(Pts(0f, 1750f, sl * 0.7f, 2050f), 13f, 0.4f)), AR(0.05f, sl * 0.4f, 0.12f));
                MixCirc(o, Nz(sq, 0.07f), N(k * sl + sl * 0.15f), 1f);
            }
            return ML(o);
        }

        // [v0.13] WrenchTighten / ValveSqueak / DoorCreak / DoorThump → RecipesMechanical.cs

        public static Clip ShiftBell()
        {
            var r = Rng(47);
            var o = Buf(4.5f);
            var b1 = BellStrike(440f, 4f, 1f, 0.8f, r);
            var b2 = BellStrike(440f, 3.5f, 1f, 0.7f, r);
            o = Mix(o, Nz(b1), 0f, 1f);
            o = Mix(o, Nz(b2), 0.55f, 0.8f);
            return M(Rev(o, 0.7f, 0.4f, 0.18f, 1.5f, 0.02f));
        }

        public static Clip SpiritBell()
        {
            var r = Rng(48);
            var o = Buf(5f);
            var main = BellStrike(880f, 4f, 1.2f, 0.5f, r, 1.4f);
            var swell = Reverse(Env(BellStrike(880f, 0.6f, 0.6f, 0.5f, r), t => Exp(-t / 0.25f)));
            var shimmer = BellStrike(880f * 1.5f, 3.5f, 1f, 0.4f, r, 2f);
            o = Mix(o, Nz(swell), 0f, 0.35f);
            o = Mix(o, Nz(main), 0.55f, 1f);
            o = Mix(o, Nz(shimmer), 0.56f, 0.25f);
            o = Echo(o, 0.23f, 0.45f, 0.35f, 3000f);
            return M(Rev(o, 0.88f, 0.35f, 0.42f, 2.5f, 0.03f, 1.3f));
        }

        /// <summary>Pirinç/düdük benzeri korna sesi.</summary>
        static float[] Horn(Random r, float f, float dur, float a, float rel, float bright, float drive, Func<float, float> pitchMod = null)
        {
            Func<float, float> fr = pitchMod == null ? (Func<float, float>)(t => f * (0.96f + 0.04f * Clamp01(t / 0.15f))) : (t => f * pitchMod(t));
            var s = Unison(Wave.Saw, dur, fr, 3, 6f, r);
            var p = Osc(Wave.Pulse, dur, fr, 0.5f, 0.3f, 0.3f);
            var o = Sum(s, p);
            Filter(o, FType.LP, t => (250f + bright * Clamp01(t / a)) * (1f - 0.25f * Clamp01((t - dur + rel) / rel)), 1.2f);
            Drive(Nz(o), drive);
            Env(o, ADSR(a, 0.2f, 0.9f, dur - rel, rel));
            return o;
        }

        public static Clip ShipHorn()
        {
            var r = Rng(49);
            var o = Buf(3.2f);
            o = Mix(o, Nz(Horn(r, 98f, 3.0f, 0.15f, 0.5f, 1100f, 1.8f)), 0f, 1f);
            o = Mix(o, Nz(Horn(r, 147f, 3.0f, 0.18f, 0.5f, 1000f, 1.6f)), 0f, 0.65f);
            HP1(o, 60f);
            o = Echo(o, 0.38f, 0.25f, 0.25f, 1500f, 1.0f);
            return M(Rev(o, 0.8f, 0.5f, 0.3f, 2f, 0.04f, 1.2f));
        }

        public static Clip FogHorn()
        {
            var r = Rng(50);
            float dur = 3.8f;
            Func<float, float> grunt = t => t < 3.0f ? 1f : Lerp(1f, 0.62f, SmoothStep((t - 3.0f) / 0.7f));
            var h = Horn(r, 92f, dur, 0.3f, 0.7f, 700f, 2.2f, grunt);
            var sub = Env(Osc(Wave.Sine, dur, t => 46f * grunt(t)), ADSR(0.4f, 0.2f, 0.9f, dur - 0.7f, 0.7f));
            var o = Sum(Nz(h), Nz(sub, 0.22f));
            HP1(o, 40f);
            o = Echo(o, 0.52f, 0.3f, 0.3f, 1200f, 1.6f);
            return M(Rev(o, 0.85f, 0.5f, 0.35f, 2.5f, 0.05f, 1.3f));
        }

        public static Clip WaveWarning()
        {
            var r = Rng(51);
            float dur = 4.5f;
            var h1 = Horn(r, 73.4f, dur, 0.9f, 1.3f, 800f, 2.8f, t => 0.98f + 0.02f * Clamp01(t / 0.8f));
            var h2 = Horn(r, 77.8f, dur, 1.1f, 1.3f, 700f, 2.6f, t => 0.98f + 0.02f * Clamp01(t / 0.8f));
            var h3 = Horn(r, 110f, dur, 1.2f, 1.3f, 900f, 2.2f);
            var h4 = Horn(r, 146.8f, dur, 1.3f, 1.3f, 900f, 1.8f);
            var sub = Env(Osc(Wave.Sine, dur, 36.7f), AR(1.0f, 2.0f, 1.3f));
            var o = Sum(Nz(h1), Nz(h2, 0.7f), Nz(h3, 0.45f), Nz(h4, 0.3f), Nz(sub, 0.25f));
            HP1(o, 45f);
            return M(Rev(o, 0.85f, 0.5f, 0.35f, 2.5f, 0.05f, 1.3f));
        }

        public static Clip WaveCrash()
        {
            var r = Rng(52);
            float dur = 4.8f; float hit = 0.9f;
            var roar = Noise(NoiseColor.Brown, dur, r);
            Filter(roar, FType.LP, t => t < hit ? Lerp(200f, 1500f, t / hit) : Lerp(1500f, 300f, Clamp01((t - hit) / 2.5f)), 0.8f);
            Env(roar, t => t < hit ? (float)Math.Pow(t / hit, 2.2) : Exp(-(t - hit) / 1.0f));
            var crash = Noise(NoiseColor.Pink, dur - hit, r);
            Filter(crash, FType.LP, t => 9000f * Exp(-t / 0.6f) + 400f, 0.7f);
            Env(crash, Perc(0.01f, 0.4f));
            var boom = Thump(1.5f, 65f, 32f, 0.4f, 0.45f, 0.01f);
            var drops = Grains(2.5f, 160, r, rr => Env(Filter(White(0.006f, rr), FType.HP, Rnd(rr, 2500f, 6000f)), Perc(0.0003f, Rnd(rr, 0.0008f, 0.003f))), t => Exp(-t / 0.9f));
            var foam = Noise(NoiseColor.Pink, dur - hit, r);
            Filter(foam, FType.HP, 1500f);
            Env(foam, t => Clamp01(t / 0.2f) * Exp(-t / 1.3f) * (0.8f + 0.2f * Sin(TAU * 3.1f * t)));
            HP1(roar, 70f); HP1(roar, 70f);
            var o = Buf(dur);
            o = Mix(o, Nz(roar), 0f, 0.7f);
            o = Mix(o, Nz(crash), hit, 1f);
            o = Mix(o, Nz(boom), hit, 0.45f);
            o = Mix(o, Nz(drops), hit + 0.05f, 0.3f);
            o = Mix(o, Nz(foam), hit + 0.1f, 0.4f);
            return M(Rev(o, 0.6f, 0.5f, 0.18f, 1.2f));
        }

        static float[] Creak(Random r, float dur, float f0, float f1)
        {
            var src = Osc(Wave.Saw, dur, LinSweep(f0, f1, dur));
            float ph = 0, g = 0, jit = 0;
            for (int i = 0; i < src.Length; i++)
            {
                jit += Rnd(r) * 0.08f - jit * 0.02f;
                ph += (22f + 10f * jit) * Dt;
                if (ph >= 1f) { ph -= 1f; g = 1f; }
                g *= 0.9990f;
                src[i] *= 0.2f + 0.8f * g;
            }
            Filter(src, FType.BP, 520f, 2.5f);
            return Env(src, AR(0.1f, dur - 0.35f, 0.25f));
        }

        public static Clip ShipCrash()
        {
            var r = Rng(53);
            var o = Buf(3.8f);
            var boom = Sum(Nz(Thump(1.5f, 75f, 33f, 0.35f, 0.4f, 0.004f)), Nz(NoiseHit(r, 1.0f, NoiseColor.Brown, FType.LP, 450f, 0.8f, 0.003f, 0.3f), 0.8f));
            o = Mix(o, Nz(boom), 0f, 0.6f);
            for (int k = 0; k < 28; k++)
            {
                float t = (float)Math.Pow(r.NextDouble(), 1.8) * 1.4f;
                var w = WoodKnock(r, Rnd(r, 140f, 520f), 0.3f, Rnd(r, 0.6f, 1.6f));
                o = Mix(o, Nz(w), t, Rnd(r, 0.25f, 0.7f) * (1f - t / 2f));
            }
            var splinter = Grains(1.6f, 320, r, rr => Env(Filter(White(0.005f, rr), FType.HP, Rnd(rr, 1500f, 4000f)), Perc(0.0002f, Rnd(rr, 0.0006f, 0.003f))), t => Exp(-t / 0.5f), 0.8f);
            o = Mix(o, Nz(splinter), 0.01f, 0.35f);
            o = Mix(o, Nz(Creak(r, 1.6f, 110f, 85f)), 0.6f, 0.35f);
            o = Mix(o, Nz(Creak(r, 1.3f, 140f, 120f)), 1.6f, 0.25f);
            o = Mix(o, Nz(NoiseHit(r, 2.0f, NoiseColor.Pink, FType.BP, 900f, 0.7f, 0.05f, 0.7f)), 0.25f, 0.3f);
            return M(Rev(Drive(o, 1.4f), 0.7f, 0.5f, 0.22f, 1.5f));
        }

        public static Clip BreakdownAlarm()
        {
            var r = Rng(54);
            var o = Buf(2.6f);
            // elektrikli zil: tokmak 24 Hz ile vurur, iki patlama
            float[] bursts = { 0f, 1.15f };
            foreach (var bs in bursts)
            {
                for (float t = 0; t < 0.85f; t += 1f / 24f)
                {
                    var s = ModalHit(0.6f, 1260f, new[] { 1f, 2.73f, 5.1f, 1.5f }, new[] { 1f, 0.5f, 0.3f, 0.35f }, new[] { 0.35f, 0.2f, 0.12f, 0.25f }, r, 0.004f);
                    var tk = Click(r, 3500f, 0.0008f);
                    o = Mix(o, Sum(Nz(s), Nz(tk, 0.4f)), bs + t, 0.25f);
                }
            }
            Filter(o, FType.LP, 6000f);
            return M(Rev(o, 0.4f, 0.5f, 0.1f, 0.4f));
        }

        static float[] Hum(float dur, Func<float, float> f0, Func<float, float> amp)
        {
            var b = Buf(dur);
            float[] h = { 0.5f, 1f, 0.4f, 0.28f, 0.14f, 0.08f };
            for (int k = 0; k < h.Length; k++)
            {
                int kk = k + 1;
                var o = Osc(Wave.Sine, dur, t => f0(t) * kk, h[k]);
                for (int i = 0; i < b.Length; i++) b[i] += o[i];
            }
            for (int i = 0; i < b.Length; i++) b[i] *= amp(i * Dt);
            return b;
        }

        public static Clip LampOn()
        {
            var r = Rng(55);
            var o = Buf(1.5f);
            var relay = Sum(Nz(Thump(0.08f, 180f, 110f, 0.02f, 0.02f)), Nz(Click(r, 2500f, 0.0015f), 0.7f), Nz(ModalHit(0.1f, 1500f, new[] { 1f, 2.3f }, new[] { 1f, 0.5f }, new[] { 0.02f, 0.01f }), 0.3f));
            var zap = Grains(0.06f, 18, r, rr => Env(Filter(White(0.003f, rr), FType.HP, 3000f), Perc(0.0002f, 0.0007f)));
            var hum = Hum(1.45f, t => Lerp(55f, 100f, SmoothStep(t / 0.5f)), t => Clamp01(t / 0.35f) * (1f - SmoothStep((t - 0.9f) / 0.55f)));
            var shine = NoiseHitF(r, 1.2f, NoiseColor.Pink, FType.BP, ExpSweep(1500f, 7000f, 0.6f), 2f, AR(0.25f, 0.2f, 0.6f));
            var chime = FmBell(Hz("A6"), 1.0f, 0.4f, 2f, 0.6f);
            o = Mix(o, Nz(relay), 0f, 0.9f);
            o = Mix(o, Nz(zap), 0.015f, 0.25f);
            o = Mix(o, Nz(hum), 0.02f, 0.45f);
            o = Mix(o, Nz(shine), 0.05f, 0.18f);
            o = Mix(o, Nz(chime), 0.15f, 0.12f);
            return M(Rev(o, 0.5f, 0.5f, 0.12f, 0.6f));
        }

        public static Clip LampOff()
        {
            var r = Rng(56);
            var o = Buf(1.3f);
            var relay = Sum(Nz(Thump(0.08f, 160f, 100f, 0.02f, 0.02f)), Nz(Click(r, 2200f, 0.0015f), 0.7f));
            var hum = Hum(1.2f, t => Lerp(100f, 38f, SmoothStep(t / 1.0f)), t => Exp(-t / 0.35f));
            var dim = NoiseHitF(r, 0.8f, NoiseColor.Pink, FType.BP, ExpSweep(4000f, 600f, 0.6f), 2f, AR(0.01f, 0.05f, 0.6f));
            o = Mix(o, Nz(relay), 0f, 0.9f);
            o = Mix(o, Nz(hum), 0.01f, 0.5f);
            o = Mix(o, Nz(dim), 0.01f, 0.12f);
            return M(Rev(o, 0.5f, 0.5f, 0.12f, 0.6f));
        }

        static float[] Beep(float f, float dur)
        {
            var b = Sum(Osc(Wave.Triangle, dur, f), Osc(Wave.Sine, dur, f * 2f, 0.15f));
            return Env(b, AR(0.008f, dur - 0.04f, 0.03f));
        }

        public static Clip FuelLowWarning()
        {
            var o = Buf(1.3f);
            o = Mix(o, Beep(Hz("B5"), 0.14f), 0f, 1f);
            o = Mix(o, Beep(Hz("G5"), 0.16f), 0.17f, 1f);
            o = Mix(o, Beep(Hz("B5"), 0.14f), 0.5f, 0.8f);
            o = Mix(o, Beep(Hz("G5"), 0.16f), 0.67f, 0.8f);
            Filter(o, FType.LP, 3500f);
            return M(Echo(o, 0.12f, 0.2f, 0.15f, 3000f, 0.3f));
        }

        public static Clip Purchase()
        {
            var r = Rng(57);
            var o = Buf(1.4f);
            var clunk = Sum(Nz(NoiseHit(r, 0.08f, NoiseColor.Pink, FType.BP, 700f, 1f, 0.0005f, 0.012f)), Nz(Thump(0.1f, 180f, 110f, 0.02f, 0.025f), 0.5f));
            o = Mix(o, Nz(clunk), 0f, 0.5f);
            o = Mix(o, CashBell(r, 2350f, 0.7f), 0.04f, 0.75f);
            o = Mix(o, Nz(Marimba(Hz("E6"), 0.5f, r)), 0.1f, 0.6f);
            o = Mix(o, Nz(Marimba(Hz("A6"), 0.8f, r)), 0.2f, 0.7f);
            return M(Rev(o, 0.5f, 0.45f, 0.12f, 0.5f));
        }

        public static Clip ModifierSelect()
        {
            var r = Rng(58);
            var st = new St(1.8f);
            st.Add(Nz(NoiseHitF(r, 0.7f, NoiseColor.Pink, FType.BP, ExpSweep(350f, 3500f, 0.5f), 2.5f, AR(0.3f, 0.05f, 0.3f))), 0f, 0.35f);
            string[] ch = { "D5", "F5", "A5", "C6", "E6" };
            for (int i = 0; i < ch.Length; i++) st.Add(Nz(FmBell(Hz(ch[i]), 1.4f, 0.6f, 3.01f, 1.4f)), 0.3f + 0.05f * i, 0.45f, -0.5f + 0.25f * i);
            st.Add(Nz(Env(Osc(Wave.Sine, 0.6f, ExpSweep(Hz("D3"), Hz("D3") * 0.9f, 0.5f)), Perc(0.005f, 0.25f))), 0.3f, 0.5f);
            return st.Reverb(0.75f, 0.4f, 0.35f, 1.3f);
        }

        static float[] Brass(Random r, float f, float dur, float bright = 2200f)
        {
            var s = Unison(Wave.Saw, dur + 0.15f, Vibrato(Const(f), 5.2f, 0.08f, 0.25f), 3, 7f, r);
            Filter(s, FType.LP, t => 400f + bright * (Clamp01(t / 0.06f) * 0.8f + 0.2f) * (1f - 0.3f * Clamp01((t - 0.1f) / 0.6f)), 1.0f);
            return Env(s, ADSR(0.025f, 0.12f, 0.75f, dur, 0.12f));
        }

        public static Clip QuotaReached()
        {
            var r = Rng(59);
            var st = new St(2.6f);
            string[] mel = { "C5", "E5", "G5" };
            for (int i = 0; i < 3; i++)
            {
                st.Add(Nz(Brass(r, Hz(mel[i]), 0.1f)), 0.11f * i, 0.55f, -0.1f);
                st.Add(Nz(FmBell(Hz(mel[i]) * 2f, 0.6f, 0.3f, 3.5f, 1f)), 0.11f * i, 0.25f, 0.3f);
            }
            float t0 = 0.33f;
            st.Add(Nz(Brass(r, Hz("C6"), 1.0f)), t0, 0.7f, 0f);
            st.Add(Nz(Brass(r, Hz("G5"), 1.0f)), t0, 0.45f, -0.4f);
            st.Add(Nz(Brass(r, Hz("E5"), 1.0f)), t0, 0.4f, 0.4f);
            st.Add(Nz(Brass(r, Hz("C4"), 1.0f, 900f)), t0, 0.45f, 0f);
            st.Add(Nz(FmBell(Hz("C7"), 1.5f, 0.8f, 3.5f, 1f)), t0, 0.25f, 0.2f);
            var cym = NoiseHit(r, 1.6f, NoiseColor.White, FType.HP, 5000f, 0.7f, 0.002f, 0.5f);
            st.Add(Nz(cym), t0, 0.18f, 0.1f);
            st.Add(Nz(Thump(0.5f, 110f, 55f, 0.1f, 0.15f)), t0, 0.5f, 0f);
            return st.Reverb(0.7f, 0.4f, 0.25f, 1.3f);
        }

        public static Clip NightStart()
        {
            var r = Rng(60);
            var st = new St(4.5f);
            // derin davul + gong
            st.Add(Nz(Sum(Nz(Thump(1.6f, 62f, 30f, 0.5f, 0.55f, 0.003f)), Nz(NoiseHit(r, 0.8f, NoiseColor.Brown, FType.LP, 300f, 0.8f, 0.002f, 0.2f), 0.6f))), 0f, 1f);
            st.Add(Nz(BellStrike(220f, 4f, 1.1f, 0.5f, r, 1f)), 0f, 0.45f, -0.15f);
            // uğursuz pirinç kümesi
            string[] cl = { "D2", "A2", "D3", "Eb3" };
            for (int i = 0; i < cl.Length; i++)
            {
                var b = Unison(Wave.Saw, 3.8f, Const(Hz(cl[i])), 3, 9f, r);
                Filter(b, FType.LP, t => 150f + 800f * SmoothStep(t / 2.2f), 1.3f);
                Env(b, AR(1.6f, 0.9f, 1.2f));
                st.Add(Nz(b), 0.05f, i == 3 ? 0.3f : 0.4f, -0.4f + 0.27f * i);
            }
            // tiz "keman" glissando
            var gl = Env(Osc(Wave.Sine, 3.2f, Vibrato(ExpSweep(Hz("A5"), Hz("Bb5"), 3f), 5f, 0.15f)), AR(1.5f, 0.6f, 1.0f));
            st.Add(Nz(gl), 0.6f, 0.12f, 0.4f);
            st.Add(Nz(BellStrike(220f, 3f, 0.9f, 0.4f, r, 1f)), 1.9f, 0.25f, 0.2f);
            return st.Reverb(0.85f, 0.4f, 0.35f, 2.2f, 0.03f, 1.2f);
        }

        public static Clip Dawn()
        {
            var r = Rng(61);
            var st = new St(4.5f);
            string[] ch = { "D4", "F#4", "A4", "D5" };
            for (int i = 0; i < ch.Length; i++)
            {
                var b = Unison(Wave.Saw, 3.8f, Const(Hz(ch[i])), 4, 10f, r);
                Filter(b, FType.LP, t => 350f + 2200f * SmoothStep(t / 1.8f), 0.9f);
                Env(b, AR(1.2f, 1.3f, 1.2f));
                st.Add(Nz(b), 0f, 0.35f, -0.45f + 0.3f * i);
            }
            string[] arp = { "D6", "F#6", "A6", "D7", "A6", "F#6" };
            for (int i = 0; i < arp.Length; i++) st.Add(Nz(FmBell(Hz(arp[i]), 1.2f, 0.5f, 3.5f, 1.2f)), 0.7f + 0.14f * i, 0.3f, -0.4f + 0.16f * i);
            st.Add(Nz(BirdChirpCore(r, 1.0f)), 1.5f, 0.15f, 0.6f);
            st.Add(Nz(BirdChirpCore(r, 1.12f)), 2.3f, 0.12f, -0.6f);
            st.Add(Nz(Env(Osc(Wave.Sine, 3f, Hz("D2")), AR(1.0f, 1.0f, 1.0f))), 0f, 0.3f);
            return st.Reverb(0.8f, 0.4f, 0.3f, 1.8f);
        }

        public static Clip SuccessJingle()
        {
            var r = Rng(62);
            var st = new St(1.9f);
            string[] mel = { "C5", "E5", "G5", "C6" };
            for (int i = 0; i < mel.Length; i++)
            {
                st.Add(Nz(Marimba(Hz(mel[i]), 0.6f, r)), 0.1f * i, 0.6f, -0.2f + 0.13f * i);
                st.Add(Nz(FmBell(Hz(mel[i]) * 2f, 0.6f, 0.3f, 3.5f, 1f)), 0.1f * i, 0.2f, 0.25f);
            }
            st.Add(Nz(Marimba(Hz("E6"), 1.2f, r)), 0.42f, 0.6f, 0.2f);
            st.Add(Nz(Marimba(Hz("C6"), 1.2f, r)), 0.42f, 0.5f, -0.2f);
            st.Add(Nz(FmBell(Hz("G6"), 1.2f, 0.6f, 3.5f, 1f)), 0.42f, 0.3f, 0f);
            st.Add(Nz(Pluck(1.0f, Hz("C3"), r, 0.995f, 0.4f)), 0f, 0.4f, 0f);
            st.Add(Nz(Pluck(1.0f, Hz("G2"), r, 0.995f, 0.4f)), 0.42f, 0.4f, 0f);
            return st.Reverb(0.6f, 0.4f, 0.2f, 1f);
        }

        public static Clip FailJingle()
        {
            var r = Rng(63);
            var st = new St(2.6f);
            string[] mel = { "D4", "C#4", "C4", "B3" };
            float t = 0;
            for (int i = 0; i < 4; i++)
            {
                bool last = i == 3;
                float d = last ? 1.0f : 0.3f;
                float f = Hz(mel[i]);
                var s = Unison(Wave.Saw, d + 0.2f, last ? Vibrato(t2 => f * (1f - 0.03f * Clamp01((t2 - 0.6f) / 0.4f)), 5.5f, 0.35f, 0.15f) : Const(f), 2, 6f, r);
                // "wah" sürdin
                Filter(s, FType.BP, t2 => 350f + 1300f * Sin(PI * Clamp01(t2 / (last ? 0.5f : d))) * (last ? 1f - 0.6f * Clamp01((t2 - 0.5f) / 0.5f) : 1f), 1.6f);
                Env(s, ADSR(0.03f, 0.1f, 0.85f, d, 0.15f));
                st.Add(Nz(s), t, 0.8f, 0f);
                t += 0.34f;
            }
            return st.Reverb(0.55f, 0.5f, 0.18f, 1f);
        }

        public static Clip Fired()
        {
            var r = Rng(64);
            var st = new St(4.2f);
            Action<float, string[], float> stab = (at, notes, d) =>
            {
                for (int i = 0; i < notes.Length; i++) st.Add(Nz(Brass(r, Hz(notes[i]), d, 1600f)), at, 0.45f, -0.4f + 0.4f * i);
                st.Add(Nz(Sum(Nz(Thump(1.2f, 70f, 35f, 0.3f, d > 1 ? 0.6f : 0.2f, 0.002f)), Nz(NoiseHit(r, 0.6f, NoiseColor.Brown, FType.LP, 350f, 0.8f, 0.002f, 0.15f), 0.6f))), at, 0.8f);
            };
            stab(0f, new[] { "D3", "A3", "F4" }, 0.22f);
            stab(0.32f, new[] { "D3", "A3", "F4" }, 0.22f);
            stab(0.7f, new[] { "Bb2", "F3", "Db4" }, 2.0f);
            st.Add(Nz(BellStrike(147f, 3.2f, 1f, 0.4f, r, 1f)), 0.7f, 0.35f, 0f);
            return st.Reverb(0.8f, 0.45f, 0.3f, 2f, 0.03f, 1.2f);
        }

        public static Clip CountdownTick()
        {
            var r = Rng(65);
            var m = ModalHit(0.2f, 920f, new[] { 1f, 2.62f, 4.2f }, new[] { 1f, 0.45f, 0.2f }, new[] { 0.045f, 0.02f, 0.012f });
            var c = Click(r, 3000f, 0.0008f);
            return M(Sum(Nz(m), Nz(c, 0.3f)));
        }

        /// <summary>[M2] Kamp ateşine odun düştü: boğuk tahta tok + alev "vuf"u (yükselen boğuk nefes) + dağınık çıtırtı.</summary>
        public static Clip FireFeed()
        {
            var r = Rng(66);
            var o = Buf(1.6f);
            var knock = WoodKnock(r, 210f, 0.25f, 1.2f);
            var whoomp = NoiseHitF(r, 1.1f, NoiseColor.Brown, FType.LP, ExpSweep(160f, 1400f, 0.35f), 0.9f, AR(0.08f, 0.15f, 0.7f));
            var body = Thump(0.5f, 90f, 55f, 0.25f, 0.25f, 0.03f);
            var hiss = White(1.3f, r);
            Filter(hiss, FType.BP, 2600f, 0.7f);
            Env(hiss, t => Clamp01(t / 0.2f) * Exp(-t / 0.45f));
            var crack = Grains(1.4f, 55, r, rr => Env(Filter(White(0.004f, rr), FType.HP, Rnd(rr, 1200f, 3500f)), Perc(0.0002f, Rnd(rr, 0.0006f, 0.003f))), null, 0.9f);
            Env(crack, t => Clamp01((t - 0.05f) / 0.1f) * (1f - SmoothStep((t - 0.7f) / 0.7f)));
            o = Mix(o, Nz(knock), 0f, 0.55f);
            o = Mix(o, Nz(whoomp), 0.03f, 1f);
            o = Mix(o, Nz(body), 0.05f, 0.45f);
            o = Mix(o, Nz(hiss), 0.08f, 0.18f);
            o = Mix(o, Nz(crack), 0.1f, 0.4f);
            return M(o);
        }

        /// <summary>[ŞİŞ] Ateşte cızırdama döngüsü: ince yağ cızırtısı (yüksek BP gürültü, yavaş dalgalanma) + sık yağ patlamaları.</summary>
        public static Clip SkewerSizzle()
        {
            var r = Rng(93);
            float L = 3f; int n = N(L);
            var hiss = NoiseLoop(NoiseColor.White, n, r);
            Circ(hiss, x => { Filter(x, FType.BP, 5200f, 0.8f); Filter(x, FType.LP, 11000f); });
            var mod = NoiseLoop(NoiseColor.White, n, r);
            Circ(mod, x => { Filter(x, FType.LP, 5f); Filter(x, FType.LP, 5f); });
            Nz(mod, 1f); Nz(hiss);
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = hiss[i] * 0.45f * (0.7f + 0.3f * mod[i]);
            for (int k = 0; k < 140; k++)
            {
                var c = Nz(Env(Filter(White(0.008f, r), FType.HP, Rnd(r, 1800f, 6000f)), Perc(0.0002f, Rnd(r, 0.0005f, 0.004f))), Rnd(r, 0.15f, 0.8f));
                MixCirc(o, c, r.Next(n), 0.55f);
            }
            return ML(o);
        }

        /// <summary>[ŞİŞ] Kıtır ısırık + çiğneme: iki kısa kuru çatırtı kümesi + boğuk ağız tok sesi.</summary>
        public static Clip SkewerCrunch()
        {
            var r = Rng(94);
            var o = Buf(0.7f);
            for (int b = 0; b < 3; b++)
            {
                float at = b == 0 ? 0f : 0.22f + 0.17f * b;
                float g = b == 0 ? 1f : 0.55f;
                var crunch = Grains(0.09f, 26, r, rr => Env(Filter(White(0.005f, rr), FType.BP, Rnd(rr, 1500f, 4200f), 0.9f), Perc(0.0002f, Rnd(rr, 0.0008f, 0.004f))), null, 0.8f);
                var thud = Thump(0.08f, 140f, 70f, 0.015f, 0.03f, 0.001f);
                o = Mix(o, Nz(crunch), at, 0.9f * g);
                o = Mix(o, Nz(thud), at, 0.35f * g);
            }
            return M(o);
        }

        /// <summary>[ŞİŞ] Çiğ yiyince "ıyy": burun kıvırma, alçalan "ı-ü" sesi.</summary>
        public static Clip SkewerYuck()
        {
            var r = Rng(95);
            var o = Buf(0.6f);
            var v = Formant(0.5f, Pts(0f, 260f, 0.12f, 300f, 0.5f, 210f), t => Vowel.Lerp(Vowel.I, Vowel.U, t / 0.45f), r, 0.2f, 1.1f, 0.02f, 0.18f);
            Env(v, AR(0.03f, 0.25f, 0.2f));
            o = Mix(o, Nz(v), 0f, 0.9f);
            return M(o);
        }

        /// <summary>[ŞİŞ] Kömür yiyince öksürük: üç kesik, hırıltılı hava patlaması.</summary>
        public static Clip SkewerCough()
        {
            var r = Rng(96);
            var o = Buf(1.1f);
            for (int k = 0; k < 3; k++)
            {
                float at = k * 0.3f + Rnd(r, 0f, 0.04f);
                float g = 1f - 0.2f * k;
                var burst = NoiseHit(r, 0.22f, NoiseColor.Pink, FType.BP, Rnd(r, 650f, 900f), 0.8f, 0.004f, 0.07f);
                var voice = Formant(0.2f, Pts(0f, 190f, 0.2f, 150f), t => Vowel.Lerp(Vowel.A, Vowel.O, t / 0.2f), r, 0.55f, 1.05f, 0.03f, 0.5f);
                Env(voice, AR(0.005f, 0.05f, 0.12f));
                o = Mix(o, Nz(burst), at, 0.8f * g);
                o = Mix(o, Nz(voice), at, 0.55f * g);
            }
            return M(o);
        }

        /// <summary>[M2] Mancınık gıcırtısı: kalın kirişte yavaş yapış-kay + gerilen halat inlemesi (kapı gıcırtısından alçak, uzun).</summary>
        public static Clip CatapultCreak()
        {
            var r = Rng(67);
            float dur = 1.1f;
            float jit = 0;
            var src = Osc(Wave.Saw, dur, t => 120f + 45f * Sin(TAU * 0.55f * t) + 14f * Sin(TAU * 2.1f * t));
            var gate = new float[src.Length];
            float ph = 0, g = 0;
            for (int i = 0; i < gate.Length; i++)
            {
                jit += Rnd(r) * 0.05f - jit * 0.01f;
                ph += (13f + 5f * jit) * Dt;
                if (ph >= 1f) { ph -= 1f; g = 1f; }
                g *= 0.9988f;
                gate[i] = 0.2f + 0.8f * g;
            }
            for (int i = 0; i < src.Length; i++) src[i] *= gate[i];
            var a = Filter(Copy(src), FType.BP, 520f, 3f);
            var b = Filter(Copy(src), FType.BP, 1150f, 4f);
            var body = Filter(Copy(src), FType.LP, 300f);
            var rope = Filter(Osc(Wave.Saw, dur, t => 310f + 60f * t), FType.BP, 900f, 6f);
            Env(rope, t => 0.5f * Clamp01(t / 0.6f));
            var o = Sum(Nz(a), Nz(b, 0.4f), Nz(body, 0.5f), Nz(rope, 0.18f));
            Env(o, AR(0.08f, 0.6f, 0.35f));
            return M(Rev(Drive(o, 1.4f), 0.45f, 0.5f, 0.12f, 0.5f));
        }

        /// <summary>[M2] Mancınık "vuuş"u: kalın gövdeli hızlı hava yarma (varil havalanır).</summary>
        public static Clip CatapultWhoosh()
        {
            var r = Rng(68);
            var w = NoiseHitF(r, 0.9f, NoiseColor.Pink, FType.BP, Pts(0f, 300f, 0.18f, 1500f, 0.85f, 380f), 1.8f, AR(0.12f, 0.05f, 0.65f));
            var w2 = NoiseHitF(r, 0.9f, NoiseColor.White, FType.BP, Pts(0f, 900f, 0.18f, 3600f, 0.85f, 900f), 2.6f, AR(0.12f, 0.05f, 0.5f));
            var low = Env(Osc(Wave.Sine, 0.6f, ExpSweep(110f, 55f, 0.5f)), AR(0.1f, 0.05f, 0.4f));
            var o = Sum(Nz(w, 0.9f), Nz(w2, 0.25f), Nz(low, 0.45f));
            return M(o);
        }

        /// <summary>[M2] Mancınık kolu çapraz kirişe çarpar: büyük tahta "TONK" + gövde gümlemesi + kısa sallantı.</summary>
        public static Clip CatapultThunk()
        {
            var r = Rng(69);
            var o = Buf(1.3f);
            o = Mix(o, Nz(WoodKnock(r, 85f, 0.45f, 1.4f)), 0f, 1f);
            o = Mix(o, Nz(Thump(0.5f, 70f, 38f, 0.06f, 0.2f)), 0f, 0.9f);
            o = Mix(o, Nz(WoodKnock(r, 160f, 0.2f, 0.8f)), 0.11f, 0.3f);
            o = Mix(o, Nz(WoodKnock(r, 150f, 0.15f, 0.7f)), 0.2f, 0.15f);
            return M(Rev(Drive(o, 1.3f), 0.5f, 0.45f, 0.1f, 0.6f));
        }

        /// <summary>[M2] Varil ağa düşer: boğuk halat "fump"u + ip gerilme vınlaması.</summary>
        public static Clip CatapultNet()
        {
            var r = Rng(70);
            var o = Buf(1.0f);
            var fump = NoiseHitF(r, 0.5f, NoiseColor.Brown, FType.LP, ExpSweep(900f, 180f, 0.3f), 0.8f, AR(0.005f, 0.04f, 0.3f));
            var body = Thump(0.4f, 80f, 45f, 0.02f, 0.18f);
            var twang = Filter(Osc(Wave.Saw, 0.6f, t => 140f - 30f * t), FType.BP, 420f, 5f);
            Env(twang, t => Exp(-t / 0.18f));
            o = Mix(o, Nz(fump), 0f, 1f);
            o = Mix(o, Nz(body), 0f, 0.7f);
            o = Mix(o, Nz(twang), 0.01f, 0.25f);
            return M(o);
        }

        /// <summary>[M2] Mancınıkla fırlatılan oyuncu: çizgi film "vuuiiiiiii!" (yükselen, titreyen, uzaklaşırken düşen ses).</summary>
        public static Clip CatapultWheee()
        {
            var r = Rng(71);
            var o = Buf(1.9f);
            var pitch = Vibrato(Pts(0f, 300f, 0.18f, 560f, 0.5f, 700f, 1.25f, 640f, 1.7f, 380f), 7.5f, 0.7f, 0.25f);
            var voice = Formant(1.75f, pitch, t => t < 0.16f ? Vowel.Lerp(Vowel.U, Vowel.I, t / 0.16f) : (t > 1.35f ? Vowel.Lerp(Vowel.I, Vowel.E, (t - 1.35f) / 0.4f) : Vowel.I), r, 0.14f, 1.18f, 0.012f, 0.05f);
            Env(voice, AR(0.05f, 1.25f, 0.45f));
            var air = NoiseHitF(r, 1.6f, NoiseColor.Pink, FType.BP, Pts(0f, 500f, 0.6f, 1800f, 1.6f, 700f), 1.5f, AR(0.2f, 0.6f, 0.8f));
            o = Mix(o, Nz(voice), 0f, 0.95f);
            o = Mix(o, Nz(air), 0.05f, 0.18f);
            return M(Rev(o, 0.35f, 0.45f, 0.08f, 0.3f));
        }

        /// <summary>[M2] Oyuncu ağa düşer: yaylı "boooiiing" (titreşen perde) + ip fump'ı.</summary>
        public static Clip CatapultBoing()
        {
            var r = Rng(72);
            var o = Buf(1.1f);
            var spring = Osc(Wave.Sine, 1.0f, t => 150f + 120f * Exp(-t / 0.35f) * (1f + 0.5f * Sin(2f * PI * 11f * t)) + 60f * t);
            Env(spring, t => Exp(-t / 0.3f) * Clamp01(t / 0.004f));
            var twang = Filter(Osc(Wave.Saw, 0.8f, t => 210f + 40f * Sin(2f * PI * 9f * t)), FType.BP, 640f, 4f);
            Env(twang, t => Exp(-t / 0.22f));
            var fump = NoiseHitF(r, 0.4f, NoiseColor.Brown, FType.LP, ExpSweep(800f, 160f, 0.25f), 0.8f, AR(0.004f, 0.03f, 0.25f));
            o = Mix(o, Nz(fump), 0f, 0.7f);
            o = Mix(o, Nz(spring), 0.01f, 0.9f);
            o = Mix(o, Nz(twang), 0.01f, 0.3f);
            return M(o);
        }
    }
}
