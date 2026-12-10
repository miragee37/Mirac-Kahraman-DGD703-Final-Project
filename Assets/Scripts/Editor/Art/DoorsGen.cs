// [Kapılar] Menteşeli kapı kanatları: bina mesh'lerinden ayrı, pivot = menteşe ekseninin alt ucu. Kapalıyken kanat yerel +X boyunca
// uzanır (HingedDoor sözleşmesi), kalınlık yerel Z'de ortalı, taban y = 0. Yerleşim verisi (menteşe konumu / yön / ölçü) Defs'te:
// PrefabFactory (ağ kapıları) ve IslandLayout (önizleme sahneleri, kapalı görsel) aynı veriyi kullanır.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class DoorsGen
    {
        public enum Building { Cabin, Barn, Lighthouse }

        public struct DoorDef
        {
            public string name;         // nesne adı
            public string model;        // mesh / prefab adı (Props/<model>)
            public Building building;
            public Vector3 hingeLocal;  // bina tabanına göre menteşe (alt uç)
            public float yaw;           // dünya yaw'ı (kanat kapalıyken yerel +X boyunca)
            public Vector3 size;        // kanat genişlik / yükseklik / kalınlık
            public int autoOpenSign;    // +1: yerel -Z'ye açılır
            public float openAngle;
        }

        // ------------------------------------------------------------------ ölçüler
        // Kulübe: ön duvar (-Z), duvar kalınlığının ortasında; menteşe solda; gece/düşman dışarı (verandaya) açar.
        const float CabinGap = 0.03f;
        static float CabinLeafW => CabinSpec.DoorWidth - CabinGap * 2f;
        static float CabinLeafH => CabinSpec.DoorHeight - 0.04f;
        // Ambar: batı duvarı (-X), çift kanat; her kanat ortada buluşur.
        const float BarnHingeInset = 0.04f;
        static float BarnLeafW => BarnSpec.DoorWidth * 0.5f - BarnHingeInset - 0.01f;
        static float BarnLeafH => BarnSpec.DoorHeight - 0.06f;
        // Fener: 16 kenarlı kulenin güney (-Z) kenarı; taş kasanın içinde, dış yüzün 12 cm önünde.
        static float LhHalfW => Mathf.Sin(180f / LighthouseSpec.TowerSides * Mathf.Deg2Rad) * LighthouseSpec.TowerBaseRadius;
        static float LhApothem => Mathf.Cos(180f / LighthouseSpec.TowerSides * Mathf.Deg2Rad) * LighthouseSpec.TowerBaseRadius;
        const float LhHingeInset = 0.06f;
        static float LhLeafW => LhHalfW * 2f - LhHingeInset - 0.03f; // serbest kenar taş kasaya 1 cm kalsın (ışık sızmasın)
        static float LhLeafH => LighthouseSpec.DoorHeight - 0.08f;

        public static Vector3 BaseOf(Building b) => b == Building.Cabin ? IslandAnchors.CabinBase : b == Building.Barn ? IslandAnchors.BarnBase : IslandAnchors.LighthouseBase;

        public static List<DoorDef> Defs
        {
            get
            {
                float cdz = -CabinSpec.Depth * 0.5f + CabinSpec.WallThickness * 0.5f;
                float bhx = -BarnSpec.Length * 0.5f, bhz = BarnSpec.DoorWidth * 0.5f - BarnHingeInset;
                return new List<DoorDef>
                {
                    new DoorDef { name = "Door_Cabin", model = "Door_Cabin", building = Building.Cabin,
                        hingeLocal = new Vector3(CabinSpec.DoorX - CabinSpec.DoorWidth * 0.5f + CabinGap, CabinSpec.FloorHeight + 0.01f, cdz),
                        yaw = 0f, size = new Vector3(CabinLeafW, CabinLeafH, 0.06f), autoOpenSign = 1, openAngle = 92f },
                    // sol kanat (güney menteşe, +Z'ye uzanır): yaw -90 → yerel ileri = -X (dışarı) → dışarı açılış = -1
                    new DoorDef { name = "Door_Barn_S", model = "Door_BarnL", building = Building.Barn,
                        hingeLocal = new Vector3(bhx, BarnSpec.FloorHeight + 0.03f, -bhz),
                        yaw = -90f, size = new Vector3(BarnLeafW, BarnLeafH, 0.1f), autoOpenSign = -1, openAngle = 100f },
                    // sağ kanat (kuzey menteşe, -Z'ye uzanır): yaw +90 → yerel ileri = +X (içeri) → dışarı açılış = +1
                    new DoorDef { name = "Door_Barn_N", model = "Door_BarnR", building = Building.Barn,
                        hingeLocal = new Vector3(bhx, BarnSpec.FloorHeight + 0.03f, bhz),
                        yaw = 90f, size = new Vector3(BarnLeafW, BarnLeafH, 0.1f), autoOpenSign = 1, openAngle = 100f },
                    new DoorDef { name = "Door_Lighthouse", model = "Door_Lighthouse", building = Building.Lighthouse,
                        hingeLocal = new Vector3(-(LhHalfW - LhHingeInset), LighthouseSpec.PlinthHeight + 0.02f, -(LhApothem + 0.12f)),
                        yaw = 0f, size = new Vector3(LhLeafW, LhLeafH, 0.07f), autoOpenSign = 1, openAngle = 92f },
                };
            }
        }

        // ------------------------------------------------------------------ üretim
        public static void Build()
        {
            BuildCabinLeaf();
            BuildBarnLeaf("Door_BarnL", 1f, 51);
            BuildBarnLeaf("Door_BarnR", -1f, 52);
            BuildLighthouseLeaf();
        }

        /// <summary>Kulübe kapısı: 4 dikey tahta (soluk deniz yeşili boya), içte Z kuşak, dışta demir menteşe lamaları, pirinç tokmak.</summary>
        static void BuildCabinLeaf()
        {
            var b = new MeshBuilder(61) { Jitter = 0.008f };
            float w = CabinLeafW, h = CabinLeafH, t = 0.06f;
            b.SetSlot("Main");
            for (int k = 0; k < 4; k++)
            {
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.RoofTeal, Pal.WoodDark, 0.35f), 0.05f);
                b.BevelBox(new Vector3((k + 0.5f) * w / 4f, h * 0.5f, 0), new Vector3(w / 4f - 0.012f, h, t), 0.01f);
            }
            // iç yüz (+Z = kulübe içi): iki kuşak + çapraz
            b.Color = Pal.WoodDark;
            b.BevelBox(new Vector3(w * 0.5f, 0.45f, t * 0.5f + 0.015f), new Vector3(w - 0.1f, 0.12f, 0.03f), 0.008f);
            b.BevelBox(new Vector3(w * 0.5f, h - 0.45f, t * 0.5f + 0.015f), new Vector3(w - 0.1f, 0.12f, 0.03f), 0.008f);
            b.Plank(new Vector3(0.12f, 0.52f, t * 0.5f + 0.015f), new Vector3(w - 0.12f, h - 0.52f, t * 0.5f + 0.015f), 0.1f, 0.03f, Vector3.forward);
            // dış yüz (-Z): demir menteşe lamaları + menteşe topuzları
            b.Color = Pal.Iron;
            foreach (float y in new[] { 0.38f, h - 0.38f })
            {
                b.Box(new Vector3(0.24f, y, -t * 0.5f - 0.008f), new Vector3(0.46f, 0.055f, 0.014f));
                b.Sphere(new Vector3(0.45f, y, -t * 0.5f - 0.012f), 0.02f, 5, 3);
                b.Rod(new Vector3(0f, y - 0.09f, -t * 0.5f - 0.01f), new Vector3(0f, y + 0.09f, -t * 0.5f - 0.01f), 0.022f, 6);
            }
            // tokmak + rozet (iki yüz)
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = Pal.MetalDark;
                b.Box(new Vector3(w - 0.13f, 1.0f, s * (t * 0.5f + 0.006f)), new Vector3(0.07f, 0.16f, 0.012f));
                b.Color = Pal.Brass;
                b.Rod(new Vector3(w - 0.13f, 1.0f, s * t * 0.5f), new Vector3(w - 0.13f, 1.0f, s * (t * 0.5f + 0.05f)), 0.012f, 5);
                b.Sphere(new Vector3(w - 0.13f, 1.0f, s * (t * 0.5f + 0.06f)), 0.035f, 6, 4);
            }
            Models.Save(b, "Door_Cabin", "Buildings");
        }

        /// <summary>Ambar kanadı: kırmızı dikey tahtalar, dış yüzde beyaz çerçeve + X kuşak, iç yüzde iki kuşak, demir menteşe lamaları.
        /// outSign: dış yüzün yerel Z işareti (sol kanat +1, sağ kanat -1).</summary>
        static void BuildBarnLeaf(string name, float outSign, int seed)
        {
            var b = new MeshBuilder(seed) { Jitter = 0.01f };
            float w = BarnLeafW, h = BarnLeafH, t = 0.1f;
            Color red = new Color(0.62f, 0.2f, 0.16f), redDark = new Color(0.46f, 0.15f, 0.12f);
            b.SetSlot("Main");
            int n = 5;
            for (int k = 0; k < n; k++)
            {
                b.Color = GenUtil.Vary(b, Color.Lerp(red, redDark, b.Rand(0f, 0.6f)), 0.05f);
                b.Box(new Vector3((k + 0.5f) * w / n, h * 0.5f, 0), new Vector3(w / n - 0.012f, h, t));
            }
            float zo = outSign * (t * 0.5f + 0.02f), zi = -outSign * (t * 0.5f + 0.015f);
            Vector3 nrmOut = new Vector3(0, 0, outSign);
            // dış yüz: beyaz çerçeve + X
            b.Color = Pal.Cream;
            b.Box(new Vector3(0.06f, h * 0.5f, zo), new Vector3(0.12f, h, 0.04f));
            b.Box(new Vector3(w - 0.06f, h * 0.5f, zo), new Vector3(0.12f, h, 0.04f));
            b.Box(new Vector3(w * 0.5f, 0.07f, zo), new Vector3(w - 0.24f, 0.14f, 0.04f));
            b.Box(new Vector3(w * 0.5f, h - 0.07f, zo), new Vector3(w - 0.24f, 0.14f, 0.04f));
            b.Box(new Vector3(w * 0.5f, h * 0.5f, zo), new Vector3(w - 0.24f, 0.12f, 0.04f));
            float zx = zo + outSign * 0.005f;
            b.Plank(new Vector3(0.14f, 0.16f, zx), new Vector3(w - 0.14f, h * 0.5f - 0.08f, zx), 0.1f, 0.03f, nrmOut);
            b.Plank(new Vector3(0.14f, h * 0.5f - 0.08f, zx), new Vector3(w - 0.14f, 0.16f, zx), 0.1f, 0.03f, nrmOut);
            b.Plank(new Vector3(0.14f, h * 0.5f + 0.08f, zx), new Vector3(w - 0.14f, h - 0.16f, zx), 0.1f, 0.03f, nrmOut);
            b.Plank(new Vector3(0.14f, h - 0.16f, zx), new Vector3(w - 0.14f, h * 0.5f + 0.08f, zx), 0.1f, 0.03f, nrmOut);
            // iç yüz: koyu kuşaklar
            b.Color = Pal.WoodDark;
            b.Box(new Vector3(w * 0.5f, 0.5f, zi), new Vector3(w - 0.1f, 0.14f, 0.03f));
            b.Box(new Vector3(w * 0.5f, h - 0.5f, zi), new Vector3(w - 0.1f, 0.14f, 0.03f));
            // demir menteşe lamaları (iki yüz) + menteşe topuzu
            b.Color = Pal.Iron;
            foreach (float y in new[] { 0.5f, h - 0.5f })
            {
                b.Box(new Vector3(0.3f, y, zo + outSign * 0.025f), new Vector3(0.6f, 0.06f, 0.014f));
                b.Rod(new Vector3(0f, y - 0.1f, 0f), new Vector3(0f, y + 0.1f, 0f), 0.03f, 6);
            }
            // tutamak (dış yüz, serbest kenar) + iç sürgü
            b.Color = Pal.MetalDark;
            b.Plank(new Vector3(w - 0.2f, 1.05f, zo + outSign * 0.06f), new Vector3(w - 0.2f, 1.35f, zo + outSign * 0.06f), 0.025f, 0.025f, nrmOut);
            b.Box(new Vector3(w - 0.2f, 1.08f, zo + outSign * 0.035f), new Vector3(0.025f, 0.025f, 0.05f));
            b.Box(new Vector3(w - 0.2f, 1.32f, zo + outSign * 0.035f), new Vector3(0.025f, 0.025f, 0.05f));
            b.Box(new Vector3(w - 0.25f, 1.2f, zi - outSign * 0.02f), new Vector3(0.3f, 0.05f, 0.03f));
            Models.Save(b, name, "Buildings");
        }

        /// <summary>Fener kapısı: koyu kırmızı-ahşap dikey tahtalar, iki yüzde demir lamalar, pirinç halka tokmak.</summary>
        static void BuildLighthouseLeaf()
        {
            var b = new MeshBuilder(63) { Jitter = 0.008f };
            float w = LhLeafW, h = LhLeafH, t = 0.07f;
            b.SetSlot("Main");
            for (int k = 0; k < 4; k++)
            {
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.LhRedDark, Pal.WoodDark, 0.4f), 0.06f);
                b.BevelBox(new Vector3((k + 0.5f) * w / 4f, h * 0.5f, 0), new Vector3(w / 4f - 0.014f, h, t), 0.01f);
            }
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2)
                foreach (float y in new[] { 0.45f, h - 0.5f })
                    b.Box(new Vector3(w * 0.5f, y, s * (t * 0.5f + 0.012f)), new Vector3(w - 0.06f, 0.08f, 0.024f));
            b.Color = Pal.Iron;
            foreach (float y in new[] { 0.45f, h - 0.5f })
                b.Rod(new Vector3(0f, y - 0.1f, 0f), new Vector3(0f, y + 0.1f, 0f), 0.026f, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Color = Pal.Brass;
                b.Sphere(new Vector3(w - 0.14f, 1.05f, s * (t * 0.5f + 0.02f)), 0.035f, 6, 3);
                b.Rod(new Vector3(w - 0.14f, 1.03f, s * (t * 0.5f + 0.035f)), new Vector3(w - 0.14f, 0.92f, s * (t * 0.5f + 0.035f)), 0.012f, 5);
                b.Rod(new Vector3(w - 0.19f, 0.92f, s * (t * 0.5f + 0.035f)), new Vector3(w - 0.09f, 0.92f, s * (t * 0.5f + 0.035f)), 0.012f, 5);
            }
            Models.Save(b, "Door_Lighthouse", "Buildings");
        }
    }
}
