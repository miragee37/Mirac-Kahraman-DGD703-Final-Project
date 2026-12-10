// [M3] Kazma (GDD ilke A: kaya düşmesi → bodrumdan KAZMA → kayayı kır). LMB sallar; kaya düşmesi kayasına her isabet 1 vuruş
// (Rockfall.hitsToBreak). Statik kaya/zemine vurunca yalnız yerel "tink" sesi.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Items
{
    public class Pickaxe : SwingTool
    {
        public override ToolType Type => ToolType.Pickaxe;
        public override string UseHint => Loc.T("it.pickUse");
        public override bool BreaksRock => true;

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(displayName) || displayName == "Alet") displayName = "Kazma";
        }

        protected override bool OnStaticImpactOwner(PlayerController owner, RaycastHit hit, Vector3 origin, Vector3 dir)
        {
            Sfx.Play("pick_hit_rock", hit.point, 0.6f);
            return false;
        }
    }
}
