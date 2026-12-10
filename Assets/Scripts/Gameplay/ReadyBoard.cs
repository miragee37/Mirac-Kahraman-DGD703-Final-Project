// Kulübedeki Hazırlık Panosu: [E] ile "Hazırım / Hazır değilim" arasında geçiş. Pano üstündeki pul/ışıklar hazır sayısını gösterir.
// Host çanı çalınca herkes hazırsa gece başlar (host her zaman zorla başlatabilir).
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ReadyBoard : NetworkBehaviour, IInteractable
    {
        public static ReadyBoard Instance { get; private set; }

        [Tooltip("Hazır oyuncu başına yanan işaretler (pul, lamba...). Sırayla açılır, isteğe bağlı.")]
        [SerializeField] GameObject[] readyMarkers;

        void Awake() { Instance = this; }
        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public string GetPrompt(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            if (viewer == null || viewer.IsGhost || nm == null || nm.Phase != GamePhase.Hub) return "";
            string count = Loc.F("rb.count", nm.ReadyCount, nm.PlayerCount);
            if (viewer.OwnerClientId == NetworkManager.ServerClientId) return Loc.F("rb.host", count);
            return nm.IsReady(viewer.OwnerClientId) ? Loc.F("rb.notReady", count) : Loc.F("rb.ready", count);
        }

        public bool CanInteract(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            return viewer != null && !viewer.IsGhost && nm != null && nm.Phase == GamePhase.Hub && viewer.OwnerClientId != NetworkManager.ServerClientId;
        }

        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            var nm = NightManager.Instance;
            if (nm == null) return;
            bool now = !nm.IsReady(clientId);
            nm.SetReadyServer(clientId, now);
            Sfx.PlayNet("ui_stamp", transform.position);
        }

        void Update()
        {
            if (readyMarkers == null || readyMarkers.Length == 0) return;
            var nm = NightManager.Instance;
            int n = nm != null && nm.Phase == GamePhase.Hub ? nm.ReadyCount : 0;
            for (int i = 0; i < readyMarkers.Length; i++) if (readyMarkers[i] != null && readyMarkers[i].activeSelf != (i < n)) readyMarkers[i].SetActive(i < n);
        }
    }
}
