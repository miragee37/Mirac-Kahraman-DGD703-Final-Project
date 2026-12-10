// Kulübedeki Vardiya Çanı: host çalınca gece başlar (herkes hazırsa; değilse 6 sn içinde ikinci çalış zorla başlatır).
// Diğer oyuncular çalınca "hazırım" demiş olur. Çan sallanır ve shift_bell sesi herkeste çalar.
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ShiftBell : NetworkBehaviour, IInteractable
    {
        public static ShiftBell Instance { get; private set; }

        [Tooltip("Sallanan çan görseli (isteğe bağlı)")]
        [SerializeField] Transform bellVisual;
        [Tooltip("Sallanma ekseni (yerel)")]
        [SerializeField] Vector3 swingAxis = Vector3.right;
        [Tooltip("Zorla başlatma için ikinci çalışın süresi (sn)")]
        [SerializeField] float forceWindowSeconds = 6f;

        double m_ForceUntil;
        float m_Swing;
        Quaternion m_BellBase = Quaternion.identity;

        void Awake()
        {
            Instance = this;
            if (bellVisual != null) m_BellBase = bellVisual.localRotation;
        }
        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        bool ViewerIsHost(PlayerController v) => v != null && v.OwnerClientId == NetworkManager.ServerClientId;

        public string GetPrompt(PlayerController viewer)
        {
            var nm = NightManager.Instance;
            if (viewer == null || viewer.IsGhost || nm == null) return "";
            if (nm.Phase != GamePhase.Hub) return Loc.T(nm.IsNight ? "bell.during" : "bell.name");
            if (CabinTutorial.BlocksNight) return Loc.T(ViewerIsHost(viewer) ? "ctut.bellBlockedHost" : "ctut.bellBlocked"); // [EĞİTİM]
            if (ViewerIsHost(viewer))
            {
                if (nm.AllReady || nm.PlayerCount <= 1) return Loc.F("bell.start", nm.NightNumber);
                return Loc.F("bell.force", nm.ReadyCount, nm.PlayerCount);
            }
            return Loc.T(nm.IsReady(viewer.OwnerClientId) ? "bell.waitHost" : "bell.imReady");
        }

        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && NightManager.Instance != null && NightManager.Instance.Phase == GamePhase.Hub;
        public float HoldDuration => 0f;

        public void OnInteractServer(ulong clientId)
        {
            var nm = NightManager.Instance;
            if (nm == null || nm.Phase != GamePhase.Hub) return;
            Sfx.PlayNet("shift_bell", transform.position);
            RingFxRpc();
            // [EĞİTİM] eğitim sürerken çan gece başlatmaz / hazır saymaz
            if (CabinTutorial.BlocksNight) { nm.ToastToClient(clientId, Loc.Pack(clientId == NetworkManager.ServerClientId ? "ctut.bellBlockedHost" : "ctut.bellBlocked"), ToastKind.Info); return; }
            if (clientId == NetworkManager.ServerClientId)
            {
                double now = NetworkManager.ServerTime.Time;
                bool force = now <= m_ForceUntil;
                if (nm.StartNightServer(force)) return;
                m_ForceUntil = now + forceWindowSeconds;
                nm.ToastToClient(clientId, Loc.Pack("toast.bellNotReady", nm.ReadyCount, nm.PlayerCount), ToastKind.Warning);
            }
            else
            {
                nm.SetReadyServer(clientId, true);
                var p = PlayerController.Get(clientId);
                if (p != null) nm.BroadcastToast(Loc.Pack("toast.playerReady", p.Nickname, nm.ReadyCount, nm.PlayerCount), ToastKind.Info);
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void RingFxRpc() { m_Swing = 1f; }

        void Update()
        {
            if (bellVisual == null || m_Swing <= 0f) return;
            m_Swing = Mathf.Max(0f, m_Swing - Time.deltaTime * 0.6f);
            float a = Mathf.Sin(Time.time * 14f) * 28f * m_Swing;
            bellVisual.localRotation = m_BellBase * Quaternion.AngleAxis(a, swingAxis);
        }
    }
}
