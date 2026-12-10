// Yaratık ses tarifleri: sis hortlağı (fısıltı döngüsü, ışıkta cızırtı, çığlık), martı, yengeç, bekçi kuşu.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        static readonly Vowel[] AllVowels = { Vowel.A, Vowel.O, Vowel.U, Vowel.E, Vowel.I };

        /// <summary>Hortlak fısıltısı döngüsü (6 sn, dairesel): fısıldayan heceler + nefesli uğultu.</summary>
        public static Clip WraithWhisper()
        {
            var r = Rng(80);
            float L = 6f; int n = N(L);
            var o = new float[n];
            // fısıltı heceleri (3 "ses")
            for (int voice = 0; voice < 3; voice++)
            {
                float t = Rnd(r, 0f, 0.5f);
                float shift = 0.9f + 0.18f * voice;
                while (t < L)
                {
                    int words = r.Next(2, 5);
                    for (int w = 0; w < words && t < L; w++)
                    {
                        float d = Rnd(r, 0.12f, 0.3f);
                        var va = AllVowels[r.Next(AllVowels.Length)];
                        var vb = AllVowels[r.Next(AllVowels.Length)];
                        var syl = Formant(d, Const(120f), tt => Vowel.Lerp(va, vb, tt / d), r, 1f, shift, 0f, 0f, 0f);
                        Env(syl, AR(d * 0.3f, d * 0.2f, d * 0.5f));
                        MixCirc(o, Nz(syl, Rnd(r, 0.4f, 1f)), N(t), 0.5f);
                        if (r.NextDouble() < 0.35)
                        {
                            float sd = Rnd(r, 0.08f, 0.2f);
                            var s = NoiseHitF(r, sd, NoiseColor.White, FType.BP, Const(Rnd(r, 4500f, 7000f)), 1.5f, AR(sd * 0.4f, 0.01f, sd * 0.5f));
                            MixCirc(o, Nz(s, 0.25f), N(t + d * 0.8f), 0.5f);
                        }
                        t += d + Rnd(r, 0.02f, 0.12f);
                    }
                    t += Rnd(r, 0.4f, 1.2f);
                }
            }
            // nefesli uğultu (dairesel filtre, döngü periyotlu süpürme)
            var breath = NoiseLoop(NoiseColor.Pink, n, r);
            float lf = LoopFreq(0.33f, L);
            Circ(breath, x => Filter(x, FType.BP, t => 320f * (float)Math.Pow(2, 0.8f * Sin(TAU * lf * t)), 4f));
            Nz(breath, 0.35f);
            float tf = LoopFreq(0.5f, L);
            var tone = new float[n];
            float tf1 = LoopFreq(220f, L), tf2 = LoopFreq(233.1f, L);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt;
                tone[i] = (Sin(TAU * tf1 * t) + 0.6f * Sin(TAU * tf2 * t)) * (0.5f + 0.5f * Sin(TAU * tf * t));
            }
            Nz(tone, 0.05f);
            for (int i = 0; i < n; i++) o[i] += breath[i] + tone[i];
            Circ(o, x =>
            {
                var rr = Copy(x);
                Reverb(x, rr, 0.8f, 0.5f, 0.35f, 1f, 1f, 0.02f);
                for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f;
            });
            return ML(o);
        }

        public static Clip WraithFreeze()
        {
            var r = Rng(81);
            float dur = 1.7f;
            var o = Buf(dur);
            var sizzle = Noise(NoiseColor.White, dur, r);
            Filter(sizzle, FType.HP, 2500f);
            Env(sizzle, t => Clamp01(t / 0.05f) * Exp(-t / 0.8f));
            var crack = Grains(dur, 260, r, rr => Env(Filter(White(0.005f, rr), FType.HP, Rnd(rr, 1500f, 5000f)), Perc(0.0002f, Rnd(rr, 0.0004f, 0.002f))), t => Exp(-t / 0.5f), 0.85f);
            var shriek = Formant(1.2f, Pts(0f, 620f, 0.2f, 700f, 1.2f, 330f), t => Vowel.Lerp(Vowel.I, Vowel.E, t / 1.2f), r, 0.6f, 1.4f, 0.03f, 0.2f, 0.5f);
            Env(shriek, AR(0.05f, 0.4f, 0.7f));
            var hiss = NoiseHitF(r, 1.2f, NoiseColor.Pink, FType.BP, ExpSweep(3200f, 1100f, 1.1f), 3f, AR(0.02f, 0.3f, 0.8f));
            o = Mix(o, Nz(sizzle), 0f, 0.4f);
            o = Mix(o, Nz(crack), 0f, 0.5f);
            o = Mix(o, Nz(shriek), 0.03f, 0.35f);
            o = Mix(o, Nz(hiss), 0f, 0.3f);
            return M(Rev(o, 0.6f, 0.5f, 0.18f, 0.8f));
        }

        public static Clip WraithScream()
        {
            var r = Rng(82);
            float dur = 1.6f;
            Func<float, float> p = Vibrato(Pts(0f, 360f, 0.15f, 820f, 1.0f, 700f, 1.5f, 480f), 7f, 0.4f, 0.1f);
            var v1 = Formant(dur, p, t => Vowel.Lerp(Vowel.E, Vowel.A, t / 0.3f), r, 0.25f, 1.2f, 0.04f, 0.45f);
            var v2 = Formant(dur, t => p(t) * 1.498f, t => Vowel.Lerp(Vowel.E, Vowel.A, t / 0.3f), r, 0.3f, 1.3f, 0.04f, 0.3f);
            var v3 = Formant(dur, t => p(t) * 0.993f, t => Vowel.O, r, 0.3f, 1.1f, 0.05f, 0.5f);
            var o = Sum(Nz(v1), Nz(v2, 0.55f), Nz(v3, 0.45f));
            // halka modülasyonu: ürkütücü metalik katman
            for (int i = 0; i < o.Length; i++) o[i] *= 0.75f + 0.25f * Sin(TAU * 63f * i * Dt);
            var screech = NoiseHitF(r, dur, NoiseColor.White, FType.BP, t => 2800f + 600f * Sin(TAU * 4f * t), 4f, AR(0.05f, 0.8f, 0.6f));
            o = Sum(o, Nz(screech, 0.3f));
            Env(o, AR(0.04f, 0.9f, 0.6f));
            Drive(Nz(o), 2f);
            var whoosh = NoiseHitF(r, 0.6f, NoiseColor.Pink, FType.BP, ExpSweep(300f, 2500f, 0.4f), 2f, AR(0.2f, 0.02f, 0.3f));
            var pre = Buf(0.15f);
            var all = Mix(pre, Nz(whoosh), 0f, 0.35f);
            all = Mix(all, Nz(o), 0.12f, 1f);
            return M(Rev(all, 0.75f, 0.45f, 0.3f, 1.2f, 0.02f));
        }

        public static Clip GullCaw(int v)
        {
            var r = Rng(90 + v);
            var o = Buf(v == 0 ? 0.6f : 0.95f);
            Func<float, float, float[]> call = (len, peak) =>
            {
                var c = Formant(len, Pts(0f, 720f, len * 0.15f, peak, len * 0.6f, peak * 0.85f, len, 640f), t => Vowel.Lerp(Vowel.E, Vowel.A, t / (len * 0.4f)), r, 0.12f, 1.85f, 0.025f, 0.55f);
                Drive(Nz(c), 2.6f);
                Biquad.Peak(2600f, 1.2f, 6f).Process(c);
                Env(c, AR(0.012f, len * 0.55f, len * 0.4f));
                return c;
            };
            if (v == 0)
            {
                o = Mix(o, Nz(call(0.38f, 1180f)), 0f, 1f);
            }
            else
            {
                o = Mix(o, Nz(call(0.12f, 1050f)), 0f, 0.7f);
                o = Mix(o, Nz(call(0.12f, 1100f)), 0.17f, 0.75f);
                o = Mix(o, Nz(call(0.36f, 1250f)), 0.36f, 1f);
            }
            HP1(o, 400f);
            return M(Rev(o, 0.6f, 0.5f, 0.12f, 0.6f));
        }

        public static Clip GullFlap()
        {
            var r = Rng(92);
            var o = Buf(0.75f);
            for (int k = 0; k < 5; k++)
            {
                var f = Sum(Nz(NoiseHit(r, 0.12f, NoiseColor.Pink, FType.LP, 900f, 0.8f, 0.012f, 0.035f)),
                            Nz(NoiseHit(r, 0.12f, NoiseColor.Pink, FType.BP, 420f, 1.5f, 0.01f, 0.03f), 0.6f));
                o = Mix(o, Nz(f), 0.12f * k + Rnd(r, 0f, 0.01f), 1f - 0.13f * k);
            }
            return M(o);
        }

        static float[] Chitin(Random r, float f)
        {
            var m = ModalHit(0.04f, f, new[] { 1f, 1.78f, 2.9f }, new[] { 1f, 0.6f, 0.3f }, new[] { 0.006f, 0.004f, 0.003f }, r, 0.05f);
            var c = Click(r, f * 1.4f, 0.0006f, 1f);
            return Sum(Nz(m, 0.7f), Nz(c, 1f));
        }

        public static Clip CrabClick()
        {
            var r = Rng(93);
            var o = Buf(0.4f);
            float t = 0;
            for (int k = 0; k < 6; k++)
            {
                o = Mix(o, Nz(Chitin(r, Rnd(r, 2600f, 3800f))), t, Rnd(r, 0.5f, 1f));
                t += Rnd(r, 0.03f, 0.07f);
            }
            return M(o);
        }

        public static Clip CrabPinch()
        {
            var r = Rng(94);
            var o = Buf(0.35f);
            o = Mix(o, Nz(Chitin(r, 2200f)), 0f, 0.6f);
            o = Mix(o, Nz(Chitin(r, 1800f)), 0.018f, 1f);
            o = Mix(o, Nz(ModalHit(0.1f, 1750f, new[] { 1f, 2.4f }, new[] { 1f, 0.5f }, new[] { 0.025f, 0.012f })), 0.018f, 0.5f);
            var squeak = Env(Osc(Wave.Sine, 0.06f, ExpSweep(2300f, 1600f, 0.05f)), AR(0.004f, 0.02f, 0.03f));
            o = Mix(o, Nz(squeak), 0.03f, 0.25f);
            return M(Rev(o, 0.3f, 0.5f, 0.06f, 0.2f));
        }

        static float[] BirdChirpCore(Random r, float p)
        {
            var o = Buf(0.7f);
            float[] at = { 0f, 0.13f, 0.32f };
            for (int k = 0; k < at.Length; k++)
            {
                float d = k == 2 ? 0.12f : 0.07f;
                float f0 = (3900f + 300f * k) * p;
                var c = Osc(Wave.Sine, d, t => f0 * (1f - 0.35f * Clamp01(t / (d * 0.6f)) + 0.45f * Clamp01((t - d * 0.6f) / (d * 0.4f))) * (1f + 0.02f * Sin(TAU * 38f * t)));
                Env(c, AR(0.005f, d * 0.5f, d * 0.4f));
                o = Mix(o, c, at[k], k == 2 ? 1f : 0.8f);
            }
            return o;
        }

        public static Clip BirdChirp()
        {
            var r = Rng(95);
            var o = Nz(BirdChirpCore(r, 1f));
            return M(Echo(o, 0.09f, 0.2f, 0.15f, 6000f, 0.3f));
        }
    }
}
