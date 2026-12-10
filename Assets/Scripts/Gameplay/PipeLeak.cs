// Arıza: Boru Sızıntısı (kule dibi). İngiliz anahtarı elindeyken 3 sn, anahtarsız 8 sn. Yakıt 2 kat hızlı akar,
// yerde kaygan yakıt birikintisi oluşur (SlipperyZone; atanmazsa otomatik oluşturulur).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class PipeLeak : Breakdown
    {
        [Tooltip("Kaygan yakıt birikintisi (arıza varken açılır). Boşsa otomatik oluşturulur.")]
        [SerializeField] SlipperyZone puddle;
        [Tooltip("Otomatik birikinti için konum ofseti (yerel)")]
        [SerializeField] Vector3 puddleOffset = new Vector3(0f, 0f, -1.6f);
        [Tooltip("Otomatik birikinti yarıçapı (m)")]
        [SerializeField] float puddleRadius = 2.4f;

        public override BreakdownType Type => BreakdownType.PipeLeak;
        public override string ObjectiveText => Loc.F("bd.objPipe", string.IsNullOrEmpty(locationName) ? Loc.T("loc.towerBase") : Loc.Name(locationName));
        protected override string RepairVerb => Loc.T("bd.verbPipe");
        public SlipperyZone Puddle => puddle;

        public override float RepairSecondsFor(PlayerController holder)
        {
            var b = GameBalance.Current;
            bool wrench = holder != null && holder.Inventory != null && holder.Inventory.HasEquipped<Wrench>();
            return wrench ? b.repairLeakWithWrenchSeconds : b.repairLeakSeconds;
        }

        protected override string ExtraHint(PlayerController viewer)
        {
            if (viewer == null || viewer.Inventory == null || viewer.Inventory.HasEquipped<Wrench>()) return "";
            return Loc.T(viewer.Inventory.HasTool<Wrench>() ? "bd.pipeHasWrench" : "bd.pipeNoWrench");
        }

        protected override void Awake()
        {
            // [v0.13 ses] tamir tiki: vana mili gıcırtısı + anahtar cırcırı; bitiş: fışırtı söner
            if (repairTickSfx == "wrench_tighten" || repairTickSfx == "valve_squeak" || string.IsNullOrEmpty(repairTickSfx)) repairTickSfx = "valve_turn";
            if (repairDoneSfx == "wrench_tighten" || string.IsNullOrEmpty(repairDoneSfx)) repairDoneSfx = "leak_fixed";
            if (puddle == null)
            {
                var go = new GameObject("FuelPuddle (auto)");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = puddleOffset;
                puddle = go.AddComponent<SlipperyZone>();
                puddle.Radius = puddleRadius;
            }
            puddle.gameObject.SetActive(false);
            base.Awake();
        }

        protected override void ApplyVisuals(bool broken)
        {
            base.ApplyVisuals(broken);
            if (puddle != null) puddle.gameObject.SetActive(broken);
        }
    }
}
