// Arıza: Dişli Sıkıştı (lamba odası). [E basılı tut] kolu çevir 6 sn, iki kişi 3 sn. Arıza sürerken fener ışını dönmez.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class GearJam : Breakdown
    {
        [Tooltip("Kol görseli (tamir sırasında döner, isteğe bağlı)")]
        [SerializeField] Transform crankHandle;
        [Tooltip("Kolun döndüğü yerel eksen")]
        [SerializeField] Vector3 crankAxis = Vector3.forward;
        float m_CrankAngle;
        Quaternion m_CrankBase = Quaternion.identity;

        public override BreakdownType Type => BreakdownType.GearJam;
        public override string ObjectiveText => Loc.F("bd.objGear", string.IsNullOrEmpty(locationName) ? Loc.T("loc.lampRoom") : Loc.Name(locationName));
        protected override string RepairVerb => Loc.T("bd.verbGear");
        public override float RepairSecondsFor(PlayerController holder) => GameBalance.Current.repairGearSeconds * Oiler.GearRepairTimeMultiplier; // [M3] yağlı dişli daha çabuk

        protected override void Awake()
        {
            base.Awake();
            var b = GameBalance.Current;
            twoPersonSpeedMultiplier = b.repairGearSeconds / Mathf.Max(0.1f, b.repairGearTwoPlayerSeconds);
            if (string.IsNullOrEmpty(repairLoopSfx)) repairLoopSfx = "crank_ratchet";
            if (repairDoneSfx == "wrench_tighten" || string.IsNullOrEmpty(repairDoneSfx)) repairDoneSfx = "gear_unjam"; // [v0.13 ses] KLONK + serbest dönüş
            if (crankHandle != null) m_CrankBase = crankHandle.localRotation;
        }

        void LateUpdate()
        {
            if (crankHandle == null || !IsSpawned) return;
            if (IsActive && HolderCount > 0)
            {
                m_CrankAngle += Time.deltaTime * 220f * HolderCount;
                crankHandle.localRotation = m_CrankBase * Quaternion.AngleAxis(m_CrankAngle, crankAxis);
            }
        }
    }
}
