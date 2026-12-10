// [v0.13] Mekanik ses tarifleri (fiziksel modelli): ahşap kapı, vana/anahtar, kuyu çıkrığı, fener dişlisi.
// Gıcırtılar artık "testere dalga + filtre" değil: YAPIŞ-KAY DARBE DİZİSİ (stick-slip; düzensiz aralıklı mikro darbeler)
// gövde rezonanslarından (tahta / dökme demir / vana gövdesi) geçirilir. Tıklar kısa sönümlü modal vuruşlardır (çınlama yok).
// Her tek seferlik sesin 3+ varyasyonu var (SoundGenerator: SV / SLV).
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        // ------------------------------------------------------------------ yapı taşları
        /// <summary>Yapış-kay darbe dizisi: rate(t) Hz, jitter (0..1 periyot sapması), amp(t). noise = sürtünme hışırtısı.</summary>
        static float[] SlipTrain(Random r, int n, Func<float, float> rate, float jitter, Func<float, float> amp, float noise = 0f)
        {
            var b = new float[n];
            double ph = r.NextDouble();
            float j = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt;
                j += Rnd(r) * 0.12f - j * 0.015f;
                float jj = Clamp(j, -1f, 1f);
                float f = Math.Max(0.5f, rate(t) * (1f + jitter * jj));
                ph += f * Dt;
                float a = amp(t);
                if (ph >= 1.0) { ph -= Math.Floor(ph); b[i] += a * (0.45f + 0.55f * (float)r.NextDouble()); }
                if (noise > 0f) b[i] += a * noise * Rnd(r);
            }
            return b;
        }

        /// <summary>Paralel bant geçiren rezonatör bankası (gövde modları).</summary>
        static float[] Resonate(float[] x, float[] f, float[] q, float[] g)
        {
            var o = new float[x.Length];
            for (int k = 0; k < f.Length; k++)
            {
                var y = Filter(Copy(x), FType.BP, f[k], q[k]);
                for (int i = 0; i < o.Length; i++) o[i] += y[i] * g[k];
            }
            return o;
        }
        static void ResonateCirc(float[] x, float[] f, float[] q, float[] g) =>
            Circ(x, d => { var y = Resonate(d, f, q, g); Array.Copy(y, d, d.Length); });

        /// <summary>Yavaş rastgele eğri (±1).</summary>
        static float[] SmoothRand(Random r, int n, float hz, bool loop = false)
        {
            var b = new float[n];
            for (int i = 0; i < n; i++) b[i] = Rnd(r);
            if (loop) Circ(b, x => { Filter(x, FType.LP, hz); Filter(x, FType.LP, hz); });
            else { Filter(b, FType.LP, hz); Filter(b, FType.LP, hz); }
            return Nz(b);
        }

        // tahta kapı kanadı / ahşap gövde modları
        static readonly float[] WoodBodyF = { 165f, 320f, 590f, 960f, 1480f };
        static readonly float[] WoodBodyQ = { 6f, 7f, 8f, 9f, 9f };
        static readonly float[] WoodBodyG = { 1f, 0.85f, 0.6f, 0.38f, 0.2f };

        /// <summary>Sertleştirilmiş çelik cırcır dili dişe çarpar: parlak kısa tık + anahtar sapı gövdesi (çınlamaz).</summary>
        static float[] PawlClick(Random r, float p, float body = 1f)
        {
            var m = ModalHit(0.05f, 3100f * p, new[] { 1f, 1.53f, 2.31f, 3.1f }, new[] { 1f, 0.7f, 0.45f, 0.3f }, new[] { 0.006f, 0.0045f, 0.003f, 0.002f }, r, 0.04f);
            var c = Click(r, 4400f * p, 0.0007f, 0.9f);
            var h = ModalHit(0.08f, 720f * p, new[] { 1f, 1.9f, 2.7f }, new[] { 1f, 0.5f, 0.3f }, new[] { 0.016f, 0.009f, 0.006f }, r, 0.05f);
            return Sum(Nz(m, 0.6f), Nz(c, 0.9f), Nz(h, 0.45f * body));
        }

        /// <summary>Dökme demir dişli dişi kavrar: boğuk orta tık + alçak gövde.</summary>
        static float[] CogTooth(Random r, float p, float weight = 1f)
        {
            var m = ModalHit(0.12f, 1350f * p, new[] { 1f, 1.62f, 2.41f, 3.3f }, new[] { 1f, 0.6f, 0.4f, 0.2f }, new[] { 0.02f, 0.013f, 0.008f, 0.005f }, r, 0.05f);
            var low = ModalHit(0.15f, 260f * p, new[] { 1f, 1.8f, 2.9f }, new[] { 1f, 0.6f, 0.35f }, new[] { 0.04f, 0.025f, 0.015f }, r, 0.05f);
            var c = NoiseHit(r, 0.03f, NoiseColor.Pink, FType.BP, 2200f * p, 0.8f, 0.0003f, 0.003f);
            return Sum(Nz(m, 0.55f), Nz(low, 0.7f * weight), Nz(c, 0.6f));
        }

        /// <summary>Vana mili salmastrada döner: kuru metal gıcırtı (yapış-kay, vana gövdesi formantları).</summary>
        static float[] StemSqueak(Random r, float dur, float rate, float rise = 1f)
        {
            int n = N(dur);
            var tr = SlipTrain(r, n, t => rate * (1f + (rise - 1f) * t / dur) * (1f + 0.08f * Sin(PI * t / dur)), 0.07f, t => 1f, 0.03f);
            var hi = Resonate(tr, new[] { 1250f, 2100f, 3200f, 4300f }, new[] { 12f, 14f, 16f, 16f }, new[] { 0.8f, 1f, 0.6f, 0.3f });
            var lo = Resonate(tr, new[] { 560f, 940f }, new[] { 8f, 9f }, new[] { 1f, 0.7f });
            var o = Sum(Nz(hi), Nz(lo, 0.45f));
            Drive(o, 1.3f);
            return Env(o, AR(0.02f, Math.Max(0.01f, dur - 0.07f), 0.05f));
        }

        static float[] Drip(Random r)
        {
            var b = Bubble(r, Rnd(r, 900f, 1600f), Rnd(r, 0.008f, 0.014f), Rnd(r, 1.4f, 1.9f));
            var c = Click(r, 3000f, 0.0006f);
            return Sum(Nz(b), Nz(c, 0.3f));
        }

        // ------------------------------------------------------------------ 1. AHŞAP KAPI
        /// <summary>[v0.13] Eski ahşap kapı açılır/kapanır: mandal kalkar, demir menteşe ciyaklaması + tahta gerilim inlemesi;
        /// gıcırtı hızı kanadın dönüş hızını izler (hızlanır, yavaşlar).</summary>
        public static Clip DoorCreak(int v)
        {
            var r = Rng(1300 + v * 17);
            float dur = Rnd(r, 0.72f, 0.9f);
            int n = N(dur);
            float pk = Rnd(r, 0.3f, 0.45f) * dur;
            float wob = Rnd(r, 2.5f, 4f);
            Func<float, float> speed = t => t < pk ? SmoothStep(t / pk) : 1f - 0.85f * SmoothStep((t - pk) / (dur - pk));
            Func<float, float> fade = AR(0.03f, dur - 0.16f, 0.13f);
            // tahta gerilim inlemesi: yavaş, düzensiz darbeler
            var groan = SlipTrain(r, n, t => 14f + 46f * speed(t) * (1f + 0.15f * Sin(TAU * wob * t)), 0.3f, t => (0.25f + 0.75f * speed(t)) * fade(t), 0.05f);
            groan = Resonate(groan, WoodBodyF, WoodBodyQ, WoodBodyG);
            // demir menteşe ciyaklaması: hızlı kısmında, kesik kesik (yapışıp kayar)
            float sq = v == 0 ? 330f : (v == 1 ? 420f : 270f);
            var gate = SmoothRand(r, n, 7f);
            var sqTrain = SlipTrain(r, n, t => sq * (0.8f + 0.35f * speed(t)), 0.05f, t => 1f, 0.02f);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt;
                sqTrain[i] *= Clamp01((gate[i] * 1.4f + speed(t) - 0.55f) * 2f) * fade(t);
            }
            var sqIron = Resonate(sqTrain, new[] { 1150f, 1900f, 2750f, 3600f }, new[] { 14f, 16f, 18f, 18f }, new[] { 1f, 0.7f, 0.45f, 0.25f });
            var sqWood = Resonate(sqTrain, new[] { 590f, 960f, 1480f }, new[] { 8f, 9f, 9f }, new[] { 0.6f, 0.5f, 0.3f });
            var hinge = Sum(Nz(sqIron), Nz(sqWood, 0.5f));
            float sqGain = v == 1 ? 0.6f : (v == 2 ? 0.35f : 0.48f);
            var o = Buf(dur + 0.1f);
            // mandal kalkar: iki kısa, boğuk demir tık
            for (int k = 0; k < 2; k++)
            {
                var latch = Sum(Nz(Click(r, Rnd(r, 2600f, 3400f), 0.0008f, 1f)), Nz(ModalHit(0.04f, Rnd(r, 1500f, 1900f), new[] { 1f, 1.7f, 2.6f }, new[] { 1f, 0.5f, 0.3f }, new[] { 0.008f, 0.005f, 0.003f }, r, 0.05f), 0.6f));
                o = Mix(o, Nz(latch), k * Rnd(r, 0.025f, 0.04f), k == 0 ? 0.3f : 0.2f);
            }
            o = Mix(o, Nz(groan), 0.04f, 1f);
            o = Mix(o, Nz(hinge), 0.04f, sqGain);
            Drive(o, 1.2f);
            LP1(o, 6500f);
            return M(Rev(o, 0.35f, 0.6f, 0.1f, 0.3f));
        }

        /// <summary>[v0.13] Kapı kapanır: ağır kanadın boğuk "tok"u (alçak, hızlı sönen gövde) + çerçeve vuruşu + mandal + kısa tahta sallantısı.</summary>
        public static Clip DoorThump(int v)
        {
            var r = Rng(1400 + v * 13);
            var o = Buf(0.9f);
            float f0 = Rnd(r, 78f, 96f);
            var slab = ModalHit(0.5f, f0, new[] { 1f, 1.58f, 2.6f, 3.9f, 5.3f }, new[] { 1f, 0.75f, 0.5f, 0.3f, 0.18f }, new[] { 0.09f, 0.06f, 0.04f, 0.025f, 0.015f }, r, 0.04f);
            var thump = Thump(0.35f, f0 * 1.15f, f0 * 0.6f, 0.05f, 0.07f, 0.001f);
            var impact = NoiseHit(r, 0.12f, NoiseColor.Pink, FType.LP, 900f, 0.7f, 0.0008f, 0.018f);
            var frame = WoodKnock(r, Rnd(r, 170f, 230f), 0.25f, 0.8f);
            o = Mix(o, Nz(slab), 0f, 1f);
            o = Mix(o, Nz(thump), 0f, 0.8f);
            o = Mix(o, Nz(impact), 0f, 0.55f);
            o = Mix(o, Nz(frame), 0.002f, 0.5f);
            // mandal dili karşılığa oturur: kısa boğuk demir "çıt" (çınlamaz)
            var latch = Sum(Nz(Click(r, Rnd(r, 2600f, 3400f), 0.0008f, 1f)), Nz(ModalHit(0.05f, Rnd(r, 1500f, 1900f), new[] { 1f, 1.7f, 2.6f }, new[] { 1f, 0.5f, 0.3f }, new[] { 0.008f, 0.005f, 0.003f }, r, 0.05f), 0.6f));
            o = Mix(o, Nz(latch), Rnd(r, 0.012f, 0.03f), 0.3f);
            // kanat çerçevede oturur: 2-4 küçük tahta tıkırtısı, giderek hafifler
            int k = 2 + r.Next(3); float t = Rnd(r, 0.05f, 0.08f); float g = 0.28f;
            for (int i = 0; i < k; i++)
            {
                o = Mix(o, Nz(WoodKnock(r, Rnd(r, 240f, 380f), 0.12f, 0.35f)), t, g);
                t += Rnd(r, 0.025f, 0.05f); g *= Rnd(r, 0.5f, 0.7f);
            }
            Filter(o, FType.LP, 5000f);
            return M(Rev(o, 0.4f, 0.6f, 0.1f, 0.35f));
        }

        // ------------------------------------------------------------------ 2. VANA / ANAHTAR
        /// <summary>[v0.13] Kısa vana gıcırtısı (mil salmastrada döner). Mancınık vb. de kullanır.</summary>
        public static Clip ValveSqueak(int v)
        {
            var r = Rng(1500 + v * 23);
            float dur = Rnd(r, 0.32f, 0.48f);
            var sq = StemSqueak(r, dur, Rnd(r, 480f, 720f), Rnd(r, 0.9f, 1.15f));
            var o = Buf(dur + 0.05f);
            o = Mix(o, Nz(sq), 0f, 1f);
            // gövde: borunun kısa boğuk tıngırtısı başta
            o = Mix(o, Nz(ModalHit(0.15f, Rnd(r, 430f, 520f), new[] { 1f, 2.7f, 5.2f }, new[] { 1f, 0.5f, 0.25f }, new[] { 0.04f, 0.025f, 0.012f }, r, 0.04f)), 0f, 0.3f);
            return M(Rev(o, 0.3f, 0.55f, 0.08f, 0.25f));
        }

        /// <summary>[v0.13] Boru tamiri sırasında (0.75 sn'de bir): ileri vuruşta vana mili gıcırdar, geri vuruşta anahtarın cırcırı tıklar.</summary>
        public static Clip ValveTurn(int v)
        {
            var r = Rng(1550 + v * 29);
            var o = Buf(0.7f);
            float sqLen = Rnd(r, 0.14f, 0.24f);
            o = Mix(o, Nz(StemSqueak(r, sqLen, Rnd(r, 520f, 760f))), 0f, v % 2 == 0 ? 0.42f : 0.3f);
            // ileri vuruşta borunun alçak inlemesi
            int gn = N(sqLen);
            var pipe = Resonate(SlipTrain(r, gn, t => 35f, 0.3f, t => 1f), new[] { 240f, 480f, 830f }, new[] { 8f, 10f, 10f }, new[] { 1f, 0.6f, 0.3f });
            Env(pipe, AR(0.02f, sqLen - 0.06f, 0.04f));
            o = Mix(o, Nz(pipe), 0f, 0.18f);
            int clicks = 3 + r.Next(3);
            float t0 = sqLen + Rnd(r, 0.05f, 0.09f), sp = Rnd(r, 0.032f, 0.05f);
            for (int k = 0; k < clicks; k++)
            {
                o = Mix(o, Nz(PawlClick(r, 1f + Rnd(r) * 0.03f)), t0, (k == 0 ? 1f : 0.85f) * Rnd(r, 0.85f, 1f));
                t0 += sp * Rnd(r, 0.85f, 1.2f);
            }
            return M(Rev(o, 0.3f, 0.55f, 0.08f, 0.25f));
        }

        static float[] SeatTunk(Random r, float f)
        {
            var m = ModalHit(0.35f, f, new[] { 1f, 1.52f, 2.44f, 3.6f, 5.1f }, new[] { 1f, 0.6f, 0.45f, 0.25f, 0.15f }, new[] { 0.07f, 0.05f, 0.035f, 0.022f, 0.014f }, r, 0.04f);
            return Sum(Nz(m), Nz(Thump(0.2f, 170f, 95f, 0.03f, 0.04f, 0.001f), 0.7f), Nz(Click(r, 2600f, 0.001f), 0.5f));
        }

        /// <summary>[v0.13] Sızıntı kapandı: son cırcır tıkları, mil gıcırtısı yükselir, vana yerine oturur ("tank"),
        /// basınçlı fışırtı perdesi düşerek söner, birkaç son damla.</summary>
        public static Clip LeakFixed(int v)
        {
            var r = Rng(1600 + v * 31);
            float dur = 1.75f;
            var o = Buf(dur);
            float shut = Rnd(r, 0.28f, 0.36f), tau = Rnd(r, 0.16f, 0.24f);
            var hiss = White(dur, r);
            var spray = Noise(NoiseColor.Pink, dur, r);
            var flutter = SmoothRand(r, hiss.Length, 22f);
            Filter(hiss, FType.BP, t => t < shut ? 4200f : 1700f + 2500f * Exp(-(t - shut) / (tau * 1.5f)), 0.7f);
            Filter(spray, FType.BP, t => t < shut ? 1300f : 700f + 600f * Exp(-(t - shut) / tau), 0.9f);
            for (int i = 0; i < hiss.Length; i++)
            {
                float t = i * Dt;
                float env = (t < shut ? 1f : Exp(-(t - shut) / tau)) * Clamp01(t / 0.01f);
                float s = 0.8f + 0.2f * flutter[i];
                if (t > shut) s *= 0.55f + 0.45f * Math.Abs(flutter[i]);
                hiss[i] *= env * s; spray[i] *= env * s;
            }
            o = Mix(o, Nz(hiss), 0f, 0.42f);
            o = Mix(o, Nz(spray), 0f, 0.3f);
            o = Mix(o, Nz(PawlClick(r, 1f)), 0f, 0.75f);
            o = Mix(o, Nz(PawlClick(r, 1.02f)), Rnd(r, 0.045f, 0.06f), 0.65f);
            o = Mix(o, Nz(StemSqueak(r, shut - 0.08f, Rnd(r, 560f, 700f), 1.25f)), 0.08f, 0.35f);
            o = Mix(o, Nz(SeatTunk(r, Rnd(r, 380f, 470f))), shut, 0.95f);
            int drips = 2 + r.Next(2);
            float dt0 = shut + Rnd(r, 0.45f, 0.6f);
            for (int k = 0; k < drips; k++) { o = Mix(o, Nz(Drip(r)), dt0, 0.22f * (1f - 0.25f * k)); dt0 += Rnd(r, 0.16f, 0.28f); }
            return M(Rev(o, 0.35f, 0.55f, 0.09f, 0.35f));
        }

        /// <summary>[v0.13] Genel "anahtarla sıkıldı" (kurulum, sandık, arıza bitişi): cırcır tıkları + kısa gıcırtı + yerine oturma.</summary>
        public static Clip WrenchTighten(int v)
        {
            var r = Rng(1650 + v * 37);
            var o = Buf(0.8f);
            int clicks = 2 + r.Next(2);
            float t = 0f, sp = Rnd(r, 0.04f, 0.055f);
            for (int k = 0; k < clicks; k++) { o = Mix(o, Nz(PawlClick(r, 1f + Rnd(r) * 0.03f)), t, 0.8f); t += sp * Rnd(r, 0.9f, 1.15f); }
            float sqAt = t + 0.03f, sqLen = Rnd(r, 0.12f, 0.18f);
            o = Mix(o, Nz(StemSqueak(r, sqLen, Rnd(r, 520f, 700f), 1.2f)), sqAt, 0.3f);
            o = Mix(o, Nz(SeatTunk(r, Rnd(r, 440f, 560f))), sqAt + sqLen - 0.02f, 0.85f);
            return M(Rev(o, 0.3f, 0.55f, 0.08f, 0.3f));
        }

        // ------------------------------------------------------------------ 3. KUYU ÇIKRIĞI (döngü)
        /// <summary>[v0.13] Kuyu çıkrığı döngüsü (2 tam tur): ahşap aks inler, halat tamburda sarılır (lif çıtırtısı + sürtünme + gerilme),
        /// ahşap mandal ritmik tıklar, yükselen kovadan kuyunun dibine damlalar (kuyu yankısı).</summary>
        public static Clip WellWinch(int v)
        {
            var r = Rng(1800 + v * 41);
            float rev = 1.15f + 0.1f * v;
            float L = 2f * rev; int n = N(L);
            float fr = 1f / rev, ph0 = (float)r.NextDouble();
            Func<float, float> load = t => { float s = Sin(PI * (fr * t + ph0)); return 0.35f + 0.65f * s * s; };

            var axle = SlipTrain(r, n, t => 22f + 16f * load(t), 0.3f, load, 0.04f);
            ResonateCirc(axle, WoodBodyF, WoodBodyQ, WoodBodyG);

            var gate = SmoothRand(r, n, 3f, true);
            var sq = SlipTrain(r, n, t => 150f + 40f * load(t), 0.12f, t => 1f, 0.02f);
            for (int i = 0; i < n; i++) sq[i] *= Clamp01(gate[i] * 2f - 0.6f) * load(i * Dt);
            ResonateCirc(sq, new[] { 420f, 760f, 1250f, 1900f }, new[] { 10f, 11f, 12f, 12f }, new[] { 1f, 0.8f, 0.5f, 0.25f });

            var crackle = new float[n];
            for (int k = 0; k < 260; k++)
            {
                float t = (float)r.NextDouble() * L;
                if (r.NextDouble() > load(t)) continue;
                var gr = Env(Filter(White(0.004f, r), FType.BP, Rnd(r, 1200f, 4200f), 0.9f), Perc(0.0002f, Rnd(r, 0.0004f, 0.0018f)));
                MixCirc(crackle, Nz(gr, Rnd(r, 0.2f, 1f)), N(t), 1f);
            }
            var rope = NoiseLoop(NoiseColor.Pink, n, r);
            Circ(rope, x => Filter(x, FType.BP, 650f, 0.8f));
            for (int i = 0; i < n; i++) rope[i] *= load(i * Dt);
            var stretch = SlipTrain(r, n, t => 55f + 20f * load(t), 0.35f, t => { float l = load(t); return l * l; }, 0f);
            ResonateCirc(stretch, new[] { 300f, 640f, 1100f }, new[] { 5f, 6f, 7f }, new[] { 1f, 0.6f, 0.3f });

            var clacks = new float[n];
            int nc = 8;
            for (int k = 0; k < nc; k++)
            {
                int at = N(k * L / nc + Rnd(r) * 0.006f);
                MixCirc(clacks, Nz(WoodKnock(r, Rnd(r, 270f, 330f), 0.15f, 0.45f)), at, (k % 2 == 0 ? 1f : 0.7f) * Rnd(r, 0.85f, 1f));
            }

            var drips = new float[n];
            int nd = 5 + r.Next(3);
            for (int k = 0; k < nd; k++) MixCirc(drips, Nz(Drip(r), Rnd(r, 0.5f, 1f)), r.Next(n), 1f);
            Circ(drips, x => { EchoInPlace(x, 0.11f, 0.4f, 0.5f, 2200f); LP1(x, 3500f); });

            var o = new float[n];
            Nz(axle); Nz(sq); Nz(crackle); Nz(rope); Nz(stretch); Nz(clacks); Nz(drips);
            for (int i = 0; i < n; i++)
                o[i] = axle[i] * 0.5f + sq[i] * 0.22f + crackle[i] * 0.3f + rope[i] * 0.22f + stretch[i] * 0.22f + clacks[i] * 0.8f + drips[i] * 0.2f;
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.35f, 0.6f, 0.08f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(SeamRotate(o));
        }

        /// <summary>[v0.14] Dairesel (kusursuz) döngüyü, ek noktası sessiz + düz bir ana denk gelecek şekilde döndürür:
        /// ek, sıradan bir örnek adımı kadar bile sıçramaz (QC edge ≈ 0). Döndürme döngüyü bozmaz (içerik zaten dairesel).</summary>
        static float[] SeamRotate(float[] o)
        {
            int n = o.Length; if (n < 64) return o;
            int w = Math.Max(8, N(0.006f));
            // kayan yerel enerji (±w)
            var e = new float[n]; double acc = 0;
            for (int i = -w; i <= w; i++) { float x = o[((i % n) + n) % n]; acc += x * x; }
            for (int k = 0; k < n; k++)
            {
                e[k] = (float)acc;
                float xo = o[((k - w) % n + n) % n], xi = o[(k + w + 1) % n];
                acc += xi * xi - xo * xo;
            }
            int best = 0; float bestS = float.MaxValue;
            for (int k = 0; k < n; k++)
            {
                float a = o[(k - 2 + n) % n], b = o[(k - 1 + n) % n], c = o[k], d = o[(k + 1) % n];
                float jump = Math.Abs(c - b), slope = Math.Abs((d - c) - (b - a));
                float s = jump * 4f + slope * 2f + (float)Math.Sqrt(Math.Max(0f, e[k]) / (2 * w + 1));
                if (s < bestS) { bestS = s; best = k; }
            }
            var r = new float[n];
            for (int i = 0; i < n; i++) r[i] = o[(best + i) % n];
            return r;
        }

        // ------------------------------------------------------------------ 4. FENER DİŞLİSİ
        /// <summary>[v0.13] "Kolu çevir" döngüsü (~1 tur): dökme demir dişler kavrar, cırcır dili tıklar, sıkışmış dişli inler + gövde gümbürtüsü.</summary>
        public static Clip CrankRatchet(int v)
        {
            var r = Rng(1900 + v * 43);
            float L = 1.5f + 0.1f * v; int n = N(L);
            float fr = LoopFreq(2f / L, L);
            float ph0 = (float)r.NextDouble();
            Func<float, float> load = t => { float s = Sin(PI * (fr * t + ph0)); return 0.4f + 0.6f * s * s; };

            var o = new float[n];
            int teeth = 12;
            for (int k = 0; k < teeth; k++)
            {
                float p = 1f + Rnd(r) * 0.03f;
                int at = N(k * L / teeth + Rnd(r) * 0.004f);
                MixCirc(o, Nz(CogTooth(r, p, k % 3 == 0 ? 1f : 0.6f)), at, (k % 3 == 0 ? 1f : 0.75f) * Rnd(r, 0.85f, 1f));
            }
            var pawls = new float[n];
            for (int k = 0; k < teeth * 2; k++)
            {
                int at = N((k + 0.5f) * L / (teeth * 2) + Rnd(r) * 0.003f);
                MixCirc(pawls, Nz(PawlClick(r, 0.9f + Rnd(r) * 0.03f, 0.3f)), at, (k % 2 == 0 ? 1f : 0.7f) * Rnd(r, 0.8f, 1f));
            }
            var groan = SlipTrain(r, n, t => 38f + 14f * load(t), 0.25f, load, 0.03f);
            ResonateCirc(groan, new[] { 210f, 455f, 820f, 1370f, 2100f }, new[] { 9f, 11f, 13f, 14f, 14f }, new[] { 1f, 0.8f, 0.55f, 0.3f, 0.15f });
            var rumble = NoiseLoop(NoiseColor.Brown, n, r);
            Circ(rumble, x => Filter(x, FType.LP, 180f));
            for (int i = 0; i < n; i++) rumble[i] *= load(i * Dt);
            Nz(o); Nz(pawls); Nz(groan); Nz(rumble);
            for (int i = 0; i < n; i++) o[i] = o[i] * 1f + pawls[i] * 0.35f + groan[i] * 0.4f + rumble[i] * 0.12f;
            Circ(o, x => { var rr = Copy(x); Reverb(x, rr, 0.4f, 0.55f, 0.1f); for (int i = 0; i < x.Length; i++) x[i] = (x[i] + rr[i]) * 0.5f; });
            return ML(o);
        }

        /// <summary>[v0.13] Dişli kurtuldu: gerilim inlemesi → ağır demir "KLONK" → serbest dönen dişlinin yavaşlayan vızıltısı/tıkırtısı → son oturma tıkı.</summary>
        public static Clip GearUnjam(int v)
        {
            var r = Rng(1950 + v * 47);
            float dur = 1.9f;
            var o = Buf(dur);
            float hit = Rnd(r, 0.1f, 0.14f);
            // gerilim
            int sn = N(hit + 0.02f);
            var strain = SlipTrain(r, sn, t => 30f + 50f * t / hit, 0.25f, t => Clamp01(t / hit), 0.02f);
            strain = Resonate(strain, new[] { 210f, 455f, 820f, 1370f }, new[] { 9f, 11f, 13f, 14f }, new[] { 1f, 0.8f, 0.55f, 0.3f });
            o = Mix(o, Nz(strain), 0f, 0.4f);
            // KLONK
            float fb = Rnd(r, 150f, 180f);
            var klonk = ModalHit(0.5f, fb, new[] { 1f, 2.1f, 3.4f, 4.9f, 6.8f }, new[] { 1f, 0.7f, 0.5f, 0.3f, 0.18f }, new[] { 0.14f, 0.1f, 0.07f, 0.05f, 0.03f }, r, 0.04f);
            var body = Thump(0.4f, 75f, 42f, 0.06f, 0.12f, 0.001f);
            var smack = NoiseHit(r, 0.1f, NoiseColor.Pink, FType.LP, 1800f, 0.7f, 0.0005f, 0.02f);
            o = Mix(o, Nz(klonk), hit, 0.9f);
            o = Mix(o, Nz(body), hit, 0.85f);
            o = Mix(o, Nz(smack), hit, 0.5f);
            // serbest dönüş: diş hızı tepe yapıp sürtünmeyle yavaşlar
            float t0 = hit + 0.05f, spinEnd = Rnd(r, 1.25f, 1.45f);
            float tt = t0;
            while (tt < spinEnd)
            {
                float u = (tt - t0) / (spinEnd - t0);
                float rate = Lerp(26f, 30f, Clamp01(u * 4f)) * Exp(-u * 1.9f) + 3f;
                float g = (1f - u) * (1f - u) * 0.55f + 0.06f;
                o = Mix(o, Nz(CogTooth(r, 1f + Rnd(r) * 0.03f, 0.4f)), tt, g);
                o = Mix(o, Nz(PawlClick(r, 0.92f + Rnd(r) * 0.03f, 0.2f)), tt + 0.5f / rate, g * 0.35f);
                tt += 1f / rate;
            }
            // hava vızıltısı
            var whir = Noise(NoiseColor.Pink, spinEnd - t0 + 0.2f, r);
            Filter(whir, FType.BP, t => 900f - 400f * Clamp01(t / (spinEnd - t0)), 1.5f);
            float span = spinEnd - t0;
            Env(whir, t => Clamp01(t / 0.03f) * (1f - SmoothStep(t / (span + 0.1f))));
            o = Mix(o, Nz(whir), t0, 0.14f);
            // son oturma
            o = Mix(o, Nz(CogTooth(r, 0.95f, 1f)), spinEnd + Rnd(r, 0.08f, 0.14f), 0.4f);
            o = Mix(o, Nz(PawlClick(r, 0.9f, 0.3f)), spinEnd + Rnd(r, 0.2f, 0.26f), 0.25f);
            return M(Rev(o, 0.45f, 0.55f, 0.12f, 0.5f));
        }
    }
}
