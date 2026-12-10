// Split from IInteractable.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>
    /// İsteğe bağlı: basılı tutma başlarken/biterken sunucuya haber almak isteyen etkileşimler
    /// (ör. 2 kişi aynı anda tamir ediyor mu saymak için).
    /// </summary>
    public interface IHoldInteractable : IInteractable
    {
        void OnHoldStartServer(ulong clientId);
        /// <param name="completed">true: süre doldu ve OnInteractServer çağrıldı; false: yarıda bırakıldı.</param>
        void OnHoldEndServer(ulong clientId, bool completed);
    }
}
