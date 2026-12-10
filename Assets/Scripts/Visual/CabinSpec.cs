// Split from IslandAnchors.cs (one type per file).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Bekçi kulübesi ölçüleri (pivot = temel tabanının ortası; kapı -Z yönünde; iç zemin yerel y = FloorHeight).</summary>
    public static class CabinSpec
    {
        public const float FloorHeight = 0.5f;
        public const float Width = 9.0f;   // X
        public const float Depth = 7.0f;   // Z
        public const float WallHeight = 3.0f;
        public const float WallThickness = 0.2f;
        public const float DoorWidth = 1.3f;
        public const float DoorHeight = 2.2f;
        public const float DoorX = 0f;
        public const float RoofPitchDeg = 36f;
        public const float PorchDepth = 1.9f;
        public const float PorchHalfWidth = 2.7f;
    }
}
