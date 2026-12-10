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
    public class TrainingStake : MonoBehaviour, IInteractable
    {
        [Tooltip("Takılmamışken görünen kök (tebeşir + kazık)")]
        [SerializeField] GameObject emptyRoot;
        [Tooltip("Takılınca açılan kök (kısa boru)")]
        [SerializeField] GameObject installedRoot;
        [Tooltip("Etkileşim tetiği")]
        [SerializeField] Collider interactCollider;
        [SerializeField] float installRadius = 3.5f;
        [SerializeField] float holdSeconds = 2f;

        CabinTutorial m_Owner;
        CabinTutorial Owner => m_Owner != null ? m_Owner : (m_Owner = GetComponentInParent<CabinTutorial>());
        bool m_Applied, m_Last;

        void Update()
        {
            bool done = Owner != null && Owner.StakeDone;
            if (m_Applied && done == m_Last) return;
            m_Applied = true; m_Last = done;
            if (emptyRoot != null && emptyRoot.activeSelf == done) emptyRoot.SetActive(!done);
            if (installedRoot != null && installedRoot.activeSelf != done) installedRoot.SetActive(done);
            if (interactCollider != null) interactCollider.enabled = !done;
        }

        StationPartItem HeldPart(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<StationPartItem>() : null;
        }

        bool InZone(PlayerController p, StationPartItem it)
        {
            Vector3 c = transform.position;
            return FenerUtil.Flat(p.transform.position - c).magnitude <= installRadius + 0.5f && FenerUtil.Flat(it.transform.position - c).magnitude <= installRadius + 1.5f;
        }

        public string GetPrompt(PlayerController viewer)
        {
            var o = Owner;
            if (o == null || viewer == null || viewer.IsGhost || !o.Running || o.StakeDone) return "";
            string need = StationCatalog.PartName(o.TrainingPart);
            var it = HeldPart(viewer);
            if (it == null) return Loc.F("ctut.stake.point", need);
            if (it.Part != o.TrainingPart) return Loc.F("st.wrongPart", need);
            return Loc.T("p.holdE") + " " + Loc.F("st.install", need);
        }

        public bool CanInteract(PlayerController viewer)
        {
            var o = Owner;
            if (o == null || !o.InstallActive || viewer == null || viewer.IsGhost) return false;
            var it = HeldPart(viewer);
            return it != null && it.Part == o.TrainingPart && InZone(viewer, it);
        }

        public float HoldDuration => holdSeconds;

        public void OnInteractServer(ulong clientId)
        {
            var o = Owner;
            if (o == null || !o.InstallActive) return;
            var p = PlayerController.Get(clientId);
            var it = HeldPart(p);
            if (it == null || it.Part != o.TrainingPart || !InZone(p, it)) return;
            o.StakeInstalledServer(clientId, it);
        }
    }
}
