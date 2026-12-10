// Split from IInteractable.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    /// <summary>[POLISH] NetworkObject altında olmayan, sahibin yerelde işlediği etkileşim (ör. bank oturağı).</summary>
    public interface ILocalInteractable : IInteractable
    {
        void OnInteractLocal(Fener.Player.PlayerController who);
    }
}
