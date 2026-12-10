// Split from Grabbable.cs (one type per file).
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Items
{
    /// <summary>Etkileşim ipucuna ek bilgi ekleyen bileşenler (ör. "(45$)", "(Yakıt: 25)").</summary>
    public interface IItemDescriber
    {
        string DescribeForPrompt();
    }
}
