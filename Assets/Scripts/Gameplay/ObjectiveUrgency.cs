// Split from ObjectiveTracker.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum ObjectiveUrgency : byte { Info = 0, Warning = 1, Danger = 2, Done = 3 }
}
