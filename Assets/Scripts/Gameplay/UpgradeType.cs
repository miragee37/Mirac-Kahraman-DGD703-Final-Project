// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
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
}
