// [EĞİTİM] Yeniden kullanılabilir eğitim nesneleri (CabinTutorial ağ nesnesinin çocukları; durum CabinTutorial'ın NetworkVariable'larında).
// TrainingValve: arıza tamiri provası — [E basılı tut], iki kişi hızlı, ilerleme yarıda kalmaz (Breakdown ile aynı his; gerçek arıza
//   listesine / EventDirector'a / BreakdownDirector'a girmez, gece şartı yok).
// TrainingStake: kurulum provası — elde doğru StationPartItem (varsayılan kısa boru) ile [E basılı tut] 2 sn → parça tüketilir,
//   "Empty" kapanır "Installed" açılır (InstallPoint ile aynı his; StationManager'a sayılmaz).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class TrainingValve : MonoBehaviour, IHoldInteractable
    {
        [Tooltip("Arızalıyken açılan objeler (sızıntı efekti)")]
        [SerializeField] GameObject[] brokenVisuals;
        [Tooltip("Etkileşim tetiği (arıza yokken kapalı)")]
        [SerializeField] Collider interactCollider;

        CabinTutorial m_Owner;
        CabinTutorial Owner => m_Owner != null ? m_Owner : (m_Owner = GetComponentInParent<CabinTutorial>());
        bool Broken => Owner != null && Owner.ValveBroken;
        bool m_Applied, m_Last;

        void Update()
        {
            bool b = Broken;
            if (m_Applied && b == m_Last) return;
            m_Applied = true; m_Last = b;
            if (interactCollider != null) interactCollider.enabled = b;
            if (brokenVisuals != null) foreach (var g in brokenVisuals) if (g != null && g.activeSelf != b) g.SetActive(b);
        }

        public string GetPrompt(PlayerController viewer)
        {
            if (!Broken || viewer == null) return "";
            if (viewer.IsGhost) return "";
            float pr = Owner.ValveProgress01;
            string pct = pr > 0.01f ? (Loc.IsTurkish ? $" (%{Mathf.RoundToInt(pr * 100f)})" : $" ({Mathf.RoundToInt(pr * 100f)}%)") : "";
            string help = Owner.ValveHolderCount == 1 ? Loc.T("bd.help") : "";
            return $"{Loc.T("p.holdE")} {Loc.T("ctut.valve.verb")}{pct}{help}";
        }

        public bool CanInteract(PlayerController viewer) => Broken && viewer != null && !viewer.IsGhost;

        public float HoldDuration
        {
            get
            {
                var o = Owner;
                if (o == null) return 4f;
                bool localCounted = false;
                var local = PlayerController.Local;
                if (local != null && local.Interactor != null && local.Interactor.IsHoldingInteract && ReferenceEquals(local.Interactor.CurrentInteractable, this)) localCounted = true;
                int expected = Mathf.Max(1, o.ValveHolderCount + (localCounted ? 0 : 1));
                float rate = 1f / Mathf.Max(0.5f, o.ValveRepairSeconds) * (expected >= 2 ? o.TwoPersonSpeedMultiplier : 1f);
                return Mathf.Max(0.3f, (1f - o.ValveProgress01) / rate);
            }
        }

        public void OnHoldStartServer(ulong clientId) { if (Owner != null) Owner.ValveHoldStartServer(clientId); }
        public void OnHoldEndServer(ulong clientId, bool completed) { if (Owner != null) Owner.ValveHoldEndServer(clientId); }
        public void OnInteractServer(ulong clientId) { if (Owner != null) Owner.ValveInteractServer(clientId); }
    }

}
