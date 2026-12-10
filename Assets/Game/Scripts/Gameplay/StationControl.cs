// [M4] Kurulum kontrol tetiği (genel): jeneratör ipi/hunisi, fişek sandığı/fünyesi, boru eklemi, ray arabası sapları, kızak.
// Tetik collider'ı (Interactable katmanı) bu bileşeni taşır; asıl mantık "host" (IStationControlHost) bileşenindedir, rol numarasıyla ayrılır.
// Host.ControlEnabled(role) false iken collider YEREL olarak kapanır (başka tetikleri gölgelemesin).
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public interface IStationControlHost
    {
        bool ControlEnabled(int role);
        string ControlPrompt(int role, PlayerController viewer);
        bool ControlCan(int role, PlayerController viewer);
        /// <summary>0 = anında; &gt;0 basılı tutma (sn). Sürekli tutmalar için büyük değer (600).</summary>
        float ControlHold(int role, PlayerController viewer);
        /// <summary>SUNUCU: süre doldu / anında etkileşim.</summary>
        void ControlInteractServer(int role, ulong clientId);
        /// <summary>SUNUCU: basılı tutma başladı (on) / bitti.</summary>
        void ControlHoldServer(int role, ulong clientId, bool on);
    }

    public class StationControl : MonoBehaviour, IHoldInteractable
    {
        [SerializeField] MonoBehaviour host;
        [SerializeField] int role;
        Collider m_Col;
        IStationControlHost m_Host;

        public int Role => role;
        IStationControlHost Host => m_Host ?? (m_Host = host as IStationControlHost);

        void Awake() { m_Col = GetComponent<Collider>(); }

        void Update()
        {
            var h = Host;
            if (m_Col == null || h == null) return;
            bool on = h.ControlEnabled(role);
            if (m_Col.enabled != on) m_Col.enabled = on;
        }

        public string GetPrompt(PlayerController viewer)
        {
            var h = Host;
            if (h == null || viewer == null || viewer.IsGhost || !h.ControlEnabled(role)) return "";
            return h.ControlPrompt(role, viewer);
        }

        public bool CanInteract(PlayerController viewer)
        {
            var h = Host;
            return h != null && viewer != null && !viewer.IsGhost && h.ControlEnabled(role) && h.ControlCan(role, viewer);
        }

        public float HoldDuration { get { var h = Host; return h != null ? h.ControlHold(role, PlayerController.Local) : 0f; } }

        public void OnInteractServer(ulong clientId) { var h = Host; if (h != null) h.ControlInteractServer(role, clientId); }
        public void OnHoldStartServer(ulong clientId) { var h = Host; if (h != null) h.ControlHoldServer(role, clientId, true); }
        public void OnHoldEndServer(ulong clientId, bool completed) { var h = Host; if (h != null) h.ControlHoldServer(role, clientId, false); }
    }
}
