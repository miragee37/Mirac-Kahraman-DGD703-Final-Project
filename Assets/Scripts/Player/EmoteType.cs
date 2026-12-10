// Split from PlayerEmotes.cs (one type per file).
using System;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    public enum EmoteType : byte { None = 0, Wave = 1, Point = 2, Dance = 3, Salute = 4, Shrug = 5, Clap = 6 } // [İFADE ÇARKI] 4-6 yalnız çarktan
}
