// [M3] Balta. Gece 3'te ağaç kesmek için; şimdilik ağaca vurunca tok "tonk" + vurana küçük sarsıntı (kesme yok).
// Gece 3 kodu için kanca: SUNUCUDA her ağaç vuruşunda static AxeHitServer olayı + geçersiz kılınabilir OnAxeHit(target, point).
using System;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Items
{
    public class Axe : SwingTool
    {
        /// <summary>SUNUCU: balta bir ağaca vurdu (balta, ağaç kökü, isabet noktası). Gece 3 ağaç kesme buradan sayar.</summary>
        public static event Action<Axe, GameObject, Vector3> AxeHitServer;
        /// <summary>Test/istatistik: sunucuda sayılan ağaç vuruşu.</summary>
        public static int TreeHitsServer;

        public override ToolType Type => ToolType.Axe;
        public override string UseHint => Loc.T("it.axeUse");

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(displayName) || displayName == "Alet") displayName = "Balta";
        }

        /// <summary>Collider bir ağaca mı ait (Nature/Trees altındaki PineTree_* / DeadTree_*)?</summary>
        public static GameObject TreeRoot(Collider c)
        {
            if (c == null) return null;
            Transform t = c.transform;
            for (int i = 0; i < 5 && t != null; i++, t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("PineTree") || n.StartsWith("DeadTree") || n.StartsWith("Tree_")) return t.gameObject;
            }
            return null;
        }

        protected override bool OnStaticImpactOwner(PlayerController owner, RaycastHit hit, Vector3 origin, Vector3 dir)
        {
            if (TreeRoot(hit.collider) == null) { Sfx.Play("axe_thunk", hit.point, 0.45f, 1.25f); return false; }
            MarkTreeImpact();
            if (owner.Look != null) owner.Look.AddShake(0.2f);
            SendUse(ActTree, origin, dir, null, hit.point);
            return true;
        }

        static readonly Collider[] s_Buf = new Collider[12];

        protected override void OnTreeHitServer(PlayerController holder, Vector3 point)
        {
            GameObject tree = null;
            int n = Physics.OverlapSphereNonAlloc(point, 0.45f, s_Buf, (1 << Layers.Default) | (1 << Layers.Environment), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n && tree == null; i++) tree = TreeRoot(s_Buf[i]);
            if (tree == null) return;
            TreeHitsServer++;
            Sfx.PlayNet("axe_thunk", point);
            try { OnAxeHit(tree, point); } catch (Exception e) { Debug.LogException(e); }
            try { AxeHitServer?.Invoke(this, tree, point); } catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>SUNUCU: ağaç vuruşu kancası (Gece 3: kesme sayacı / devirme buraya).</summary>
        protected virtual void OnAxeHit(GameObject target, Vector3 point) { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AxeHitServer = null; TreeHitsServer = 0; }
    }
}
