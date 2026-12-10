// Split from SeatRider.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public interface IRideHost
    {
        bool TryGetSeat(ulong clientId, out Vector3 feet, out Quaternion rot);
        void RequestLeave();
        Vector3 DismountPos { get; }
    }
}
