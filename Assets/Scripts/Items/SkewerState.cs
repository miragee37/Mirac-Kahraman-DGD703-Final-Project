// Split from Skewer.cs (one type per file).
using Fener.Audio;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    public enum SkewerState : byte { Raw = 0, Cooked = 1, Burnt = 2 }
}
