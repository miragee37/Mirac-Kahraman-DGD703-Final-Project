// Split from Synth.cs (one type per file).
using System;
using System.Collections.Generic;

namespace Fener.EditorTools.AudioGen
{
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
}
