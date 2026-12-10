// Split from SosDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fener.Gameplay
{
    public enum SosPhase : byte { Idle = 0, Ringing = 1, Hunt = 2 }
}
