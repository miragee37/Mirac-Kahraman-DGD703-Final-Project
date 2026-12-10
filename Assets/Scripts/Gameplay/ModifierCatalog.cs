// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class ModifierCatalog
    {
        public const int Count = 8;

        // [POLISH] Yerelleştirildi: Loc "mod.<Ad>" / "modd.<Ad>".
        public static string Key(ModifierType m) => "mod." + (System.Enum.IsDefined(typeof(ModifierType), m) ? m.ToString() : "None");
        public static string Name(ModifierType m) => Loc.T(Key(m));
        public static string Description(ModifierType m) => Loc.T("modd." + (System.Enum.IsDefined(typeof(ModifierType), m) ? m.ToString() : "None"));

        /// <summary>Kota çarpanı (GameBalance değerleri).</summary>
        public static float QuotaMultiplier(ModifierType m)
        {
            var b = GameBalance.Current;
            switch (m)
            {
                case ModifierType.Moonlight: return b.modMoonlightQuota;
                case ModifierType.GullInvasion: return b.modGullInvasionQuota;
                case ModifierType.PlentyFuel: return b.modPlentyFuelQuota;
                default: return 1f;
            }
        }

        /// <summary>Kazanç (teslim + gemi bonusu) çarpanı.</summary>
        public static float EarningsMultiplier(ModifierType m) => m == ModifierType.ThickFog ? GameBalance.Current.modThickFogEarnings : 1f;
    }
}
