// Split from IInteractable.cs (one type per file).
using UnityEngine;

namespace Fener.Core
{
    public struct HitInfo
    {
        public Vector3 point;
        public Vector3 direction;   // normalize
        public float force;         // itme büyüklüğü (impulse)
        public ulong attackerClientId;
        public HitKind kind;
    }
}
