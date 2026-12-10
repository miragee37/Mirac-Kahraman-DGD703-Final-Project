// Kulübedeki Dükkân Panosu: [E] → UI dükkân panelini açar (GameplayEvents.OnShopOpenRequested). Satın alma sunucuda doğrulanır:
// sadece kulübe evresinde, takım kasası yetiyorsa, daha önce alınmamışsa. Yükseltmeler takım ortaktır ve koşu boyunca kalır.
using System;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Shop : NetworkBehaviour, IInteractable
    {
        public static Shop Instance { get; private set; }

        [Serializable]
        public class Offer
        {
            [Tooltip("Yükseltme")] public UpgradeType upgrade;
            [Tooltip("Fiyat (akçe)")] public int price;
        }

        [Tooltip("Satılan yükseltmeler ve fiyatları")]
        [SerializeField] Offer[] offers = DefaultOffers();
        [Tooltip("Satın alma sadece kulübe evresinde mi?")]
        [SerializeField] bool onlyInHub = true;

        public Offer[] Offers => offers;

        public static Offer[] DefaultOffers()
        {
            var a = new Offer[UpgradeCatalog.Count];
            for (int i = 0; i < a.Length; i++) a[i] = new Offer { upgrade = (UpgradeType)i, price = UpgradeCatalog.DefaultPrice((UpgradeType)i) };
            return a;
        }

        void Awake() { Instance = this; }
        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public int PriceOf(UpgradeType u)
        {
            if (offers != null) foreach (var o in offers) if (o != null && o.upgrade == u) return o.price;
            return UpgradeCatalog.DefaultPrice(u);
        }

        public bool IsOwned(UpgradeType u) => NightManager.Instance != null && NightManager.Instance.HasUpgrade(u);

        /// <summary>UI: bu yükseltme şu an alınabilir mi? reason = Türkçe sebep.</summary>
        public bool CanBuy(UpgradeType u, out string reason)
        {
            var nm = NightManager.Instance;
            if (nm == null) { reason = Loc.T("shop.closed"); return false; }
            if (IsOwned(u)) { reason = Loc.T("shop.owned"); return false; }
            if (onlyInHub && nm.Phase != GamePhase.Hub) { reason = Loc.T("shop.hubOnly"); return false; }
            int price = PriceOf(u);
            if (nm.TeamMoney < price) { reason = Loc.F("shop.noMoney", nm.TeamMoney, price); return false; }
            reason = "";
            return true;
        }

        /// <summary>Alınabilecek en ucuz yükseltmenin indeksi (-1 = yok).</summary>
        public int CheapestAffordable(int money)
        {
            int best = -1, bp = int.MaxValue;
            if (offers == null) return -1;
            for (int i = 0; i < offers.Length; i++)
            {
                var o = offers[i];
                if (o == null || IsOwned(o.upgrade) || o.price > money) continue;
                if (o.price < bp) { bp = o.price; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            var nm = NightManager.Instance;
            int money = nm != null ? nm.TeamMoney : 0;
            return Loc.F("shop.prompt", money);
        }
        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost;
        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            Sfx.PlayNet("ui_paper", transform.position);
            OpenRpc(RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void OpenRpc(RpcParams rp) => GameplayEvents.RaiseShopOpen(this);

        // ---------------------------------------------------------------- satın alma
        /// <summary>İstemci (UI): satın alma isteği. Sonuç GameplayEvents.OnPurchaseResult ile gelir.</summary>
        public void RequestPurchase(UpgradeType u) { if (IsSpawned) PurchaseRpc((byte)u); }

        [Rpc(SendTo.Server)]
        void PurchaseRpc(byte u, RpcParams rp = default) => PurchaseServer((UpgradeType)u, rp.Receive.SenderClientId);

        /// <summary>SUNUCU: satın al (doğrulamalı).</summary>
        public bool PurchaseServer(UpgradeType u, ulong buyer)
        {
            if (!IsServer) return false;
            var nm = NightManager.Instance;
            bool ok = CanBuy(u, out string reason);
            if (ok && nm != null && nm.TrySpendServer(PriceOf(u)))
            {
                nm.AddUpgradeServer(u);
                var p = PlayerController.Get(buyer);
                string who = p != null ? p.Nickname : null;
                nm.BroadcastToast(Loc.Pack("toast.bought", who ?? Loc.K("toast.someone"), Loc.K(UpgradeCatalog.Key(u))), ToastKind.Good);
                Sfx.PlayNet("purchase", transform.position);
                reason = Loc.F("shop.boughtSelf", UpgradeCatalog.Name(u));
            }
            else ok = false;
            if (IsSpawned) ResultRpc((byte)u, ok, reason ?? "", RpcTarget.Single(buyer, RpcTargetUse.Temp));
            return ok;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ResultRpc(byte u, bool ok, string message, RpcParams rp)
        {
            if (!ok) Sfx.PlayUI("ui_click");
            GameplayEvents.RaisePurchaseResult((UpgradeType)u, ok, message);
        }
    }
}
