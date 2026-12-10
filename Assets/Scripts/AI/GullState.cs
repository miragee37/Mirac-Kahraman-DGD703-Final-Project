// Split from Seagull.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum GullState : byte { Circling = 0, Warning = 1, Diving = 2, Carrying = 3, Fleeing = 4 }
}
