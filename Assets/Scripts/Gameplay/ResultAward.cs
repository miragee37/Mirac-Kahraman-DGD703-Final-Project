// Split from ResultData.cs (one type per file).
using System.Collections.Generic;
using Fener.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    /// <summary>Sonuç ekranındaki tek bir komik ödül satırı.</summary>
    public struct ResultAward
    {
        public string title;       // "En Sakar"
        public string playerName;
        public ulong clientId;
        public string valueText;   // "3 eşya kırdı"
    }
}
