// Kulübede üç değiştirici panosundan biri: [E] → bu öneriye oy ver. Pano adı/açıklaması ModifierSystem önerisinden gelir.
// İsteğe bağlı TextMesh (dünya yazısı) ve "önde" işareti; UI agent kendi görselini de çizebilir.
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ModifierBoard : NetworkBehaviour, IInteractable
    {
        [Tooltip("Hangi öneri (0, 1, 2)")]
        [Range(0, 2)] [SerializeField] int optionIndex;
        [Tooltip("Öneri yokken gizlenecek görsel kök (isteğe bağlı)")]
        [SerializeField] GameObject offerVisualRoot;
        [Tooltip("Önde olan öneride açılan işaret (isteğe bağlı)")]
        [SerializeField] GameObject leadingMarker;
        [Tooltip("Yerel oyuncunun oyu bu panodaysa açılan işaret (isteğe bağlı)")]
        [SerializeField] GameObject myVoteMarker;

        public int OptionIndex { get => optionIndex; set => optionIndex = Mathf.Clamp(value, 0, 2); }
        public ModifierType Offer => ModifierSystem.Instance != null && ModifierSystem.Instance.HasOffer ? ModifierSystem.Instance.GetOffer(optionIndex) : ModifierType.None;
        public string Title => ModifierCatalog.Name(Offer);
        public string Description => ModifierCatalog.Description(Offer);

        public string GetPrompt(PlayerController viewer)
        {
            var ms = ModifierSystem.Instance;
            if (viewer == null || viewer.IsGhost || ms == null || !ms.HasOffer) return "";
            var m = Offer;
            int votes = ms.GetVotes(optionIndex);
            bool mine = ms.GetVoteOf(viewer.OwnerClientId) == optionIndex;
            return mine ? Loc.F("mb.mine", ModifierCatalog.Name(m), votes, ModifierCatalog.Description(m))
                        : Loc.F("mb.vote", ModifierCatalog.Name(m), votes, ModifierCatalog.Description(m));
        }

        public bool CanInteract(PlayerController viewer)
        {
            var ms = ModifierSystem.Instance;
            return viewer != null && !viewer.IsGhost && ms != null && ms.HasOffer && ms.GetVoteOf(viewer.OwnerClientId) != optionIndex;
        }

        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            var ms = ModifierSystem.Instance;
            if (ms != null && ms.VoteServer(clientId, optionIndex)) Sfx.PlayNet("modifier_select", transform.position);
        }

        void Update()
        {
            var ms = ModifierSystem.Instance;
            bool has = ms != null && ms.HasOffer;
            if (offerVisualRoot != null && offerVisualRoot.activeSelf != has) offerVisualRoot.SetActive(has);
            if (leadingMarker != null) { bool lead = has && ms.LeadingIndex == optionIndex && (ms.GetVotes(optionIndex) > 0 || ms.HostPick == optionIndex); if (leadingMarker.activeSelf != lead) leadingMarker.SetActive(lead); }
            if (myVoteMarker != null)
            {
                var local = PlayerController.Local;
                bool mine = has && local != null && ms.GetVoteOf(local.OwnerClientId) == optionIndex;
                if (myVoteMarker.activeSelf != mine) myVoteMarker.SetActive(mine);
            }
        }
    }
}
