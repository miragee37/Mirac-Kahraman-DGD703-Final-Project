// Taşınabilir eşyalar (pivot = sınır kutusu merkezi, fizik için): yakıt bidonu, yakıt varili, el feneri, fişek (+ yanan uç),
// İngiliz anahtarı ve değerli eşyalar: şişede mektup, porselen vazo, pirinç pusula, hazine sandığı, kristal küre, eski saat, rom fıçısı, altın çan.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class ItemsGen
    {
        public static void Build()
        {
            FuelCanister();
            FuelBarrel();
            Lantern();
            Flare();
            Wrench();
            MessageBottle();
            Vase();
            Compass();
            TreasureChest();
            CrystalBall();
            OldClock();
            RumKeg();
            GoldenBell();
            ChestKey();
            HandCart();
        }

        /// <summary>[LEFTOVERS] İki kollu ahşap yük arabası (1950'ler): kasa + yan tahtalar, iki büyük tekerlek, arkada iki uzun sap, önde ayak.
        /// Pivot = zemin, kasanın ortası; +Z ön. Kasa üstü y≈0.55, saplar -Z'ye (tutma ucu z≈-1.55, y≈0.85).</summary>
        static void HandCart()
        {
            var b = new MeshBuilder(918) { Jitter = 0.04f };
            b.SetSlot("Main");
            // kasa tabanı (tahtalar)
            for (int i = 0; i < 6; i++)
            {
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.06f);
                b.Box(new Vector3(-0.5f + 0.1f + i * 0.16f, 0.52f, 0f), new Vector3(0.15f, 0.05f, 1.45f));
            }
            // yan / ön / arka tahtalar
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.07f);
                    b.Box(new Vector3(s * 0.52f, 0.62f + k * 0.13f, 0f), new Vector3(0.05f, 0.11f, 1.45f));
                }
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    b.Color = GenUtil.Vary(b, Pal.Wood, 0.07f);
                    b.Box(new Vector3(0f, 0.62f + k * 0.13f, s * 0.71f), new Vector3(1.0f, 0.11f, 0.05f));
                }
            // köşe dikmeleri + demir köşebentler
            b.Color = Pal.WoodDark;
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(sx * 0.52f, 0.66f, sz * 0.71f), new Vector3(0.07f, 0.32f, 0.07f));
            b.Color = Pal.MetalDark;
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) b.Box(new Vector3(sx * 0.545f, 0.74f, sz * 0.7f), new Vector3(0.02f, 0.1f, 0.12f));
            // alt kirişler + aks
            b.Color = Pal.WoodDark;
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 0.38f, 0.45f, -0.1f), new Vector3(0.08f, 0.08f, 1.7f));
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(-0.66f, 0.38f, -0.3f), new Vector3(0.66f, 0.38f, -0.3f), 0.03f, 6);
            // tekerlekler (tahta jant + demir lastik + parmaklar)
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push(); b.Translate(s * 0.62f, 0.38f, -0.3f); b.Rotate(0f, 0f, 90f);
                b.Color = Pal.MetalDark; b.Tube(new Vector3(0, -0.045f, 0), 0.38f, 0.38f, 0.33f, 0.33f, 0.09f, 16);
                b.Color = Pal.Wood; b.Tube(new Vector3(0, -0.04f, 0), 0.33f, 0.33f, 0.28f, 0.28f, 0.08f, 16);
                b.Color = Pal.WoodDark; b.Cylinder(new Vector3(0, -0.06f, 0), 0.07f, 0.07f, 0.12f, 8);
                b.Pop();
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 60f * Mathf.Deg2Rad;
                    Vector3 c = new Vector3(s * 0.62f, 0.38f, -0.3f);
                    b.Color = Pal.Wood;
                    b.Rod(c, c + new Vector3(0f, Mathf.Sin(a) * 0.3f, Mathf.Cos(a) * 0.3f), 0.018f, 4, false);
                }
            }
            // saplar
            b.Color = Pal.WoodLight;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Rod(new Vector3(s * 0.38f, 0.5f, -0.72f), new Vector3(s * 0.4f, 0.84f, -1.55f), 0.035f, 6);
                b.Color = Pal.WoodDark; b.Rod(new Vector3(s * 0.4f, 0.84f, -1.5f), new Vector3(s * 0.405f, 0.86f, -1.72f), 0.04f, 6); b.Color = Pal.WoodLight; // tutamak
            }
            // ön ayak
            b.Color = Pal.WoodDark;
            b.Box(new Vector3(0f, 0.25f, 0.62f), new Vector3(0.08f, 0.45f, 0.08f));
            // kasa içi: soluk kırmızı "İDARE" boya şeridi (yan)
            b.Color = Pal.Mix(Pal.ClothRed, Pal.Wood, 0.35f);
            for (int s = -1; s <= 1; s += 2) b.Box(new Vector3(s * 0.548f, 0.69f, 0f), new Vector3(0.01f, 0.05f, 0.9f));
            Models.Save(b, "Item_HandCart", "Items");
        }

        /// <summary>[TELGRAF+OMUZ] Enkaz sandığının iri pirinç anahtarı (elde okunsun diye büyük) + kırmızı etiket.</summary>
        static void ChestKey()
        {
            var b = new MeshBuilder(917) { Jitter = 0.02f };
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Push(); b.Rotate(90f, 0, 0); b.Torus(new Vector3(0, 0, 0), 0.07f, 0.018f, 12, 5); b.Pop(); // halka (XY düzleminde)
            b.Rod(new Vector3(0, -0.07f, 0), new Vector3(0, -0.36f, 0), 0.018f, 6);                     // gövde
            b.Color = Pal.Mix(Pal.Brass, Pal.Gold, 0.4f);
            b.Box(new Vector3(0.035f, -0.31f, 0), new Vector3(0.06f, 0.028f, 0.024f));                  // diş 1
            b.Box(new Vector3(0.03f, -0.35f, 0), new Vector3(0.05f, 0.022f, 0.024f));                   // diş 2
            b.Sphere(new Vector3(0, -0.07f, 0), 0.026f, 6, 3);
            b.SetSlot("Main");
            b.Color = Pal.ClothRed;
            b.Box(new Vector3(-0.08f, 0.05f, 0), new Vector3(0.07f, 0.1f, 0.006f));                     // etiket
            b.Color = Pal.Rope;
            b.Rod(new Vector3(-0.05f, 0.04f, 0), new Vector3(-0.08f, 0.1f, 0), 0.004f, 3);
            Save(b, "Item_ChestKey");
        }

        static ModelInfo Save(MeshBuilder b, string name, bool center = true)
        {
            if (center) b.PivotCenter();
            return Models.Save(b, name, "Items");
        }

        static void FuelCanister()
        {
            var b = new MeshBuilder(901) { Jitter = 0.03f };
            b.SetSlot("Glossy");
            float w = 0.34f, h = 0.44f, d = 0.17f;
            b.Color = Pal.FuelRed;
            b.BevelBox(new Vector3(0, h * 0.5f, 0), new Vector3(w, h, d), 0.035f);
            // X kabartması (iki yüz)
            b.Color = Pal.Mul(Pal.FuelRed, 0.85f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Plank(new Vector3(-w * 0.36f, 0.06f, s * d * 0.5f), new Vector3(w * 0.36f, h - 0.1f, s * d * 0.5f), 0.04f, 0.02f, new Vector3(0, 0, s));
                b.Plank(new Vector3(w * 0.36f, 0.06f, s * d * 0.5f), new Vector3(-w * 0.36f, h - 0.1f, s * d * 0.5f), 0.04f, 0.02f, new Vector3(0, 0, s));
                b.Box(new Vector3(0, h * 0.5f - 0.02f, s * d * 0.5f), new Vector3(w - 0.07f, 0.03f, 0.015f));
            }
            // tutamak (3 kollu)
            b.Color = Pal.Mul(Pal.FuelRed, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.09f + i * 0.09f;
                b.Box(new Vector3(x, h + 0.03f, 0), new Vector3(0.025f, 0.06f, 0.05f));
            }
            b.BevelBox(new Vector3(0, h + 0.07f, 0), new Vector3(0.26f, 0.03f, 0.05f), 0.01f);
            // ağız + kapak
            b.Push(); b.Translate(w * 0.36f, h - 0.01f, 0); b.Rotate(0, 0, -30f);
            b.Color = Pal.MetalDark;
            b.Cylinder(Vector3.zero, 0.035f, 0.035f, 0.07f, 8);
            b.Color = Pal.Iron;
            b.Cylinder(new Vector3(0, 0.07f, 0), 0.042f, 0.042f, 0.03f, 8);
            b.Pop();
            // etiket
            b.SetSlot("Main");
            b.Color = Pal.Gold;
            b.Box(new Vector3(-0.05f, h * 0.68f, -d * 0.5f - 0.012f), new Vector3(0.12f, 0.08f, 0.004f));
            b.Color = Pal.Black;
            b.Box(new Vector3(-0.05f, h * 0.68f, -d * 0.5f - 0.015f), new Vector3(0.07f, 0.02f, 0.002f));
            Save(b, "Item_FuelCanister");
        }

        static void FuelBarrel()
        {
            var b = new MeshBuilder(902) { Jitter = 0.03f };
            b.SetSlot("Glossy");
            float h = 0.95f, r = 0.32f;
            b.Color = Pal.BarrelBlue;
            b.Cylinder(Vector3.zero, r, r, h, 14);
            b.Color = Pal.Mul(Pal.BarrelBlue, 0.8f);
            foreach (float y in new[] { 0.02f, h * 0.33f, h * 0.66f, h - 0.05f })
                b.Tube(new Vector3(0, y, 0), r + 0.015f, r + 0.015f, r - 0.01f, r - 0.01f, 0.035f, 14);
            b.Color = Pal.Iron;
            b.Cylinder(new Vector3(0.15f, h, 0.05f), 0.045f, 0.045f, 0.025f, 8);
            b.Cylinder(new Vector3(-0.17f, h, -0.04f), 0.03f, 0.03f, 0.02f, 6);
            // pas lekeleri + tehlike etiketi
            b.SetSlot("Main");
            b.Color = Pal.Rust;
            for (int i = 0; i < 5; i++)
            {
                float a = b.Rand(0, 360), y = b.Rand(0.1f, h - 0.1f);
                b.Push(); b.TRS(GenUtil.Polar(a, r + 0.002f, y), Quaternion.LookRotation(GenUtil.Polar(a, 1f, 0f)), Vector3.one);
                b.Box(Vector3.zero, new Vector3(b.Rand(0.04f, 0.1f), b.Rand(0.03f, 0.08f), 0.004f));
                b.Pop();
            }
            b.Push(); b.TRS(GenUtil.Polar(-90f, r + 0.004f, h * 0.5f), Quaternion.LookRotation(Vector3.back), Vector3.one);
            b.Color = Pal.Gold;
            b.Push(); b.Rotate(0, 0, 45f); b.Box(Vector3.zero, new Vector3(0.18f, 0.18f, 0.004f)); b.Pop();
            b.Color = Pal.Black;
            b.Push(); b.Rotate(0, 0, 45f); b.Box(new Vector3(0, 0, 0.002f), new Vector3(0.13f, 0.13f, 0.003f)); b.Pop();
            b.Color = Pal.FuelRed;
            b.Cone(new Vector3(0, -0.04f, 0.005f), 0.035f, 0.09f, 5);
            b.Pop();
            Save(b, "Item_FuelBarrel");
        }

        static void Lantern()
        {
            // "boğa gözü" el feneri: ön lens +Z yönünde (spot ışık yönü)
            var b = new MeshBuilder(903) { Jitter = 0.03f };
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Cylinder(new Vector3(0, 0, 0), 0.1f, 0.095f, 0.22f, 12);
            b.Color = Pal.Mul(Pal.Brass, 0.75f);
            b.Tube(new Vector3(0, 0.0f, 0), 0.108f, 0.108f, 0.09f, 0.09f, 0.025f, 12);
            b.Tube(new Vector3(0, 0.2f, 0), 0.1f, 0.1f, 0.08f, 0.08f, 0.025f, 12);
            // baca + şapka
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0, 0.22f, 0), 0.05f, 0.045f, 0.09f, 8);
            b.Cone(new Vector3(0, 0.3f, 0), 0.08f, 0.05f, 8);
            for (int i = 0; i < 4; i++) b.Box(new Vector3(0, 0.27f, 0) + GenUtil.Polar(i * 90f, 0.05f, 0f), new Vector3(0.015f, 0.03f, 0.015f));
            // sap (üstten arkaya)
            b.Push(); b.Translate(0, 0.25f, -0.02f); b.Rotate(0, 90f, 0); b.Rotate(90f, 0, 0);
            b.Torus(Vector3.zero, 0.09f, 0.012f, 10, 4, 180f);
            b.Pop();
            // ön lens yuvası
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, 0.11f, 0.08f); b.Rotate(90f, 0, 0);
            b.Tube(Vector3.zero, 0.075f, 0.075f, 0.055f, 0.055f, 0.06f, 12);
            b.Pop();
            b.SetSlot("Lamp");
            b.Color = Pal.Glow;
            b.Push(); b.Translate(0, 0.11f, 0.12f); b.Rotate(90f, 0, 0);
            b.Cylinder(new Vector3(0, -0.01f, 0), 0.058f, 0.052f, 0.02f, 12);
            b.Pop();
            // yan delikler (ışık sızıntısı)
            for (int i = 0; i < 6; i++)
            {
                float a = 150f + i * 40f;
                b.Box(GenUtil.Polar(a, 0.098f, 0.17f), new Vector3(0.02f, 0.02f, 0.02f));
            }
            Save(b, "Item_Lantern");
        }

        static void Flare()
        {
            var b = new MeshBuilder(904) { Jitter = 0.03f };
            // gövde Y ekseni boyunca (uç +Y)
            b.Color = Pal.ClothRed;
            b.Cylinder(new Vector3(0, -0.15f, 0), 0.028f, 0.028f, 0.26f, 8);
            b.Color = Pal.Cream;
            b.Cylinder(new Vector3(0, -0.06f, 0), 0.0285f, 0.0285f, 0.06f, 8, false, false);
            b.Color = Pal.Black;
            b.Cylinder(new Vector3(0, -0.15f, 0), 0.03f, 0.03f, 0.04f, 8);
            b.Color = Pal.Mix(Pal.ClothRed, Pal.Black, 0.4f);
            b.Cylinder(new Vector3(0, 0.11f, 0), 0.03f, 0.024f, 0.035f, 8);
            b.Color = Pal.Gold;
            b.Box(new Vector3(0, 0.0f, 0.029f), new Vector3(0.025f, 0.05f, 0.002f));
            Save(b, "Item_Flare", false);
            var g = new MeshBuilder(905);
            g.SetSlot("Flare");
            g.Color = Color.white;
            g.Icosphere(new Vector3(0, 0.15f, 0), new Vector3(0.04f, 0.05f, 0.04f), 1);
            Models.Save(g, "Item_Flare_Glow", "Items"); // Item_Flare ile aynı pivot (uç)
        }

        static void Wrench()
        {
            var b = new MeshBuilder(906) { Jitter = 0.03f };
            b.SetSlot("Metal");
            b.Color = Pal.Steel;
            // sap (X boyunca)
            b.BevelBox(new Vector3(0, 0, 0), new Vector3(0.3f, 0.025f, 0.045f), 0.008f);
            // kafa (çene) — ekstrüzyon XY, Z'de kalınlık; yatık durması için döndür
            b.Push(); b.Translate(0.18f, 0, 0); b.Rotate(90f, 0, 0);
            var jaw = new List<Vector2> { new Vector2(-0.03f, -0.035f), new Vector2(0.04f, -0.06f), new Vector2(0.085f, -0.04f), new Vector2(0.09f, -0.012f), new Vector2(0.03f, -0.012f), new Vector2(0.03f, 0.012f), new Vector2(0.09f, 0.012f), new Vector2(0.085f, 0.045f), new Vector2(0.04f, 0.065f), new Vector2(-0.03f, 0.035f) };
            b.Extrude(jaw, 0.03f);
            b.Pop();
            b.Color = Pal.Iron;
            b.Push(); b.Translate(0.17f, 0.0f, 0.0f); b.Cylinder(new Vector3(0, -0.018f, 0), 0.018f, 0.018f, 0.036f, 8); b.Pop();
            // kauçuk sap
            b.SetSlot("Main");
            b.Color = Pal.ClothRed;
            b.BevelBox(new Vector3(-0.07f, 0, 0), new Vector3(0.17f, 0.034f, 0.055f), 0.012f);
            b.Color = Pal.Steel;
            b.Torus(new Vector3(-0.17f, 0, 0), 0.02f, 0.008f, 8, 3);
            Save(b, "Item_Wrench");
        }

        static void MessageBottle()
        {
            var b = new MeshBuilder(907) { Jitter = 0.03f };
            b.SetSlot("Glossy");
            b.Color = Pal.Mix(Pal.ClothGreen, Pal.Pine, 0.3f);
            var prof = new List<Vector2> { new Vector2(0, 0), new Vector2(0.06f, 0f), new Vector2(0.07f, 0.02f), new Vector2(0.072f, 0.17f), new Vector2(0.06f, 0.21f), new Vector2(0.025f, 0.25f), new Vector2(0.022f, 0.3f), new Vector2(0.027f, 0.31f), new Vector2(0.0f, 0.31f) };
            b.Lathe(prof, 10);
            b.SetSlot("Main");
            b.Color = Pal.Wood;
            b.Cylinder(new Vector3(0, 0.3f, 0), 0.02f, 0.024f, 0.04f, 8);
            b.Color = Pal.Paper;
            b.Cylinder(new Vector3(0.0f, 0.04f, 0.0f), 0.035f, 0.035f, 0.14f, 8);
            b.Color = Pal.ClothRed;
            b.Torus(new Vector3(0, 0.11f, 0), 0.037f, 0.006f, 8, 3);
            b.Color = Pal.Rope;
            b.Torus(new Vector3(0, 0.28f, 0), 0.025f, 0.006f, 8, 3);
            // yatık dursun
            var b2 = new MeshBuilder(908);
            b2.Push(); b2.Rotate(0, 0, 90f); b2.Append(b); b2.Pop();
            Save(b2, "Item_MessageBottle");
        }

        static void Vase()
        {
            var b = new MeshBuilder(909) { Jitter = 0.02f };
            b.SetSlot("Glossy");
            var prof = new List<Vector2> { new Vector2(0, 0), new Vector2(0.08f, 0), new Vector2(0.09f, 0.02f), new Vector2(0.15f, 0.1f), new Vector2(0.17f, 0.18f), new Vector2(0.14f, 0.28f), new Vector2(0.08f, 0.36f), new Vector2(0.07f, 0.42f), new Vector2(0.1f, 0.46f), new Vector2(0.09f, 0.47f), new Vector2(0.06f, 0.44f), new Vector2(0.0f, 0.44f) };
            Color[] bands = { Pal.PorcelainBlue, Pal.Porcelain, Pal.PorcelainBlue, Pal.Porcelain, Pal.Porcelain, Pal.PorcelainBlue, Pal.Porcelain, Pal.Porcelain, Pal.PorcelainBlue, Pal.Porcelain, Pal.Porcelain };
            b.Lathe(prof, 14, 0, s => bands[Mathf.Clamp(s, 0, bands.Length - 1)]);
            // mavi çiçek desenleri
            b.Color = Pal.PorcelainBlue;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                Vector3 n = GenUtil.Polar(a, 1f, 0f);
                b.Push(); b.TRS(GenUtil.Polar(a, 0.168f, 0.19f), Quaternion.LookRotation(n, Vector3.up), Vector3.one);
                for (int k = 0; k < 4; k++) { b.Push(); b.Rotate(0, 0, k * 45f); b.Box(Vector3.zero, new Vector3(0.05f, 0.012f, 0.004f)); b.Pop(); }
                b.Pop();
            }
            b.Color = Pal.Gold;
            b.Tube(new Vector3(0, 0.455f, 0), 0.102f, 0.102f, 0.085f, 0.085f, 0.012f, 14);
            Save(b, "Item_Vase");
        }

        static void Compass()
        {
            var b = new MeshBuilder(910) { Jitter = 0.02f };
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Cylinder(Vector3.zero, 0.075f, 0.08f, 0.03f, 16);
            b.Tube(new Vector3(0, 0.03f, 0), 0.08f, 0.078f, 0.068f, 0.068f, 0.012f, 16);
            b.Torus(new Vector3(0, 0.025f, 0.095f), 0.015f, 0.005f, 8, 3);
            b.SetSlot("Main");
            b.Color = Pal.Cream;
            b.Cylinder(new Vector3(0, 0.03f, 0), 0.068f, 0.068f, 0.002f, 16, false, true);
            b.Color = Pal.Black;
            for (int i = 0; i < 4; i++) { b.Push(); b.Translate(0, 0.0325f, 0); b.Rotate(0, i * 90f, 0); b.Box(new Vector3(0, 0, 0.055f), new Vector3(0.006f, 0.001f, 0.015f)); b.Pop(); }
            b.Color = Pal.ClothRed;
            b.Push(); b.Translate(0, 0.035f, 0); b.Rotate(0, 25f, 0);
            b.Cone(new Vector3(0, 0, 0.0f), 0.01f, 0.001f, 4);
            b.Plank(new Vector3(0, 0, 0), new Vector3(0, 0, 0.05f), 0.012f, 0.003f, Vector3.up);
            b.Color = Pal.White;
            b.Plank(new Vector3(0, 0, 0), new Vector3(0, 0, -0.05f), 0.012f, 0.003f, Vector3.up);
            b.Pop();
            b.SetSlot("Glass");
            b.Color = Color.white;
            b.Cylinder(new Vector3(0, 0.037f, 0), 0.068f, 0.068f, 0.003f, 16, false, true);
            // açık kapak (menteşe arkada)
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, 0.035f, -0.08f); b.Rotate(-105f, 0, 0);
            b.Cylinder(new Vector3(0, 0, 0.078f), 0.078f, 0.076f, 0.012f, 16);
            b.Color = Pal.Mul(Pal.Brass, 0.8f);
            b.Cylinder(new Vector3(0, 0.012f, 0.078f), 0.05f, 0.05f, 0.002f, 16, false, true);
            b.Pop();
            Save(b, "Item_Compass");
        }

        static void TreasureChest()
        {
            var b = new MeshBuilder(911) { Jitter = 0.04f };
            float w = 1.0f, d = 0.62f, h = 0.45f;
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(Vector3.zero, new Vector3(w, h, d), 0.02f);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                    b.Box(new Vector3(0, 0.12f + k * 0.21f, s * (d * 0.5f + 0.005f)), new Vector3(w - 0.1f, 0.19f, 0.02f));
                }
            // kemerli kapak
            var prof = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; prof.Add(new Vector2(Mathf.Cos(a) * d * 0.5f, h + Mathf.Sin(a) * 0.24f)); }
            b.Color = Pal.Wood;
            b.Push(); b.Rotate(0, 90f, 0); b.Extrude(prof, w); b.Pop();
            b.SetSlot("Metal");
            b.Color = Pal.Gold;
            foreach (float x in new[] { -w * 0.5f + 0.07f, -0.15f, 0.15f, w * 0.5f - 0.07f })
            {
                b.Box(new Vector3(x, h * 0.5f, 0), new Vector3(0.06f, h + 0.01f, d + 0.03f));
                var band = new List<Vector2>();
                for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; band.Add(new Vector2(Mathf.Cos(a) * (d * 0.5f + 0.015f), h + Mathf.Sin(a) * 0.255f)); }
                b.Push(); b.Translate(x, 0, 0); b.Rotate(0, 90f, 0); b.Extrude(band, 0.06f); b.Pop();
            }
            // kilit
            b.BevelBox(new Vector3(0, h - 0.02f, -d * 0.5f - 0.03f), new Vector3(0.14f, 0.16f, 0.04f), 0.01f);
            b.Color = Pal.Black;
            b.Box(new Vector3(0, h - 0.04f, -d * 0.5f - 0.051f), new Vector3(0.025f, 0.05f, 0.005f));
            // yan tutamaklar
            b.Color = Pal.Iron;
            for (int s = -1; s <= 1; s += 2) { b.Push(); b.Translate(s * (w * 0.5f + 0.03f), h * 0.6f, 0); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.07f, 0.014f, 8, 3, 180f); b.Pop(); }
            // köşe parlak taşlar
            b.SetSlot("Glossy");
            b.Color = Pal.ClothRed;
            b.Icosphere(new Vector3(0, h + 0.27f, -0.02f), Vector3.one * 0.035f, 0);
            Save(b, "Item_TreasureChest");
        }

        static void CrystalBall()
        {
            var b = new MeshBuilder(912) { Jitter = 0.03f };
            b.Color = Pal.WoodDeep;
            b.Cylinder(Vector3.zero, 0.13f, 0.11f, 0.05f, 10);
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                b.Rod(GenUtil.Polar(a, 0.09f, 0.05f), GenUtil.Polar(a, 0.11f, 0.13f), 0.014f, 4);
                b.Sphere(GenUtil.Polar(a, 0.11f, 0.13f), 0.02f, 5, 3);
            }
            b.Tube(new Vector3(0, 0.05f, 0), 0.1f, 0.1f, 0.08f, 0.08f, 0.02f, 10);
            b.SetSlot("Crystal");
            b.Color = Color.white;
            b.Icosphere(new Vector3(0, 0.2f, 0), Vector3.one * 0.13f, 2);
            b.SetSlot("Spirit");
            b.Color = Pal.CrystalPurple;
            b.Icosphere(new Vector3(0.01f, 0.2f, 0.0f), Vector3.one * 0.05f, 1, d => 1f + Mathf.Sin(d.x * 9f) * 0.25f);
            Save(b, "Item_CrystalBall");
        }

        static void OldClock()
        {
            var b = new MeshBuilder(913) { Jitter = 0.03f };
            float w = 0.32f, h = 0.36f, d = 0.14f;
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(new Vector3(0, 0.03f, 0), new Vector3(w, h, d), 0.02f);
            var arch = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; arch.Add(new Vector2(Mathf.Cos(a) * w * 0.5f, 0.39f + Mathf.Sin(a) * 0.12f)); }
            b.Extrude(arch, d);
            b.Color = Pal.WoodDeep;
            b.BevelBoxBottom(Vector3.zero, new Vector3(w + 0.05f, 0.04f, d + 0.04f), 0.01f);
            for (int s = -1; s <= 1; s += 2) b.Sphere(new Vector3(s * w * 0.4f, -0.005f, 0), 0.025f, 6, 3);
            // kadran
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, 0.3f, -d * 0.5f); b.Rotate(-90f, 0, 0);
            b.Tube(Vector3.zero, 0.125f, 0.125f, 0.105f, 0.105f, 0.02f, 16);
            b.SetSlot("Main");
            b.Color = Pal.Cream;
            b.Cylinder(Vector3.zero, 0.106f, 0.106f, 0.01f, 16, false, true);
            b.Color = Pal.Black;
            for (int i = 0; i < 12; i++) b.Box(GenUtil.Polar(i * 30f, 0.088f, 0.012f), new Vector3(0.008f, 0.002f, 0.016f));
            b.Plank(new Vector3(0, 0.014f, 0), GenUtil.Polar(100f, 0.07f, 0.014f), 0.008f, 0.002f, Vector3.up);
            b.Plank(new Vector3(0, 0.016f, 0), GenUtil.Polar(20f, 0.05f, 0.016f), 0.012f, 0.002f, Vector3.up);
            b.Pop();
            // sarkaç penceresi
            b.SetSlot("Metal");
            b.Color = Pal.Gold;
            b.Push(); b.Translate(0, 0.11f, -d * 0.5f - 0.005f); b.Rotate(-90f, 0, 0); b.Cylinder(Vector3.zero, 0.035f, 0.035f, 0.008f, 10); b.Pop();
            b.Sphere(new Vector3(0, 0.505f, 0), 0.025f, 6, 3);
            Save(b, "Item_OldClock");
        }

        static void RumKeg()
        {
            var keg = new MeshBuilder(914) { Jitter = 0.04f };
            PropsGen.BarrelShape(keg, 0.5f, 0.2f, Pal.WoodLight, Pal.Iron, 10);
            var b = new MeshBuilder(915) { Jitter = 0.04f };
            b.Push(); b.Translate(-0.25f, 0.24f, 0); b.Rotate(0, 0, -90f); b.Append(keg); b.Pop();
            // sehpa
            b.Color = Pal.WoodDark;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(new Vector3(s * 0.16f, 0.04f, 0), new Vector3(0.05f, 0.08f, 0.34f));
                b.Plank(new Vector3(s * 0.16f, 0.02f, -0.15f), new Vector3(s * 0.16f, 0.13f, -0.1f), 0.04f, 0.04f, Vector3.right);
                b.Plank(new Vector3(s * 0.16f, 0.02f, 0.15f), new Vector3(s * 0.16f, 0.13f, 0.1f), 0.04f, 0.04f, Vector3.right);
            }
            // musluk
            b.SetSlot("Metal");
            b.Color = Pal.Brass;
            b.Rod(new Vector3(0.25f, 0.18f, 0), new Vector3(0.33f, 0.18f, 0), 0.018f, 6);
            b.Rod(new Vector3(0.33f, 0.18f, 0), new Vector3(0.33f, 0.13f, 0), 0.014f, 6);
            b.Box(new Vector3(0.31f, 0.21f, 0), new Vector3(0.015f, 0.05f, 0.015f));
            // XXX etiketi
            b.SetSlot("Main");
            b.Color = Pal.Paper;
            b.Push(); b.Translate(0, 0.24f, -0.205f); b.Box(Vector3.zero, new Vector3(0.14f, 0.09f, 0.004f));
            b.Color = Pal.Black;
            for (int i = 0; i < 3; i++) { b.Push(); b.Translate(-0.04f + i * 0.04f, 0, -0.003f); b.Rotate(0, 0, 40f); b.Box(Vector3.zero, new Vector3(0.006f, 0.05f, 0.002f)); b.Rotate(0, 0, -80f); b.Box(Vector3.zero, new Vector3(0.006f, 0.05f, 0.002f)); b.Pop(); }
            b.Pop();
            Save(b, "Item_RumKeg");
        }

        static void GoldenBell()
        {
            var b = new MeshBuilder(916) { Jitter = 0.02f };
            b.SetSlot("Metal");
            var prof = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.11f, 0f), new Vector2(0.12f, 0.015f), new Vector2(0.1f, 0.04f), new Vector2(0.075f, 0.1f), new Vector2(0.065f, 0.15f), new Vector2(0.05f, 0.18f), new Vector2(0.0f, 0.19f) };
            b.Lathe(prof, 14, 0, s => s <= 1 ? Pal.Mix(Pal.Gold, Pal.White, 0.2f) : Pal.Gold);
            b.Color = Pal.Mul(Pal.Gold, 0.5f);
            b.Cylinder(new Vector3(0, 0.002f, 0), 0.1f, 0.1f, 0.005f, 14, false, true);
            b.Color = Pal.Gold;
            b.Sphere(new Vector3(0, 0.01f, 0), 0.025f, 6, 3);
            b.Tube(new Vector3(0, 0.05f, 0), 0.098f, 0.088f, 0.08f, 0.072f, 0.012f, 14);
            b.SetSlot("Main");
            b.Color = Pal.WoodDeep;
            b.Cylinder(new Vector3(0, 0.185f, 0), 0.022f, 0.018f, 0.12f, 8);
            b.Sphere(new Vector3(0, 0.31f, 0), 0.03f, 8, 4);
            b.Color = Pal.ClothRed;
            b.Torus(new Vector3(0, 0.19f, 0), 0.025f, 0.007f, 8, 3);
            Save(b, "Item_GoldenBell");
        }
    }
}
