// Arıza: Sis Düdüğü Bozuk (iskele). [E basılı tut] 5 sn. Arıza sürerken gemilere uyarı gitmez → fener yansa bile kaza riski artar.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FogHornBroken : Breakdown
    {
        [Tooltip("Sağlamken sis düdüğü arada bir öter (sn, 0 = hiç)")]
        [SerializeField] float idleBlastInterval = 75f;
        float m_BlastTimer = 30f;

        public override BreakdownType Type => BreakdownType.FogHornBroken;
        public override string ObjectiveText => Loc.F("bd.objHorn", string.IsNullOrEmpty(locationName) ? Loc.T("loc.pier") : Loc.Name(locationName));
        protected override string RepairVerb => Loc.T("bd.verbHorn");
        public override float RepairSecondsFor(PlayerController holder) => GameBalance.Current.repairFoghornSeconds;

        protected override void Awake()
        {
            base.Awake();
            if (repairDoneSfx == "wrench_tighten") repairDoneSfx = "fog_horn";
        }

        void LateUpdate()
        {
            // Atmosfer: gece boyunca düdük arada bir öter (bozukken susar)
            if (!IsSpawned || !IsServer || idleBlastInterval <= 0f) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight || IsActive) return;
            if (FogManager.IsFoggy) return; // [M3] sisli gecede iskele düdüğü susar (gemi için sayılan tek düdük el düdüğü)
            m_BlastTimer -= Time.deltaTime;
            if (m_BlastTimer <= 0f) { m_BlastTimer = idleBlastInterval * Random.Range(0.8f, 1.25f); Sfx.PlayNet("fog_horn", SoundPos); }
        }
    }
}
