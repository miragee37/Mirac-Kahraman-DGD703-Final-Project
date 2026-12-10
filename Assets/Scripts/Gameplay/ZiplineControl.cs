// [M3] Zipline / sapan kontrol tetiği: tepe kulesinde makara ([E] tutun), sapan torbası ([E] otur), sapan çerçevesi ([E basılı tut] geri çek).
// Bkz. Zipline.cs, ZipRider.cs.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ZiplineControl : MonoBehaviour, IHoldInteractable
    {
        public enum Role { Board = 0, Seat = 1, Pull = 2 }
        [SerializeField] Role role;
        [SerializeField] Zipline zip;

        public Role ControlRole => role;

        static string Pct(float v) { int n = Mathf.RoundToInt(v * 100f); return Loc.IsTurkish ? "%" + n : n + "%"; }
        static string Nick(PlayerController p) => p != null ? p.Nickname : Loc.T("toast.someone");

        public string GetPrompt(PlayerController viewer)
        {
            var z = zip;
            if (viewer == null || viewer.IsGhost || z == null || !z.IsComplete) return "";
            if (viewer.IsOwner) ZipRider.Ensure(viewer);
            switch (role)
            {
                case Role.Board:
                    if (z.HasZipRider) return Loc.F("zip.busy", Nick(z.ZipRider));
                    if (!z.TrolleyDocked) return Loc.T("zip.away");
                    return Loc.T("zip.board");
                case Role.Seat:
                    if (z.HasSlingRider) return z.SlingRiderId == viewer.OwnerClientId ? "" : Loc.F("sling.seatBusy", Nick(z.SlingRider));
                    if (viewer.Carry != null && viewer.Carry.IsCarrying && !CatapultControl.HoldsDrawnPocketItem(viewer)) return Loc.T("sling.handsFull");
                    return Loc.T("sling.seat");
                case Role.Pull:
                    if (z.HasSlingRider && z.SlingRiderId == viewer.OwnerClientId) return "";
                    return Loc.T("p.holdE") + " " + Loc.F(z.HasSlingRider ? "sling.pull" : "sling.pullEmpty", Pct(z.Pull01), Nick(z.SlingRider));
            }
            return "";
        }

        public bool CanInteract(PlayerController viewer)
        {
            var z = zip;
            if (viewer == null || viewer.IsGhost || z == null || !z.IsComplete) return false;
            switch (role)
            {
                case Role.Board: return z.CanBoardZip(viewer);
                case Role.Seat: return z.CanBoardSling(viewer);
                case Role.Pull: return !(z.HasSlingRider && z.SlingRiderId == viewer.OwnerClientId) && (viewer.Ragdoll == null || !viewer.Ragdoll.IsDown);
            }
            return false;
        }

        public float HoldDuration => role == Role.Pull ? 600f : 0f;

        public void OnInteractServer(ulong clientId)
        {
            var z = zip;
            if (z == null) return;
            if (role == Role.Board) z.BoardZipServer(clientId);
            else if (role == Role.Seat) z.BoardSlingServer(clientId);
        }

        public void OnHoldStartServer(ulong clientId) { if (role == Role.Pull && zip != null) zip.HoldPullServer(clientId, true); }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (role == Role.Pull && zip != null) zip.HoldPullServer(clientId, false); }
    }
}
