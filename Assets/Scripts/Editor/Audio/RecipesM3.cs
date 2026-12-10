// [M3] Bodrum + kazma/balta + kaya düşmesi sesleri: kazma taşa, kaya çatlar/kırılır, uzak gürleme (kaya düşmesi),
// balta ağaca "tonk", bodrum kapağı gıcırtısı.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        /// <summary>Kazma taşa: sert demir "tink" + taş kırıntısı tıkırtısı + boğuk gövde.</summary>
        public static Clip PickHitRock(int v)
        {
            var r = Rng(3100 + v * 13);
            var o = Buf(0.7f);
            float f = Rnd(r, 1450f, 1750f);
            var ring = Nz(ModalHit(0.5f, f, new[] { 1f, 1.62f, 2.41f, 3.3f }, new[] { 1f, 0.55f, 0.35f, 0.2f }, new[] { 0.09f, 0.06f, 0.04f, 0.03f }, r, 0.02f));
            var crack = Nz(NoiseHit(r, 0.08f, NoiseColor.White, FType.HP, 2400f, 0.7f, 0.0002f, 0.012f));
            var body = Nz(Thump(0.2f, 190f, 110f, 0.02f, 0.035f));
            var chips = Grains(0.35f, 14, r, rr => Env(Filter(White(0.006f, rr), FType.BP, Rnd(rr, 2500f, 6000f), 1.5f), Perc(0.0002f, Rnd(rr, 0.001f, 0.004f))), t => Exp(-t / 0.1f), 0.8f);
            o = Mix(o, ring, 0f, 0.55f);
            o = Mix(o, crack, 0f, 0.7f);
            o = Mix(o, body, 0f, 0.6f);
            o = Mix(o, Nz(chips), 0.01f, 0.35f);
            return M(Rev(Drive(o, 1.4f), 0.35f, 0.5f, 0.08f, 0.35f));
        }

        /// <summary>Kaya çatlar/kırılır: derin "krak" + yuvarlanan parçalar + toz hışırtısı.</summary>
        public static Clip RockBreak()
        {
            var r = Rng(3120);
            var o = Buf(2.2f);
            var crack = Nz(NoiseHitF(r, 0.4f, NoiseColor.Pink, FType.BP, ExpSweep(3200f, 900f, 0.2f), 0.8f, Perc(0.0005f, 0.07f)));
            var boom = Nz(Thump(0.9f, 110f, 42f, 0.2f, 0.32f, 0.004f));
            var rumble = NoiseHitF(r, 1.6f, NoiseColor.Brown, FType.LP, ExpSweep(500f, 140f, 1.2f), 0.8f, AR(0.02f, 0.2f, 1.1f));
            var tumble = Grains(1.6f, 40, r, rr => Nz(ModalHit(0.12f, Rnd(rr, 260f, 900f), new[] { 1f, 2.1f, 3.4f }, new[] { 1f, 0.5f, 0.25f }, new[] { 0.03f, 0.02f, 0.012f }, rr, 0.05f)), t => Exp(-t / 0.55f), 0.7f);
            var dust = White(1.8f, r); Filter(dust, FType.BP, 1800f, 0.5f); Env(dust, t => Clamp01(t / 0.15f) * Exp(-t / 0.6f));
            o = Mix(o, crack, 0f, 0.9f);
            o = Mix(o, boom, 0f, 0.85f);
            o = Mix(o, Nz(rumble), 0.02f, 0.6f);
            o = Mix(o, Nz(tumble), 0.06f, 0.45f);
            o = Mix(o, Nz(dust), 0.05f, 0.14f);
            return M(Rev(Drive(o, 1.3f), 0.55f, 0.45f, 0.12f, 0.8f));
        }

        /// <summary>Kaya düşmesi: uzaktan gelen yer gürlemesi + çarpışan kaya gümlemeleri.</summary>
        public static Clip RockRumble()
        {
            var r = Rng(3130);
            var o = Buf(3.4f);
            var rumble = NoiseHitF(r, 3.2f, NoiseColor.Brown, FType.LP, t => 160f + 220f * Exp(-t / 1.2f), 0.9f, AR(0.25f, 1.4f, 1.5f));
            o = Mix(o, Nz(rumble), 0f, 1f);
            float[] at = { 0.35f, 0.7f, 0.95f, 1.3f, 1.7f, 2.2f };
            for (int i = 0; i < at.Length; i++)
            {
                var th = Nz(Thump(0.7f, Rnd(r, 85f, 120f), Rnd(r, 35f, 50f), 0.15f, Rnd(r, 0.18f, 0.3f), 0.005f));
                o = Mix(o, th, at[i], Rnd(r, 0.45f, 0.8f) * (i < 3 ? 1f : 0.7f));
                o = Mix(o, Nz(NoiseHit(r, 0.2f, NoiseColor.Pink, FType.BP, Rnd(r, 700f, 1400f), 0.7f, 0.001f, 0.05f)), at[i], 0.25f);
            }
            var tumble = Grains(2.6f, 50, r, rr => Nz(ModalHit(0.1f, Rnd(rr, 300f, 1100f), new[] { 1f, 2.3f }, new[] { 1f, 0.4f }, new[] { 0.025f, 0.015f }, rr, 0.05f)), t => Clamp01(t / 0.4f) * Exp(-t / 1.1f), 0.8f);
            o = Mix(o, Nz(tumble), 0.3f, 0.25f);
            return M(Rev(o, 0.7f, 0.5f, 0.18f, 1.2f, 0.03f, 1.2f));
        }

        /// <summary>Balta ağaca: tahta "tonk" + keskin ısırma + kısa titreşim.</summary>
        public static Clip AxeThunk(int v)
        {
            var r = Rng(3140 + v * 11);
            var o = Buf(0.8f);
            var knock = Nz(WoodKnock(r, Rnd(r, 150f, 190f), 0.4f, 1.6f));
            var bite = Nz(NoiseHit(r, 0.06f, NoiseColor.Pink, FType.BP, 2100f, 1.1f, 0.0002f, 0.01f));
            var body = Nz(Thump(0.35f, 120f, 70f, 0.03f, 0.09f));
            o = Mix(o, knock, 0f, 1f);
            o = Mix(o, bite, 0f, 0.5f);
            o = Mix(o, body, 0f, 0.55f);
            return M(Rev(Drive(o, 1.3f), 0.4f, 0.5f, 0.1f, 0.4f));
        }

        /// <summary>Bodrum kapağı: ağır tahta kapak gıcırtısı (kapı gıcırtısının daha kalın ve yavaşı) + sonda boğuk tok.</summary>
        public static Clip TrapdoorCreak()
        {
            var r = Rng(3150);
            float dur = 1.05f; int n = N(dur);
            Func<float, float> speed = t => t < 0.35f ? SmoothStep(t / 0.35f) : 1f - 0.8f * SmoothStep((t - 0.35f) / 0.6f);
            Func<float, float> fade = AR(0.04f, dur - 0.2f, 0.16f);
            var groan = SlipTrain(r, n, t => 10f + 30f * speed(t) * (1f + 0.2f * Sin(TAU * 3f * t)), 0.3f, t => (0.3f + 0.7f * speed(t)) * fade(t), 0.05f);
            groan = Resonate(groan, WoodBodyF, WoodBodyQ, WoodBodyG);
            var sq = SlipTrain(r, n, t => 240f * (0.8f + 0.4f * speed(t)), 0.05f, t => speed(t) * fade(t), 0.02f);
            var sqIron = Resonate(sq, new[] { 900f, 1500f, 2300f }, new[] { 14f, 16f, 18f }, new[] { 1f, 0.6f, 0.35f });
            var o = Buf(dur + 0.5f);
            o = Mix(o, Nz(groan), 0f, 0.8f);
            o = Mix(o, Nz(sqIron), 0f, 0.3f);
            o = Mix(o, Nz(WoodKnock(r, 110f, 0.35f, 1.4f)), dur - 0.05f, 0.7f);
            return M(Rev(o, 0.4f, 0.5f, 0.1f, 0.45f));
        }
    }
}
