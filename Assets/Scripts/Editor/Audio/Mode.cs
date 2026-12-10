// Split from Synth.cs (one type per file).
using System;
using System.Collections.Generic;

namespace Fener.EditorTools.AudioGen
{
    public struct Mode
    {
        public float f, a, d;
        /// <param name="f">frekans Hz</param><param name="a">genlik</param><param name="d">sönüm zaman sabiti (sn)</param>
        public Mode(float f, float a, float d) { this.f = f; this.a = a; this.d = d; }
    }
}
