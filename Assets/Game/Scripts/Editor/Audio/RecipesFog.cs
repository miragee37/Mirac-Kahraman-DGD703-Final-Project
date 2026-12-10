// [M3] Sis sesleri: el sis düdüğünün derin "BWAAA"sı (körükten üflenen, kalkışta hafif perde yükselmesi), düdük kolu/körük döngüsü,
// sis seti gelirken alçak, uzak gürleme.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>El sis düdüğü: körük basıncıyla açılan kalın kamışlı boru. Kalkışta perde %12 aşağıdan gelir ("bwa"), sonda nefes biter.</summary>
        public static Clip FogHornHand()
        {
            var r = Rng(3200);
            float dur = 2.5f;
            Func<float, float> pm = t => (t < 0.18f ? Lerp(0.88f, 1f, SmoothStep(t / 0.18f)) : 1f) * (t > 2.0f ? Lerp(1f, 0.9f, SmoothStep((t - 2.0f) / 0.5f)) : 1f);
            var h = Horn(r, 78f, dur, 0.12f, 0.45f, 620f, 2.6f, pm);
            var sub = Env(Osc(Wave.Sine, dur, t => 39f * pm(t)), ADSR(0.2f, 0.2f, 0.85f, dur - 0.5f, 0.5f));
            var air = NoiseHitF(r, dur, NoiseColor.Pink, FType.BP, t => 900f, 0.7f, AR(0.05f, dur - 0.5f, 0.45f));
            var o = Sum(Nz(h), Nz(sub, 0.25f), Nz(air, 0.05f));
            HP1(o, 35f);
            o = Echo(o, 0.48f, 0.28f, 0.28f, 1100f, 1.4f);
            return M(Rev(o, 0.85f, 0.5f, 0.32f, 2.2f, 0.05f, 1.3f));
        }

        /// <summary>Düdük kolu + körük döngüsü: dökme demir aks inlemesi, tur başına iki cırcır tıkı, körüğün hırıltılı nefesi.</summary>
        public static Clip FoghornCrank()
        {
            var r = Rng(3210);
            float rev = 1.385f; // kod: 260°/sn
            float L = 2f * rev; int n = N(L);
            float fr = 1f / rev;
            Func<float, float> load = t => { float s = Sin(PI * fr * t); return 0.3f + 0.7f * s * s; };
            var axle = SlipTrain(r, n, t => 18f + 14f * load(t), 0.3f, load, 0.04f);
            ResonateCirc(axle, new[] { 210f, 470f, 820f }, new[] { 8f, 9f, 10f }, new[] { 1f, 0.6f, 0.3f });
            var breath = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(breath, x => Filter(x, FType.BP, 520f, 0.6f));
            for (int i = 0; i < n; i++) { float s = Sin(TAU * fr * i * Dt); breath[i] *= 0.15f + 0.85f * s * s; }
            var clicks = new float[n];
            for (int k = 0; k < 4; k++)
            {
                var ck = Nz(ModalHit(0.08f, Rnd(r, 1700f, 2100f), new[] { 1f, 2.3f }, new[] { 1f, 0.4f }, new[] { 0.02f, 0.012f }, r, 0.03f));
                MixCirc(clicks, ck, N(k * rev * 0.5f + 0.05f), 1f);
            }
            var o = new float[n];
            MixCirc(o, Nz(axle), 0, 0.55f);
            MixCirc(o, Nz(breath), 0, 0.5f);
            MixCirc(o, clicks, 0, 0.35f);
            return ML(o);
        }

        /// <summary>Sis seti gelir: denizden yükselen alçak, uzun gürleme (uzak dalga gibi), üstünde hafif rüzgâr hışırtısı.</summary>
        public static Clip FogRumble()
        {
            var r = Rng(3220);
            var o = Buf(6.5f);
            var rumble = NoiseHitF(r, 6f, NoiseColor.Brown, FType.LP, t => 90f + 120f * Clamp01(t / 2.5f), 0.8f, AR(2.2f, 1.6f, 2.2f));
            var swell = Env(Osc(Wave.Sine, 6f, t => 34f + 4f * Clamp01(t / 3f)), AR(2.4f, 1.2f, 2.4f));
            var hiss = NoiseHitF(r, 6f, NoiseColor.Pink, FType.BP, t => 700f + 300f * Sin(TAU * 0.2f * t), 0.5f, AR(2.6f, 1f, 2.4f));
            o = Mix(o, Nz(rumble), 0f, 1f);
            o = Mix(o, Nz(swell), 0.2f, 0.45f);
            o = Mix(o, Nz(hiss), 0.4f, 0.12f);
            return M(Rev(o, 0.8f, 0.6f, 0.25f, 1.5f, 0.03f, 1.3f));
        }
    }
}
