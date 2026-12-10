// [M5 kod] Telsiz [E] tetiği (EclipseSystems altında çocuk; SosDirector çalışma anında sanatın "RadioUse" noktasına taşır).
// Çalarken [E basılı tut] 2.5 sn "Telsizi dinle" → SosDirector.AnswerServer. Sessizken yalnız kuru bir not gösterir.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public class RadioSet : MonoBehaviour, IInteractable
    {
        SosDirector m_Sos;
        SosDirector Sos { get { if (m_Sos == null) m_Sos = GetComponentInParent<SosDirector>(); return m_Sos; } }

        public string GetPrompt(PlayerController viewer)
        {
            var s = Sos;
            if (viewer == null || viewer.IsGhost || s == null || !s.IsSpawned) return "";
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsNight) return Loc.T("ecl.radio.day");
            switch (s.Phase)
            {
                case SosPhase.Ringing: return Loc.T("ecl.radio.listen");
                case SosPhase.Hunt: return Loc.T("ecl.radio.hunt");
                default: return Loc.T("ecl.radio.idle");
            }
        }

        public bool CanInteract(PlayerController viewer)
        {
            var s = Sos;
            return viewer != null && !viewer.IsGhost && s != null && s.IsSpawned && s.IsRinging;
        }

        public float HoldDuration => Sos != null ? Sos.AnswerHold : 2.5f;

        public void OnInteractServer(ulong clientId)
        {
            var s = Sos;
            if (s != null) s.AnswerServer(clientId);
        }
    }
}
