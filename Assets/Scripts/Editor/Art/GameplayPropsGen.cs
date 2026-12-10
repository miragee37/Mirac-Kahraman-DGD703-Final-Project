// Oynanışla ilgili objelerin görselleri: vardiya çanı, ruh çanı, sis düdüğü, dişli kolu, boru + vana, yakıt ağzı, teslim sandığı.
// Hareketli parçalar ayrı mesh: *_Bell (asılma noktası pivot), GearCrank_Handle (aks pivot), PipeValve_Wheel (merkez pivot),
// FuelIntake_Lid ve DeliveryChest_Lid (menteşe pivot).
using System.Collections.Generic;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class GameplayPropsGen
    {
        public static void Build()
        {
            ShiftBell();
            SpiritBell();
            FogHorn();
            GearCrank();
            PipeValve();
            FuelIntake();
            DeliveryChest();
        }

        static ModelInfo Save(MeshBuilder b, string name) => Models.Save(b, name, "Props");

        static void BellShape(MeshBuilder b, float h, float r, Color c, Color lip)
        {
            // asılma noktası y=0, çan aşağı sarkar
            var prof = new List<Vector2>
            {
                new Vector2(0f, -h * 1.0f), new Vector2(r * 0.95f, -h * 1.0f), new Vector2(r, -h * 0.94f), new Vector2(r * 0.86f, -h * 0.8f),
                new Vector2(r * 0.66f, -h * 0.5f), new Vector2(r * 0.58f, -h * 0.25f), new Vector2(r * 0.5f, -h * 0.1f), new Vector2(r * 0.25f, -h * 0.02f), new Vector2(0f, 0f)
            };
            b.Lathe(prof, 14, 0, s => s <= 2 ? lip : GenUtil.Vary(b, c, 0.03f));
            // iç karanlık + tokmak
            b.Color = Pal.Mul(c, 0.35f);
            b.Cylinder(new Vector3(0, -h * 1.0f + 0.005f, 0), r * 0.85f, r * 0.85f, 0.01f, 14, false, true);
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(0, -h * 0.2f, 0), new Vector3(0, -h * 0.95f, 0), r * 0.05f, 5);
            b.Sphere(new Vector3(0, -h * 1.02f, 0), r * 0.14f, 6, 4);
            b.Color = Pal.Mul(c, 0.8f);
            b.Torus(new Vector3(0, 0.02f, 0), r * 0.18f, r * 0.05f, 8, 4);
        }

        static void ShiftBell()
        {
            // çerçeve
            var f = new MeshBuilder(801) { Jitter = 0.05f };
            f.Color = Pal.WoodDark;
            f.BevelBoxBottom(new Vector3(0, 0, 0), new Vector3(0.9f, 0.1f, 0.5f), 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                f.Color = Pal.Wood;
                f.BevelBoxBottom(new Vector3(s * 0.38f, 0.1f, 0), new Vector3(0.1f, 1.55f, 0.1f), 0.02f);
                f.Color = Pal.WoodDark;
                f.Plank(new Vector3(s * 0.38f, 0.12f, -0.2f), new Vector3(s * 0.38f, 0.7f, 0f), 0.06f, 0.06f, Vector3.right);
                f.Plank(new Vector3(s * 0.38f, 0.12f, 0.2f), new Vector3(s * 0.38f, 0.7f, 0f), 0.06f, 0.06f, Vector3.right);
            }
            f.Color = Pal.WoodDark;
            f.BevelBox(new Vector3(0, 1.68f, 0), new Vector3(0.95f, 0.12f, 0.14f), 0.02f);
            f.Color = Pal.RoofRed;
            f.Push(); f.Translate(0, 1.82f, -0.12f); f.Rotate(-28f, 0, 0); f.Box(Vector3.zero, new Vector3(1.05f, 0.04f, 0.36f)); f.Pop();
            f.Push(); f.Translate(0, 1.82f, 0.12f); f.Rotate(28f, 0, 0); f.Box(Vector3.zero, new Vector3(1.05f, 0.04f, 0.36f)); f.Pop();
            f.Color = Pal.Rope;
            f.Rod(new Vector3(0.3f, 1.62f, 0), new Vector3(0.3f, 0.9f, 0.02f), 0.015f, 4);
            f.Sphere(new Vector3(0.3f, 0.88f, 0.02f), 0.035f, 5, 3);
            f.Color = Pal.Cream;
            f.Box(new Vector3(0, 0.35f, -0.06f), new Vector3(0.5f, 0.22f, 0.02f)); // "VARDİYA" levhası
            f.Color = Pal.WoodDeep;
            f.Box(new Vector3(0, 0.35f, -0.075f), new Vector3(0.38f, 0.04f, 0.005f));
            Save(f, "ShiftBell_Frame");
            var bell = new MeshBuilder(802) { Jitter = 0.02f };
            bell.SetSlot("Metal");
            BellShape(bell, 0.42f, 0.24f, Pal.Brass, Pal.Mix(Pal.Brass, Pal.Gold, 0.5f));
            Save(bell, "ShiftBell_Bell");   // pivot = asılma noktası; çerçevede (0, 1.6, 0)
        }

        static void SpiritBell()
        {
            var f = new MeshBuilder(803) { Jitter = 0.04f };
            f.SetSlot("Metal");
            f.Color = Pal.MetalDark;
            f.Cylinder(Vector3.zero, 0.32f, 0.28f, 0.1f, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                f.Rod(new Vector3(s * 0.28f, 0.1f, 0), new Vector3(s * 0.28f, 1.35f, 0), 0.03f, 6);
                f.Torus(new Vector3(s * 0.28f, 0.5f, 0), 0.04f, 0.012f, 6, 3);
            }
            // kıvrık üst kemer
            f.Push(); f.Translate(0, 1.35f, 0); f.Rotate(90f, 0, 0);
            f.Torus(Vector3.zero, 0.28f, 0.03f, 10, 5, 180f);
            f.Pop();
            f.SetSlot("Spirit");
            f.Color = new Color(0.6f, 1f, 1f);
            f.Icosphere(new Vector3(0, 1.68f, 0), Vector3.one * 0.07f, 1);
            for (int s = -1; s <= 1; s += 2) f.Icosphere(new Vector3(s * 0.28f, 1.38f, 0), Vector3.one * 0.04f, 0);
            Save(f, "SpiritBell_Frame");
            var bell = new MeshBuilder(804) { Jitter = 0.03f };
            bell.SetSlot("Spirit");
            BellShape(bell, 0.3f, 0.17f, new Color(0.55f, 0.85f, 0.9f), new Color(0.85f, 1f, 1f));
            Save(bell, "SpiritBell_Bell");   // pivot = asılma noktası; çerçevede (0, 1.5, 0)
        }

        static void FogHorn()
        {
            var b = new MeshBuilder(805) { Jitter = 0.04f };
            // ahşap kaide kutusu
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(Vector3.zero, new Vector3(1.0f, 0.75f, 0.8f), 0.04f);
            b.Color = Pal.Wood;
            for (int k = 0; k < 3; k++) b.Box(new Vector3(0, 0.15f + k * 0.22f, -0.405f), new Vector3(0.96f, 0.18f, 0.02f));
            // kompresör tankı
            b.SetSlot("Metal");
            b.Color = Pal.LhRed;
            b.Push(); b.Translate(-0.05f, 1.0f, 0.05f); b.Rotate(0, 0, 90f);
            b.Cylinder(new Vector3(0, -0.4f, 0), 0.22f, 0.22f, 0.8f, 10);
            b.Pop();
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2) b.BevelBoxBottom(new Vector3(s * 0.28f, 0.75f, 0.05f), new Vector3(0.08f, 0.1f, 0.4f), 0.01f);
            // [B05-2] tek büyük pirinç huni: çift cidarlı (dış + iç yüzey, iç karanlık değil koyu pirinç), ağız kenarı rulolu,
            // tankın üstüne kelepçeli boyun + iki demir destekle oturur. Denize (+Z) ve hafif yukarı bakar.
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2)
                b.Plank(new Vector3(s * 0.16f, 1.2f, 0.0f), new Vector3(s * 0.12f, 1.42f, 0.28f), 0.05f, 0.03f, Vector3.right * s);
            b.Color = Pal.Brass;
            b.Rod(new Vector3(-0.05f, 1.18f, 0.02f), new Vector3(-0.02f, 1.36f, 0.08f), 0.06f, 8);   // tanktan çıkan boyun
            b.Torus(new Vector3(-0.05f, 1.2f, 0.02f), 0.075f, 0.02f, 8, 4);                          // kelepçe
            b.Push();
            b.Translate(-0.02f, 1.36f, 0.08f);
            b.Rotate(72f, 0, 0);
            var outer = new List<Vector2> { new Vector2(0.065f, 0f), new Vector2(0.07f, 0.22f), new Vector2(0.1f, 0.42f), new Vector2(0.17f, 0.58f), new Vector2(0.27f, 0.68f), new Vector2(0.36f, 0.73f) };
            b.Lathe(outer, 14, 0, k => GenUtil.Vary(b, Pal.Brass, 0.03f));
            var inner = new List<Vector2> { new Vector2(0.335f, 0.735f), new Vector2(0.25f, 0.68f), new Vector2(0.155f, 0.585f), new Vector2(0.09f, 0.43f), new Vector2(0.058f, 0.24f), new Vector2(0.052f, 0.1f) };
            b.Lathe(inner, 14, 0, k => Pal.Mix(Pal.Brass, Pal.WoodDeep, 0.25f + 0.08f * k));      // iç yüz (ters sıra → içe bakar)
            b.Color = Pal.Mix(Pal.Brass, Pal.Gold, 0.4f);
            b.Torus(new Vector3(0f, 0.735f, 0f), 0.348f, 0.022f, 16, 4);                             // ağız rulosu
            b.Color = Pal.Mix(Pal.Brass, Pal.WoodDeep, 0.55f);
            b.Cylinder(new Vector3(0f, 0.1f, 0f), 0.053f, 0.053f, 0.01f, 10);                       // boğaz (koyu pirinç, kara değil)
            b.Color = Pal.Mix(Pal.Brass, Pal.MetalDark, 0.3f);
            b.Torus(new Vector3(0f, 0.25f, 0f), 0.072f, 0.016f, 8, 4);
            b.Pop();            // manometre + kol
            b.Color = Pal.White;
            b.Push(); b.Translate(-0.3f, 0.55f, -0.42f); b.Rotate(-90f, 0, 0); b.Cylinder(Vector3.zero, 0.09f, 0.09f, 0.03f, 10); b.Pop();
            b.Color = Pal.Brass;
            b.Push(); b.Translate(-0.3f, 0.55f, -0.42f); b.Rotate(-90f, 0, 0); b.Tube(Vector3.zero, 0.1f, 0.1f, 0.085f, 0.085f, 0.04f, 10); b.Pop();
            b.Color = Pal.ClothRed;
            b.Box(new Vector3(-0.28f, 0.57f, -0.455f), new Vector3(0.01f, 0.06f, 0.005f));
            b.Color = Pal.MetalDark;
            b.Rod(new Vector3(0.3f, 0.6f, -0.42f), new Vector3(0.38f, 0.95f, -0.55f), 0.02f, 4);
            b.SetSlot("Main");
            b.Color = Pal.ClothRed;
            b.Sphere(new Vector3(0.38f, 0.97f, -0.55f), 0.045f, 6, 3);
            Save(b, "FogHorn");
        }

        static List<Vector2> GearPoly(int teeth, float rOuter, float rInner)
        {
            var p = new List<Vector2>();
            for (int i = 0; i < teeth; i++)
            {
                float a0 = i * Mathf.PI * 2f / teeth;
                float step = Mathf.PI * 2f / teeth;
                float[] fr = { 0f, 0.15f, 0.35f, 0.5f };
                p.Add(new Vector2(Mathf.Cos(a0) * rInner, Mathf.Sin(a0) * rInner));
                p.Add(new Vector2(Mathf.Cos(a0 + step * 0.2f) * rOuter, Mathf.Sin(a0 + step * 0.2f) * rOuter));
                p.Add(new Vector2(Mathf.Cos(a0 + step * 0.45f) * rOuter, Mathf.Sin(a0 + step * 0.45f) * rOuter));
                p.Add(new Vector2(Mathf.Cos(a0 + step * 0.65f) * rInner, Mathf.Sin(a0 + step * 0.65f) * rInner));
            }
            return p;
        }

        static void GearCrank()
        {
            var b = new MeshBuilder(806) { Jitter = 0.03f };
            b.SetSlot("Metal");
            b.Color = Pal.MetalDark;
            b.BevelBoxBottom(Vector3.zero, new Vector3(0.7f, 0.12f, 0.5f), 0.02f);
            b.BevelBoxBottom(new Vector3(0, 0.12f, 0.1f), new Vector3(0.18f, 0.95f, 0.18f), 0.02f);
            // büyük dişli (dikey, Z'ye bakar)
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, 0.85f, 0.22f);
            b.Extrude(GearPoly(14, 0.38f, 0.32f), 0.06f);
            b.Color = Pal.Mul(Pal.Brass, 0.8f);
            b.Push(); b.Translate(0, 0, 0.035f); b.Rotate(90f, 0, 0); b.Tube(Vector3.zero, 0.22f, 0.22f, 0.12f, 0.12f, 0.02f, 12); b.Pop();
            b.Pop();
            // küçük dişli
            b.Color = Pal.Copper;
            b.Push(); b.Translate(0.36f, 0.48f, 0.22f); b.Rotate(0, 0, 10f);
            b.Extrude(GearPoly(9, 0.17f, 0.13f), 0.05f);
            b.Pop();
            b.Color = Pal.MetalDark;
            b.Push(); b.Translate(0, 0.85f, 0.15f); b.Rotate(90f, 0, 0); b.Cylinder(new Vector3(0, -0.12f, 0), 0.05f, 0.05f, 0.26f, 8); b.Pop();
            Save(b, "GearCrank");
            // kol (pivot = aks merkezi, dişlinin önünde; çerçevede (0, 0.85, 0.28)), +Z yönünde kol, X'te tutamak
            var h = new MeshBuilder(807) { Jitter = 0.03f };
            h.SetSlot("Metal");
            h.Color = Pal.Iron;
            h.Push(); h.Rotate(90f, 0, 0); h.Cylinder(new Vector3(0, -0.03f, 0), 0.07f, 0.07f, 0.06f, 8); h.Pop();
            h.Plank(new Vector3(0, 0, 0.03f), new Vector3(0, -0.42f, 0.03f), 0.06f, 0.03f, Vector3.forward);
            h.SetSlot("Main");
            h.Color = Pal.ClothRed;
            h.Push(); h.Translate(0, -0.42f, 0.03f); h.Rotate(90f, 0, 0); h.Cylinder(new Vector3(0, 0f, 0), 0.035f, 0.035f, 0.22f, 6); h.Pop();
            Save(h, "GearCrank_Handle");
        }

        // [POLISH] Boru + vana yeniden modellendi (kullanıcı: "kol havada, boru sosis gibi, duvara bağlı değil").
        // Yerel eksenler: +Z = kule duvarı (arkada, z ≈ +0.25), -Z = oyuncu (önde). y = 0 ada zemini, kaide üstü y = 0.4.
        // Hat: duvar flanşından çıkan besleme → dirsek → dikey iniş → dirsek → yatay hat (ortada glob vana, iki yanında cıvatalı flanş,
        // manometre) → dirsek → dikey iniş → kaide flanşı. Dikey ve yatay hatlar duvara cıvatalı kelepçelerle tutturulu.
        // Çark (PipeValve_Wheel) vana kapağının mili üzerinde oturur: çerçevede (0, PipeValveY, PipeWheelZ), ekseni Z.
        public const float PipeValveY = 1.0f, PipeWheelZ = -0.27f;
        const float PipeZ = 0.08f, PipeR = 0.062f, PlinthY = 0.4f;
        /// <summary>Kule dış yüzeyinin bu yerel (x, y) noktasındaki derinliği (yerel +Z): kule eğrisi ve yukarı doğru incelmesi hesaba katılır.</summary>
        static float WallZ(float x, float y)
        {
            Vector3 d = Fener.Visual.IslandAnchors.PipeLeakPos - Fener.Visual.IslandAnchors.LighthouseBase; d.y = 0f;
            float r0 = d.magnitude;
            float R = Mathf.Lerp(Fener.Visual.LighthouseSpec.TowerBaseRadius, Fener.Visual.LighthouseSpec.TowerTopRadius,
                Mathf.InverseLerp(Fener.Visual.LighthouseSpec.PlinthHeight, Fener.Visual.LighthouseSpec.TowerTop, y));
            return r0 - Mathf.Sqrt(Mathf.Max(0.01f, R * R - x * x)) - 0.01f;
        }

        static void PipeRun(MeshBuilder b, Vector3 a, Vector3 c) => b.Rod(a, c, PipeR, 10, false);

        /// <summary>Çeyrek dirsek: köşe noktası, giriş ve çıkış yönleri (birim), büküm yarıçapı.</summary>
        static void Elbow(MeshBuilder b, Vector3 corner, Vector3 dirIn, Vector3 dirOut, float bend)
        {
            Vector3 start = corner - dirIn * bend, center = start + dirOut * bend;
            Vector3 prev = start;
            const int seg = 5;
            for (int i = 1; i <= seg; i++)
            {
                float t = i / (float)seg * Mathf.PI * 0.5f;
                Vector3 p = center - dirOut * bend * Mathf.Cos(t) + dirIn * bend * Mathf.Sin(t);
                b.Rod(prev, p, PipeR, 10, false);
                b.Sphere(p, PipeR * 1.0f, 10, 5);
                prev = p;
            }
        }

        /// <summary>Cıvatalı flanş: merkez, eksen (birim), yarıçap, kalınlık, cıvata sayısı.</summary>
        static void Flange(MeshBuilder b, Vector3 center, Vector3 axis, float r, float thick, int bolts, Color c)
        {
            b.Push();
            b.TRS(center, Quaternion.FromToRotation(Vector3.up, axis), Vector3.one);
            b.Color = c;
            b.Cylinder(new Vector3(0, -thick * 0.5f, 0), r, r, thick, 12);
            b.Color = Pal.Mul(c, 0.82f);
            b.Cylinder(new Vector3(0, thick * 0.5f, 0), PipeR * 1.35f, PipeR * 1.15f, thick * 0.6f, 10);
            b.Color = Pal.MetalDark;
            for (int i = 0; i < bolts; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / bolts;
                var p = new Vector3(Mathf.Cos(a) * r * 0.74f, 0, Mathf.Sin(a) * r * 0.74f);
                b.Cylinder(p + Vector3.up * (thick * 0.5f), r * 0.13f, r * 0.13f, thick * 0.55f, 6);
                b.Cylinder(p - Vector3.up * (thick * 0.5f + thick * 0.4f), r * 0.11f, r * 0.11f, thick * 0.4f, 6);
            }
            b.Pop();
        }

        /// <summary>Duvar kelepçesi: borunun etrafında U kayış + duvara cıvatalı plaka. axis = boru ekseni (X ya da Y).</summary>
        static void WallBracket(MeshBuilder b, Vector3 onPipe, Vector3 axis)
        {
            Vector3 side = Vector3.Cross(axis, Vector3.forward).normalized; // duvar düzleminde, boruya dik
            b.Color = Pal.Iron;
            // duvar plakası
            b.Push();
            float wz = WallZ(onPipe.x, onPipe.y);
            b.TRS(new Vector3(onPipe.x, onPipe.y, wz - 0.012f), Quaternion.LookRotation(Vector3.forward, axis), Vector3.one);
            b.BevelBox(Vector3.zero, new Vector3(0.26f, 0.09f, 0.025f), 0.006f);
            b.Pop();
            b.Color = Pal.MetalDark;
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 bp = new Vector3(onPipe.x, onPipe.y, wz - 0.03f) + side * (s * 0.1f);
                b.Push(); b.TRS(bp, Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one); b.Cylinder(Vector3.zero, 0.016f, 0.016f, 0.02f, 6); b.Pop();
            }
            // U kayış: boruyu önden saran yarım halka + iki kol
            b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.35f);
            float rr = PipeR + 0.012f;
            Vector3 prev = onPipe + side * rr;
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f * Mathf.PI;
                Vector3 p = onPipe + side * (rr * Mathf.Cos(t)) + Vector3.back * (rr * Mathf.Sin(t));
                b.Rod(prev, p, 0.011f, 4);
                prev = p;
            }
            foreach (int s in new[] { -1, 1 })
                b.Rod(onPipe + side * (s * rr), new Vector3(onPipe.x, onPipe.y, wz - 0.02f) + side * (s * rr), 0.011f, 4);
        }

        static void PipeValve()
        {
            var b = new MeshBuilder(808) { Jitter = 0.035f };
            b.SetSlot("Metal");
            Color pipe = Pal.Mix(Pal.Iron, Pal.Rust, 0.55f);
            Color flangeC = Pal.Brass;
            float y = PipeValveY, xl = -0.8f, xr = 0.8f, bend = 0.12f, top = 1.72f;

            // besleme: duvar flanşı → dışarı kısa çıkış → aşağı dirsek
            float wTop = WallZ(xl, top);
            Flange(b, new Vector3(xl, top, wTop - 0.016f), Vector3.back, 0.12f, 0.03f, 6, flangeC);
            b.Color = pipe; PipeRun(b, new Vector3(xl, top, wTop + 0.05f), new Vector3(xl, top, PipeZ + bend));
            b.Color = pipe; Elbow(b, new Vector3(xl, top, PipeZ), Vector3.back, Vector3.down, bend);
            // sol dikey iniş
            b.Color = pipe; PipeRun(b, new Vector3(xl, top - bend, PipeZ), new Vector3(xl, y + bend, PipeZ));
            Flange(b, new Vector3(xl, 1.42f, PipeZ), Vector3.up, 0.1f, 0.03f, 4, flangeC);
            b.Color = pipe; Elbow(b, new Vector3(xl, y, PipeZ), Vector3.down, Vector3.right, bend);
            // yatay hat (vananın iki yanı)
            b.Color = pipe; PipeRun(b, new Vector3(xl + bend, y, PipeZ), new Vector3(-0.22f, y, PipeZ));
            b.Color = pipe; PipeRun(b, new Vector3(0.22f, y, PipeZ), new Vector3(xr - bend, y, PipeZ));
            Flange(b, new Vector3(-0.21f, y, PipeZ), Vector3.right, 0.115f, 0.035f, 6, flangeC);
            Flange(b, new Vector3(0.21f, y, PipeZ), Vector3.right, 0.115f, 0.035f, 6, flangeC);
            // sağ dirsek + dikey iniş + kaide flanşı
            b.Color = pipe; Elbow(b, new Vector3(xr, y, PipeZ), Vector3.right, Vector3.down, bend);
            b.Color = pipe; PipeRun(b, new Vector3(xr, y - bend, PipeZ), new Vector3(xr, PlinthY - 0.1f, PipeZ));
            Flange(b, new Vector3(xr, PlinthY + 0.02f, PipeZ), Vector3.up, 0.13f, 0.04f, 6, Pal.Mix(flangeC, Pal.Rust, 0.3f));

            // duvar kelepçeleri
            WallBracket(b, new Vector3(xl, 1.2f, PipeZ), Vector3.up);
            WallBracket(b, new Vector3(xr, 0.66f, PipeZ), Vector3.up);
            WallBracket(b, new Vector3(0.52f, y, PipeZ), Vector3.right);
            WallBracket(b, new Vector3(-0.52f, y, PipeZ), Vector3.right);

            // glob vana gövdesi (pirinç)
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, y, PipeZ); b.Rotate(0, 0, 90f);
            b.Cylinder(new Vector3(0, -0.2f, 0), 0.08f, 0.08f, 0.4f, 10);
            b.Pop();
            b.Color = Pal.Mix(Pal.Brass, Pal.Gold, 0.15f);
            b.Sphere(new Vector3(0, y, PipeZ - 0.01f), 0.125f, 12, 7, new Vector3(1.25f, 1f, 1f));
            // kapak (bonnet) oyuncuya doğru, kapak flanşı + cıvatalar, salmastra somunu, mil
            b.Color = Pal.Brass;
            b.Push(); b.TRS(new Vector3(0, y, PipeZ - 0.06f), Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one);
            b.Cylinder(Vector3.zero, 0.075f, 0.062f, 0.16f, 10);
            b.Pop();
            Flange(b, new Vector3(0, y, PipeZ - 0.16f), Vector3.back, 0.095f, 0.025f, 4, Pal.Mul(Pal.Brass, 0.9f));
            b.Color = Pal.Mul(Pal.Brass, 0.78f);
            b.Push(); b.TRS(new Vector3(0, y, PipeZ - 0.175f), Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one);
            b.Cylinder(Vector3.zero, 0.045f, 0.045f, 0.06f, 6); // altıgen salmastra somunu
            b.Color = Pal.Steel;
            b.Cylinder(new Vector3(0, 0.06f, 0), 0.018f, 0.018f, (PipeZ - 0.235f - PipeWheelZ) + 0.02f, 6); // mil → çark göbeğine
            b.Pop();

            // manometre (yatay hatta küçük yükseltici üstünde, öne bakar)
            b.Color = pipe; b.Rod(new Vector3(0.4f, y + PipeR * 0.6f, PipeZ), new Vector3(0.4f, y + 0.19f, PipeZ), 0.018f, 6);
            b.Color = Pal.Brass;
            b.Push(); b.TRS(new Vector3(0.4f, y + 0.26f, PipeZ), Quaternion.FromToRotation(Vector3.up, Vector3.back), Vector3.one);
            b.Cylinder(new Vector3(0, -0.02f, 0), 0.075f, 0.075f, 0.05f, 12);
            b.Color = Pal.Cream; b.Cylinder(new Vector3(0, 0.03f, 0), 0.06f, 0.06f, 0.004f, 12, false, true);
            b.Pop();
            b.Color = Pal.ClothRed; b.Box(new Vector3(0.415f, y + 0.275f, PipeZ - 0.038f), new Vector3(0.006f, 0.05f, 0.004f));
            b.Color = Pal.Black; for (int k = -2; k <= 2; k++) { float a = (90f + k * 40f) * Mathf.Deg2Rad; b.Box(new Vector3(0.4f + Mathf.Cos(a) * 0.048f, y + 0.26f + Mathf.Sin(a) * 0.048f, PipeZ - 0.037f), new Vector3(0.008f, 0.008f, 0.003f)); }

            // vanaya asılı idare etiketi (krem, ip ile)
            b.SetSlot("Main");
            b.Color = Pal.Rope; b.Rod(new Vector3(-0.03f, y + 0.02f, PipeZ - 0.2f), new Vector3(-0.07f, y - 0.1f, PipeZ - 0.21f), 0.005f, 3);
            b.Color = Pal.Cream; b.Push(); b.Translate(-0.08f, y - 0.15f, PipeZ - 0.21f); b.Rotate(0, 0, 8f); b.Box(Vector3.zero, new Vector3(0.07f, 0.1f, 0.006f)); b.Pop();
            b.Color = Pal.LhRed; b.Push(); b.Translate(-0.08f, y - 0.13f, PipeZ - 0.214f); b.Rotate(0, 0, 8f); b.Box(Vector3.zero, new Vector3(0.05f, 0.012f, 0.002f)); b.Pop();
            Save(b, "PipeValve");

            // vana çarkı (pivot = göbek merkezi, ekseni Z, oyuncuya bakar) — mil ucuna oturur
            var w = new MeshBuilder(809) { Jitter = 0.03f };
            w.SetSlot("Main");
            w.Push(); w.Rotate(90f, 0, 0);
            w.Color = Pal.ClothRed;
            w.Torus(Vector3.zero, 0.16f, 0.024f, 16, 6);
            for (int i = 0; i < 5; i++) w.Rod(Vector3.zero, GenUtil.Polar(i * 72f + 18f, 0.15f, 0f), 0.016f, 5);
            w.Color = Pal.Brass;
            w.Cylinder(new Vector3(0, -0.03f, 0), 0.04f, 0.04f, 0.06f, 8);
            w.Color = Pal.MetalDark;
            w.Cylinder(new Vector3(0, -0.045f, 0), 0.022f, 0.022f, 0.015f, 6); // mil somunu (öne)
            w.Pop();
            Save(w, "PipeValve_Wheel");
        }

        static void FuelIntake()
        {
            var b = new MeshBuilder(810) { Jitter = 0.03f };
            b.SetSlot("Metal");
            // kule duvarına yaslanan kutu (+X'e bakar => yerel -Z ön yüz değil; pivot alt-orta, ön = +Z)
            b.Color = Pal.MetalDark;
            b.BevelBoxBottom(new Vector3(0, 0, 0), new Vector3(0.75f, 0.85f, 0.45f), 0.03f);
            b.Color = Pal.FuelRed;
            b.BevelBox(new Vector3(0, 0.55f, 0.2f), new Vector3(0.62f, 0.5f, 0.1f), 0.02f);
            b.Color = Pal.Brass;
            b.Push(); b.Translate(0, 0.86f, 0.0f); b.Cylinder(Vector3.zero, 0.17f, 0.17f, 0.12f, 12); b.Pop();
            b.Color = Pal.MetalDark;
            b.Cylinder(new Vector3(0, 0.98f, 0), 0.12f, 0.12f, 0.005f, 12, false, true);
            // uyarı şeritleri
            for (int i = 0; i < 5; i++)
            {
                b.Color = i % 2 == 0 ? Pal.Gold : Pal.Black;
                b.Push(); b.Translate(-0.3f + i * 0.15f, 0.12f, 0.228f); b.Rotate(0, 0, 35f); b.Box(Vector3.zero, new Vector3(0.06f, 0.2f, 0.005f)); b.Pop();
            }
            // gösterge
            b.Color = Pal.White;
            b.Push(); b.Translate(0, 0.55f, 0.255f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, 0.1f, 0.1f, 0.01f, 12); b.Pop();
            b.Color = Pal.Black;
            b.Box(new Vector3(0.03f, 0.57f, 0.262f), new Vector3(0.07f, 0.012f, 0.004f));
            // boru duvara
            b.Color = Pal.Copper;
            b.Rod(new Vector3(0.25f, 0.4f, -0.2f), new Vector3(0.25f, 0.4f, -0.5f), 0.05f, 6);
            Save(b, "FuelIntake");
            // kapak (pivot = menteşe, ağzın arka kenarı; çerçevede (0, 0.98, -0.17))
            var l = new MeshBuilder(811) { Jitter = 0.03f };
            l.SetSlot("Metal");
            l.Color = Pal.Brass;
            l.Cylinder(new Vector3(0, 0, 0.17f), 0.2f, 0.19f, 0.05f, 12);
            l.Color = Pal.MetalDark;
            l.Box(new Vector3(0, 0.07f, 0.17f), new Vector3(0.2f, 0.04f, 0.05f));
            l.Box(new Vector3(0, 0.02f, 0.0f), new Vector3(0.12f, 0.04f, 0.06f));
            Save(l, "FuelIntake_Lid");
        }

        static void DeliveryChest()
        {
            var b = new MeshBuilder(812) { Jitter = 0.05f };
            float w = 1.4f, d = 0.85f, h = 0.7f;
            b.Color = Pal.WoodDark;
            b.BevelBoxBottom(new Vector3(0, 0, 0), new Vector3(w, h, d), 0.03f);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                    b.Box(new Vector3(0, 0.12f + k * 0.22f, s * (d * 0.5f + 0.005f)), new Vector3(w - 0.12f, 0.2f, 0.02f));
                }
            b.SetSlot("Metal");
            b.Color = Pal.Iron;
            foreach (float x in new[] { -w * 0.5f + 0.06f, w * 0.5f - 0.06f, 0f })
                b.Box(new Vector3(x, h * 0.5f, 0), new Vector3(0.08f, h + 0.01f, d + 0.04f));
            b.Color = Pal.Brass;
            b.Box(new Vector3(0, h - 0.12f, -d * 0.5f - 0.03f), new Vector3(0.16f, 0.18f, 0.03f));
            // yan tutamaklar
            b.Color = Pal.MetalDark;
            for (int s = -1; s <= 1; s += 2) { b.Push(); b.Translate(s * (w * 0.5f + 0.04f), h * 0.6f, 0); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.08f, 0.015f, 8, 3, 180f); b.Pop(); }
            // para işareti levhası
            b.SetSlot("Main");
            b.Color = Pal.Cream;
            b.Box(new Vector3(0.35f, h * 0.45f, -d * 0.5f - 0.02f), new Vector3(0.32f, 0.2f, 0.01f));
            b.Color = Pal.Gold;
            b.Box(new Vector3(0.35f, h * 0.45f, -d * 0.5f - 0.026f), new Vector3(0.04f, 0.15f, 0.005f));
            b.Box(new Vector3(0.35f, h * 0.45f, -d * 0.5f - 0.026f), new Vector3(0.12f, 0.03f, 0.005f));
            Save(b, "DeliveryChest");
            // kapak (pivot = arka menteşe, kapalıyken sandık üstü; çerçevede (0, 0.7, d/2))
            var l = new MeshBuilder(813) { Jitter = 0.05f };
            l.Color = Pal.Wood;
            var prof = new List<Vector2>();
            for (int i = 0; i <= 6; i++) { float a = Mathf.PI * i / 6f; prof.Add(new Vector2(Mathf.Cos(a) * d * 0.5f, Mathf.Sin(a) * 0.22f)); }
            l.Push(); l.Translate(0, 0, -d * 0.5f); l.Rotate(0, 90f, 0);
            l.Extrude(prof, w + 0.04f);
            l.Pop();
            l.SetSlot("Metal");
            l.Color = Pal.Iron;
            foreach (float x in new[] { -w * 0.5f + 0.06f, w * 0.5f - 0.06f, 0f })
            {
                l.Push(); l.Translate(x, 0, -d * 0.5f); l.Rotate(0, 90f, 0);
                var band = new List<Vector2>();
                for (int i = 0; i <= 6; i++) { float a = Mathf.PI * i / 6f; band.Add(new Vector2(Mathf.Cos(a) * (d * 0.5f + 0.015f), Mathf.Sin(a) * 0.235f)); }
                l.Extrude(band, 0.08f);
                l.Pop();
            }
            Save(l, "DeliveryChest_Lid");
        }
    }
}
