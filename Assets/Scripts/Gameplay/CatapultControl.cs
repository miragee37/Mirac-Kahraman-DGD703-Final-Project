// [M2] Varil mancınığı kontrol tetiği (sepet / nişan çarkının iki yarısı / gerginlik mandalı / atış ipi). Bkz. BarrelCatapult.cs.
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[M2] Mancınık kontrol tetiği (sepet / nişan çarkının iki yarısı / gerginlik mandalı / atış ipi). StationSystems altında.</summary>
    public class CatapultControl : MonoBehaviour, IHoldInteractable
    {
        public enum Role { Seat = 0, AimRight = 1, AimLeft = 2, Power = 3, Release = 4 }
        [SerializeField] Role role;
        [SerializeField] BarrelCatapult catapult;

        public Role ControlRole => role;
        bool Aim => role == Role.AimLeft || role == Role.AimRight;

        static FuelContainer Held(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<FuelContainer>() : null;
        }

        public string GetPrompt(PlayerController viewer)
        {
            var c = catapult;
            if (viewer == null || viewer.IsGhost || c == null || !c.IsComplete) return "";
            switch (role)
            {
                case Role.Seat:
                {
                    var h = Held(viewer);
                    if (c.HasRider)
                    {
                        var r = c.Rider;
                        if (r == viewer) return Loc.T("cat.riderSelf");
                        return Loc.F("cat.riderOther", r != null ? r.Nickname : Loc.T("toast.someone"));
                    }
                    if (c.IsLoaded) return h != null ? Loc.T("cat.seatFull") : Loc.T("cat.unload");
                    if (h == null)
                    {
                        if (CanBoard(viewer)) return Loc.T("cat.board");
                        // [v0.15.1] elde büyük (cebe girmeyen) eşya: neden binemediğini söyle (eskiden "varil koy" yazıyordu)
                        return viewer.Carry != null && viewer.Carry.IsCarrying ? Loc.T("cat.handsFull") : Loc.T("cat.seatEmpty");
                    }
                    if (h.IsEmpty) return Loc.T("intake.empty");
                    return Loc.F("cat.load", h.Grabbable.LocalizedName, Mathf.CeilToInt(h.Fuel));
                }
                case Role.AimRight:
                case Role.AimLeft:
                    return Loc.T("p.holdE") + " " + Loc.F(role == Role.AimRight ? "cat.aimRight" : "cat.aimLeft", c.Aim.ToString("+0;-0;0", Loc.Culture));
                case Role.Power:
                    return Loc.F("cat.power", Pips(c.Power), c.Power, BarrelCatapult.PowerMax);
                case Role.Release:
                    if (c.IsFiring) return "";
                    if (c.HasRider)
                    {
                        var r = c.Rider;
                        return Loc.F("cat.fireRider", r != null ? r.Nickname : Loc.T("toast.someone"), c.Aim.ToString("+0;-0;0", Loc.Culture), c.Power);
                    }
                    return c.IsLoaded ? Loc.F("cat.fire", c.Aim.ToString("+0;-0;0", Loc.Culture), c.Power) : Loc.T("cat.fireEmpty");
            }
            return "";
        }

        /// <summary>[M2] Eli boş, ayakta, başka bir durumda olmayan oyuncu sepete oturabilir.</summary>
        bool CanBoard(PlayerController p)
        {
            var c = catapult;
            if (p == null || c == null || p.IsGhost || p.IsSeated || c.IsLoaded || c.HasRider || c.IsFiring) return false;
            if (p.Ragdoll != null && p.Ragdoll.IsDown) return false;
            if (p.Carry != null && p.Carry.IsCarrying && !HoldsDrawnPocketItem(p)) return false;
            if (p.IsOwner && Fener.UI.PhotoMode.SelfieActive) return false;
            return true;
        }

        /// <summary>[v0.15.1] Eldeki eşya cepten çekilmiş küçük eşya mı (dal/odun/değerli…)? Binince sunucu çantaya geri koyar
        /// (BarrelCatapult.BoardServer / Zipline.BoardSlingServer). Playground'da malzeme alınca hep elde kalıyor ve biniş kilitleniyordu.</summary>
        public static bool HoldsDrawnPocketItem(PlayerController p)
        {
            if (p == null || p.Carry == null || p.Inventory == null) return false;
            var held = p.Carry.HeldItem;
            return held != null && p.Inventory.DrawnItem == held;
        }

        static string Pips(int n) { var s = ""; for (int i = 1; i <= BarrelCatapult.PowerMax; i++) s += i <= n ? "●" : "○"; return s; }

        public bool CanInteract(PlayerController viewer)
        {
            var c = catapult;
            if (viewer == null || viewer.IsGhost || c == null || !c.IsComplete || c.IsFiring) return false;
            switch (role)
            {
                case Role.Seat:
                {
                    var h = Held(viewer);
                    if (c.HasRider) return false;
                    if (c.IsLoaded) return h == null && (viewer.Carry == null || !viewer.Carry.IsCarrying);
                    if (h == null) return CanBoard(viewer);
                    return !h.IsEmpty;
                }
                case Role.Release: return c.IsLoaded || c.HasRider;
                default: return true;
            }
        }

        public float HoldDuration => Aim ? 600f : 0f;

        public void OnInteractServer(ulong clientId)
        {
            var c = catapult;
            if (c == null) return;
            var p = PlayerController.Get(clientId);
            switch (role)
            {
                case Role.Seat:
                    if (c.HasRider) break;
                    if (c.IsLoaded) c.UnloadServer(clientId);
                    else { var h = Held(p); if (h != null) c.LoadServer(h, clientId); else c.BoardServer(clientId); }
                    break;
                case Role.Power: c.CyclePowerServer(); break;
                case Role.Release: c.FireServer(clientId); break;
            }
        }

        public void OnHoldStartServer(ulong clientId) { if (Aim && catapult != null) catapult.HoldAimServer(clientId, role == Role.AimRight ? 1 : -1, true); }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (Aim && catapult != null) catapult.HoldAimServer(clientId, 0, false); }
    }
}
