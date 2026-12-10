// Split from StationControl.cs (one type per file).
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
}
