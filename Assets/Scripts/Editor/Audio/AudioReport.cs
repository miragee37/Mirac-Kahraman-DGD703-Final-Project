// Split from AudioPipeline.cs (one type per file).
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
}
