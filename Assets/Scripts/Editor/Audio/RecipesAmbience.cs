// Ambiyans döngüleri (30–48 sn, tamamen dairesel üretim => döngü noktasında tık yok):
// okyanus, rüzgâr, cırcır böcekleri, soba çıtırtısı, yağmur, fener lambası uğultusu.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>Döngü periyotlu yumuşak rastgele eğri (0..1): tam sayı devirli sinüs toplamı.</summary>
        static Func<float, float> SmoothLoopRandom(Random r, float L, float minPeriod, float maxPeriod, int terms = 4)
        {
            var f = new float[terms]; var ph = new float[terms]; var a = new float[terms];
            float sum = 0;
            for (int k = 0; k < terms; k++)
            {
                f[k] = LoopFreq(1f / Rnd(r, minPeriod, maxPeriod), L);
                ph[k] = Rnd(r, 0f, TAU);
                a[k] = Rnd(r, 0.5f, 1f);
                sum += a[k];
            }
            return t =>
            {
                float v = 0;
                for (int k = 0; k < f.Length; k++) v += a[k] * Sin(TAU * f[k] * t + ph[k]);
                return 0.5f + 0.5f * v / sum;
            };
        }

        static float[] Sampled(Func<float, float> f, int n) { var b = new float[n]; for (int i = 0; i < n; i++) b[i] = f(i * Dt); return b; }

        /// <summary>Dairesel stereo reverb (döngü başına sarar).</summary>
        static void CircReverb(float[] l, float[] r, float room, float damp, float wet, float width = 1f, float size = 1f) =>
            Circ2(l, r, (a, b) => Reverb(a, b, room, damp, wet, 1f, width, 0.02f, size));

        public static Clip AmbOcean()
        {
            var r = Rng(120);
            float L = 48f; int n = N(L);
            // dalga zarfları (dairesel, her dalganın kendi pan'ı)
            var envL = new float[n]; var envR = new float[n]; var foamL = new float[n]; var foamR = new float[n];
            float t0 = 0;
            while (t0 < L - 2f)
            {
                float rise = Rnd(r, 1.8f, 3.0f), fall = Rnd(r, 2.4f, 3.6f), amp = Rnd(r, 0.55f, 1f), pan = Rnd(r, -0.6f, 0.6f);
                int len = N(rise + fall * 2.5f);
                var e = new float[len]; var fo = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float t = i * Dt;
                    e[i] = t < rise ? (float)Math.Pow(SmoothStep(t / rise), 1.6) : Exp(-(t - rise) / fall);
                    float tf = t - rise - 0.3f;
                    fo[i] = tf < 0 ? 0 : Clamp01(tf / 0.25f) * Exp(-tf / (fall * 0.8f));
                }
                float a = (pan + 1f) * 0.25f * PI;
                int s = N(t0);
                MixCirc(envL, e, s, amp * (float)Math.Cos(a) * 1.41f); MixCirc(envR, e, s, amp * (float)Math.Sin(a) * 1.41f);
                MixCirc(foamL, fo, s, amp * (float)Math.Cos(a) * 1.41f); MixCirc(foamR, fo, s, amp * (float)Math.Sin(a) * 1.41f);
                t0 += Rnd(r, 5.0f, 8.0f);
            }
            float pk = Math.Max(Peak(envL), Peak(envR));
            Scale(envL, 1f / pk); Scale(envR, 1f / pk);
            float pf = Math.Max(Peak(foamL), Peak(foamR));
            Scale(foamL, 1f / pf); Scale(foamR, 1f / pf);

            var outL = new float[n]; var outR = new float[n];
            for (int c = 0; c < 2; c++)
            {
                var env = c == 0 ? envL : envR; var foam = c == 0 ? foamL : foamR; var dst = c == 0 ? outL : outR;
                var rumble = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(rumble, x => { Filter(x, FType.LP, 220f, 0.7f); Filter(x, FType.HP, 45f, 0.7f); });
                var wash = NoiseLoop(NoiseColor.Pink, n, r);
                Circ(wash, x => Filter(x, FType.LP, t => 350f + 2600f * (float)Math.Pow(env[(int)(t * SR) % n], 1.5), 0.6f));
                var hiss = NoiseLoop(NoiseColor.White, n, r);
                Circ(hiss, x => { Filter(x, FType.HP, 2200f); Filter(x, FType.LP, 9000f); });
                Nz(rumble); Nz(wash); Nz(hiss);
                for (int i = 0; i < n; i++)
                {
                    float e = env[i], f = foam[i];
                    dst[i] = rumble[i] * (0.18f + 0.15f * e) + wash[i] * (0.15f + 0.8f * e) + hiss[i] * (0.06f + 0.4f * f * f);
                }
            }
            // köpük damlacıkları
            for (int k = 0; k < 1400; k++)
            {
                int s = r.Next(n);
                float f = (foamL[s] + foamR[s]) * 0.5f;
                if (r.NextDouble() > f) continue;
                var d = Env(Filter(White(0.006f, r), FType.HP, Rnd(r, 2500f, 7000f)), Perc(0.0003f, Rnd(r, 0.0008f, 0.003f)));
                MixCircPan(outL, outR, Nz(d, Rnd(r, 0.05f, 0.18f)), s, 1f, Rnd(r, -0.8f, 0.8f));
            }
            CircReverb(outL, outR, 0.7f, 0.5f, 0.15f);
            return new Clip(outL, outR, true);
        }

        public static Clip AmbWind()
        {
            var r = Rng(121);
            float L = 40f; int n = N(L);
            var gust = SmoothLoopRandom(r, L, 6f, 18f, 5);
            var outL = new float[n]; var outR = new float[n];
            var g = Sampled(t => (float)Math.Pow(gust(t), 1.6), n);
            for (int c = 0; c < 2; c++)
            {
                var dst = c == 0 ? outL : outR;
                var wander = SmoothLoopRandom(r, L, 3f, 9f, 4);
                var body = NoiseLoop(NoiseColor.Pink, n, r);
                Circ(body, x => Filter(x, FType.BP, t => 380f * (float)Math.Pow(2, 1.3f * (wander(t) - 0.3f) + 0.8f * g[(int)(t * SR) % n]), 0.9f));
                var whistle = NoiseLoop(NoiseColor.White, n, r);
                var wf = SmoothLoopRandom(r, L, 4f, 12f, 3);
                float baseW = c == 0 ? 720f : 950f;
                Circ(whistle, x => Filter(x, FType.BP, t => baseW * (0.8f + 0.5f * wf(t) + 0.3f * g[(int)(t * SR) % n]), 28f));
                var rumble = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(rumble, x => Filter(x, FType.LP, 130f));
                Nz(body); Nz(whistle); Nz(rumble);
                for (int i = 0; i < n; i++)
                {
                    float gg = g[i];
                    dst[i] = body[i] * (0.35f + 0.65f * gg) + whistle[i] * 0.22f * gg * gg + rumble[i] * (0.2f + 0.2f * gg);
                }
            }
            CircReverb(outL, outR, 0.5f, 0.6f, 0.08f);
            return new Clip(outL, outR, true);
        }

        public static Clip AmbCrickets()
        {
            var r = Rng(122);
            float L = 30f; int n = N(L);
            var outL = new float[n]; var outR = new float[n];
            int crickets = 7;
            for (int c = 0; c < crickets; c++)
            {
                float carrier = Rnd(r, 3900f, 5200f);
                float pulseRate = Rnd(r, 26f, 42f);
                int pulses = r.Next(3, 6);
                float period = Rnd(r, 0.55f, 1.25f);
                float pan = Rnd(r, -0.85f, 0.85f);
                float gain = Rnd(r, 0.25f, 1f) * (c < 2 ? 1f : 0.6f);
                bool triller = c == crickets - 1;
                // bir cırlama
                float pl = 1f / pulseRate;
                int chirpPulses = triller ? 40 : pulses;
                var chirp = Buf(chirpPulses * pl + 0.02f);
                for (int p = 0; p < chirpPulses; p++)
                {
                    float pd = pl * 0.55f;
                    var pu = Osc(Wave.Sine, pd, t => carrier * (1f - 0.01f * t / pd));
                    for (int i = 0; i < pu.Length; i++) { float u = i / (float)pu.Length; pu[i] *= Sin(PI * u) * Sin(PI * u); }
                    chirp = Mix(chirp, pu, p * pl, p == 0 ? 0.8f : 1f);
                }
                float t0 = Rnd(r, 0f, period);
                float rest = triller ? Rnd(r, 2.5f, 4f) : 0f;
                while (t0 < L)
                {
                    float jitter = Rnd(r, -0.03f, 0.03f);
                    // ara sıra susar
                    if (r.NextDouble() > 0.08) MixCircPan(outL, outR, chirp, N(t0 + jitter), gain * Rnd(r, 0.8f, 1f), pan);
                    t0 += triller ? chirpPulses * pl + rest : period;
                }
            }
            // gece havası
            var airL = NoiseLoop(NoiseColor.Pink, n, r); var airR = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(airL, x => Filter(x, FType.LP, 900f)); Circ(airR, x => Filter(x, FType.LP, 900f));
            Nz(airL, 0.06f); Nz(airR, 0.06f);
            float pk = Math.Max(Peak(outL), Peak(outR));
            for (int i = 0; i < n; i++) { outL[i] = outL[i] / pk + airL[i]; outR[i] = outR[i] / pk + airR[i]; }
            CircReverb(outL, outR, 0.6f, 0.5f, 0.2f);
            return new Clip(outL, outR, true);
        }

        public static Clip AmbStoveCrackle()
        {
            var r = Rng(123);
            float L = 30f; int n = N(L);
            var flick = SmoothLoopRandom(r, L, 0.4f, 3f, 6);
            var roar = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(roar, x => { Filter(x, FType.LP, 380f, 0.8f); Filter(x, FType.HP, 60f, 0.7f); });
            var hiss = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(hiss, x => Filter(x, FType.HP, 2200f));
            Nz(roar); Nz(hiss);
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float f = flick(i * Dt);
                o[i] = roar[i] * (0.17f + 0.13f * f) + hiss[i] * 0.05f * f;
            }
            // çıtırtılar: kümeli olaylar
            float t = 0;
            while (t < L)
            {
                int cluster = r.Next(1, 8);
                float ct = t;
                for (int k = 0; k < cluster; k++)
                {
                    float big = (float)Math.Pow(r.NextDouble(), 3);
                    float d = Lerp(0.0005f, 0.004f, big);
                    var c = Env(Filter(White(d * 10f, r), FType.HP, Lerp(3000f, 900f, big)), Perc(0.0002f, d));
                    MixCirc(o, Nz(c, Lerp(0.08f, 0.9f, big)), N(ct), 1f);
                    ct += Rnd(r, 0.005f, 0.05f);
                }
                t += Rnd(r, 0.03f, 0.35f);
            }
            for (int k = 0; k < 14; k++)
            {
                var pop = Sum(Nz(Thump(0.1f, 220f, 110f, 0.02f, 0.02f), 0.6f), Nz(Click(r, 1500f, 0.002f, 0.8f)));
                MixCirc(o, Nz(pop, Rnd(r, 0.5f, 1f)), r.Next(n), 0.8f);
            }
            for (int k = 0; k < 3; k++) MixCirc(o, Nz(WoodKnock(r, Rnd(r, 120f, 200f), 0.3f, 1.3f), 0.35f), r.Next(n), 1f);
            var rr = Copy(o);
            CircReverb(o, rr, 0.3f, 0.6f, 0.08f);
            for (int i = 0; i < n; i++) o[i] = (o[i] + rr[i]) * 0.5f;
            return new Clip(o, true);
        }

        public static Clip AmbRain()
        {
            var r = Rng(124);
            float L = 40f; int n = N(L);
            var outL = new float[n]; var outR = new float[n];
            var sw = SmoothLoopRandom(r, L, 5f, 15f, 4);
            for (int c = 0; c < 2; c++)
            {
                var dst = c == 0 ? outL : outR;
                var bed = NoiseLoop(NoiseColor.Pink, n, r);
                Circ(bed, x => { Filter(x, FType.HP, 450f); Filter(x, FType.LP, 7500f); });
                var low = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(low, x => Filter(x, FType.LP, 300f));
                Nz(bed); Nz(low);
                for (int i = 0; i < n; i++) dst[i] = bed[i] * (0.4f + 0.08f * sw(i * Dt)) + low[i] * 0.12f;
            }
            // tek tek damlalar
            for (int k = 0; k < 5200; k++)
            {
                float d = Rnd(r, 0.0006f, 0.0025f);
                var drop = Env(Filter(White(d * 8f, r), FType.HP, Rnd(r, 1500f, 6000f)), Perc(0.0002f, d));
                if (r.NextDouble() < 0.25)
                {
                    var plip = Env(Osc(Wave.Sine, 0.02f, ExpSweep(Rnd(r, 2000f, 4500f), 1.3f * 3000f, 0.01f)), Perc(0.0005f, 0.003f));
                    drop = Sum(drop, Nz(plip, 0.5f));
                }
                MixCircPan(outL, outR, Nz(drop, Rnd(r, 0.03f, 0.2f)), r.Next(n), 1f, Rnd(r, -0.9f, 0.9f));
            }
            for (int k = 0; k < 220; k++)
            {
                var big = NoiseHit(r, 0.03f, NoiseColor.Pink, FType.BP, Rnd(r, 700f, 1600f), 1.5f, 0.0004f, 0.004f);
                MixCircPan(outL, outR, Nz(big, Rnd(r, 0.1f, 0.3f)), r.Next(n), 1f, Rnd(r, -0.7f, 0.7f));
            }
            CircReverb(outL, outR, 0.55f, 0.5f, 0.1f);
            return new Clip(outL, outR, true);
        }

        public static Clip AmbLampHum()
        {
            var r = Rng(125);
            float L = 30f; int n = N(L);
            var o = new float[n];
            float[] amps = { 0.35f, 1f, 0.3f, 0.22f, 0.1f, 0.06f };
            var flick = SmoothLoopRandom(r, L, 0.3f, 2f, 5);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt, v = 0;
                for (int k = 0; k < amps.Length; k++) v += amps[k] * Sin(TAU * 60f * (k + 1) * t + k * 0.7f);
                o[i] = v * (0.92f + 0.08f * flick(t));
            }
            Nz(o, 0.6f);
            // vızıltı (120 Hz kare, bant geçiren)
            var buzz = new float[n];
            for (int i = 0; i < n; i++) buzz[i] = Shape(Wave.Square, (i * Dt * 120f) % 1f, 120f * Dt);
            Circ(buzz, x => Filter(x, FType.BP, 2400f, 2f));
            Nz(buzz, 0.08f);
            // dönen mercek mekanizması: yavaş uğultu + saat tıkırtısı
            float rot = LoopFreq(0.1f, L);
            var mech = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(mech, x => Filter(x, FType.LP, 200f));
            Nz(mech, 0.25f);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt;
                o[i] += buzz[i] * (0.6f + 0.4f * flick(t)) + mech[i] * (0.6f + 0.4f * Sin(TAU * rot * t));
            }
            int ticks = 20;
            for (int k = 0; k < ticks; k++)
            {
                var tk = Sum(Nz(ModalHit(0.05f, 1900f, new[] { 1f, 2.3f }, new[] { 1f, 0.5f }, new[] { 0.01f, 0.006f }), 0.6f), Nz(Click(r, 3000f, 0.0008f)));
                MixCirc(o, Nz(tk, k % 2 == 0 ? 0.08f : 0.06f), (int)(k * n / (float)ticks) + N(0.37f), 1f);
            }
            return new Clip(o, true);
        }
    }
}
