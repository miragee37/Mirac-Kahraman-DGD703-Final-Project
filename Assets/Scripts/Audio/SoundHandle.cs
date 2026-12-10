// Split from AudioManager.cs (one type per file).
using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Audio
{
    /// <summary>PlayAttached'ın döndürdüğü tutamaç; StopHandle ile durdurulur.</summary>
    public struct SoundHandle
    {
        internal int index;
        internal int gen;
        public bool IsValid => gen != 0;
        public static readonly SoundHandle None = default;
        public bool IsPlaying => AudioManager.IsPlaying(this);
        public void Stop(float fade = 0.08f) => AudioManager.StopHandle(this, fade);
    }
}
