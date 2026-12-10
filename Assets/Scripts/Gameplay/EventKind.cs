// Split from EventDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum EventKind : byte { Breakdown = 0, Telegram = 1, Rockfall = 2, FogWave = 3, StormPeak = 4, Lightning = 5, RogueWave = 6, InstallWarning = 7, Other = 8, Sos = 9 /* [M5] Kör Gece telsiz SOS → enkaz avı */ }
}
