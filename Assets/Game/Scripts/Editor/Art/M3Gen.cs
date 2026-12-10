// [M3 sanat] Gece 2 istasyonları: EL SİS DÜDÜĞÜ (kollu + körüklü) + OTOMATİK DÜDÜK kurulumu (saat mekanizması + körük) + absürt MARTI DÜDÜĞÜ
// (tünek kutusu + gagalanan korna + yem tablası), YAĞLAYICI (lamba odası dişlisi), KULE VİNCİ (batı uçurumu ↔ kumsal) + absürt ZİPLİNE /
// İNSAN SAPANI (doğu uçurumu ↔ kumsal), KULÜBE BODRUMU (kapak + merdiven + oda; Cabin prefab'ının çocuğu), KAZMA / BALTA,
// KAYA DÜŞMESİ (3 kaya + moloz + değerli eşya yuvası), kurulum parçaları.
// Sadece görsel + collider + adlı çocuk/pivot; ağ/oynanış kodu bu prefab'ların üstüne kurulur.
// Konumlar: Fener.Visual.StationAnchors ("[M3 sanat]"). Prefab şeması: docs/progress/README.md "M3 sanat".
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public static class M3Gen
    {
        static readonly Dictionary<string, (Vector3 pos, Quaternion rot)> s_Signs = new Dictionary<string, (Vector3, Quaternion)>();
        static ModelInfo SaveP(MeshBuilder b, string n) => Models.Save(b, n, "Props");
        static ModelInfo SaveI(MeshBuilder b, string n) => Models.Save(b, n, "Items");
        static ModelInfo SaveW(MeshBuilder b, string n) => Models.Save(b, n, "Environment");
        static readonly Color Leather = Pal.Mix(Pal.WoodDeep, Pal.ClothRed, 0.3f);
        static readonly Color Rubber = Pal.Mix(Pal.ClothRed, Pal.WoodDeep, 0.45f);
        static readonly Color OilAmber = new Color(0.85f, 0.55f, 0.12f);
        static Color Chalk => StationGen.ChalkCol;

        // ---- el düdüğü ölçüleri (yerel: +Z = düdük ağzı, kök = zemin)
        public static readonly Vector3 HornCrankPivot = new Vector3(0.76f, 0.95f, 0f);
        public static readonly Vector3 HornBellowsPivot = new Vector3(0f, 0.27f, -0.05f);
        public static readonly Vector3 HornThroat = new Vector3(0f, 0.9f, 0.62f);
        const float HornScale = 1.6f, HornTilt = 70f;
        public static Vector3 HornMouth => HornThroat + Quaternion.Euler(HornTilt, 0, 0) * Vector3.up * (0.735f * HornScale);
        // ---- otomatik düdük (aynı kök; yerel -X tarafı)
        public static readonly Vector3 ClockCenter = new Vector3(-1.05f, 0f, 0f);
        public static readonly Vector3 ClockDial = new Vector3(-1.05f, 0.98f, -0.26f);
        public static readonly Vector3 ClockGearPos = new Vector3(-1.33f, 0.5f, 0.02f);
        public static readonly Vector3 AutoBellowsPivot = new Vector3(-1.05f, 1.3f, 0.02f);
        // ---- martı düdüğü (yerel +Z = deniz)
        public static readonly Vector3 GullBulbBase = new Vector3(0.27f, 1.56f, 0.3f);
        public static readonly Vector3 GullPerch = new Vector3(0f, 1.37f, 0.42f);
        public static readonly Vector3 GullFeedPoint = new Vector3(-0.62f, 1.13f, 0.12f);
        // ---- yağlayıcı (GearCrankRig yereli)
        public static readonly Vector3 OilTankPos = new Vector3(-0.36f, 1.02f, 0.1f);
        public static readonly Vector3 OilLevelBottom = new Vector3(-0.36f, 1.07f, 0.232f);
        public static readonly Vector3 OilDripPoint = new Vector3(0f, 1.27f, 0.22f);
        // ---- vinç (kök yereli; +Z uçurumdan dışarı)
        public static readonly Vector3 CraneBoomPivot = new Vector3(0f, StationAnchors.CraneMastHeight, 0f);
        public static readonly Vector3 CranePulleyLocal = new Vector3(0f, 0.05f, StationAnchors.CraneReach);   // bom yereli
        public static readonly Vector3 CraneWinchPivot = new Vector3(0f, 0.95f, -1.55f);
        public const float CraneRopeDefault = 4f;
        // ---- zipline
        public const int CableSegs = 30;
        // ---- sapan (kendi yereli; +Z = iniş yönü)
        public static readonly Vector3 SlingTipL = new Vector3(-1.05f, 2.62f, 0f), SlingTipR = new Vector3(1.05f, 2.62f, 0f);
        public static readonly Vector3 SlingPouchRest = new Vector3(0f, 2.3f, -0.35f);

        public static void Build()
        {
            s_Signs.Clear();
            FogHornCrank();
            AutoHorn();
            GullHorn();
            Oiler();
            Crane();
            Zipline();
            Cellar();
            Tools();
            Rockfall();
            PartItems();
        }

        // ================================================================== yardımcılar
        static Quaternion RootRot(float yaw) => Quaternion.Euler(0f, yaw, 0f);
        static Vector3 ToLocal(Vector3 root, float yaw, Vector3 world) => Quaternion.Inverse(RootRot(yaw)) * (world - root);

        static void HornBell(MeshBuilder b, float s, Color col)
        {
            // boğaz y=0 → ağız y=0.735*s (+Y boyunca); çift cidarlı, ağız rulolu (GameplayPropsGen.FogHorn ile aynı dil)
            var outer = new List<Vector2> { new Vector2(0.065f, 0f), new Vector2(0.07f, 0.22f), new Vector2(0.1f, 0.42f), new Vector2(0.17f, 0.58f), new Vector2(0.27f, 0.68f), new Vector2(0.36f, 0.73f) };
            var inner = new List<Vector2> { new Vector2(0.335f, 0.735f), new Vector2(0.25f, 0.68f), new Vector2(0.155f, 0.585f), new Vector2(0.09f, 0.43f), new Vector2(0.058f, 0.24f), new Vector2(0.052f, 0.1f) };
            for (int i = 0; i < outer.Count; i++) outer[i] *= s;
            for (int i = 0; i < inner.Count; i++) inner[i] *= s;
            b.Lathe(outer, 14, 0, k => GenUtil.Vary(b, col, 0.03f));
            b.Lathe(inner, 14, 0, k => Pal.Mix(col, Pal.WoodDeep, 0.25f + 0.08f * k));
            b.Color = Pal.Mix(col, Pal.Gold, 0.4f);
            b.Torus(new Vector3(0f, 0.735f * s, 0f), 0.348f * s, 0.022f * s, 16, 4);
            b.Color = Pal.Mix(col, Pal.MetalDark, 0.3f);
            b.Torus(new Vector3(0f, 0.25f * s, 0f), 0.072f * s, 0.016f * s, 8, 4);
        }

        /// <summary>Akordeon körük (taban y=0, üst kapak dahil yükseklik h).</summary>
        static void BellowsShape(MeshBuilder b, float w, float d, float h, int pleats, float topT)
        {
            float ph = (h - topT) / pleats;
            for (int i = 0; i < pleats; i++)
            {
                float y = i * ph;
                b.Color = GenUtil.Vary(b, Leather, 0.05f);
                b.Box(new Vector3(0, y + ph * 0.25f, 0), new Vector3(w * 0.94f, ph * 0.5f, d * 0.94f));
                b.Color = GenUtil.Vary(b, Pal.Mul(Leather, 0.75f), 0.05f);
                b.Box(new Vector3(0, y + ph * 0.75f, 0), new Vector3(w * 0.8f, ph * 0.5f, d * 0.8f));
            }
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.BevelBox(new Vector3(0, h - topT * 0.5f, 0), new Vector3(w, topT, d), 0.01f);
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * w * 0.3f, h + 0.005f, 0), new Vector3(0.04f, 0.012f, d * 0.95f));
            b.SetSlot("Main");
        }

        static List<Vector2> GearPoly(int teeth, float rOut, float rIn)
        {
            var p = new List<Vector2>();
            float step = Mathf.PI * 2f / teeth;
            for (int i = 0; i < teeth; i++)
            {
                float a = i * step;
                p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rIn);
                p.Add(new Vector2(Mathf.Cos(a + step * 0.2f), Mathf.Sin(a + step * 0.2f)) * rOut);
                p.Add(new Vector2(Mathf.Cos(a + step * 0.5f), Mathf.Sin(a + step * 0.5f)) * rOut);
                p.Add(new Vector2(Mathf.Cos(a + step * 0.7f), Mathf.Sin(a + step * 0.7f)) * rIn);
            }
            return p;
        }

        static void HayBale(MeshBuilder b, Vector3 c, float yaw, Vector3 size)
        {
            b.Push(); b.Translate(c); b.Rotate(0, yaw, 0);
            b.Color = GenUtil.Vary(b, Pal.Mix(Pal.GrassDry, Pal.Rope, 0.45f), 0.05f);
            b.BevelBox(Vector3.zero, size, 0.05f);
            b.Color = Pal.Mul(Pal.Rope, 0.75f);
            foreach (float x in new[] { -0.28f, 0.28f }) b.Box(new Vector3(x * size.x, 0, 0), new Vector3(0.03f, size.y + 0.02f, size.z + 0.02f));
            b.Color = Pal.Mix(Pal.GrassDry, Pal.SandLight, 0.4f);
            for (int i = 0; i < 4; i++) b.Box(new Vector3(b.Rand(-0.4f, 0.4f) * size.x, size.y * 0.5f + 0.01f, b.Rand(-0.35f, 0.35f) * size.z), new Vector3(0.18f, 0.012f, 0.02f));
            b.Pop();
        }

        /// <summary>Kare kafes (4 kiriş + halka + çaprazlar) a → c.</summary>
        static void Lattice(MeshBuilder b, Vector3 a, Vector3 c, float w, Vector3 upHint, int segs, float chord, Color col, Color brace)
        {
            Vector3 ax = (c - a).normalized;
            Vector3 u = Vector3.Cross(ax, upHint); if (u.sqrMagnitude < 1e-3f) u = Vector3.Cross(ax, Vector3.forward); u.Normalize();
            Vector3 v = Vector3.Cross(u, ax).normalized;
            Vector3[] off = { (u + v) * (w * 0.5f), (u - v) * (w * 0.5f), (-u - v) * (w * 0.5f), (-u + v) * (w * 0.5f) };
            for (int k = 0; k < 4; k++) { b.Color = GenUtil.Vary(b, col, 0.05f); b.Plank(a + off[k], c + off[k], chord, chord, v, 0.01f); }
            for (int i = 0; i <= segs; i++)
            {
                Vector3 p = Vector3.Lerp(a, c, i / (float)segs);
                for (int k = 0; k < 4; k++)
                {
                    int k2 = (k + 1) % 4; Vector3 n = (off[k] + off[k2]).normalized;
                    b.Color = GenUtil.Vary(b, brace, 0.05f); b.Plank(p + off[k], p + off[k2], chord * 0.7f, chord * 0.7f, n, 0.005f);
                    if (i < segs)
                    {
                        Vector3 q = Vector3.Lerp(a, c, (i + 1) / (float)segs);
                        bool f = ((i + k) & 1) == 0;
                        b.Plank(f ? p + off[k] : p + off[k2], f ? q + off[k2] : q + off[k], chord * 0.55f, chord * 0.55f, n, 0.005f);
                    }
                }
                b.SetSlot("Metal"); b.Color = Pal.Iron;
                foreach (var o in off) b.Box(p + o, Vector3.one * chord * 1.25f);
                b.SetSlot("Main");
            }
        }

        static void ChalkFlat(MeshBuilder b, Vector2 a, Vector2 c, float y, float w = 0.035f)
        {
            Vector2 d = (c - a).normalized, s = new Vector2(-d.y, d.x) * (w * 0.5f);
            b.Color = Chalk * b.Rand(0.9f, 1.02f);
            b.QuadOut(new Vector3(a.x - s.x, y, a.y - s.y), new Vector3(c.x - s.x, y, c.y - s.y), new Vector3(c.x + s.x, y, c.y + s.y), new Vector3(a.x + s.x, y, a.y + s.y), Vector3.up);
        }

        static void StakeRing(MeshBuilder b, Vector3 root, float yaw, Vector2[] corners)
        {
            var tops = new List<Vector3>();
            for (int i = 0; i < corners.Length; i++) tops.Add(StationGen.Stake(b, root, yaw, corners[i], 0.55f, 0.06f, i == 0));
            for (int i = 0; i < tops.Count; i++) StationGen.SaggyRope(b, tops[i] + Vector3.down * 0.07f, tops[(i + 1) % tops.Count] + Vector3.down * 0.07f, 0.1f);
        }

        static void SignAt(MeshBuilder b, string key, Vector3 basePos, Vector3 normal, System.Action<MeshBuilder> icon, float boardY = 0.95f)
        {
            s_Signs[key] = StationGen.SignBoard(b, basePos, normal, boardY, icon);
        }

        // ---- tabela ikonları (yazı yok: ART_BIBLE)
        static void IconHorn(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Box(new Vector3(-0.07f, 0, 0), new Vector3(0.1f, 0.04f, 0.004f));
            b.TriOut(new Vector3(-0.02f, 0.02f, 0), new Vector3(0.1f, 0.08f, 0), new Vector3(0.1f, -0.08f, 0), Vector3.forward);
            b.TriOut(new Vector3(-0.02f, -0.02f, 0), new Vector3(-0.02f, 0.02f, 0), new Vector3(0.1f, -0.08f, 0), Vector3.forward);
            b.Color = Pal.Brass; b.Box(new Vector3(-0.13f, 0, 0), new Vector3(0.05f, 0.05f, 0.004f));
        }
        static void IconGull(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Push(); b.Rotate(0, 0, 20f); b.Box(new Vector3(-0.06f, 0.01f, 0), new Vector3(0.12f, 0.025f, 0.004f)); b.Pop();
            b.Push(); b.Rotate(0, 0, -20f); b.Box(new Vector3(0.06f, 0.01f, 0), new Vector3(0.12f, 0.025f, 0.004f)); b.Pop();
            b.Color = Pal.FlowerYellow; b.Box(new Vector3(0.0f, -0.02f, 0.001f), new Vector3(0.03f, 0.02f, 0.004f));
        }
        static void IconCrane(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Box(new Vector3(-0.1f, -0.01f, 0), new Vector3(0.025f, 0.13f, 0.004f));
            b.Box(new Vector3(0.0f, 0.05f, 0), new Vector3(0.22f, 0.022f, 0.004f));
            b.Box(new Vector3(0.1f, 0.0f, 0), new Vector3(0.006f, 0.1f, 0.004f));
            b.Color = Pal.FuelRed; b.Box(new Vector3(0.1f, -0.06f, 0), new Vector3(0.05f, 0.03f, 0.004f));
        }
        static void IconZip(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Push(); b.Rotate(0, 0, -22f); b.Box(Vector3.zero, new Vector3(0.3f, 0.014f, 0.004f)); b.Pop();
            b.Color = Pal.ClothRed; b.Box(new Vector3(0.02f, -0.05f, 0.001f), new Vector3(0.04f, 0.05f, 0.004f));
        }
        static void IconOil(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Box(new Vector3(-0.03f, -0.01f, 0), new Vector3(0.09f, 0.08f, 0.004f));
            b.Push(); b.Rotate(0, 0, 35f); b.Box(new Vector3(0.06f, 0.02f, 0), new Vector3(0.1f, 0.015f, 0.004f)); b.Pop();
            b.Color = OilAmber; b.Box(new Vector3(0.12f, -0.05f, 0.001f), new Vector3(0.025f, 0.035f, 0.004f));
        }

        // ================================================================== 1) EL SİS DÜDÜĞÜ (kollu + körüklü)
        static void FogHornCrank()
        {
            var b = new MeshBuilder(3001) { Jitter = 0.04f };
            // taş kaide + ahşap taban tahtası
            b.Color = Pal.StoneDark; b.BevelBoxBottom(new Vector3(0, -0.3f, 0), new Vector3(1.5f, 0.45f, 1.2f), 0.05f);
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.04f); b.BevelBoxBottom(new Vector3(0, 0.15f, 0), new Vector3(1.05f, 0.12f, 0.85f), 0.02f);
            // körük kılavuz direkleri (arka) + üst kiriş
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.BevelBoxBottom(new Vector3(s * 0.47f, 0.27f, -0.38f), new Vector3(0.09f, 1.15f, 0.09f), 0.015f);
            }
            b.Color = Pal.WoodDark; b.BevelBox(new Vector3(0, 1.42f, -0.38f), new Vector3(1.05f, 0.1f, 0.1f), 0.015f);
            // yan dişli kutusu (+X) + kol aksı
            b.SetSlot("Metal"); b.Color = Pal.LhRed;
            b.BevelBoxBottom(new Vector3(0.6f, 0.27f, 0f), new Vector3(0.16f, 0.85f, 0.5f), 0.02f);
            b.Color = Pal.MetalDark;
            foreach (float y in new[] { 0.45f, 0.95f }) foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(0.685f, y, s * 0.2f), new Vector3(0.02f, 0.03f, 0.03f));
            b.Color = Pal.Iron; b.Push(); b.Translate(0.68f, 0.95f, 0f); b.Rotate(0, 0, -90f); b.Cylinder(Vector3.zero, 0.035f, 0.035f, 0.1f, 8); b.Pop();
            // körükten boğaza boru (taban önü → dirsek → yukarı)
            b.Color = Pal.Brass;
            b.Rod(new Vector3(0, 0.22f, 0.38f), new Vector3(0, 0.22f, 0.62f), 0.06f, 8);
            b.Sphere(new Vector3(0, 0.22f, 0.62f), 0.065f, 8, 5);
            b.Rod(new Vector3(0, 0.22f, 0.62f), HornThroat, 0.06f, 8);
            b.Color = Pal.Mix(Pal.Brass, Pal.MetalDark, 0.3f); b.Torus(new Vector3(0, 0.6f, 0.62f), 0.075f, 0.02f, 8, 4);
            // büyük pirinç huni (denize, hafif yukarı)
            b.Push(); b.Translate(HornThroat); b.Rotate(HornTilt, 0, 0); HornBell(b, HornScale, Pal.Brass); b.Pop();
            b.SetSlot("Main");
            // huninin altında ahşap sehpa (beşik)
            float bz = 1.3f;
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
                b.Plank(new Vector3(s * 0.38f, -0.2f, bz + 0.05f), new Vector3(s * 0.2f, 0.92f, bz), 0.08f, 0.08f, Vector3.forward, 0.01f);
            }
            b.Color = Pal.Wood; b.Plank(new Vector3(-0.32f, 0.88f, bz), new Vector3(0.32f, 0.88f, bz), 0.1f, 0.08f, Vector3.up, 0.01f);
            b.Color = Pal.Mix(Pal.GrassDry, Pal.Rope, 0.5f); b.Box(new Vector3(0, 0.95f, bz), new Vector3(0.36f, 0.05f, 0.12f)); // keçe yastık
            // basınç göstergesi (oyuncu tarafı, -Z)
            b.SetSlot("Metal"); b.Color = Pal.Brass;
            b.Push(); b.Translate(-0.3f, 0.52f, -0.44f); b.Rotate(-90f, 0, 0); b.Tube(Vector3.zero, 0.09f, 0.09f, 0.075f, 0.075f, 0.04f, 10); b.Pop();
            b.SetSlot("Main"); b.Color = Pal.White;
            b.Push(); b.Translate(-0.3f, 0.52f, -0.43f); b.Rotate(-90f, 0, 0); b.Cylinder(Vector3.zero, 0.078f, 0.078f, 0.02f, 10); b.Pop();
            b.Color = Pal.ClothRed; b.Box(new Vector3(-0.28f, 0.54f, -0.455f), new Vector3(0.01f, 0.06f, 0.005f));
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f); b.Rod(new Vector3(-0.3f, 0.52f, -0.46f), new Vector3(-0.3f, 0.34f, -0.46f), 0.005f, 4); // gösterge bağı
            SaveP(b, "FogHornCrank_Body");

            // körük (pivot = taban ortası; kod Y ölçeği 0.55 … 1 ile pompalar)
            var bl = new MeshBuilder(3002) { Jitter = 0.04f };
            BellowsShape(bl, 0.82f, 0.62f, 0.62f, 6, 0.06f);
            SaveP(bl, "FogHornCrank_Bellows");

            // kol (pivot = aks; yerel X ekseninde döner): göbek + kol (aşağı) + tutamak (+X)
            var c = new MeshBuilder(3003) { Jitter = 0.03f };
            c.SetSlot("Metal"); c.Color = Pal.Iron;
            c.Push(); c.Rotate(0, 0, -90f); c.Cylinder(new Vector3(0, -0.03f, 0), 0.07f, 0.07f, 0.06f, 10); c.Pop();
            c.Color = Pal.MetalDark; c.Plank(new Vector3(0.01f, 0, 0), new Vector3(0.01f, -0.32f, 0), 0.06f, 0.03f, Vector3.right, 0.008f);
            c.Color = Pal.Iron; c.Rod(new Vector3(0.0f, -0.32f, 0), new Vector3(0.06f, -0.32f, 0), 0.02f, 6);
            c.SetSlot("Main"); c.Color = Pal.ClothRed;
            c.Rod(new Vector3(0.05f, -0.32f, 0), new Vector3(0.24f, -0.32f, 0), 0.035f, 8);
            c.Color = Pal.Mul(Pal.ClothRed, 0.8f); c.Sphere(new Vector3(0.245f, -0.32f, 0), 0.037f, 8, 4);
            SaveP(c, "FogHornCrank_Crank");
        }

        // ================================================================== 2a) OTOMATİK SİS DÜDÜĞÜ (saat mekanizması + körük; el düdüğünün yerel -X tarafı)
        static void AutoHorn()
        {
            Vector3 root = StationAnchors.AutoHornPos; float yaw = StationAnchors.AutoHornYaw;
            // ---- saat kutusu (pivot = kök; mesh yerinde)
            var k = new MeshBuilder(3011) { Jitter = 0.04f };
            Vector3 cc = ClockCenter;
            k.Color = Pal.StoneDark; k.BevelBoxBottom(cc + new Vector3(0, -0.25f, 0), new Vector3(0.7f, 0.3f, 0.62f), 0.04f);
            k.Color = GenUtil.Vary(k, Pal.Mix(Pal.ClothGreen, Pal.WoodDark, 0.35f), 0.03f);
            k.BevelBoxBottom(cc + new Vector3(0, 0.05f, 0), new Vector3(0.56f, 1.22f, 0.5f), 0.03f);
            k.Color = Pal.WoodDeep; k.BevelBox(cc + new Vector3(0, 1.29f, 0), new Vector3(0.62f, 0.06f, 0.56f), 0.015f);
            k.Color = Pal.Brass; foreach (float y in new[] { 0.12f, 1.22f }) k.Box(cc + new Vector3(0, y, -0.252f), new Vector3(0.5f, 0.025f, 0.01f));
            // kadran (-Z, oyuncu tarafı): beyaz yüz + pirinç çerçeve + saat çizgileri; ibre ayrı "ClockHand"
            k.SetSlot("Metal"); k.Color = Pal.Brass;
            k.Push(); k.Translate(ClockDial); k.Rotate(-90f, 0, 0); k.Tube(new Vector3(0, -0.01f, 0), 0.19f, 0.19f, 0.165f, 0.165f, 0.035f, 16); k.Pop();
            k.SetSlot("Main"); k.Color = Pal.Cream;
            k.Push(); k.Translate(ClockDial); k.Rotate(-90f, 0, 0); k.Cylinder(new Vector3(0, -0.01f, 0), 0.168f, 0.168f, 0.012f, 16); k.Pop();
            k.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad; Vector3 p = ClockDial + new Vector3(Mathf.Sin(a) * 0.135f, Mathf.Cos(a) * 0.135f, -0.006f);
                k.Push(); k.Translate(p); k.Rotate(0, 0, -i * 30f); k.Box(Vector3.zero, new Vector3(0.012f, i % 3 == 0 ? 0.04f : 0.022f, 0.004f)); k.Pop();
            }
            // alt kapak camı: içeride pirinç çarklar (koyu cam)
            GenUtil.DarkGlassPane(k, cc + new Vector3(0, 0.48f, -0.255f) - new Vector3(0, 0, 0f), 0.36f, 0.4f, 0.01f, 0.25f);
            // yan pencereden çark (+ ayrı dönen "ClockGear"), kurma anahtarı (+X)
            k.SetSlot("Metal"); k.Color = Pal.MetalDark;
            k.Push(); k.Translate(ClockGearPos + new Vector3(0.015f, 0, 0)); k.Rotate(0, 0, -90f); k.Tube(new Vector3(0, -0.01f, 0), 0.2f, 0.2f, 0.17f, 0.17f, 0.02f, 14); k.Pop();
            k.Color = Pal.Brass; k.Rod(cc + new Vector3(0.28f, 0.85f, 0.05f), cc + new Vector3(0.38f, 0.85f, 0.05f), 0.02f, 6);
            k.Push(); k.Translate(cc + new Vector3(0.4f, 0.85f, 0.05f)); k.Box(Vector3.zero, new Vector3(0.025f, 0.16f, 0.05f)); k.Pop();
            // kutudan düdük boğazına bakır boru + körükten kutuya bağlantı
            k.Color = Pal.Copper;
            Vector3 p0 = cc + new Vector3(0.28f, 0.35f, 0.1f), p1 = new Vector3(-0.62f, 0.35f, 0.45f), p2 = new Vector3(-0.08f, 0.22f, 0.5f);
            k.Rod(p0, p1, 0.035f, 8); k.Sphere(p1, 0.04f, 8, 4); k.Rod(p1, p2, 0.035f, 8);
            k.Color = Pal.Brass; k.Torus(new Vector3(0, 0.22f, 0.5f), 0.075f, 0.022f, 8, 4);
            k.SetSlot("Main");
            Models.Save(k, "AutoHorn_Clockwork", "Props", false, 180f, 0.4f);

            var h = new MeshBuilder(3012) { Jitter = 0.02f };   // ibre: pivot kadran merkezi, kadran düzleminde (XY), yerel Z etrafında döner
            h.SetSlot("Metal"); h.Color = Pal.Black;
            h.Box(new Vector3(0, 0.06f, -0.004f), new Vector3(0.014f, 0.13f, 0.005f));
            h.Box(new Vector3(0, -0.02f, -0.004f), new Vector3(0.012f, 0.05f, 0.005f));
            h.Color = Pal.Brass; h.Push(); h.Rotate(-90f, 0, 0); h.Cylinder(Vector3.zero, 0.018f, 0.018f, 0.012f, 8); h.Pop();
            SaveP(h, "AutoHorn_ClockHand");

            var g = new MeshBuilder(3013) { Jitter = 0.02f };   // yan çark: pivot merkez, yerel X ekseninde döner
            g.SetSlot("Metal"); g.Color = Pal.Brass;
            g.Push(); g.Rotate(0, 90f, 0); g.Extrude(GearPoly(16, 0.17f, 0.145f), 0.03f); g.Pop();
            g.Color = Pal.MetalDark; g.Push(); g.Rotate(0, 0, -90f); g.Cylinder(new Vector3(0, -0.03f, 0), 0.03f, 0.03f, 0.06f, 8); g.Pop();
            g.Color = Pal.Mul(Pal.Brass, 0.75f);
            for (int i = 0; i < 4; i++) { g.Push(); g.Rotate(i * 45f, 0, 0); g.Box(Vector3.zero, new Vector3(0.032f, 0.24f, 0.025f)); g.Pop(); }
            SaveP(g, "AutoHorn_ClockGear");

            var bl = new MeshBuilder(3014) { Jitter = 0.04f };  // kutunun üstündeki körük (pivot taban; Y ölçeği ile pompalar)
            BellowsShape(bl, 0.5f, 0.44f, 0.42f, 5, 0.05f);
            bl.SetSlot("Metal"); bl.Color = Pal.Iron;
            bl.Plank(new Vector3(0.25f, 0.42f, 0f), new Vector3(0.34f, 0.0f, 0f), 0.03f, 0.02f, Vector3.forward); // itme kolu
            bl.SetSlot("Main");
            SaveP(bl, "AutoHorn_Bellows");

            // ---- boş kurulum noktası: tebeşir taslak + kazık + ip + tabela (dünyaya bağlı)
            var e = new MeshBuilder(3015) { Jitter = 0.03f };
            Vector2 c2 = new Vector2(cc.x, cc.z);
            StationGen.ChalkPoly(e, root, yaw, new[] { c2 + new Vector2(-0.32f, -0.28f), c2 + new Vector2(0.32f, -0.28f), c2 + new Vector2(0.32f, 0.28f), c2 + new Vector2(-0.32f, 0.28f) }, true);
            StationGen.ChalkCircle(e, root, yaw, c2 + new Vector2(0, -0.45f), 0.1f, 10); // kadran
            StationGen.ChalkLine(e, root, yaw, c2 + new Vector2(0.32f, 0.1f), new Vector2(-0.55f, 0.45f));   // boru
            StationGen.ChalkLine(e, root, yaw, new Vector2(-0.55f, 0.45f), new Vector2(-0.1f, 0.5f));
            StakeRing(e, root, yaw, new[] { c2 + new Vector2(-0.55f, -0.6f), c2 + new Vector2(0.45f, -0.6f), c2 + new Vector2(0.45f, 0.5f), c2 + new Vector2(-0.55f, 0.5f) });
            SignAt(e, "AutoHornMark", StationGen.OnGround(root, yaw, new Vector2(-0.5f, -1.0f)), Vector3.back, IconHorn);
            SaveW(e, "AutoHornMark");
        }

        // ================================================================== 2b) MARTI DÜDÜĞÜ (absürt: martı tünekte korna gagalar)
        static void GullHorn()
        {
            Vector3 root = StationAnchors.GullHornPos; float yaw = StationAnchors.GullHornYaw;
            var b = new MeshBuilder(3021) { Jitter = 0.04f };
            float g0 = Mathf.Min(0f, StationGen.GroundLocal(root, yaw, Vector2.zero));
            // direk + payandalar
            b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.04f);
            b.BevelBox(new Vector3(0, (g0 - 0.35f + 1.28f) * 0.5f, 0), new Vector3(0.14f, 1.28f - g0 + 0.35f, 0.14f), 0.02f);
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = GenUtil.Vary(b, Pal.WoodGreyDark, 0.05f);
                b.Plank(new Vector3(s * 0.42f, g0 - 0.1f, 0), new Vector3(s * 0.06f, 0.7f, 0), 0.07f, 0.06f, Vector3.forward, 0.01f);
            }
            // kulübe (beyaz duvar, kırmızı çatı — fener dili)
            b.Color = Pal.WoodDark; b.BevelBox(new Vector3(0, 1.3f, 0.03f), new Vector3(0.74f, 0.05f, 0.6f), 0.01f);
            b.Color = GenUtil.Vary(b, Pal.LhWhite, 0.03f);
            b.Box(new Vector3(0, 1.53f, -0.24f), new Vector3(0.68f, 0.42f, 0.04f));
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.32f, 1.53f, 0.02f), new Vector3(0.04f, 0.42f, 0.5f));
            // ön duvar: martı boyu kapı (0.36 x 0.3)
            b.Box(new Vector3(-0.25f, 1.53f, 0.25f), new Vector3(0.18f, 0.42f, 0.04f));
            b.Box(new Vector3(0.25f, 1.53f, 0.25f), new Vector3(0.18f, 0.42f, 0.04f));
            b.Box(new Vector3(0, 1.35f, 0.25f), new Vector3(0.36f, 0.06f, 0.04f));
            b.Box(new Vector3(0, 1.7f, 0.25f), new Vector3(0.36f, 0.08f, 0.04f));
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.4f); b.Box(new Vector3(0, 1.52f, -0.2f), new Vector3(0.6f, 0.36f, 0.02f)); // iç karanlık
            b.Color = Pal.LhRed; b.Box(new Vector3(0, 1.73f, 0.275f), new Vector3(0.72f, 0.03f, 0.02f));
            // çatı
            foreach (int s in new[] { -1, 1 })
            {
                b.Push(); b.Translate(s * 0.19f, 1.86f, 0.02f); b.Rotate(0, 0, -s * 32f);
                b.Color = GenUtil.Vary(b, Pal.LhRed, 0.04f); b.BevelBox(Vector3.zero, new Vector3(0.48f, 0.04f, 0.66f), 0.01f); b.Pop();
            }
            b.Color = Pal.LhRedDark; b.Box(new Vector3(0, 1.99f, 0.02f), new Vector3(0.05f, 0.05f, 0.68f));
            // tünek çubuğu (önde)
            b.Color = Pal.WoodDark; foreach (int s in new[] { -1, 1 }) b.Plank(new Vector3(s * 0.22f, 1.31f, 0.27f), new Vector3(s * 0.22f, 1.31f, 0.46f), 0.04f, 0.04f, Vector3.up);
            b.Color = Pal.Wood; b.Rod(new Vector3(-0.26f, GullPerch.y - 0.04f, GullPerch.z), new Vector3(0.26f, GullPerch.y - 0.04f, GullPerch.z), 0.022f, 6);
            // yem tablası (-X kolu) + balık kılçığı
            b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.04f);
            b.Plank(new Vector3(-0.07f, 0.95f, 0.05f), new Vector3(-0.56f, 1.08f, 0.12f), 0.06f, 0.05f, Vector3.up, 0.01f);
            b.Color = Pal.Iron; b.Box(GullFeedPoint + new Vector3(0, -0.03f, 0), new Vector3(0.34f, 0.025f, 0.26f));
            b.Color = Pal.MetalDark; foreach (int s in new[] { -1, 1 }) { b.Box(GullFeedPoint + new Vector3(s * 0.165f, 0f, 0), new Vector3(0.012f, 0.05f, 0.26f)); b.Box(GullFeedPoint + new Vector3(0, 0f, s * 0.125f), new Vector3(0.34f, 0.05f, 0.012f)); }
            b.Color = Pal.StoneLight; b.Box(GullFeedPoint + new Vector3(0.05f, -0.005f, 0), new Vector3(0.12f, 0.008f, 0.01f));
            for (int i = 0; i < 3; i++) b.Box(GullFeedPoint + new Vector3(0.02f + i * 0.03f, -0.005f, 0), new Vector3(0.006f, 0.008f, 0.05f));
            // kuş pisliği lekeleri (komik detay)
            b.Color = Pal.White; for (int i = 0; i < 5; i++) b.Box(new Vector3(b.Rand(-0.3f, 0.3f), 1.33f, b.Rand(0.3f, 0.45f)), new Vector3(0.03f, 0.005f, 0.025f));
            SaveP(b, "GullHorn_Hut");

            // korna gövdesi (pirinç küçük huni, denize) — bulb ayrı
            var h = new MeshBuilder(3022) { Jitter = 0.03f };
            h.SetSlot("Metal"); h.Color = Pal.Iron;
            h.Plank(new Vector3(0.33f, 1.45f, 0.2f), new Vector3(0.33f, 1.45f, 0.38f), 0.04f, 0.03f, Vector3.up);
            h.Color = Pal.Brass;
            h.Rod(new Vector3(0.27f, GullBulbBase.y - 0.02f, 0.3f), new Vector3(0.27f, 1.47f, 0.34f), 0.025f, 6);
            h.Push(); h.Translate(0.27f, 1.47f, 0.34f); h.Rotate(85f, 0, 0); HornBell(h, 0.42f, Pal.Brass); h.Pop();
            h.Color = Pal.Mix(Pal.Brass, Pal.MetalDark, 0.3f); h.Torus(GullBulbBase, 0.03f, 0.012f, 8, 3);
            h.SetSlot("Main");
            SaveP(h, "GullHorn_Horn");
            var bu = new MeshBuilder(3023) { Jitter = 0.02f };  // kauçuk puar (pivot taban; kod Y ölçeğini ezer)
            bu.Color = Pal.ClothRed; bu.Sphere(new Vector3(0, 0.06f, 0), 0.06f, 10, 6, new Vector3(1f, 1.15f, 1f));
            bu.Color = Pal.Mul(Pal.ClothRed, 0.75f); bu.Cylinder(Vector3.zero, 0.028f, 0.035f, 0.02f, 8);
            SaveP(bu, "GullHorn_Bulb");

            // boş nokta
            var e = new MeshBuilder(3024) { Jitter = 0.03f };
            StationGen.ChalkCircle(e, root, yaw, Vector2.zero, 0.42f, 12);
            StationGen.ChalkLine(e, root, yaw, new Vector2(-0.35f, 0.25f), new Vector2(0f, 0.4f)); StationGen.ChalkLine(e, root, yaw, new Vector2(0f, 0.4f), new Vector2(0.35f, 0.25f)); // martı karalaması
            StationGen.ChalkLine(e, root, yaw, new Vector2(-0.62f, -0.05f), new Vector2(-0.62f, 0.3f));
            StakeRing(e, root, yaw, new[] { new Vector2(-0.7f, -0.6f), new Vector2(0.6f, -0.6f), new Vector2(0.6f, 0.6f), new Vector2(-0.7f, 0.6f) });
            SignAt(e, "GullHornMark", StationGen.OnGround(root, yaw, new Vector2(0.2f, -0.95f)), Vector3.back, IconGull);
            SaveW(e, "GullHornMark");
        }

        // ================================================================== 3) YAĞLAYICI (lamba odası dişlisi; GearCrankRig yereli, zemin y=0)
        static void Oiler()
        {
            var t = new MeshBuilder(3031) { Jitter = 0.03f };
            t.SetSlot("Metal"); t.Color = Pal.Iron;
            t.Box(new Vector3(0, 1.0f, 0.1f), new Vector3(0.24f, 0.07f, 0.24f));                                    // direğe kelepçe
            foreach (int s in new[] { -1, 1 }) t.Box(new Vector3(0.125f, 1.0f, 0.1f + s * 0.07f), new Vector3(0.02f, 0.05f, 0.02f));
            t.Plank(new Vector3(-0.12f, 0.99f, 0.1f), new Vector3(-0.42f, 0.99f, 0.1f), 0.08f, 0.025f, Vector3.up);      // kol
            t.Color = Pal.Brass;
            Vector3 tp = OilTankPos;
            t.Cylinder(tp, 0.12f, 0.12f, 0.2f, 12);
            t.Cylinder(tp + new Vector3(0, 0.2f, 0), 0.12f, 0.05f, 0.07f, 12);
            t.Color = Pal.Mix(Pal.Brass, Pal.Gold, 0.4f); t.Cylinder(tp + new Vector3(0, 0.27f, 0), 0.035f, 0.035f, 0.04f, 8);
            t.Color = Pal.Mix(Pal.Brass, Pal.MetalDark, 0.35f);
            foreach (float y in new[] { 0.02f, 0.18f }) t.Torus(tp + new Vector3(0, y, 0), 0.122f, 0.01f, 12, 3);
            t.Torus(tp + new Vector3(-0.13f, 0.14f, 0), 0.06f, 0.012f, 8, 3, 180f); // tutamak
            // seviye camı çerçevesi (+Z: dişli kolu tarafı)
            t.Color = Pal.MetalDark; t.Box(new Vector3(tp.x, tp.y + 0.11f, tp.z + 0.12f), new Vector3(0.06f, 0.17f, 0.012f));
            t.SetSlot("Glass"); t.Color = new Color(0.55f, 0.6f, 0.62f, 0.35f); t.Box(new Vector3(tp.x, tp.y + 0.11f, tp.z + 0.127f), new Vector3(0.035f, 0.15f, 0.004f));
            t.SetSlot("Main");
            Models.Save(t, "Oiler_Tank", "Props", false, 180f, 0.15f);

            var lv = new MeshBuilder(3032) { Jitter = 0f };     // yağ seviyesi (pivot altta; Y ölçeği 0..1)
            lv.SetSlot("Lamp"); lv.Color = OilAmber; lv.BoxBottom(Vector3.zero, new Vector3(0.028f, 0.14f, 0.006f));
            SaveP(lv, "Oiler_Level");

            var p = new MeshBuilder(3033) { Jitter = 0.03f };
            p.SetSlot("Metal"); p.Color = Pal.Copper;
            Vector3 a = new Vector3(tp.x + 0.1f, tp.y + 0.05f, tp.z + 0.03f), b1 = new Vector3(-0.2f, 1.36f, 0.2f), c1 = new Vector3(0f, 1.36f, 0.22f), d1 = new Vector3(0f, OilDripPoint.y + 0.01f, 0.22f);
            p.Rod(a, b1, 0.014f, 6); p.Sphere(b1, 0.017f, 6, 4); p.Rod(b1, c1, 0.014f, 6); p.Sphere(c1, 0.017f, 6, 4); p.Rod(c1, d1, 0.012f, 6, true, 0.006f);
            p.Color = Pal.Brass; p.Rod(new Vector3(-0.1f, 1.36f, 0.21f), new Vector3(-0.1f, 1.42f, 0.21f), 0.008f, 5);
            p.Color = Pal.ClothRed; p.Torus(new Vector3(-0.1f, 1.43f, 0.21f), 0.03f, 0.007f, 8, 3); // damla ayar çarkı
            p.Color = Pal.Iron; p.Box(new Vector3(0f, 1.325f, 0.22f), new Vector3(0.035f, 0.02f, 0.035f));
            SaveP(p, "Oiler_Pipe");

            // boş nokta: direğe bağlı kâğıt etiket + yerde tebeşir (lamba odası zemini düz: y = 0)
            var e = new MeshBuilder(3034) { Jitter = 0.02f };
            for (int i = 0; i < 10; i++) { float a0 = i * 36f * Mathf.Deg2Rad, a1 = (i + 0.6f) * 36f * Mathf.Deg2Rad; ChalkFlat(e, new Vector2(tp.x + Mathf.Cos(a0) * 0.15f, tp.z + Mathf.Sin(a0) * 0.15f), new Vector2(tp.x + Mathf.Cos(a1) * 0.15f, tp.z + Mathf.Sin(a1) * 0.15f), 0.004f); }
            ChalkFlat(e, new Vector2(tp.x - 0.1f, tp.z - 0.1f), new Vector2(tp.x + 0.1f, tp.z + 0.1f), 0.004f); ChalkFlat(e, new Vector2(tp.x - 0.1f, tp.z + 0.1f), new Vector2(tp.x + 0.1f, tp.z - 0.1f), 0.004f);
            e.Color = Pal.Rope; e.Box(new Vector3(-0.1f, 1.02f, 0.1f), new Vector3(0.012f, 0.03f, 0.2f));
            e.Rod(new Vector3(-0.1f, 1.02f, 0.2f), new Vector3(-0.19f, 0.94f, 0.215f), 0.004f, 4);
            Vector3 tag = new Vector3(-0.26f, 0.86f, 0.215f);
            e.Push(); e.Translate(tag); e.Rotate(0, 0, 6f);
            e.Color = Pal.Paper; e.Box(Vector3.zero, new Vector3(0.3f, 0.19f, 0.006f));
            e.Color = Pal.LhRed; e.Box(new Vector3(0, 0.08f, 0.004f), new Vector3(0.3f, 0.02f, 0.003f));
            e.Push(); e.Translate(-0.08f, -0.01f, 0.005f); e.Scale(0.55f); IconOil(e); e.Pop();
            e.Pop();
            s_Signs["OilerMark"] = (tag + new Vector3(0.04f, -0.02f, 0.006f), Quaternion.LookRotation(Vector3.back, Vector3.up));
            SaveP(e, "OilerMark");
        }

        // ================================================================== 4a) KULE VİNCİ (batı uçurumu; yerel +Z = dışarı)
        static void Crane()
        {
            Vector3 root = StationAnchors.CranePos; float yaw = StationAnchors.CraneYaw;
            float H = StationAnchors.CraneMastHeight;
            // ---- direk + taban + vinç ayakları (dünyaya bağlı tabanlar)
            var m = new MeshBuilder(3041) { Jitter = 0.05f };
            foreach (var (a, c) in new[] { (new Vector2(-1.3f, 0f), new Vector2(1.3f, 0f)), (new Vector2(0f, -2.1f), new Vector2(0f, 1.25f)) })
            {
                m.Color = GenUtil.Vary(m, Pal.WoodDeep, 0.05f);
                m.Plank(StationGen.OnGround(root, yaw, a, 0.06f), StationGen.OnGround(root, yaw, c, 0.06f), 0.26f, 0.22f, Vector3.up, 0.02f);
            }
            // safra sandıkları (taş dolu)
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 bp = StationGen.OnGround(root, yaw, new Vector2(s * 1.05f, -0.55f), -0.05f);
                m.Color = GenUtil.Vary(m, Pal.WoodDark, 0.05f); m.BevelBoxBottom(bp, new Vector3(0.6f, 0.55f, 0.6f), 0.03f);
                m.SetSlot("Metal"); m.Color = Pal.Iron; m.Box(bp + new Vector3(0, 0.45f, 0), new Vector3(0.62f, 0.04f, 0.62f)); m.SetSlot("Main");
                for (int i = 0; i < 5; i++) { m.Color = GenUtil.Vary(m, Pal.Stone, 0.08f); m.Icosphere(bp + new Vector3(m.Rand(-0.18f, 0.18f), 0.58f, m.Rand(-0.18f, 0.18f)), Vector3.one * m.Rand(0.09f, 0.14f), 0); }
                RopeWrapPost(m, bp + new Vector3(0, 0.3f, 0));
            }
            Lattice(m, new Vector3(0, -0.15f, 0), new Vector3(0, H, 0), 0.9f, Vector3.forward, 4, 0.12f, Pal.Wood, Pal.WoodDark);
            m.Color = Pal.WoodDark; m.BevelBox(new Vector3(0, H + 0.04f, 0), new Vector3(1.1f, 0.08f, 1.1f), 0.015f);
            m.SetSlot("Metal"); m.Color = Pal.Iron; m.Torus(new Vector3(0, H + 0.09f, 0), 0.32f, 0.03f, 14, 4);
            // tepe makarası (halat vinçten buraya çıkar, bom boyunca uca gider)
            m.Push(); m.Translate(0, H + 0.02f, -0.32f); m.Rotate(0, 0, 90f); m.Cylinder(new Vector3(0, -0.04f, 0), 0.12f, 0.12f, 0.08f, 10); m.Pop();
            m.SetSlot("Main");
            // vinç A-ayakları (tambur ayrı "Winch")
            Vector3 wp = CraneWinchPivot;
            foreach (int s in new[] { -1, 1 })
            {
                float gx = StationGen.GroundLocal(root, yaw, new Vector2(s * 0.5f, wp.z));
                m.Color = GenUtil.Vary(m, Pal.WoodDark, 0.05f);
                m.Plank(new Vector3(s * 0.5f, gx - 0.05f, wp.z - 0.45f), new Vector3(s * 0.5f, wp.y + 0.08f, wp.z), 0.1f, 0.1f, Vector3.right, 0.01f);
                m.Plank(new Vector3(s * 0.5f, gx - 0.05f, wp.z + 0.45f), new Vector3(s * 0.5f, wp.y + 0.08f, wp.z), 0.1f, 0.1f, Vector3.right, 0.01f);
                m.Color = Pal.WoodDeep; m.BevelBox(new Vector3(s * 0.5f, wp.y, wp.z), new Vector3(0.14f, 0.16f, 0.16f), 0.01f);
            }
            // halat: tambur üstü → direk tepesi makarası
            m.Color = Pal.Rope; m.Rod(wp + new Vector3(0, 0.24f, 0.0f), new Vector3(0, H + 0.14f, -0.32f), 0.018f, 5);
            // [0.15.2] döndürme çarkı direği (çark ayrı "SlewWheel"; direğin sol-önü)
            {
                Vector3 swp = StationAnchors.CraneSlewWheelLocal;
                float gs = StationGen.GroundLocal(root, yaw, new Vector2(swp.x, swp.z + 0.12f));
                m.Color = GenUtil.Vary(m, Pal.WoodDark, 0.05f);
                m.Plank(new Vector3(swp.x, gs - 0.1f, swp.z + 0.12f), new Vector3(swp.x, swp.y + 0.12f, swp.z + 0.12f), 0.16f, 0.16f, Vector3.forward, 0.01f);
                m.Color = Pal.WoodDeep; m.BevelBox(new Vector3(swp.x, gs + 0.06f, swp.z + 0.12f), new Vector3(0.42f, 0.14f, 0.42f), 0.02f);
                m.SetSlot("Metal"); m.Color = Pal.Iron; m.Rod(new Vector3(swp.x, swp.y, swp.z + 0.2f), new Vector3(swp.x, swp.y, swp.z - 0.06f), 0.03f, 8); m.SetSlot("Main");
            }
            // ip korkuluk: direkten uçurum kenarına (kenarda durma uyarısı)
            Vector3 k0 = StationGen.Stake(m, root, yaw, new Vector2(-1.1f, 1.15f), 0.85f, 0.07f, true), k1 = StationGen.Stake(m, root, yaw, new Vector2(1.1f, 1.15f), 0.85f, 0.07f, true);
            StationGen.SaggyRope(m, k0 + Vector3.down * 0.1f, k1 + Vector3.down * 0.1f, 0.12f, 0.016f);
            SaveW(m, "Crane_Mast");

            // ---- bom (pivot = direk tepesi; Y'de dönebilir). Kafes, karşı ağırlık, kral direği + gergi ipleri, uç makara yuvası
            var bm = new MeshBuilder(3042) { Jitter = 0.05f };
            float R = StationAnchors.CraneReach;
            Lattice(bm, new Vector3(0, 0.25f, -1.25f), new Vector3(0, 0.32f, R + 0.1f), 0.42f, Vector3.up, 6, 0.09f, Pal.WoodLight, Pal.Wood);
            bm.Color = Pal.StoneDark; bm.BevelBox(new Vector3(0, 0.15f, -1.6f), new Vector3(0.75f, 0.6f, 0.6f), 0.04f);
            bm.SetSlot("Metal"); bm.Color = Pal.Iron; foreach (float y in new[] { -0.05f, 0.35f }) bm.Box(new Vector3(0, y, -1.6f), new Vector3(0.77f, 0.05f, 0.62f));
            bm.SetSlot("Main");
            bm.Color = Pal.WoodDark; bm.Plank(new Vector3(0, 0.2f, 0), new Vector3(0, 1.55f, 0), 0.12f, 0.12f, Vector3.forward, 0.01f);
            bm.Color = Pal.Rope;
            bm.Rod(new Vector3(0, 1.55f, 0), new Vector3(0, 0.55f, R), 0.014f, 4);
            bm.Rod(new Vector3(0, 1.55f, 0), new Vector3(0, 0.45f, -1.55f), 0.014f, 4);
            bm.SetSlot("Metal"); bm.Color = Pal.MetalDark;
            foreach (int s in new[] { -1, 1 }) bm.Box(new Vector3(s * 0.08f, CranePulleyLocal.y + 0.04f, R), new Vector3(0.02f, 0.36f, 0.42f)); // uç makara yanakları
            bm.Color = Pal.Iron; bm.Rod(new Vector3(-0.1f, CranePulleyLocal.y, R), new Vector3(0.1f, CranePulleyLocal.y, R), 0.02f, 6);
            bm.SetSlot("Main");
            bm.Color = Pal.Rope; bm.Rod(new Vector3(0, 0.12f, -0.05f), new Vector3(0, CranePulleyLocal.y + 0.18f, R - 0.02f), 0.016f, 5); // halat bom altında ([0.15.2] direk ekseninden: bom dönünce kopuk görünmesin)
            bm.SetSlot("Metal"); bm.Color = Pal.Iron; bm.Torus(new Vector3(0, 0.02f, 0), 0.36f, 0.035f, 16, 4); bm.SetSlot("Main"); // döner tabla bileziği
            bm.Color = Pal.ClothRed; bm.Box(new Vector3(0, 0.7f, R - 0.1f), new Vector3(0.02f, 0.3f, 0.22f)); // uçta kırmızı bez
            SaveP(bm, "Crane_Boom");

            var pu = new MeshBuilder(3043) { Jitter = 0.02f };   // uç makara (pivot = aks; yerel X'te döner)
            pu.SetSlot("Metal"); pu.Push(); pu.Rotate(0, 0, 90f);
            pu.Color = Pal.Iron; pu.Cylinder(new Vector3(0, -0.04f, 0), 0.18f, 0.18f, 0.08f, 14);
            pu.Color = Pal.MetalDark; pu.Cylinder(new Vector3(0, -0.05f, 0), 0.05f, 0.05f, 0.1f, 8);
            pu.Pop(); pu.SetSlot("Main");
            pu.Color = Pal.Rope; pu.Push(); pu.Rotate(0, 0, 90f); pu.Torus(Vector3.zero, 0.17f, 0.018f, 14, 3, 200f); pu.Pop();
            SaveP(pu, "Crane_Pulley");

            var rp = new MeshBuilder(3044) { Jitter = 0.02f };   // halat: 1 m, pivot üstte, -Y'ye iner (Y ölçeği = boy)
            rp.Color = Pal.Rope; rp.Cylinder(new Vector3(0, -1f, 0), 0.022f, 0.022f, 1f, 6, false, false);
            Models.Save(rp, "Crane_Rope", "Props", false, 180f, 0.01f);

            // ---- kanca + yük sepeti (pivot = halat ucu)
            var hk = new MeshBuilder(3045) { Jitter = 0.04f };
            float B = StationAnchors.CraneHookToBasket;
            hk.SetSlot("Metal"); hk.Color = Pal.LhRed; hk.BevelBox(new Vector3(0, -0.1f, 0), new Vector3(0.16f, 0.2f, 0.12f), 0.02f);
            hk.Color = Pal.Iron;
            hk.Rod(new Vector3(0, -0.2f, 0), new Vector3(0, -0.3f, 0), 0.025f, 6);
            hk.Push(); hk.Translate(0, -0.38f, 0.0f); hk.Rotate(90f, 0, 0); hk.Torus(Vector3.zero, 0.08f, 0.022f, 12, 4, 270f); hk.Pop();
            hk.Torus(new Vector3(0, -0.46f, 0), 0.05f, 0.015f, 8, 3); // askı halkası
            hk.SetSlot("Main");
            float bw = 0.65f;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { hk.Color = Pal.Rope; hk.Rod(new Vector3(0, -0.47f, 0), new Vector3(sx * (bw - 0.05f), -B + 0.32f, sz * (bw - 0.05f)), 0.014f, 4); }
            hk.Color = GenUtil.Vary(hk, Pal.WoodDark, 0.04f); hk.BevelBoxBottom(new Vector3(0, -B, 0), new Vector3(bw * 2f, 0.08f, bw * 2f), 0.02f);
            for (int i = 0; i < 5; i++) { hk.Color = GenUtil.Vary(hk, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.05f); hk.Box(new Vector3(-bw + (i + 0.5f) * (bw * 2f / 5f), -B + 0.085f, 0), new Vector3(bw * 2f / 5f - 0.02f, 0.012f, bw * 2f - 0.04f)); }
            foreach (int s in new[] { -1, 1 })
            {
                hk.Color = GenUtil.Vary(hk, Pal.Wood, 0.05f);
                hk.Plank(new Vector3(-bw, -B + 0.28f, s * bw), new Vector3(bw, -B + 0.28f, s * bw), 0.06f, 0.05f, Vector3.forward, 0.01f);
                hk.Plank(new Vector3(s * bw, -B + 0.28f, -bw), new Vector3(s * bw, -B + 0.28f, bw), 0.06f, 0.05f, Vector3.right, 0.01f);
                foreach (int t in new[] { -1, 1 }) hk.Plank(new Vector3(s * bw, -B + 0.05f, t * bw), new Vector3(s * bw, -B + 0.32f, t * bw), 0.06f, 0.06f, Vector3.forward);
            }
            SaveP(hk, "Crane_Hook");

            // ---- vinç tamburu (pivot = aks; yerel X ekseninde döner; iki uçta kol = iki kişi, 180° faz)
            var w = new MeshBuilder(3046) { Jitter = 0.04f };
            w.Push(); w.Rotate(0, 0, 90f);
            w.Color = Pal.WoodDark; w.Cylinder(new Vector3(0, -0.38f, 0), 0.2f, 0.2f, 0.76f, 12);
            w.SetSlot("Metal"); w.Color = Pal.Iron;
            foreach (float y in new[] { -0.4f, 0.36f }) w.Cylinder(new Vector3(0, y, 0), 0.3f, 0.3f, 0.04f, 14);
            w.Cylinder(new Vector3(0, -0.62f, 0), 0.035f, 0.035f, 1.24f, 8);
            w.SetSlot("Main");
            for (int i = 0; i < 7; i++) { w.Color = GenUtil.Vary(w, i % 2 == 0 ? Pal.Rope : Pal.Mul(Pal.Rope, 0.85f), 0.03f); w.Torus(new Vector3(0, -0.3f + i * 0.08f, 0), 0.215f, 0.02f, 12, 3); }
            w.Pop();
            foreach (int s in new[] { -1, 1 })
            {
                float arm = s > 0 ? -0.38f : 0.38f; // A aşağıda, B yukarıda
                w.SetSlot("Metal"); w.Color = Pal.MetalDark;
                w.Plank(new Vector3(s * 0.62f, 0, 0), new Vector3(s * 0.62f, arm, 0), 0.06f, 0.035f, Vector3.right, 0.008f);
                w.SetSlot("Main"); w.Color = Pal.ClothRed;
                w.Rod(new Vector3(s * 0.62f, arm, 0), new Vector3(s * 0.84f, arm, 0), 0.035f, 8);
            }
            SaveP(w, "Crane_Winch");

            // ---- kumsal yükleme platformu (kendi yereli, düz kum; pivot zemin ortası)
            var bt = new MeshBuilder(3047) { Jitter = 0.05f };
            float D = StationAnchors.CraneBottomDeckH;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { bt.Color = GenUtil.Vary(bt, Pal.WoodGreyDark, 0.05f); bt.BevelBox(new Vector3(sx * 1.05f, D * 0.5f - 0.2f, sz * 1.05f), new Vector3(0.18f, D + 0.4f, 0.18f), 0.02f); }
            foreach (int s in new[] { -1, 1 }) { bt.Color = Pal.WoodGreyDark; bt.Plank(new Vector3(-1.2f, D - 0.12f, s * 1.05f), new Vector3(1.2f, D - 0.12f, s * 1.05f), 0.14f, 0.14f, Vector3.up, 0.01f); }
            for (int i = 0; i < 8; i++) { bt.Color = GenUtil.Vary(bt, i % 2 == 0 ? Pal.WoodGrey : Pal.Mix(Pal.WoodGrey, Pal.Wood, 0.3f), 0.05f); bt.BevelBox(new Vector3(0, D - 0.025f, -1.2f + (i + 0.5f) * 0.3f), new Vector3(2.45f, 0.05f, 0.28f), 0.008f); }
            bt.Color = Pal.Cream; // boyalı X (sepet buraya)
            foreach (float r in new[] { 45f, -45f }) { bt.Push(); bt.Translate(0, D + 0.004f, 0); bt.Rotate(0, r, 0); bt.Box(Vector3.zero, new Vector3(1.6f, 0.004f, 0.1f)); bt.Pop(); }
            // işaret çanı direği (köşe)
            Vector3 bp2 = new Vector3(1.35f, 0f, -1.35f);
            bt.Color = Pal.WoodGreyDark; bt.BevelBox(bp2 + new Vector3(0, 0.6f, 0), new Vector3(0.1f, 1.6f, 0.1f), 0.015f);
            bt.Plank(bp2 + new Vector3(0, 1.32f, 0), bp2 + new Vector3(-0.3f, 1.32f, 0), 0.06f, 0.05f, Vector3.up);
            bt.SetSlot("Metal"); bt.Push(); bt.Translate(bp2 + new Vector3(-0.28f, 1.29f, 0)); bt.Color = Pal.Brass;
            bt.Lathe(new List<Vector2> { new Vector2(0f, -0.18f), new Vector2(0.11f, -0.18f), new Vector2(0.09f, -0.1f), new Vector2(0.06f, -0.02f), new Vector2(0f, 0f) }, 10, 0, null); bt.Pop();
            bt.SetSlot("Main"); bt.Color = Pal.Rope; bt.Rod(bp2 + new Vector3(-0.28f, 1.1f, 0), bp2 + new Vector3(-0.3f, 0.75f, 0.02f), 0.008f, 4);
            // kum torbaları
            for (int i = 0; i < 3; i++) { bt.Color = GenUtil.Vary(bt, Pal.Mix(Pal.Sand, Pal.Rope, 0.4f), 0.05f); bt.Icosphere(new Vector3(-1.45f, 0.12f, -0.6f + i * 0.5f), new Vector3(0.22f, 0.13f, 0.2f), 1); }
            SaveP(bt, "Crane_Bottom");

            // ---- [0.15.2] döndürme çarkı (pivot = aks; yerel Z ekseninde döner, yüzü -Z = operatöre bakar)
            var sw = new MeshBuilder(3049) { Jitter = 0.02f };
            sw.Push(); sw.Rotate(90f, 0, 0);
            sw.Color = Pal.WoodDark; sw.Torus(Vector3.zero, 0.42f, 0.04f, 18, 4);
            sw.SetSlot("Metal"); sw.Color = Pal.Iron; sw.Cylinder(new Vector3(0, -0.06f, 0), 0.08f, 0.08f, 0.12f, 10); sw.SetSlot("Main");
            sw.Pop();
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                sw.Color = GenUtil.Vary(sw, Pal.Wood, 0.05f); sw.Rod(d * 0.07f, d * 0.42f, 0.022f, 5);
                sw.Color = Pal.ClothRed; sw.Rod(d * 0.45f, d * 0.62f, 0.03f, 6); // tutamaklar
            }
            SaveP(sw, "Crane_SlewWheel");

            // ---- [0.15.2] kara boşaltma iskelesi (alçak, düz; pivot zemin ortası; sepet buraya iner)
            var ld = new MeshBuilder(3050) { Jitter = 0.04f };
            float LD = StationAnchors.CraneLandDeckH;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { ld.Color = GenUtil.Vary(ld, Pal.WoodDark, 0.05f); ld.BevelBox(new Vector3(sx * 1.1f, LD * 0.5f - 0.25f, sz * 1.1f), new Vector3(0.16f, LD + 0.5f, 0.16f), 0.02f); }
            for (int i = 0; i < 8; i++) { ld.Color = GenUtil.Vary(ld, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.05f); ld.BevelBox(new Vector3(0, LD - 0.025f, -1.2f + (i + 0.5f) * 0.3f), new Vector3(2.45f, 0.05f, 0.28f), 0.008f); }
            foreach (int s in new[] { -1, 1 }) { ld.Color = Pal.WoodDark; ld.BevelBox(new Vector3(s * 1.1f, LD - 0.09f, 0), new Vector3(0.12f, 0.1f, 2.4f), 0.01f); }
            ld.Color = Pal.Cream; // boyalı X (sepet buraya)
            foreach (float r in new[] { 45f, -45f }) { ld.Push(); ld.Translate(0, LD + 0.004f, 0); ld.Rotate(0, r, 0); ld.Box(Vector3.zero, new Vector3(1.6f, 0.004f, 0.1f)); ld.Pop(); }
            SaveP(ld, "Crane_LandDeck");

            // ---- boş kurulum noktası (üst: tebeşir + kazık + tabela; alt: kumda bayraklı kazık + tebeşir X)
            var e = new MeshBuilder(3048) { Jitter = 0.03f };
            StationGen.ChalkPoly(e, root, yaw, new[] { new Vector2(-0.55f, -0.55f), new Vector2(0.55f, -0.55f), new Vector2(0.55f, 0.55f), new Vector2(-0.55f, 0.55f) }, true);
            StationGen.ChalkLine(e, root, yaw, new Vector2(-0.55f, -0.55f), new Vector2(0.55f, 0.55f)); StationGen.ChalkLine(e, root, yaw, new Vector2(0.55f, -0.55f), new Vector2(-0.55f, 0.55f));
            StationGen.ChalkPoly(e, root, yaw, new[] { new Vector2(-0.55f, wp.z - 0.35f), new Vector2(0.55f, wp.z - 0.35f), new Vector2(0.55f, wp.z + 0.35f), new Vector2(-0.55f, wp.z + 0.35f) }, true);
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, 0.6f), new Vector2(0, 1.2f), 0.06f); // ok: bom yönü
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, 1.2f), new Vector2(-0.25f, 0.95f), 0.06f); StationGen.ChalkLine(e, root, yaw, new Vector2(0, 1.2f), new Vector2(0.25f, 0.95f), 0.06f);
            StakeRing(e, root, yaw, new[] { new Vector2(-1.2f, -2.2f), new Vector2(1.2f, -2.2f), new Vector2(1.2f, 0.9f), new Vector2(-1.2f, 0.9f) });
            SignAt(e, "CraneMark", StationGen.OnGround(root, yaw, new Vector2(1.55f, -2.4f)), Vector3.back, IconCrane);
            Vector3 bl = ToLocal(root, yaw, StationAnchors.CraneBottomPos);
            Vector2 b2 = new Vector2(bl.x, bl.z);
            StationGen.Stake(e, root, yaw, b2 + new Vector2(1.3f, -1.3f), 1.1f, 0.07f, true);
            StationGen.ChalkLine(e, root, yaw, b2 + new Vector2(-0.8f, -0.8f), b2 + new Vector2(0.8f, 0.8f), 0.07f); StationGen.ChalkLine(e, root, yaw, b2 + new Vector2(0.8f, -0.8f), b2 + new Vector2(-0.8f, 0.8f), 0.07f);
            SaveW(e, "CraneMark");
        }

        static void RopeWrapPost(MeshBuilder b, Vector3 p)
        {
            b.Color = Pal.Rope;
            b.Torus(p + new Vector3(0, 0.05f, 0), 0.32f, 0.015f, 10, 3);
        }

        // ================================================================== 4b) ZİPLİNE + İNSAN SAPANI (doğu uçurumu → kumsal; yerel +Z = iniş yönü)
        static void Zipline()
        {
            Vector3 root = StationAnchors.ZipTopPos; float yaw = StationAnchors.ZipYaw;
            float deck = StationAnchors.ZipTopDeckH, ch = StationAnchors.ZipTopCableH;
            // ---- kule (dünyaya bağlı direk dipleri)
            var t = new MeshBuilder(3051) { Jitter = 0.05f };
            var posts = new[] { new Vector2(-0.8f, -0.85f), new Vector2(0.8f, -0.85f), new Vector2(-0.8f, 0.75f), new Vector2(0.8f, 0.75f) };
            for (int i = 0; i < 4; i++)
            {
                var p = posts[i]; float g = StationGen.GroundLocal(root, yaw, p);
                float top = i >= 2 ? ch + 0.35f : deck + 1.05f;
                t.Color = GenUtil.Vary(t, Pal.Wood, 0.05f);
                t.BevelBox(new Vector3(p.x, (g - 0.4f + top) * 0.5f, p.y), new Vector3(0.16f, top - g + 0.4f, 0.16f), 0.02f);
            }
            // platform
            t.Color = Pal.WoodDark; foreach (float z in new[] { -0.85f, 0.75f }) t.Plank(new Vector3(-0.95f, deck - 0.1f, z), new Vector3(0.95f, deck - 0.1f, z), 0.14f, 0.14f, Vector3.up, 0.01f);
            for (int i = 0; i < 6; i++) { t.Color = GenUtil.Vary(t, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.05f); t.BevelBox(new Vector3(-0.85f + (i + 0.5f) * (1.7f / 6f), deck - 0.01f, -0.05f), new Vector3(1.7f / 6f - 0.02f, 0.05f, 1.85f), 0.008f); }
            // korkuluk (yanlar + arka yarısı)
            foreach (int s in new[] { -1, 1 })
            {
                t.Color = GenUtil.Vary(t, Pal.WoodDark, 0.05f);
                t.Plank(new Vector3(s * 0.8f, deck + 0.95f, -0.85f), new Vector3(s * 0.8f, deck + 0.95f, 0.75f), 0.08f, 0.06f, Vector3.right, 0.01f);
                t.Plank(new Vector3(s * 0.8f, deck + 0.5f, -0.85f), new Vector3(s * 0.8f, deck + 0.5f, 0.75f), 0.06f, 0.05f, Vector3.right, 0.01f);
            }
            // portal kirişi + kablo gözü + çapraz payanda
            t.Color = Pal.WoodDark; t.Plank(new Vector3(-0.95f, ch + 0.25f, 0.75f), new Vector3(0.95f, ch + 0.25f, 0.75f), 0.16f, 0.16f, Vector3.forward, 0.015f);
            foreach (int s in new[] { -1, 1 }) t.Plank(new Vector3(s * 0.8f, ch - 0.45f, 0.75f), new Vector3(s * 0.15f, ch + 0.2f, 0.75f), 0.08f, 0.06f, Vector3.forward, 0.01f);
            t.SetSlot("Metal"); t.Color = Pal.Iron;
            t.Push(); t.Translate(0, ch + 0.1f, 0.75f); t.Rotate(90f, 0, 0); t.Torus(Vector3.zero, 0.06f, 0.016f, 10, 4); t.Pop();
            t.Box(new Vector3(0, ch + 0.2f, 0.75f), new Vector3(0.1f, 0.1f, 0.2f));
            // geri gergi kablosu → yerde kazık
            Vector3 anchorG = StationGen.OnGround(root, yaw, new Vector2(0f, -3.3f), 0.1f);
            t.Color = Pal.Steel; t.Rod(new Vector3(0, ch + 0.25f, 0.68f), anchorG, 0.014f, 4);
            t.SetSlot("Main");
            StationGen.Stake(t, root, yaw, new Vector2(0f, -3.35f), 0.35f, 0.1f, false);
            // basamaklar (arka, yürünebilir)
            int steps = 5;
            for (int i = 0; i < steps; i++)
            {
                float y = deck * (i + 1) / (steps + 1); float z = -1.0f - (steps - 1 - i) * 0.32f;
                float g = StationGen.GroundLocal(root, yaw, new Vector2(0, z));
                t.Color = GenUtil.Vary(t, Pal.Wood, 0.05f); t.BevelBox(new Vector3(0, (y + g - 0.2f) * 0.5f, z), new Vector3(0.9f, y - g + 0.2f, 0.32f), 0.015f);
            }
            // fener idaresi kırmızı bezi + "kask" kancası
            t.Color = Pal.ClothRed; t.Box(new Vector3(0.82f, deck + 1.0f, -0.4f), new Vector3(0.02f, 0.3f, 0.25f));
            SaveW(t, "Zip_Top");

            // ---- kablo (kök yereli; StationAnchors.ZipCablePoint ile birebir)
            var cb = new MeshBuilder(3052) { Jitter = 0.02f };
            cb.SetSlot("Metal"); cb.Color = Pal.Steel;
            Vector3 prev = ToLocal(root, yaw, StationAnchors.ZipCablePoint(0f));
            for (int i = 1; i <= CableSegs; i++)
            {
                Vector3 cur = ToLocal(root, yaw, StationAnchors.ZipCablePoint(i / (float)CableSegs));
                cb.Rod(prev, cur, 0.018f, 5, false); prev = cur;
            }
            SaveW(cb, "Zip_Cable");

            // ---- alt istasyon (kendi yereli, kök yönünde; pivot = alt direk zemini)
            var bo = new MeshBuilder(3053) { Jitter = 0.05f };
            float bh = StationAnchors.ZipBottomCableH;
            foreach (int s in new[] { -1, 1 })
            {
                bo.Color = GenUtil.Vary(bo, Pal.Wood, 0.05f);
                bo.Plank(new Vector3(s * 0.75f, -0.4f, -0.3f), new Vector3(s * 0.25f, bh + 0.35f, -0.3f), 0.16f, 0.16f, Vector3.forward, 0.02f);
                bo.Plank(new Vector3(s * 0.55f, -0.3f, -1.2f), new Vector3(s * 0.4f, bh - 0.2f, -0.3f), 0.08f, 0.08f, Vector3.right, 0.01f);
            }
            bo.Color = Pal.WoodDark; bo.Plank(new Vector3(-0.6f, bh + 0.2f, -0.3f), new Vector3(0.6f, bh + 0.2f, -0.3f), 0.14f, 0.14f, Vector3.forward, 0.015f);
            bo.SetSlot("Metal"); bo.Color = Pal.Iron;
            bo.Push(); bo.Translate(0, bh + 0.08f, -0.3f); bo.Rotate(90f, 0, 0); bo.Torus(Vector3.zero, 0.06f, 0.016f, 10, 4); bo.Pop();
            bo.SetSlot("Main");
            // tampon: eski can simidi + halat sargısı (kablonun son ~1.2 m'sinde)
            Vector3 bLocal = ToLocal(root, yaw, StationAnchors.ZipBottomPos);
            Vector3 fend = ToLocal(root, yaw, StationAnchors.ZipCablePoint(0.955f)) - bLocal;
            Vector3 fend2 = ToLocal(root, yaw, StationAnchors.ZipCablePoint(0.96f)) - bLocal;
            bo.Push(); bo.Translate(fend); bo.Rotate(Quaternion.FromToRotation(Vector3.up, (fend2 - fend).normalized));
            bo.Color = Pal.LhWhite; bo.Torus(Vector3.zero, 0.16f, 0.07f, 12, 6);
            bo.Color = Pal.LhRed; for (int i = 0; i < 4; i++) { bo.Push(); bo.Rotate(0, i * 90f + 20f, 0); bo.Box(new Vector3(0.16f, 0, 0), new Vector3(0.06f, 0.15f, 0.15f)); bo.Pop(); }
            bo.Pop();
            // iniş: saman balyaları + kum
            HayBale(bo, new Vector3(-0.15f, 0.2f, 0.45f), 8f, new Vector3(0.95f, 0.45f, 0.5f));
            HayBale(bo, new Vector3(0.1f, 0.2f, 1.05f), -5f, new Vector3(0.95f, 0.45f, 0.5f));
            HayBale(bo, new Vector3(0f, 0.62f, 0.75f), 85f, new Vector3(0.95f, 0.45f, 0.5f));
            SaveP(bo, "Zip_Bottom");

            // ---- makara + tutamak (pivot = kablo teması; yerel +Z = kablo yönü)
            var tr = new MeshBuilder(3054) { Jitter = 0.03f };
            float hd = StationAnchors.ZipHandleDrop;
            tr.SetSlot("Metal");
            foreach (int s in new[] { -1, 1 }) { tr.Color = Pal.LhRed; tr.BevelBox(new Vector3(s * 0.035f, -0.06f, 0), new Vector3(0.016f, 0.2f, 0.32f), 0.006f); }
            foreach (int z in new[] { -1, 1 })
            {
                tr.Color = Pal.MetalDark; tr.Push(); tr.Translate(0, -0.045f, z * 0.09f); tr.Rotate(0, 0, 90f);
                tr.Cylinder(new Vector3(0, -0.025f, 0), 0.045f, 0.045f, 0.05f, 10); tr.Pop();
                tr.Color = Pal.Steel; tr.Rod(new Vector3(-0.05f, -0.045f, z * 0.09f), new Vector3(0.05f, -0.045f, z * 0.09f), 0.01f, 5);
            }
            tr.Color = Pal.Iron; tr.Rod(new Vector3(0, -0.15f, 0), new Vector3(0, -hd + 0.03f, 0), 0.016f, 6);
            tr.Torus(new Vector3(0, -0.16f, 0), 0.03f, 0.01f, 8, 3);
            tr.Rod(new Vector3(-0.27f, -hd, 0), new Vector3(0.27f, -hd, 0), 0.02f, 6);
            tr.SetSlot("Main"); tr.Color = Pal.ClothRed;
            foreach (int s in new[] { -1, 1 }) tr.Rod(new Vector3(s * 0.08f, -hd, 0), new Vector3(s * 0.28f, -hd, 0), 0.028f, 8);
            tr.SetSlot("Metal"); tr.Color = Pal.Iron;
            tr.Push(); tr.Translate(0, -hd - 0.08f, 0); tr.Rotate(90f, 0, 0); tr.Torus(Vector3.zero, 0.04f, 0.009f, 10, 3, 270f); tr.Pop(); // yük kancası
            tr.SetSlot("Main");
            SaveP(tr, "Zip_Trolley");

            // ---- insan sapanı (kendi yereli; +Z = iniş yığınına; pivot zemin ortası)
            var sl = new MeshBuilder(3055) { Jitter = 0.05f };
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 tip = s < 0 ? SlingTipL : SlingTipR;
                sl.Color = GenUtil.Vary(sl, Pal.Bark, 0.05f);
                sl.Rod(new Vector3(s * 0.35f, -0.5f, 0.05f), new Vector3(s * 0.45f, 1.4f, 0f), 0.16f, 7, true, 0.13f);
                sl.Rod(new Vector3(s * 0.45f, 1.35f, 0f), tip, 0.12f, 7, true, 0.08f);
                sl.Color = Pal.Mix(Pal.WoodLight, Pal.Sand, 0.3f); sl.Cylinder(tip + new Vector3(0, -0.02f, 0), 0.08f, 0.07f, 0.04f, 7);
                sl.Color = Pal.Rope; sl.Torus(tip + new Vector3(0, -0.15f, 0), 0.1f, 0.025f, 8, 3);
                // payanda (geri)
                sl.Color = GenUtil.Vary(sl, Pal.WoodDark, 0.05f); sl.Plank(new Vector3(s * 0.5f, -0.2f, -1.4f), new Vector3(s * 0.45f, 1.5f, -0.05f), 0.1f, 0.1f, Vector3.right, 0.01f);
            }
            sl.Color = Pal.WoodDark; sl.Plank(new Vector3(-0.55f, 0.9f, 0f), new Vector3(0.55f, 0.9f, 0f), 0.12f, 0.1f, Vector3.forward, 0.01f);
            foreach (int s in new[] { -1, 1 }) StationGen.RopeWrap(sl, new Vector3(s * 0.45f, 0.9f, 0f), Vector3.up, 0.15f, 3);
            // nişan: arkada saman yastığı (geri çekilen oyuncuya)
            HayBale(sl, new Vector3(0, 0.22f, -1.6f), 0f, new Vector3(1.0f, 0.45f, 0.55f));
            // komik tabela direği (ikon: fırlayan adam yok; kırmızı bayrak)
            sl.Color = Pal.WoodDark; sl.BevelBox(new Vector3(-1.4f, 0.5f, -0.6f), new Vector3(0.08f, 1.4f, 0.08f), 0.01f);
            sl.Color = Pal.ClothRed; sl.Box(new Vector3(-1.4f, 1.1f, -0.45f), new Vector3(0.02f, 0.22f, 0.3f));
            SaveP(sl, "Sling_Frame");

            var po = new MeshBuilder(3056) { Jitter = 0.04f };  // pouch (pivot merkez): kavisli deri oturak
            for (int i = 0; i < 5; i++)
            {
                float x = -0.3f + i * 0.15f; float y = 0.05f * Mathf.Abs(x) / 0.3f;
                po.Color = GenUtil.Vary(po, Leather, 0.05f); po.Push(); po.Translate(x, y, 0); po.Rotate(0, 0, -x * 25f); po.BevelBox(Vector3.zero, new Vector3(0.16f, 0.04f, 0.38f), 0.01f); po.Pop();
            }
            po.SetSlot("Metal"); po.Color = Pal.Brass; foreach (int s in new[] { -1, 1 }) po.Torus(new Vector3(s * 0.34f, 0.06f, 0), 0.04f, 0.012f, 8, 3);
            po.SetSlot("Main");
            SaveP(po, "Sling_Pouch");
            var bd = new MeshBuilder(3057) { Jitter = 0.02f };  // lastik bant: 1 m, pivot = çatal ucu, +Z boyunca (Z ölçeği = boy)
            bd.Color = Rubber; bd.Push(); bd.Rotate(90f, 0, 0); bd.Cylinder(Vector3.zero, 0.045f, 0.045f, 1f, 6, false, false); bd.Pop();
            Models.Save(bd, "Sling_Band", "Props", false, 180f, 0.01f);

            // ---- tepedeki iniş yığını (saman; kendi yereli)
            var hy = new MeshBuilder(3058) { Jitter = 0.05f };
            HayBale(hy, new Vector3(-0.55f, 0.22f, 0f), 3f, new Vector3(1.0f, 0.45f, 0.55f));
            HayBale(hy, new Vector3(0.55f, 0.22f, 0.05f), -4f, new Vector3(1.0f, 0.45f, 0.55f));
            HayBale(hy, new Vector3(0f, 0.22f, 0.65f), 92f, new Vector3(1.0f, 0.45f, 0.55f));
            HayBale(hy, new Vector3(0f, 0.22f, -0.65f), 88f, new Vector3(1.0f, 0.45f, 0.55f));
            HayBale(hy, new Vector3(0.05f, 0.66f, 0f), 45f, new Vector3(1.0f, 0.45f, 0.55f));
            hy.Color = Pal.Mix(Pal.GrassDry, Pal.SandLight, 0.3f); hy.Icosphere(new Vector3(0, 0.02f, 0), new Vector3(1.7f, 0.06f, 1.6f), 1);
            SaveP(hy, "Zip_LandingHay");

            // ---- boş nokta (üst tebeşir + kazık/ip + tabela; alt bayraklı kazık; sapan yeri tebeşir halka)
            var e = new MeshBuilder(3059) { Jitter = 0.03f };
            StationGen.ChalkPoly(e, root, yaw, new[] { new Vector2(-0.8f, -0.85f), new Vector2(0.8f, -0.85f), new Vector2(0.8f, 0.75f), new Vector2(-0.8f, 0.75f) }, true);
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, -0.4f), new Vector2(0, 0.6f), 0.06f);
            StationGen.ChalkLine(e, root, yaw, new Vector2(0, 0.6f), new Vector2(-0.25f, 0.35f), 0.06f); StationGen.ChalkLine(e, root, yaw, new Vector2(0, 0.6f), new Vector2(0.25f, 0.35f), 0.06f);
            StakeRing(e, root, yaw, new[] { new Vector2(-1.1f, -1.3f), new Vector2(1.1f, -1.3f), new Vector2(1.1f, 0.6f), new Vector2(-1.1f, 0.6f) });
            SignAt(e, "ZipMark", StationGen.OnGround(root, yaw, new Vector2(-1.45f, -1.6f)), Vector3.back, IconZip);
            Vector2 b2 = new Vector2(bLocal.x, bLocal.z);
            StationGen.Stake(e, root, yaw, b2, 1.1f, 0.07f, true);
            StationGen.ChalkCircle(e, root, yaw, b2 + new Vector2(0, 0.6f), 0.5f, 12);
            Vector3 sLoc = ToLocal(root, yaw, StationAnchors.SlingshotPos);
            StationGen.Stake(e, root, yaw, new Vector2(sLoc.x, sLoc.z), 0.8f, 0.06f, true);
            StationGen.ChalkCircle(e, root, yaw, new Vector2(sLoc.x, sLoc.z), 0.9f, 12);
            Vector3 lLoc = ToLocal(root, yaw, StationAnchors.SlingLandingPos);
            StationGen.ChalkCircle(e, root, yaw, new Vector2(lLoc.x, lLoc.z), 1.2f, 14);
            SaveW(e, "ZipMark");
        }

        // ================================================================== 5) KULÜBE BODRUMU (kulübe yereli; Cabin prefab'ının çocuğu)
        public static readonly Vector3 CellarLampPos = new Vector3(0.9f, -1.0f, 2.3f);
        public static readonly Vector3 ToolSlotPickaxe = new Vector3(3.86f, -1.3f, 0.55f), ToolSlotAxe = new Vector3(3.86f, -1.3f, 1.35f);
        public static Quaternion ToolSlotRot => Quaternion.LookRotation(Vector3.right, Vector3.forward); // eşya yerel X = yukarı (sap dik, kafa üstte), düz yüzü duvara
        public static readonly Vector3[] PartSpots = { new Vector3(0.25f, -1.62f, 3.0f), new Vector3(0.95f, -1.62f, 3.0f), new Vector3(0.6f, -2.12f, 3.0f) };
        public static readonly Vector3 LadderBottom = new Vector3(2.0f, StationAnchors.CellarFloorY, 1.05f), LadderTop = new Vector3(2.0f, CabinSpec.FloorHeight, 1.35f);

        static void Cellar()
        {
            var b = new MeshBuilder(3061) { Jitter = 0.05f };
            var col = new MeshBuilder(3062);
            Vector2 mn = StationAnchors.CellarRoomMin, mx = StationAnchors.CellarRoomMax;
            float y0 = StationAnchors.CellarFloorY, y1 = -0.3f, T = 0.25f, F = CabinSpec.FloorHeight;
            Vector2 hMin = StationAnchors.CellarHatchMin, hMax = StationAnchors.CellarHatchMax;
            void Solid(Vector3 a, Vector3 c, Color cl) { b.Color = cl; b.BoxMinMax(a, c); col.BoxMinMax(a, c); }
            // zemin (sıkıştırılmış toprak) + taş döşeme
            Solid(new Vector3(mn.x - T, y0 - 0.3f, mn.y - T), new Vector3(mx.x + T, y0, mx.y + T), Pal.Mix(Pal.Dirt, Pal.StoneDark, 0.4f));
            for (int i = 0; i < 26; i++)
            {
                float x = b.Rand(mn.x + 0.2f, mx.x - 0.2f), z = b.Rand(mn.y + 0.2f, mx.y - 0.2f);
                b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Stone, Pal.Dirt, 0.3f), 0.08f);
                b.Push(); b.Translate(x, y0 + 0.008f, z); b.Rotate(0, b.Rand(0, 90), 0); b.Box(Vector3.zero, new Vector3(b.Rand(0.3f, 0.5f), 0.016f, b.Rand(0.25f, 0.45f))); b.Pop();
            }
            // duvarlar (taş blok sıraları)
            Color wallC = Pal.Mix(Pal.StoneDark, Pal.RockWarm, 0.35f);
            Solid(new Vector3(mn.x - T, y0, mn.y - T), new Vector3(mn.x, y1, mx.y + T), wallC);
            Solid(new Vector3(mx.x, y0, mn.y - T), new Vector3(mx.x + T, y1, mx.y + T), wallC);
            Solid(new Vector3(mn.x, y0, mn.y - T), new Vector3(mx.x, y1, mn.y), wallC);
            Solid(new Vector3(mn.x, y0, mx.y), new Vector3(mx.x, y1, mx.y + T), wallC);
            void BrickRow(Vector3 start, Vector3 dir, float len, Vector3 n, float y, float off)
            {
                float u = -off;
                while (u < len)
                {
                    float l = b.Rand(0.38f, 0.62f); float ua = Mathf.Max(0f, u), ub = Mathf.Min(len, u + l);
                    if (ub - ua > 0.08f)
                    {
                        b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Stone, Pal.RockWarm, b.Rand(0.1f, 0.6f)), 0.07f);
                        Vector3 c = start + dir * ((ua + ub) * 0.5f) + Vector3.up * y + n * 0.012f;
                        Vector3 sz = dir * (ub - ua - 0.03f) + Vector3.up * 0.27f + n * 0.03f;
                        b.Box(c, new Vector3(Mathf.Abs(sz.x), sz.y, Mathf.Abs(sz.z)));
                    }
                    u += l;
                }
            }
            for (float y = y0 + 0.17f; y < y1 - 0.1f; y += 0.31f)
            {
                float off = b.Rand(0f, 0.3f);
                BrickRow(new Vector3(mn.x, 0, mn.y), Vector3.right, mx.x - mn.x, Vector3.forward, y, off);
                BrickRow(new Vector3(mn.x, 0, mx.y), Vector3.right, mx.x - mn.x, Vector3.back, y, off);
                BrickRow(new Vector3(mn.x, 0, mn.y), Vector3.forward, mx.y - mn.y, Vector3.right, y, off);
                BrickRow(new Vector3(mx.x, 0, mn.y), Vector3.forward, mx.y - mn.y, Vector3.left, y, off);
            }
            // tavan kirişleri (temelin altı; kuyu boşluğunu boş bırakır)
            foreach (float x in new[] { -0.2f, 0.9f, 3.05f })
            { b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.BevelBox(new Vector3(x, y1 - 0.08f, (mn.y + mx.y) * 0.5f), new Vector3(0.16f, 0.16f, mx.y - mn.y + 0.4f), 0.015f); }
            b.Color = GenUtil.Vary(b, Pal.WoodDeep, 0.05f); b.BevelBox(new Vector3((mn.x + mx.x) * 0.5f, y1 - 0.2f, -0.6f), new Vector3(mx.x - mn.x, 0.14f, 0.16f), 0.015f);
            // kuyu kenarı ahşap çerçeve (temelin alt ağzı) + zeminde kapak çerçevesi (demir şerit + menteşe yaprakları)
            b.Color = Pal.WoodDeep;
            b.BoxMinMax(new Vector3(hMin.x - 0.08f, y1 - 0.12f, hMin.y - 0.08f), new Vector3(hMax.x + 0.08f, y1, hMin.y));
            b.BoxMinMax(new Vector3(hMin.x - 0.08f, y1 - 0.12f, hMax.y), new Vector3(hMax.x + 0.08f, y1, hMax.y + 0.08f));
            b.BoxMinMax(new Vector3(hMin.x - 0.08f, y1 - 0.12f, hMin.y), new Vector3(hMin.x, y1, hMax.y));
            b.BoxMinMax(new Vector3(hMax.x, y1 - 0.12f, hMin.y), new Vector3(hMax.x + 0.08f, y1, hMax.y));
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            b.BoxMinMax(new Vector3(hMin.x - 0.05f, F, hMin.y - 0.05f), new Vector3(hMax.x + 0.05f, F + 0.008f, hMin.y));
            b.BoxMinMax(new Vector3(hMin.x - 0.05f, F, hMin.y), new Vector3(hMin.x, F + 0.008f, hMax.y));
            b.BoxMinMax(new Vector3(hMax.x, F, hMin.y), new Vector3(hMax.x + 0.05f, F + 0.008f, hMax.y));
            foreach (float x in new[] { -0.3f, 0.3f }) b.BoxMinMax(new Vector3((hMin.x + hMax.x) * 0.5f + x - 0.07f, F, hMax.y), new Vector3((hMin.x + hMax.x) * 0.5f + x + 0.07f, F + 0.008f, hMax.y + 0.12f));
            b.SetSlot("Main");
            // merdiven (kuyudan bodruma; hafif eğik)
            Vector3 lb = LadderBottom, lt = new Vector3(LadderTop.x, F - 0.05f, hMax.y - 0.1f);
            foreach (int s in new[] { -1, 1 }) { b.Color = GenUtil.Vary(b, Pal.Wood, 0.04f); b.Plank(lb + new Vector3(s * 0.27f, 0, 0), lt + new Vector3(s * 0.27f, 0, 0), 0.06f, 0.08f, Vector3.back, 0.01f); }
            for (int i = 1; i <= 9; i++) { float k = i / 10f; Vector3 p = Vector3.Lerp(lb, lt, k); b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.05f); b.Rod(p + new Vector3(-0.27f, 0, 0), p + new Vector3(0.27f, 0, 0), 0.022f, 6); }
            // batı duvarı rafı: kavanozlar, sandıklar, halat
            float sx0 = mn.x + 0.02f, sx1 = mn.x + 0.44f;
            foreach (float z in new[] { -0.95f, 0.3f, 1.55f }) { b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.BoxMinMax(new Vector3(sx0, y0, z - 0.04f), new Vector3(sx1, y0 + 1.75f, z + 0.04f)); }
            foreach (float y in new[] { 0.45f, 0.95f, 1.45f })
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f); b.BoxMinMax(new Vector3(sx0, y0 + y - 0.03f, -1.0f), new Vector3(sx1, y0 + y + 0.02f, 1.6f));
                col.BoxMinMax(new Vector3(sx0, y0, -1.0f), new Vector3(sx1, y0 + 1.75f, 1.6f));
                for (int i = 0; i < 6; i++)
                {
                    float z = b.Rand(-0.9f, 1.5f); Vector3 p = new Vector3(b.Rand(sx0 + 0.12f, sx1 - 0.12f), y0 + y + 0.02f, z);
                    int kind = b.RandInt(0, 3);
                    if (kind == 0) { b.SetSlot("Glass"); b.Color = new Color(0.5f, 0.62f, 0.5f, 0.6f); b.Cylinder(p, 0.07f, 0.07f, 0.18f, 8); b.SetSlot("Main"); b.Color = Pal.Mix(Pal.Berry, Pal.WoodDeep, 0.3f); b.Cylinder(p + Vector3.up * 0.01f, 0.06f, 0.06f, 0.11f, 8); b.Color = Pal.Cream; b.Cylinder(p + Vector3.up * 0.18f, 0.075f, 0.075f, 0.02f, 8); }
                    else if (kind == 1) { b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.05f); b.BevelBoxBottom(p, new Vector3(0.26f, 0.2f, 0.3f), 0.015f); }
                    else { b.Color = Pal.Rope; b.Torus(p + Vector3.up * 0.04f, 0.1f, 0.035f, 10, 4); }
                }
            }
            // kuzey duvarı: parça rafı (PartSpot_0..2)
            foreach (float y in new[] { 0.35f, 0.85f })
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f); b.BoxMinMax(new Vector3(0.0f, y0 + y - 0.03f, mx.y - 0.45f), new Vector3(1.3f, y0 + y + 0.02f, mx.y - 0.02f));
            }
            foreach (float x in new[] { 0.02f, 1.28f }) { b.Color = Pal.WoodDark; b.BoxMinMax(new Vector3(x - 0.03f, y0, mx.y - 0.45f), new Vector3(x + 0.03f, y0 + 1.0f, mx.y - 0.02f)); }
            col.BoxMinMax(new Vector3(0.0f, y0, mx.y - 0.45f), new Vector3(1.3f, y0 + 0.9f, mx.y));
            b.Color = Pal.Paper; b.Box(new Vector3(0.65f, y0 + 0.95f, mx.y - 0.015f), new Vector3(0.3f, 0.18f, 0.005f)); // idare listesi kâğıdı
            b.Color = Pal.LhRed; b.Box(new Vector3(0.65f, y0 + 1.02f, mx.y - 0.02f), new Vector3(0.3f, 0.02f, 0.004f));
            // doğu duvarı: alet panosu (kazma + balta boyalı silüet + kancalar)
            float rx = mx.x - 0.03f;
            b.Color = GenUtil.Vary(b, Pal.WoodGrey, 0.04f); b.BoxMinMax(new Vector3(rx - 0.03f, y0 + 0.65f, 0.05f), new Vector3(rx, y0 + 2.0f, 1.85f));
            b.Color = Pal.Mix(Pal.Cream, Pal.WoodGrey, 0.35f);
            foreach (var slot in new[] { ToolSlotPickaxe, ToolSlotAxe })
            {
                b.Box(new Vector3(rx - 0.035f, slot.y, slot.z), new Vector3(0.004f, 0.8f, 0.05f));
                b.Box(new Vector3(rx - 0.035f, slot.y + 0.42f, slot.z), new Vector3(0.004f, 0.06f, slot == ToolSlotPickaxe ? 0.5f : 0.22f));
                b.SetSlot("Metal"); b.Color = Pal.Iron;
                foreach (float dz in new[] { -0.06f, 0.06f }) b.Rod(new Vector3(rx - 0.03f, slot.y + 0.3f, slot.z + dz), new Vector3(rx - 0.12f, slot.y + 0.33f, slot.z + dz), 0.01f, 4);
                b.SetSlot("Main"); b.Color = Pal.Mix(Pal.Cream, Pal.WoodGrey, 0.35f);
            }
            col.BoxMinMax(new Vector3(rx - 0.05f, y0 + 0.65f, 0.05f), new Vector3(mx.x, y0 + 2.0f, 1.85f));
            // köşe: fıçılar + çuvallar (güneydoğu)
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = new Vector3(3.45f - i * 0.65f, y0, -0.75f);
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f); b.Cylinder(p, 0.27f, 0.27f, 0.75f, 10);
                b.SetSlot("Metal"); b.Color = Pal.Iron; foreach (float y in new[] { 0.12f, 0.6f }) b.Torus(p + Vector3.up * y, 0.275f, 0.014f, 10, 3); b.SetSlot("Main");
                col.BoxMinMax(p + new Vector3(-0.27f, 0, -0.27f), p + new Vector3(0.27f, 0.75f, 0.27f));
            }
            for (int i = 0; i < 3; i++) { b.Color = GenUtil.Vary(b, Pal.Mix(Pal.Sand, Pal.Rope, 0.4f), 0.05f); b.Icosphere(new Vector3(1.55f + i * 0.42f, y0 + 0.18f, -0.9f), new Vector3(0.22f, 0.2f, 0.18f), 1); }
            // örümcek ağı (köşe)
            b.SetSlot("DoubleSided"); b.Color = new Color(0.85f, 0.85f, 0.82f);
            b.Tri(new Vector3(mn.x + 0.01f, y1 - 0.02f, mx.y - 0.01f), new Vector3(mn.x + 0.5f, y1 - 0.02f, mx.y - 0.01f), new Vector3(mn.x + 0.01f, y1 - 0.45f, mx.y - 0.01f));
            b.SetSlot("Main");
            Models.Save(b, "Cellar_Room", "Buildings", false, 180f, 0.9f);
            Models.SaveCollider(Models.Get("Cellar_Room"), col);

            // ---- kapak (pivot = menteşe ekseni (arka kenar, zemin üstü); kapalıyken -Z'ye uzanır; aç = localRotation X +105)
            var l = new MeshBuilder(3063) { Jitter = 0.05f };
            float lw = hMax.x - hMin.x - 0.02f, ld = hMax.y - hMin.y - 0.02f;
            for (int i = 0; i < 3; i++) { l.Color = GenUtil.Vary(l, i % 2 == 0 ? Pal.Wood : Pal.WoodLight, 0.05f); l.BevelBox(new Vector3(-lw * 0.5f + (i + 0.5f) * lw / 3f, -0.02f, -ld * 0.5f - 0.01f), new Vector3(lw / 3f - 0.012f, 0.055f, ld), 0.008f); }
            l.SetSlot("Metal"); l.Color = Pal.Iron;
            foreach (float x in new[] { -0.3f, 0.3f }) l.Box(new Vector3(x, 0.01f, -ld * 0.45f), new Vector3(0.07f, 0.008f, ld * 0.85f));
            foreach (float x in new[] { -0.3f, 0.3f }) { l.Push(); l.Translate(x, 0f, 0f); l.Rotate(0, 0, 90f); l.Cylinder(new Vector3(0, -0.06f, 0), 0.02f, 0.02f, 0.12f, 6); l.Pop(); }
            l.Color = Pal.Brass; l.Torus(new Vector3(0, 0.02f, -ld + 0.12f), 0.055f, 0.01f, 10, 3);
            l.Box(new Vector3(0, 0.015f, -ld + 0.06f), new Vector3(0.05f, 0.012f, 0.03f));
            l.SetSlot("Main");
            SaveP(l, "Cellar_Lid");

            // ---- tavan lambası (pivot = lamba ortası; zincir yukarı); cam ayrı ("LampGlow", kod yakar)
            var lp = new MeshBuilder(3064) { Jitter = 0.03f };
            lp.SetSlot("Metal"); lp.Color = Pal.MetalDark;
            lp.Cylinder(new Vector3(0, -0.12f, 0), 0.08f, 0.09f, 0.04f, 8);
            lp.Cone(new Vector3(0, 0.1f, 0), 0.1f, 0.08f, 8);
            foreach (int i in new[] { 0, 1, 2, 3 }) { Vector3 o = GenUtil.Polar(i * 90f + 45f, 0.075f, 0f); lp.Rod(o + Vector3.down * 0.08f, o + Vector3.up * 0.1f, 0.006f, 4); }
            lp.Color = Pal.Iron; for (int i = 0; i < 5; i++) lp.Torus(new Vector3(0, 0.22f + i * 0.08f, 0), 0.02f, 0.006f, 6, 3);
            lp.SetSlot("Glass"); lp.Color = new Color(0.55f, 0.5f, 0.42f, 0.5f); lp.Cylinder(new Vector3(0, -0.08f, 0), 0.06f, 0.06f, 0.17f, 8);
            lp.SetSlot("Main");
            SaveP(lp, "Cellar_Lamp");
            var lg = new MeshBuilder(3065) { Jitter = 0f };
            lg.SetSlot("Lamp"); lg.Color = Pal.Glow; lg.Cylinder(new Vector3(0, -0.075f, 0), 0.055f, 0.055f, 0.16f, 8);
            lg.SetSlot("LampCore"); lg.Color = Color.white; lg.Sphere(new Vector3(0, -0.02f, 0), 0.025f, 6, 4);
            SaveP(lg, "Cellar_LampGlow");
        }

        // ================================================================== 5b) KAZMA + BALTA (taşınır alet; yerel X = sap, kafa +X ucunda, kafa düzlemi XY)
        public static readonly Vector3 PickGrip = new Vector3(-0.3f, 0, 0), PickStrike = new Vector3(0.36f, -0.27f, 0);
        public static readonly Vector3 AxeGrip = new Vector3(-0.28f, 0, 0), AxeStrike = new Vector3(0.43f, 0.16f, 0);
        static void Tools()
        {
            var p = new MeshBuilder(3071) { Jitter = 0.03f };
            p.Color = GenUtil.Vary(p, Pal.WoodLight, 0.04f); p.Rod(new Vector3(-0.44f, 0, 0), new Vector3(0.44f, 0, 0), 0.022f, 7, true, 0.026f);
            p.Color = Leather; p.Rod(new Vector3(-0.43f, 0, 0), new Vector3(-0.2f, 0, 0), 0.027f, 7);
            p.Color = Pal.Mul(Leather, 0.8f); foreach (float x in new[] { -0.38f, -0.3f, -0.22f }) p.Torus(new Vector3(x, 0, 0), 0.028f, 0.006f, 8, 3);
            p.SetSlot("Metal"); p.Color = Pal.Iron;
            p.BevelBox(new Vector3(0.4f, 0, 0), new Vector3(0.08f, 0.1f, 0.06f), 0.01f);
            p.Rod(new Vector3(0.4f, 0.03f, 0), new Vector3(0.37f, 0.27f, 0), 0.03f, 6, true, 0.006f);    // sivri uç
            p.Rod(new Vector3(0.4f, -0.03f, 0), new Vector3(0.36f, -0.28f, 0), 0.03f, 6, true, 0.012f);  // keski uç
            p.Color = Pal.Steel; p.Sphere(new Vector3(0.36f, -0.28f, 0), 0.014f, 6, 4);
            p.SetSlot("Main");
            SaveI(p, "Item_Pickaxe");

            var a = new MeshBuilder(3072) { Jitter = 0.03f };
            a.Color = GenUtil.Vary(a, Pal.Wood, 0.04f);
            a.Rod(new Vector3(-0.42f, -0.01f, 0), new Vector3(0.05f, 0.015f, 0), 0.022f, 7, true, 0.02f);
            a.Rod(new Vector3(0.05f, 0.015f, 0), new Vector3(0.42f, 0f, 0), 0.02f, 7, true, 0.022f);
            a.Color = Pal.ClothRed; a.Rod(new Vector3(-0.42f, -0.01f, 0), new Vector3(-0.36f, -0.008f, 0), 0.027f, 7);
            a.SetSlot("Metal"); a.Color = Pal.Iron;
            a.Push(); a.Translate(0, 0, 0);
            a.Extrude(new List<Vector2> { new Vector2(0.32f, -0.06f), new Vector2(0.43f, -0.06f), new Vector2(0.44f, 0.03f), new Vector2(0.48f, 0.17f), new Vector2(0.38f, 0.17f), new Vector2(0.33f, 0.05f) }, 0.035f);
            a.Pop();
            a.Color = Pal.Steel; a.Push(); a.Rotate(0, 0, 0); a.Box(new Vector3(0.43f, 0.168f, 0), new Vector3(0.1f, 0.012f, 0.02f)); a.Pop();
            a.Color = Pal.MetalDark; a.Box(new Vector3(0.375f, -0.075f, 0), new Vector3(0.1f, 0.03f, 0.04f));
            a.SetSlot("Main");
            SaveI(a, "Item_Axe");
        }

        // ================================================================== 6) KAYA DÜŞMESİ
        static float BoulderDisp(Vector3 d, int seed) => 1f + (Mathf.PerlinNoise(d.x * 1.7f + seed * 3.1f, d.z * 1.7f + d.y * 1.3f) - 0.5f) * 0.42f + (Mathf.PerlinNoise(d.y * 3.3f + seed, d.x * 3.1f) - 0.5f) * 0.18f;
        static Vector3 BoulderCenter(float r) => new Vector3(0, r * 0.55f, 0);
        static Vector3 BoulderRadius(float r) => new Vector3(r, r * 0.74f, r * 0.92f);
        static Color RockColor(MeshBuilder b, Vector3 fc, Vector3 n, float r)
        {
            Color c = Color.Lerp(Pal.RockBlue, Pal.RockBlueDark, Mathf.PerlinNoise(fc.x * 1.3f, fc.z * 1.3f + fc.y));
            if (n.y > 0.55f) c = Color.Lerp(c, Pal.Moss, (n.y - 0.55f) * 1.1f);
            if (n.y < -0.2f || fc.y < r * 0.12f) c = Pal.Mul(c, 0.75f);
            if (Mathf.PerlinNoise(fc.x * 2.1f + 7f, fc.y * 2.1f) > 0.66f && n.y < 0.5f) c = Color.Lerp(c, Pal.StoneLight, 0.55f); // taze kırık yüz
            return GenUtil.Vary(b, c, 0.05f);
        }

        static void Rockfall()
        {
            for (int i = 0; i < StationAnchors.RockfallDefs.Length; i++)
            {
                float r = StationAnchors.RockfallDefs[i].radius; int seed = 11 + i * 7;
                var b = new MeshBuilder(3080 + i) { Jitter = 0.06f };
                Vector3 c = BoulderCenter(r), rad = BoulderRadius(r);
                b.Icosphere(c, rad, 1, d => BoulderDisp(d, seed), (fc, n) => RockColor(b, fc, n, r));
                // yan topuzlar (tek parça siluet kırılsın)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 dir = GenUtil.Polar(i * 70f + k * 150f + 30f, 1f, 0f);
                    float s = r * b.Rand(0.38f, 0.5f);
                    b.Icosphere(c + dir * r * 0.72f + Vector3.down * r * 0.25f, new Vector3(s, s * 0.7f, s * 0.85f), 0, d => BoulderDisp(d, seed + k + 1), (fc, n) => RockColor(b, fc, n, r));
                }
                // dibinde ufalanmış taşlar + toprak
                for (int k = 0; k < 7; k++) { Vector3 q = GenUtil.Polar(b.Rand(0, 360), r * b.Rand(0.9f, 1.25f), 0.05f); b.Color = GenUtil.Vary(b, Pal.Mix(Pal.RockBlue, Pal.Dirt, 0.3f), 0.08f); b.Icosphere(q, Vector3.one * b.Rand(0.08f, 0.2f), 0); }
                SaveP(b, "Boulder_" + (i + 1));

                // moloz (kırıldıktan sonra; çarpışmasız, alçak)
                var m = new MeshBuilder(3090 + i) { Jitter = 0.06f };
                m.Color = Pal.Mix(Pal.Dirt, Pal.Gravel, 0.4f); m.Icosphere(new Vector3(0, -0.02f, 0), new Vector3(r * 1.05f, 0.08f, r * 0.95f), 1, d => 1f + (Mathf.PerlinNoise(d.x * 4f + i, d.z * 4f) - 0.5f) * 0.4f);
                for (int k = 0; k < 11; k++)
                {
                    Vector3 q = GenUtil.Polar(m.Rand(0, 360), r * Mathf.Sqrt(m.Rand(0.02f, 0.85f)), 0f);
                    float s = m.Rand(0.16f, 0.42f);
                    q.y = s * 0.3f;
                    m.Icosphere(q, new Vector3(s, s * m.Rand(0.5f, 0.8f), s * m.Rand(0.7f, 1f)), 0, d => 1f + (Mathf.PerlinNoise(d.x * 3f + k, d.y * 3f) - 0.5f) * 0.5f, (fc, n) => RockColor(m, fc * 3f, n, 1f));
                }
                for (int k = 0; k < 14; k++) { m.Color = GenUtil.Vary(m, Pal.RockBlue, 0.1f); m.Icosphere(GenUtil.Polar(m.Rand(0, 360), r * m.Rand(0.1f, 1.1f), 0.03f), Vector3.one * m.Rand(0.04f, 0.09f), 0); }
                if (i == StationAnchors.RockfallValuableIndex)
                {
                    m.SetSlot("Lamp");
                    for (int k = 0; k < 4; k++) { m.Color = Pal.Mix(Pal.Gold, Pal.White, 0.3f); m.Push(); m.Translate(m.Rand(-0.35f, 0.35f), 0.06f, m.Rand(-0.35f, 0.35f)); m.Rotate(m.Rand(-40, 40), m.Rand(0, 360), m.Rand(-40, 40)); m.Icosphere(Vector3.zero, new Vector3(0.025f, 0.07f, 0.025f), 0); m.Pop(); }
                    m.SetSlot("Main");
                }
                SaveP(m, "Boulder_Rubble_" + (i + 1));
            }
            // değerli kaya parıltısı (yerel +Z yüzünde çatlak + altın kristaller; kaya ile aynı yerel uzay)
            {
                int i = StationAnchors.RockfallValuableIndex; float r = StationAnchors.RockfallDefs[i].radius; int seed = 11 + i * 7;
                var s = new MeshBuilder(3099) { Jitter = 0.03f };
                Vector3 c = BoulderCenter(r), rad = BoulderRadius(r);
                Vector3 Surf(Vector3 dir) { dir.Normalize(); return c + Vector3.Scale(dir * BoulderDisp(dir, seed), rad); }
                // çatlak: yüzeyde zikzak koyu şerit
                Vector3 prev = Surf(new Vector3(-0.25f, 0.35f, 1f));
                for (int k = 1; k <= 6; k++)
                {
                    Vector3 cur = Surf(new Vector3(-0.25f + k * 0.09f, 0.35f - k * 0.12f + (k % 2) * 0.06f, 1f));
                    s.Color = Pal.Mix(Pal.Black, Pal.RockBlueDark, 0.3f); s.Rod(prev, cur, 0.035f, 4); prev = cur;
                }
                s.SetSlot("Lamp");
                for (int k = 0; k < 5; k++)
                {
                    Vector3 d = new Vector3(-0.12f + k * 0.07f, 0.12f - (k % 2) * 0.08f, 1f);
                    Vector3 p = Surf(d); Vector3 n = (p - c).normalized;
                    s.Color = k % 2 == 0 ? Pal.Mix(Pal.Gold, Pal.White, 0.35f) : Pal.Mix(Pal.CrystalPurple, Pal.White, 0.3f);
                    s.Push(); s.Translate(p - n * 0.04f); s.Rotate(Quaternion.FromToRotation(Vector3.up, (n + GenUtil.Polar(k * 77f, 0.4f, 0f)).normalized));
                    s.Cone(Vector3.zero, 0.05f, 0.2f + 0.04f * (k % 3), 5); s.Pop();
                }
                s.SetSlot("Main");
                SaveP(s, "Boulder_Sparkle");
            }
        }

        // ================================================================== taşınır kurulum parçaları (pivot merkez)
        static void PartItems()
        {
            // otomatik düdük: saat mekanizması (1 kişi) + körük (1 kişi)
            var k = new MeshBuilder(3101) { Jitter = 0.04f };
            k.Color = Pal.Mix(Pal.ClothGreen, Pal.WoodDark, 0.35f); k.BevelBox(Vector3.zero, new Vector3(0.42f, 0.5f, 0.32f), 0.025f);
            k.Color = Pal.Cream; k.Push(); k.Translate(0, 0.06f, -0.165f); k.Rotate(-90f, 0, 0); k.Cylinder(Vector3.zero, 0.12f, 0.12f, 0.01f, 14); k.Pop();
            k.SetSlot("Metal"); k.Color = Pal.Brass; k.Push(); k.Translate(0, 0.06f, -0.16f); k.Rotate(-90f, 0, 0); k.Tube(Vector3.zero, 0.135f, 0.135f, 0.115f, 0.115f, 0.025f, 14); k.Pop();
            k.Color = Pal.Black; k.Box(new Vector3(0.02f, 0.1f, -0.178f), new Vector3(0.01f, 0.09f, 0.004f));
            k.Color = Pal.Brass; k.Rod(new Vector3(0.21f, 0.05f, 0), new Vector3(0.28f, 0.05f, 0), 0.015f, 6); k.Box(new Vector3(0.29f, 0.05f, 0), new Vector3(0.02f, 0.12f, 0.04f));
            k.Color = Pal.Iron; k.Torus(new Vector3(0, 0.27f, 0), 0.06f, 0.012f, 10, 3, 180f);
            k.SetSlot("Main"); k.PivotCenter(); SaveI(k, "Item_HornClockwork");
            var bl = new MeshBuilder(3102) { Jitter = 0.04f };
            BellowsShape(bl, 0.55f, 0.42f, 0.22f, 3, 0.04f);
            bl.Color = Pal.WoodDark; bl.BevelBox(new Vector3(0, 0.0f, 0), new Vector3(0.55f, 0.04f, 0.42f), 0.01f);
            bl.SetSlot("Metal"); bl.Color = Pal.Brass; bl.Rod(new Vector3(0, 0.08f, 0.21f), new Vector3(0, 0.08f, 0.34f), 0.03f, 8); bl.SetSlot("Main");
            bl.PivotCenter(); SaveI(bl, "Item_HornBellows");

            // martı düdüğü: tünek kutusu + korna
            var gh = new MeshBuilder(3103) { Jitter = 0.04f };
            gh.Color = Pal.LhWhite; gh.BevelBox(new Vector3(0, 0.2f, 0), new Vector3(0.6f, 0.4f, 0.48f), 0.02f);
            gh.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.4f); gh.Box(new Vector3(0, 0.2f, 0.242f), new Vector3(0.3f, 0.26f, 0.01f));
            foreach (int s in new[] { -1, 1 }) { gh.Push(); gh.Translate(s * 0.17f, 0.48f, 0); gh.Rotate(0, 0, -s * 32f); gh.Color = Pal.LhRed; gh.BevelBox(Vector3.zero, new Vector3(0.42f, 0.04f, 0.56f), 0.01f); gh.Pop(); }
            gh.Color = Pal.WoodGrey; gh.BevelBox(new Vector3(0, -0.12f, 0), new Vector3(0.12f, 0.25f, 0.12f), 0.02f);
            gh.PivotCenter(); SaveI(gh, "Item_GullHut");
            var gk = new MeshBuilder(3104) { Jitter = 0.03f };
            gk.SetSlot("Metal"); gk.Color = Pal.Brass; gk.Rod(new Vector3(-0.12f, 0, 0), new Vector3(0.0f, 0, 0), 0.025f, 6);
            gk.Push(); gk.Rotate(0, 0, -90f); HornBell(gk, 0.42f, Pal.Brass); gk.Pop();
            gk.SetSlot("Main"); gk.Color = Pal.ClothRed; gk.Sphere(new Vector3(-0.17f, 0, 0), 0.07f, 10, 6, new Vector3(1.15f, 1f, 1f));
            gk.PivotCenter(); SaveI(gk, "Item_GullHorn");

            // yağlayıcı: hazne + boru
            var ot = new MeshBuilder(3105) { Jitter = 0.03f };
            ot.SetSlot("Metal"); ot.Color = Pal.Brass; ot.Cylinder(Vector3.zero, 0.12f, 0.12f, 0.2f, 12); ot.Cylinder(new Vector3(0, 0.2f, 0), 0.12f, 0.05f, 0.07f, 12);
            ot.Color = Pal.Mix(Pal.Brass, Pal.MetalDark, 0.35f); ot.Torus(new Vector3(0, 0.29f, 0), 0.06f, 0.01f, 10, 3, 180f);
            ot.SetSlot("Main"); ot.PivotCenter(); SaveI(ot, "Item_OilerTank");
            var op = new MeshBuilder(3106) { Jitter = 0.03f };
            op.SetSlot("Metal"); op.Color = Pal.Copper;
            for (int i = 0; i < 3; i++) op.Torus(new Vector3(-0.08f + i * 0.04f, 0, 0), 0.1f, 0.012f, 12, 3);
            op.Push(); op.Rotate(0, 0, 90f); op.Rod(new Vector3(0, 0.0f, 0.1f), new Vector3(0, 0.26f, 0.1f), 0.012f, 6, true, 0.006f); op.Pop();
            op.SetSlot("Main"); op.PivotCenter(); SaveI(op, "Item_OilerPipe");

            // vinç: direk (2 kişi), bom (2 kişi), tambur (1 kişi)
            var cm = new MeshBuilder(3107) { Jitter = 0.05f };
            Lattice(cm, new Vector3(-1.2f, 0, 0), new Vector3(1.2f, 0, 0), 0.5f, Vector3.up, 3, 0.09f, Pal.Wood, Pal.WoodDark);
            RopeWrap(cm, new Vector3(-0.9f, 0, 0), Vector3.right, 0.33f); RopeWrap(cm, new Vector3(0.9f, 0, 0), Vector3.right, 0.33f);
            cm.PivotCenter(); SaveI(cm, "Item_CraneMast");
            var cbm = new MeshBuilder(3108) { Jitter = 0.05f };
            Lattice(cbm, new Vector3(-1.3f, 0, 0), new Vector3(1.2f, 0, 0), 0.38f, Vector3.up, 4, 0.08f, Pal.WoodLight, Pal.Wood);
            cbm.SetSlot("Metal"); cbm.Color = Pal.Iron; cbm.Push(); cbm.Translate(1.35f, 0, 0); cbm.Rotate(90f, 0, 0); cbm.Cylinder(new Vector3(0, -0.04f, 0), 0.16f, 0.16f, 0.08f, 12); cbm.Pop();
            cbm.Color = Pal.MetalDark; foreach (int s in new[] { -1, 1 }) cbm.Box(new Vector3(1.3f, 0, s * 0.06f), new Vector3(0.36f, 0.3f, 0.02f));
            cbm.SetSlot("Main"); cbm.Color = Pal.ClothRed; cbm.Box(new Vector3(1.0f, 0.22f, 0), new Vector3(0.2f, 0.22f, 0.02f));
            cbm.PivotCenter(); SaveI(cbm, "Item_CraneBoom");
            var cw = new MeshBuilder(3109) { Jitter = 0.04f };
            cw.Push(); cw.Rotate(0, 0, 90f); cw.Color = Pal.WoodDark; cw.Cylinder(new Vector3(0, -0.3f, 0), 0.17f, 0.17f, 0.6f, 12);
            cw.SetSlot("Metal"); cw.Color = Pal.Iron; foreach (float y in new[] { -0.32f, 0.28f }) cw.Cylinder(new Vector3(0, y, 0), 0.24f, 0.24f, 0.04f, 12);
            cw.Cylinder(new Vector3(0, -0.5f, 0), 0.03f, 0.03f, 1.0f, 8); cw.SetSlot("Main");
            for (int i = 0; i < 5; i++) { cw.Color = Pal.Rope; cw.Torus(new Vector3(0, -0.2f + i * 0.1f, 0), 0.18f, 0.02f, 10, 3); }
            cw.Pop();
            foreach (int s in new[] { -1, 1 }) { cw.SetSlot("Metal"); cw.Color = Pal.MetalDark; cw.Plank(new Vector3(s * 0.48f, 0, 0), new Vector3(s * 0.48f, -0.3f, 0), 0.05f, 0.03f, Vector3.right); cw.SetSlot("Main"); cw.Color = Pal.ClothRed; cw.Rod(new Vector3(s * 0.48f, -0.3f, 0), new Vector3(s * 0.64f, -0.3f, 0), 0.03f, 8); }
            cw.PivotCenter(); SaveI(cw, "Item_CraneWinch");

            // zipline: kablo makarası (1 kişi), direk demeti (2 kişi), sapan lastiği (1 kişi)
            var zc = new MeshBuilder(3110) { Jitter = 0.04f };
            zc.Push(); zc.Rotate(0, 0, 90f);
            zc.Color = Pal.WoodDark; foreach (float y in new[] { -0.22f, 0.18f }) zc.Cylinder(new Vector3(0, y, 0), 0.32f, 0.32f, 0.04f, 12);
            zc.Color = Pal.Wood; zc.Cylinder(new Vector3(0, -0.18f, 0), 0.12f, 0.12f, 0.36f, 10);
            zc.SetSlot("Metal"); zc.Color = Pal.Steel; for (int i = 0; i < 6; i++) zc.Torus(new Vector3(0, -0.15f + i * 0.06f, 0), 0.2f, 0.035f, 12, 4);
            zc.SetSlot("Main"); zc.Pop();
            zc.PivotCenter(); SaveI(zc, "Item_ZipCable");
            var zp = new MeshBuilder(3111) { Jitter = 0.05f };
            for (int i = 0; i < 3; i++) { Vector3 o = new Vector3(0, i == 2 ? 0.14f : 0f, i == 2 ? 0f : (i == 0 ? -0.09f : 0.09f)); zp.Color = GenUtil.Vary(zp, Pal.Wood, 0.06f); zp.BevelBox(o, new Vector3(2.4f, 0.15f, 0.15f), 0.02f); }
            foreach (float x in new[] { -0.8f, 0.8f }) RopeWrap(zp, new Vector3(x, 0.05f, 0), Vector3.right, 0.2f);
            zp.PivotCenter(); SaveI(zp, "Item_ZipPosts");
            var sb = new MeshBuilder(3112) { Jitter = 0.04f };
            sb.Color = Rubber; for (int i = 0; i < 3; i++) sb.Torus(new Vector3(0, i * 0.07f, 0), 0.3f - i * 0.03f, 0.045f, 14, 4);
            sb.Color = Leather; sb.BevelBox(new Vector3(0, 0.22f, 0), new Vector3(0.5f, 0.05f, 0.3f), 0.015f);
            sb.PivotCenter(); SaveI(sb, "Item_SlingBand");
        }

        static void RopeWrap(MeshBuilder b, Vector3 c, Vector3 axis, float r) => StationGen.RopeWrap(b, c, axis, r, 3);

        // ================================================================== PREFAB'LAR
        static GameObject Ch(Transform p, string n, Vector3 pos) => StationGen.Child(p, n, pos, Quaternion.identity);
        static GameObject Ch(Transform p, string n, Vector3 pos, Quaternion rot) => StationGen.Child(p, n, pos, rot);
        static GameObject Mc(string model, string n, Transform p, Vector3 pos, bool shadows = true) => StationGen.MeshChild(model, n, p, pos, shadows);
        static BoxCollider Bx(GameObject g, Vector3 c, Vector3 s) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
        static void Sign(Transform parent, string key) { if (s_Signs.TryGetValue(key, out var a)) Ch(parent, "SignText", a.pos, a.rot); }

        /// <summary>Kulübe prefab'ına bodrum (oda + collider), menteşeli kapak (kapalı, BoxCollider), tavan lambası (kapalı) ve çapaları ekler.</summary>
        public static void AddCellarToCabin(Transform cabin)
        {
            var cel = Mc("Cellar_Room", "Cellar", cabin, Vector3.zero);
            cel.AddComponent<MeshCollider>().sharedMesh = Models.Get("Cellar_Room").collider;
            Ch(cel.transform, "LadderBottom", LadderBottom);
            Ch(cel.transform, "LadderTop", LadderTop);
            Ch(cel.transform, "ToolSlot_Pickaxe", ToolSlotPickaxe, ToolSlotRot);
            Ch(cel.transform, "ToolSlot_Axe", ToolSlotAxe, ToolSlotRot);
            for (int i = 0; i < PartSpots.Length; i++) Ch(cel.transform, "PartSpot_" + i, PartSpots[i]);
            var hatch = Ch(cabin, "CellarHatch", StationAnchors.CellarHingeLocal);
            var lid = Mc("Cellar_Lid", "Lid", hatch.transform, Vector3.zero);
            Vector2 hMin = StationAnchors.CellarHatchMin, hMax = StationAnchors.CellarHatchMax;
            Bx(lid, new Vector3(0, -0.02f, -(hMax.y - hMin.y) * 0.5f), new Vector3(hMax.x - hMin.x, 0.06f, hMax.y - hMin.y));
            Ch(lid.transform, "Handle", new Vector3(0, 0.03f, -(hMax.y - hMin.y) + 0.12f));
            var lamp = Mc("Cellar_Lamp", "CellarLamp", cabin, CellarLampPos, false);
            var glow = Mc("Cellar_LampGlow", "LampGlow", lamp.transform, Vector3.zero, false); glow.SetActive(false);
            var l = ArtPrefabs.AddLight(lamp.transform, "LampLight", new Vector3(0, -0.1f, 0), LightType.Point, new Color(1f, 0.72f, 0.42f), 3.2f, 7.5f, false);
            l.enabled = false;
        }

        public static void BuildPrefabs()
        {
            string props = ArtIO.EnvPrefabRoot + "/Props", vis = ArtIO.EnvPrefabRoot + "/Visual";

            // ---- el sis düdüğü
            {
                var root = new GameObject("FogHornCrank");
                var body = Mc("FogHornCrank_Body", "Body", root.transform, Vector3.zero);
                Bx(body, new Vector3(0, 0.45f, 0), new Vector3(1.5f, 1.3f, 1.2f));
                Bx(body, new Vector3(0, 1.15f, 1.3f), new Vector3(1.0f, 0.95f, 0.9f));
                Mc("FogHornCrank_Bellows", "Bellows", root.transform, HornBellowsPivot);
                var crank = Mc("FogHornCrank_Crank", "Crank", root.transform, HornCrankPivot);
                Ch(crank.transform, "CrankGrip", new Vector3(0.15f, -0.32f, 0));
                Ch(root.transform, "HornMouth", HornMouth, Quaternion.Euler(HornTilt - 90f, 0, 0));
                Ch(root.transform, "PlayerSpot", new Vector3(0.95f, 0f, -0.5f), Quaternion.Euler(0, -90f, 0));
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- otomatik düdük kurulumu (el düdüğüyle aynı kök)
            {
                var root = new GameObject("AutoHornInstall");
                var empty = Mc("AutoHornMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "AutoHornMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var clock = Mc("AutoHorn_Clockwork", "Clockwork", inst.transform, Vector3.zero);
                Bx(clock, ClockCenter + new Vector3(0, 0.6f, 0), new Vector3(0.62f, 1.4f, 0.56f));
                Mc("AutoHorn_ClockHand", "ClockHand", clock.transform, ClockDial + new Vector3(0, 0, -0.02f), false);
                Mc("AutoHorn_ClockGear", "ClockGear", clock.transform, ClockGearPos, false);
                Mc("AutoHorn_Bellows", "Bellows", inst.transform, AutoBellowsPivot);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- martı düdüğü kurulumu
            {
                var root = new GameObject("GullHornInstall");
                var empty = Mc("GullHornMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "GullHornMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var hut = Mc("GullHorn_Hut", "Hut", inst.transform, Vector3.zero);
                Bx(hut, new Vector3(0, 0.6f, 0), new Vector3(0.2f, 1.3f, 0.2f));
                Bx(hut, new Vector3(0, 1.62f, 0.02f), new Vector3(0.74f, 0.7f, 0.6f));
                Ch(hut.transform, "GullPerch", GullPerch);
                Ch(hut.transform, "GullEntry", new Vector3(0, 1.33f, 0.05f));
                Ch(hut.transform, "FeedPoint", GullFeedPoint);
                var horn = Mc("GullHorn_Horn", "Horn", inst.transform, Vector3.zero);
                Mc("GullHorn_Bulb", "Bulb", horn.transform, GullBulbBase);
                Ch(horn.transform, "PeckTarget", GullBulbBase + new Vector3(0, 0.13f, 0));
                Ch(horn.transform, "HornMouth", new Vector3(0.27f, 1.47f, 0.34f) + Quaternion.Euler(85f, 0, 0) * Vector3.up * 0.31f, Quaternion.Euler(-5f, 0, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- yağlayıcı kurulumu (GearCrankRig ile aynı kök/yaw)
            {
                var root = new GameObject("OilerInstall");
                var empty = Mc("OilerMark", "Empty", root.transform, Vector3.zero, false);
                Sign(empty.transform, "OilerMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var tank = Mc("Oiler_Tank", "Tank", inst.transform, Vector3.zero);
                Mc("Oiler_Level", "OilLevel", tank.transform, OilLevelBottom, false);
                var pipe = Mc("Oiler_Pipe", "Pipe", inst.transform, Vector3.zero);
                Ch(pipe.transform, "DripPoint", OilDripPoint);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- kule vinci kurulumu
            {
                Vector3 rp = StationAnchors.CranePos; float yaw = StationAnchors.CraneYaw;
                var root = new GameObject("CraneInstall");
                var empty = Mc("CraneMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "CraneMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var mast = Mc("Crane_Mast", "Mast", inst.transform, Vector3.zero);
                float H = StationAnchors.CraneMastHeight;
                Bx(mast, new Vector3(0, H * 0.5f, 0), new Vector3(1.05f, H, 1.05f));
                foreach (int s in new[] { -1, 1 }) Bx(mast, new Vector3(s * 1.05f, 0.25f, -0.55f), new Vector3(0.62f, 0.6f, 0.62f));
                Bx(mast, new Vector3(0, CraneWinchPivot.y * 0.5f, CraneWinchPivot.z), new Vector3(1.15f, CraneWinchPivot.y + 0.1f, 0.9f));
                // [0.15.2] döndürme çarkı direği + çark (direkle gelir; tetikler kurulum tamamken açılır)
                Vector3 swl = StationAnchors.CraneSlewWheelLocal;
                Bx(mast, new Vector3(swl.x, swl.y * 0.5f, swl.z + 0.12f), new Vector3(0.18f, swl.y + 0.2f, 0.18f));
                Mc("Crane_SlewWheel", "SlewWheel", mast.transform, swl);
                var boom = Mc("Crane_Boom", "Boom", inst.transform, CraneBoomPivot);
                Mc("Crane_Pulley", "Pulley", boom.transform, CranePulleyLocal);
                var rope = Mc("Crane_Rope", "Rope", inst.transform, StationAnchors.CraneRopeTopLocal, false);
                rope.transform.localScale = new Vector3(1f, CraneRopeDefault, 1f);
                var hook = Mc("Crane_Hook", "Hook", inst.transform, StationAnchors.CraneRopeTopLocal + Vector3.down * CraneRopeDefault);
                float B = StationAnchors.CraneHookToBasket;
                var basket = Ch(hook.transform, "Basket", new Vector3(0, -B, 0));
                Bx(basket, new Vector3(0, 0.04f, 0), new Vector3(1.3f, 0.08f, 1.3f));
                foreach (int s in new[] { -1, 1 }) { Bx(basket, new Vector3(0, 0.2f, s * 0.65f), new Vector3(1.3f, 0.3f, 0.06f)); Bx(basket, new Vector3(s * 0.65f, 0.2f, 0), new Vector3(0.06f, 0.3f, 1.3f)); }
                Ch(hook.transform, "LoadPoint", new Vector3(0, -B + 0.15f, 0));
                var winch = Mc("Crane_Winch", "Winch", inst.transform, CraneWinchPivot);
                Ch(winch.transform, "GripA", new Vector3(0.76f, -0.38f, 0));
                Ch(winch.transform, "GripB", new Vector3(-0.76f, 0.38f, 0));
                Vector3 bl = ToLocal(rp, yaw, StationAnchors.CraneBottomPos);
                var bottom = Mc("Crane_Bottom", "BottomPlatform", inst.transform, bl);
                float D = StationAnchors.CraneBottomDeckH;
                Bx(bottom, new Vector3(0, D * 0.5f, 0), new Vector3(2.45f, D, 2.45f));
                Bx(bottom, new Vector3(1.35f, 0.8f, -1.35f), new Vector3(0.15f, 1.6f, 0.15f));
                Ch(bottom.transform, "LoadPoint", new Vector3(0, D + 0.05f, 0));
                Ch(bottom.transform, "SignalBell", new Vector3(1.07f, 1.2f, -1.35f));
                Ch(inst.transform, "TopLoadPoint", new Vector3(0, 0.1f, 1.0f));
                // [0.15.2] kara boşaltma iskelesi (bom kara açısındayken sepet buraya iner)
                var landDeck = Mc("Crane_LandDeck", "LandDeck", inst.transform, ToLocal(rp, yaw, StationAnchors.CraneLandPos));
                float LD = StationAnchors.CraneLandDeckH;
                Bx(landDeck, new Vector3(0, LD * 0.5f - 0.1f, 0), new Vector3(2.45f, LD + 0.2f, 2.45f));
                Ch(landDeck.transform, "LoadPoint", new Vector3(0, LD + 0.05f, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- zipline + insan sapanı kurulumu
            {
                Vector3 rp = StationAnchors.ZipTopPos; float yaw = StationAnchors.ZipYaw;
                var root = new GameObject("ZiplineInstall");
                var empty = Mc("ZipMark", "Empty", root.transform, Vector3.zero);
                Sign(empty.transform, "ZipMark");
                var inst = Ch(root.transform, "Installed", Vector3.zero);
                var top = Mc("Zip_Top", "TopTower", inst.transform, Vector3.zero);
                float deck = StationAnchors.ZipTopDeckH;
                Bx(top, new Vector3(0, deck - 0.06f, -0.05f), new Vector3(1.8f, 0.12f, 1.85f));
                foreach (int s in new[] { -1, 1 }) Bx(top, new Vector3(s * 0.8f, deck + 0.55f, -0.05f), new Vector3(0.1f, 1.0f, 1.7f));
                for (int i = 0; i < 5; i++) { float y = deck * (i + 1) / 6f, z = -1.0f - (4 - i) * 0.32f; Bx(top, new Vector3(0, y * 0.5f - 0.1f, z), new Vector3(0.9f, y + 0.2f, 0.32f)); }
                Mc("Zip_Cable", "Cable", inst.transform, Vector3.zero, false);
                Vector3 bl = ToLocal(rp, yaw, StationAnchors.ZipBottomPos);
                var bot = Mc("Zip_Bottom", "BottomStation", inst.transform, bl);
                foreach (int s in new[] { -1, 1 }) Bx(bot, new Vector3(s * 0.5f, 1.3f, -0.3f), new Vector3(0.2f, 2.6f, 0.2f));
                Bx(bot, new Vector3(0, 0.4f, 0.75f), new Vector3(1.0f, 0.8f, 1.2f));
                Quaternion Tan(float t) { Vector3 d = ToLocal(rp, yaw, StationAnchors.ZipCablePoint(Mathf.Min(1f, t + 0.01f))) - ToLocal(rp, yaw, StationAnchors.ZipCablePoint(Mathf.Max(0f, t - 0.01f))); return Quaternion.LookRotation(d.normalized, Vector3.up); }
                Ch(inst.transform, "CableStart", ToLocal(rp, yaw, StationAnchors.ZipCablePoint(0f)), Tan(0f));
                Ch(inst.transform, "CableEnd", ToLocal(rp, yaw, StationAnchors.ZipCablePoint(1f)), Tan(1f));
                float tDock = 0.025f;
                var trolley = Mc("Zip_Trolley", "Trolley", inst.transform, ToLocal(rp, yaw, StationAnchors.ZipCablePoint(tDock)));
                trolley.transform.localRotation = Tan(tDock);
                TrolleyAnchors(trolley.transform);
                // sapan
                Quaternion sq = Quaternion.Inverse(RootRot(yaw)) * RootRot(StationAnchors.SlingshotYaw);
                var sling = Ch(inst.transform, "Slingshot", ToLocal(rp, yaw, StationAnchors.SlingshotPos), sq);
                var frame = Mc("Sling_Frame", "Frame", sling.transform, Vector3.zero);
                foreach (int s in new[] { -1, 1 }) Bx(frame, new Vector3(s * 0.45f, 1.2f, 0f), new Vector3(0.3f, 2.6f, 0.3f));
                Bx(frame, new Vector3(0, 0.22f, -1.6f), new Vector3(1.0f, 0.45f, 0.55f));
                var pouch = Mc("Sling_Pouch", "Pouch", sling.transform, SlingPouchRest);
                Ch(pouch.transform, "Seat", new Vector3(0, 0.06f, 0));
                foreach (var (nm, tip) in new[] { ("BandL", SlingTipL), ("BandR", SlingTipR) })
                {
                    Vector3 to = SlingPouchRest + new Vector3(Mathf.Sign(tip.x) * 0.32f, 0.06f, 0f) - tip;
                    var band = Mc("Sling_Band", nm, sling.transform, tip, false);
                    band.transform.localRotation = Quaternion.LookRotation(to.normalized, Vector3.up);
                    band.transform.localScale = new Vector3(1f, 1f, to.magnitude);
                }
                Ch(sling.transform, "LaunchDir", new Vector3(0, 2.4f, 0.2f), Quaternion.Euler(-40f, 0, 0));
                var hay = Mc("Zip_LandingHay", "SlingLanding", inst.transform, ToLocal(rp, yaw, StationAnchors.SlingLandingPos));
                Bx(hay, new Vector3(0, 0.25f, 0), new Vector3(2.0f, 0.5f, 1.9f));
                Ch(hay.transform, "LandingPoint", new Vector3(0, 0.9f, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- tek başına makara (kod kablo boyunca taşır / yedek)
            {
                var go = ArtPrefabs.MeshObject("ZipTrolley", Models.Get("Zip_Trolley"));
                TrolleyAnchors(go.transform);
                ArtPrefabs.SaveEnv(go, props);
            }
            // ---- kaya düşmesi (3 kaya: Intact + Rubble)
            for (int i = 0; i < StationAnchors.RockfallDefs.Length; i++)
            {
                float r = StationAnchors.RockfallDefs[i].radius;
                var root = new GameObject("Rockfall_" + (i + 1));
                var intact = Mc("Boulder_" + (i + 1), "Intact", root.transform, Vector3.zero);
                var mc = intact.AddComponent<MeshCollider>(); mc.sharedMesh = Models.Get("Boulder_" + (i + 1)).mesh; mc.convex = true;
                var rub = Mc("Boulder_Rubble_" + (i + 1), "Rubble", root.transform, Vector3.zero);
                rub.SetActive(false);
                if (i == StationAnchors.RockfallValuableIndex)
                {
                    Mc("Boulder_Sparkle", "Sparkle", intact.transform, Vector3.zero, false);
                    Ch(root.transform, "ValuableSocket", new Vector3(0, 0.45f, 0.1f));
                }
                Ch(root.transform, "DustPoint", BoulderCenter(r));
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- taşınır görseller (alet + kurulum parçaları)
            void Item(string model, params (string, Vector3)[] anchors)
            {
                var go = ArtPrefabs.MeshObject(model, Models.Get(model));
                go.AddComponent<BoxCollider>();
                foreach (var (n, p) in anchors) Ch(go.transform, n, p);
                ArtPrefabs.All[model] = ArtIO.SavePrefab(go, vis);
            }
            Item("Item_Pickaxe", ("Grip", PickGrip), ("StrikePoint", PickStrike));
            Item("Item_Axe", ("Grip", AxeGrip), ("StrikePoint", AxeStrike));
            Item("Item_HornClockwork", ("Grip", new Vector3(0, 0.27f, 0)));
            Item("Item_HornBellows", ("Grip", Vector3.zero));
            Item("Item_GullHut", ("Grip", Vector3.zero));
            Item("Item_GullHorn", ("Grip", Vector3.zero));
            Item("Item_OilerTank", ("Grip", new Vector3(0, 0.1f, 0)));
            Item("Item_OilerPipe", ("Grip", Vector3.zero));
            Item("Item_CraneMast", ("GripA", new Vector3(-0.9f, 0, 0)), ("GripB", new Vector3(0.9f, 0, 0)));
            Item("Item_CraneBoom", ("GripA", new Vector3(-1.0f, 0, 0)), ("GripB", new Vector3(0.9f, 0, 0)));
            Item("Item_CraneWinch", ("Grip", Vector3.zero));
            Item("Item_ZipCable", ("Grip", Vector3.zero));
            Item("Item_ZipPosts", ("GripA", new Vector3(-0.9f, 0, 0)), ("GripB", new Vector3(0.9f, 0, 0)));
            Item("Item_SlingBand", ("Grip", Vector3.zero));
        }

        static void TrolleyAnchors(Transform t)
        {
            float hd = StationAnchors.ZipHandleDrop;
            Ch(t, "Grip", new Vector3(0, -hd, 0));
            Ch(t, "GripL", new Vector3(-0.18f, -hd, 0));
            Ch(t, "GripR", new Vector3(0.18f, -hd, 0));
            Ch(t, "CargoHook", new Vector3(0, -hd - 0.12f, 0));
        }
    }
}
