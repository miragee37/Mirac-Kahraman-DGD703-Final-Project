// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class BreakdownCatalog
    {
        public static string Key(BreakdownType t) => System.Enum.IsDefined(typeof(BreakdownType), t) ? "bdn." + t : "bdn.None";
        public static string Name(BreakdownType t) => Loc.T(Key(t));
    }
}
