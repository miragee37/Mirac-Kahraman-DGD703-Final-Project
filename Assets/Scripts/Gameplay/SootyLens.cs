// Arıza: Cam İsli (lamba odası). [E basılı tut] camı sil 4 sn. Arıza sürerken fener ışığı yarı parlaklıkta (menzil de kısalır).
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class SootyLens : Breakdown
    {
        public override BreakdownType Type => BreakdownType.SootyLens;
        public override string ObjectiveText => Loc.F("bd.objLens", string.IsNullOrEmpty(locationName) ? Loc.T("loc.lampRoom") : Loc.Name(locationName));
        protected override string RepairVerb => Loc.T("bd.verbLens");
        public override float RepairSecondsFor(PlayerController holder) => GameBalance.Current.repairGlassSeconds;

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(repairLoopSfx)) repairLoopSfx = "wipe";
            if (repairDoneSfx == "wrench_tighten") repairDoneSfx = "lamp_on";
        }
    }
}
