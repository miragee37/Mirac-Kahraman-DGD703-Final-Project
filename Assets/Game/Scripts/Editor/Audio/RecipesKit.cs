// Ses tarifleri için ortak yapı taşları: vuruş, tık, modal çarpma, çan, kabarcık, reverb kısayolları.
using System;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        static Random Rng(int seed) => new Random(seed * 7919 + 1013);

        /// <summary>Tepe değerini g'ye ölçekler (katman dengelemek için).</summary>
        static float[] Nz(float[] b, float g = 1f)
        {
            float p = Peak(b);
            if (p > 1e-9f) Scale(b, g / p);
            return b;
        }

        static Clip M(float[] b) => new Clip(b);
        static Clip ML(float[] b) => new Clip(b, true);

        static float[] NoiseHit(Random r, float dur, NoiseColor c, FType ft, float fc, float q, float attack, float decay)
        {
            var n = Noise(c, dur, r);
            Filter(n, ft, fc, q);
            return Env(n, Perc(attack, decay));
        }
        static float[] NoiseHitF(Random r, float dur, NoiseColor c, FType ft, Func<float, float> fc, float q, Func<float, float> env)
        {
            var n = Noise(c, dur, r);
            Filter(n, ft, fc, q);
            return Env(n, env);
        }

        /// <summary>Perdesi düşen sinüs "gövde" vuruşu.</summary>
        static float[] Thump(float dur, float f0, float f1, float sweep, float decay, float attack = 0.002f)
        {
            var b = Osc(Wave.Sine, dur, ExpSweep(f0, f1, sweep));
            return Env(b, Perc(attack, decay));
        }

        /// <summary>Kısa tık (bant geçiren gürültü).</summary>
        static float[] Click(Random r, float fc, float decay, float q = 1.2f)
        {
            float dur = Math.Max(0.004f, decay * 8f);
            var n = White(dur, r);
            Filter(n, FType.BP, fc, q);
            return Env(n, Perc(0.0002f, decay));
        }

        static Mode[] Modes(float baseF, float[] ratios, float[] amps, float[] decays, Random r = null, float jitter = 0f)
        {
            var m = new Mode[ratios.Length];
            for (int i = 0; i < ratios.Length; i++)
            {
                float j = r != null ? 1f + Rnd(r) * jitter : 1f;
                m[i] = new Mode(baseF * ratios[i] * j, amps[i], decays[i]);
            }
            return m;
        }
        static float[] ModalHit(float dur, float baseF, float[] ratios, float[] amps, float[] decays, Random r = null, float jitter = 0.01f) =>
            Modal(dur, Modes(baseF, ratios, amps, decays, r, jitter));

        // Malzeme ön ayarları
        static readonly float[] WoodR = { 1f, 2.32f, 3.86f, 5.4f, 7.9f };
        static readonly float[] WoodA = { 1f, 0.62f, 0.4f, 0.24f, 0.14f };
        static readonly float[] WoodD = { 0.07f, 0.04f, 0.026f, 0.017f, 0.01f };
        static readonly float[] MetalR = { 1f, 1.47f, 2.76f, 3.92f, 5.4f, 8.93f, 13.3f };
        static readonly float[] MetalA = { 1f, 0.45f, 0.6f, 0.35f, 0.4f, 0.25f, 0.15f };
        static readonly float[] MetalD = { 0.7f, 0.5f, 0.42f, 0.3f, 0.22f, 0.14f, 0.08f };
        static readonly float[] GlassR = { 1f, 1.27f, 2.32f, 3.95f, 5.7f };
        static readonly float[] GlassA = { 1f, 0.55f, 0.5f, 0.32f, 0.18f };
        static readonly float[] GlassD = { 0.28f, 0.22f, 0.15f, 0.1f, 0.06f };

        static float[] WoodKnock(Random r, float baseF, float dur = 0.3f, float decayMul = 1f)
        {
            var d = new float[WoodD.Length];
            for (int i = 0; i < d.Length; i++) d[i] = WoodD[i] * decayMul;
            var b = Nz(ModalHit(dur, baseF, WoodR, WoodA, d, r, 0.03f));
            var tr = Nz(Click(r, 2200f, 0.0015f, 0.8f), 0.5f);
            var th = Nz(Thump(dur, baseF * 0.6f, baseF * 0.4f, 0.03f, 0.03f), 0.5f);
            return Sum(b, tr, th);
        }

        /// <summary>Kilise/gemi çanı: gerçekçi çan kısmi sesleri (hum, prime, minör üçlü, beşli, nominal...).</summary>
        static float[] BellStrike(float prime, float dur, float decayScale, float bright, Random r, float warble = 0.7f)
        {
            float[] ratio = { 0.5f, 1f, 1.2f, 1.5f, 2f, 2.5f, 2.67f, 3f, 4.2f, 5.4f };
            float[] amp = { 0.45f, 1f, 0.65f, 0.3f, 0.8f, 0.3f, 0.2f, 0.25f, 0.15f, 0.08f };
            float[] dec = { 3.2f, 2.4f, 2.0f, 1.5f, 1.3f, 0.8f, 0.7f, 0.55f, 0.35f, 0.25f };
            var modes = new System.Collections.Generic.List<Mode>();
            for (int i = 0; i < ratio.Length; i++)
            {
                float a = amp[i] * (i >= 4 ? (float)Math.Pow(bright, (i - 3) / 3f) : 1f);
                modes.Add(new Mode(prime * ratio[i], a, dec[i] * decayScale));
                if (i < 5 && warble > 0) modes.Add(new Mode(prime * ratio[i] + warble * (i + 1) * 0.5f, a * 0.4f, dec[i] * decayScale));
            }
            var b = Nz(Modal(dur, modes));
            var strike = Nz(Click(r, prime * 6f, 0.002f, 0.7f), 0.25f * bright);
            return Sum(b, strike);
        }

        /// <summary>Su kabarcığı (Minnaert): yükselen perde, hızlı sönüm.</summary>
        static float[] Bubble(Random r, float f0, float tau, float rise = 1.4f)
        {
            float dur = tau * 6f;
            var b = Osc(Wave.Sine, dur, t => f0 * (1f + (rise - 1f) * Clamp01(t / (tau * 3f))));
            return Env(b, Perc(0.0015f, tau));
        }

        /// <summary>Glas/metal kırık parçası tınlaması.</summary>
        static float[] Tinkle(Random r, float lo, float hi, float decay)
        {
            float f = Rnd(r, lo, hi);
            var m = new[] { new Mode(f, 1f, decay), new Mode(f * Rnd(r, 1.3f, 1.6f), 0.5f, decay * 0.7f), new Mode(f * Rnd(r, 2.2f, 2.8f), 0.3f, decay * 0.5f) };
            return Modal(decay * 6f, m);
        }

        static float[] Rev(float[] b, float room, float damp, float wet, float tail, float predelay = 0.01f, float size = 1f) =>
            ReverbMono(b, room, damp, wet, tail, predelay, size);

        /// <summary>Mono kaynağı stereo reverb'e sokup stereo Clip döndürür.</summary>
        static Clip StereoRev(float[] l, float[] r, float room, float damp, float wet, float tail, float predelay = 0.015f, float size = 1f)
        {
            int n = Math.Max(l.Length, r.Length) + N(tail);
            var L = new float[n]; var R = new float[n];
            Array.Copy(l, L, l.Length); Array.Copy(r, R, r.Length);
            Reverb(L, R, room, damp, wet, 1f, 1f, predelay, size);
            return new Clip(L, R);
        }

        /// <summary>Stereo karıştırma tamponu (tek seferlik sesler için).</summary>
        sealed class St
        {
            public float[] L, R;
            public St(float sec) { L = Buf(sec); R = Buf(sec); }
            public void Add(float[] src, float at, float gain, float pan = 0f)
            {
                float a = (pan + 1f) * 0.25f * PI;
                L = Mix(L, src, at, gain * (float)Math.Cos(a) * 1.4142f);
                R = Mix(R, src, at, gain * (float)Math.Sin(a) * 1.4142f);
                if (L.Length != R.Length)
                {
                    int n = Math.Max(L.Length, R.Length);
                    if (L.Length < n) { var o = new float[n]; Array.Copy(L, o, L.Length); L = o; }
                    if (R.Length < n) { var o = new float[n]; Array.Copy(R, o, R.Length); R = o; }
                }
            }
            public Clip Reverb(float room, float damp, float wet, float tail, float predelay = 0.02f, float size = 1f) =>
                StereoRev(L, R, room, damp, wet, tail, predelay, size);
        }

        /// <summary>Nota adını (D#4, Bb3) MIDI numarasına çevirir.</summary>
        static int NoteNum(string s)
        {
            s = s.Trim();
            int[] semi = { 9, 11, 0, 2, 4, 5, 7 }; // A B C D E F G
            int k = semi[char.ToUpperInvariant(s[0]) - 'A'];
            int i = 1;
            while (i < s.Length && (s[i] == '#' || s[i] == 'b')) { k += s[i] == '#' ? 1 : -1; i++; }
            int oct = int.Parse(s.Substring(i));
            return 12 * (oct + 1) + k;
        }
        static float Hz(string note) => Midi(NoteNum(note));

        /// <summary>"D5:1 R:0.5 F#4+A4:2" biçimindeki diziyi (notalar[], vuruş) listesine çevirir.</summary>
        static System.Collections.Generic.List<(int[] notes, float beats)> Seq(string s)
        {
            var list = new System.Collections.Generic.List<(int[], float)>();
            foreach (var tok in s.Split(new[] { ' ', '\n', '\r', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = tok.Split(':');
                float beats = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                if (parts[0] == "R") { list.Add((new int[0], beats)); continue; }
                var ns = parts[0].Split('+');
                var arr = new int[ns.Length];
                for (int i = 0; i < ns.Length; i++) arr[i] = NoteNum(ns[i]);
                list.Add((arr, beats));
            }
            return list;
        }
    }
}
