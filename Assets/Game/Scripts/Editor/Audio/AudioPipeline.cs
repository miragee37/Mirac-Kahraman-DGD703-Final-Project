// Unity'den bağımsız son işlem + kalite kontrol + WAV yazıcı (SoundGenerator tarafından kullanılır;
// bağımsız derlenip test edilebilsin diye yalnızca System kullanır).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Fener.EditorTools.AudioGen
{
    public sealed class AudioReport
    {
        public string file; public float sec; public int ch; public float peakDb, rmsDb, dc, edge; public bool loop;
        public List<string> issues = new List<string>();
    }

    public static class AudioPipeline
    {
        public const float CeilingDb = -1.5f;
        public const float MaxOneShotRmsDb = -14f;

        /// <summary>Tek seferlik: DC temizle, kuyruk kırp, kenar yumuşat, tepe normalize + limiter.
        /// Döngü: dairesel DC temizle, hedef RMS'e getir, dairesel limiter (tık güvenli).</summary>
        public static Clip Process(Clip c, float drive, float targetRmsDb)
        {
            float ceil = Synth.Db(CeilingDb);
            if (!c.Loop)
            {
                c.L = Synth.Biquad.HighPass(22f, 0.707f).Process(c.L);
                if (c.Stereo) c.R = Synth.Biquad.HighPass(22f, 0.707f).Process(c.R);
                float pk = Peak(c);
                float th = pk * Synth.Db(-64f);
                int last = c.Length - 1;
                while (last > 0 && Math.Abs(c.L[last]) < th && (!c.Stereo || Math.Abs(c.R[last]) < th)) last--;
                int len = Math.Min(c.Length, last + Synth.N(0.02f));
                if (len < c.Length)
                {
                    Array.Resize(ref c.L, len);
                    if (c.Stereo) Array.Resize(ref c.R, len);
                }
                foreach (var ch in c.Channels) { Synth.FadeIn(ch, 0.001f); Synth.FadeOut(ch, 0.012f); }
                pk = Peak(c);
                if (pk > 1e-9f) foreach (var ch in c.Channels) Synth.Scale(ch, ceil / pk * drive);
                Synth.Limit(c.Stereo ? new[] { c.L, c.R } : new[] { c.L }, ceil * 0.999f);
                foreach (var ch in c.Channels) { Synth.FadeIn(ch, 0.0005f); Synth.FadeOut(ch, 0.003f); }
                // algılanan ses eşitleme: çok yoğun (ton ağırlıklı) sesleri RMS üst sınırına indir
                float rmsNow = RmsAll(c), cap = Synth.Db(MaxOneShotRmsDb);
                if (rmsNow > cap) foreach (var ch in c.Channels) Synth.Scale(ch, cap / rmsNow);
            }
            else
            {
                foreach (var ch in c.Channels)
                {
                    float m = Synth.Mean(ch);
                    for (int i = 0; i < ch.Length; i++) ch[i] -= m;
                    Synth.Circ(ch, x => Synth.Biquad.HighPass(20f, 0.707f).Process(x));
                }
                float rms = RmsAll(c);
                if (rms > 1e-9f) foreach (var ch in c.Channels) Synth.Scale(ch, Synth.Db(targetRmsDb) / rms);
                Synth.Limit(c.Stereo ? new[] { c.L, c.R } : new[] { c.L }, ceil * 0.999f, 0.003f, 0.15f, true);
            }
            return c;
        }

        public static float Peak(Clip c) { float p = Synth.Peak(c.L); if (c.Stereo) p = Math.Max(p, Synth.Peak(c.R)); return p; }
        public static float RmsAll(Clip c)
        {
            double s = 0; long n = 0;
            foreach (var ch in c.Channels) { foreach (var x in ch) s += x * x; n += ch.Length; }
            return (float)Math.Sqrt(s / Math.Max(1, n));
        }

        /// <summary>Kalite kontrol: tepe ≤ -1 dBFS, DC yok, döngü noktasında tık yok / tek seferlikte kenarlar sessiz, RMS makul.</summary>
        public static AudioReport Analyze(Clip c, string name, float rmsLo, float rmsHi)
        {
            var r = new AudioReport { file = name, sec = c.Length / (float)Synth.SR, ch = c.Stereo ? 2 : 1, loop = c.Loop };
            r.peakDb = Synth.ToDb(Peak(c));
            r.rmsDb = Synth.ToDb(RmsAll(c));
            float dc = 0; foreach (var ch in c.Channels) dc = Math.Max(dc, Math.Abs(Synth.Mean(ch)));
            r.dc = dc;
            if (r.peakDb > -1f) r.issues.Add("peak>-1dBFS");
            if (dc > 0.002f) r.issues.Add("DC offset " + dc.ToString("0.0000"));
            if (c.Loop)
            {
                float worst = 0;
                foreach (var ch in c.Channels)
                {
                    double sd = 0;
                    for (int i = 1; i < ch.Length; i++) { float dd = ch[i] - ch[i - 1]; sd += dd * dd; }
                    float rmsDelta = (float)Math.Sqrt(sd / Math.Max(1, ch.Length - 1));
                    float jump = Math.Abs(ch[0] - ch[ch.Length - 1]);
                    float slopeA = ch[1] - ch[0], slopeB = ch[ch.Length - 1] - ch[ch.Length - 2];
                    float ratio = jump / Math.Max(1e-6f, rmsDelta);
                    float sratio = Math.Abs(slopeA - slopeB) / Math.Max(1e-6f, rmsDelta);
                    worst = Math.Max(worst, Math.Max(ratio, sratio * 0.5f));
                }
                r.edge = worst;
                if (worst > 4f) r.issues.Add("loop click risk x" + worst.ToString("0.0"));
            }
            else
            {
                float e = 0;
                foreach (var ch in c.Channels) e = Math.Max(e, Math.Max(Math.Abs(ch[0]), Math.Abs(ch[ch.Length - 1])));
                r.edge = e;
                if (e > 0.01f) r.issues.Add("edge not silent " + e.ToString("0.000"));
            }
            if (r.rmsDb < rmsLo || r.rmsDb > rmsHi) r.issues.Add("RMS " + r.rmsDb.ToString("0.0") + " outside [" + rmsLo + "," + rmsHi + "]");
            return r;
        }

        public static string Summary(List<AudioReport> reps, out int bad)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Format("{0,-22} {1,6} {2,2} {3,7} {4,7} {5,7} {6,7}  {7}", "file", "sec", "ch", "peakdB", "rmsdB", "dc", "edge", "issues"));
            bad = 0;
            foreach (var r in reps)
            {
                if (r.issues.Count > 0) bad++;
                sb.AppendLine(string.Format("{0,-22} {1,6:0.00} {2,2} {3,7:0.0} {4,7:0.0} {5,7:0.0000} {6,7:0.000}  {7}{8}",
                    r.file, r.sec, r.ch, r.peakDb, r.rmsDb, r.dc, r.edge, r.loop ? "[loop] " : "", string.Join(", ", r.issues)));
            }
            sb.AppendLine("QC: " + (reps.Count - bad) + "/" + reps.Count + " passed all checks");
            return sb.ToString();
        }

        /// <summary>16-bit PCM WAV (44.1 kHz, mono/stereo), TPDF dither ile.</summary>
        public static void WriteWav(string path, Clip c)
        {
            int chs = c.Stereo ? 2 : 1;
            int n = c.Length;
            int dataBytes = n * chs * 2;
            var rnd = new Random(n);
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataBytes);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)chs);
                w.Write(Synth.SR);
                w.Write(Synth.SR * chs * 2);
                w.Write((short)(chs * 2));
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(dataBytes);
                for (int i = 0; i < n; i++)
                {
                    for (int k = 0; k < chs; k++)
                    {
                        float x = k == 0 ? c.L[i] : c.R[i];
                        double v = x * 32767.0 + (rnd.NextDouble() - rnd.NextDouble());
                        int s = (int)Math.Round(v);
                        if (s > 32767) s = 32767; else if (s < -32768) s = -32768;
                        w.Write((short)s);
                    }
                }
            }
        }
    }
}
