// Split from FogWraith.cs (one type per file).
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum WraithState : byte { Appearing = 0, Hunting = 1, WindUp = 2, Vanishing = 3, Idle = 4 }
}
