// [BLOK1] HandCartHandle kendi dosyasında: Unity MonoBehaviour'u dosya adıyla eşleştirir; HandCart.cs içindeyken prefab'da
// script referansı 'missing' kalıyordu → sap tetiğinde IInteractable yoktu, etkileşim ışını filtreliyordu.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[LEFTOVERS] Yük arabası sapı: [E] tut/bırak (devrikse doğrult).</summary>
    public class HandCartHandle : MonoBehaviour, IInteractable
    {
        [SerializeField] int handle;
        [SerializeField] HandCart cart;
        HandCart Cart => cart != null ? cart : (cart = GetComponentInParent<HandCart>());
        public string GetPrompt(PlayerController viewer) => Cart != null ? Cart.HandlePrompt(handle, viewer) : "";
        public bool CanInteract(PlayerController viewer) => Cart != null && Cart.HandleCan(handle, viewer);
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { if (Cart != null) Cart.HandleInteractServer(handle, clientId); }
    }
}
