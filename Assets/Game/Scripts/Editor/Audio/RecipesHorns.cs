// [M3] Sis düdüğü kurulum sesleri: otomatik düdüğün saat tıkırtısı (döngü) ve martı düdüğünün kauçuk puarlı "HONK"u.
// Kurma cırcırı mevcut "crank_ratchet", martı çığlığı mevcut "gull_caw" kullanılır.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>Düdük saati: saniyede bir "tik-tak" (iki farklı perdeli küçük pirinç vuruşu) + yayın çok hafif gerilim vızıltısı. 2 sn döngü.</summary>
        public static Clip AutoHornTick()
        {
            var r = Rng(3300);
            float L = 2f; var o = Buf(L);
            for (int k = 0; k < 2; k++)
            {
                float f = k == 0 ? 2350f : 1900f;
                var tick = Nz(ModalHit(0.09f, f, new[] { 1f, 2.76f, 5.4f }, new[] { 1f, 0.45f, 0.2f }, new[] { 0.03f, 0.015f, 0.008f }, r, 0.02f));
                var thump = Nz(ModalHit(0.07f, 420f, new[] { 1f, 1.9f }, new[] { 1f, 0.3f }, new[] { 0.02f, 0.01f }, r, 0.02f));
                o = Mix(o, tick, 0.05f + k * 1.0f, 0.8f);
                o = Mix(o, thump, 0.05f + k * 1.0f, 0.25f);
            }
            var hum = NoiseHitF(r, L, NoiseColor.Pink, FType.BP, t => 3200f, 2f, t => 1f);
            o = Mix(o, Nz(hum, 0.025f), 0f, 1f);
            HP1(o, 150f);
            return ML(o);
        }

        /// <summary>Martı düdüğü: kauçuk puar sıkılınca kısa, burnundan "HONK" (kamışlı korna, perde düşer) + puarın lastik gıcırtısı.
        /// Komik ama uzaktan duyulacak kadar gür.</summary>
        public static Clip GullHonk()
        {
            var r = Rng(3310);
            float dur = 0.55f;
            Func<float, float> pm = t => t < 0.06f ? Lerp(1.12f, 1f, t / 0.06f) : Lerp(1f, 0.9f, SmoothStep((t - 0.06f) / (dur - 0.06f)));
            var h = Horn(r, 370f, dur, 0.02f, 0.14f, 2600f, 3.2f, pm);
            var h2 = Horn(r, 555f, dur, 0.02f, 0.14f, 2200f, 2.4f, pm);
            var squeak = Env(Osc(Wave.Sine, 0.12f, t => Lerp(1500f, 1100f, t / 0.12f)), AR(0.01f, 0.04f, 0.07f));
            var rub = NoiseHitF(r, 0.15f, NoiseColor.Pink, FType.BP, t => 1300f, 3f, AR(0.005f, 0.04f, 0.1f));
            var o = Buf(dur + 0.1f);
            o = Mix(o, Nz(h), 0.02f, 1f);
            o = Mix(o, Nz(h2), 0.02f, 0.45f);
            o = Mix(o, Nz(squeak), 0f, 0.18f);
            o = Mix(o, Nz(rub), 0f, 0.12f);
            HP1(o, 180f);
            return M(Rev(o, 0.6f, 0.5f, 0.18f, 0.9f, 0.02f, 1.1f));
        }
    }
}
