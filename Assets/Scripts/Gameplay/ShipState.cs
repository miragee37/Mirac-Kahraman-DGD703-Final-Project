// Split from Ship.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum ShipState : byte { Sailing = 0, Passed = 1, Crashing = 2, Wrecked = 3 }
}
