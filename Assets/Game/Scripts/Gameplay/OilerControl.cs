// [M3] Yağlayıcı haznesi tetiği: elde dolu bidon/varil → [E basılı tut] doldur; değilse seviye bilgisi. Bkz. Oiler.cs.
// Dişli sıkışmışken tetik YEREL olarak kapanır (dişli kolunun tamir tetiğini gölgelemesin).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class OilerControl : MonoBehaviour, IInteractable
    {
        [SerializeField] Oiler oiler;
        Collider m_Col;

        void Awake() { m_Col = GetComponent<Collider>(); }

        void Update()
        {
            if (m_Col == null || oiler == null) return;
            bool on = oiler.IsComplete && !Breakdown.IsTypeActive(BreakdownType.GearJam);
            if (m_Col.enabled != on) m_Col.enabled = on;
        }

        static FuelContainer Held(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<FuelContainer>() : null;
        }

        static string Pct(float v) { int n = Mathf.RoundToInt(v * 100f); return Loc.IsTurkish ? "%" + n : n + "%"; }

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || oiler == null || !oiler.IsComplete) return "";
            var h = Held(viewer);
            if (oiler.Oil01 >= 0.97f) return Loc.T("oil.full");
            if (h == null) return Loc.F("oil.info", Pct(oiler.Oil01));
            if (h.IsEmpty) return Loc.T("intake.empty");
            return Loc.T("p.holdE") + " " + Loc.F("oil.refill", Pct(oiler.Oil01));
        }

        public bool CanInteract(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost || oiler == null || !oiler.IsComplete || oiler.Oil01 >= 0.97f) return false;
            var h = Held(viewer);
            return h != null && !h.IsEmpty;
        }

        public float HoldDuration => 2.2f;

        public void OnInteractServer(ulong clientId)
        {
            if (oiler == null) return;
            var h = Held(PlayerController.Get(clientId));
            if (h != null) oiler.RefillServer(h, clientId);
        }
    }
}
