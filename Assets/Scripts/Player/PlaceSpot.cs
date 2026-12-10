// Split from PlaceAssist.cs (one type per file).
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    public struct PlaceSpot
    {
        public PlaceKind kind;
        public NetworkObject target;
        /// <summary>Eşyanın kütle merkezinin varacağı nokta (dünya).</summary>
        public Vector3 point;
        public Quaternion rot;
        public Transform follow;
        /// <summary>Gösterge halkasının zemini (dünya y) ve yarıçapı.</summary>
        public float floorY, ringRadius;
        public bool Valid => kind != PlaceKind.None && target != null;
    }
}
