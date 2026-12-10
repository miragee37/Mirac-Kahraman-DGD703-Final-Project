// Ses sentez araç kutusu (yalnızca editör): osilatörler, gürültü, zarflar, filtreler, distorsiyon,
// yankı/reverb, FM, modal (çarpma/çan) sentezi, Karplus-Strong telli ses, formant (ünlü) ses,
// miksaj, normalize/limiter ve kusursuz döngü (circular) yardımcıları.
using System;
using System.Collections.Generic;

namespace Fener.EditorTools.AudioGen
{
    public enum Wave { Sine, Saw, Square, Triangle, Pulse }
    public enum NoiseColor { White, Pink, Brown }
    public enum FType { LP, HP, BP, Notch }

    /// <summary>Mono (R == null) veya stereo ses tamponu.</summary>
    public sealed class Clip
    {
        public float[] L;
        public float[] R;
        public bool Loop;
        public bool Stereo => R != null;
        public int Length => L.Length;
        public Clip(float[] mono, bool loop = false) { L = mono; Loop = loop; }
        public Clip(float[] l, float[] r, bool loop = false) { L = l; R = r; Loop = loop; }
        public IEnumerable<float[]> Channels { get { yield return L; if (R != null) yield return R; } }
    }

    public struct Mode
    {
        public float f, a, d;
        /// <param name="f">frekans Hz</param><param name="a">genlik</param><param name="d">sönüm zaman sabiti (sn)</param>
        public Mode(float f, float a, float d) { this.f = f; this.a = a; this.d = d; }
    }

    public struct Vowel
    {
        public float f1, f2, f3, f4, a1, a2, a3, a4;
        public Vowel(float f1, float f2, float f3, float f4, float a1, float a2, float a3, float a4)
        { this.f1 = f1; this.f2 = f2; this.f3 = f3; this.f4 = f4; this.a1 = a1; this.a2 = a2; this.a3 = a3; this.a4 = a4; }
        public static Vowel Lerp(Vowel x, Vowel y, float t)
        {
            t = Synth.Clamp01(t);
            return new Vowel(
                x.f1 + (y.f1 - x.f1) * t, x.f2 + (y.f2 - x.f2) * t, x.f3 + (y.f3 - x.f3) * t, x.f4 + (y.f4 - x.f4) * t,
                x.a1 + (y.a1 - x.a1) * t, x.a2 + (y.a2 - x.a2) * t, x.a3 + (y.a3 - x.a3) * t, x.a4 + (y.a4 - x.a4) * t);
        }
        public static readonly Vowel A = new Vowel(730, 1090, 2440, 3400, 1f, 0.50f, 0.25f, 0.10f);
        public static readonly Vowel O = new Vowel(570, 840, 2410, 3300, 1f, 0.45f, 0.15f, 0.06f);
        public static readonly Vowel U = new Vowel(300, 870, 2240, 3200, 1f, 0.30f, 0.08f, 0.03f);
        public static readonly Vowel E = new Vowel(530, 1840, 2480, 3500, 1f, 0.50f, 0.30f, 0.10f);
        public static readonly Vowel I = new Vowel(270, 2290, 3010, 3700, 1f, 0.25f, 0.30f, 0.10f);
    }

    public static class Synth
    {
        public const int SR = 44100;
        public const float Dt = 1f / SR;
        public const float PI = 3.14159265f;
        public const float TAU = 6.28318531f;

        // ------------------------------------------------------------------ math
        public static int N(float sec) => Math.Max(1, (int)(sec * SR + 0.5f));
        public static float[] Buf(float sec) => new float[N(sec)];
        public static float Clamp01(float x) => x < 0 ? 0 : (x > 1 ? 1 : x);
        public static float Clamp(float x, float a, float b) => x < a ? a : (x > b ? b : x);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float SmoothStep(float t) { t = Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Db(float db) => (float)Math.Pow(10, db / 20.0);
        public static float ToDb(float a) => 20f * (float)Math.Log10(Math.Max(a, 1e-9));
        public static float Midi(float note) => 440f * (float)Math.Pow(2, (note - 69) / 12.0);
        public static float Sin(float x) => (float)Math.Sin(x);
        public static float Exp(float x) => (float)Math.Exp(x);
        public static float Rnd(Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
        public static float Rnd(Random r) => (float)(r.NextDouble() * 2 - 1);

        /// <summary>Üstel frekans süpürmesi f0 -> f1, dur saniyede.</summary>
        public static Func<float, float> ExpSweep(float f0, float f1, float dur) =>
            t => f0 * (float)Math.Pow(f1 / f0, Clamp01(t / dur));
        public static Func<float, float> LinSweep(float f0, float f1, float dur) => t => Lerp(f0, f1, Clamp01(t / dur));
        public static Func<float, float> Const(float v) => t => v;
        /// <summary>Vibrato ekler (hız Hz, derinlik yarım ton).</summary>
        public static Func<float, float> Vibrato(Func<float, float> f, float rate, float semis, float delay = 0f) =>
            t => f(t) * (float)Math.Pow(2, semis * Clamp01((t - delay) * 4f) * Math.Sin(TAU * rate * t) / 12.0);

        /// <summary>Parçalı doğrusal eğri: (t0,v0,t1,v1,...)</summary>
        public static Func<float, float> Pts(params float[] tv)
        {
            return t =>
            {
                if (t <= tv[0]) return tv[1];
                for (int i = 2; i < tv.Length; i += 2)
                {
                    if (t <= tv[i])
                    {
                        float u = (t - tv[i - 2]) / Math.Max(1e-6f, tv[i] - tv[i - 2]);
                        return Lerp(tv[i - 1], tv[i + 1], u);
                    }
                }
                return tv[tv.Length - 1];
            };
        }

        // ------------------------------------------------------------------ envelopes
        /// <summary>Vurmalı zarf: doğrusal atak a, sonra üstel sönüm (zaman sabiti d).</summary>
        public static Func<float, float> Perc(float a, float d) =>
            t => t < 0 ? 0 : (t < a ? t / a : Exp(-(t - a) / d));
        /// <summary>ADSR: len = nota süresi (release len'de başlar).</summary>
        public static Func<float, float> ADSR(float a, float d, float s, float len, float r)
        {
            return t =>
            {
                if (t < 0) return 0;
                float v;
                if (t < a) v = SmoothStep(t / a);
                else if (t < a + d) v = Lerp(1, s, (t - a) / d);
                else v = s;
                if (t > len)
                {
                    float lv = len < a ? SmoothStep(len / a) : (len < a + d ? Lerp(1, s, (len - a) / d) : s);
                    float u = (t - len) / Math.Max(r, 1e-4f);
                    v = u >= 1 ? 0 : lv * (1 - u) * (1 - u);
                }
                return v;
            };
        }
        /// <summary>Yumuşak yükselme a, tutma h, yumuşak bırakma r.</summary>
        public static Func<float, float> AR(float a, float h, float r) =>
            t => t < 0 ? 0 : (t < a ? SmoothStep(t / a) : (t < a + h ? 1 : 1 - SmoothStep((t - a - h) / r)));

        public static float[] Env(float[] b, Func<float, float> env)
        {
            for (int i = 0; i < b.Length; i++) b[i] *= env(i * Dt);
            return b;
        }

        // ------------------------------------------------------------------ oscillators
        static float Blep(float t, float dt)
        {
            if (dt <= 0) return 0;
            if (t < dt) { t /= dt; return t + t - t * t - 1f; }
            if (t > 1f - dt) { t = (t - 1f) / dt; return t * t + t + t + 1f; }
            return 0f;
        }

        public static float Shape(Wave w, float ph, float dt, float pw = 0.5f)
        {
            switch (w)
            {
                case Wave.Sine: return (float)Math.Sin(TAU * ph);
                case Wave.Saw: return 2f * ph - 1f - Blep(ph, dt);
                case Wave.Triangle: { float p = (ph + 0.25f) % 1f; return 1f - 4f * Math.Abs(p - 0.5f); }
                case Wave.Square: pw = 0.5f; goto case Wave.Pulse;
                case Wave.Pulse:
                    {
                        float v = ph < pw ? 1f : -1f;
                        v += Blep(ph, dt);
                        v -= Blep((ph - pw + 1f) % 1f, dt);
                        return v;
                    }
            }
            return 0;
        }

        public static float[] Osc(Wave w, float sec, Func<float, float> f, float amp = 1f, float ph0 = 0f, float pw = 0.5f)
        {
            var b = Buf(sec);
            double ph = ph0;
            for (int i = 0; i < b.Length; i++)
            {
                float fr = f(i * Dt);
                float dt = Math.Abs(fr) * Dt;
                b[i] = amp * Shape(w, (float)ph, Math.Min(dt, 0.5f), pw);
                ph += dt;
                if (ph >= 1) ph -= Math.Floor(ph);
            }
            return b;
        }
        public static float[] Osc(Wave w, float sec, float f, float amp = 1f, float ph0 = 0f, float pw = 0.5f) =>
            Osc(w, sec, t => f, amp, ph0, pw);

        /// <summary>Hafif detune'lu çoklu osilatör (koro/akordeon "musette" etkisi).</summary>
        public static float[] Unison(Wave w, float sec, Func<float, float> f, int voices, float detuneCents, Random r, float amp = 1f, float pw = 0.5f)
        {
            var b = Buf(sec);
            for (int v = 0; v < voices; v++)
            {
                float c = voices == 1 ? 0 : Lerp(-detuneCents, detuneCents, v / (float)(voices - 1));
                float m = (float)Math.Pow(2, c / 1200.0);
                var o = Osc(w, sec, t => f(t) * m, amp / (float)Math.Sqrt(voices), (float)r.NextDouble(), pw);
                for (int i = 0; i < b.Length; i++) b[i] += o[i];
            }
            return b;
        }

        /// <summary>İki operatörlü FM: taşıyıcı fc, modülatör fc*ratio, indeks index(t).</summary>
        public static float[] FM(float sec, Func<float, float> fc, float ratio, Func<float, float> index, float amp = 1f)
        {
            var b = Buf(sec);
            double pc = 0, pm = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i * Dt;
                float f = fc(t);
                float mod = (float)Math.Sin(TAU * pm) * index(t);
                b[i] = amp * (float)Math.Sin(TAU * pc + mod);
                pc += f * Dt; pm += f * ratio * Dt;
                if (pc > 1) pc -= Math.Floor(pc);
                if (pm > 1) pm -= Math.Floor(pm);
            }
            return b;
        }

        // ------------------------------------------------------------------ noise
        public static float[] White(float sec, Random r, float amp = 1f)
        {
            var b = Buf(sec);
            for (int i = 0; i < b.Length; i++) b[i] = amp * Rnd(r);
            return b;
        }

        /// <summary>Beyaz gürültüyü yerinde pembe/kahverengiye çevirir (döngüler için Circ içinde çağırılabilir).</summary>
        public static void Colorize(float[] b, NoiseColor c)
        {
            if (c == NoiseColor.White) return;
            if (c == NoiseColor.Pink)
            {
                float b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    float w = b[i];
                    b0 = 0.99886f * b0 + w * 0.0555179f;
                    b1 = 0.99332f * b1 + w * 0.0750759f;
                    b2 = 0.96900f * b2 + w * 0.1538520f;
                    b3 = 0.86650f * b3 + w * 0.3104856f;
                    b4 = 0.55000f * b4 + w * 0.5329522f;
                    b5 = -0.7616f * b5 - w * 0.0168980f;
                    b[i] = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + w * 0.5362f) * 0.11f;
                    b6 = w * 0.115926f;
                }
            }
            else
            {
                float last = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    last = (last + 0.02f * b[i]) / 1.02f;
                    b[i] = last * 3.5f;
                }
            }
        }

        public static float[] Noise(NoiseColor c, float sec, Random r, float amp = 1f)
        {
            var b = White(sec, r, amp);
            Colorize(b, c);
            return b;
        }

        /// <summary>Kusursuz döngü gürültüsü (renk filtresi dairesel uygulanır).</summary>
        public static float[] NoiseLoop(NoiseColor c, int n, Random r, float amp = 1f)
        {
            var b = new float[n];
            for (int i = 0; i < n; i++) b[i] = amp * Rnd(r);
            Circ(b, x => Colorize(x, c));
            return b;
        }

        // ------------------------------------------------------------------ filters
        /// <summary>TPT durum-değişken filtre: modülasyona dayanıklı, rezonanslı.</summary>
        public sealed class Svf
        {
            float ic1, ic2, lastFc = -1, lastQ = -1, a1, a2, a3, k;
            public float Lp, Bp, Hp;
            public void Run(float x, float fc, float q)
            {
                if (fc != lastFc || q != lastQ)
                {
                    fc = Clamp(fc, 10f, SR * 0.45f);
                    float g = (float)Math.Tan(PI * fc / SR);
                    k = 1f / Math.Max(q, 0.05f);
                    a1 = 1f / (1f + g * (g + k)); a2 = g * a1; a3 = g * a2;
                    lastFc = fc; lastQ = q;
                }
                float v3 = x - ic2;
                float v1 = a1 * ic1 + a2 * v3;
                float v2 = ic2 + a2 * ic1 + a3 * v3;
                ic1 = 2f * v1 - ic1; ic2 = 2f * v2 - ic2;
                Lp = v2; Bp = v1 * k; Hp = x - k * v1 - v2;
            }
        }

        public static float[] Filter(float[] b, FType type, Func<float, float> fc, float q = 0.707f)
        {
            var s = new Svf();
            for (int i = 0; i < b.Length; i++)
            {
                s.Run(b[i], fc(i * Dt), q);
                switch (type)
                {
                    case FType.LP: b[i] = s.Lp; break;
                    case FType.HP: b[i] = s.Hp; break;
                    case FType.BP: b[i] = s.Bp; break;
                    default: b[i] = s.Lp + s.Hp; break;
                }
            }
            return b;
        }
        public static float[] Filter(float[] b, FType type, float fc, float q = 0.707f) => Filter(b, type, t => fc, q);
        /// <summary>İki kat (24 dB/okt) filtre.</summary>
        public static float[] Filter2(float[] b, FType type, Func<float, float> fc, float q = 0.707f) { Filter(b, type, fc, q); return Filter(b, type, fc, q); }
        public static float[] Filter2(float[] b, FType type, float fc, float q = 0.707f) => Filter2(b, type, t => fc, q);

        public static float[] LP1(float[] b, float fc)
        {
            float a = Exp(-TAU * fc / SR), z = 0;
            for (int i = 0; i < b.Length; i++) { z = b[i] * (1 - a) + z * a; b[i] = z; }
            return b;
        }
        public static float[] HP1(float[] b, float fc)
        {
            float a = Exp(-TAU * fc / SR), z = 0;
            for (int i = 0; i < b.Length; i++) { z = b[i] * (1 - a) + z * a; b[i] -= z; }
            return b;
        }

        /// <summary>RBJ biquad (EQ için: peak / raf filtreleri).</summary>
        public sealed class Biquad
        {
            float b0, b1, b2, a1, a2, z1, z2;
            public static Biquad Peak(float fc, float q, float gainDb) => Make(0, fc, q, gainDb);
            public static Biquad LowShelf(float fc, float gainDb) => Make(1, fc, 0.707f, gainDb);
            public static Biquad HighShelf(float fc, float gainDb) => Make(2, fc, 0.707f, gainDb);
            public static Biquad LowPass(float fc, float q) => Make(3, fc, q, 0);
            public static Biquad HighPass(float fc, float q) => Make(4, fc, q, 0);
            static Biquad Make(int kind, float fc, float q, float gainDb)
            {
                double A = Math.Pow(10, gainDb / 40.0), w = 2 * Math.PI * fc / SR, cs = Math.Cos(w), sn = Math.Sin(w);
                double alpha = sn / (2 * q);
                double B0, B1, B2, A0, A1, A2;
                switch (kind)
                {
                    case 0: B0 = 1 + alpha * A; B1 = -2 * cs; B2 = 1 - alpha * A; A0 = 1 + alpha / A; A1 = -2 * cs; A2 = 1 - alpha / A; break;
                    case 1:
                        {
                            double sq = 2 * Math.Sqrt(A) * alpha;
                            B0 = A * ((A + 1) - (A - 1) * cs + sq); B1 = 2 * A * ((A - 1) - (A + 1) * cs); B2 = A * ((A + 1) - (A - 1) * cs - sq);
                            A0 = (A + 1) + (A - 1) * cs + sq; A1 = -2 * ((A - 1) + (A + 1) * cs); A2 = (A + 1) + (A - 1) * cs - sq; break;
                        }
                    case 2:
                        {
                            double sq = 2 * Math.Sqrt(A) * alpha;
                            B0 = A * ((A + 1) + (A - 1) * cs + sq); B1 = -2 * A * ((A - 1) + (A + 1) * cs); B2 = A * ((A + 1) + (A - 1) * cs - sq);
                            A0 = (A + 1) - (A - 1) * cs + sq; A1 = 2 * ((A - 1) - (A + 1) * cs); A2 = (A + 1) - (A - 1) * cs - sq; break;
                        }
                    case 3: B0 = (1 - cs) / 2; B1 = 1 - cs; B2 = (1 - cs) / 2; A0 = 1 + alpha; A1 = -2 * cs; A2 = 1 - alpha; break;
                    default: B0 = (1 + cs) / 2; B1 = -(1 + cs); B2 = (1 + cs) / 2; A0 = 1 + alpha; A1 = -2 * cs; A2 = 1 - alpha; break;
                }
                return new Biquad { b0 = (float)(B0 / A0), b1 = (float)(B1 / A0), b2 = (float)(B2 / A0), a1 = (float)(A1 / A0), a2 = (float)(A2 / A0) };
            }
            public float Run(float x)
            {
                float y = b0 * x + z1;
                z1 = b1 * x - a1 * y + z2;
                z2 = b2 * x - a2 * y;
                return y;
            }
            public float[] Process(float[] b) { for (int i = 0; i < b.Length; i++) b[i] = Run(b[i]); return b; }
        }

        // ------------------------------------------------------------------ distortion
        /// <summary>tanh yumuşak doyum (amt 1 = hafif, 5 = sert).</summary>
        public static float[] Drive(float[] b, float amt)
        {
            float norm = (float)Math.Tanh(amt);
            for (int i = 0; i < b.Length; i++) b[i] = (float)Math.Tanh(b[i] * amt) / norm;
            return b;
        }
        /// <summary>Asimetrik "tüp" doyumu (sıcak harmonikler). DC üretir; sonra DC temizlenir.</summary>
        public static float[] Warm(float[] b, float amt)
        {
            for (int i = 0; i < b.Length; i++)
            {
                float x = b[i] * amt;
                b[i] = (x >= 0 ? (float)Math.Tanh(x) : (float)Math.Tanh(x * 0.8f) / 0.8f * 0.9f) / amt;
            }
            return b;
        }

        // ------------------------------------------------------------------ mixing
        public static float[] Scale(float[] b, float g) { for (int i = 0; i < b.Length; i++) b[i] *= g; return b; }
        public static float[] Copy(float[] b) => (float[])b.Clone();
        public static float[] Pad(float[] b, float sec)
        {
            var o = new float[b.Length + N(sec)];
            Array.Copy(b, o, b.Length);
            return o;
        }
        /// <summary>src'yi dst'ye 'at' saniyede ekler; gerekirse dst büyütülür (yeni dizi döner).</summary>
        public static float[] Mix(float[] dst, float[] src, float at = 0f, float gain = 1f)
        {
            int s = Math.Max(0, (int)(at * SR));
            if (s + src.Length > dst.Length)
            {
                var o = new float[s + src.Length];
                Array.Copy(dst, o, dst.Length);
                dst = o;
            }
            for (int i = 0; i < src.Length; i++) dst[s + i] += src[i] * gain;
            return dst;
        }
        /// <summary>Döngüsel ekleme: taşan kısım başa sarar (kusursuz döngü için).</summary>
        public static void MixCirc(float[] dst, float[] src, int start, float gain = 1f)
        {
            int n = dst.Length;
            start = ((start % n) + n) % n;
            for (int i = 0; i < src.Length; i++) dst[(start + i) % n] += src[i] * gain;
        }
        public static void MixCircPan(float[] l, float[] r, float[] src, int start, float gain, float pan)
        {
            float a = (pan + 1f) * 0.25f * PI;
            MixCirc(l, src, start, gain * (float)Math.Cos(a));
            MixCirc(r, src, start, gain * (float)Math.Sin(a));
        }
        public static float[] Sum(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n = Math.Max(n, p.Length);
            var o = new float[n];
            foreach (var p in parts) for (int i = 0; i < p.Length; i++) o[i] += p[i];
            return o;
        }
        public static float[] Concat(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n += p.Length;
            var o = new float[n];
            int k = 0;
            foreach (var p in parts) { Array.Copy(p, 0, o, k, p.Length); k += p.Length; }
            return o;
        }
        public static float[] Reverse(float[] b) { var o = Copy(b); Array.Reverse(o); return o; }
        /// <summary>Basit sabit-oran yeniden örnekleme (perde kaydırma), doğrusal enterpolasyon.</summary>
        public static float[] Resample(float[] b, float ratio)
        {
            int n = (int)(b.Length / ratio);
            var o = new float[Math.Max(1, n)];
            for (int i = 0; i < o.Length; i++)
            {
                float p = i * ratio; int k = (int)p; float f = p - k;
                float a = k < b.Length ? b[k] : 0, c = k + 1 < b.Length ? b[k + 1] : 0;
                o[i] = a + (c - a) * f;
            }
            return o;
        }

        // ------------------------------------------------------------------ circular (seamless loop) processing
        /// <summary>Durumlu bir işlemi tamponu iki kez art arda işleyip ikinci turu alarak dairesel uygular.
        /// Böylece filtre/reverb kuyrukları döngü başına sarar: tık yok. Zaman fonksiyonları L periyotlu olmalı.</summary>
        public static void Circ(float[] b, Action<float[]> proc)
        {
            int n = b.Length;
            var d = new float[n * 2];
            Array.Copy(b, 0, d, 0, n);
            Array.Copy(b, 0, d, n, n);
            proc(d);
            Array.Copy(d, n, b, 0, n);
        }
        public static void Circ2(float[] l, float[] r, Action<float[], float[]> proc)
        {
            int n = l.Length;
            var dl = new float[n * 2]; var dr = new float[n * 2];
            Array.Copy(l, 0, dl, 0, n); Array.Copy(l, 0, dl, n, n);
            Array.Copy(r, 0, dr, 0, n); Array.Copy(r, 0, dr, n, n);
            proc(dl, dr);
            Array.Copy(dl, n, l, 0, n);
            Array.Copy(dr, n, r, 0, n);
        }
        /// <summary>Klasik döngü çapraz geçişi: (loopLen + xfade) uzunluğunda tampondan loopLen'lik kusursuz döngü.</summary>
        public static float[] LoopCrossfade(float[] b, int loopLen, int xfade, bool equalPower)
        {
            var o = new float[loopLen];
            Array.Copy(b, o, loopLen);
            for (int i = 0; i < xfade && loopLen + i < b.Length; i++)
            {
                float u = (i + 0.5f) / xfade;
                float gin = equalPower ? (float)Math.Sin(u * PI * 0.5f) : u;
                float gout = equalPower ? (float)Math.Cos(u * PI * 0.5f) : 1 - u;
                o[i] = b[i] * gin + b[loopLen + i] * gout;
            }
            return o;
        }
        /// <summary>Periyot (sn) ve döngü uzunluğuna göre tam sayı devirli LFO frekansı.</summary>
        public static float LoopFreq(float wantedHz, float loopSec) => Math.Max(1, (float)Math.Round(wantedHz * loopSec)) / loopSec;

        // ------------------------------------------------------------------ delay / reverb
        public static float[] Echo(float[] b, float delay, float fb, float wet, float lpHz = 4000f, float tail = 0f)
        {
            var o = tail > 0 ? Pad(b, tail) : Copy(b);
            EchoInPlace(o, delay, fb, wet, lpHz);
            return o;
        }
        public static void EchoInPlace(float[] o, float delay, float fb, float wet, float lpHz = 4000f)
        {
            int d = Math.Max(1, N(delay));
            var line = new float[d];
            int idx = 0; float z = 0, a = Exp(-TAU * lpHz / SR);
            for (int i = 0; i < o.Length; i++)
            {
                float y = line[idx];
                z = y * (1 - a) + z * a;
                line[idx] = o[i] + z * fb;
                if (++idx >= d) idx = 0;
                o[i] += z * wet;
            }
        }

        /// <summary>Freeverb (Schroeder/Moorer): 8 tarak + 4 allpass, stereo.</summary>
        public sealed class Freeverb
        {
            sealed class Comb
            {
                readonly float[] buf; int idx; float store; public float fb, damp;
                public Comb(int n) { buf = new float[n]; }
                public float Run(float x) { float o = buf[idx]; store = o * (1 - damp) + store * damp; buf[idx] = x + store * fb; if (++idx >= buf.Length) idx = 0; return o; }
            }
            sealed class AP
            {
                readonly float[] buf; int idx;
                public AP(int n) { buf = new float[n]; }
                public float Run(float x) { float bo = buf[idx]; float o = -x + bo; buf[idx] = x + bo * 0.5f; if (++idx >= buf.Length) idx = 0; return o; }
            }
            static readonly int[] CT = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            static readonly int[] AT = { 556, 441, 341, 225 };
            readonly Comb[] cl = new Comb[8], cr = new Comb[8];
            readonly AP[] al = new AP[4], ar = new AP[4];
            public Freeverb(float room, float damp, float size = 1f)
            {
                for (int i = 0; i < 8; i++)
                {
                    cl[i] = new Comb(Math.Max(8, (int)(CT[i] * size))) { fb = room * 0.28f + 0.7f, damp = damp * 0.4f };
                    cr[i] = new Comb(Math.Max(8, (int)((CT[i] + 23) * size))) { fb = room * 0.28f + 0.7f, damp = damp * 0.4f };
                }
                for (int i = 0; i < 4; i++) { al[i] = new AP(Math.Max(4, (int)(AT[i] * size))); ar[i] = new AP(Math.Max(4, (int)((AT[i] + 23) * size))); }
            }
            public void Run(float inL, float inR, out float oL, out float oR)
            {
                float x = (inL + inR) * 0.015f;
                float l = 0, r = 0;
                for (int i = 0; i < 8; i++) { l += cl[i].Run(x); r += cr[i].Run(x); }
                for (int i = 0; i < 4; i++) { l = al[i].Run(l); r = ar[i].Run(r); }
                oL = l * 3f; oR = r * 3f;
            }
        }

        /// <summary>Yerinde stereo reverb. Kuyruk için tampon önceden uzatılmalı (Pad).</summary>
        public static void Reverb(float[] L, float[] R, float room, float damp, float wet, float dry = 1f, float width = 1f, float predelay = 0f, float size = 1f, float hpWet = 0f)
        {
            var fv = new Freeverb(room, damp, size);
            float w1 = wet * (width / 2 + 0.5f), w2 = wet * ((1 - width) / 2);
            int pd = N(predelay);
            var pl = new float[pd + 1]; var pr = new float[pd + 1]; int pi = 0;
            float hpA = hpWet > 0 ? Exp(-TAU * hpWet / SR) : 0, hzl = 0, hzr = 0;
            for (int i = 0; i < L.Length; i++)
            {
                float xl = L[i], xr = R[i];
                pl[pi] = xl; pr[pi] = xr;
                int ri = (pi + 1) % pl.Length;
                float dl = pl[ri], dr = pr[ri];
                pi = ri;
                fv.Run(dl, dr, out float ol, out float or);
                if (hpWet > 0) { hzl = ol * (1 - hpA) + hzl * hpA; ol -= hzl; hzr = or * (1 - hpA) + hzr * hpA; or -= hzr; }
                L[i] = xl * dry + ol * w1 + or * w2;
                R[i] = xr * dry + or * w1 + ol * w2;
            }
        }
        /// <summary>Mono reverb; tail saniye kuyruk eklenir.</summary>
        public static float[] ReverbMono(float[] b, float room, float damp, float wet, float tail, float predelay = 0f, float size = 1f)
        {
            var l = Pad(b, tail); var r = Copy(l);
            Reverb(l, r, room, damp, wet, 1f, 1f, predelay, size);
            for (int i = 0; i < l.Length; i++) l[i] = (l[i] + r[i]) * 0.5f;
            return l;
        }

        // ------------------------------------------------------------------ physical-ish models
        /// <summary>Modal sentez: sönümlü sinüs toplamı (tahta/metal/cam/çan).</summary>
        public static float[] Modal(float sec, IList<Mode> modes, float pitch = 1f)
        {
            var b = Buf(sec);
            foreach (var m in modes)
            {
                float f = m.f * pitch;
                if (f <= 0 || f > SR * 0.45f) continue;
                float w = TAU * f / SR;
                float c2 = 2f * (float)Math.Cos(w);
                float y1 = (float)Math.Sin(-w), y2 = (float)Math.Sin(-2 * w);
                float amp = m.a, dec = Exp(-Dt / Math.Max(m.d, 1e-4f));
                for (int i = 0; i < b.Length; i++)
                {
                    float y = c2 * y1 - y2;
                    y2 = y1; y1 = y;
                    b[i] += y * amp;
                    amp *= dec;
                    if (amp < 1e-6f) break;
                }
            }
            return b;
        }

        /// <summary>Karplus-Strong telli ses (kesirli gecikme allpass ile akortlu).</summary>
        public static float[] Pluck(float sec, float freq, Random r, float decay = 0.996f, float bright = 0.6f, float amp = 1f)
        {
            var o = Buf(sec);
            float P = SR / freq;
            int Nd = Math.Max(2, (int)Math.Floor(P - 0.5f - 0.1f));
            float frac = P - 0.5f - Nd;
            float C = (1 - frac) / (1 + frac);
            var line = new float[Nd];
            // uyarım: süzülmüş gürültü
            float z = 0, ca = Exp(-TAU * (300 + bright * 8000) / SR);
            for (int i = 0; i < Nd; i++) { z = Rnd(r) * (1 - ca) + z * ca; line[i] = z * 2.5f; }
            float mean = 0; for (int i = 0; i < Nd; i++) mean += line[i]; mean /= Nd;
            for (int i = 0; i < Nd; i++) line[i] -= mean;
            int idx = 0; float prev = 0, apx = 0, apy = 0;
            for (int n = 0; n < o.Length; n++)
            {
                float d = line[idx];
                float avg = 0.5f * (d + prev) * decay;
                float ap = C * avg + apx - C * apy; apx = avg; apy = ap;
                line[idx] = ap;
                prev = d;
                o[n] = d * amp;
                if (++idx >= Nd) idx = 0;
            }
            return o;
        }

        /// <summary>Formant sentezli ses (ünlü). pitch(t) Hz, vowel(t) ünlü, breath 0..1 nefes.</summary>
        public static float[] Formant(float sec, Func<float, float> pitch, Func<float, Vowel> vowel, Random r, float breath = 0.1f, float formantShift = 1f, float jitter = 0.01f, float rasp = 0f, float voiced = 1f)
        {
            var b = Buf(sec);
            var f1 = new Svf(); var f2 = new Svf(); var f3 = new Svf(); var f4 = new Svf();
            double ph = 0, ph2 = 0; float jit = 0, tilt = 0, ta = Exp(-TAU * 1200f / SR);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i * Dt;
                jit += (Rnd(r) * 0.02f - jit * 0.002f);
                float f = pitch(t) * (1 + jit * jitter * 10f);
                float dt = f * Dt;
                float src = Shape(Wave.Saw, (float)ph, dt);
                if (rasp > 0) src *= 1f - rasp * 0.5f * (1 + (float)Math.Sin(TAU * ph2));  // alt harmonik pürüz (f/2)
                ph += dt; if (ph >= 1) ph -= Math.Floor(ph);
                ph2 += dt * 0.5; if (ph2 >= 1) ph2 -= Math.Floor(ph2);
                tilt = src * (1 - ta) + tilt * ta;
                float x = tilt * 2.5f * voiced + Rnd(r) * breath;
                var v = vowel(t);
                float s = formantShift;
                f1.Run(x, v.f1 * s, v.f1 * s / 90f);
                f2.Run(x, v.f2 * s, v.f2 * s / 110f);
                f3.Run(x, v.f3 * s, v.f3 * s / 150f);
                f4.Run(x, v.f4 * s, v.f4 * s / 200f);
                b[i] = f1.Bp * v.a1 + f2.Bp * v.a2 + f3.Bp * v.a3 + f4.Bp * v.a4;
            }
            return b;
        }

        /// <summary>Taneli gürültü patlamaları: count adet kısa parçacığı rastgele zamanlara saçar.</summary>
        public static float[] Grains(float sec, int count, Random r, Func<Random, float[]> grain, Func<float, float> density = null, float gainVar = 0.5f)
        {
            var b = Buf(sec);
            for (int k = 0; k < count; k++)
            {
                float t;
                int guard = 0;
                do { t = (float)r.NextDouble() * sec; guard++; } while (density != null && r.NextDouble() > density(t) && guard < 50);
                var g = grain(r);
                float amp = 1f - gainVar * (float)r.NextDouble();
                int s = (int)(t * SR);
                for (int i = 0; i < g.Length && s + i < b.Length; i++) b[s + i] += g[i] * amp;
            }
            return b;
        }

        // ------------------------------------------------------------------ dynamics / analysis
        public static float Peak(float[] b) { float p = 0; foreach (var x in b) { float a = Math.Abs(x); if (a > p) p = a; } return p; }
        public static float Rms(float[] b) { double s = 0; foreach (var x in b) s += x * x; return (float)Math.Sqrt(s / Math.Max(1, b.Length)); }
        public static float Mean(float[] b) { double s = 0; foreach (var x in b) s += x; return (float)(s / Math.Max(1, b.Length)); }

        public static void FadeIn(float[] b, float sec) { int n = Math.Min(b.Length, N(sec)); for (int i = 0; i < n; i++) b[i] *= SmoothStep(i / (float)n); }
        public static void FadeOut(float[] b, float sec) { int n = Math.Min(b.Length, N(sec)); for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= SmoothStep(i / (float)n); }

        /// <summary>Sondaki sessizliği (eşik altı) kırpar.</summary>
        public static float[] TrimTail(float[] b, float thresholdDb = -62f, float keep = 0.02f)
        {
            float th = Db(thresholdDb) * Math.Max(Peak(b), 1e-6f);
            int last = b.Length - 1;
            while (last > 0 && Math.Abs(b[last]) < th) last--;
            int n = Math.Min(b.Length, last + N(keep));
            if (n >= b.Length) return b;
            var o = new float[Math.Max(1, n)];
            Array.Copy(b, o, o.Length);
            return o;
        }

        /// <summary>İleri bakışlı tepe sınırlayıcı; kanallar bağlı. circular=true döngüler için.</summary>
        public static void Limit(float[][] ch, float ceiling, float lookahead = 0.0025f, float release = 0.08f, bool circular = false)
        {
            int n = ch[0].Length;
            if (circular)
            {
                var dbl = new float[ch.Length][];
                for (int c = 0; c < ch.Length; c++) { dbl[c] = new float[n * 2]; Array.Copy(ch[c], 0, dbl[c], 0, n); Array.Copy(ch[c], 0, dbl[c], n, n); }
                Limit(dbl, ceiling, lookahead, release, false);
                for (int c = 0; c < ch.Length; c++) Array.Copy(dbl[c], n, ch[c], 0, n);
                return;
            }
            int W = Math.Max(1, N(lookahead));
            var g = new float[n];
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                float p = 0;
                for (int c = 0; c < ch.Length; c++) p = Math.Max(p, Math.Abs(ch[c][i]));
                g[i] = p > ceiling ? ceiling / p : 1f;
                if (p > ceiling) any = true;
            }
            if (!any) return;
            // ileri bakan kayan minimum (monoton kuyruk): h[i] = min g[i .. i+W-1]
            var h = new float[n];
            var dq = new int[n];
            int head = 0, tail = 0;
            for (int j = n - 1; j >= 0; j--)
            {
                while (tail > head && g[dq[tail - 1]] >= g[j]) tail--;
                dq[tail++] = j;
                while (dq[head] > j + W - 1) head++;
                h[j] = g[dq[head]];
            }
            // kutu ortalaması (yumuşak atak, h'nin altında kalır)
            double acc = 0; var q = new float[n];
            for (int i = 0; i < n; i++)
            {
                acc += h[i];
                if (i >= W) acc -= h[i - W];
                int cnt = Math.Min(i + 1, W);
                q[i] = (float)((acc + (W - cnt)) / W);
            }
            float rel = Exp(-1f / (release * SR)), env = 1f;
            for (int i = 0; i < n; i++)
            {
                float s = q[i];
                env = s < env ? s : s + (env - s) * rel;
                if (env > s) env = s;
                for (int c = 0; c < ch.Length; c++)
                {
                    float v = ch[c][i] * env;
                    ch[c][i] = Math.Max(-ceiling, Math.Min(ceiling, v));
                }
            }
        }
    }
}
