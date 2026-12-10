// Split from GameplayTypes.cs (one type per file).
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[POSTA] Gecenin posta gemisi durumu.</summary>
    public enum MailState : byte { None = 0, Scheduled = 1, Approaching = 2, Passed = 3, Crashed = 4 }
}
