// Split from Crab.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum CrabState : byte { Wander = 0, Warn = 1, Launched = 2, Dazed = 3, Fleeing = 4 }
}
