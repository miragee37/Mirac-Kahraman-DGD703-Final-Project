// Değiştirici + yükseltme etkilerini mevcut statik çarpanlara uygular (her istemcide yerel olarak, NightManager ağ durumundan).
// Yerçekimi, kayganlık, değer/kırılganlık, pil, koşu hızı, yağmur. Oyundan çıkınca ResetAll ile varsayılana döner.
using System;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public static class GameplayModifiers
    {
        public static ModifierType AppliedModifier { get; private set; } = ModifierType.None;
        public static int AppliedUpgrades { get; private set; }
        static bool s_RocksSlippery;
        static readonly RaycastHit[] s_Hits = new RaycastHit[4];

        /// <summary>Etkileri uygular (idempotent). Her istemcide NightManager çağırır.</summary>
        public static void Apply(ModifierType mod, int upgrades)
        {
            var b = GameBalance.Current;
            bool changedMod = mod != AppliedModifier;
            AppliedModifier = mod;
            AppliedUpgrades = upgrades;

            float g = mod == ModifierType.LowGravity ? b.modLowGravityMultiplier : 1f;
            PlayerController.GlobalGravityMultiplier = g;
            Grabbable.GravityMultiplier = g;

            s_RocksSlippery = mod == ModifierType.SlipperyRocks;
            PlayerController.GlobalSlippery = false;
            PlayerController.SlipperyQuery = SlipperyQuery;

            ValuableItem.ValueMultiplier = mod == ModifierType.GlassLike ? b.modGlassValue : 1f;
            ValuableItem.FragilityMultiplier = mod == ModifierType.GlassLike ? b.modGlassFragility : 1f;
            FuelContainer.AmountMultiplier = 1f; // Bol Yakıt bidon sayısını arttırır (SpawnDirector)

            Lantern.BatteryMultiplier = UpgradeCatalog.Has(upgrades, UpgradeType.LongBattery) ? b.upgradeBatteryMultiplier : 1f;
            bool boots = UpgradeCatalog.Has(upgrades, UpgradeType.SturdyBoots);
            PlayerController.GlobalSpeedMultiplier = boots ? b.upgradeBootsSpeedMultiplier : 1f;
            PlayerController.NoSlip = boots;

            AmbienceController.SetRain(mod == ModifierType.Storm);
            if (changedMod) GameplayEvents.RaiseModifierApplied(mod);
        }

        /// <summary>Oyundan çıkışta her şeyi varsayılana döndür.</summary>
        public static void ResetAll()
        {
            Apply(ModifierType.None, 0);
            PlayerController.SlipperyQuery = null;
        }

        /// <summary>PlayerController.SlipperyQuery: yakıt birikintisi veya (Kaygan Kayalar) kaya/yokuş zemini.</summary>
        public static bool SlipperyQuery(Vector3 feet)
        {
            if (SlipperyZone.AnyContains(feet)) return true;
            if (!s_RocksSlippery) return false;
            int n = Physics.RaycastNonAlloc(feet + Vector3.up * 0.4f, Vector3.down, s_Hits, 1.2f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = s_Hits[i];
                if (h.collider == null || h.collider.attachedRigidbody != null) continue;
                if (Vector3.Angle(h.normal, Vector3.up) > 14f) return true;
                if (IsRockName(h.collider.name) || IsRockName(h.collider.tag) || (h.collider.sharedMaterial != null && IsRockName(h.collider.sharedMaterial.name))) return true;
                if (h.collider.transform.parent != null && IsRockName(h.collider.transform.parent.name)) return true;
            }
            return false;
        }

        static bool IsRockName(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            return s.IndexOf("rock", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("kaya", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("cliff", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("stone", StringComparison.OrdinalIgnoreCase) >= 0
                || s.IndexOf("taş", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("boulder", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AppliedModifier = ModifierType.None; AppliedUpgrades = 0; s_RocksSlippery = false; }
    }
}
