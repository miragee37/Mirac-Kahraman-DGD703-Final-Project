// [M4] Fırtına sesleri: sağanak döngüsü, uluyan rüzgâr döngüsü, uzak gök gürültüsü (3 çeşit), yakın yıldırım çatırtısı,
// yıldırım öncesi elektrik vızıltısı (uyarı), sert esinti "vuuş"u, diş takırtısı (soğuk).
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>Sağanak: yoğun pembe gürültü yatağı + alçak uğultu + çatı/yaprak şıpırtıları + ara ara oluk şakırtısı (40 sn, dairesel).</summary>
        public static Clip StormRainHeavy()
        {
            var r = Rng(4100);
            float L = 40f; int n = N(L);
            var outL = new float[n]; var outR = new float[n];
            var sw = SmoothLoopRandom(r, L, 4f, 11f, 4);
            for (int c = 0; c < 2; c++)
            {
                var dst = c == 0 ? outL : outR;
                var bed = NoiseLoop(NoiseColor.Pink, n, r);
                Circ(bed, x => { Filter(x, FType.HP, 300f); Filter(x, FType.LP, 9000f); });
                var hiss = NoiseLoop(NoiseColor.White, n, r);
                Circ(hiss, x => { Filter(x, FType.HP, 2500f); Filter(x, FType.LP, 11000f); });
                var low = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(low, x => Filter(x, FType.LP, 220f));
                Nz(bed); Nz(hiss); Nz(low);
                for (int i = 0; i < n; i++)
                {
                    float s = sw(i * Dt);
                    dst[i] = bed[i] * (0.5f + 0.15f * s) + hiss[i] * (0.12f + 0.06f * s) + low[i] * (0.22f + 0.08f * s);
                }
            }
            for (int k = 0; k < 9000; k++)
            {
                float d = Rnd(r, 0.0005f, 0.002f);
                var drop = Env(Filter(White(d * 8f, r), FType.HP, Rnd(r, 1200f, 7000f)), Perc(0.0002f, d));
                MixCircPan(outL, outR, Nz(drop, Rnd(r, 0.02f, 0.14f)), r.Next(n), 1f, Rnd(r, -0.95f, 0.95f));
            }
            for (int k = 0; k < 60; k++)
            {
                // oluktan dökülen su şakırtısı (kısa bant geçiren gürültü patlamaları)
                float dur = Rnd(r, 0.3f, 0.9f), fc = Rnd(r, 500f, 1400f);
                var gush = NoiseHitF(r, dur, NoiseColor.Pink, FType.BP, t => fc, 1.2f, AR(0.05f, dur * 0.5f, dur * 0.4f));
                MixCircPan(outL, outR, Nz(gush, Rnd(r, 0.05f, 0.14f)), r.Next(n), 1f, Rnd(r, -0.6f, 0.6f));
            }
            CircReverb(outL, outR, 0.6f, 0.5f, 0.12f);
            return new Clip(outL, outR, true);
        }

        /// <summary>Fırtına rüzgârı: güçlü ve sık esintiler, kapı aralığı gibi uluyan dar bant ıslık, alçak gövde gürültüsü (40 sn, dairesel).</summary>
        public static Clip StormWindHowl()
        {
            var r = Rng(4110);
            float L = 40f; int n = N(L);
            var gust = SmoothLoopRandom(r, L, 3f, 10f, 6);
            var g = Sampled(t => (float)Math.Pow(gust(t), 1.4), n);
            var outL = new float[n]; var outR = new float[n];
            for (int c = 0; c < 2; c++)
            {
                var dst = c == 0 ? outL : outR;
                var wander = SmoothLoopRandom(r, L, 2f, 7f, 4);
                var body = NoiseLoop(NoiseColor.Pink, n, r);
                Circ(body, x => Filter(x, FType.BP, t => 300f * (float)Math.Pow(2, 1.4f * (wander(t) - 0.3f) + 1.1f * g[(int)(t * SR) % n]), 0.8f));
                var howl = NoiseLoop(NoiseColor.White, n, r);
                var hf = SmoothLoopRandom(r, L, 3f, 9f, 3);
                float baseW = c == 0 ? 520f : 610f;
                Circ(howl, x => Filter(x, FType.BP, t => baseW * (0.75f + 0.6f * hf(t) + 0.5f * g[(int)(t * SR) % n]), 40f));
                var howl2 = NoiseLoop(NoiseColor.White, n, r);
                Circ(howl2, x => Filter(x, FType.BP, t => baseW * 1.9f * (0.8f + 0.4f * hf(t) + 0.4f * g[(int)(t * SR) % n]), 34f));
                var rumble = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(rumble, x => Filter(x, FType.LP, 110f));
                Nz(body); Nz(howl); Nz(howl2); Nz(rumble);
                for (int i = 0; i < n; i++)
                {
                    float gg = g[i];
                    dst[i] = body[i] * (0.4f + 0.6f * gg) + howl[i] * 0.3f * gg * gg + howl2[i] * 0.12f * gg * gg * gg + rumble[i] * (0.3f + 0.3f * gg);
                }
            }
            CircReverb(outL, outR, 0.55f, 0.6f, 0.1f);
            return new Clip(outL, outR, true);
        }

        /// <summary>Uzak gök gürültüsü: yuvarlanan alçak gürleme patlamaları, uzun sönüm (çeşit başına farklı ritim).</summary>
        public static Clip Thunder(int v)
        {
            var r = Rng(4120 + v * 13);
            float dur = 6.5f;
            var o = Buf(dur + 1.5f);
            int rolls = 3 + v;
            float t0 = 0.05f;
            for (int k = 0; k < rolls; k++)
            {
                float len = Rnd(r, 1.2f, 2.6f) * (k == 0 ? 1.3f : 1f);
                float g = k == 0 ? 1f : Rnd(r, 0.45f, 0.85f);
                var roll = NoiseHitF(r, len + 1f, NoiseColor.Brown, FType.LP, t => Lerp(260f, 90f, Clamp01(t / len)), 0.7f, AR(Rnd(r, 0.05f, 0.25f), len * 0.25f, len * 0.9f));
                var crackle = NoiseHitF(r, len, NoiseColor.Pink, FType.BP, t => Lerp(900f, 400f, Clamp01(t / len)), 0.6f, Perc(0.01f, len * 0.2f));
                o = Mix(o, Nz(roll), t0, g);
                o = Mix(o, Nz(crackle), t0, g * 0.12f);
                t0 += Rnd(r, 0.45f, 1.3f);
                if (t0 > dur - 2f) break;
            }
            var sub = Env(Osc(Wave.Sine, dur, t => 32f + 6f * Exp(-t)), AR(0.3f, 1.2f, 3.5f));
            o = Mix(o, Nz(sub), 0f, 0.35f);
            HP1(o, 25f);
            return M(Rev(o, 0.85f, 0.65f, 0.3f, 1.5f, 0.04f, 1.4f));
        }

        /// <summary>Yakın yıldırım: keskin beyaz çatırtı ("ÇAT!"), yırtılma, ardından kalın gürleme.</summary>
        public static Clip LightningCrack()
        {
            var r = Rng(4130);
            var o = Buf(4.5f);
            var snap = NoiseHit(r, 0.12f, NoiseColor.White, FType.HP, 1500f, 0.7f, 0.0005f, 0.025f);
            var rip = NoiseHitF(r, 0.9f, NoiseColor.White, FType.BP, t => Lerp(5000f, 1200f, Clamp01(t / 0.8f)), 0.8f, Perc(0.003f, 0.22f));
            // yırtılma içinde tıkırtılar
            var ticks = Buf(0.9f);
            for (int k = 0; k < 45; k++)
            {
                var ck = Click(r, Rnd(r, 1800f, 5000f), Rnd(r, 0.0008f, 0.002f));
                float at = (float)Math.Pow(r.NextDouble(), 1.8) * 0.8f;
                ticks = Mix(ticks, Nz(ck, Rnd(r, 0.3f, 1f) * (1f - at)), at, 1f);
            }
            var boom = NoiseHitF(r, 3.8f, NoiseColor.Brown, FType.LP, t => Lerp(400f, 80f, Clamp01(t / 2.5f)), 0.7f, AR(0.04f, 0.5f, 3f));
            var thump = Thump(1.2f, 70f, 30f, 0.5f, 0.45f, 0.003f);
            o = Mix(o, Nz(snap), 0f, 1f);
            o = Mix(o, Nz(rip), 0.01f, 0.6f);
            o = Mix(o, Nz(ticks), 0.02f, 0.35f);
            o = Mix(o, Nz(boom), 0.05f, 0.85f);
            o = Mix(o, Nz(thump), 0.03f, 0.6f);
            HP1(o, 28f);
            return M(Rev(o, 0.8f, 0.5f, 0.28f, 1.6f, 0.02f, 1.3f));
        }

        /// <summary>Yıldırım öncesi uyarı: havada elektrik vızıltısı (FM uğultu, yükselen), çıtırtılar sıklaşır, sonda kısa kesilir.</summary>
        public static Clip LightningCharge()
        {
            var r = Rng(4140);
            float dur = 2.8f;
            var buzz = FM(dur, t => 110f + 40f * Clamp01(t / dur), 1.5f, t => 2f + 4f * Clamp01(t / dur), 1f);
            Env(buzz, t => SmoothStep(t / 0.6f) * (t > dur - 0.08f ? 0f : 1f) * (0.4f + 0.6f * Clamp01(t / dur)));
            Filter(buzz, FType.HP, 90f);
            var hum = Env(Osc(Wave.Saw, dur, t => 60f + 25f * Clamp01(t / dur)), t => SmoothStep(t / 0.8f) * (t > dur - 0.08f ? 0f : 1f));
            Filter(hum, FType.LP, 900f);
            var cr = Buf(dur);
            for (int k = 0; k < 70; k++)
            {
                float at = (float)Math.Sqrt(r.NextDouble()) * (dur - 0.1f);
                var ck = Click(r, Rnd(r, 2500f, 7000f), Rnd(r, 0.0006f, 0.0018f));
                cr = Mix(cr, Nz(ck, Rnd(r, 0.3f, 1f)), at, 1f);
            }
            var o = Sum(Nz(buzz, 0.5f), Nz(hum, 0.35f), Nz(cr, 0.45f));
            return M(o);
        }

        /// <summary>Sert esinti: hızla yükselip sönen geniş bant "vuuuş" + üstte ıslık.</summary>
        public static Clip GustWhoosh()
        {
            var r = Rng(4150);
            float dur = 3.2f;
            var body = NoiseHitF(r, dur, NoiseColor.Pink, FType.BP, t => 250f * (float)Math.Pow(2, 1.6f * Sin(PI * Clamp01(t / dur))), 0.7f, AR(0.6f, 0.9f, 1.6f));
            var whistle = NoiseHitF(r, dur, NoiseColor.White, FType.BP, t => 700f + 500f * Sin(PI * Clamp01(t / dur)), 30f, AR(0.8f, 0.6f, 1.5f));
            var low = NoiseHitF(r, dur, NoiseColor.Brown, FType.LP, t => 160f, 0.7f, AR(0.5f, 1f, 1.5f));
            var o = Sum(Nz(body), Nz(whistle, 0.25f), Nz(low, 0.4f));
            return M(Rev(o, 0.5f, 0.6f, 0.15f, 0.6f));
        }

        /// <summary>Diş takırtısı: ~16 Hz ritimde küçük, kuru tıkırtılar (dişler birbirine).</summary>
        public static Clip TeethChatter()
        {
            var r = Rng(4160);
            float dur = 0.75f;
            var o = Buf(dur + 0.1f);
            float t = 0.01f; int k = 0;
            while (t < dur)
            {
                var hit = ModalHit(0.03f, Rnd(r, 2300f, 3100f), new[] { 1f, 1.9f, 3.1f }, new[] { 1f, 0.5f, 0.25f }, new[] { 0.006f, 0.004f, 0.003f }, r, 0.05f);
                var tk = Click(r, Rnd(r, 3500f, 5000f), 0.0008f);
                float g = (k % 2 == 0 ? 1f : 0.7f) * Rnd(r, 0.7f, 1f) * (1f - 0.4f * t / dur);
                o = Mix(o, Nz(Sum(Nz(hit), Nz(tk, 0.5f)), g), t, 1f);
                t += Rnd(r, 0.05f, 0.075f); k++;
            }
            return M(o);
        }
    }
}
