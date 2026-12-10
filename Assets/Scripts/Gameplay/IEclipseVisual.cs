// Split from EclipseManager.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.AI;
using Fener.Core;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>[M5] Tutulma görseli (sanat): 0 = normal ay, 1 = zifiri. EclipseManager her istemcide yumuşatılmış değeri verir.</summary>
    public interface IEclipseVisual { void SetAmount(float amount01); }
}
