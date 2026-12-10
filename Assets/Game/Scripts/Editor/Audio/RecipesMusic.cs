// Müzik döngüleri (stereo, dairesel üretim): kulübe (akordeon/org, D majör), gece (gerilimli drone + seyrek piyano/çan),
// menü (gizemli denizci şarkısı, 6/8 D minör), sonuç ekranı (kısa, neşeli marimba).
using System;
using System.Collections.Generic;
using static Fener.EditorTools.AudioGen.Synth;

namespace Fener.EditorTools.AudioGen
{
    public static partial class Recipes
    {
        // ------------------------------------------------------------------ instruments
        static float[] Accordion(Random r, float f, float dur, float bright = 1f, float vib = 0f)
        {
            float len = dur + 0.14f;
            Func<float, float> fr = vib > 0 ? Vibrato(Const(f), 5.2f, vib, 0.22f) : Const(f);
            var a = Osc(Wave.Pulse, len, fr, 0.5f, Rnd(r, 0f, 1f), 0.38f);
            float cp1 = Rnd(r, 0f, TAU), cp2 = Rnd(r, 0f, TAU);
            // musette sazları: hafif detune + yavaş sürüklenen koro
            var b = Osc(Wave.Saw, len, t => fr(t) * (1.0035f + 0.0012f * Sin(TAU * 0.7f * t + cp1)), 0.4f, Rnd(r, 0f, 1f));
            var c = Osc(Wave.Pulse, len, t => fr(t) * (0.9968f - 0.0012f * Sin(TAU * 0.53f * t + cp2)), 0.4f, Rnd(r, 0f, 1f), 0.45f);
            var o = Sum(a, b, c);
            Filter(o, FType.LP, Math.Min(1600f + 1400f * bright, f * 9f + 600f), 0.8f);
            Biquad.Peak(1150f, 1.2f, 4f).Process(o);
            Biquad.HighShelf(3500f, -6f).Process(o);
            Env(o, ADSR(0.035f, 0.12f, 0.8f, dur, 0.1f));
            // körük titreşimi
            for (int i = 0; i < o.Length; i++) o[i] *= 1f + 0.035f * Sin(TAU * 4.6f * i * Dt);
            return o;
        }

        static float[] Organ(float f, float dur, float bright = 1f)
        {
            float len = dur + 0.15f;
            int[] h = { 1, 2, 3, 4, 6, 8 };
            float[] a = { 0.9f, 1f, 0.45f, 0.35f, 0.18f, 0.15f * bright };
            var o = Buf(len);
            for (int k = 0; k < h.Length; k++)
            {
                if (f * h[k] > 12000f) continue;
                int hk = h[k];
                var s = Osc(Wave.Sine, len, Vibrato(Const(f * hk), 6.3f, 0.04f), a[k], 0.0f);
                for (int i = 0; i < o.Length; i++) o[i] += s[i];
            }
            return Env(o, ADSR(0.015f, 0.08f, 0.85f, dur, 0.13f));
        }

        static float[] BassPluck(Random r, float f, float dur)
        {
            float len = dur + 0.25f;
            var p = Pluck(len, f, r, 0.995f, 0.3f);
            var s = Env(Osc(Wave.Sine, len, f), Perc(0.004f, 0.35f));
            var o = Sum(Nz(p), Nz(s, 0.8f));
            Filter(o, FType.LP, 1100f);
            return Env(o, ADSR(0.003f, 0.05f, 1f, dur, 0.09f));
        }

        static float[] Celesta(Random r, float f, float dur = 1.6f)
        {
            var m = Modal(dur, new[] { new Mode(f, 1f, 0.9f), new Mode(f * 2f, 0.25f, 0.4f), new Mode(f * 4.02f, 0.18f, 0.18f), new Mode(f * 10.2f, 0.05f, 0.05f) });
            var c = NoiseHit(r, 0.01f, NoiseColor.Pink, FType.HP, 3000f, 0.7f, 0.0003f, 0.0015f);
            return Sum(Nz(m), Nz(c, 0.06f));
        }

        static float[] Flute(Random r, float f, float dur)
        {
            float len = dur + 0.2f;
            var fr = Vibrato(Const(f), 5f, 0.13f, 0.28f);
            var s = Osc(Wave.Sine, len, fr);
            var h2 = Osc(Wave.Sine, len, t => fr(t) * 2f, 0.16f);
            var h3 = Osc(Wave.Sine, len, t => fr(t) * 3f, 0.05f);
            var br = White(len, r);
            Filter(br, FType.BP, f * 2f, 5f);
            Nz(br, 0.1f);
            var chiff = NoiseHit(r, 0.06f, NoiseColor.White, FType.BP, f * 3f, 1.5f, 0.003f, 0.015f);
            var o = Sum(s, h2, h3, br);
            Env(o, ADSR(0.07f, 0.1f, 0.85f, dur, 0.16f));
            return Sum(o, Nz(chiff, 0.12f));
        }

        static float[] Piano(Random r, float f, float dur, float vel = 0.8f)
        {
            var modes = new List<Mode>();
            float B = 0.0004f;
            for (int k = 1; k <= 10; k++)
            {
                float fk = k * f * (float)Math.Sqrt(1 + B * k * k);
                if (fk > 14000f) break;
                float a = (float)Math.Pow(k, -1.1) * (k == 1 ? 1f : (float)Math.Pow(vel, k / 4f));
                float d = 2.6f / (1f + 0.4f * k) * (f < 300f ? 1.4f : 1f);
                modes.Add(new Mode(fk, a, d));
                modes.Add(new Mode(fk + 0.4f * k, a * 0.6f, d * 1.1f));
            }
            float len = dur + 0.5f;
            var o = Nz(Modal(len, modes));
            var ham = NoiseHit(r, 0.03f, NoiseColor.Pink, FType.LP, 2000f + 2000f * vel, 0.7f, 0.0005f, 0.004f);
            o = Sum(o, Nz(ham, 0.08f));
            return Env(o, t => t < dur ? 1f : Exp(-(t - dur) / 0.12f));
        }

        static float[] Shaker(Random r, float g = 1f)
        {
            var s = NoiseHitF(r, 0.07f, NoiseColor.White, FType.HP, Const(5500f), 0.7f, AR(0.008f, 0.005f, 0.04f));
            return Nz(s, g);
        }

        static int[] ChordPcs(string name)
        {
            bool minor = name.EndsWith("m");
            string root = minor ? name.Substring(0, name.Length - 1) : name;
            int pc = ((NoteNum(root + "4") % 12) + 12) % 12;
            return new[] { pc, (pc + (minor ? 3 : 4)) % 12, (pc + 7) % 12 };
        }
        static int BassNote(int pc) { int m = 36 + pc; if (m < 38) m += 12; return m; }

        // ------------------------------------------------------------------ hub
        public static Clip MusicHub()
        {
            var r = Rng(150);
            float bpm = 92f, beat = 60f / bpm;
            int bars = 32;
            float L = bars * 4 * beat; int n = N(L);
            var l = new float[n]; var rt = new float[n];
            string[] chA = { "D", "G", "A", "D", "Bm", "G", "A", "D" };
            string[] chB = { "G", "D", "Em", "A", "G", "D", "A", "D" };
            string melA = "F#4:1 A4:1 D5:1.5 C#5:0.5 | B4:1 D5:1 B4:1 G4:1 | A4:1.5 B4:0.5 C#5:1 E5:1 | D5:3 R:1 | " +
                          "F#5:1.5 E5:0.5 D5:1 B4:1 | G4:1.5 A4:0.5 B4:1 D5:1 | C#5:1 E5:1 A5:1 G5:0.5 E5:0.5 | D5:3 R:1";
            string melB = "D5:1 G5:1 B5:1.5 A5:0.5 | F#5:2 A5:1 F#5:1 | G5:1 E5:1 B4:1 E5:1 | C#5:2 A4:2 | " +
                          "B4:1 D5:1 G5:1 F#5:1 | F#5:1.5 E5:0.5 D5:1 A4:1 | E5:1 F#5:0.5 E5:0.5 C#5:1 A4:1 | D5:4";
            Func<float> hj = () => Rnd(r, -0.006f, 0.006f);
            for (int s = 0; s < 4; s++)
            {
                var chords = s == 2 ? chB : chA;
                float secStart = s * 8 * 4 * beat;
                for (int b = 0; b < 8; b++)
                {
                    float t0 = secStart + b * 4 * beat;
                    var pcs = ChordPcs(chords[b]);
                    int root = BassNote(pcs[0]);
                    int fifth = root + 7 > 52 ? root - 5 : root + 7;
                    MixCircPan(l, rt, Nz(BassPluck(r, Midi(root), beat * 0.9f)), N(t0 + hj()), 0.5f, 0f);
                    if (s > 0 || b % 2 == 1) MixCircPan(l, rt, Nz(BassPluck(r, Midi(fifth), beat * 0.9f)), N(t0 + 2 * beat + hj()), 0.42f, 0f);
                    if (s == 0)
                    {
                        foreach (var pc in pcs) MixCircPan(l, rt, Nz(Organ(Midi(60 + pc), beat * 3.9f, 0.6f)), N(t0), 0.09f, -0.2f + 0.2f * pc / 11f);
                    }
                    else
                    {
                        for (int k = 1; k <= 3; k += 2)
                            foreach (var pc in pcs)
                                MixCircPan(l, rt, Nz(Accordion(r, Midi(60 + pc), beat * 0.42f, 0.5f)), N(t0 + k * beat + hj()), 0.11f * Rnd(r, 0.9f, 1.1f), k == 1 ? -0.35f : 0.35f);
                        for (int k = 0; k < 8; k++)
                            MixCircPan(l, rt, Shaker(r), N(t0 + k * beat * 0.5f + hj()), k % 2 == 1 ? 0.05f : 0.025f, 0.45f);
                        for (int k = 0; k < 4; k += 2)
                            MixCircPan(l, rt, Nz(Thump(0.25f, 95f, 50f, 0.05f, 0.07f)), N(t0 + k * beat), 0.22f, 0f);
                    }
                }
                // melodi
                var mel = Seq(s == 2 ? melB : melA);
                float tb = 0;
                foreach (var ev in mel)
                {
                    float t = secStart + tb * beat;
                    float d = ev.beats * beat;
                    foreach (var nn in ev.notes)
                    {
                        float f = Midi(nn);
                        if (s == 1)
                        {
                            MixCircPan(l, rt, Nz(Celesta(r, f * 2f, 1.8f)), N(t + hj()), 0.22f, 0.15f);
                            MixCircPan(l, rt, Nz(Flute(r, f, d * 0.92f)), N(t + hj()), 0.2f, -0.1f);
                        }
                        else
                        {
                            MixCircPan(l, rt, Nz(Accordion(r, f, d * 0.94f, 1f, 0.1f)), N(t + hj()), 0.34f * Rnd(r, 0.92f, 1.05f), 0.05f);
                            if (s == 3) MixCircPan(l, rt, Nz(Organ(f * 0.5f, d * 0.94f, 0.4f)), N(t), 0.1f, -0.1f);
                        }
                    }
                    tb += ev.beats;
                }
            }
            CircReverb(l, rt, 0.6f, 0.5f, 0.2f);
            return new Clip(l, rt, true);
        }

        // ------------------------------------------------------------------ night
        static float[] LoopDrone(Random r, float f, float L, int n, float detuneCents, Func<float, float> cutoff, float q)
        {
            var o = new float[n];
            for (int v = -1; v <= 1; v++)
            {
                float fv = LoopFreq(f * (float)Math.Pow(2, v * detuneCents / 1200.0), L);
                double ph = r.NextDouble();
                for (int i = 0; i < n; i++)
                {
                    o[i] += Shape(Wave.Saw, (float)ph, fv * Dt) * 0.5f;
                    ph += fv * Dt; if (ph >= 1) ph -= 1;
                }
            }
            Circ(o, x => Filter(x, FType.LP, cutoff, q));
            return o;
        }

        public static Clip MusicNight()
        {
            var r = Rng(151);
            float L = 64f; int n = N(L);
            var l = new float[n]; var rt = new float[n];
            float lfoF = LoopFreq(1f / 16f, L);
            Func<float, float> cut = t => 230f + 260f * (0.5f + 0.5f * Sin(TAU * lfoF * t));
            var d1 = Nz(LoopDrone(r, Hz("D2"), L, n, 6f, cut, 1.5f));
            var d2 = Nz(LoopDrone(r, Hz("A2"), L, n, 7f, t => cut(t + 5f) * 1.2f, 1.3f));
            var d3 = Nz(LoopDrone(r, Hz("D3"), L, n, 9f, t => cut(t + 11f) * 1.8f, 1.2f));
            Circ(d1, x => HP1(x, 80f));
            float subF = LoopFreq(Hz("D1"), L);
            float tenF = LoopFreq(1f / 32f, L);
            var ten = Nz(LoopDrone(r, Hz("Eb3"), L, n, 8f, t => 500f, 1f));
            var tex = NoiseLoop(NoiseColor.Pink, n, r);
            float texF = LoopFreq(1f / 21.33f, L);
            Circ(tex, x => Filter(x, FType.BP, t => 700f * (float)Math.Pow(2, Sin(TAU * texF * t)), 2.5f));
            Nz(tex);
            for (int i = 0; i < n; i++)
            {
                float t = i * Dt;
                float te = (float)Math.Pow(Math.Max(0, Sin(TAU * tenF * t + 1.2f)), 3);
                float pan = 0.25f * Sin(TAU * lfoF * t);
                float c = d1[i] * 0.3f + d2[i] * 0.3f + d3[i] * 0.16f + Sin(TAU * subF * t) * 0.06f + ten[i] * 0.22f * te;
                l[i] += c * (1f - pan) + tex[i] * 0.05f * (1 + pan);
                rt[i] += c * (1f + pan) + tex[i] * 0.05f * (1 - pan);
            }
            // seyrek notalar
            string[] scale = { "D4", "F4", "A4", "C5", "D5", "A3", "Bb4", "E5", "F5" };
            float tn = 1.5f;
            while (tn < L - 0.5f)
            {
                string note = r.NextDouble() < 0.07 ? "Eb5" : scale[r.Next(scale.Length)];
                bool bell = r.NextDouble() < 0.3;
                float f = Hz(note);
                var ev = bell ? Nz(Celesta(r, f * 2f, 2.5f), 0.6f) : Nz(Piano(r, f, Rnd(r, 1.2f, 2.2f), Rnd(r, 0.5f, 0.8f)));
                ev = Echo(ev, 0.43f, 0.42f, 0.4f, 2500f, 3f);
                MixCircPan(l, rt, ev, N(tn), Rnd(r, 0.4f, 0.6f), Rnd(r, -0.6f, 0.6f));
                if (r.NextDouble() < 0.35)
                {
                    float f2 = Hz(scale[r.Next(scale.Length)]);
                    var ev2 = Echo(Nz(Piano(r, f2, 1.4f, 0.5f)), 0.43f, 0.4f, 0.4f, 2500f, 3f);
                    MixCircPan(l, rt, ev2, N(tn + Rnd(r, 0.45f, 0.8f)), 0.35f, Rnd(r, -0.6f, 0.6f));
                }
                tn += Rnd(r, 3.5f, 7f);
            }
            CircReverb(l, rt, 0.88f, 0.45f, 0.35f, 1f, 1.2f);
            return new Clip(l, rt, true);
        }

        // ------------------------------------------------------------------ menu
        public static Clip MusicMenu()
        {
            var r = Rng(152);
            float eighth = 60f / 56f / 3f;     // noktalı dörtlük = 56 bpm
            float bar = eighth * 6f;
            int bars = 24;
            float L = bars * bar; int n = N(L);
            var l = new float[n]; var rt = new float[n];
            string[] ch = { "Dm", "C", "Bb", "A", "Dm", "F", "Gm", "A" };
            string mel1 = "A4:3 D5:2 E5:1 | F5:2 E5:1 D5:2 C5:1 | D5:3 C5:2 Bb4:1 | A4:5 R:1 | " +
                          "A4:2 D5:1 F5:2 A5:1 | G5:2 F5:1 E5:2 C5:1 | D5:2 Bb4:1 G4:2 Bb4:1 | A4:3 C#5:2 E5:1";
            string mel2 = "A4:3 D5:2 E5:1 | F5:2 E5:1 D5:2 C5:1 | D5:3 C5:2 Bb4:1 | A4:2 C#5:2 E5:2 | " +
                          "A4:2 D5:1 F5:2 A5:1 | G5:2 F5:1 E5:2 C5:1 | D5:2 Bb4:1 G4:2 E4:1 | D4:6";
            Func<float> hj = () => Rnd(r, -0.008f, 0.008f);
            int[] pat = { 0, 1, 2, 3, 1, 2 };
            for (int s = 0; s < 3; s++)
            {
                for (int b = 0; b < 8; b++)
                {
                    float t0 = (s * 8 + b) * bar;
                    var pcs = ChordPcs(ch[b]);
                    int root = 45 + ((pcs[0] - 45) % 12 + 12) % 12;   // [45,57)
                    int third = root + ((pcs[1] - pcs[0] + 12) % 12);
                    int[] arp = { root, root + 7, root + 12, third + 12 };
                    for (int k = 0; k < 6; k++)
                        MixCircPan(l, rt, Nz(Pluck(1.6f, Midi(arp[pat[k]]), r, 0.9965f, 0.45f)), N(t0 + k * eighth + hj()), k == 0 ? 0.3f : 0.22f, k % 2 == 0 ? -0.3f : 0.25f);
                    // çello pedi
                    int low = root - 12;
                    foreach (var m in new[] { low, low + 7 })
                    {
                        var pad = Unison(Wave.Saw, bar + 0.6f, Const(Midi(m)), 3, 8f, r);
                        Filter(pad, FType.LP, 520f, 0.9f);
                        Env(pad, ADSR(0.45f, 0.3f, 0.8f, bar - 0.1f, 0.6f));
                        MixCircPan(l, rt, Nz(pad), N(t0), 0.1f, m == low ? -0.15f : 0.15f);
                    }
                    if (s == 0 && b % 2 == 1)
                        MixCircPan(l, rt, Nz(Celesta(r, Midi(third + 24), 2f)), N(t0 + hj()), 0.13f, 0.3f);
                    if (s > 0)
                        MixCircPan(l, rt, Nz(Thump(0.4f, 85f, 55f, 0.08f, 0.12f)), N(t0), 0.2f, 0f);
                }
                if (s == 0) continue;
                var mel = Seq(s == 1 ? mel1 : mel2);
                float tb = 0, secStart = s * 8 * bar;
                foreach (var ev in mel)
                {
                    float t = secStart + tb * eighth, d = ev.beats * eighth;
                    foreach (var nn in ev.notes)
                    {
                        MixCircPan(l, rt, Nz(Flute(r, Midi(nn), d * 0.95f)), N(t + hj()), 0.3f, 0.05f);
                        if (s == 2) MixCircPan(l, rt, Nz(Celesta(r, Midi(nn) * 2f, 1.5f)), N(t + hj()), 0.08f, -0.2f);
                    }
                    tb += ev.beats;
                }
            }
            CircReverb(l, rt, 0.78f, 0.45f, 0.3f);
            return new Clip(l, rt, true);
        }

        // ------------------------------------------------------------------ results
        public static Clip MusicResults()
        {
            var r = Rng(153);
            float bpm = 100f, beat = 60f / bpm;
            int bars = 8;
            float L = bars * 4 * beat; int n = N(L);
            var l = new float[n]; var rt = new float[n];
            // yarım ölçü başına akor
            string[] half = { "G", "G", "Em", "Em", "C", "C", "D", "D", "G", "G", "Em", "Em", "C", "D", "G", "G" };
            string mel = "B4:0.5 D5:0.5 G5:1 F#5:0.5 G5:0.5 D5:1 | E5:1 G5:0.5 E5:0.5 B4:2 | C5:0.5 E5:0.5 G5:1 A5:0.5 G5:0.5 E5:1 | F#5:1.5 E5:0.5 D5:2 | " +
                         "B4:0.5 D5:0.5 G5:1 B5:1 A5:1 | G5:1.5 F#5:0.5 E5:2 | E5:1 C5:1 D5:1 F#5:1 | G5:3 R:1";
            Func<float> hj = () => Rnd(r, -0.005f, 0.005f);
            for (int h = 0; h < half.Length; h++)
            {
                float t0 = h * 2 * beat;
                var pcs = ChordPcs(half[h]);
                int root = BassNote(pcs[0]);
                MixCircPan(l, rt, Nz(BassPluck(r, Midi(h % 2 == 0 ? root : (root + 7 > 52 ? root - 5 : root + 7)), beat * 0.85f)), N(t0 + hj()), 0.45f, 0f);
                foreach (var pc in pcs) MixCircPan(l, rt, Nz(Accordion(r, Midi(60 + pc), beat * 0.4f, 0.4f)), N(t0 + beat + hj()), 0.09f, h % 2 == 0 ? -0.35f : 0.35f);
                MixCircPan(l, rt, Nz(Thump(0.25f, 100f, 50f, 0.04f, 0.06f)), N(t0), 0.22f, 0f);
                var brush = NoiseHit(r, 0.12f, NoiseColor.Pink, FType.BP, 2200f, 0.8f, 0.002f, 0.04f);
                MixCircPan(l, rt, Nz(brush), N(t0 + beat + hj()), 0.07f, 0.1f);
                for (int k = 0; k < 4; k++) MixCircPan(l, rt, Shaker(r), N(t0 + k * beat * 0.5f + hj()), k % 2 == 1 ? 0.045f : 0.025f, 0.4f);
            }
            float tb = 0;
            foreach (var ev in Seq(mel))
            {
                float t = tb * beat;
                foreach (var nn in ev.notes)
                {
                    MixCircPan(l, rt, Nz(Marimba(Midi(nn), 1.0f, r)), N(t + hj()), 0.4f, 0.05f);
                    MixCircPan(l, rt, Nz(Celesta(r, Midi(nn) * 2f, 1.2f)), N(t + hj()), 0.07f, -0.25f);
                }
                tb += ev.beats;
            }
            CircReverb(l, rt, 0.55f, 0.5f, 0.18f);
            return new Clip(l, rt, true);
        }
    }
}
