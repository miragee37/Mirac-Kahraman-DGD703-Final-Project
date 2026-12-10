// Split from Synth.cs (one type per file).
using System;
using System.Collections.Generic;

namespace Fener.EditorTools.AudioGen
{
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
}
