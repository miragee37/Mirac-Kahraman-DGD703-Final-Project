// Adadaki önemli noktaların dünya koordinatları (fener, kulübe, iskele, ambar, enkaz...). Oyun kodu ve sahne kurucu
// bu sabitleri kullanır; IslandLayout.Populate binaları tam bu konumlara yerleştirir. Ölçüler metre cinsindendir.
using UnityEngine;

namespace Fener.Visual
{
    public static class IslandAnchors
    {
        // ---- Deniz feneri ----
        public static readonly Vector3 LighthouseBase = new Vector3(0f, IslandShape.PlateauHeight, 70f);
        public static readonly Vector3 LighthouseDoor = LighthouseBase + new Vector3(0f, LighthouseSpec.PlinthHeight, -LighthouseSpec.TowerBaseRadius - 0.6f);
        public static readonly Vector3 LighthouseInterior = LighthouseBase + new Vector3(0f, LighthouseSpec.PlinthHeight, -1.8f);
        public static readonly Vector3 LighthouseTop = LighthouseBase + new Vector3(0f, LighthouseSpec.DeckTop, 0f);          // lamba odası zemini (merkez)
        public static readonly Vector3 LighthouseBeamPivot = LighthouseBase + new Vector3(0f, LighthouseSpec.LensCenterHeight, 0f);
        public static readonly Vector3 LighthouseBalcony = LighthouseBase + new Vector3(0f, LighthouseSpec.DeckTop, -3.7f);
        public static readonly Vector3 LampRoomStairArrival = LighthouseBase + Polar(LighthouseSpec.StairEndAngle + 25f, 1.6f, LighthouseSpec.DeckTop);
        public static readonly Vector3 GearCrankPos = LighthouseBase + Polar(205f, 2.35f, LighthouseSpec.DeckTop);    // Dişli kolu ([LEFTOVERS] 2.05 → 2.35: korkulukla arasında geçit)
        public static readonly Vector3 SpiritBellPos = LighthouseBase + Polar(158f, 2.42f, LighthouseSpec.DeckTop);   // Ruh Çanı ([LEFTOVERS] 2.15 → 2.42: mercek korkuluğuyla arasında ~1 m geçit kalsın)
        public static readonly Vector3 LampGlassPos = LighthouseBeamPivot;                                            // Cam/mercek (silme)
        public static readonly Vector3 FuelIntakePos = LighthouseBase + new Vector3(LighthouseSpec.TowerBaseRadius + 0.05f, 0.0f, -0.4f); // Yakıt ağzı (doğu yüzü, +X'e bakar)
        public static readonly Vector3 PipeLeakPos = LighthouseBase + new Vector3(LighthouseSpec.TowerBaseRadius - 0.2f, 0.0f, 1.9f);     // Boru + vana
        /// <summary>[POLISH] Boru/vana düzeneğinin yönü: yerel +Z kule merkezine (duvara), ön yüz (-Z, çark) dışarı, oyuncuya bakar.</summary>
        public static readonly float PipeLeakYaw = Mathf.Atan2(LighthouseBase.x - PipeLeakPos.x, LighthouseBase.z - PipeLeakPos.z) * Mathf.Rad2Deg;
        public static readonly Vector3 LighthouseSafeZoneCenter = LighthouseBase + new Vector3(0f, 11f, 0f);
        public const float LighthouseSafeZoneRadius = 3.0f;

        // ---- Kulübe (hub) ----
        public static readonly Vector3 CabinBase = new Vector3(0f, IslandShape.CabinPadHeight, -70f);
        public static readonly Vector3 CabinInterior = CabinBase + new Vector3(0f, CabinSpec.FloorHeight, 0.3f);
        public static readonly Vector3 CabinDoor = CabinBase + new Vector3(CabinSpec.DoorX, CabinSpec.FloorHeight, -CabinSpec.Depth * 0.5f - 0.9f); // verandada, kapının önü
        public static readonly Vector3 CabinShopBoard = CabinBase + new Vector3(-1.6f, CabinSpec.FloorHeight, CabinSpec.Depth * 0.5f - 0.22f);   // arka duvar, -Z'ye bakar
        public static readonly Vector3 CabinWardrobe = CabinBase + new Vector3(-CabinSpec.Width * 0.5f + 0.55f, CabinSpec.FloorHeight, -1.4f);  // batı duvarı, +X'e bakar
        public static readonly Vector3 CabinToolShelf = CabinBase + new Vector3(1.6f, CabinSpec.FloorHeight, CabinSpec.Depth * 0.5f - 0.35f);   // aletlik rafı, -Z'ye bakar
        public static readonly Vector3 CabinShiftBell = CabinBase + new Vector3(3.5f, CabinSpec.FloorHeight, -2.5f);                            // Vardiya çanı
        public static readonly Vector3 CabinStove = CabinBase + new Vector3(CabinSpec.Width * 0.5f - 0.75f, CabinSpec.FloorHeight, 1.3f);
        public static readonly Vector3 CabinLogbook = CabinBase + new Vector3(-1.3f, CabinSpec.FloorHeight + 0.78f, 0.2f);                       // Bekçi defteri (masa üstü)
        public static readonly Vector3 CabinSafeZoneCenter = CabinBase + new Vector3(0f, 2f, 0f);
        public static readonly Vector3 CabinSafeZoneSize = new Vector3(CabinSpec.Width, 3.5f, CabinSpec.Depth);
        public static readonly Vector3[] PlayerSpawns =
        {
            CabinBase + new Vector3(-1.5f, CabinSpec.FloorHeight + 0.05f, -1.8f),
            CabinBase + new Vector3(1.5f, CabinSpec.FloorHeight + 0.05f, -1.8f),
            CabinBase + new Vector3(-0.5f, CabinSpec.FloorHeight + 0.05f, -1.2f),
            CabinBase + new Vector3(0.8f, CabinSpec.FloorHeight + 0.05f, -0.6f),
        };

        // ---- İskele ----
        public static readonly Vector3 DockStart = new Vector3(0f, 1.35f, -80.5f);
        public static readonly Vector3 DockEnd = DockStart + new Vector3(0f, 0f, -DockSpec.Length);
        public static readonly Vector3 DeliveryChestPos = DockEnd + new Vector3(-2.6f, 0f, 2.2f);
        public static readonly Vector3 FogHornPos = DockEnd + new Vector3(2.9f, 0f, 1.6f);
        public static readonly Vector3 RowboatPos = DockStart + new Vector3(3.0f, -1.35f, -11f);

        // ---- Ambar (doğu) ----
        public static readonly Vector3 BarnBase = new Vector3(62f, IslandShape.BarnPadHeight, 4f);
        public static readonly Vector3 BarnCenter = BarnBase + new Vector3(0f, BarnSpec.FloorHeight, 0f);
        public static readonly Vector3 BarnDoor = BarnBase + new Vector3(-BarnSpec.Length * 0.5f - 1.0f, 0f, 0f);
        public static readonly Vector3 WheelbarrowPos = BarnBase + new Vector3(-7.5f, 0f, -4.5f);

        // ---- Diğer noktalar ----
        public static readonly Vector3 WreckBeach = Ground(-80f, -4f);
        public static readonly Vector3 WreckHull = Ground(-84f, -10f);
        public static readonly Vector3 Crossroads = Ground(0f, -18f);
        public static readonly Vector3 Well = Ground(-7f, -27f);
        public static readonly Vector3 Graveyard = Ground(-31f, 32f);
        public static readonly Vector3 ForestCenter = Ground(-12f, 5f);
        public static readonly Vector3 CrabBeachWest = Ground(-78f, 8f);
        public static readonly Vector3 CrabBeachSouth = Ground(-22f, -80f);
        public static readonly Vector3 ShipRocks = new Vector3(-58f, 0f, 112f);   // kayalık bölge (kaza noktası)
        public static readonly Vector3[] ShipRoute =
        {
            new Vector3(-330f, 0f, 150f), new Vector3(-120f, 0f, 132f), new Vector3(-58f, 0f, 124f), new Vector3(60f, 0f, 138f), new Vector3(330f, 0f, 170f)
        };
        public const float SeaLevel = IslandShape.SeaLevel;
        public const float IslandRadius = 96f;
        public const float PlayableRadius = 112f;      // görünmez duvar yarıçapı önerisi

        /// <summary>Arazi üzerindeki bir noktanın (mesh ile aynı) yüksekliği.</summary>
        public static Vector3 Ground(float x, float z) => new Vector3(x, IslandShape.MeshHeight(x, z), z);

        static Vector3 Polar(float deg, float r, float y)
        {
            float a = deg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }
    }
}
