// [M3] Kaya düşmesi kayasına bakınca gri bilgi ipucu: "Kaya. Kazmayla kır (2/6)". Etkileşim yok (kazma LMB ile kırar).
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class RockfallBoulder : MonoBehaviour, IInteractable
    {
        Rockfall m_Owner;
        int m_Index;

        public void Bind(Rockfall owner, int index) { m_Owner = owner; m_Index = index; }

        public string GetPrompt(PlayerController viewer)
        {
            if (m_Owner == null || !m_Owner.IsIntact(m_Index)) return "";
            int total = m_Owner.HitsToBreak;
            return Loc.F("rock.prompt", total - m_Owner.HitsLeft(m_Index), total);
        }

        public bool CanInteract(PlayerController viewer) => false;
        public float HoldDuration => 0f;
        public void OnInteractServer(ulong clientId) { }
    }
}
