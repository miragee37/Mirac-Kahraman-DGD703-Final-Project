// Split from GhostPowers.cs (one type per file).
using System;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    /// <summary>Ağ üzerinden yayınlanan dünya işaretleri. UI agent OnPing ile ikon çizer.</summary>
    public static class PingSystem
    {
        /// <summary>Tüm istemcilerde: (dünya konumu, gönderen clientId).</summary>
        public static event Action<Vector3, ulong> OnPing;
        internal static void Raise(Vector3 pos, ulong from) { try { OnPing?.Invoke(pos, from); } catch (Exception e) { Debug.LogException(e); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnPing = null; }
    }
}
