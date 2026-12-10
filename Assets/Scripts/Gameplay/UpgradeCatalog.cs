// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class UpgradeCatalog
    {
        public const int Count = 6;

        public static string Key(UpgradeType u) => "up." + u;
        public static string Name(UpgradeType u) => System.Enum.IsDefined(typeof(UpgradeType), u) ? Loc.T(Key(u)) : "?";

        public static string Description(UpgradeType u)
        {
            var b = GameBalance.Current;
            switch (u)
            {
                case UpgradeType.BigTank: return Loc.F("upd.BigTank", Mathf.RoundToInt(b.upgradeBigTankFuel));
                case UpgradeType.LongBattery: return Loc.F("upd.LongBattery", b.upgradeBatteryMultiplier.ToString("0.#", Loc.Culture));
                case UpgradeType.FlarePack: return Loc.F("upd.FlarePack", b.upgradeFlarePackCount);
                case UpgradeType.SturdyBoots: return Loc.F("upd.SturdyBoots", Mathf.RoundToInt((b.upgradeBootsSpeedMultiplier - 1f) * 100f));
                case UpgradeType.OiledGears: return Loc.F("upd.OiledGears", Mathf.RoundToInt(b.oiledGearsReduction * 100f));
                case UpgradeType.KeeperBird: return Loc.T("upd.KeeperBird");
                default: return "";
            }
        }

        public static int DefaultPrice(UpgradeType u)
        {
            switch (u)
            {
                // [EKONOMİ 0.15] 1120 → 1400 (CabinSystems.prefab Shop.offers ile aynı tutulmalı)
                case UpgradeType.BigTank: return 280;
                case UpgradeType.LongBattery: return 190;
                case UpgradeType.FlarePack: return 160;
                case UpgradeType.SturdyBoots: return 240;
                case UpgradeType.OiledGears: return 210;
                case UpgradeType.KeeperBird: return 320;
                default: return 999;
            }
        }

        public static int Bit(UpgradeType u) => 1 << (int)u;
        public static bool Has(int mask, UpgradeType u) => (mask & Bit(u)) != 0;
    }
}
