// Split from IslandAnchors.cs (one type per file).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Deniz feneri modelinin ölçüleri (prefab yerel uzayı, pivot = kule tabanının ortası, zemin y=0, kapı -Z yönünde).</summary>
    public static class LighthouseSpec
    {
        public const float PlinthHeight = 0.4f;
        public const float PlinthRadius = 5.3f;
        public const float TowerBaseRadius = 4.0f;
        public const float TowerTopRadius = 3.2f;
        public const float WallThickness = 0.4f;
        public const float TowerTop = 21.0f;
        public const float DeckTop = 21.3f;          // lamba odası zemini / balkon zemini (yerel)
        public const float DeckRadius = 4.65f;
        public const float RailRadius = 4.45f;
        public const float RailHeight = 1.1f;
        public const float LampRoomRadius = 2.95f;
        public const float LampRoomParapet = 1.0f;   // alt metal duvar yüksekliği (deck üstünde)
        public const float LampRoomGlassTop = 3.3f;  // cam üst kenarı (deck üstünde)
        public const float LensCenterHeight = 23.0f; // mercek merkezi (yerel)
        public const float ColumnRadius = 0.5f;
        public const float StairInner = 0.62f;
        public const float StairOuter = 2.45f;
        public const float StairTurns = 4.5f;
        public const float StairStartAngle = -60f;   // derece, XZ düzleminde (0 = +X, 90 = +Z)
        public const float StairHoleSpan = 186f;     // döşemedeki merdiven boşluğu açısı ([LEFTOVERS] 172 → 186: boşluk başında kafa payı ≈ 2.1 m)
        public const float DoorWidth = 1.5f;
        public const float DoorHeight = 2.5f;
        public const int TowerSides = 16;
        public const int LampRoomSides = 12;
        public static float StairEndAngle => StairStartAngle + StairTurns * 360f;
        public static float StairRise => DeckTop - PlinthHeight;
    }
}
