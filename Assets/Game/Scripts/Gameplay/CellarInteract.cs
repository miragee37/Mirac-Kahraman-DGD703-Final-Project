// [M3] Bodrum etkileşim tetiği (kapak / delik = aşağı in / merdiven dibi = yukarı çık). Cellar'a iletir.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public enum CellarSpot : byte { Lid = 0, Hole = 1, LadderBottom = 2 }

    public class CellarInteract : MonoBehaviour, IInteractable
    {
        [SerializeField] Cellar cellar;
        [SerializeField] CellarSpot spot;

        public CellarSpot Spot => spot;
        Cellar C => cellar != null ? cellar : (cellar = GetComponentInParent<Cellar>());

        public string GetPrompt(PlayerController viewer) => C != null ? C.PromptFor(spot, viewer) : "";
        public bool CanInteract(PlayerController viewer) => C != null && C.CanUse(spot, viewer);
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { if (C != null) C.UseServer(spot, clientId); }
    }
}
