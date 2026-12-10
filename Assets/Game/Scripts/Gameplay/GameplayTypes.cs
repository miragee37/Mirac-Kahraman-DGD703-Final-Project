// Gameplay ortak türleri: gece değiştiricileri, dükkân yükseltmeleri, arıza türleri, başarısızlık sebepleri ve Türkçe katalogları.
// UI bu kataloglardan ad/açıklama okur; sayılar GameBalance'tan gelir.
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Gece değiştiricisi (GDD 3). Başarılı gecenin sonunda 3'ü önerilir, sadece sonraki gece geçerlidir.</summary>
    public enum ModifierType : byte
    {
        None = 0,
        Moonlight = 1,      // Ay Işığı
        LowGravity = 2,     // Düşük Yerçekimi
        SlipperyRocks = 3,  // Kaygan Kayalar
        GullInvasion = 4,   // Martı İstilası
        GlassLike = 5,      // Cam Gibi
        ThickFog = 6,       // Kalın Sis
        Storm = 7,          // Fırtına
        PlentyFuel = 8,     // Bol Yakıt
    }

    /// <summary>Dükkân yükseltmeleri (bit indeksi = enum değeri). Takım ortak, koşu boyunca kalıcı.</summary>
    public enum UpgradeType : byte
    {
        BigTank = 0,        // Büyük Fener Deposu
        LongBattery = 1,    // Uzun Ömürlü Fener Pili
        FlarePack = 2,      // İşaret Fişeği Paketi
        SturdyBoots = 3,    // Sağlam Botlar
        OiledGears = 4,     // Yağlı Dişliler
        KeeperBird = 5,     // Bekçi Kuşu
    }

    public enum BreakdownType : byte { GearJam = 0, SootyLens = 1, PipeLeak = 2, FogHornBroken = 3 }

    public enum NightFailReason : byte { None = 0, LampOut = 1, AllGhosts = 2, QuotaMissed = 3, MailShip = 4 }
    /// <summary>[POSTA] Gecenin posta gemisi durumu.</summary>
    public enum MailState : byte { None = 0, Scheduled = 1, Approaching = 2, Passed = 3, Crashed = 4 }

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

    public static class BreakdownCatalog
    {
        public static string Key(BreakdownType t) => System.Enum.IsDefined(typeof(BreakdownType), t) ? "bdn." + t : "bdn.None";
        public static string Name(BreakdownType t) => Loc.T(Key(t));
    }

    public static class FailReasonText
    {
        public static string Get(NightFailReason r)
        {
            switch (r)
            {
                case NightFailReason.LampOut: return Loc.F("fail.lampOut", Mathf.RoundToInt(GameBalance.Current.lighthouseOutFailSeconds));
                case NightFailReason.AllGhosts: return Loc.T("fail.ghosts");
                case NightFailReason.QuotaMissed: return Loc.T("fail.quota");
                case NightFailReason.MailShip: return Loc.T("fail.mail");
                default: return "";
            }
        }
    }
}
