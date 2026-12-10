// Split from EventDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum EventSize : byte { Big = 0, Small = 1, Instant = 2 }
}
