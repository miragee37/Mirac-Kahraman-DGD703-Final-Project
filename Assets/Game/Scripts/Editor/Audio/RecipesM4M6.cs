// [M4–M6] Eksik sesler: jeneratör (ip/öksürük, motor döngüsü, tekleme, durma), lamba hattı "tık-vızz", fişek rampası (fünye,
// ıslık, patlama "pof"+çıtırtı, ters giden fişek), ray arabası (tekerlek döngüsü, tampon), kızak kayma döngüsü, boru eklemi
// (gevşeme gıcırtısı, kopma fışkırması, fışkırma döngüsü), ağaç devrilme (çatırtı, yere düşme), telsiz (parazit döngüsü, SOS mors,
// kadran), tutulma (alçak uğultu ambiyansı, istila işareti), amiral gemisi düdüğü, final perde telgraf vurgusu.
// Kalıp RecipesInstallsM3 ile aynı: tek seferlikler M(Rev(...)), döngüler dairesel (Circ/MixCirc) + SeamRotate.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        // ------------------------------------------------------------------ yapı taşları
        // küçük motor egzoz/blok rezonansı
        static readonly float[] K46ExhF = { 110f, 240f, 480f, 900f };
        static readonly float[] K46ExhQ = { 4f, 5f, 6f, 7f };
        static readonly float[] K46ExhG = { 1f, 0.7f, 0.4f, 0.2f };
        // dökme demir boru modları
        static readonly float[] K46PipeF = { 190f, 420f, 780f, 1260f, 2050f };
        static readonly float[] K46PipeQ = { 12f, 14f, 15f, 16f, 16f };
        static readonly float[] K46PipeG = { 1f, 0.8f, 0.55f, 0.35f, 0.2f };

        static float[] K46Decays(float s) => new[] { 0.35f * s, 0.28f * s, 0.22f * s, 0.16f * s, 0.12f * s, 0.08f * s, 0.05f * s };

        /// <summary>Tek ateşleme: egzoz "pat" (düşen sinüs + boğuk gürültü).</summary>
        static float[] K46Fire(Random r, float bright = 1f)
        {
            var th = Nz(Thump(0.09f, Rnd(r, 150f, 175f), 60f, 0.012f, 0.022f, 0.0008f));
            var nz = Nz(NoiseHit(r, 0.06f, NoiseColor.Pink, FType.LP, 900f * bright, 0.8f, 0.0005f, 0.012f), 0.55f);
            return Sum(th, nz);
        }

        /// <summary>Geri tepme patlaması: keskin "PAT" + boğuk gümleme.</summary>
        static float[] K46Backfire(Random r, float size)
        {
            var o = Buf(0.6f);
            o = Mix(o, Nz(NoiseHit(r, 0.08f, NoiseColor.White, FType.HP, 1200f, 0.7f, 0.0002f, 0.01f)), 0f, 0.8f);
            o = Mix(o, Nz(Thump(0.4f, Rnd(r, 115f, 135f), 45f, 0.03f, 0.08f * size, 0.0005f)), 0f, 1f);
            o = Mix(o, Nz(NoiseHit(r, 0.35f, NoiseColor.Brown, FType.LP, 500f, 0.7f, 0.001f, 0.06f * size)), 0f, 0.6f);
            return o;
        }

        /// <summary>Ateşleme dizisi: rate(t) Hz, amp(t). Kuru + egzoz rezonansı.</summary>
        static float[] K46FireTrain(Random r, float dur, Func<float, float> rate, Func<float, float> amp)
        {
            var o = Buf(dur + 0.15f);
            double ph = 0.95;
            int step = 16, n = N(dur);
            for (int i = 0; i < n; i += step)
            {
                float t = i * Dt;
                ph += rate(t) * step * Dt;
                if (ph < 1.0) continue;
                ph -= Math.Floor(ph);
                float a = amp(t);
                if (a > 0.01f) o = Mix(o, K46Fire(r), t, a * Rnd(r, 0.85f, 1f));
            }
            var res = Resonate(o, K46ExhF, K46ExhQ, K46ExhG);
            return Sum(Nz(o, 0.7f), Nz(res, 1f));
        }

        /// <summary>Çekme ipi: makaradan hızla sıyrılan ip (yükselen hışırtı + cırcır).</summary>
        static float[] K46RopeZip(Random r, float dur)
        {
            int n = N(dur);
            var rasp = SlipTrain(r, n, t => 90f + 260f * SmoothStep(t / dur), 0.3f, t => Clamp01(t / 0.04f) * (1f - SmoothStep((t - dur * 0.7f) / (dur * 0.3f))), 0.15f);
            rasp = Resonate(rasp, new[] { 700f, 1500f, 2900f }, new[] { 4f, 5f, 6f }, new[] { 1f, 0.7f, 0.35f });
            var swish = NoiseHitF(r, dur, NoiseColor.Pink, FType.BP, LinSweep(600f, 2400f, dur), 1.1f, AR(0.03f, dur * 0.5f, dur * 0.4f));
            return Sum(Nz(rasp, 0.8f), Nz(swish, 0.6f));
        }

        // ------------------------------------------------------------------ JENERATÖR
        /// <summary>Motor döngüsü (2 sn): ~23 Hz ateşleme + egzoz rezonansı + supap tıkırtısı + volan uğultusu + sac tıngırtısı.</summary>
        public static Clip GenEngine()
        {
            var r = Rng(6100);
            float L = 2f; int n = N(L);
            float fr = LoopFreq(23f, L); int count = (int)Math.Round(fr * L);
            var fire = new float[n];
            for (int k = 0; k < count; k++)
            {
                int at = N(k / fr + Rnd(r) * 0.0015f);
                float g = (k % 2 == 0 ? 1f : 0.82f) * Rnd(r, 0.85f, 1f);
                MixCirc(fire, K46Fire(r), at, g);
            }
            var res = Copy(fire);
            ResonateCirc(res, K46ExhF, K46ExhQ, K46ExhG);
            var ticks = new float[n];
            for (int k = 0; k < count; k++) MixCirc(ticks, Nz(Click(r, Rnd(r, 2600f, 3400f), 0.0009f, 1f)), N(k / fr + 0.011f), Rnd(r, 0.4f, 0.8f));
            var hum = new float[n];
            float f1 = LoopFreq(46f, L);
            for (int i = 0; i < n; i++) { float t = i * Dt; hum[i] = Sin(TAU * f1 * t) * 0.7f + Sin(TAU * f1 * 2f * t) * 0.3f; }
            var rattle = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(rattle, x => Filter(x, FType.BP, 1800f, 1.2f));
            for (int i = 0; i < n; i++) { float ph = (fr * i * Dt) % 1f; rattle[i] *= Exp(-ph * 9f); }
            Nz(fire); Nz(res); Nz(ticks); Nz(hum); Nz(rattle);
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = fire[i] * 0.5f + res[i] * 0.6f + ticks[i] * 0.18f + hum[i] * 0.14f + rattle[i] * 0.16f;
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.3f, 0.6f, 0.06f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(SeamRotate(o));
        }

        /// <summary>İp çekildi, motor tutmadı: ip sıyrılır → 2–3 öksürük → sessizlik + sac tıngırtısı.</summary>
        public static Clip GenPull(int v)
        {
            var r = Rng(6110 + v * 19);
            var o = Buf(1.7f);
            o = Mix(o, K46RopeZip(r, 0.32f), 0f, 0.8f);
            int coughs = 2 + (v % 2);
            float t = 0.3f;
            for (int k = 0; k < coughs; k++)
            {
                var c = Resonate(K46Fire(r), K46ExhF, K46ExhQ, K46ExhG);
                o = Mix(o, Sum(Nz(c), Nz(K46Fire(r), 0.6f)), t, 0.9f * (1f - 0.22f * k));
                t += Rnd(r, 0.09f, 0.17f);
            }
            if (v == 2) o = Mix(o, Nz(K46Backfire(r, 0.6f)), t + 0.05f, 0.45f);
            o = Mix(o, Nz(ModalHit(0.4f, Rnd(r, 520f, 640f), MetalR, MetalA, K46Decays(0.25f), r, 0.02f)), t + 0.08f, 0.18f);
            return M(Rev(o, 0.35f, 0.5f, 0.08f, 0.35f));
        }

        /// <summary>İp çekildi, motor tuttu: ip → iki öksürük → hızlanan ateşleme (sonu döngüye karışmak için söner).</summary>
        public static Clip GenStart()
        {
            var r = Rng(6120);
            var o = Buf(2.8f);
            o = Mix(o, K46RopeZip(r, 0.32f), 0f, 0.8f);
            o = Mix(o, Nz(Resonate(K46Fire(r), K46ExhF, K46ExhQ, K46ExhG)), 0.33f, 0.85f);
            o = Mix(o, Nz(Resonate(K46Fire(r), K46ExhF, K46ExhQ, K46ExhG)), 0.47f, 0.7f);
            var run = K46FireTrain(r, 2.0f, t => 8f + 15f * SmoothStep(t / 0.6f), t => (0.8f + 0.2f * Clamp01(t / 0.3f)) * (1f - SmoothStep((t - 1.1f) / 0.85f)));
            o = Mix(o, Nz(run), 0.6f, 0.85f);
            return M(Rev(o, 0.35f, 0.5f, 0.08f, 0.4f));
        }

        /// <summary>Tıkanma teklemesi: düzensiz zayıf ateşlemeler + 1–2 geri tepme "PAT".</summary>
        public static Clip GenSputter(int v)
        {
            var r = Rng(6130 + v * 23);
            var o = Buf(1.4f);
            float t = 0.02f;
            int fires = 3 + r.Next(3);
            for (int k = 0; k < fires; k++) { o = Mix(o, Nz(Resonate(K46Fire(r), K46ExhF, K46ExhQ, K46ExhG)), t, Rnd(r, 0.3f, 0.6f)); t += Rnd(r, 0.04f, 0.14f); }
            int bangs = 1 + (v == 1 ? 1 : 0);
            for (int k = 0; k < bangs; k++) { o = Mix(o, Nz(K46Backfire(r, Rnd(r, 0.8f, 1.2f))), t, 0.9f - 0.2f * k); t += Rnd(r, 0.18f, 0.3f); }
            return M(Rev(o, 0.35f, 0.5f, 0.1f, 0.4f));
        }

        /// <summary>Motor durur: yavaşlayan ateşleme → son "klonk" + sac tıngırtısı + egzoz nefesi.</summary>
        public static Clip GenStop()
        {
            var r = Rng(6140);
            var o = Buf(2.6f);
            float dur = 1.5f;
            var run = K46FireTrain(r, dur, t => 3f + 20f * Exp(-t / 0.5f), t => 1f - 0.6f * SmoothStep(t / dur));
            o = Mix(o, Nz(run), 0f, 0.9f);
            o = Mix(o, Nz(Thump(0.35f, 110f, 55f, 0.04f, 0.08f, 0.001f)), dur, 0.6f);
            o = Mix(o, Nz(ModalHit(0.6f, Rnd(r, 380f, 440f), MetalR, MetalA, K46Decays(0.4f), r, 0.02f)), dur + 0.01f, 0.3f);
            o = Mix(o, Nz(NoiseHitF(r, 0.6f, NoiseColor.Pink, FType.LP, t => 900f, 0.7f, AR(0.05f, 0.1f, 0.4f))), dur + 0.05f, 0.25f);
            return M(Rev(o, 0.35f, 0.5f, 0.08f, 0.4f));
        }

        /// <summary>Lamba kolu yandı: röle "tık" (+sekme) → şebeke vızıltısı kabarıp oturur + flaman tınısı.</summary>
        public static Clip LampLineOn(int v)
        {
            var r = Rng(6150 + v * 7);
            var o = Buf(1.5f);
            var clk = Sum(Nz(ModalHit(0.06f, Rnd(r, 2100f, 2500f), MetalR, MetalA, new[] { 0.012f, 0.01f, 0.008f, 0.006f, 0.005f, 0.004f, 0.003f }, r), 0.8f), Nz(Click(r, 4200f, 0.0008f), 0.6f));
            o = Mix(o, clk, 0f, 0.9f);
            o = Mix(o, Copy(clk), 0.018f + 0.004f * v, 0.35f);
            float dur = 1.2f;
            var buzz = Osc(Wave.Saw, dur, t => 100f * (1f + 0.01f * Sin(TAU * 5f * t)));
            Filter(buzz, FType.BP, t => 900f + 1400f * Exp(-t / 0.25f), 1.4f);
            Env(buzz, t => Clamp01(t / 0.05f) * (0.35f + 0.65f * Exp(-t / 0.3f)) * (1f - SmoothStep((t - 0.7f) / 0.5f)));
            var hum = Env(Osc(Wave.Sine, dur, 100f), t => Clamp01(t / 0.08f) * (1f - SmoothStep((t - 0.6f) / 0.6f)));
            var tink = Nz(ModalHit(0.4f, Rnd(r, 3800f, 4600f), GlassR, GlassA, new[] { 0.08f, 0.06f, 0.05f, 0.03f, 0.02f }, r), 0.5f);
            o = Mix(o, Nz(buzz), 0.01f, 0.45f);
            o = Mix(o, Nz(hum), 0.01f, 0.3f);
            o = Mix(o, tink, 0.04f, 0.25f);
            return M(Rev(o, 0.3f, 0.5f, 0.08f, 0.3f));
        }

        // ------------------------------------------------------------------ FİŞEK RAMPASI
        /// <summary>Fünye: tahta-demir "tunk" + 1 sn cızırdayan fitil + kıvılcım çıtırtısı.</summary>
        public static Clip FlareFuse()
        {
            var r = Rng(6170);
            var o = Buf(1.6f);
            o = Mix(o, Nz(WoodKnock(r, 210f, 0.3f, 1.2f)), 0f, 0.7f);
            o = Mix(o, Nz(ModalHit(0.3f, 640f, MetalR, MetalA, K46Decays(0.18f), r, 0.02f)), 0f, 0.3f);
            float d = 1.1f;
            var hiss = NoiseHitF(r, d, NoiseColor.White, FType.BP, t => 3600f + 600f * Sin(TAU * 7f * t), 0.9f,
                t => Clamp01(t / 0.06f) * (0.7f + 0.3f * Sin(TAU * 11f * t)) * (1f - SmoothStep((t - 0.85f) / 0.25f)));
            var sparks = Grains(d, 60, r, rr => Env(Filter(White(0.004f, rr), FType.HP, Rnd(rr, 2500f, 6000f)), Perc(0.0002f, Rnd(rr, 0.0005f, 0.0018f))),
                t => 1f - SmoothStep((t - 0.8f) / 0.3f), 0.8f);
            o = Mix(o, Nz(hiss), 0.06f, 0.5f);
            o = Mix(o, Nz(sparks), 0.06f, 0.4f);
            return M(Rev(o, 0.3f, 0.5f, 0.06f, 0.3f));
        }

        /// <summary>Uçan fişek: yükselen ıslık (2.4 sn) + itki hışırtısı.</summary>
        public static Clip FlareWhistle(int v)
        {
            var r = Rng(6180 + v * 11);
            float dur = 2.4f;
            float f0 = Rnd(r, 700f, 900f), f1 = Rnd(r, 2300f, 2800f), wob = Rnd(r, 9f, 14f);
            Func<float, float> pf = t => Lerp(f0, f1, (float)Math.Pow(Clamp01(t / dur), 0.7)) * (1f + 0.012f * Sin(TAU * wob * t));
            var tone = Osc(Wave.Sine, dur, pf);
            var tone2 = Osc(Wave.Sine, dur, t => pf(t) * 2.01f);
            var air = NoiseHitF(r, dur, NoiseColor.White, FType.BP, pf, 6f, t => 1f);
            var thrust = NoiseHitF(r, dur, NoiseColor.Pink, FType.BP, LinSweep(1500f, 3500f, dur), 0.7f, t => 1f);
            Nz(tone); Nz(tone2); Nz(air); Nz(thrust);
            var o = new float[tone.Length];
            for (int i = 0; i < o.Length; i++) o[i] = tone[i] * 0.55f + tone2[i] * 0.1f + air[i] * 0.3f + thrust[i] * 0.22f;
            Env(o, t => Clamp01(t / 0.08f) * (0.75f + 0.25f * Clamp01(t / 1.2f)) * (1f - SmoothStep((t - dur + 0.45f) / 0.45f)));
            return M(Rev(o, 0.5f, 0.5f, 0.12f, 0.6f));
        }

        /// <summary>Fişek patlar: boğuk "POF" + çıtırdayan kıvılcım yağmuru + açık hava yankısı.</summary>
        public static Clip FlarePop(int v)
        {
            var r = Rng(6190 + v * 13);
            var o = Buf(3.2f);
            var boom = Nz(Thump(0.8f, Rnd(r, 95f, 115f), 38f, 0.06f, 0.18f, 0.0008f));
            var blast = Nz(NoiseHit(r, 0.4f, NoiseColor.Pink, FType.LP, 1400f, 0.7f, 0.0005f, 0.05f));
            var snap = Nz(NoiseHit(r, 0.05f, NoiseColor.White, FType.HP, 2500f, 0.7f, 0.0002f, 0.006f));
            var crackle = Grains(2.2f, 140, r, rr => Env(Filter(White(0.005f, rr), FType.HP, Rnd(rr, 1500f, 5000f)), Perc(0.0002f, Rnd(rr, 0.0006f, 0.0025f))),
                t => Clamp01(t / 0.15f) * Exp(-t / 0.8f), 0.85f);
            o = Mix(o, boom, 0f, 0.9f);
            o = Mix(o, blast, 0f, 0.7f);
            o = Mix(o, snap, 0f, 0.5f);
            o = Mix(o, Nz(crackle), 0.12f, 0.45f);
            return M(Rev(Drive(o, 1.2f), 0.75f, 0.45f, 0.25f, 1.4f, 0.03f, 1.3f));
        }

        /// <summary>Ters giden fişek: yalpalayan, inen, kesik kesik cızırtılı ıslık + sonda cılız "pft".</summary>
        public static Clip FlareDud()
        {
            var r = Rng(6200);
            float dur = 1.3f;
            Func<float, float> pf = t => (1300f - 700f * SmoothStep(t / dur)) * (1f + 0.08f * Sin(TAU * 17f * t));
            var tone = Osc(Wave.Sine, dur, pf);
            Env(tone, t => (0.55f + 0.45f * Sin(TAU * 23f * t)) * Clamp01(t / 0.04f) * (1f - SmoothStep((t - 0.9f) / 0.35f)));
            var fizz = NoiseHitF(r, dur, NoiseColor.White, FType.BP, t => pf(t) * 2.5f, 1.2f, t => (0.6f + 0.4f * Sin(TAU * 31f * t)) * (1f - SmoothStep((t - 0.9f) / 0.35f)));
            var o = Buf(dur + 0.6f);
            o = Mix(o, Nz(tone), 0f, 0.5f);
            o = Mix(o, Nz(fizz), 0f, 0.35f);
            o = Mix(o, Nz(NoiseHit(r, 0.2f, NoiseColor.Pink, FType.LP, 800f, 0.7f, 0.001f, 0.04f)), dur - 0.12f, 0.55f);
            o = Mix(o, Nz(Thump(0.2f, 160f, 80f, 0.02f, 0.04f)), dur - 0.12f, 0.45f);
            return M(Rev(o, 0.4f, 0.5f, 0.1f, 0.4f));
        }

        // ------------------------------------------------------------------ RAY ARABASI / KIZAK
        /// <summary>Ray arabası tekerlek döngüsü (2 sn): çelik tekerlek uğultusu + ray eki "takır-tukur" çiftleri + kasa tıkırtısı.</summary>
        public static Clip CartRoll()
        {
            var r = Rng(6210);
            float L = 2f; int n = N(L);
            var rumble = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(rumble, x => Filter(x, FType.LP, 220f, 0.8f));
            var grind = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(grind, x => Filter(x, FType.BP, 1300f, 1.4f));
            var squeal = new float[n];
            float fs = LoopFreq(2900f, L), fm = LoopFreq(1.5f, L);
            for (int i = 0; i < n; i++) { float t = i * Dt; squeal[i] = Sin(TAU * fs * t) * (0.5f + 0.5f * Sin(TAU * fm * t)); }
            var clacks = new float[n];
            float[] at = { 0.1f, 0.32f, 1.1f, 1.32f };
            for (int k = 0; k < at.Length; k++)
            {
                var c = Sum(Nz(ModalHit(0.15f, Rnd(r, 380f, 460f), MetalR, MetalA, K46Decays(0.14f), r), 0.6f),
                            Nz(Thump(0.12f, 140f, 80f, 0.02f, 0.03f), 0.9f), Nz(WoodKnock(r, 190f, 0.2f, 0.8f), 0.5f));
                MixCirc(clacks, c, N(at[k]), k % 2 == 0 ? 1f : 0.8f);
            }
            var rattle = new float[n];
            for (int k = 0; k < 30; k++) MixCirc(rattle, Nz(WoodKnock(r, Rnd(r, 300f, 700f), 0.08f, 0.3f), Rnd(r, 0.2f, 0.6f)), r.Next(n), 1f);
            Nz(rumble); Nz(grind); Nz(squeal); Nz(clacks); Nz(rattle);
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = rumble[i] * 0.45f + grind[i] * 0.18f + squeal[i] * 0.035f + clacks[i] * 0.8f + rattle[i] * 0.2f;
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.3f, 0.6f, 0.07f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(SeamRotate(o));
        }

        /// <summary>Ray arabası tampona çarpar: ağır tahta gümlemesi + demir şangırtısı + kasadaki yük sarsıntısı.</summary>
        public static Clip CartBump(int v)
        {
            var r = Rng(6220 + v * 9);
            var o = Buf(1.4f);
            o = Mix(o, Nz(Thump(0.6f, Rnd(r, 105f, 125f), 50f, 0.05f, 0.14f, 0.001f)), 0f, 1f);
            o = Mix(o, Nz(WoodKnock(r, Rnd(r, 130f, 160f), 0.45f, 1.6f)), 0f, 0.8f);
            o = Mix(o, Nz(ModalHit(0.9f, Rnd(r, 300f, 360f), MetalR, MetalA, K46Decays(0.6f), r, 0.02f)), 0.005f, 0.35f);
            var rat = Grains(0.5f, 12, r, rr => Nz(WoodKnock(rr, Rnd(rr, 280f, 650f), 0.1f, 0.4f)), t => Exp(-t / 0.18f), 0.7f);
            o = Mix(o, Nz(rat), 0.04f, 0.4f);
            return M(Rev(Drive(o, 1.25f), 0.4f, 0.5f, 0.1f, 0.4f));
        }

        /// <summary>Kızak kayma döngüsü (2.4 sn): gresli kızak sürtünmesi + rüzgâr hışırtısı + tümsek tokları + kızak tahtası inlemesi.</summary>
        public static Clip SledSlide()
        {
            var r = Rng(6230);
            float L = 2.4f; int n = N(L);
            var swish = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(swish, x => Filter(x, FType.BP, 1100f, 0.7f));
            var hiss = NoiseLoop(NoiseColor.White, n, r);
            Circ(hiss, x => Filter(x, FType.HP, 3500f));
            var low = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(low, x => Filter(x, FType.LP, 160f));
            var mod = SmoothLoopRandom(r, L, 0.3f, 1.2f, 4);
            var bumps = new float[n];
            for (int k = 0; k < 5; k++)
                MixCirc(bumps, Sum(Nz(Thump(0.2f, Rnd(r, 90f, 130f), 55f, 0.03f, 0.05f)), Nz(WoodKnock(r, Rnd(r, 160f, 240f), 0.2f, 0.7f), 0.5f)), r.Next(n), Rnd(r, 0.4f, 1f));
            float fw = LoopFreq(0.8f, L);
            var creak = SlipTrain(r, n, t => 40f + 15f * Sin(TAU * fw * t), 0.3f, t => 1f, 0.02f);
            ResonateCirc(creak, WoodBodyF, WoodBodyQ, WoodBodyG);
            Nz(swish); Nz(hiss); Nz(low); Nz(bumps); Nz(creak);
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float m = mod(i * Dt);
                o[i] = swish[i] * (0.5f + 0.2f * m) + hiss[i] * 0.12f * (0.7f + 0.3f * m) + low[i] * 0.3f + bumps[i] * 0.5f + creak[i] * 0.12f;
            }
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.3f, 0.6f, 0.06f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(SeamRotate(o));
        }

        // ------------------------------------------------------------------ BORU EKLEMİ
        /// <summary>Gevşeyen boru eklemi: dökme demir inlemesi (yapış-kay) + ince civata gıcırtısı + sızıntı ıslığı.</summary>
        public static Clip PipeCreak(int v)
        {
            var r = Rng(6240 + v * 17);
            float dur = 1.4f; int n = N(dur);
            float baseRate = Rnd(r, 12f, 16f), sq = Rnd(r, 140f, 180f);
            Func<float, float> fade = AR(0.1f, dur - 0.45f, 0.3f);
            var groan = SlipTrain(r, n, t => baseRate + 22f * SmoothStep(t / dur), 0.35f, fade, 0.03f);
            groan = Resonate(groan, K46PipeF, K46PipeQ, K46PipeG);
            var squeal = SlipTrain(r, n, t => sq + 60f * Sin(TAU * 1.3f * t), 0.08f, t => fade(t) * Clamp01((t - 0.3f) / 0.3f), 0.01f);
            squeal = Resonate(squeal, new[] { 1100f, 2300f }, new[] { 18f, 20f }, new[] { 1f, 0.5f });
            var leak = NoiseHitF(r, dur, NoiseColor.White, FType.BP, t => 3400f, 2f, t => fade(t) * 0.5f * (0.6f + 0.4f * Sin(TAU * 6f * t)));
            var o = Buf(dur + 0.4f);
            o = Mix(o, Nz(groan), 0f, 0.8f);
            o = Mix(o, Nz(squeal), 0f, 0.25f);
            o = Mix(o, Nz(leak), 0f, 0.12f);
            o = Mix(o, Nz(ModalHit(0.3f, Rnd(r, 900f, 1100f), MetalR, MetalA, K46Decays(0.15f), r, 0.02f)), Rnd(r, 0.25f, 0.9f), 0.25f);
            return M(Rev(o, 0.4f, 0.5f, 0.1f, 0.4f));
        }

        /// <summary>Eklem koptu: demir "PANG" + basınçlı yakıt fışkırması (sönümlenen tıslama) + sıçrayan sıvı.</summary>
        public static Clip PipeBurst()
        {
            var r = Rng(6250);
            var o = Buf(2.6f);
            var bang = Nz(ModalHit(1.2f, 260f, MetalR, MetalA, K46Decays(1f), r, 0.02f));
            var pop = Nz(NoiseHit(r, 0.08f, NoiseColor.White, FType.HP, 1500f, 0.7f, 0.0002f, 0.012f));
            var thud = Nz(Thump(0.4f, 140f, 60f, 0.04f, 0.08f, 0.0006f));
            var gush = NoiseHitF(r, 2.4f, NoiseColor.White, FType.BP, t => 2600f + 1800f * Exp(-t / 0.3f), 0.6f,
                t => Clamp01(t / 0.01f) * (0.45f + 0.55f * Exp(-t / 0.35f)) * (1f - SmoothStep((t - 1.6f) / 0.8f)));
            var slosh = Grains(2.2f, 90, r, rr => Nz(Bubble(rr, Rnd(rr, 400f, 1400f), Rnd(rr, 0.006f, 0.015f), 1.6f)),
                t => Clamp01((t - 0.05f) / 0.2f) * (1f - SmoothStep((t - 1.5f) / 0.7f)), 0.8f);
            o = Mix(o, bang, 0f, 0.55f);
            o = Mix(o, pop, 0f, 0.7f);
            o = Mix(o, thud, 0f, 0.6f);
            o = Mix(o, Nz(gush), 0.01f, 0.6f);
            o = Mix(o, Nz(slosh), 0.1f, 0.25f);
            return M(Rev(Drive(o, 1.2f), 0.45f, 0.5f, 0.1f, 0.5f));
        }

        /// <summary>Kopuk eklemden fışkırma döngüsü (3 sn): basınçlı tıslama + zemine şıpırtı.</summary>
        public static Clip PipeSpray()
        {
            var r = Rng(6260);
            float L = 3f; int n = N(L);
            var jet = NoiseLoop(NoiseColor.White, n, r);
            Circ(jet, x => { Filter(x, FType.BP, 2800f, 0.6f); Filter(x, FType.LP, 7000f); });
            var mod = SmoothLoopRandom(r, L, 0.2f, 0.8f, 5);
            var splat = new float[n];
            for (int k = 0; k < 160; k++) MixCirc(splat, Nz(Bubble(r, Rnd(r, 500f, 1800f), Rnd(r, 0.004f, 0.012f), 1.5f), Rnd(r, 0.2f, 1f)), r.Next(n), 1f);
            var patter = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(patter, x => Filter(x, FType.BP, 900f, 0.8f));
            Nz(jet); Nz(splat); Nz(patter);
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = jet[i] * (0.5f + 0.15f * mod(i * Dt)) + splat[i] * 0.25f + patter[i] * 0.2f;
            return ML(SeamRotate(o));
        }

        // ------------------------------------------------------------------ AĞAÇ
        /// <summary>Ağaç devriliyor (≈1.9 sn): lif inlemesi → hızlanan çatırtılar → büyük kırılma → dal/yaprak hışırtısı.</summary>
        public static Clip TreeCrack()
        {
            var r = Rng(6270);
            float dur = 2.0f; int n = N(dur);
            var groan = SlipTrain(r, n, t => 9f + 40f * SmoothStep(t / 1.3f), 0.4f, t => Clamp01(t / 0.15f) * (1f - SmoothStep((t - 1.2f) / 0.5f)), 0.05f);
            groan = Resonate(groan, new[] { 110f, 230f, 420f, 700f, 1100f }, new[] { 5f, 6f, 7f, 8f, 8f }, new[] { 1f, 0.9f, 0.6f, 0.35f, 0.2f });
            var o = Buf(dur + 0.6f);
            o = Mix(o, Nz(groan), 0f, 0.7f);
            float t0 = 0.35f, gap = 0.22f;
            while (t0 < 1.25f)
            {
                var crack = Sum(Nz(NoiseHit(r, 0.05f, NoiseColor.White, FType.BP, Rnd(r, 1500f, 3500f), 0.9f, 0.0002f, Rnd(r, 0.004f, 0.012f))),
                                Nz(WoodKnock(r, Rnd(r, 180f, 320f), 0.15f, 0.5f), 0.6f));
                o = Mix(o, crack, t0, Lerp(0.3f, 0.8f, t0 / 1.25f));
                t0 += gap * Rnd(r, 0.6f, 1.2f);
                gap = Math.Max(0.03f, gap * 0.8f);
            }
            var big = Sum(Nz(NoiseHitF(r, 0.35f, NoiseColor.Pink, FType.BP, ExpSweep(3000f, 700f, 0.2f), 0.8f, Perc(0.0004f, 0.06f))),
                          Nz(Thump(0.4f, 150f, 70f, 0.04f, 0.1f), 0.8f), Nz(WoodKnock(r, 140f, 0.4f, 1.5f), 0.7f));
            o = Mix(o, big, 1.05f, 1f);
            var leaves = NoiseHitF(r, 1.0f, NoiseColor.Pink, FType.BP, LinSweep(1500f, 3500f, 1.0f), 0.6f, t => SmoothStep(t / 0.8f) * (1f - SmoothStep((t - 0.8f) / 0.2f)));
            var twigs = Grains(1f, 60, r, rr => Env(Filter(White(0.006f, rr), FType.BP, Rnd(rr, 2000f, 6000f), 1.2f), Perc(0.0003f, Rnd(rr, 0.001f, 0.004f))), t => SmoothStep(t / 0.9f), 0.8f);
            o = Mix(o, Nz(leaves), 0.95f, 0.45f);
            o = Mix(o, Nz(twigs), 0.95f, 0.35f);
            return M(Rev(o, 0.6f, 0.5f, 0.14f, 0.8f));
        }

        /// <summary>Gövde yere çarpar: derin gümbürtü + tok tahta + kırılan dallar + yaprak savrulması + küçük sekme.</summary>
        public static Clip TreeFall()
        {
            var r = Rng(6280);
            var o = Buf(3f);
            var boom = Nz(Thump(1.4f, 75f, 30f, 0.12f, 0.35f, 0.003f));
            var body = Nz(NoiseHit(r, 0.6f, NoiseColor.Brown, FType.LP, 400f, 0.7f, 0.002f, 0.12f));
            var knock = Nz(WoodKnock(r, 95f, 0.6f, 2.2f));
            var crunch = Grains(0.8f, 50, r, rr => Sum(Nz(WoodKnock(rr, Rnd(rr, 250f, 700f), 0.1f, 0.4f)),
                                                        Nz(Env(Filter(White(0.01f, rr), FType.BP, Rnd(rr, 1500f, 4000f), 1f), Perc(0.0003f, 0.003f)), 0.6f)), t => Exp(-t / 0.25f), 0.8f);
            var leaves = NoiseHitF(r, 1.6f, NoiseColor.Pink, FType.BP, t => 2500f, 0.5f, t => Clamp01(t / 0.02f) * Exp(-t / 0.45f));
            var bounce = Nz(Thump(0.6f, 70f, 35f, 0.08f, 0.15f, 0.003f));
            o = Mix(o, boom, 0f, 1f);
            o = Mix(o, body, 0f, 0.6f);
            o = Mix(o, knock, 0f, 0.6f);
            o = Mix(o, Nz(crunch), 0.01f, 0.45f);
            o = Mix(o, Nz(leaves), 0f, 0.4f);
            o = Mix(o, bounce, 0.32f, 0.45f);
            return M(Rev(Drive(o, 1.2f), 0.7f, 0.5f, 0.18f, 1.2f, 0.02f, 1.2f));
        }

        // ------------------------------------------------------------------ TELSİZ
        /// <summary>Telsiz paraziti döngüsü (3 sn): bantlı hışırtı + dalgalanma + kayan heterodin ıslığı + çıtırtı + şebeke uğultusu.</summary>
        public static Clip RadioStatic()
        {
            var r = Rng(6290);
            float L = 3f; int n = N(L);
            var st = NoiseLoop(NoiseColor.White, n, r);
            Circ(st, x => { Filter(x, FType.HP, 400f); Filter(x, FType.LP, 3800f); });
            var flutter = NoiseLoop(NoiseColor.White, n, r);
            Circ(flutter, x => { Filter(x, FType.LP, 18f); Filter(x, FType.LP, 18f); });
            Nz(flutter);
            var slow = SmoothLoopRandom(r, L, 0.5f, 1.5f, 4);
            float fc = LoopFreq(1200f, L), fm = LoopFreq(0.34f, L), dev = 300f;
            var whistle = new float[n];
            for (int i = 0; i < n; i++) { float t = i * Dt; whistle[i] = Sin(TAU * fc * t - dev / fm * (float)Math.Cos(TAU * fm * t)); }
            var crack = new float[n];
            for (int k = 0; k < 120; k++)
                MixCirc(crack, Nz(Env(Filter(White(0.005f, r), FType.HP, Rnd(r, 1000f, 4000f)), Perc(0.0002f, Rnd(r, 0.0005f, 0.003f))), Rnd(r, 0.1f, 1f)), r.Next(n), 1f);
            float fh = LoopFreq(100f, L);
            Nz(st); Nz(crack);
            var o = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt, s = slow(t);
                o[i] = st[i] * (0.5f + 0.3f * flutter[i]) * (0.8f + 0.2f * s) + whistle[i] * 0.05f * (0.5f + 0.5f * s) + crack[i] * 0.35f + Sin(TAU * fh * t) * 0.04f;
            }
            return ML(SeamRotate(o));
        }

        /// <summary>SOS mors (... --- ...): telsiz hoparlöründen 680 Hz bipler + hafif parazit yatağı + sönüm dalgalanması.</summary>
        public static Clip RadioSos()
        {
            var r = Rng(6300);
            float dot = 0.075f;
            var o = Buf(2.7f);
            string code = "... --- ...";
            float t = 0.05f;
            foreach (char ch in code)
            {
                if (ch == ' ') { t += 2f * dot; continue; }
                float len = ch == '.' ? dot : 3f * dot;
                var tone = Sum(Nz(Osc(Wave.Sine, len + 0.03f, 680f)), Nz(Osc(Wave.Sine, len + 0.03f, 1360f), 0.18f));
                Env(tone, AR(0.004f, len - 0.004f, 0.012f));
                o = Mix(o, tone, t, 0.55f);
                t += len + dot;
            }
            Env(o, x => 0.85f + 0.15f * Sin(TAU * 1.7f * x));
            var bed = NoiseHitF(r, 2.6f, NoiseColor.White, FType.BP, x => 2000f, 0.6f, AR(0.05f, 2.2f, 0.3f));
            o = Mix(o, Nz(bed), 0f, 0.08f);
            HP1(o, 300f); LP1(o, 3200f);
            return M(Rev(o, 0.2f, 0.5f, 0.05f, 0.15f));
        }

        /// <summary>Telsiz kadranı: istasyon arayan heterodin ıslığı + parazit + kademe tıkları.</summary>
        public static Clip RadioDial(int v)
        {
            var r = Rng(6310 + v * 7);
            float dur = 1.0f;
            float a = Rnd(r, 300f, 600f), b = Rnd(r, 1800f, 2800f), c = Rnd(r, 700f, 1200f);
            Func<float, float> pf = t => t < 0.5f ? Lerp(a, b, SmoothStep(t / 0.5f)) : Lerp(b, c, SmoothStep((t - 0.5f) / 0.5f));
            var whistle = Osc(Wave.Sine, dur, pf);
            Env(whistle, AR(0.05f, dur - 0.25f, 0.2f));
            var stat = NoiseHitF(r, dur, NoiseColor.White, FType.BP, t => 2200f, 0.7f, t => (0.6f + 0.4f * Sin(TAU * 9f * t)) * AR(0.03f, dur - 0.2f, 0.17f)(t));
            var o = Buf(dur + 0.3f);
            o = Mix(o, Nz(whistle), 0f, 0.35f);
            o = Mix(o, Nz(stat), 0f, 0.3f);
            for (int k = 0; k < 7; k++) o = Mix(o, Nz(Click(r, Rnd(r, 3000f, 4200f), 0.0007f)), 0.05f + k * 0.12f + Rnd(r) * 0.02f, 0.35f);
            return M(Rev(o, 0.2f, 0.5f, 0.05f, 0.15f));
        }

        // ------------------------------------------------------------------ TUTULMA
        /// <summary>Tutulma ambiyansı (24 sn, 2B stereo): yavaş vuruşan alçak drone (F1 + çeyrek ton kayık eşi + beşli + uyumsuz tını),
        /// derin rüzgâr gürlemesi, çok hafif tiz ürpertici parıltı.</summary>
        public static Clip AmbEclipseDrone()
        {
            var r = Rng(6320);
            float L = 24f; int n = N(L);
            var outL = new float[n]; var outR = new float[n];
            float[] fq = { 43.65f, 43.9f, 65.4f, 87.3f, 92.5f };
            float[] amp = { 1f, 0.8f, 0.5f, 0.22f, 0.1f };
            float[] pan = { -0.3f, 0.3f, 0f, -0.5f, 0.5f };
            for (int k = 0; k < fq.Length; k++)
            {
                float f = LoopFreq(fq[k], L), ph = Rnd(r, 0f, TAU);
                var sw = SmoothLoopRandom(r, L, 6f, 14f, 3);
                float a = (pan[k] + 1f) * 0.25f * PI, gl = (float)Math.Cos(a), gr = (float)Math.Sin(a);
                for (int i = 0; i < n; i++)
                {
                    float t = i * Dt;
                    float s = Sin(TAU * f * t + ph) * amp[k] * (0.75f + 0.25f * sw(t));
                    outL[i] += s * gl; outR[i] += s * gr;
                }
            }
            var swell = SmoothLoopRandom(r, L, 5f, 12f, 3);
            for (int c = 0; c < 2; c++)
            {
                var dst = c == 0 ? outL : outR;
                var rum = NoiseLoop(NoiseColor.Brown, n, r);
                Circ(rum, x => { Filter(x, FType.LP, 120f); Filter(x, FType.HP, 25f); });
                Nz(rum, 0.5f);
                for (int i = 0; i < n; i++) dst[i] += rum[i] * (0.5f + 0.5f * swell(i * Dt));
            }
            float s1 = LoopFreq(1318f, L), s2 = LoopFreq(1325f, L);
            var shim = SmoothLoopRandom(r, L, 7f, 16f, 3);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt, g = 0.012f * Clamp01(0.5f + 0.5f * shim(t));
                outL[i] += Sin(TAU * s1 * t) * g; outR[i] += Sin(TAU * s2 * t) * g;
            }
            float pk = Math.Max(Peak(outL), Peak(outR));
            if (pk > 1e-6f) { Scale(outL, 1f / pk); Scale(outR, 1f / pk); }
            CircReverb(outL, outR, 0.8f, 0.5f, 0.25f);
            return new Clip(outL, outR, true);
        }

        /// <summary>Hortlak istilası yoğunlaşıyor (2B işaret, ~3.6 sn): kabaran alçak küme + nefesli fısıltı + iki kalp atışı vuruşu.</summary>
        public static Clip EclipseSurge()
        {
            var r = Rng(6330);
            float dur = 3.6f;
            var o = Buf(dur + 0.5f);
            float[] fr = { 55f, 58.3f, 82.4f, 116.5f };
            float[] g = { 1f, 0.7f, 0.5f, 0.3f };
            for (int k = 0; k < fr.Length; k++)
            {
                float f = fr[k];
                var s = Osc(Wave.Saw, dur, t => f * (1f + 0.004f * Sin(TAU * 0.7f * t)));
                Filter(s, FType.LP, t => 150f + 700f * SmoothStep(t / dur), 0.9f);
                Env(s, t => SmoothStep(t / (dur * 0.8f)) * (1f - SmoothStep((t - dur * 0.82f) / (dur * 0.18f))));
                o = Mix(o, Nz(s), 0f, 0.35f * g[k]);
            }
            var wh = Formant(dur, t => 160f, t => Vowel.Lerp(Vowel.O, Vowel.I, Clamp01(t / dur)), r, 1f, 1f, 0.01f, 0f, 0.05f);
            Env(wh, t => SmoothStep(t / 2.5f) * (1f - SmoothStep((t - 3f) / 0.6f)));
            o = Mix(o, Nz(wh), 0f, 0.25f);
            o = Mix(o, Nz(Thump(0.6f, 60f, 35f, 0.05f, 0.2f)), dur * 0.78f, 0.6f);
            o = Mix(o, Nz(Thump(0.6f, 58f, 34f, 0.05f, 0.2f)), dur * 0.78f + 0.28f, 0.45f);
            HP1(o, 30f);
            return M(Rev(o, 0.85f, 0.5f, 0.3f, 1.5f, 0.03f, 1.3f));
        }

        // ------------------------------------------------------------------ BÜYÜK FİNAL
        /// <summary>Amiral gemisi düdüğü: posta gemisinden (98/147 Hz beşli, 3 sn) derin ve uzun — A1+E2+A2+C#3 akoru,
        /// buhar nefesi, uzun (4.6 sn) + kısa (1.5 sn) iki çekiş, büyük yankı.</summary>
        public static Clip FlagshipHorn()
        {
            var r = Rng(6340);
            float d1 = 4.6f, d2 = 1.5f, gap = 0.55f;
            Func<float, float[]> blast = dur =>
            {
                var sub = Env(Osc(Wave.Sine, dur, 55f), ADSR(0.5f, 0.2f, 0.9f, dur - 0.8f, 0.8f));
                return Sum(Nz(Horn(r, 55f, dur, 0.35f, 0.8f, 600f, 2.4f)), Nz(Horn(r, 82.4f, dur, 0.4f, 0.8f, 700f, 2f), 0.7f),
                           Nz(Horn(r, 110f, dur, 0.45f, 0.8f, 800f, 1.8f), 0.45f), Nz(Horn(r, 138.6f, dur, 0.5f, 0.8f, 900f, 1.5f), 0.2f), Nz(sub, 0.25f));
            };
            var o = Buf(d1 + gap + d2 + 0.5f);
            o = Mix(o, Nz(blast(d1)), 0f, 1f);
            o = Mix(o, Nz(NoiseHitF(r, 0.8f, NoiseColor.Pink, FType.BP, t => 900f, 0.6f, AR(0.05f, 0.25f, 0.4f))), 0f, 0.15f);
            o = Mix(o, Nz(blast(d2)), d1 + gap, 0.9f);
            o = Mix(o, Nz(NoiseHitF(r, 0.6f, NoiseColor.Pink, FType.BP, t => 900f, 0.6f, AR(0.04f, 0.2f, 0.3f))), d1 + gap, 0.12f);
            HP1(o, 35f);
            o = Echo(o, 0.7f, 0.3f, 0.3f, 1000f, 2.2f);
            return M(Rev(o, 0.9f, 0.5f, 0.35f, 3f, 0.06f, 1.4f));
        }

        /// <summary>Final perdesi telgraf vurgusu (2B): sıkışık, iki tonlu acil mors tıkırtısı + alçak davul vuruşu + kısa pirinç vurgu.</summary>
        public static Clip FinaleAct()
        {
            var r = Rng(6350);
            var o = Buf(2.2f);
            float t = 0.02f;
            for (int k = 0; k < 12; k++)
            {
                float len = k % 3 == 2 ? 0.11f : 0.04f, f = k % 4 < 2 ? 820f : 615f;
                var tone = Env(Osc(Wave.Sine, len + 0.03f, f), AR(0.003f, len - 0.003f, 0.015f));
                o = Mix(o, Nz(tone), t, 0.42f);
                o = Mix(o, Nz(Click(r, 2300f, 0.0016f)), t, 0.45f);
                o = Mix(o, Nz(Click(r, 1500f, 0.0012f)), t + len, 0.25f);
                t += len + 0.035f;
            }
            o = Mix(o, Nz(Thump(1.0f, 90f, 48f, 0.05f, 0.35f, 0.002f)), 0f, 0.7f);
            o = Mix(o, Nz(Horn(r, 73.4f, 0.9f, 0.03f, 0.5f, 1400f, 2f)), 0f, 0.3f);
            o = Mix(o, Nz(Thump(0.8f, 80f, 45f, 0.05f, 0.25f, 0.002f)), t + 0.05f, 0.5f);
            return M(Rev(o, 0.5f, 0.5f, 0.15f, 0.6f));
        }
    }
}
