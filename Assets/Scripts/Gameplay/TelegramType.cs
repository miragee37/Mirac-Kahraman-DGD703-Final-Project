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
    public enum TelegramType : byte { OldBell = 0, Fragile = 1, WellBucket = 2, WreckChest = 3, WraithLight = 4, GullLoot = 5, CartBarrels = 6 }
}
