// Split from TelegramDirector.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum TelegramStatus : byte { Active = 0, Done = 1, Failed = 2 }
}
