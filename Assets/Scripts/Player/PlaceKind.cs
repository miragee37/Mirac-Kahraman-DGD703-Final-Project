// Split from PlaceAssist.cs (one type per file).
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    public enum PlaceKind : byte { None = 0, HandCart = 1, RailCart = 2, Sled = 3, Catapult = 4, Chest = 5 }
}
