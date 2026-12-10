// [M4 sanat] Gece 3 istasyonları + fırtına sahnesi: JENERATÖR (ambar güney duvarı, sundurma + kablo direği) + LAMBA HATTI (13 boş direk,
// lamba başlığı, direkten direğe sarkık kablo), absürt FENER FİŞEĞİ RAMPASI (raf + 4 tüp + fünye kutusu + fişek sandığı),
// ARABA RAYI (5 parça, ambar → rampa → fener düzlüğü) + uç TAMPONU, absürt YOKUŞ KIZAĞI (raf + yağlı kayma yolu + binilir kızak),
// kesilebilir FIRTINA AĞAÇLARI (kütük / gövde / tepe / devrik gövde), ŞÖMİNE (soba + taş ocak yeri), kurulum parçaları.
// Sadece görsel + collider + adlı çocuk/pivot; ağ/oynanış kodu bu prefab'ların üstüne kurulur.
// Konumlar: Fener.Visual.StationAnchors ("[M4 sanat]"). Prefab şeması: docs/progress/README.md "M4 sanat".
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class M4Gen
    {
        static readonly Dictionary<string, (Vector3 pos, Quaternion rot)> s_Signs = new Dictionary<string, (Vector3, Quaternion)>();
        static ModelInfo SaveP(MeshBuilder b, string n) => Models.Save(b, n, "Props");
        static ModelInfo SaveI(MeshBuilder b, string n) => Models.Save(b, n, "Items");
        static ModelInfo SaveW(MeshBuilder b, string n) => Models.Save(b, n, "Environment");
        static readonly Color Tar = Pal.Mix(Pal.WoodDeep, Pal.Black, 0.38f);
        static readonly Color Enamel = Pal.Mix(Pal.RoofTeal, Pal.PineDark, 0.35f);
        static readonly Color CableCol = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.25f);
        static readonly Color GreaseCol = Pal.Mix(new Color(0.85f, 0.55f, 0.12f), Pal.WoodDeep, 0.55f);
        static readonly Color GenGreen = Pal.Mix(Pal.ClothGreen, Pal.Iron, 0.25f);
        static readonly Color Cardboard = Pal.Mix(Pal.LhRed, Pal.WoodDeep, 0.28f);

        // ---- jeneratör (yerel: +Z ön, kök = zemin; StationAnchors.GeneratorYaw ile döner)
        public static readonly Vector3 GenFlywheelPivot = new Vector3(-0.66f, 0.45f, 0f);
        public static readonly Vector3 GenCordExit = new Vector3(-0.42f, 0.45f, 0.33f);
        public static readonly Vector3 GenFunnelMouth = new Vector3(0.28f, 1.66f, 0f);
        public static readonly Vector3 GenExhaustTop = new Vector3(-0.12f, 2.98f, -0.38f);
        public static readonly Vector3 GenStatusLamp = new Vector3(0.5f, 0.86f, 0.25f);
        public static readonly Vector3 GenFuelLevelBottom = new Vector3(-0.3f, 1.14f, 0.222f);
        // ---- fişek rampası (yerel)
        public static readonly Vector3 FlarePlungerTop = new Vector3(1.05f, 0.42f, -1.05f);
        public static readonly Vector3 FlareCratePos = new Vector3(-1.3f, 0f, -0.55f);
        // ---- kızak rafı (yerel)
        public const float SledDeckBackZ = -1.5f, SledDeckFrontZ = 0.4f, SledDeckBackY = 1.0f, SledDeckFrontY = 0.6f, SledRampEndZ = 2.1f;
        public static readonly Vector3 SledLeverPivot = new Vector3(0.86f, 0.95f, -1.25f);

        public static void Build()
        {
            s_Signs.Clear();
            Generator();
            LampLine();
            FlareRamp();
            Rail();
            Sled();
            Trees();
            Hearth();
            PartItems();
        }

        // ================================================================== yardımcılar
        static Quaternion RootRot(float yaw) => Quaternion.Euler(0f, yaw, 0f);
        static Vector3 ToLocal(Vector3 root, float yaw, Vector3 world) => Quaternion.Inverse(RootRot(yaw)) * (world - root);
        static Color Chalk => StationGen.ChalkCol;

        static void StakeRing(MeshBuilder b, Vector3 root, float yaw, Vector2[] corners)
        {
            var tops = new List<Vector3>();
            for (int i = 0; i < corners.Length; i++) tops.Add(StationGen.Stake(b, root, yaw, corners[i], 0.55f, 0.06f, i == 0));
            for (int i = 0; i < tops.Count; i++) StationGen.SaggyRope(b, tops[i] + Vector3.down * 0.07f, tops[(i + 1) % tops.Count] + Vector3.down * 0.07f, 0.1f);
        }

        static void SignAt(MeshBuilder b, string key, Vector3 basePos, Vector3 normal, System.Action<MeshBuilder> icon, float boardY = 0.95f)
            => s_Signs[key] = StationGen.SignBoard(b, basePos, normal, boardY, icon);

        static void ChalkAt(MeshBuilder b, Vector3 a, Vector3 c, float w = 0.04f)
        {
            Vector3 d = c - a; d.y = 0; float len = d.magnitude; if (len < 0.01f) return; d /= len;
            Vector3 s = new Vector3(-d.z, 0, d.x) * (w * 0.5f);
            b.Color = Chalk * b.Rand(0.9f, 1.02f);
            b.QuadOut(a - s, c - s, c + s, a + s, Vector3.up);
        }

        /// <summary>Direğe bağlı küçük kâğıt etiket (M3 yağlayıcı gibi). pos = etiket merkezi, n = etiketin ön yüzü (yatay).</summary>
        static void PaperTag(MeshBuilder b, string key, Vector3 pos, Vector3 n, System.Action<MeshBuilder> icon)
        {
            n.y = 0; n.Normalize();
            Quaternion q = Quaternion.LookRotation(n, Vector3.up);
            b.Push(); b.Translate(pos); b.Rotate(q); b.Rotate(0, 0, 5f);
            b.Color = Pal.Paper; b.Box(Vector3.zero, new Vector3(0.3f, 0.19f, 0.006f));
            b.Color = Pal.LhRed; b.Box(new Vector3(0, 0.08f, 0.004f), new Vector3(0.3f, 0.02f, 0.003f));
            if (icon != null) { b.Push(); b.Translate(-0.08f, -0.01f, 0.005f); b.Scale(0.55f); icon(b); b.Pop(); }
            b.Pop();
            s_Signs[key] = (pos + n * 0.006f + Vector3.down * 0.02f, Quaternion.LookRotation(-n, Vector3.up));
        }

        static void HayBale(MeshBuilder b, Vector3 c, float yaw, Vector3 size)
        {
            b.Push(); b.Translate(c); b.Rotate(0, yaw, 0);
            b.Color = GenUtil.Vary(b, Pal.Mix(Pal.GrassDry, Pal.Rope, 0.45f), 0.05f);
            b.BevelBox(Vector3.zero, size, 0.05f);
            b.Color = Pal.Mul(Pal.Rope, 0.75f);
            foreach (float x in new[] { -0.28f, 0.28f }) b.Box(new Vector3(x * size.x, 0, 0), new Vector3(0.03f, size.y + 0.02f, size.z + 0.02f));
            b.Pop();
        }

        static void Bucket(MeshBuilder b, Vector3 p, Color fill)
        {
            b.SetSlot("Metal"); b.Color = Pal.Steel;
            b.Tube(p, 0.15f, 0.18f, 0.135f, 0.165f, 0.3f, 10);
            b.Color = Pal.Iron; b.Cylinder(p + new Vector3(0, 0.005f, 0), 0.15f, 0.15f, 0.02f, 10);
            b.Push(); b.Translate(p + new Vector3(0, 0.3f, 0)); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.17f, 0.008f, 10, 3, 180f); b.Pop();
            b.SetSlot("Main"); b.Color = fill; b.Cylinder(p + new Vector3(0, 0.22f, 0), 0.16f, 0.16f, 0.02f, 10);
        }

        // ---- tabela ikonları (yazı yok: ART_BIBLE)
        static Color Ink => Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
        static void IconBulb(MeshBuilder b)
        {
            b.Color = Ink; b.Box(new Vector3(0, 0.06f, 0), new Vector3(0.12f, 0.025f, 0.004f)); b.Box(new Vector3(0, 0.03f, 0), new Vector3(0.025f, 0.04f, 0.004f));
            b.Color = Pal.FlowerYellow; b.Box(new Vector3(0, -0.02f, 0.001f), new Vector3(0.07f, 0.07f, 0.004f));
            b.Color = Ink; foreach (float a in new[] { -40f, 0f, 40f }) { b.Push(); b.Translate(0, -0.02f, 0.002f); b.Rotate(0, 0, a); b.Box(new Vector3(0, -0.075f, 0), new Vector3(0.012f, 0.035f, 0.004f)); b.Pop(); }
        }
        static void IconBolt(MeshBuilder b)
        {
            b.Color = Ink; b.Box(new Vector3(-0.08f, 0, 0), new Vector3(0.12f, 0.1f, 0.004f));
            b.Color = Pal.FlowerYellow;
            b.TriOut(new Vector3(0.06f, 0.08f, 0.002f), new Vector3(0.02f, -0.005f, 0.002f), new Vector3(0.07f, -0.005f, 0.002f), Vector3.forward);
            b.TriOut(new Vector3(0.05f, 0.005f, 0.002f), new Vector3(0.1f, 0.005f, 0.002f), new Vector3(0.05f, -0.08f, 0.002f), Vector3.forward);
        }
        static void IconFlare(MeshBuilder b)
        {
            b.Color = Pal.ClothRed; b.Push(); b.Rotate(0, 0, -35f); b.Box(Vector3.zero, new Vector3(0.035f, 0.12f, 0.004f)); b.Pop();
            b.Color = Pal.FlowerYellow; b.Box(new Vector3(0.07f, 0.07f, 0.001f), new Vector3(0.05f, 0.05f, 0.004f));
            b.Color = Ink; for (int i = 0; i < 3; i++) b.Box(new Vector3(-0.05f - i * 0.025f, -0.06f - i * 0.02f, 0.001f), new Vector3(0.015f, 0.015f, 0.004f));
        }
        static void IconRail(MeshBuilder b)
        {
            b.Color = Ink; foreach (float x in new[] { -0.05f, 0.05f }) b.Box(new Vector3(x, 0, 0), new Vector3(0.015f, 0.14f, 0.004f));
            for (int i = 0; i < 4; i++) b.Box(new Vector3(0, -0.055f + i * 0.037f, 0.001f), new Vector3(0.15f, 0.012f, 0.004f));
            b.Color = Pal.ClothRed; b.Box(new Vector3(0, 0.08f, 0.002f), new Vector3(0.12f, 0.02f, 0.004f));
        }
        static void IconSled(MeshBuilder b)
        {
            b.Color = Ink; b.Push(); b.Rotate(0, 0, -15f); b.Box(new Vector3(0, -0.04f, 0), new Vector3(0.22f, 0.014f, 0.004f)); b.Box(new Vector3(0, 0.0f, 0), new Vector3(0.18f, 0.03f, 0.004f)); b.Pop();
            b.Color = Pal.ClothRed; b.Box(new Vector3(-0.02f, 0.04f, 0.001f), new Vector3(0.05f, 0.04f, 0.004f));
        }

        // ================================================================== 1) JENERATÖR (sundurma + kablo direği hep var; gövde = parça)
        /// <summary>Jeneratör gövdesi (kızak + motor + alternatör + depo + huni + egzoz). forItem: kablo/egzoz borusu yok.</summary>
        static void GenBodyShape(MeshBuilder b, bool forItem)
        {
            // kızak + taban
            foreach (int s in new[] { -1, 1 }) { b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.Plank(new Vector3(-0.85f, 0.06f, s * 0.42f), new Vector3(0.85f, 0.06f, s * 0.42f), 0.12f, 0.12f, Vector3.up, 0.015f); }
            for (int i = 0; i < 6; i++) { b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.05f); b.BevelBox(new Vector3(-0.75f + i * 0.3f, 0.145f, 0), new Vector3(0.28f, 0.05f, 0.98f), 0.008f); }
            // motor bloğu + soğutma kanatçıkları
            b.SetSlot("Metal");
            b.Color = Pal.Iron; b.BevelBox(new Vector3(-0.35f, 0.42f, 0), new Vector3(0.55f, 0.5f, 0.52f), 0.03f);
            b.Color = Pal.MetalDark; for (int i = 0; i < 7; i++) b.Box(new Vector3(-0.35f, 0.69f + i * 0.04f, 0), new Vector3(0.48f, 0.018f, 0.44f));
            b.Color = Pal.Steel; b.Rod(new Vector3(-0.35f, 0.95f, 0.05f), new Vector3(-0.35f, 1.02f, 0.12f), 0.018f, 6);
            // alternatör (yeşil emaye tambur)
            b.Push(); b.Translate(0.0f, 0.45f, 0f); b.Rotate(0, 0, -90f);
            b.Color = GenGreen; b.Cylinder(Vector3.zero, 0.24f, 0.24f, 0.74f, 14);
            b.Color = Pal.Brass; b.Torus(new Vector3(0, 0.04f, 0), 0.245f, 0.018f, 14, 3); b.Torus(new Vector3(0, 0.7f, 0), 0.245f, 0.018f, 14, 3);
            b.Color = Pal.MetalDark; for (int i = 0; i < 8; i++) { Vector3 o = GenUtil.Polar(i * 45f, 0.245f, 0f); b.Box(o + new Vector3(0, 0.37f, 0), new Vector3(0.03f, 0.5f, 0.03f)); }
            b.Pop();
            b.Color = Pal.Iron; foreach (float x in new[] { 0.15f, 0.6f }) b.Box(new Vector3(x, 0.24f, 0), new Vector3(0.08f, 0.14f, 0.36f));
            // boru çerçeve
            b.Color = Pal.Iron;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) b.Rod(new Vector3(sx * 0.82f, 0.17f, sz * 0.47f), new Vector3(sx * 0.82f, 1.0f, sz * 0.47f), 0.025f, 6);
            foreach (int sz in new[] { -1, 1 }) b.Rod(new Vector3(-0.82f, 1.0f, sz * 0.47f), new Vector3(0.82f, 1.0f, sz * 0.47f), 0.025f, 6);
            foreach (int sx in new[] { -1, 1 }) b.Rod(new Vector3(sx * 0.82f, 1.0f, -0.47f), new Vector3(sx * 0.82f, 1.0f, 0.47f), 0.025f, 6);
            // yakıt deposu (kırmızı, yatay) + bantlar + dolum boynu + huni
            b.Push(); b.Translate(-0.55f, 1.18f, 0f); b.Rotate(0, 0, -90f);
            b.Color = Pal.LhRed; b.Cylinder(Vector3.zero, 0.21f, 0.21f, 1.1f, 14);
            b.Color = Pal.LhRedDark; b.Torus(new Vector3(0, 0.01f, 0), 0.2f, 0.025f, 14, 3); b.Torus(new Vector3(0, 1.09f, 0), 0.2f, 0.025f, 14, 3);
            b.Pop();
            b.Color = Pal.Iron; foreach (float x in new[] { -0.32f, 0.3f }) { b.Push(); b.Translate(x, 1.18f, 0); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.218f, 0.016f, 14, 3); b.Pop(); }
            b.Color = Pal.Steel; b.Cylinder(new Vector3(0.28f, 1.36f, 0), 0.045f, 0.045f, 0.08f, 8);
            b.Push(); b.Translate(0.28f, 1.42f, 0f);
            b.Lathe(new List<Vector2> { new Vector2(0.04f, 0f), new Vector2(0.05f, 0.04f), new Vector2(0.2f, 0.22f), new Vector2(0.215f, 0.24f) }, 12, 0, k => GenUtil.Vary(b, Pal.Steel, 0.04f));
            b.Lathe(new List<Vector2> { new Vector2(0.2f, 0.24f), new Vector2(0.185f, 0.22f), new Vector2(0.04f, 0.05f), new Vector2(0.03f, 0.01f) }, 12, 0, k => Pal.Mix(Pal.Steel, Pal.MetalDark, 0.4f));
            b.Pop();
            // seviye camı çerçevesi (sıvı ayrı: FuelLevel)
            b.Color = Pal.Brass; b.Box(new Vector3(-0.3f, 1.18f, 0.205f), new Vector3(0.36f, 0.11f, 0.02f));
            b.SetSlot("Main"); b.Color = GenUtil.DarkGlassColor; b.Box(new Vector3(-0.3f, 1.18f, 0.214f), new Vector3(0.3f, 0.08f, 0.006f));
            b.SetSlot("Metal");
            // kontrol paneli (ön, alternatör üstü) + kadran + şalter + durum lambası yuvası
            b.Color = Pal.MetalDark; b.Box(new Vector3(0.36f, 0.62f, 0.27f), new Vector3(0.42f, 0.32f, 0.03f));
            b.Color = Pal.Brass; b.Push(); b.Translate(0.24f, 0.65f, 0.285f); b.Rotate(90f, 0, 0); b.Tube(Vector3.zero, 0.075f, 0.075f, 0.06f, 0.06f, 0.02f, 12); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.Cream; b.Push(); b.Translate(0.24f, 0.65f, 0.288f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, 0.062f, 0.062f, 0.008f, 12); b.Pop();
            b.Color = Pal.Black; b.Push(); b.Translate(0.24f, 0.65f, 0.298f); b.Rotate(0, 0, 35f); b.Box(new Vector3(0, 0.025f, 0), new Vector3(0.008f, 0.05f, 0.004f)); b.Pop();
            b.SetSlot("Metal"); b.Color = Pal.Iron; b.Box(new Vector3(0.46f, 0.55f, 0.29f), new Vector3(0.05f, 0.08f, 0.02f));
            b.Color = Pal.ClothRed; b.Rod(new Vector3(0.46f, 0.55f, 0.3f), new Vector3(0.46f, 0.6f, 0.35f), 0.01f, 5);
            b.Color = Pal.Iron; b.Cylinder(new Vector3(GenStatusLamp.x, 0.77f, GenStatusLamp.z), 0.055f, 0.05f, 0.04f, 8);
            for (int i = 0; i < 4; i++) { Vector3 o = GenUtil.Polar(i * 90f + 45f, 0.05f, 0f); b.Rod(new Vector3(GenStatusLamp.x, 0.8f, GenStatusLamp.z) + o, GenStatusLamp + new Vector3(0, 0.06f, 0), 0.006f, 3); }
            // geri sarmalı marş kutusu (çekme ipi burada çıkar)
            b.Color = Pal.LhRed; b.Push(); b.Translate(GenCordExit.x, GenCordExit.y, 0.265f); b.Rotate(90f, 0, 0); b.Cylinder(Vector3.zero, 0.12f, 0.12f, 0.05f, 12); b.Pop();
            b.Color = Pal.MetalDark; b.Push(); b.Translate(GenCordExit.x, GenCordExit.y, 0.312f); b.Rotate(90f, 0, 0); b.Torus(Vector3.zero, 0.03f, 0.01f, 8, 3); b.Pop();
            // volan koruması
            b.Color = Pal.Iron; b.Push(); b.Translate(GenFlywheelPivot.x - 0.06f, GenFlywheelPivot.y, 0f); b.Rotate(0, 0, 90f); b.Torus(Vector3.zero, 0.27f, 0.015f, 12, 3); b.Pop();
            // susturucu + egzoz borusu (sundurma çatısından çıkar)
            b.Color = Pal.Rust; b.Push(); b.Translate(-0.55f, 0.62f, -0.38f); b.Rotate(0, 0, -90f); b.Cylinder(Vector3.zero, 0.075f, 0.075f, 0.45f, 10); b.Pop();
            b.Color = Pal.MetalDark; b.Rod(new Vector3(-0.35f, 0.62f, -0.26f), new Vector3(-0.35f, 0.62f, -0.36f), 0.03f, 6);
            if (!forItem)
            {
                b.Color = Pal.Mix(Pal.Rust, Pal.MetalDark, 0.4f);
                b.Rod(new Vector3(-0.12f, 0.62f, -0.38f), new Vector3(-0.12f, GenExhaustTop.y - 0.12f, -0.38f), 0.035f, 8);
                b.Color = Pal.MetalDark; b.Cone(new Vector3(-0.12f, GenExhaustTop.y - 0.1f, -0.38f), 0.09f, 0.08f, 8);
                foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(-0.12f + s * 0.06f, GenExhaustTop.y - 0.16f, -0.38f), new Vector3(-0.12f + s * 0.06f, GenExhaustTop.y - 0.1f, -0.38f), 0.006f, 3);
                // kablo: panel → zemin → direk dibi (direğin üstüne çıkan kısmı sundurmada)
                b.SetSlot("Main"); b.Color = CableCol;
                Vector3 m = StationAnchors.GeneratorMastLocal;
                b.Rod(new Vector3(0.6f, 0.62f, 0.27f), new Vector3(0.86f, 0.35f, 0.4f), 0.016f, 5);
                b.Rod(new Vector3(0.86f, 0.35f, 0.4f), new Vector3(0.95f, 0.03f, 0.45f), 0.016f, 5);
                b.Rod(new Vector3(0.95f, 0.03f, 0.45f), new Vector3(m.x - 0.12f, 0.03f, m.z), 0.016f, 5);
                b.Rod(new Vector3(m.x - 0.12f, 0.03f, m.z), new Vector3(m.x - 0.1f, 0.6f, m.z), 0.016f, 5);
            }
            else
            {
                b.Color = Pal.Mix(Pal.Rust, Pal.MetalDark, 0.4f); b.Rod(new Vector3(-0.12f, 0.62f, -0.38f), new Vector3(-0.12f, 0.95f, -0.38f), 0.035f, 8);
            }
            b.SetSlot("Main");
            // ambar damgası (yıldız/çapa yok — yalnız beyaz şerit + tarih yerine 3 çentik)
            b.Color = Pal.LhWhite; b.Box(new Vector3(-0.55f, 1.18f, -0.212f), new Vector3(0.3f, 0.05f, 0.004f));
        }

        static void Generator()
        {
            Vector3 root = StationAnchors.GeneratorPos; float yaw = StationAnchors.GeneratorYaw;
            var b = new MeshBuilder(4001) { Jitter = 0.03f };
            GenBodyShape(b, false);
            SaveP(b, "Gen_Body");

            var fw = new MeshBuilder(4002) { Jitter = 0.02f };   // volan (pivot aks; yerel X'te döner)
            fw.SetSlot("Metal"); fw.Push(); fw.Rotate(0, 0, 90f);
            fw.Color = Pal.MetalDark; fw.Cylinder(new Vector3(0, -0.03f, 0), 0.22f, 0.22f, 0.06f, 16);
            fw.Color = Pal.Iron; fw.Tube(new Vector3(0, -0.035f, 0), 0.23f, 0.23f, 0.17f, 0.17f, 0.07f, 16);
            fw.Color = Pal.Steel; fw.Cylinder(new Vector3(0, -0.05f, 0), 0.04f, 0.04f, 0.1f, 8);
            fw.Pop();
            fw.SetSlot("Main"); fw.Color = Pal.ClothRed; fw.Box(new Vector3(-0.04f, 0.15f, 0f), new Vector3(0.02f, 0.06f, 0.04f));
            SaveP(fw, "Gen_Flywheel");

            var pc = new MeshBuilder(4003) { Jitter = 0.02f };   // çekme kolu (T sap; pivot ip çıkışı; çekmek = yerel +Z)
            pc.Color = Pal.Rope; pc.Rod(Vector3.zero, new Vector3(0, 0, 0.07f), 0.008f, 4);
            pc.Color = Pal.ClothRed; pc.Rod(new Vector3(-0.07f, 0, 0.08f), new Vector3(0.07f, 0, 0.08f), 0.02f, 8);
            pc.Color = Pal.MetalDark; pc.Box(new Vector3(0, 0, 0.075f), new Vector3(0.03f, 0.03f, 0.02f));
            SaveP(pc, "Gen_PullHandle");
            var cd = new MeshBuilder(4004) { Jitter = 0f };      // ip: 1 m, +Z boyunca (Z ölçeği = çekilen boy)
            cd.Color = Pal.Rope; cd.Cylinder(Vector3.zero, 0.006f, 0.006f, 1f, 5, false, false); cd.Deform(v => new Vector3(v.x, -v.z, v.y));
            Models.Save(cd, "Gen_Cord", "Props", false, 180f, 0.01f);

            var sg = new MeshBuilder(4005) { Jitter = 0f };
            sg.SetSlot("Lamp"); sg.Color = new Color(0.55f, 1f, 0.45f); sg.Sphere(Vector3.zero, 0.045f, 8, 5);
            SaveP(sg, "Gen_StatusGlow");
            var fl = new MeshBuilder(4006) { Jitter = 0f };      // seviye camındaki yakıt (pivot alt; Y ölçeği 0..1)
            fl.SetSlot("Lamp"); fl.Color = Pal.Mix(new Color(0.85f, 0.55f, 0.12f), Pal.FuelRed, 0.3f) * 0.75f; fl.Box(new Vector3(0, 0.04f, 0), new Vector3(0.28f, 0.08f, 0.006f));
            SaveP(fl, "Gen_FuelLevel");

            // ---- sundurma + kablo direği (her zaman; boşken de "jeneratör buraya" der)
            var sh = new MeshBuilder(4007) { Jitter = 0.04f };
            float zb = -1.38f, zf = 0.95f, yb = 2.6f, yf = 2.12f;
            sh.Color = Pal.WoodDark; sh.Plank(new Vector3(-1.25f, yb - 0.08f, zb + 0.04f), new Vector3(1.25f, yb - 0.08f, zb + 0.04f), 0.14f, 0.16f, Vector3.forward, 0.015f);
            foreach (int s in new[] { -1, 1 })
            {
                sh.Color = GenUtil.Vary(sh, Pal.Wood, 0.05f); sh.BevelBoxBottom(new Vector3(s * 1.05f, -0.1f, 0.75f), new Vector3(0.12f, yf + 0.1f, 0.12f), 0.015f);
                sh.Color = Pal.WoodDark; sh.Plank(new Vector3(s * 1.05f, yf - 0.55f, 0.75f), new Vector3(s * 1.05f, yf - 0.1f, 0.3f), 0.07f, 0.06f, Vector3.right);
                sh.Color = Pal.StoneDark; sh.BevelBoxBottom(new Vector3(s * 1.05f, -0.1f, 0.75f), new Vector3(0.24f, 0.18f, 0.24f), 0.03f);
            }
            sh.Color = Pal.WoodDark; sh.Plank(new Vector3(-1.25f, yf - 0.02f, 0.75f), new Vector3(1.25f, yf - 0.02f, 0.75f), 0.12f, 0.14f, Vector3.up, 0.015f);
            Vector3 d = new Vector3(0, yf - yb, zf - zb); Vector3 rn = Vector3.Cross(d.normalized, Vector3.right).normalized; if (rn.y < 0) rn = -rn;
            for (int i = 0; i < 4; i++) { float x = -1.15f + i * 0.766f; sh.Color = GenUtil.Vary(sh, Pal.WoodDark, 0.05f); sh.Plank(new Vector3(x, yb, zb), new Vector3(x, yf - 0.04f, zf), 0.07f, 0.1f, rn); }
            sh.SetSlot("Metal");
            for (int i = 0; i < 8; i++)
            {
                float x = -1.3f + (i + 0.5f) * 0.325f;
                sh.Color = GenUtil.Vary(sh, i % 3 == 0 ? Pal.Rust : Pal.Mix(Pal.Iron, Pal.Steel, 0.35f), 0.06f);
                sh.Plank(new Vector3(x, yb + 0.07f, zb - 0.06f) + rn * 0.0f, new Vector3(x, yf + 0.02f, zf + 0.08f), 0.33f, 0.02f, rn);
                sh.Color = Pal.Mul(sh.Color, 0.8f); sh.Plank(new Vector3(x + 0.16f, yb + 0.085f, zb - 0.06f), new Vector3(x + 0.16f, yf + 0.035f, zf + 0.08f), 0.03f, 0.03f, rn);
            }
            // çatı deliği (egzoz) kenarlığı
            float tRoof = Mathf.InverseLerp(zb, zf, GenExhaustTop.z); float yRoof = Mathf.Lerp(yb, yf, tRoof) + 0.1f;
            sh.Color = Pal.MetalDark; sh.Push(); sh.TRS(new Vector3(GenExhaustTop.x, yRoof, GenExhaustTop.z), Quaternion.FromToRotation(Vector3.up, rn), Vector3.one); sh.Torus(Vector3.zero, 0.07f, 0.02f, 10, 3); sh.Pop();
            sh.SetSlot("Main");
            // kablo direği (katranlı ahşap) + izolatör + direkten aşağı kablo + bağlantı kutusu
            Vector3 mp = StationAnchors.GeneratorMastLocal; float H = StationAnchors.GeneratorMastHeight;
            sh.Color = Tar; sh.Cylinder(new Vector3(mp.x, -0.4f, mp.z), 0.12f, 0.09f, H - 0.3f + 0.4f, 7);
            sh.Color = Pal.StoneDark; for (int i = 0; i < 5; i++) sh.Icosphere(new Vector3(mp.x, 0.05f, mp.z) + GenUtil.Polar(i * 72f + 10f, 0.22f, 0f), Vector3.one * sh.Rand(0.09f, 0.13f), 0);
            sh.Color = Pal.WoodDark; sh.Plank(new Vector3(mp.x, H - 0.45f, mp.z - 0.35f), new Vector3(mp.x, H - 0.45f, mp.z + 0.35f), 0.08f, 0.08f, Vector3.up);
            Insulator(sh, new Vector3(mp.x, H - 0.3f, mp.z));
            sh.Color = CableCol; sh.Rod(new Vector3(mp.x - 0.1f, 0.6f, mp.z), new Vector3(mp.x - 0.1f, H - 0.55f, mp.z), 0.016f, 5);
            sh.Rod(new Vector3(mp.x - 0.1f, H - 0.55f, mp.z), new Vector3(mp.x, H - 0.12f, mp.z), 0.016f, 5);
            sh.SetSlot("Metal"); sh.Color = Pal.Steel; sh.BevelBox(new Vector3(mp.x - 0.14f, 1.2f, mp.z), new Vector3(0.1f, 0.22f, 0.18f), 0.01f);
            sh.Color = Pal.FlowerYellow; sh.Box(new Vector3(mp.x - 0.195f, 1.22f, mp.z), new Vector3(0.004f, 0.06f, 0.06f));
            for (int i = 0; i < 4; i++) { sh.Color = Pal.Iron; sh.Torus(new Vector3(mp.x, 1.6f + i * 0.7f, mp.z), 0.105f, 0.008f, 8, 3); }
            sh.SetSlot("Main");
            SaveP(sh, "Gen_Shelter");

            // ---- boş nokta: tebeşir ayak izi + çapraz + kazık/ip + tabela (sundurmanın altında)
            var e = new MeshBuilder(4008) { Jitter = 0.03f };
            Vector2[] fp = { new Vector2(-0.85f, -0.5f), new Vector2(0.85f, -0.5f), new Vector2(0.85f, 0.5f), new Vector2(-0.85f, 0.5f) };
            StationGen.ChalkPoly(e, root, yaw, fp, true);
            StationGen.ChalkLine(e, root, yaw, fp[0], fp[2]); StationGen.ChalkLine(e, root, yaw, fp[1], fp[3]);
            // şimşek (tebeşir)
            StationGen.ChalkLine(e, root, yaw, new Vector2(0.1f, 0.85f), new Vector2(-0.12f, 0.62f), 0.06f); StationGen.ChalkLine(e, root, yaw, new Vector2(-0.12f, 0.62f), new Vector2(0.08f, 0.62f), 0.06f); StationGen.ChalkLine(e, root, yaw, new Vector2(0.08f, 0.62f), new Vector2(-0.14f, 0.38f), 0.06f);
            StakeRing(e, root, yaw, new[] { new Vector2(-0.95f, -1.15f), new Vector2(0.95f, -1.15f), new Vector2(0.95f, 0.62f), new Vector2(-0.95f, 0.62f) });
            SignAt(e, "GenMark", StationGen.OnGround(root, yaw, new Vector2(-1.5f, 1.05f)), Vector3.forward, IconBolt);
            SaveW(e, "GenMark");
        }

        static void Insulator(MeshBuilder b, Vector3 basePos)
        {
            b.SetSlot("Metal"); b.Color = Pal.Iron; b.Cylinder(basePos, 0.014f, 0.014f, 0.12f, 5);
            b.SetSlot("Glossy"); b.Color = Pal.Porcelain;
            b.Cylinder(basePos + new Vector3(0, 0.08f, 0), 0.05f, 0.032f, 0.1f, 8);
            b.Torus(basePos + new Vector3(0, 0.1f, 0), 0.05f, 0.012f, 8, 3);
            b.Sphere(basePos + new Vector3(0, 0.19f, 0), 0.03f, 6, 3);
            b.SetSlot("Main");
        }

        // ================================================================== 2) LAMBA HATTI (13 direk; her direk kendi yerinde, yaw 0)
        static void LampHeadShape(MeshBuilder b)
        {
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            b.Cylinder(new Vector3(0, -0.09f, 0), 0.025f, 0.025f, 0.09f, 6);
            b.Push(); b.Rotate(90f, 0, 0); b.Torus(new Vector3(0, 0, 0.0f), 0.035f, 0.01f, 8, 3); b.Pop();
            b.SetSlot("Glossy");
            b.Push(); b.Translate(0, -0.08f, 0); b.Rotate(180f, 0, 0);
            b.Lathe(new List<Vector2> { new Vector2(0.035f, 0f), new Vector2(0.08f, 0.04f), new Vector2(0.2f, 0.14f), new Vector2(0.3f, 0.22f), new Vector2(0.315f, 0.245f) }, 14, 0, k => GenUtil.Vary(b, Enamel, 0.03f));
            b.Lathe(new List<Vector2> { new Vector2(0.3f, 0.245f), new Vector2(0.285f, 0.225f), new Vector2(0.19f, 0.15f), new Vector2(0.07f, 0.05f), new Vector2(0.03f, 0.01f) }, 14, 0, k => Pal.Mix(Pal.Cream, Pal.White, 0.3f));
            b.Pop();
            b.SetSlot("Metal"); b.Color = Pal.Brass;
            b.Torus(new Vector3(0, -0.325f, 0), 0.31f, 0.014f, 16, 3);
            b.Cylinder(new Vector3(0, -0.31f, 0), 0.045f, 0.04f, 0.07f, 8);
            b.Color = Pal.Iron;
            for (int i = 0; i < 4; i++) { Vector3 o = GenUtil.Polar(i * 90f + 45f, 1f, 0f); b.Rod(o * 0.2f + Vector3.down * 0.3f, o * 0.07f + Vector3.down * 0.6f, 0.007f, 3); }
            b.Torus(new Vector3(0, -0.6f, 0), 0.07f, 0.008f, 8, 3);
            b.Sphere(new Vector3(0, -0.62f, 0), 0.02f, 6, 3);
            b.SetSlot("Main");
        }

        static void LampLine()
        {
            var h = new MeshBuilder(4101) { Jitter = 0.02f };
            LampHeadShape(h); SaveP(h, "LampHead");
            var g0 = new MeshBuilder(4102) { Jitter = 0f };
            g0.Color = Pal.Mix(GenUtil.DarkGlassColor, Pal.Cream, 0.3f); g0.Sphere(new Vector3(0, -StationAnchors.LampHeadDrop, 0), 0.115f, 10, 6, new Vector3(1f, 1.15f, 1f));
            SaveP(g0, "LampHead_GlassOff");
            var g1 = new MeshBuilder(4103) { Jitter = 0f };
            g1.SetSlot("Lamp"); g1.Color = Pal.Glow; g1.Sphere(new Vector3(0, -StationAnchors.LampHeadDrop, 0), 0.118f, 10, 6, new Vector3(1f, 1.15f, 1f));
            SaveP(g1, "LampHead_GlassOn");

            float H = StationAnchors.LampPostHeight;
            for (int i = 0; i < StationAnchors.LampPostCount; i++)
            {
                Vector3 root = StationAnchors.LampPostPos(i);
                Vector3 a = StationAnchors.LampArmDir(i);
                Vector3 r = Quaternion.Euler(0f, StationAnchors.LampArmYaw(i), 0f) * Vector3.right;
                var b = new MeshBuilder(4110 + i) { Jitter = 0.025f };
                // direk + taş yaka + şapka
                b.Color = GenUtil.Vary(b, Tar, 0.05f); b.Cylinder(new Vector3(0, -0.45f, 0), 0.12f, 0.095f, H + 0.45f, 7, true, true, b.Rand(0, 50));
                b.Color = Pal.StoneDark; for (int k = 0; k < 5; k++) { Vector3 o = GenUtil.Polar(k * 72f + b.Rand(-15f, 15f), 0.2f, 0f); b.Icosphere(o + new Vector3(0, StationGen.GroundLocal(root, 0f, new Vector2(o.x, o.z)) + 0.02f, 0), Vector3.one * b.Rand(0.08f, 0.12f), 0); }
                b.SetSlot("Metal"); b.Color = Pal.MetalDark; b.Cone(new Vector3(0, H, 0), 0.115f, 0.08f, 7); b.SetSlot("Main");
                // travers + payandalar + 2 izolatör (kablo sağdakine bağlanır = StationAnchors.LampCableTop)
                b.Color = Pal.WoodDark; b.Plank(r * -0.42f + Vector3.up * (H - 0.2f), r * 0.42f + Vector3.up * (H - 0.2f), 0.09f, 0.09f, Vector3.up, 0.01f);
                foreach (int s in new[] { -1, 1 }) b.Plank(r * (s * 0.3f) + Vector3.up * (H - 0.24f), Vector3.up * (H - 0.55f) + r * (s * 0.06f), 0.04f, 0.03f, a);
                foreach (int s in new[] { -1, 1 }) Insulator(b, r * (s * 0.32f) + Vector3.up * (H - 0.21f));
                // demir kol (patikaya) + kıvrık payanda + bilezikler + çıplak bağlantı plakası
                b.SetSlot("Metal"); b.Color = Pal.Iron;
                Vector3 tip = a * StationAnchors.LampArmLength + Vector3.up * StationAnchors.LampMountHeight;
                b.Rod(a * 0.08f + Vector3.up * 3.38f, tip + Vector3.up * 0.02f, 0.024f, 6);
                b.Rod(a * 0.08f + Vector3.up * 2.86f, a * 0.62f + Vector3.up * 3.47f, 0.016f, 5);
                b.Push(); b.Translate(a * 0.34f + Vector3.up * 3.2f); b.Rotate(Quaternion.LookRotation(r, Vector3.up)); b.Torus(Vector3.zero, 0.09f, 0.01f, 10, 3, 260f); b.Pop();
                foreach (float y in new[] { 2.86f, 3.38f }) b.Torus(new Vector3(0, y, 0), 0.108f, 0.012f, 8, 3);
                b.Color = Pal.MetalDark; b.Cylinder(tip + new Vector3(0, -0.02f, 0), 0.07f, 0.06f, 0.035f, 8);
                b.Push(); b.Translate(tip + new Vector3(0, -0.05f, 0)); b.Rotate(Quaternion.LookRotation(r, Vector3.up)); b.Torus(Vector3.zero, 0.03f, 0.008f, 8, 3); b.Pop();
                b.SetSlot("Main"); b.Color = CableCol;
                foreach (int s in new[] { -1, 1 }) b.Rod(tip + r * (s * 0.025f) - Vector3.up * 0.02f, tip + r * (s * 0.04f) - Vector3.up * 0.2f, 0.006f, 3);
                // direkten kola inen kablo (izolatör → kol dibi → kol boyunca)
                b.Rod(r * 0.32f + Vector3.up * (H - 0.1f), Vector3.up * (H - 0.5f) + r * 0.11f, 0.012f, 4);
                b.Rod(Vector3.up * (H - 0.5f) + r * 0.11f, a * 0.1f + Vector3.up * 3.42f + r * 0.03f, 0.012f, 4);
                // emaye numara plakası (yazı yok: kırmızı şerit + çentikler = direk no)
                b.Push(); b.TRS(a * 0.106f + Vector3.up * 2.2f, Quaternion.LookRotation(a, Vector3.up), Vector3.one);
                b.Color = Pal.Cream; b.BevelBox(Vector3.zero, new Vector3(0.15f, 0.1f, 0.01f), 0.003f);
                b.Color = Pal.LhRed; b.Box(new Vector3(0, 0.035f, 0.006f), new Vector3(0.15f, 0.02f, 0.003f));
                b.Color = Pal.Black; int nn = i + 1; for (int q = 0; q < Mathf.Min(nn, 7); q++) b.Box(new Vector3(-0.055f + q * 0.018f, -0.012f, 0.006f), new Vector3(0.008f, 0.04f, 0.003f));
                for (int q = 7; q < nn; q++) b.Box(new Vector3(-0.055f + (q - 7) * 0.018f, -0.042f, 0.006f), new Vector3(0.008f, 0.012f, 0.003f));
                b.Pop();
                SaveW(b, "LampPost_" + (i + 1));

                // boş: kâğıt etiket (direğe iple bağlı) + dipte tebeşir halka + kol ucunda kırmızı bez
                var e = new MeshBuilder(4140 + i) { Jitter = 0.02f };
                e.Color = Pal.Rope; e.Torus(new Vector3(0, 1.62f, 0), 0.112f, 0.012f, 8, 3);
                e.Rod(a * 0.11f + Vector3.up * 1.62f, a * 0.13f + Vector3.up * 1.56f, 0.005f, 3);
                PaperTag(e, "LampPostMark_" + (i + 1), a * 0.133f + Vector3.up * 1.45f, a, IconBulb);
                for (int k = 0; k < 12; k++)
                {
                    float a0 = k * 30f, a1 = a0 + 19f;
                    Vector3 p0 = GenUtil.Polar(a0, 0.55f, 0f), p1 = GenUtil.Polar(a1, 0.55f, 0f);
                    p0.y = StationGen.GroundLocal(root, 0f, new Vector2(p0.x, p0.z)) + 0.035f; p1.y = StationGen.GroundLocal(root, 0f, new Vector2(p1.x, p1.z)) + 0.035f;
                    ChalkAt(e, p0, p1);
                }
                e.Color = Pal.ClothRed; e.Push(); e.Translate(tip + new Vector3(0, -0.05f, 0)); e.Rotate(Quaternion.LookRotation(a, Vector3.up)); e.Rotate(8f, 0, 0); e.Box(new Vector3(0, -0.14f, 0), new Vector3(0.06f, 0.26f, 0.008f)); e.Pop();
                SaveW(e, "LampPostMark_" + (i + 1));

                // gelen kablo (kaynak izolatörü → bu direk izolatörü), sarkık
                var c = new MeshBuilder(4170 + i) { Jitter = 0f };
                c.Color = CableCol;
                const int segs = 18;
                Vector3 prev = StationAnchors.LampCablePoint(i, 0f) - root;
                for (int s = 1; s <= segs; s++) { Vector3 p = StationAnchors.LampCablePoint(i, s / (float)segs) - root; c.Rod(prev, p, 0.014f, 4, s == 1 || s == segs); prev = p; }
                SaveW(c, "LampCable_" + (i + 1));
            }
        }

        // ================================================================== 3) FENER FİŞEĞİ RAMPASI (absürt)
        static float FlareDeckY(float z) => Mathf.Lerp(0.32f, 1.02f, Mathf.InverseLerp(-0.95f, 0.95f, z));
        public static Vector3 FlareTubeBase(int i) { float x = -0.66f + i * 0.44f, z = -0.38f; return new Vector3(x, FlareDeckY(z) + 0.06f, z); }
        public static Quaternion FlareTubeRot(int i) => Quaternion.Euler(-StationAnchors.FlareTubeElevation, StationAnchors.FlareTubeYaw[i], 0f);
        public const float FlareTubeLen = 1.15f;

        static void FlareRamp()
        {
            Vector3 root = StationAnchors.FlareRampPos; float yaw = StationAnchors.FlareRampYaw;
            var b = new MeshBuilder(4201) { Jitter = 0.04f };
            // kızak ayakları (zemine oturur) + ön kıvrık uçlar
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p0 = StationGen.OnGround(root, yaw, new Vector2(s * 0.75f, -1.15f), 0.07f), p1 = StationGen.OnGround(root, yaw, new Vector2(s * 0.75f, 1.05f), 0.07f);
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.Plank(p0, p1, 0.14f, 0.14f, Vector3.up, 0.015f);
                b.Plank(p1 - new Vector3(0, 0.02f, 0.05f), p1 + new Vector3(0, 0.18f, 0.22f), 0.12f, 0.1f, Vector3.up, 0.01f);
                // dikmeler (kızaktan güverteye)
                foreach (float z in new[] { -0.8f, 0.05f, 0.8f })
                {
                    float g = StationGen.GroundLocal(root, yaw, new Vector2(s * 0.75f, z));
                    b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f); b.BevelBoxBottom(new Vector3(s * 0.75f, g + 0.1f, z), new Vector3(0.1f, FlareDeckY(z) - g - 0.12f, 0.1f), 0.01f);
                }
                b.Color = Pal.WoodDark; b.Plank(new Vector3(s * 0.75f, FlareDeckY(-0.8f) - 0.25f, -0.8f), new Vector3(s * 0.75f, FlareDeckY(0.8f) - 0.15f, 0.8f), 0.06f, 0.05f, Vector3.right);
            }
            // eğimli güverte tahtaları
            for (int i = 0; i < 7; i++)
            {
                float x = -0.84f + i * 0.28f;
                b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                b.Plank(new Vector3(x, FlareDeckY(-0.95f), -0.95f), new Vector3(x, FlareDeckY(0.95f), 0.95f), 0.26f, 0.05f, new Vector3(0, 1f, -0.37f).normalized, 0.008f);
            }
            foreach (float z in new[] { -0.9f, 0.9f }) { b.Color = Pal.WoodDark; b.Plank(new Vector3(-0.92f, FlareDeckY(z) - 0.05f, z), new Vector3(0.92f, FlareDeckY(z) - 0.05f, z), 0.1f, 0.08f, Vector3.up, 0.01f); }
            // tüp beşikleri (her tüpün ortasına dikme + U yuva)
            for (int i = 0; i < StationAnchors.FlareTubes; i++)
            {
                Vector3 bs = FlareTubeBase(i), dir = FlareTubeRot(i) * Vector3.forward, mid = bs + dir * 0.5f;
                float dy = FlareDeckY(Mathf.Clamp(mid.z, -0.9f, 0.9f));
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.Plank(new Vector3(mid.x, dy, mid.z), mid - new Vector3(0, 0.07f, 0), 0.06f, 0.06f, Vector3.forward);
                b.SetSlot("Metal"); b.Color = Pal.Iron;
                b.Push(); b.TRS(mid, Quaternion.LookRotation(dir, Vector3.up), Vector3.one); b.Torus(Vector3.zero, 0.085f, 0.012f, 10, 3); b.Pop();
                b.Push(); b.TRS(bs + dir * 0.03f, Quaternion.LookRotation(dir, Vector3.up), Vector3.one); b.Torus(Vector3.zero, 0.085f, 0.012f, 10, 3); b.Pop();
                b.SetSlot("Main");
            }
            // fünye kutusu (T kollu bastırmalı) + tüplere giden kablo
            {
                Vector3 pb = new Vector3(FlarePlungerTop.x, StationGen.GroundLocal(root, yaw, new Vector2(FlarePlungerTop.x, FlarePlungerTop.z)), FlarePlungerTop.z);
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.BevelBoxBottom(pb - new Vector3(0, 0.02f, 0), new Vector3(0.32f, FlarePlungerTop.y - pb.y + 0.02f, 0.26f), 0.02f);
                b.Color = Pal.LhRed; b.Box(new Vector3(pb.x, pb.y + (FlarePlungerTop.y - pb.y) * 0.55f, pb.z - 0.132f), new Vector3(0.3f, 0.06f, 0.006f));
                b.SetSlot("Metal"); b.Color = Pal.Brass; foreach (int s in new[] { -1, 1 }) b.Cylinder(new Vector3(pb.x + s * 0.1f, FlarePlungerTop.y, pb.z + 0.08f), 0.015f, 0.015f, 0.03f, 6); b.SetSlot("Main");
                b.Color = CableCol; Vector3 w0 = new Vector3(pb.x + 0.1f, FlarePlungerTop.y + 0.02f, pb.z + 0.08f), w1 = new Vector3(0.75f, StationGen.GroundLocal(root, yaw, new Vector2(0.75f, -1.0f)) + 0.05f, -1.0f);
                b.Rod(w0, w1, 0.008f, 3); b.Rod(w1, FlareTubeBase(3) + new Vector3(0.05f, -0.02f, -0.05f), 0.008f, 3);
                for (int i = 0; i < 3; i++) b.Rod(FlareTubeBase(i) + new Vector3(0.05f, -0.03f, -0.05f), FlareTubeBase(i + 1) + new Vector3(-0.05f, -0.03f, -0.05f), 0.007f, 3);
            }
            // kum torbaları + su kovası (yangın "önlemi") + çizgili uyarı tahtası (yazı yok)
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { Vector3 p = StationGen.OnGround(root, yaw, new Vector2(s * 0.75f + s * 0.15f * k, -1.32f + k * 0.1f), 0.1f + k * 0.12f); b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Sand, Pal.Rope, 0.4f), 0.05f); b.Icosphere(p, new Vector3(0.24f, 0.12f, 0.17f), 1); }
            Bucket(b, StationGen.OnGround(root, yaw, new Vector2(1.3f, 0.45f)), Pal.Mix(Pal.ClothBlue, Pal.Steel, 0.35f));
            {
                Vector3 sp = StationGen.OnGround(root, yaw, new Vector2(-1.15f, -1.35f));
                b.Color = Pal.WoodDark; b.BevelBoxBottom(sp - new Vector3(0, 0.25f, 0), new Vector3(0.06f, 1.55f, 0.06f), 0.01f);
                b.Push(); b.Translate(sp + new Vector3(0, 1.15f, -0.04f)); b.Rotate(0, 180f, 4f);
                b.Color = Pal.LhWhite; b.BevelBox(Vector3.zero, new Vector3(0.5f, 0.3f, 0.03f), 0.006f);
                b.Color = Pal.LhRed; for (int k = 0; k < 4; k++) { b.Push(); b.Translate(-0.18f + k * 0.12f, 0, 0.017f); b.Rotate(0, 0, 40f); b.Box(Vector3.zero, new Vector3(0.05f, 0.36f, 0.004f)); b.Pop(); }
                b.Pop();
            }
            SaveW(b, "Flare_Rack");

            var t = new MeshBuilder(4202) { Jitter = 0.02f };   // tek tüp: pivot taban, +Z boyunca
            t.Push(); t.Rotate(90f, 0, 0);
            t.Color = Cardboard; t.Tube(Vector3.zero, 0.075f, 0.072f, 0.06f, 0.058f, FlareTubeLen, 12);
            t.Color = Pal.Rope; foreach (float y in new[] { 0.22f, 0.62f, 0.95f }) t.Torus(new Vector3(0, y, 0), 0.077f, 0.012f, 12, 3);
            t.SetSlot("Metal"); t.Color = Pal.Brass; t.Torus(new Vector3(0, FlareTubeLen, 0), 0.072f, 0.014f, 12, 3);
            t.Color = Pal.Iron; t.Cylinder(new Vector3(0, -0.03f, 0), 0.082f, 0.082f, 0.04f, 12);
            t.SetSlot("Main"); t.Color = Pal.LhWhite; t.Tube(new Vector3(0, 0.38f, 0), 0.0765f, 0.0755f, 0.06f, 0.06f, 0.06f, 12);
            t.Pop();
            t.Color = Pal.Rope; t.Rod(new Vector3(0.07f, 0f, 0.03f), new Vector3(0.12f, -0.06f, 0.0f), 0.005f, 3);
            SaveP(t, "Flare_Tube");

            var lv = new MeshBuilder(4203) { Jitter = 0.02f };   // fünye T kolu (pivot kutu üstü; basmak = yerel -Y 0..0.18)
            lv.SetSlot("Metal"); lv.Color = Pal.Steel; lv.Cylinder(new Vector3(0, -0.15f, 0), 0.016f, 0.016f, 0.33f, 6);
            lv.SetSlot("Main"); lv.Color = Pal.ClothRed; lv.Rod(new Vector3(-0.13f, 0.18f, 0), new Vector3(0.13f, 0.18f, 0), 0.025f, 8);
            lv.Color = Pal.WoodDark; foreach (int s in new[] { -1, 1 }) lv.Sphere(new Vector3(s * 0.14f, 0.18f, 0), 0.03f, 6, 4);
            SaveP(lv, "Flare_Plunger");

            var cr = new MeshBuilder(4204) { Jitter = 0.03f };   // açık fişek sandığı (pivot zemin)
            float cw = 0.62f, cdp = 0.42f, ch = 0.34f;
            cr.Color = GenUtil.Vary(cr, Pal.WoodLight, 0.04f); cr.BevelBoxBottom(Vector3.zero, new Vector3(cw, 0.04f, cdp), 0.01f);
            foreach (int s in new[] { -1, 1 })
            {
                cr.Color = GenUtil.Vary(cr, Pal.WoodLight, 0.05f); cr.BevelBoxBottom(new Vector3(0, 0, s * (cdp * 0.5f - 0.015f)), new Vector3(cw, ch, 0.03f), 0.008f);
                cr.BevelBoxBottom(new Vector3(s * (cw * 0.5f - 0.015f), 0, 0), new Vector3(0.03f, ch, cdp), 0.008f);
                cr.Color = Pal.LhRed; cr.Box(new Vector3(0, ch * 0.6f, s * (cdp * 0.5f + 0.002f)), new Vector3(cw * 0.9f, 0.05f, 0.004f));
            }
            cr.Color = Pal.Mix(Pal.GrassDry, Pal.Rope, 0.5f); for (int i = 0; i < 6; i++) cr.Box(new Vector3(cr.Rand(-0.22f, 0.22f), ch - 0.06f, cr.Rand(-0.14f, 0.14f)), new Vector3(0.16f, 0.012f, 0.02f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = new Vector3(-0.2f + (i % 3) * 0.2f, 0.05f, i < 3 ? -0.08f : 0.08f);
                cr.Push(); cr.Translate(p); cr.Rotate(cr.Rand(-8f, 8f), 0, cr.Rand(-8f, 8f)); FlareShellShape(cr, false); cr.Pop();
            }
            SaveP(cr, "Flare_Crate");

            var fs = new MeshBuilder(4205) { Jitter = 0.01f };   // tek fişek mermisi (kod uçurur): pivot merkez, +Z = uç
            fs.Push(); fs.Rotate(90f, 0, 0); fs.Translate(0, -0.2f, 0); FlareShellShape(fs, true); fs.Pop();
            SaveI(fs, "FlareShell");

            // boş nokta
            var e = new MeshBuilder(4206) { Jitter = 0.03f };
            Vector2[] fp = { new Vector2(-0.85f, -1.15f), new Vector2(0.85f, -1.15f), new Vector2(0.85f, 1.1f), new Vector2(-0.85f, 1.1f) };
            StationGen.ChalkPoly(e, root, yaw, fp, true);
            for (int i = 0; i < StationAnchors.FlareTubes; i++)
            {
                Vector3 bs = FlareTubeBase(i), dir = FlareTubeRot(i) * Vector3.forward; dir.y = 0; dir.Normalize();
                StationGen.ChalkCircle(e, root, yaw, new Vector2(bs.x, bs.z), 0.09f, 8);
                Vector2 a0 = new Vector2(bs.x, bs.z) + new Vector2(dir.x, dir.z) * 0.15f, a1 = a0 + new Vector2(dir.x, dir.z) * 0.55f;
                StationGen.ChalkLine(e, root, yaw, a0, a1, 0.03f);
            }
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, 1.25f), new Vector2(0, 1.85f), 0.06f);
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, 1.85f), new Vector2(-0.22f, 1.62f), 0.06f); StationGen.ChalkLine(e, root, yaw, new Vector2(0, 1.85f), new Vector2(0.22f, 1.62f), 0.06f);
            StakeRing(e, root, yaw, new[] { new Vector2(-1.2f, -1.55f), new Vector2(1.2f, -1.55f), new Vector2(1.2f, 1.4f), new Vector2(-1.2f, 1.4f) });
            SignAt(e, "FlareMark", StationGen.OnGround(root, yaw, new Vector2(1.6f, -0.95f)), new Vector3(0.93f, 0f, -0.37f), IconFlare);
            SaveW(e, "FlareMark");
        }

        /// <summary>Fişek mermisi: taban y=0, uç y≈0.4 (+Y).</summary>
        static void FlareShellShape(MeshBuilder b, bool fuse)
        {
            b.Color = Pal.ClothRed; b.Cylinder(Vector3.zero, 0.04f, 0.04f, 0.3f, 8);
            b.Color = Pal.LhWhite; b.Cylinder(new Vector3(0, 0.12f, 0), 0.0405f, 0.0405f, 0.04f, 8);
            b.Color = Pal.FlowerYellow; b.Cone(new Vector3(0, 0.3f, 0), 0.042f, 0.1f, 8);
            b.Color = Pal.WoodDeep; b.Cylinder(new Vector3(0, -0.01f, 0), 0.03f, 0.03f, 0.01f, 8);
            if (fuse) { b.Color = Pal.Rope; b.Rod(new Vector3(0, -0.01f, 0), new Vector3(0.02f, -0.09f, 0.01f), 0.005f, 3); }
        }

        // ================================================================== 4) ARABA RAYI (5 parça, dünyaya bağlı mesh) + tampon
        static void Rail()
        {
            var S = StationAnchors.RailSamples; int n = StationAnchors.RailSamplesPerSegment;
            float hg = StationAnchors.RailGauge * 0.5f, top = StationAnchors.RailTopHeight;
            for (int k = 0; k < StationAnchors.RailSegments; k++)
            {
                Vector3 root = StationAnchors.RailStake(k);
                int j0 = k * n, j1 = (k + 1) * n;
                Vector3 Tan(int j) { Vector3 d = S[Mathf.Min(S.Length - 1, j + 1)] - S[Mathf.Max(0, j - 1)]; return d.normalized; }
                Vector3 Side(int j) { Vector3 t = Tan(j); return Vector3.Cross(Vector3.up, new Vector3(t.x, 0, t.z)).normalized; }
                var b = new MeshBuilder(4301 + k) { Jitter = 0.02f };
                // traversler + balast (traversin altından zemine)
                int sEnd = k == StationAnchors.RailSegments - 1 ? j1 : j1 - 1;
                for (int j = j0; j <= sEnd; j++)
                {
                    Vector3 p = S[j] - root, sd = Side(j), t = Tan(j);
                    float sy = p.y - top + 0.045f;
                    float g = Mathf.Min(StationGen.GroundLocal(root, 0f, new Vector2(p.x - sd.x * 0.6f, p.z - sd.z * 0.6f)), StationGen.GroundLocal(root, 0f, new Vector2(p.x + sd.x * 0.6f, p.z + sd.z * 0.6f)));
                    float bh = Mathf.Max(0.1f, sy - 0.05f - g + 0.08f);
                    b.Color = GenUtil.Vary(b, Pal.Gravel, 0.08f);
                    b.Push(); b.TRS(new Vector3(p.x, sy - 0.05f - bh * 0.5f, p.z), Quaternion.LookRotation(new Vector3(t.x, 0, t.z), Vector3.up), Vector3.one);
                    b.BevelBox(Vector3.zero, new Vector3(1.45f, bh, 0.62f), 0.04f); b.Pop();
                    b.Color = GenUtil.Vary(b, Pal.Mix(Pal.WoodDark, Pal.Black, 0.22f), 0.08f);
                    b.Plank(new Vector3(p.x, sy, p.z) - sd * 0.66f + t * b.Rand(-0.02f, 0.02f), new Vector3(p.x, sy, p.z) + sd * 0.66f, 0.2f, 0.09f, Vector3.up, 0.012f);
                    if ((j & 1) == 0)
                    {
                        b.SetSlot("Metal"); b.Color = Pal.MetalDark;
                        foreach (int s in new[] { -1, 1 }) foreach (int u in new[] { -1, 1 }) b.Box(new Vector3(p.x, sy + 0.05f, p.z) + sd * (s * hg + u * 0.06f), new Vector3(0.03f, 0.025f, 0.03f));
                        b.SetSlot("Main");
                    }
                }
                // raylar (gövde + parlak başlık)
                b.SetSlot("Metal");
                for (int j = j0 + 1; j <= j1; j++)
                {
                    Vector3 a = S[j - 1] - root, c = S[j] - root;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector3 sa = Side(j - 1) * (s * hg), sc = Side(j) * (s * hg);
                        b.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.3f); b.Plank(a + sa + Vector3.down * 0.06f, c + sc + Vector3.down * 0.06f, 0.05f, 0.09f, Vector3.up);
                        b.Color = Pal.Steel; b.Plank(a + sa + Vector3.down * 0.012f, c + sc + Vector3.down * 0.012f, 0.07f, 0.026f, Vector3.up);
                    }
                }
                // ek lamaları (parça uçları)
                foreach (int j in new[] { j0, j1 })
                {
                    if ((j == 0) || (j == S.Length - 1)) continue;
                    Vector3 p = S[j] - root, sd = Side(j), t = Tan(j);
                    b.Color = Pal.MetalDark;
                    foreach (int s in new[] { -1, 1 }) foreach (int u in new[] { -1, 1 })
                    { b.Push(); b.TRS(p + sd * (s * hg + u * 0.04f) + Vector3.down * 0.06f, Quaternion.LookRotation(new Vector3(t.x, 0, t.z), Vector3.up), Vector3.one); b.Box(Vector3.zero, new Vector3(0.012f, 0.06f, 0.32f)); b.Pop(); }
                }
                b.SetSlot("Main");
                // ambar ucu: tahta takoz (sabit uç)
                if (k == 0)
                {
                    Vector3 p = S[0] - root, sd = Side(0), t = Tan(0);
                    b.Color = Pal.WoodDark; b.Plank(p - sd * 0.62f - t * 0.12f + Vector3.up * 0.04f, p + sd * 0.62f - t * 0.12f + Vector3.up * 0.04f, 0.2f, 0.2f, Vector3.up, 0.02f);
                    b.Color = Pal.LhRed; b.Plank(p - sd * 0.5f - t * 0.225f + Vector3.up * 0.06f, p + sd * 0.5f - t * 0.225f + Vector3.up * 0.06f, 0.01f, 0.08f, Vector3.up);
                }
                SaveW(b, "RailSeg_" + (k + 1));

                // boş: iki ray hattı boyunca tebeşir + küçük kazık/ip + başta bayraklı kazık + tabela
                var e = new MeshBuilder(4320 + k) { Jitter = 0.02f };
                for (int j = j0; j < j1; j++)
                {
                    if ((j & 1) == 1) continue;
                    Vector3 p = S[j] - root, q = S[j + 1] - root;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector3 pa = p + Side(j) * (s * hg), qa = q + Side(j + 1) * (s * hg);
                        StationGen.ChalkLine(e, root, 0f, new Vector2(pa.x, pa.z), new Vector2(qa.x, qa.z), 0.035f);
                    }
                }
                foreach (int s in new[] { -1, 1 })
                {
                    var tops = new List<Vector3>();
                    for (int j = j0; j <= j1; j += 6) { Vector3 p = S[j] - root + Side(j) * (s * (hg + 0.45f)); tops.Add(StationGen.Stake(e, root, 0f, new Vector2(p.x, p.z), 0.32f, 0.04f, false) + Vector3.down * 0.03f); }
                    for (int i = 1; i < tops.Count; i++) StationGen.SaggyRope(e, tops[i - 1], tops[i], 0.05f);
                }
                {
                    int jm = j0 + 2; Vector3 p = S[jm] - root, sd = Side(jm);
                    Vector3 sg = p - sd * (hg + 1.05f);
                    StationGen.Stake(e, root, 0f, new Vector2(sg.x, sg.z) + new Vector2(Tan(jm).x, Tan(jm).z) * 0.45f, 0.85f, 0.065f, true);
                    SignAt(e, "RailMark_" + (k + 1), StationGen.OnGround(root, 0f, new Vector2(sg.x, sg.z)), -sd, IconRail);
                }
                SaveW(e, "RailMark_" + (k + 1));
            }

            // ---- uç tamponu (yerel +Z = arabanın varış yönü; tampon kirişinin ön yüzü yerel z = 0.14)
            Vector3 br = StationAnchors.RailBufferPos; float by = StationAnchors.RailBufferYaw;
            var bf = new MeshBuilder(4340) { Jitter = 0.03f };
            float yRail = S[S.Length - 1].y - br.y;
            foreach (int s in new[] { -1, 1 })
            {
                float g = StationGen.GroundLocal(br, by, new Vector2(s * 0.45f, 0.4f)), gb = StationGen.GroundLocal(br, by, new Vector2(s * 0.45f, 1.35f));
                bf.Color = GenUtil.Vary(bf, Pal.WoodDark, 0.05f); bf.BevelBoxBottom(new Vector3(s * 0.45f, g - 0.3f, 0.4f), new Vector3(0.2f, yRail + 0.75f - g + 0.3f, 0.2f), 0.02f);
                bf.Plank(new Vector3(s * 0.45f, gb - 0.05f, 1.35f), new Vector3(s * 0.45f, yRail + 0.45f, 0.48f), 0.16f, 0.14f, Vector3.right, 0.015f);
                bf.SetSlot("Metal"); bf.Color = Pal.Iron; bf.Box(new Vector3(s * 0.45f, gb + 0.05f, 1.35f), new Vector3(0.22f, 0.1f, 0.3f)); bf.SetSlot("Main");
            }
            bf.Color = Pal.LhWhite; bf.BevelBox(new Vector3(0, yRail + 0.42f, 0.3f), new Vector3(1.3f, 0.3f, 0.2f), 0.02f);
            bf.Color = Pal.LhRed; for (int i = 0; i < 4; i++) { bf.Push(); bf.Translate(-0.48f + i * 0.32f, yRail + 0.42f, 0.198f); bf.Rotate(0, 0, 45f); bf.Box(Vector3.zero, new Vector3(0.11f, 0.38f, 0.006f)); bf.Pop(); }
            bf.SetSlot("Metal");
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 c = new Vector3(s * 0.4f, yRail + 0.42f, 0.2f);
                bf.Color = Pal.MetalDark; bf.Push(); bf.Translate(c); bf.Rotate(-90f, 0, 0); bf.Cylinder(Vector3.zero, 0.07f, 0.07f, 0.12f, 10);
                bf.Color = Pal.Steel; for (int q = 0; q < 3; q++) bf.Torus(new Vector3(0, 0.02f + q * 0.035f, 0), 0.075f, 0.01f, 10, 3);
                bf.Color = Pal.Iron; bf.Cylinder(new Vector3(0, 0.12f, 0), 0.11f, 0.11f, 0.03f, 12); bf.Pop();
            }
            bf.SetSlot("Main");
            for (int i = 0; i < 4; i++) { Vector3 p = StationGen.OnGround(br, by, new Vector2(bf.Rand(-0.6f, 0.6f), bf.Rand(0.6f, 1.1f)), 0.05f); bf.Color = GenUtil.Vary(bf, Pal.Mix(Pal.Sand, Pal.Rope, 0.4f), 0.05f); bf.Icosphere(p, new Vector3(0.24f, 0.12f, 0.18f), 1); }
            SaveP(bf, "Rail_Buffer");
            var bm = new MeshBuilder(4341) { Jitter = 0.03f };
            StationGen.ChalkPoly(bm, br, by, new[] { new Vector2(-0.7f, 0.15f), new Vector2(0.7f, 0.15f), new Vector2(0.7f, 1.45f), new Vector2(-0.7f, 1.45f) }, true);
            StationGen.ChalkLine(bm, br, by, new Vector2(-0.7f, 0.15f), new Vector2(0.7f, 1.45f)); StationGen.ChalkLine(bm, br, by, new Vector2(0.7f, 0.15f), new Vector2(-0.7f, 1.45f));
            StationGen.Stake(bm, br, by, new Vector2(-0.85f, 0.3f), 0.85f, 0.065f, true); StationGen.Stake(bm, br, by, new Vector2(0.85f, 0.3f), 0.85f, 0.065f, true);
            SignAt(bm, "RailBufferMark", StationGen.OnGround(br, by, new Vector2(1.25f, 0.2f)), Vector3.back, IconRail);
            SaveW(bm, "RailBufferMark");
        }

        // ================================================================== 5) YOKUŞ KIZAĞI (absürt)
        static float SledDeckY(float z) => Mathf.Lerp(SledDeckBackY, SledDeckFrontY, Mathf.InverseLerp(SledDeckBackZ, SledDeckFrontZ, z));
        public static float SledDeckPitch => Mathf.Atan2(SledDeckBackY - SledDeckFrontY, SledDeckFrontZ - SledDeckBackZ) * Mathf.Rad2Deg;
        public static Vector3 SledSpotLocal => new Vector3(0f, SledDeckY(-0.55f) + 0.03f, -0.55f);

        /// <summary>Binilir kızak (pivot = kızak ayaklarının altı, ortası; yerel +Z = ön). Uzunluk ~2.4 m.</summary>
        static void SledShape(MeshBuilder b)
        {
            // kızak ayakları: düz kısım + öne kıvrılan uç (yağlı çelik şerit altta)
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.44f;
                var pts = new List<Vector3> { new Vector3(x, 0.05f, -1.15f), new Vector3(x, 0.05f, 0.75f), new Vector3(x, 0.09f, 1.0f), new Vector3(x, 0.2f, 1.18f), new Vector3(x, 0.38f, 1.28f), new Vector3(x, 0.56f, 1.25f), new Vector3(x, 0.66f, 1.13f) };
                for (int i = 1; i < pts.Count; i++)
                {
                    Vector3 up = Vector3.Cross(pts[i] - pts[i - 1], Vector3.right).normalized;
                    b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.Plank(pts[i - 1], pts[i], 0.07f, 0.1f, up, 0.01f);
                    b.SetSlot("Metal"); b.Color = Pal.Mix(Pal.Steel, GreaseCol, 0.3f); b.Plank(pts[i - 1] - up * 0.055f, pts[i] - up * 0.055f, 0.06f, 0.015f, up); b.SetSlot("Main");
                }
                foreach (float z in new[] { -1.0f, -0.4f, 0.2f, 0.7f }) { b.Color = Pal.Wood; b.BevelBoxBottom(new Vector3(x, 0.1f, z), new Vector3(0.07f, 0.24f, 0.07f), 0.01f); }
                // yan tahta (kırmızı şeritli) + yan halat tutamakları
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.04f); b.Plank(new Vector3(x * 1.08f, 0.47f, -1.05f), new Vector3(x * 1.08f, 0.47f, 0.82f), 0.12f, 0.035f, new Vector3(s, 0, 0), 0.008f);
                b.Color = Pal.LhRed; b.Plank(new Vector3(x * 1.1f, 0.47f, -1.0f), new Vector3(x * 1.1f, 0.47f, 0.78f), 0.035f, 0.012f, new Vector3(s, 0, 0));
                b.Color = Pal.Rope; StationGen.SaggyRope(b, new Vector3(x * 1.13f, 0.5f, -0.95f), new Vector3(x * 1.13f, 0.5f, -0.15f), 0.1f, 0.016f); StationGen.SaggyRope(b, new Vector3(x * 1.13f, 0.5f, 0.0f), new Vector3(x * 1.13f, 0.5f, 0.75f), 0.1f, 0.016f);
            }
            // güverte çıtaları (4 oturak)
            for (int i = 0; i < 9; i++) { float z = -1.05f + i * 0.235f; b.Color = GenUtil.Vary(b, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f); b.BevelBox(new Vector3(0, 0.38f, z), new Vector3(0.98f, 0.04f, 0.2f), 0.01f); }
            foreach (float z in new[] { -0.75f, -0.25f, 0.25f, 0.7f }) { b.Color = Pal.Mix(Pal.ClothBlue, Pal.Cream, 0.15f); b.BevelBox(new Vector3(0, 0.415f, z), new Vector3(0.5f, 0.035f, 0.34f), 0.012f); }
            // arka itme kolu (U)
            b.Color = Pal.WoodDark; foreach (int s in new[] { -1, 1 }) b.Plank(new Vector3(s * 0.42f, 0.38f, -1.1f), new Vector3(s * 0.4f, 0.98f, -1.32f), 0.06f, 0.06f, Vector3.right);
            b.Color = Pal.ClothRed; b.Rod(new Vector3(-0.44f, 0.98f, -1.32f), new Vector3(0.44f, 0.98f, -1.32f), 0.03f, 8);
            // ön çekme halatı + çekme çubuğu (iki kişi)
            b.Color = Pal.Rope; foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(s * 0.44f, 0.64f, 1.15f), new Vector3(s * 0.32f, 0.55f, 2.0f), 0.014f, 4);
            b.Color = Pal.WoodDark; b.Rod(new Vector3(-0.42f, 0.55f, 2.0f), new Vector3(0.42f, 0.55f, 2.0f), 0.03f, 8);
            b.Color = Pal.ClothRed; foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(s * 0.28f, 0.55f, 2.0f), new Vector3(s * 0.42f, 0.55f, 2.0f), 0.034f, 8);
            // önde pirinç çan (komik) + yük kayışları
            b.SetSlot("Metal"); b.Color = Pal.Brass; b.Push(); b.Translate(0, 0.62f, 1.2f);
            b.Lathe(new List<Vector2> { new Vector2(0f, -0.12f), new Vector2(0.07f, -0.12f), new Vector2(0.055f, -0.06f), new Vector2(0.035f, -0.01f), new Vector2(0f, 0f) }, 10, 0, null); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.Rope; b.Rod(new Vector3(-0.44f, 0.66f, 1.12f), new Vector3(0.44f, 0.66f, 1.12f), 0.012f, 4);
            b.Color = Leather; foreach (float z in new[] { -0.45f, 0.45f }) b.Box(new Vector3(0, 0.405f, z), new Vector3(1.0f, 0.012f, 0.06f));
        }
        static readonly Color Leather = Pal.Mix(Pal.WoodDeep, Pal.ClothRed, 0.3f);

        static void Sled()
        {
            var s = new MeshBuilder(4401) { Jitter = 0.03f };
            SledShape(s); SaveP(s, "Sled_Body");

            Vector3 root = StationAnchors.SledRackPos; float yaw = StationAnchors.SledRackYaw;
            float gEnd = StationGen.GroundLocal(root, yaw, new Vector2(0, SledRampEndZ));
            var r = new MeshBuilder(4402) { Jitter = 0.04f };
            // dikmeler + yan kirişler + güverte + rampa
            foreach (int sx in new[] { -1, 1 })
            {
                foreach (float z in new[] { SledDeckBackZ, -0.55f, SledDeckFrontZ })
                {
                    float g = StationGen.GroundLocal(root, yaw, new Vector2(sx * 0.72f, z));
                    r.Color = GenUtil.Vary(r, Pal.Wood, 0.05f); r.BevelBoxBottom(new Vector3(sx * 0.72f, g - 0.3f, z), new Vector3(0.12f, SledDeckY(z) - g + 0.3f, 0.12f), 0.015f);
                }
                r.Color = Pal.WoodDark; r.Plank(new Vector3(sx * 0.72f, SledDeckBackY - 0.06f, SledDeckBackZ - 0.1f), new Vector3(sx * 0.72f, SledDeckFrontY - 0.06f, SledDeckFrontZ + 0.05f), 0.08f, 0.14f, new Vector3(sx, 0, 0));
                r.Plank(new Vector3(sx * 0.72f, SledDeckFrontY - 0.06f, SledDeckFrontZ), new Vector3(sx * 0.72f, gEnd + 0.04f, SledRampEndZ), 0.08f, 0.12f, new Vector3(sx, 0, 0));
                // korkuluk
                r.Color = Pal.Wood; r.BevelBoxBottom(new Vector3(sx * 0.78f, SledDeckBackY, SledDeckBackZ), new Vector3(0.07f, 0.7f, 0.07f), 0.01f);
                r.Plank(new Vector3(sx * 0.78f, SledDeckBackY + 0.65f, SledDeckBackZ), new Vector3(sx * 0.78f, SledDeckFrontY + 0.35f, SledDeckFrontZ), 0.06f, 0.05f, Vector3.up);
                r.BevelBoxBottom(new Vector3(sx * 0.78f, SledDeckFrontY, SledDeckFrontZ), new Vector3(0.07f, 0.4f, 0.07f), 0.01f);
            }
            Vector3 dn = new Vector3(0, SledDeckFrontZ - SledDeckBackZ, -(SledDeckBackY - SledDeckFrontY)); dn = new Vector3(0, 1f, (SledDeckBackY - SledDeckFrontY) / (SledDeckFrontZ - SledDeckBackZ)).normalized;
            for (int i = 0; i < 6; i++)
            {
                float x = -0.6f + i * 0.24f;
                r.Color = GenUtil.Vary(r, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                r.Plank(new Vector3(x, SledDeckBackY, SledDeckBackZ - 0.1f), new Vector3(x, SledDeckFrontY, SledDeckFrontZ), 0.22f, 0.05f, dn, 0.008f);
                r.Plank(new Vector3(x, SledDeckFrontY, SledDeckFrontZ), new Vector3(x, gEnd + 0.03f, SledRampEndZ), 0.22f, 0.05f, Vector3.up, 0.008f);
            }
            // ön takoz (kızağı tutar) + bırakma kolunun yatağı
            r.Color = Pal.LhRed; r.Plank(new Vector3(-0.6f, SledDeckFrontY + 0.08f, SledDeckFrontZ - 0.05f), new Vector3(0.6f, SledDeckFrontY + 0.08f, SledDeckFrontZ - 0.05f), 0.1f, 0.12f, Vector3.up, 0.015f);
            r.SetSlot("Metal"); r.Color = Pal.Iron; r.Box(SledLeverPivot + new Vector3(0.04f, -0.04f, 0), new Vector3(0.12f, 0.1f, 0.14f));
            r.Color = Pal.MetalDark; r.Rod(SledLeverPivot + new Vector3(0, -0.02f, 0.05f), new Vector3(0.55f, SledDeckFrontY + 0.1f, SledDeckFrontZ - 0.05f), 0.01f, 3); r.SetSlot("Main");
            // asılı halat kangalı + "yağlı" çizgili direk
            r.Color = Pal.Rope; r.Push(); r.Translate(-0.84f, SledDeckBackY + 0.4f, SledDeckBackZ); r.Rotate(0, 0, 90f); r.Torus(Vector3.zero, 0.14f, 0.025f, 10, 3); r.Pop();
            SaveW(r, "Sled_Rack");
            var lv = new MeshBuilder(4403) { Jitter = 0.02f };   // bırakma kolu (pivot menteşe; çekmek = yerel X 0 → -60)
            lv.Color = Pal.WoodDark; lv.Plank(Vector3.zero, new Vector3(0, 0.6f, 0), 0.05f, 0.05f, Vector3.forward);
            lv.Color = Pal.ClothRed; lv.Sphere(new Vector3(0, 0.63f, 0), 0.045f, 8, 5);
            SaveP(lv, "Sled_Lever");

            // ---- yağlı kayma yolu (kurulu): gres lekeleri + sarı bayraklı kazıklar + sonda saman tamponu
            var gr = new MeshBuilder(4404) { Jitter = 0.02f };
            var route = new List<Vector2> { new Vector2(0, SledRampEndZ) };
            foreach (var w in StationAnchors.SlideRouteXZ) { Vector3 l = ToLocal(root, yaw, new Vector3(w.x, 0, w.y)); route.Add(new Vector2(l.x, l.z)); }
            float acc = 0f, flagAcc = 0f; int fs = 1;
            for (int i = 1; i < route.Count; i++)
            {
                Vector2 a = route[i - 1], c = route[i]; float len = Vector2.Distance(a, c); Vector2 dd = (c - a) / len, sd = new Vector2(dd.y, -dd.x);
                for (float t = 0; t < len; t += 0.7f)
                {
                    acc += 0.7f; flagAcc += 0.7f;
                    Vector2 p = a + dd * t;
                    float w0 = gr.Rand(0.45f, 0.75f), w1 = gr.Rand(0.45f, 0.75f), l0 = gr.Rand(0.35f, 0.5f);
                    bool shiny = gr.Rand(0f, 1f) < 0.25f;
                    gr.SetSlot(shiny ? "Glossy" : "Main"); gr.Color = shiny ? Pal.Mul(GreaseCol, 0.6f) : GenUtil.Vary(gr, Pal.Mix(GreaseCol, Pal.Dirt, 0.35f), 0.12f);
                    Vector2 o = sd * gr.Rand(-0.12f, 0.12f);
                    Vector3 A = StationGen.OnGround(root, yaw, p + o - dd * l0 - sd * w0, 0.03f), B = StationGen.OnGround(root, yaw, p + o + dd * l0 - sd * w1, 0.03f);
                    Vector3 C = StationGen.OnGround(root, yaw, p + o + dd * l0 + sd * w1, 0.03f), D = StationGen.OnGround(root, yaw, p + o - dd * l0 + sd * w0, 0.03f);
                    gr.QuadOut(A, B, C, D, Vector3.up);
                    gr.SetSlot("Main");
                    if (flagAcc > 4.5f)
                    {
                        flagAcc = 0f; fs = -fs;
                        Vector2 sp = p + sd * (fs * 1.15f);
                        Vector3 tp = StationGen.Stake(gr, root, yaw, sp, 0.75f, 0.05f, false);
                        gr.Color = Pal.FlowerYellow; gr.Push(); gr.Translate(tp + new Vector3(0, -0.08f, 0)); gr.Rotate(0, gr.Rand(0, 360f), -30f); gr.Box(new Vector3(0.1f, 0, 0), new Vector3(0.2f, 0.07f, 0.01f)); gr.Pop();
                    }
                }
            }
            {
                Vector2 end = route[route.Count - 1], dd = (route[route.Count - 1] - route[route.Count - 2]).normalized, sd = new Vector2(dd.y, -dd.x);
                float by = Mathf.Atan2(dd.x, dd.y) * Mathf.Rad2Deg;
                foreach (int k in new[] { -1, 1 }) HayBale(gr, StationGen.OnGround(root, yaw, end + dd * 1.1f + sd * (k * 0.58f), 0.27f), by + 90f, new Vector3(1.1f, 0.55f, 0.55f));
                HayBale(gr, StationGen.OnGround(root, yaw, end + dd * 1.35f, 0.8f), by + 90f + 6f, new Vector3(1.1f, 0.55f, 0.55f));
            }
            Bucket(gr, new Vector3(-0.62f, SledDeckY(-1.25f) + 0.02f, -1.25f), GreaseCol);
            gr.Color = Pal.WoodDark; gr.Rod(new Vector3(-0.62f, SledDeckY(-1.25f) + 0.2f, -1.25f), new Vector3(-0.5f, SledDeckY(-1.25f) + 0.55f, -1.2f), 0.015f, 4);
            SaveW(gr, "Slide_Grease");

            // ---- boş nokta: raf üstünde tebeşir kızak silüeti + tabela; yol boyunca kırmızı bayraklı kazıklar (yağsız)
            var e = new MeshBuilder(4405) { Jitter = 0.03f };
            {
                float z0 = -1.2f, z1 = 0.2f;
                Vector3 P(float x, float z) => new Vector3(x, SledDeckY(z) + 0.04f, z);
                ChalkAt(e, P(-0.44f, z0), P(-0.44f, z1)); ChalkAt(e, P(0.44f, z0), P(0.44f, z1)); ChalkAt(e, P(-0.44f, z0), P(0.44f, z0)); ChalkAt(e, P(-0.44f, z1), P(0.44f, z1));
                ChalkAt(e, P(-0.44f, z0), P(0.44f, z1)); ChalkAt(e, P(0.44f, z0), P(-0.44f, z1));
            }
            SignAt(e, "SledMark", StationGen.OnGround(root, yaw, new Vector2(1.35f, -1.0f)), new Vector3(1f, 0, -0.5f), IconSled);
            float fa = 0f; int fs2 = 1;
            for (int i = 1; i < route.Count; i++)
            {
                Vector2 a = route[i - 1], c = route[i]; float len = Vector2.Distance(a, c); Vector2 dd = (c - a) / len, sd = new Vector2(dd.y, -dd.x);
                for (float t = 0; t < len; t += 1f) { fa += 1f; if (fa < 6f) continue; fa = 0f; fs2 = -fs2; StationGen.Stake(e, root, yaw, a + dd * t + sd * (fs2 * 1.15f), 0.6f, 0.05f, true); }
            }
            SaveW(e, "SledMark");
        }

        // ================================================================== 6) FIRTINA AĞAÇLARI (kütük / gövde / tepe / çentik / devrik gövde)
        const int PineTiers = 5; const float PineBaseR = 2.3f, PineFoliageStart = 1.9f;
        static float TrunkR => 0.14f + StationAnchors.FellTreeHeight * 0.02f;

        static void PineTiersAlongY(MeshBuilder b, float yOffset, int seed)
        {
            float H = StationAnchors.FellTreeHeight;
            float span = H - PineFoliageStart, tierH = span / PineTiers * 1.55f;
            b.SetSlot("Foliage");
            for (int t = 0; t < PineTiers; t++)
            {
                float f = t / (float)(PineTiers - 1);
                float y0 = PineFoliageStart + f * (span - tierH * 0.75f) + yOffset;
                float r = Mathf.Lerp(PineBaseR, PineBaseR * 0.32f, f) * b.Rand(0.92f, 1.08f);
                float h = tierH * Mathf.Lerp(1f, 0.75f, f) * (t == PineTiers - 1 ? 1.45f : 1f);
                Color top = t % 2 == 0 ? Pal.Pine : Pal.PineLight, under = Pal.PineDark;
                var prof = new List<Vector2> { new Vector2(0f, y0 + h * 0.18f), new Vector2(r * 0.85f, y0 - h * 0.04f), new Vector2(r, y0 + h * 0.06f), new Vector2(r * 0.6f, y0 + h * 0.48f), new Vector2(0f, y0 + h) };
                b.Push(); b.Translate(0, y0, 0); b.Rotate(b.Rand(-5f, 5f), b.Rand(0f, 360f), b.Rand(-5f, 5f)); b.Translate(0, -y0, 0);
                b.Lathe(prof, 7 + (t % 2), 0f, s => s == 0 ? under : (s == 1 ? Pal.Mix(top, under, 0.35f) : (s == 2 ? top : Pal.Mix(top, Pal.PineLight, 0.3f))));
                b.Pop();
            }
            b.SetSlot("Main");
        }

        static void CutFace(MeshBuilder b, Vector3 c, Quaternion q, float r)
        {
            b.Push(); b.TRS(c, q, Vector3.one);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Cream, 0.35f); b.Cylinder(Vector3.zero, r, r, 0.012f, 9);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Wood, 0.5f); b.Torus(new Vector3(0, 0.013f, 0), r * 0.55f, 0.008f, 9, 3); b.Torus(new Vector3(0, 0.013f, 0), r * 0.25f, 0.006f, 7, 3);
            b.Pop();
        }

        static void Trees()
        {
            float H = StationAnchors.FellTreeHeight, sh = StationAnchors.FellStumpHeight, R = TrunkR;
            // kütük (pivot zemin)
            var st = new MeshBuilder(4501) { Jitter = 0.04f };
            st.Color = Pal.Bark; st.Cylinder(new Vector3(0, -0.3f, 0), R * 1.38f, R * 1.22f, sh + 0.3f, 7);
            st.Color = Pal.BarkDark;
            for (int i = 0; i < 4; i++) { Vector3 d = GenUtil.Polar(i * 90f + st.Rand(-20, 20), 1f, 0f); st.Rod(d * R * 0.7f + Vector3.up * 0.25f, d * (R * 2.7f) + Vector3.down * 0.05f, R * 0.38f, 4, true, R * 0.15f); }
            CutFace(st, new Vector3(0, sh, 0), Quaternion.identity, R * 1.18f);
            SaveP(st, "FellTree_Stump");
            // gövde (pivot = kesim yeri; devrilmek = yerel X 0 → 88°, +Z'ye yatar)
            var tr = new MeshBuilder(4502) { Jitter = 0.04f };
            float trunkTop = H * 0.75f - 0.3f - sh;
            tr.Color = Pal.Bark; tr.Cylinder(new Vector3(0, 0.0f, 0), R * 1.2f, R * 0.5f, trunkTop, 7, true, true, 10f);
            tr.Color = Pal.BarkDark; for (int i = 0; i < 3; i++) { float y = 1.0f + i * 0.55f; Vector3 d = GenUtil.Polar(i * 130f + 20f, 1f, 0f); tr.Rod(d * R * 0.9f + Vector3.up * y, d * (R * 2.2f) + Vector3.up * (y + 0.25f), 0.035f, 4, true, 0.012f); }
            CutFace(tr, new Vector3(0, 0.015f, 0), Quaternion.Euler(180f, 0, 0), R * 1.12f);
            SaveP(tr, "FellTree_Trunk");
            var cr = new MeshBuilder(4503) { Jitter = 0.05f };
            PineTiersAlongY(cr, -sh, 4503);
            SaveP(cr, "FellTree_Crown");
            var nt = new MeshBuilder(4504) { Jitter = 0f };      // balta çentiği (gövde yereli; +Z tarafı = devrilme yönü)
            nt.Color = Pal.Mix(Pal.WoodLight, Pal.Cream, 0.3f);
            float nr = R * 1.21f;
            nt.QuadOut(new Vector3(-nr * 0.7f, 0.18f, nr * 0.72f), new Vector3(nr * 0.7f, 0.18f, nr * 0.72f), new Vector3(nr * 0.7f, 0.3f, nr * 0.2f), new Vector3(-nr * 0.7f, 0.3f, nr * 0.2f), new Vector3(0, -1f, 1f));
            nt.QuadOut(new Vector3(-nr * 0.7f, 0.3f, nr * 0.2f), new Vector3(nr * 0.7f, 0.3f, nr * 0.2f), new Vector3(nr * 0.7f, 0.46f, nr * 0.7f), new Vector3(-nr * 0.7f, 0.46f, nr * 0.7f), new Vector3(0, 1f, 1f));
            nt.Color = Pal.Mix(Pal.WoodLight, Pal.GrassDry, 0.3f); for (int i = 0; i < 5; i++) nt.Box(new Vector3(nt.Rand(-0.25f, 0.25f), -sh + 0.02f, nr + nt.Rand(0.15f, 0.6f)), new Vector3(0.07f, 0.015f, 0.04f));
            SaveP(nt, "FellTree_Notch");
            // devrik gövde (pivot = kütük dibi zemini; +Z boyunca yatar; tepe yerde ezik)
            var lg = new MeshBuilder(4505) { Jitter = 0.05f };
            float L = StationAnchors.FellLogLength, z0 = 0.5f;
            lg.Color = Pal.Bark; lg.Rod(new Vector3(0, R * 1.15f, z0), new Vector3(0, 0.62f, z0 + trunkTop), R * 1.18f, 7, true, R * 0.5f);
            CutFace(lg, new Vector3(0, R * 1.15f, z0 - 0.005f), Quaternion.Euler(-90f, 0, 0), R * 1.1f);
            lg.Color = Pal.BarkDark; for (int i = 0; i < 4; i++) { float z = z0 + 1.0f + i * 0.9f; Vector3 d = GenUtil.Polar(i * 110f + 30f, 1f, 0f); lg.Rod(new Vector3(d.x * R, 0.4f + d.z * R * 0.6f, z), new Vector3(d.x * R * 3f, 0.5f + d.z * 0.3f + 0.25f, z + 0.3f), 0.035f, 4, true, 0.012f); }
            {
                lg.Push(); lg.Translate(0, 0.5f, z0 - sh * 0.2f); lg.Rotate(90f, 0, 0); lg.Rotate(0, 22f, 0); lg.Scale(new Vector3(0.9f, 1f, 0.3f));
                PineTiersAlongY(lg, -sh, 4505);
                lg.Pop();
            }
            lg.SetSlot("Foliage"); for (int i = 0; i < 8; i++) { lg.Color = i % 2 == 0 ? Pal.PineDark : Pal.Pine; Vector3 p = new Vector3(lg.Rand(-2.0f, 2.0f), 0.05f, lg.Rand(3.5f, L)); lg.Icosphere(p, new Vector3(0.35f, 0.12f, 0.3f), 0); }
            lg.SetSlot("Main");
            SaveP(lg, "FellTree_Log");
        }

        // ================================================================== 7) ŞÖMİNE = soba + taş ocak yeri (soba yereli: +Z doğu duvarı, kök = soba zemini)
        public static readonly Vector3[] HearthWoodSpots = { new Vector3(0.78f, 0.45f, 0.05f), new Vector3(0.78f, 0.45f, -0.2f), new Vector3(0.78f, 0.62f, -0.07f) };
        static void Hearth()
        {
            var b = new MeshBuilder(4601) { Jitter = 0.02f };
            // döşeme taşları
            for (int ix = 0; ix < 5; ix++) for (int iz = 0; iz < 3; iz++)
            {
                float x0 = -0.95f + ix * 0.41f, z0 = -0.82f + iz * 0.44f;
                b.Color = GenUtil.Vary(b, Color.Lerp(Pal.Stone, Pal.StoneDark, b.Rand(0.1f, 0.7f)), 0.04f);
                b.BevelBox(new Vector3(x0 + 0.2f + b.Rand(-0.01f, 0.01f), 0.025f, z0 + 0.21f), new Vector3(0.39f, 0.05f, 0.42f), 0.012f);
            }
            b.Color = Pal.StoneDark; b.BevelBox(new Vector3(0.07f, 0.06f, -0.84f), new Vector3(2.08f, 0.12f, 0.1f), 0.02f);
            // arka taş pano (duvara yaslı; soba borusunun altında biter)
            float y = 0f; int course = 0;
            while (y < 1.42f)
            {
                float hgt = Mathf.Min(0.22f + b.Rand(-0.03f, 0.04f), 1.45f - y); float x = -0.95f + (course % 2 == 0 ? 0f : -0.14f);
                while (x < 1.1f)
                {
                    float w = Mathf.Min(b.Rand(0.26f, 0.42f), 1.1f - x); if (w < 0.08f) break;
                    b.Color = GenUtil.Vary(b, Color.Lerp(Pal.Stone, Pal.StoneDark, b.Rand(0f, 0.7f)), 0.04f);
                    float xa = Mathf.Max(-0.95f, x);
                    b.BevelBox(new Vector3((xa + x + w) * 0.5f, y + hgt * 0.5f, 0.45f + b.Rand(-0.01f, 0.01f)), new Vector3(x + w - xa - 0.012f, hgt - 0.012f, 0.16f), 0.025f);
                    x += w;
                }
                y += hgt; course++;
            }
            // raf (ahşap) + taş konsollar + raf üstü süs (iki kupa)
            b.Color = Pal.WoodDark; b.BevelBox(new Vector3(0.07f, 1.5f, 0.43f), new Vector3(2.2f, 0.09f, 0.22f), 0.015f);
            foreach (int s in new[] { -1, 1 }) { b.Color = Pal.StoneDark; b.BevelBox(new Vector3(0.07f + s * 0.98f, 1.38f, 0.42f), new Vector3(0.14f, 0.16f, 0.2f), 0.02f); }
            b.Color = Pal.Porcelain; b.Cylinder(new Vector3(-0.6f, 1.545f, 0.42f), 0.045f, 0.04f, 0.09f, 8); b.Color = Pal.PorcelainBlue; b.Cylinder(new Vector3(-0.45f, 1.545f, 0.44f), 0.04f, 0.035f, 0.08f, 8);
            // raftan sarkan eldivenler (fırtına gecesi kuruyan)
            foreach (var (x, c) in new[] { (0.55f, Pal.ClothRed), (0.78f, Pal.ClothBlue) })
            {
                b.Color = Pal.Rope; b.Rod(new Vector3(x, 1.46f, 0.32f), new Vector3(x, 1.34f, 0.31f), 0.004f, 3);
                b.Color = c; b.BevelBox(new Vector3(x, 1.24f, 0.31f), new Vector3(0.1f, 0.18f, 0.035f), 0.015f); b.BevelBox(new Vector3(x + 0.055f, 1.27f, 0.31f), new Vector3(0.035f, 0.07f, 0.03f), 0.01f);
            }
            // odun sepeti (demir çerçeve) + bölünmüş odunlar
            Vector3 bc = new Vector3(0.78f, 0f, -0.07f);
            b.SetSlot("Metal"); b.Color = Pal.MetalDark;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) b.Rod(bc + new Vector3(sx * 0.2f, 0.05f, sz * 0.26f), bc + new Vector3(sx * 0.2f, 0.42f, sz * 0.26f), 0.012f, 4);
            foreach (float yy in new[] { 0.06f, 0.4f }) foreach (int sx in new[] { -1, 1 }) b.Rod(bc + new Vector3(sx * 0.2f, yy, -0.26f), bc + new Vector3(sx * 0.2f, yy, 0.26f), 0.012f, 4);
            foreach (int sz in new[] { -1, 1 }) b.Rod(bc + new Vector3(-0.2f, 0.06f, sz * 0.26f), bc + new Vector3(0.2f, 0.06f, sz * 0.26f), 0.012f, 4);
            b.SetSlot("Main");
            for (int i = 0; i < 6; i++)
            {
                float yy = 0.13f + (i / 3) * 0.13f, xx = -0.12f + (i % 3) * 0.12f + (i / 3) * 0.05f;
                b.Push(); b.Translate(bc + new Vector3(xx, yy, 0)); b.Rotate(90f, b.Rand(-6f, 6f), 0);
                b.Color = GenUtil.Vary(b, Pal.Bark, 0.08f); b.Cylinder(new Vector3(0, -0.24f, 0), 0.058f, 0.058f, 0.48f, 6);
                b.Color = Pal.Mix(Pal.WoodLight, Pal.Cream, 0.3f); b.Cylinder(new Vector3(0, 0.24f, 0), 0.05f, 0.05f, 0.005f, 6);
                b.Pop();
            }
            // ocak aletleri (maşa + kürek) taşa yaslı
            b.SetSlot("Metal"); b.Color = Pal.MetalDark;
            b.Rod(new Vector3(-0.82f, 0.05f, 0.2f), new Vector3(-0.86f, 0.85f, 0.34f), 0.012f, 4);
            b.Rod(new Vector3(-0.72f, 0.05f, 0.22f), new Vector3(-0.74f, 0.82f, 0.35f), 0.012f, 4);
            b.Push(); b.Translate(-0.72f, 0.07f, 0.2f); b.Rotate(-12f, 0, 0); b.Box(Vector3.zero, new Vector3(0.12f, 0.1f, 0.01f)); b.Pop();
            b.Color = Pal.Brass; b.Sphere(new Vector3(-0.86f, 0.87f, 0.34f), 0.022f, 6, 3); b.Sphere(new Vector3(-0.74f, 0.84f, 0.35f), 0.022f, 6, 3);
            b.SetSlot("Main");
            // kül / kıvılcım lekesi (soba önü)
            b.Color = Pal.Mix(Pal.StoneDark, Pal.Black, 0.5f); b.Cylinder(new Vector3(0.02f, 0.051f, -0.48f), 0.22f, 0.2f, 0.004f, 9);
            SaveP(b, "Hearth");
        }

        // ================================================================== taşınır kurulum parçaları (pivot merkez)
        static void PartItems()
        {
            var g = new MeshBuilder(4701) { Jitter = 0.03f }; GenBodyShape(g, true); g.PivotCenter(); SaveI(g, "Item_Generator");
            var cr = new MeshBuilder(4702) { Jitter = 0.03f };
            cr.Push(); cr.Rotate(0, 0, 90f);
            cr.Color = Pal.WoodDark; foreach (float y in new[] { -0.26f, 0.22f }) cr.Cylinder(new Vector3(0, y, 0), 0.34f, 0.34f, 0.04f, 12);
            cr.Color = Pal.Wood; cr.Cylinder(new Vector3(0, -0.22f, 0), 0.12f, 0.12f, 0.44f, 10);
            cr.Color = CableCol; for (int i = 0; i < 7; i++) cr.Torus(new Vector3(0, -0.19f + i * 0.06f, 0), 0.23f, 0.035f, 14, 4);
            cr.SetSlot("Metal"); cr.Color = Pal.Iron; cr.Cylinder(new Vector3(0, -0.36f, 0), 0.03f, 0.03f, 0.72f, 8); cr.SetSlot("Main");
            cr.Pop();
            cr.Color = Pal.WoodDark; foreach (int s in new[] { -1, 1 }) cr.Plank(new Vector3(s * 0.34f, 0, 0), new Vector3(s * 0.34f, 0.46f, 0), 0.05f, 0.04f, Vector3.right);
            cr.Color = Pal.ClothRed; cr.Rod(new Vector3(-0.36f, 0.46f, 0), new Vector3(0.36f, 0.46f, 0), 0.03f, 8);
            cr.Color = CableCol; cr.Rod(new Vector3(0.1f, -0.25f, 0.2f), new Vector3(0.18f, -0.36f, 0.32f), 0.014f, 4);
            cr.PivotCenter(); SaveI(cr, "Item_CableReel");
            var lh = new MeshBuilder(4703) { Jitter = 0.02f };
            LampHeadShape(lh);
            lh.Color = Pal.Mix(GenUtil.DarkGlassColor, Pal.Cream, 0.3f); lh.Sphere(new Vector3(0, -StationAnchors.LampHeadDrop, 0), 0.115f, 10, 6, new Vector3(1f, 1.15f, 1f));
            lh.PivotCenter(); SaveI(lh, "Item_LampHead");

            var fr = new MeshBuilder(4704) { Jitter = 0.05f };   // katlanmış fişek rafı (2 kişi)
            for (int i = 0; i < 4; i++) { Vector3 o = new Vector3(0, (i / 2) * 0.12f, (i % 2 == 0 ? -0.12f : 0.12f)); fr.Color = GenUtil.Vary(fr, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f); fr.BevelBox(o, new Vector3(2.2f, 0.1f, 0.22f), 0.015f); }
            fr.Color = Pal.WoodDark; foreach (float x in new[] { -0.7f, 0.0f, 0.7f }) fr.BevelBox(new Vector3(x, 0.2f, 0), new Vector3(0.08f, 0.08f, 0.6f), 0.01f);
            foreach (float x in new[] { -0.85f, 0.85f }) StationGen.RopeWrap(fr, new Vector3(x, 0.06f, 0), Vector3.right, 0.24f, 3);
            fr.Color = Pal.LhRed; fr.Box(new Vector3(0.4f, 0.12f, 0.24f), new Vector3(0.5f, 0.05f, 0.005f));
            fr.PivotCenter(); SaveI(fr, "Item_FlareRack");
            var ft = new MeshBuilder(4705) { Jitter = 0.02f };   // 4 tüp demeti (1 kişi)
            for (int i = 0; i < 4; i++)
            {
                Vector3 o = new Vector3(0, (i / 2) * 0.15f, (i % 2) * 0.15f);
                ft.Push(); ft.Translate(o + new Vector3(-0.55f, 0, 0)); ft.Rotate(0, 0, -90f);
                ft.Color = Cardboard; ft.Tube(Vector3.zero, 0.075f, 0.072f, 0.06f, 0.058f, 1.1f, 10);
                ft.Color = Pal.LhWhite; ft.Tube(new Vector3(0, 0.38f, 0), 0.0765f, 0.0755f, 0.06f, 0.06f, 0.06f, 10);
                ft.Pop();
            }
            StationGen.RopeWrap(ft, new Vector3(-0.3f, 0.075f, 0.075f), Vector3.right, 0.17f, 2); StationGen.RopeWrap(ft, new Vector3(0.3f, 0.075f, 0.075f), Vector3.right, 0.17f, 2);
            ft.PivotCenter(); SaveI(ft, "Item_FlareTubes");
            var fc = new MeshBuilder(4706) { Jitter = 0.03f };   // kapalı fişek sandığı (1 kişi)
            fc.Color = GenUtil.Vary(fc, Pal.WoodLight, 0.04f); fc.BevelBox(new Vector3(0, 0.17f, 0), new Vector3(0.62f, 0.34f, 0.42f), 0.02f);
            fc.Color = Pal.WoodDark; fc.BevelBox(new Vector3(0, 0.355f, 0), new Vector3(0.66f, 0.04f, 0.46f), 0.01f);
            fc.Color = Pal.LhRed; foreach (int s in new[] { -1, 1 }) fc.Box(new Vector3(0, 0.2f, s * 0.212f), new Vector3(0.56f, 0.06f, 0.004f));
            fc.Color = Pal.FlowerYellow; fc.Box(new Vector3(0.24f, 0.2f, 0.213f), new Vector3(0.06f, 0.06f, 0.004f));
            fc.Color = Pal.Rope; foreach (int s in new[] { -1, 1 }) { fc.Push(); fc.Translate(s * 0.33f, 0.24f, 0); fc.Rotate(0, 0, 90f); fc.Torus(Vector3.zero, 0.06f, 0.012f, 8, 3, 180f); fc.Pop(); }
            fc.PivotCenter(); SaveI(fc, "Item_FlareCrate");

            var rs = new MeshBuilder(4707) { Jitter = 0.03f };   // ray bölümü demeti (2 kişi, 2.6 m)
            rs.SetSlot("Metal"); foreach (int s in new[] { -1, 1 }) { rs.Color = Pal.Mix(Pal.Iron, Pal.Rust, 0.3f); rs.Plank(new Vector3(-1.3f, 0.12f, s * 0.12f), new Vector3(1.3f, 0.12f, s * 0.12f), 0.05f, 0.09f, Vector3.up); rs.Color = Pal.Steel; rs.Plank(new Vector3(-1.3f, 0.175f, s * 0.12f), new Vector3(1.3f, 0.175f, s * 0.12f), 0.07f, 0.026f, Vector3.up); }
            rs.SetSlot("Main"); for (int i = 0; i < 4; i++) { rs.Color = GenUtil.Vary(rs, Pal.Mix(Pal.WoodDark, Pal.Black, 0.22f), 0.08f); rs.BevelBox(new Vector3(-1.0f + i * 0.66f, 0.03f, 0), new Vector3(0.2f, 0.09f, 0.7f), 0.012f); }
            foreach (float x in new[] { -0.75f, 0.75f }) StationGen.RopeWrap(rs, new Vector3(x, 0.11f, 0), Vector3.right, 0.2f, 2);
            rs.PivotCenter(); SaveI(rs, "Item_RailSection");
            var bs = new MeshBuilder(4708) { Jitter = 0.03f };   // tampon (1 kişi, ağır)
            bs.Color = Pal.LhWhite; bs.BevelBox(Vector3.zero, new Vector3(1.0f, 0.26f, 0.18f), 0.02f);
            bs.Color = Pal.LhRed; for (int i = 0; i < 3; i++) { bs.Push(); bs.Translate(-0.32f + i * 0.32f, 0, -0.092f); bs.Rotate(0, 0, 45f); bs.Box(Vector3.zero, new Vector3(0.1f, 0.32f, 0.006f)); bs.Pop(); }
            bs.SetSlot("Metal"); foreach (int s in new[] { -1, 1 }) { bs.Color = Pal.MetalDark; bs.Push(); bs.Translate(s * 0.32f, 0, -0.09f); bs.Rotate(-90f, 0, 0); bs.Cylinder(Vector3.zero, 0.06f, 0.06f, 0.12f, 10); bs.Color = Pal.Iron; bs.Cylinder(new Vector3(0, 0.12f, 0), 0.09f, 0.09f, 0.03f, 10); bs.Pop(); }
            bs.SetSlot("Main"); bs.PivotCenter(); SaveI(bs, "Item_BufferStop");

            var sr = new MeshBuilder(4709) { Jitter = 0.03f };   // yağlı kızak ayakları (2 kişi)
            foreach (int s in new[] { -1, 1 })
            {
                var pts = new List<Vector3> { new Vector3(-1.15f, 0, s * 0.12f), new Vector3(0.8f, 0, s * 0.12f), new Vector3(1.05f, 0.05f, s * 0.12f), new Vector3(1.22f, 0.18f, s * 0.12f), new Vector3(1.28f, 0.35f, s * 0.12f) };
                for (int i = 1; i < pts.Count; i++) { sr.Color = GenUtil.Vary(sr, Pal.WoodDark, 0.04f); sr.Plank(pts[i - 1], pts[i], 0.07f, 0.1f, new Vector3(0, 0, s), 0.01f); sr.SetSlot("Metal"); sr.Color = Pal.Mix(Pal.Steel, GreaseCol, 0.3f); sr.Plank(pts[i - 1] + Vector3.down * 0.055f, pts[i] + Vector3.down * 0.055f, 0.015f, 0.06f, new Vector3(0, 0, s)); sr.SetSlot("Main"); }
            }
            foreach (float x in new[] { -0.6f, 0.4f }) StationGen.RopeWrap(sr, new Vector3(x, 0.0f, 0), Vector3.right, 0.2f, 2);
            sr.PivotCenter(); SaveI(sr, "Item_SledRunners");
            var gb = new MeshBuilder(4710) { Jitter = 0.03f };
            Bucket(gb, Vector3.zero, GreaseCol);
            gb.Color = Pal.WoodDark; gb.Rod(new Vector3(0.02f, 0.18f, 0), new Vector3(0.1f, 0.52f, 0.05f), 0.015f, 4);
            gb.Color = Pal.Mix(Pal.GrassDry, GreaseCol, 0.5f); gb.Box(new Vector3(0.11f, 0.56f, 0.05f), new Vector3(0.08f, 0.06f, 0.03f));
            gb.PivotCenter(); SaveI(gb, "Item_GreaseBucket");
        }

        // ================================================================== PREFAB'LAR
        static GameObject Ch(Transform p, string n, Vector3 pos) => StationGen.Child(p, n, pos, Quaternion.identity);
        static GameObject Ch(Transform p, string n, Vector3 pos, Quaternion rot) => StationGen.Child(p, n, pos, rot);
        static GameObject Mc(string model, string n, Transform p, Vector3 pos, bool shadows = true) => StationGen.MeshChild(model, n, p, pos, shadows);
        static BoxCollider Bx(GameObject g, Vector3 c, Vector3 s) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
        static void Sign(Transform parent, string key) { if (s_Signs.TryGetValue(key, out var a)) Ch(parent, "SignText", a.pos, a.rot); }

        public static void BuildPrefabs()
        {
            string props = ArtIO.EnvPrefabRoot + "/Props", vis = ArtIO.EnvPrefabRoot + "/Visual";
            Color warm = new Color(1f, 0.72f, 0.42f);

            // ---- jeneratör kurulumu
            {
                var root = new GameObject("GeneratorInstall");
                var shelter = Mc("Gen_Shelter", "Shelter", root.transform, Vector3.zero);
                foreach (int s in new[] { -1, 1 }) Bx(shelter, new Vector3(s * 1.05f, 1.05f, 0.75f), new Vector3(0.2f, 2.1f, 0.2f));
                Vector3 mp = StationAnchors.GeneratorMastLocal;
                Bx(shelter, new Vector3(mp.x, StationAnchors.GeneratorMastHeight * 0.5f, mp.z), new Vector3(0.26f, StationAnchors.GeneratorMastHeight, 0.26f));
                Bx(shelter, new Vector3(0, 2.4f, -0.2f), new Vector3(2.6f, 0.12f, 2.4f));
                Ch(shelter.transform, "CableOut", mp + Vector3.up * (StationAnchors.GeneratorMastHeight - 0.1f));
                var empty = Mc("GenMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "GenMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var gen = Mc("Gen_Body", "Generator", inst.transform, Vector3.zero);
                Bx(gen, new Vector3(0, 0.55f, 0), new Vector3(1.75f, 1.1f, 1.0f));
                Bx(gen, new Vector3(-0.12f, 1.35f, 0), new Vector3(1.15f, 0.45f, 0.45f));
                Mc("Gen_Flywheel", "Flywheel", gen.transform, GenFlywheelPivot);
                Mc("Gen_PullHandle", "PullCord", gen.transform, GenCordExit, false);
                var cord = Mc("Gen_Cord", "Cord", gen.transform, GenCordExit, false); cord.transform.localScale = new Vector3(1f, 1f, 0.02f);
                Ch(gen.transform, "FuelFunnel", GenFunnelMouth);
                Mc("Gen_FuelLevel", "FuelLevel", gen.transform, GenFuelLevelBottom, false);
                Ch(gen.transform, "ExhaustSmoke", GenExhaustTop, Quaternion.LookRotation(Vector3.up, Vector3.back));
                var status = Ch(gen.transform, "StatusLamp", GenStatusLamp);
                Mc("Gen_StatusGlow", "StatusGlow", status.transform, Vector3.zero, false).SetActive(false);
                ArtPrefabs.AddLight(status.transform, "StatusLight", Vector3.zero, LightType.Point, new Color(0.55f, 1f, 0.45f), 0.5f, 1.8f).enabled = false;
                Ch(gen.transform, "PlayerSpot", new Vector3(-0.42f, 0f, 1.05f), Quaternion.Euler(0, 180f, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- lamba direkleri (13)
            for (int i = 0; i < StationAnchors.LampPostCount; i++)
            {
                Vector3 rp = StationAnchors.LampPostPos(i);
                var root = new GameObject("LampPostInstall_" + (i + 1));
                var post = Mc("LampPost_" + (i + 1), "Post", root.transform, Vector3.zero);
                var cc = post.AddComponent<CapsuleCollider>(); cc.radius = 0.2f; cc.height = StationAnchors.LampPostHeight; cc.center = new Vector3(0, StationAnchors.LampPostHeight * 0.5f, 0);
                Ch(root.transform, "CableTop", StationAnchors.LampCableTop(i) - rp);
                Ch(root.transform, "MountPoint", StationAnchors.LampMountPos(i) - rp, Quaternion.Euler(0, StationAnchors.LampArmYaw(i), 0));
                var empty = Mc("LampPostMark_" + (i + 1), "Empty", root.transform, Vector3.zero, false);
                Sign(empty.transform, "LampPostMark_" + (i + 1));
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var head = Mc("LampHead", "LampHead", inst.transform, StationAnchors.LampMountPos(i) - rp);
                head.transform.localRotation = Quaternion.Euler(0, StationAnchors.LampArmYaw(i), 0);
                Mc("LampHead_GlassOff", "GlassOff", head.transform, Vector3.zero, false);
                Mc("LampHead_GlassOn", "GlassOn", head.transform, Vector3.zero, false).SetActive(false);
                var l = ArtPrefabs.AddLight(head.transform, "LightAnchor", new Vector3(0, -StationAnchors.LampHeadDrop - 0.05f, 0), LightType.Point, warm, 3.2f, StationAnchors.LampLightRadius + 1f);
                l.enabled = false;
                inst.SetActive(false);
                Mc("LampCable_" + (i + 1), "Cable", root.transform, Vector3.zero, false).SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- fişek rampası kurulumu
            {
                var root = new GameObject("FlareRampInstall");
                var empty = Mc("FlareMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "FlareMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var rack = Mc("Flare_Rack", "Rack", inst.transform, Vector3.zero);
                Bx(rack, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.9f, 2.2f));
                Bx(rack, new Vector3(FlarePlungerTop.x, FlarePlungerTop.y * 0.5f, FlarePlungerTop.z), new Vector3(0.34f, FlarePlungerTop.y, 0.28f));
                Mc("Flare_Plunger", "Plunger", rack.transform, FlarePlungerTop, false);
                var tubes = Ch(inst.transform, "Tubes", Vector3.zero);
                for (int i = 0; i < StationAnchors.FlareTubes; i++)
                {
                    var tb = Mc("Flare_Tube", "Tube_" + i, tubes.transform, FlareTubeBase(i));
                    tb.transform.localRotation = FlareTubeRot(i);
                    Ch(tb.transform, "Muzzle", new Vector3(0, 0, FlareTubeLen + 0.02f));
                    Ch(tb.transform, "ShellSpot", new Vector3(0, 0, 0.25f));
                    Ch(tb.transform, "Fuse", new Vector3(0.12f, -0.06f, 0f));
                }
                Vector3 cp = FlareCratePos; cp.y = StationGen.GroundLocal(StationAnchors.FlareRampPos, StationAnchors.FlareRampYaw, new Vector2(cp.x, cp.z));
                var crate = Mc("Flare_Crate", "FlareCrate", inst.transform, cp);
                crate.transform.localRotation = Quaternion.Euler(0, 18f, 0);
                Bx(crate, new Vector3(0, 0.17f, 0), new Vector3(0.62f, 0.34f, 0.42f));
                Ch(crate.transform, "ShellPickup", new Vector3(0, 0.4f, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            {
                var go = ArtPrefabs.MeshObject("FlareShell", Models.Get("FlareShell"));
                var fc = go.AddComponent<CapsuleCollider>(); fc.direction = 2; fc.radius = 0.05f; fc.height = 0.45f;
                Ch(go.transform, "Spark", new Vector3(0, 0, -0.22f), Quaternion.LookRotation(Vector3.back));
                ArtPrefabs.All["FlareShell"] = ArtIO.SavePrefab(go, vis);
            }
            // ---- ray parçaları (5) + tampon
            for (int k = 0; k < StationAnchors.RailSegments; k++)
            {
                var root = new GameObject("RailInstall_" + (k + 1));
                var empty = Mc("RailMark_" + (k + 1), "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "RailMark_" + (k + 1));
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                Mc("RailSeg_" + (k + 1), "Track", inst.transform, Vector3.zero);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            {
                var root = new GameObject("RailBufferInstall");
                var empty = Mc("RailBufferMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "RailBufferMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                float yRail = StationAnchors.RailSamples[StationAnchors.RailSamples.Length - 1].y - StationAnchors.RailBufferPos.y;
                var buf = Mc("Rail_Buffer", "Buffer", inst.transform, Vector3.zero);
                Bx(buf, new Vector3(0, yRail + 0.35f, 0.5f), new Vector3(1.35f, 0.9f, 0.75f));
                Ch(buf.transform, "ImpactPoint", new Vector3(0, yRail + 0.42f, 0.06f));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- kızak rafı kurulumu + binilir kızak
            {
                var root = new GameObject("SledRackInstall");
                var rack = Mc("Sled_Rack", "Rack", root.transform, Vector3.zero);
                Bx(rack, new Vector3(0, (SledDeckBackY + SledDeckFrontY) * 0.25f, (SledDeckBackZ + SledDeckFrontZ) * 0.5f), new Vector3(1.6f, (SledDeckBackY + SledDeckFrontY) * 0.5f, SledDeckFrontZ - SledDeckBackZ + 0.2f));
                Mc("Sled_Lever", "ReleaseLever", rack.transform, SledLeverPivot, false);
                Ch(rack.transform, "SledSpot", SledSpotLocal, Quaternion.Euler(SledDeckPitch, 0, 0));
                Ch(rack.transform, "SlideStart", new Vector3(0, StationGen.GroundLocal(StationAnchors.SledRackPos, StationAnchors.SledRackYaw, new Vector2(0, SledRampEndZ)) + 0.05f, SledRampEndZ));
                Ch(rack.transform, "SlideEnd", ToLocal(StationAnchors.SledRackPos, StationAnchors.SledRackYaw, StationAnchors.SlideEndPos));
                var empty = Mc("SledMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "SledMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var sled = Mc("Sled_Body", "SledOnRack", inst.transform, SledSpotLocal);
                sled.transform.localRotation = Quaternion.Euler(SledDeckPitch, 0, 0);
                Mc("Slide_Grease", "Grease", inst.transform, Vector3.zero, false);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            {
                var go = ArtPrefabs.MeshObject("Sled", Models.Get("Sled_Body"));
                Bx(go, new Vector3(0, 0.25f, 0.05f), new Vector3(1.0f, 0.45f, 2.45f));
                float[] sz = { -0.75f, -0.25f, 0.25f, 0.7f };
                for (int i = 0; i < 4; i++) Ch(go.transform, "Seat_" + i, new Vector3(0, 0.43f, sz[i]));
                Ch(go.transform, "GripA", new Vector3(-0.36f, 0.55f, 2.0f)); Ch(go.transform, "GripB", new Vector3(0.36f, 0.55f, 2.0f));
                Ch(go.transform, "GripBack", new Vector3(0, 0.98f, -1.32f));
                Ch(go.transform, "GripL", new Vector3(-0.5f, 0.42f, -0.2f)); Ch(go.transform, "GripR", new Vector3(0.5f, 0.42f, -0.2f));
                Ch(go.transform, "CargoSpot", new Vector3(0, 0.42f, 0f));
                ArtPrefabs.All["Sled"] = ArtIO.SavePrefab(go, vis);
            }
            // ---- fırtına ağaçları (5 örnek, devrik açısı zemine göre) + genel devrik gövde / kütük
            float sh = StationAnchors.FellStumpHeight, R = TrunkR;
            GameObject FellTree(string name, float fallPitch)
            {
                var root = new GameObject(name);
                var stump = Mc("FellTree_Stump", "Stump", root.transform, Vector3.zero);
                Bx(stump, new Vector3(0, sh * 0.5f, 0), new Vector3(R * 2.5f, sh, R * 2.5f));
                var standing = Ch(root.transform, "Standing", Vector3.zero);
                var trunk = Mc("FellTree_Trunk", "Trunk", standing.transform, new Vector3(0, sh, 0));
                var cap = trunk.AddComponent<CapsuleCollider>(); cap.radius = R * 1.25f; cap.height = 6f; cap.center = new Vector3(0, 3f, 0);
                var crown = Mc("FellTree_Crown", "Crown", trunk.transform, Vector3.zero);
                Bx(crown, new Vector3(0, PineFoliageStart - sh + 1.3f, 0), new Vector3(PineBaseR * 1.1f, 2.6f, PineBaseR * 1.1f));
                Mc("FellTree_Notch", "ChopNotch", trunk.transform, Vector3.zero, false).SetActive(false);
                Ch(trunk.transform, "ChopPoint", new Vector3(0, 0.32f, R * 1.25f), Quaternion.LookRotation(Vector3.back));
                var fallen = Ch(root.transform, "Fallen", Vector3.zero, Quaternion.Euler(fallPitch, 0, 0));
                var log = Mc("FellTree_Log", "Log", fallen.transform, Vector3.zero);
                float L = StationAnchors.FellLogLength;
                Bx(log, new Vector3(0, 0.38f, 0.5f + L * 0.4f), new Vector3(R * 2.4f, 0.75f, L * 0.8f));
                Bx(log, new Vector3(0, 0.6f, L - 0.6f), new Vector3(2.2f, 1.1f, 2.6f));
                for (int k = 0; k < 3; k++) { Ch(log.transform, "ChopPoint_" + k, new Vector3(0, 0.65f, 1.6f + k * 1.4f)); Ch(log.transform, "WoodSpawn_" + k, new Vector3(0.7f, 0.4f, 1.6f + k * 1.4f)); }
                fallen.SetActive(false);
                return root;
            }
            for (int i = 0; i < StationAnchors.FellTreeDefs.Length; i++)
            {
                var d = StationAnchors.FellTreeDefs[i];
                Vector3 bp = StationAnchors.FellTreePos(i);
                Vector3 f = Quaternion.Euler(0, d.fallYaw, 0) * Vector3.forward;
                float Ls = StationAnchors.FellLogLength * d.scale;
                Vector3 ep = bp + f * Ls; float he = IslandShape.MeshHeight(ep.x, ep.z);
                float pitch = Mathf.Atan2(bp.y - he, Ls) * Mathf.Rad2Deg;
                ArtPrefabs.SaveEnv(FellTree("FellTree_" + (i + 1), pitch), props);
            }
            {
                var go = new GameObject("FallenTree");
                var log = Mc("FellTree_Log", "Log", go.transform, Vector3.zero);
                float L = StationAnchors.FellLogLength;
                Bx(log, new Vector3(0, 0.38f, 0.5f + L * 0.4f), new Vector3(R * 2.4f, 0.75f, L * 0.8f));
                Bx(log, new Vector3(0, 0.6f, L - 0.6f), new Vector3(2.2f, 1.1f, 2.6f));
                for (int k = 0; k < 3; k++) { Ch(log.transform, "ChopPoint_" + k, new Vector3(0, 0.65f, 1.6f + k * 1.4f)); Ch(log.transform, "WoodSpawn_" + k, new Vector3(0.7f, 0.4f, 1.6f + k * 1.4f)); }
                ArtPrefabs.SaveEnv(go, props);
                var stp = Mc("FellTree_Stump", "TreeStump", null, Vector3.zero);
                Bx(stp, new Vector3(0, sh * 0.5f, 0), new Vector3(R * 2.5f, sh, R * 2.5f));
                ArtPrefabs.SaveEnv(stp, props);
            }
            // ---- şömine (taş ocak yeri; soba prefab'ı ayrı, aynı noktada)
            {
                var go = Mc("Hearth", "Hearth", null, Vector3.zero);
                Bx(go, new Vector3(0.07f, 0.03f, -0.2f), new Vector3(2.08f, 0.06f, 1.3f));
                Bx(go, new Vector3(0.78f, 0.25f, -0.07f), new Vector3(0.44f, 0.5f, 0.56f));
                Ch(go.transform, "FireboxAnchor", new Vector3(0f, 0.55f, -0.45f), Quaternion.identity);
                for (int i = 0; i < HearthWoodSpots.Length; i++) Ch(go.transform, "WoodStackSpot_" + i, HearthWoodSpots[i], Quaternion.Euler(0, 90f, 0));
                Ch(go.transform, "WarmCenter", new Vector3(0f, 0.9f, -1.3f));
                ArtPrefabs.SaveEnv(go, props);
            }
            // ---- taşınır parçalar
            void Item(string model, params (string, Vector3)[] anchors)
            {
                var go = ArtPrefabs.MeshObject(model, Models.Get(model));
                go.AddComponent<BoxCollider>();
                foreach (var (n, p) in anchors) Ch(go.transform, n, p);
                ArtPrefabs.All[model] = ArtIO.SavePrefab(go, vis);
            }
            Item("Item_Generator", ("GripA", new Vector3(-0.8f, 0.1f, 0)), ("GripB", new Vector3(0.8f, 0.1f, 0)));
            Item("Item_CableReel", ("Grip", new Vector3(0, 0.25f, 0)));
            Item("Item_LampHead", ("Grip", new Vector3(0, 0.3f, 0)));
            Item("Item_FlareRack", ("GripA", new Vector3(-0.85f, 0, 0)), ("GripB", new Vector3(0.85f, 0, 0)));
            Item("Item_FlareTubes", ("Grip", Vector3.zero));
            Item("Item_FlareCrate", ("Grip", new Vector3(0, 0.17f, 0)));
            Item("Item_RailSection", ("GripA", new Vector3(-1.0f, 0, 0)), ("GripB", new Vector3(1.0f, 0, 0)));
            Item("Item_BufferStop", ("Grip", Vector3.zero));
            Item("Item_SledRunners", ("GripA", new Vector3(-0.85f, 0, 0)), ("GripB", new Vector3(0.85f, 0, 0)));
            Item("Item_GreaseBucket", ("Grip", new Vector3(0, 0.15f, 0)));
        }
    }
}
