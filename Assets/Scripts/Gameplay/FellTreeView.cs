// [M4] Kesilebilir ağaca bakınca gri bilgi ipucu: "Ağaç. Baltayla kes (3/8)" / "Devrik ağaç. Baltayla odunla (2/6)".
// Etkileşim yok (balta LMB ile keser). Kütüğe bakınca ipucu yok.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FellTreeView : MonoBehaviour, IInteractable
    {
        TreeFelling m_Owner;
        int m_Index;

        public void Bind(TreeFelling owner, int index) { m_Owner = owner; m_Index = index; }

        public string GetPrompt(PlayerController viewer)
        {
            if (m_Owner == null || !m_Owner.IsSpawned) return "";
            if (m_Owner.IsStanding(m_Index))
            {
                int total = m_Owner.StandHits;
                return Loc.F("tree.prompt", total - m_Owner.StandHitsLeft(m_Index), total);
            }
            if (m_Owner.IsFallen(m_Index))
            {
                int total = m_Owner.LogHits;
                return Loc.F("tree.logPrompt", total - m_Owner.LogHitsLeft(m_Index), total);
            }
            return "";
        }

        public bool CanInteract(PlayerController viewer) => false;
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { }
    }
}
