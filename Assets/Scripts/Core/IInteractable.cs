// Ortak sözleşmeler (GDD bölüm 10): etkileşim arayüzü, oyun evresi, vurulabilir nesneler.
// PlayerInteractor raycast ile IInteractable arar (collider'ın parent'larında da arar).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>Etkileşim: PlayerInteractor raycast ile bunu arar (collider'ın parent'ında da arar).</summary>
    public interface IInteractable
    {
        /// <summary>"" ise ipucu gösterilmez. Örn: "[E] Yakıt doldur", "[E basılı tut] Tamir et".</summary>
        string GetPrompt(Fener.Player.PlayerController viewer);
        /// <summary>İstemcide (ipucu/girdi için) ve sunucuda (doğrulama için) çağrılabilir.</summary>
        bool CanInteract(Fener.Player.PlayerController viewer);
        /// <summary>0 = anında; &gt;0 = E basılı tutma süresi (sn). Dinamik olabilir (ör. 2 kişi → yarı süre).</summary>
        float HoldDuration { get; }
        /// <summary>SUNUCUDA çağrılır (PlayerInteractor ServerRpc üzerinden).</summary>
        void OnInteractServer(ulong clientId);
    }

}
