// [M2 sanat] Kamp ateşi + oturaklar, dal/odun, yakıt boru hattı (taşınabilir kısa/uzun boru, 5 kazık noktası: boş = tebeşir+kazık+ip+tabela,
// kurulu = hat parçası + akış camı), büyük depo, kit sandığı, varil mancınığı (çerçeve / kol / nişan çarkı), yakalama ağı, mancınık parçaları.
// Sadece görsel + collider + adlandırılmış çocuklar/pivotlar; ağ/oynanış kodu bu prefab'ların üstüne kurulur.
// Konumlar: Fener.Visual.StationAnchors. Prefab şeması: docs/progress/README.md "M2 sanat" bölümü.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public static class StationGen
    {
        public static readonly Color PipeCol = Pal.Mix(Pal.FuelRed, Pal.Rust, 0.4f);
        internal static readonly Color ChalkCol = new Color(0.93f, 0.92f, 0.87f);
        static readonly Color FuelGlow = new Color(0.95f, 0.5f, 0.08f);
        const float PR = StationAnchors.PipeRadius;

        // ---- catapult ölçüleri (yerel: +Z = nişan yönü, kök = zemin ortası)
        public static readonly Vector3 CatAxle = new Vector3(0f, 1.9f, 0f);
        public static readonly Vector3 CatWheelHub = new Vector3(1.3f, 0.95f, -1.1f);
        static readonly Vector3 ArmDir = new Vector3(0f, -0.574f, -0.819f);   // dinlenmede uzun kol yönü (geri-aşağı)
        const float ArmLong = 3.0f, ArmShort = 0.95f;
        public static Vector3 ArmBasket => ArmDir * ArmLong + ArmUp * 0.2f;   // kol yerelinde sepet merkezi
        static Vector3 ArmUp => Vector3.Cross(Vector3.right, ArmDir).normalized;

        /// <summary>Tabela metin çapası (prefab yerelinde): Build sırasında hesaplanır, BuildPrefabs kullanır.</summary>
        static readonly Dictionary<string, (Vector3 pos, Quaternion rot)> s_SignAnchors = new Dictionary<string, (Vector3, Quaternion)>();

        static ModelInfo SaveP(MeshBuilder b, string name) => Models.Save(b, name, "Props");
        static ModelInfo SaveI(MeshBuilder b, string name) => Models.Save(b, name, "Items");
        static ModelInfo SaveW(MeshBuilder b, string name) => Models.Save(b, name, "Environment"); // dünyaya bağlı (zemine oturan), sahte AO yok

        public static void Build()
        {
            s_SignAnchors.Clear();
            Campfire();
            Seats();
            FirewoodItems();
            PipeItems();
            Depot();
            PipeSegments();
            PipeMarks();
            KitCrate();
            CatapultModels();
            CatchNetModels();
            CatapultItems();
            SkewerGen.Build(); // [easter egg] şiş sepeti + şişler
        }

        // ================================================================== ortak yardımcılar
        internal static void Flange(MeshBuilder b, Vector3 c, Vector3 axis, float r, float thick, int bolts, Color col)
        {
            b.Push(); b.TRS(c, Quaternion.FromToRotation(Vector3.up, axis.normalized), Vector3.one);
            b.Color = col; b.Cylinder(new Vector3(0, -thick * 0.5f, 0), r, r, thick, 12);
            b.Color = Pal.MetalDark;
            for (int i = 0; i < bolts; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / bolts;
                var p = new Vector3(Mathf.Cos(a) * r * 0.76f, 0, Mathf.Sin(a) * r * 0.76f);
                b.Cylinder(p - Vector3.up * (thick * 0.5f + 0.014f), r * 0.11f, r * 0.11f, thick + 0.028f, 6);
            }
            b.Pop();
        }

        internal static void Ring(MeshBuilder b, Vector3 c, Vector3 axis, float r, float w, int seg = 10)
        {
            b.Push(); b.TRS(c, Quaternion.FromToRotation(Vector3.up, axis.normalized), Vector3.one);
            b.Torus(Vector3.zero, r, w, seg, 4); b.Pop();
        }

        internal static void RopeWrap(MeshBuilder b, Vector3 c, Vector3 axis, float r, int turns)
        {
            Vector3 a = axis.normalized;
            for (int k = 0; k < turns; k++)
            {
                b.Color = GenUtil.Vary(b, k % 2 == 0 ? Pal.Rope : Pal.Mul(Pal.Rope, 0.85f), 0.03f);
                Ring(b, c + a * ((k - (turns - 1) * 0.5f) * 0.032f), a, r, 0.017f, 8);
            }
        }

        internal static void SaggyRope(MeshBuilder b, Vector3 a, Vector3 c, float sag, float r = 0.012f)
        {
            Vector3 m = (a + c) * 0.5f + Vector3.down * sag;
            b.Color = GenUtil.Vary(b, Pal.Rope, 0.04f);
            b.Rod(a, m, r, 4); b.Rod(m, c, r, 4);
        }

        // ---- zemine oturan (dünyaya bağlı) yardımcılar: root = prefab kökünün dünya konumu, yaw = kök dönüşü, l = yerel XZ
        internal static float GroundLocal(Vector3 root, float yaw, Vector2 l)
        {
            Vector3 w = root + Quaternion.Euler(0, yaw, 0) * new Vector3(l.x, 0, l.y);
            return IslandShape.MeshHeight(w.x, w.z) - root.y;
        }

        internal static Vector3 OnGround(Vector3 root, float yaw, Vector2 l, float lift = 0f) => new Vector3(l.x, GroundLocal(root, yaw, l) + lift, l.y);

        /// <summary>El çizimi tebeşir çizgisi (zemine yapışık, hafif titrek).</summary>
        internal static void ChalkLine(MeshBuilder b, Vector3 root, float yaw, Vector2 a, Vector2 c, float w = 0.04f)
        {
            float len = Vector2.Distance(a, c); if (len < 0.01f) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.3f));
            Vector2 d = (c - a) / len; Vector2 s = new Vector2(-d.y, d.x) * (w * 0.5f);
            Vector2 prevOff = Vector2.zero;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = Vector2.Lerp(a, c, i / (float)n), p1 = Vector2.Lerp(a, c, (i + 1) / (float)n);
                Vector2 off = i == n - 1 ? Vector2.zero : new Vector2(-d.y, d.x) * b.Rand(-0.012f, 0.012f);
                p0 += prevOff; p1 += off; prevOff = off;
                b.Color = ChalkCol * b.Rand(0.9f, 1.02f);
                Vector3 a0 = OnGround(root, yaw, p0 - s, 0.035f), a1 = OnGround(root, yaw, p0 + s, 0.035f);
                Vector3 b0 = OnGround(root, yaw, p1 - s, 0.035f), b1 = OnGround(root, yaw, p1 + s, 0.035f);
                b.QuadOut(a0, b0, b1, a1, Vector3.up);
            }
        }

        internal static void ChalkPoly(MeshBuilder b, Vector3 root, float yaw, IList<Vector2> pts, bool closed)
        {
            for (int i = 1; i < pts.Count; i++) ChalkLine(b, root, yaw, pts[i - 1], pts[i]);
            if (closed) ChalkLine(b, root, yaw, pts[pts.Count - 1], pts[0]);
        }

        internal static void ChalkCircle(MeshBuilder b, Vector3 root, float yaw, Vector2 c, float r, int seg = 14)
        {
            var p = new List<Vector2>();
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg; p.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); }
            ChalkPoly(b, root, yaw, p, true);
        }

        /// <summary>Ahşap kazık (zemine gömülü, üstü kırmızı bez). Dönüş: kazık tepesi (yerel).</summary>
        internal static Vector3 Stake(MeshBuilder b, Vector3 root, float yaw, Vector2 l, float h, float t, bool flag)
        {
            float g = GroundLocal(root, yaw, l);
            Vector3 bot = new Vector3(l.x, g - 0.25f, l.y), top = new Vector3(l.x, g + h, l.y);
            b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.06f);
            b.Push(); b.Translate(top); b.Rotate(b.Rand(-4f, 4f), b.Rand(0f, 90f), b.Rand(-4f, 4f));
            b.BevelBox(new Vector3(0, -(h + 0.25f) * 0.5f, 0), new Vector3(t, h + 0.25f, t), t * 0.15f);
            b.Color = Pal.Mul(Pal.WoodLight, 0.8f);
            b.Box(new Vector3(0, -0.02f, 0), new Vector3(t * 1.08f, 0.03f, t * 1.08f)); // kesik uç
            if (flag)
            {
                b.Color = Pal.ClothRed;
                b.Box(new Vector3(0, -0.09f, 0), new Vector3(t + 0.02f, 0.06f, t + 0.02f));
                b.Push(); b.Translate(t * 0.5f, -0.09f, 0f); b.Rotate(0, 25f, -35f); b.Box(new Vector3(0.09f, 0, 0), new Vector3(0.18f, 0.05f, 0.012f)); b.Pop();
            }
            b.Pop();
            return top;
        }

        /// <summary>Küçük tabela (direk + çerçeveli kâğıt). normal = tabela önü (yatay). icon: tabela yerelinde (x sağ, y yukarı, z dışarı) çizim.
        /// Metin çapası: ileri ekseni tabelaya doğru (Unity metni önden okunur), metin alanı ~0.44 × 0.16 m.</summary>
        internal static (Vector3, Quaternion) SignBoard(MeshBuilder b, Vector3 basePos, Vector3 normal, float boardY, System.Action<MeshBuilder> icon)
        {
            normal.y = 0; normal.Normalize();
            Quaternion q = Quaternion.LookRotation(normal, Vector3.up);
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            Vector3 postBase = basePos - normal * 0.05f;
            b.Push(); b.Translate(postBase); b.Rotate(q);
            b.BevelBox(new Vector3(0, (boardY + 0.1f) * 0.5f - 0.25f, 0), new Vector3(0.08f, boardY + 0.35f, 0.07f), 0.012f);
            b.Pop();
            b.Push(); b.Translate(basePos + Vector3.up * boardY); b.Rotate(q); b.Rotate(0, 0, b.Rand(-3f, 3f));
            b.Color = Pal.WoodDeep; b.BevelBox(Vector3.zero, new Vector3(0.58f, 0.4f, 0.04f), 0.01f);
            b.Color = Pal.Paper; b.Box(new Vector3(0, 0, 0.024f), new Vector3(0.52f, 0.34f, 0.006f));
            b.Color = Pal.LhRed; b.Box(new Vector3(0, 0.15f, 0.028f), new Vector3(0.52f, 0.025f, 0.004f));  // idare şeridi
            b.Color = Pal.Brass; foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.23f, 0.135f, 0.03f), new Vector3(0.025f, 0.025f, 0.01f)); // raptiye
            if (icon != null) { b.Push(); b.Translate(0, 0.075f, 0.03f); icon(b); b.Pop(); }
            b.Pop();
            Vector3 anchor = basePos + Vector3.up * (boardY - 0.065f) + normal * 0.032f;
            return (anchor, Quaternion.LookRotation(-normal, Vector3.up));
        }

        static void PipeIcon(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Box(Vector3.zero, new Vector3(0.26f, 0.035f, 0.004f));
            foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.14f, 0, 0), new Vector3(0.02f, 0.07f, 0.004f));
            b.Color = Pal.FuelRed; b.Box(new Vector3(0.19f, 0f, 0f), new Vector3(0.035f, 0.035f, 0.004f)); // damla
        }

        // ================================================================== KAMP ATEŞİ
        static void Campfire()
        {
            var b = new MeshBuilder(1201) { Jitter = 0.06f };
            // kül yatağı + kömür
            b.Color = Pal.Mix(Pal.StoneDark, Pal.Black, 0.5f);
            b.Cylinder(new Vector3(0, -0.04f, 0), 0.64f, 0.6f, 0.07f, 12);
            b.Color = Pal.Mix(Pal.Stone, Pal.StoneDark, 0.6f);
            for (int i = 0; i < 8; i++)
                b.Icosphere(GenUtil.Polar(i * 45f + b.Rand(-15f, 15f), b.Rand(0.12f, 0.46f), 0.035f), new Vector3(0.13f, 0.035f, 0.1f), 0);
            b.Color = Pal.Black;
            for (int i = 0; i < 9; i++)
            {
                b.Push(); b.Translate(GenUtil.Polar(b.Rand(0, 360), b.Rand(0.05f, 0.4f), 0.04f)); b.Rotate(b.Rand(-15, 15), b.Rand(0, 180), b.Rand(-15, 15));
                b.Box(Vector3.zero, new Vector3(b.Rand(0.05f, 0.1f), 0.04f, b.Rand(0.04f, 0.07f))); b.Pop();
            }
            // taş halka: düzensiz, iki boy
            int stones = 12;
            for (int i = 0; i < stones; i++)
            {
                float a = i * 360f / stones + b.Rand(-7f, 7f), s = b.Rand(0.15f, 0.22f);
                b.Color = GenUtil.Vary(b, i % 3 == 0 ? Pal.RockWarm : (i % 3 == 1 ? Pal.Stone : Pal.Mix(Pal.Stone, Pal.StoneDark, 0.5f)), 0.06f);
                Vector3 c = GenUtil.Polar(a, 0.74f + b.Rand(-0.03f, 0.04f), s * 0.32f);
                b.Icosphere(c, new Vector3(s * 1.15f, s * 0.75f, s * 0.95f), 1, p => 0.18f * (Mathf.PerlinNoise(p.x * 3f + a, p.z * 3f) - 0.5f));
                if (i % 2 == 0) { b.Color = Pal.Mul(b.Color, 0.7f); b.Box(c + GenUtil.Polar(a + 180f, s * 0.45f, s * 0.15f), new Vector3(s * 0.5f, 0.02f, s * 0.4f)); } // iç yüz isli
            }
            // çadır odun yığını: alt yarısı kömürleşmiş
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + 12f + b.Rand(-6f, 6f);
                Vector3 p0 = GenUtil.Polar(a, 0.44f, 0.0f), p1 = GenUtil.Polar(a + 25f, 0.06f, 0.68f + b.Rand(-0.04f, 0.04f));
                Vector3 mid = Vector3.Lerp(p0, p1, 0.45f);
                b.Color = Pal.Mix(Pal.BarkDark, Pal.Black, 0.55f); b.Rod(p0, mid, 0.058f, 6);
                b.Color = GenUtil.Vary(b, Pal.Bark, 0.06f); b.Rod(mid, p1, 0.052f, 6, true, 0.045f);
                b.Color = Pal.Mix(Pal.WoodLight, Pal.Black, 0.25f); b.Sphere(p1, 0.046f, 6, 3);
            }
            // çapraz yatan iki kütük
            b.Color = Pal.Mix(Pal.Bark, Pal.Black, 0.35f);
            b.Rod(new Vector3(-0.42f, 0.06f, -0.2f), new Vector3(0.4f, 0.08f, 0.22f), 0.065f, 6);
            b.Rod(new Vector3(-0.35f, 0.07f, 0.3f), new Vector3(0.3f, 0.12f, -0.32f), 0.06f, 6);
            b.Color = Pal.Mix(Pal.WoodLight, Pal.Black, 0.3f);
            b.Cylinder(new Vector3(0.4f, 0.08f, 0.22f), 0.06f, 0.06f, 0.005f, 6);
            SaveP(b, "Campfire_Base");

            // köz (ayrı: alev sönünce kod bunu bırakabilir)
            var e = new MeshBuilder(1202) { Jitter = 0.12f };
            e.SetSlot("Lamp");
            for (int i = 0; i < 16; i++)
            {
                e.Color = Color.Lerp(new Color(0.55f, 0.12f, 0.02f), new Color(0.9f, 0.38f, 0.06f), e.Rand(0f, 1f));
                e.Icosphere(GenUtil.Polar(e.Rand(0, 360), e.Rand(0f, 0.36f), 0.05f), new Vector3(e.Rand(0.04f, 0.08f), 0.035f, e.Rand(0.04f, 0.07f)), 0);
            }
            SaveP(e, "Campfire_Embers");

            // alev dilleri (Lamp = vertex rengi ışır); hafif kıvrık
            var f = new MeshBuilder(1203) { Jitter = 0.05f };
            f.SetSlot("Lamp");
            void Tongue(Vector3 at, float h, float r, Color c, float twist)
            {
                f.Color = c;
                var prof = new List<Vector2> { new Vector2(0, 0), new Vector2(r, h * 0.12f), new Vector2(r * 0.9f, h * 0.38f), new Vector2(r * 0.45f, h * 0.72f), new Vector2(0, h) };
                f.Push(); f.Translate(at); f.Rotate(f.Rand(-8f, 8f), twist, f.Rand(-8f, 8f)); f.Lathe(prof, 5, twist); f.Pop();
            }
            Color outer = new Color(0.95f, 0.36f, 0.06f), mid2 = new Color(1f, 0.55f, 0.12f), inner = new Color(1f, 0.82f, 0.35f);
            Tongue(new Vector3(0.0f, 0, 0.02f), 0.9f, 0.2f, outer, 0f);
            Tongue(new Vector3(0.12f, 0, -0.06f), 0.62f, 0.14f, outer, 40f);
            Tongue(new Vector3(-0.12f, 0, -0.04f), 0.7f, 0.15f, mid2, 70f);
            Tongue(new Vector3(-0.02f, 0, 0.12f), 0.55f, 0.13f, mid2, 20f);
            Tongue(new Vector3(0.0f, 0.02f, 0.0f), 0.6f, 0.1f, inner, 15f);
            f.Deform(p => p + new Vector3(Mathf.Sin(p.y * 5f) * 0.05f * p.y, 0f, Mathf.Cos(p.y * 4f) * 0.035f * p.y));
            Models.Save(f, "Campfire_Flames", "Props", false, 180f, 0.01f);
        }

        // ================================================================== oturaklar
        static void Seats()
        {
            // kütük bank: yarım kütük oturak + iki kısa kütük ayak; X boyunca 1.7 m, oturak üstü y = 0.45
            var b = new MeshBuilder(1210) { Jitter = 0.06f };
            float L = 1.7f, r = 0.22f, top = 0.45f;
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = GenUtil.Vary(b, Pal.Bark, 0.06f);
                b.Cylinder(new Vector3(s * 0.55f, -0.08f, b.Rand(-0.02f, 0.02f)), 0.19f, 0.17f, 0.36f, 7);
                b.Color = Pal.WoodLight; b.Cylinder(new Vector3(s * 0.55f, 0.275f, 0f), 0.16f, 0.16f, 0.01f, 7);
            }
            var half = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI + i * Mathf.PI / 8f; half.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
            b.Push(); b.Translate(0, top, 0); b.Rotate(0, 90f, 0);
            b.Color = Pal.WoodLight; b.Extrude(half, L, GenUtil.Vary(b, Pal.Bark, 0.05f));
            b.Pop();
            b.Color = GenUtil.Vary(b, Pal.WoodLight, 0.04f); b.Box(new Vector3(0, top + 0.004f, 0), new Vector3(L - 0.02f, 0.01f, r * 1.9f));
            b.Color = Pal.Mul(Pal.WoodLight, 0.82f);
            foreach (int s in new[] { -1, 1 }) { b.Box(new Vector3(s * (L * 0.5f + 0.003f), top - 0.07f, 0), new Vector3(0.006f, 0.02f, r * 1.2f)); } // yıllık halka izi
            b.Color = Pal.BarkDark; b.Push(); b.Translate(0.3f, top - 0.12f, -r * 0.9f); b.Rotate(0, 0, 20f); b.Box(Vector3.zero, new Vector3(0.18f, 0.06f, 0.05f)); b.Pop(); // budak
            SaveP(b, "LogBench");

            // kütük tabure
            var t = new MeshBuilder(1211) { Jitter = 0.06f };
            t.Color = GenUtil.Vary(t, Pal.Bark, 0.05f);
            t.Cylinder(new Vector3(0, -0.06f, 0), 0.26f, 0.23f, 0.5f, 8);
            for (int i = 0; i < 4; i++) { t.Color = Pal.BarkDark; t.Rod(GenUtil.Polar(i * 90f + 20f, 0.2f, 0.18f), GenUtil.Polar(i * 90f + 20f, 0.36f, -0.04f), 0.06f, 5, true, 0.03f); }
            t.Color = Pal.WoodLight; t.Cylinder(new Vector3(0, 0.44f, 0), 0.22f, 0.22f, 0.012f, 8);
            t.Color = Pal.Mul(Pal.WoodLight, 0.85f); t.Torus(new Vector3(0, 0.453f, 0), 0.13f, 0.008f, 10, 3); t.Torus(new Vector3(0, 0.453f, 0), 0.06f, 0.008f, 8, 3);
            t.Color = Pal.Rust; t.Box(new Vector3(0.05f, 0.455f, 0.03f), new Vector3(0.1f, 0.004f, 0.004f)); // balta izi
            SaveP(t, "SitStump");
        }

        // ================================================================== dal / odun (taşınır; pivot = merkez)
        static void FirewoodItems()
        {
            var b = new MeshBuilder(1220) { Jitter = 0.05f };
            Vector3 p0 = new Vector3(-0.48f, 0f, 0f), p1 = new Vector3(-0.12f, 0.03f, 0.05f), p2 = new Vector3(0.2f, 0.01f, -0.03f), p3 = new Vector3(0.5f, 0.05f, 0.02f);
            b.Color = GenUtil.Vary(b, Pal.Bark, 0.05f);
            b.Rod(p0, p1, 0.04f, 6, true, 0.036f); b.Sphere(p1, 0.036f, 6, 3);
            b.Rod(p1, p2, 0.036f, 6, false, 0.03f); b.Sphere(p2, 0.03f, 6, 3);
            b.Rod(p2, p3, 0.03f, 5, true, 0.02f);
            b.Color = Pal.WoodLight; b.Push(); b.Translate(p0); b.Rotate(0, 0, 90f); b.Cylinder(new Vector3(0, -0.005f, 0), 0.036f, 0.036f, 0.01f, 6); b.Pop(); // kırık uç
            b.Color = Pal.BarkDark;
            b.Rod(p1, p1 + new Vector3(0.12f, 0.04f, 0.16f), 0.016f, 4, true, 0.008f);
            b.Rod(p2, p2 + new Vector3(0.1f, 0.03f, -0.17f), 0.014f, 4, true, 0.007f);
            b.Rod(Vector3.Lerp(p2, p3, 0.6f), Vector3.Lerp(p2, p3, 0.6f) + new Vector3(0.08f, 0.05f, 0.1f), 0.011f, 4, true, 0.005f);
            b.Color = Pal.GrassDry; b.Icosphere(p1 + new Vector3(0.13f, 0.05f, 0.18f), new Vector3(0.05f, 0.025f, 0.04f), 0);
            b.Color = Pal.Mix(Pal.GrassDry, Pal.Rust, 0.4f); b.Icosphere(p3 + new Vector3(0.03f, 0.02f, 0.03f), new Vector3(0.04f, 0.02f, 0.035f), 0);
            b.PivotCenter(); SaveI(b, "Item_Branch");

            var w = new MeshBuilder(1221) { Jitter = 0.05f };
            float r = 0.12f, L = 0.5f;
            var wedge = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = (-40f + i * 220f / 8f) * Mathf.Deg2Rad; wedge.Add(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
            w.Push(); w.Rotate(0, 90f, 0);
            w.Color = GenUtil.Vary(w, Pal.WoodLight, 0.04f); w.Extrude(wedge, L, GenUtil.Vary(w, Pal.Bark, 0.05f));
            w.Pop();
            // yarık yüz açık (kabuk renginin üstüne ince açık plaka)
            Vector2 c0 = wedge[0], c1 = wedge[wedge.Count - 1];
            Vector3 A = new Vector3(0, c0.y, -c0.x), B = new Vector3(0, c1.y, -c1.x);
            Vector3 n = Vector3.Cross(Vector3.right, B - A).normalized; if (Vector3.Dot(n, (A + B) * 0.5f) < 0) n = -n;
            w.Color = Pal.Mix(Pal.WoodLight, Pal.Cream, 0.2f);
            w.Push(); w.TRS((A + B) * 0.5f + n * 0.003f, Quaternion.LookRotation(n, Vector3.right), Vector3.one);
            w.Box(Vector3.zero, new Vector3((B - A).magnitude - 0.01f, L - 0.01f, 0.006f)); w.Pop();
            w.Color = Pal.Mul(Pal.WoodLight, 0.78f);
            foreach (int s in new[] { -1, 1 }) { w.Push(); w.Translate(s * (L * 0.5f + 0.003f), 0, 0); w.Rotate(0, 0, 90f); w.Torus(Vector3.zero, r * 0.55f, 0.006f, 10, 3, 220f); w.Pop(); }
            w.PivotCenter(); SaveI(w, "Item_Firewood");
        }

        // ================================================================== boru parçaları (taşınır; eksen = yerel Z, pivot = merkez)
        static void PipeBody(MeshBuilder b, float len, bool window)
        {
            b.SetSlot("Metal");
            float h = len * 0.5f, win = 0.22f;
            b.Color = GenUtil.Vary(b, PipeCol, 0.03f);
            if (window)
            {
                b.Rod(new Vector3(0, 0, -h + 0.03f), new Vector3(0, 0, -win), PR, 10, false);
                b.Rod(new Vector3(0, 0, win), new Vector3(0, 0, h - 0.03f), PR, 10, false);
                b.Color = Pal.Brass;
                foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(0, 0, s * win), new Vector3(0, 0, s * (win - 0.05f)), PR * 1.3f, 10);
                for (int i = 0; i < 4; i++) { Vector3 o = Quaternion.Euler(0, 0, i * 90f + 45f) * new Vector3(PR * 1.12f, 0, 0); b.Rod(o + Vector3.back * win, o + Vector3.forward * win, 0.012f, 4); }
                b.Color = Pal.MetalDark; b.Rod(new Vector3(0, 0, -win), new Vector3(0, 0, win), 0.045f, 6);
                b.SetSlot("Glass"); b.Color = Color.white; b.Rod(new Vector3(0, 0, -win + 0.05f), new Vector3(0, 0, win - 0.05f), PR * 0.98f, 12, false);
                b.SetSlot("Metal");
            }
            else b.Rod(new Vector3(0, 0, -h + 0.03f), new Vector3(0, 0, h - 0.03f), PR, 10, false);
            Flange(b, new Vector3(0, 0, -h + 0.023f), Vector3.back, 0.2f, 0.046f, 6, Pal.Brass);
            Flange(b, new Vector3(0, 0, h - 0.023f), Vector3.forward, 0.2f, 0.046f, 6, Pal.Brass);
            // boyanmış beyaz bant + idare etiketi
            b.Color = Pal.LhWhite; Ring(b, new Vector3(0, 0, -h + 0.22f), Vector3.forward, PR + 0.004f, 0.022f, 12);
            b.SetSlot("Main");
            b.Color = Pal.Rope; b.Rod(new Vector3(0, PR, -h + 0.3f), new Vector3(0.03f, PR - 0.12f, -h + 0.34f), 0.005f, 3);
            b.Color = Pal.Cream; b.Push(); b.Translate(0.05f, PR - 0.17f, -h + 0.35f); b.Rotate(0, 90f, 8f); b.Box(Vector3.zero, new Vector3(0.08f, 0.1f, 0.005f)); b.Pop();
        }

        static void PipeItems()
        {
            var s = new MeshBuilder(1230) { Jitter = 0.03f };
            PipeBody(s, 1.2f, false);
            SaveI(s, "Item_PipeShort");
            var l = new MeshBuilder(1231) { Jitter = 0.03f };
            PipeBody(l, 2.5f, true);
            foreach (int k in new[] { -1, 1 }) RopeWrap(l, new Vector3(0, 0, k * 0.85f), Vector3.forward, PR + 0.012f, 4); // iki kişilik tutma yerleri
            SaveI(l, "Item_PipeLong");
            // akış camı sıvısı (uzun parçada da var: kurulunca/kodda yakılabilir)
        }

        // ================================================================== BÜYÜK DEPO (yerel +Z = çıkış/hat yönü)
        public static readonly Vector3 DepotFunnelMouth = new Vector3(-1.02f, 1.27f, -0.55f);
        public static readonly Vector3 DepotLevelBottom = new Vector3(-0.83f, 0.5f, 0.45f);
        public const float DepotLevelHeight = 1.0f;
        public static readonly Vector3 DepotGaugeCenter = new Vector3(0f, 1.18f, -1.62f);
        public static Vector3 DepotOutlet => new Vector3(0f, StationAnchors.PipeHeight, StationAnchors.DepotOutletForward);

        static void Depot()
        {
            var b = new MeshBuilder(1240) { Jitter = 0.04f };
            float tr = 0.7f, cy = 1.0f, hl = 1.25f;
            // kızaklar + eyerler (bacaklar zemine 0.3 m gömülü: eğimde havada kalmaz)
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
                b.Plank(new Vector3(s * 0.5f, -0.1f, -1.25f), new Vector3(s * 0.5f, -0.1f, 1.25f), 0.18f, 0.3f, Vector3.up, 0.02f);
            }
            var saddle = new List<Vector2> { new Vector2(-0.62f, -0.3f), new Vector2(0.62f, -0.3f), new Vector2(0.62f, 0.68f), new Vector2(0.5f, 0.51f), new Vector2(0.25f, 0.35f), new Vector2(0f, 0.31f), new Vector2(-0.25f, 0.35f), new Vector2(-0.5f, 0.51f), new Vector2(-0.62f, 0.68f) };
            foreach (float z in new[] { -0.8f, 0.8f })
            {
                b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
                b.Push(); b.Translate(0, 0, z); b.Extrude(saddle, 0.2f, GenUtil.Vary(b, Pal.WoodDark, 0.04f)); b.Pop();
                b.Color = Pal.Iron; foreach (int s in new[] { -1, 1 }) b.Box(new Vector3(s * 0.45f, 0.2f, z - 0.105f), new Vector3(0.04f, 0.04f, 0.01f));
            }
            // tank
            b.SetSlot("Metal");
            Color tank = Pal.Mix(Pal.FuelRed, Pal.Rust, 0.3f);
            b.Push(); b.Translate(0, cy, -hl); b.Rotate(90f, 0, 0);
            b.Lathe(new List<Vector2> { new Vector2(tr, 0f), new Vector2(tr, hl * 2f) }, 16, 0, k => GenUtil.Vary(b, tank, 0.03f));
            b.Pop();
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = Pal.Mul(tank, 0.92f);
                b.Sphere(new Vector3(0, cy, s * hl), tr, 16, 6, new Vector3(1f, 1f, 0.28f));
                b.Color = Pal.Iron; Ring(b, new Vector3(0, cy, s * (hl - 0.04f)), Vector3.forward, tr + 0.01f, 0.025f, 16);
            }
            b.Color = Pal.Iron; foreach (float z in new[] { -0.8f, 0.8f }) Ring(b, new Vector3(0, cy, z), Vector3.forward, tr + 0.012f, 0.03f, 16);
            b.Color = Pal.LhWhite; Ring(b, new Vector3(0, cy, 0f), Vector3.forward, tr + 0.006f, 0.07f, 16); // boyalı şerit
            // perçin sırası (üst)
            b.Color = Pal.MetalDark; for (int i = 0; i < 9; i++) b.Sphere(new Vector3(0, cy + tr + 0.005f, -1.0f + i * 0.25f), 0.018f, 4, 2);
            // yan levha: yakıt damlası (oyuncu tarafı, -X)
            b.SetSlot("Main");
            b.Color = Pal.Cream; b.Push(); b.Translate(-tr - 0.01f, cy + 0.12f, 0.3f); b.Rotate(0, -90f, 0); b.Box(Vector3.zero, new Vector3(0.46f, 0.3f, 0.01f));
            b.Color = Pal.FuelRed;
            var drop = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float a = (-30f + i * 240f / 10f) * Mathf.Deg2Rad; drop.Add(new Vector2(Mathf.Cos(a) * 0.07f, Mathf.Sin(a) * 0.07f - 0.02f)); } drop.Add(new Vector2(0f, 0.12f));
            b.Push(); b.Translate(-0.12f, -0.01f, 0.008f); b.Rotate(0, 0, 0); b.Extrude(drop, 0.006f); b.Pop();
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f); for (int k = 0; k < 3; k++) b.Box(new Vector3(0.08f, 0.06f - k * 0.06f, 0.008f), new Vector3(0.2f - k * 0.04f, 0.025f, 0.004f)); // "yazı" çizgileri
            b.Pop();
            // dolum hunisi (-X, bel hizası): tanka giren eğri boru + huni + destek direği
            b.SetSlot("Metal");
            Vector3 fm = DepotFunnelMouth;
            b.Color = Pal.Iron;
            b.Rod(new Vector3(-tr + 0.1f, cy + 0.15f, fm.z), new Vector3(fm.x, cy + 0.15f, fm.z), 0.07f, 8);
            b.Sphere(new Vector3(fm.x, cy + 0.15f, fm.z), 0.07f, 8, 4);
            b.Rod(new Vector3(fm.x, cy + 0.15f, fm.z), new Vector3(fm.x, fm.y - 0.25f, fm.z), 0.07f, 8);
            b.Push(); b.Translate(fm + Vector3.down * 0.25f);
            b.Lathe(new List<Vector2> { new Vector2(0.075f, 0f), new Vector2(0.1f, 0.08f), new Vector2(0.27f, 0.24f), new Vector2(0.29f, 0.26f) }, 14, 0, k => GenUtil.Vary(b, Pal.Steel, 0.03f));
            b.Lathe(new List<Vector2> { new Vector2(0.27f, 0.255f), new Vector2(0.09f, 0.085f), new Vector2(0.06f, 0.02f) }, 14, 0, k => Pal.Mix(Pal.Steel, Pal.MetalDark, 0.5f));
            b.Color = Pal.Brass; b.Torus(new Vector3(0, 0.26f, 0), 0.285f, 0.018f, 14, 4);
            b.Pop();
            b.SetSlot("Main");
            b.Color = Pal.WoodDark; b.Plank(new Vector3(fm.x, -0.3f, fm.z), new Vector3(fm.x, fm.y - 0.32f, fm.z), 0.09f, 0.09f, Vector3.forward, 0.01f);
            b.Plank(new Vector3(fm.x, 0.25f, fm.z), new Vector3(-0.5f, 0.25f, fm.z), 0.07f, 0.06f, Vector3.up);
            // seviye camı (dikey cam tüp; içindeki sıvı = ayrı "LevelFill")
            b.SetSlot("Metal");
            Vector3 lb = DepotLevelBottom; float lh = DepotLevelHeight;
            b.Color = Pal.Brass;
            b.Rod(new Vector3(-tr + 0.15f, lb.y - 0.05f, lb.z), new Vector3(lb.x, lb.y - 0.05f, lb.z), 0.03f, 6);
            b.Rod(new Vector3(-tr + 0.08f, lb.y + lh + 0.05f, lb.z), new Vector3(lb.x, lb.y + lh + 0.05f, lb.z), 0.03f, 6);
            b.Cylinder(new Vector3(lb.x, lb.y - 0.09f, lb.z), 0.055f, 0.055f, 0.09f, 8);
            b.Cylinder(new Vector3(lb.x, lb.y + lh, lb.z), 0.055f, 0.055f, 0.09f, 8);
            b.Color = Pal.MetalDark; b.Cylinder(new Vector3(lb.x, lb.y, lb.z), 0.022f, 0.022f, lh, 6);
            b.SetSlot("Glass"); b.Color = Color.white; b.Cylinder(new Vector3(lb.x, lb.y, lb.z), 0.042f, 0.042f, lh, 10, false, false);
            b.SetSlot("Metal");
            b.Color = Pal.Black; for (int i = 1; i < 4; i++) b.Box(new Vector3(lb.x - 0.05f, lb.y + lh * i / 4f, lb.z), new Vector3(0.012f, 0.008f, 0.05f)); // çentikler
            // kadran (arka kapakta, -Z'ye bakar; ibre ayrı "GaugeNeedle")
            Vector3 gc = DepotGaugeCenter;
            b.Color = Pal.Iron; b.Rod(new Vector3(0, gc.y, -hl - 0.12f), new Vector3(0, gc.y, gc.z + 0.03f), 0.025f, 6);
            b.Push(); b.Translate(gc); b.Rotate(-90f, 0, 0);
            b.Color = Pal.Brass; b.Cylinder(new Vector3(0, -0.02f, 0), 0.14f, 0.14f, 0.04f, 14);
            b.Color = Pal.Cream; b.Cylinder(new Vector3(0, 0.02f, 0), 0.12f, 0.12f, 0.004f, 14);
            b.Pop();
            b.Color = Pal.FuelRed; b.Push(); b.Translate(gc + new Vector3(0, 0, -0.027f)); b.Rotate(0, 0, -90f); b.Box(new Vector3(0, 0.09f, 0), new Vector3(0.035f, 0.04f, 0.003f)); b.Pop(); // boş bölgesi (ibre -90°)
            b.Color = Pal.Black; for (int k = -3; k <= 3; k++) { b.Push(); b.Translate(gc + new Vector3(0, 0, -0.026f)); b.Rotate(0, 0, k * 30f); b.Box(new Vector3(0, 0.095f, 0), new Vector3(0.008f, 0.025f, 0.003f)); b.Pop(); }
            // çıkış: tank ucu → aşağı → vana → flanş (hat 1 buradan başlar)
            Vector3 o = DepotOutlet;
            b.Color = GenUtil.Vary(b, PipeCol, 0.03f);
            b.Rod(new Vector3(0, cy - 0.38f, hl + 0.1f), new Vector3(0, o.y, hl + 0.35f), PR, 10, false);
            b.Sphere(new Vector3(0, o.y, hl + 0.35f), PR, 10, 5);
            b.Rod(new Vector3(0, o.y, hl + 0.35f), new Vector3(0, o.y, o.z - 0.03f), PR, 10, false);
            b.Color = Pal.Brass; b.BevelBox(new Vector3(0, o.y + 0.02f, hl + 0.48f), new Vector3(0.2f, 0.26f, 0.16f), 0.02f);
            b.Color = Pal.Steel; b.Rod(new Vector3(0, o.y + 0.15f, hl + 0.48f), new Vector3(0, o.y + 0.3f, hl + 0.48f), 0.015f, 5);
            b.SetSlot("Main"); b.Color = Pal.ClothRed; b.Torus(new Vector3(0, o.y + 0.3f, hl + 0.48f), 0.1f, 0.016f, 10, 4);
            b.SetSlot("Metal");
            Flange(b, new Vector3(0, o.y, o.z - 0.023f), Vector3.forward, 0.2f, 0.046f, 6, Pal.Brass);
            // çıkış borusu destek takozu
            b.SetSlot("Main"); b.Color = Pal.WoodDark; b.BoxBottom(new Vector3(0, -0.3f, hl + 0.62f), new Vector3(0.3f, o.y - PR + 0.3f, 0.14f));
            SaveP(b, "FuelDepot");

            var lf = new MeshBuilder(1241) { Jitter = 0f };
            lf.SetSlot("Lamp"); lf.Color = FuelGlow * 0.75f;
            lf.Cylinder(Vector3.zero, 0.034f, 0.034f, lh, 8);   // pivot = alt uç: kod Y ölçeği 0..1
            SaveW(lf, "FuelDepot_LevelFill");
            var nd = new MeshBuilder(1242) { Jitter = 0f };
            nd.SetSlot("Metal"); nd.Color = Pal.Black;
            nd.Box(new Vector3(0, 0.045f, -0.01f), new Vector3(0.012f, 0.1f, 0.006f));
            nd.Color = Pal.Brass; nd.Push(); nd.Rotate(-90f, 0, 0); nd.Cylinder(new Vector3(0, 0.0f, 0), 0.018f, 0.018f, 0.016f, 8); nd.Pop();
            SaveP(nd, "FuelDepot_GaugeNeedle"); // pivot = kadran merkezi; yerel +Y = ibre ucu, Z ekseni etrafında döner
        }

        // ================================================================== BORU HATTI: kurulu parçalar (dünya-bağlı)
        static void Cradle(MeshBuilder b, Vector3 root, Vector3 p, Vector3 t)
        {
            Vector3 th = t; th.y = 0; th.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, th).normalized;
            float top = p.y - PR - 0.02f;
            b.SetSlot("Main");
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 q = p + side * (s * 0.2f);
                float g = GroundLocal(root, 0f, new Vector2(q.x, q.z));
                b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.06f);
                b.Plank(new Vector3(q.x, g - 0.22f, q.z), new Vector3(q.x, top, q.z), 0.07f, 0.07f, th);
            }
            b.Color = GenUtil.Vary(b, Pal.Wood, 0.06f);
            Vector3 cb = new Vector3(p.x, top - 0.035f, p.z);
            b.Plank(cb - side * 0.27f, cb + side * 0.27f, 0.09f, 0.07f, Vector3.up);
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            Ring(b, p, t, PR + 0.012f, 0.014f);
        }

        static void PipeSegments()
        {
            var S = StationAnchors.PipeGroundSamples; int n = StationAnchors.PipeSamplesPerSegment;
            for (int k = 0; k < StationAnchors.PipeSegments; k++)
            {
                Vector3 root = StationAnchors.PipeStake(k);
                var b = new MeshBuilder(1300 + k) { Jitter = 0.03f };
                var pts = new List<Vector3>();
                for (int j = k * n; j <= (k + 1) * n; j++) pts.Add(S[j] - root);
                int mid = n / 2, last = pts.Count - 1;
                Vector3 M = pts[mid], T = (pts[mid + 1] - pts[mid - 1]).normalized;
                const float win = 0.28f;
                b.SetSlot("Metal");
                for (int i = 1; i <= last; i++)
                {
                    Vector3 a = pts[i - 1], c = pts[i];
                    if (i == mid) c = M - T * win;
                    if (i == mid + 1) a = M + T * win;
                    if (i == 1) a += (pts[1] - pts[0]).normalized * 0.03f;
                    if (i == last && k < StationAnchors.PipeSegments - 1) c -= (pts[last] - pts[last - 1]).normalized * 0.03f;
                    b.Color = GenUtil.Vary(b, PipeCol, 0.03f);
                    b.Rod(a, c, PR, 10, false);
                    if (i < last && i != mid) b.Sphere(pts[i], PR, 10, 5);
                }
                Vector3 t0 = (pts[1] - pts[0]).normalized, t1 = (pts[last] - pts[last - 1]).normalized;
                Flange(b, pts[0] + t0 * 0.023f, t0, 0.2f, 0.046f, 6, Pal.Brass);
                if (k < StationAnchors.PipeSegments - 1) Flange(b, pts[last] - t1 * 0.023f, t1, 0.2f, 0.046f, 6, Pal.Brass);
                // akış camı (kazığın tam üstü)
                b.Push(); b.TRS(M, Quaternion.FromToRotation(Vector3.up, T), Vector3.one);
                b.Color = Pal.Brass;
                b.Cylinder(new Vector3(0, -win, 0), PR * 1.32f, PR * 1.32f, 0.06f, 10);
                b.Cylinder(new Vector3(0, win - 0.06f, 0), PR * 1.32f, PR * 1.32f, 0.06f, 10);
                for (int i = 0; i < 4; i++) { Vector3 o = GenUtil.Polar(i * 90f + 45f, PR * 1.12f, 0f); b.Rod(o + Vector3.down * win, o + Vector3.up * win, 0.012f, 4); }
                b.Color = Pal.MetalDark; b.Cylinder(new Vector3(0, -win, 0), 0.04f, 0.04f, win * 2f, 6);
                b.SetSlot("Glass"); b.Color = Color.white; b.Cylinder(new Vector3(0, -win + 0.05f, 0), PR * 0.98f, PR * 0.98f, win * 2f - 0.1f, 12, false, false);
                b.SetSlot("Metal");
                b.Pop();
                // parça numarası plakası (camın yanında)
                b.Color = Pal.Brass;
                Vector3 side = Vector3.Cross(Vector3.up, new Vector3(T.x, 0, T.z)).normalized;
                b.Push(); b.TRS(M + T * (win + 0.18f) - side * (PR + 0.004f), Quaternion.LookRotation(-side, Vector3.up), Vector3.one);
                b.Box(Vector3.zero, new Vector3(0.12f, 0.08f, 0.006f));
                b.Color = Pal.Black; for (int q = 0; q <= k; q++) b.Box(new Vector3(-0.035f + q * 0.018f, 0, 0.004f), new Vector3(0.008f, 0.05f, 0.003f)); // çentik = parça no
                b.Pop();
                // beşikler (~2 m'de bir)
                for (int i = 1; i < last; i++)
                {
                    if (((k * n + i) & 1) != 0 || Mathf.Abs(i - mid) < 1) continue;
                    Vector3 tt = (pts[i + 1] - pts[i - 1]).normalized;
                    Cradle(b, root, pts[i], tt);
                }
                if (k == StationAnchors.PipeSegments - 1) Overhead(b, root, pts[last], t1);
                var info = SaveW(b, "PipeSeg_" + (k + 1));
                // basit çarpışma mesh'i: boru + beşik ayakları (cam/flanş detayı yok)
                var col = new MeshBuilder(1);
                for (int i = 1; i <= last; i++) col.Rod(pts[i - 1], pts[i], PR + 0.03f, 6, true);
                if (k == StationAnchors.PipeSegments - 1)
                {
                    var o = StationAnchors.OverheadPoints(); Vector3 prev = pts[last];
                    foreach (var w in o) { col.Rod(prev, w - root, PR + 0.03f, 6, true); prev = w - root; }
                }
                Models.SaveCollider(info, col);

                var fuel = new MeshBuilder(1350 + k) { Jitter = 0f };
                fuel.SetSlot("Lamp"); fuel.Color = FuelGlow * 0.7f;
                fuel.Push(); fuel.TRS(M, Quaternion.FromToRotation(Vector3.up, T), Vector3.one);
                fuel.Cylinder(new Vector3(0, -win + 0.06f, 0), 0.075f, 0.075f, win * 2f - 0.12f, 10);
                fuel.Pop();
                SaveW(fuel, "PipeSeg_" + (k + 1) + "_Fuel");
            }
        }

        /// <summary>Son parçanın havadan giden kısmı: yükselme direği + dirsek, kuleye kadar havadan, kule duvarına kelepçeli iniş, yakıt ağzına flanş.</summary>
        static void Overhead(MeshBuilder b, Vector3 root, Vector3 last, Vector3 tIn)
        {
            var o = StationAnchors.OverheadPoints();
            var p = new List<Vector3> { last };
            foreach (var w in o) p.Add(w - root);
            b.SetSlot("Metal");
            b.Color = Pal.Brass; Ring(b, last, tIn, PR + 0.02f, 0.02f);
            for (int i = 1; i < p.Count; i++)
            {
                b.Color = GenUtil.Vary(b, PipeCol, 0.03f);
                Vector3 a = p[i - 1], c = p[i];
                if (i == p.Count - 1) c -= (c - a).normalized * 0.03f;
                b.Rod(a, c, PR, 10, false);
                if (i < p.Count - 1) { b.Sphere(c, PR * 1.05f, 10, 5); b.Color = Pal.Brass; Ring(b, c + (a - c).normalized * 0.15f, c - a, PR + 0.014f, 0.016f); }
            }
            Vector3 endDir = (p[p.Count - 1] - p[p.Count - 2]).normalized;
            Flange(b, p[p.Count - 1] - endDir * 0.023f, endDir, 0.18f, 0.04f, 6, Pal.Brass);
            // yükselme direği (ahşap) + payanda
            b.SetSlot("Main");
            Vector3 side = Vector3.Cross(Vector3.up, new Vector3(tIn.x, 0, tIn.z)).normalized;
            Vector3 postB = last + side * 0.22f; float g = GroundLocal(root, 0f, new Vector2(postB.x, postB.z));
            b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
            b.Plank(new Vector3(postB.x, g - 0.3f, postB.z), new Vector3(postB.x, p[1].y + 0.12f, postB.z), 0.14f, 0.14f, side, 0.015f);
            Vector3 brace = postB - new Vector3(tIn.x, 0, tIn.z).normalized * 1.1f; float gb = GroundLocal(root, 0f, new Vector2(brace.x, brace.z));
            b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
            b.Plank(new Vector3(brace.x, gb - 0.1f, brace.z), new Vector3(postB.x, g + 1.5f, postB.z), 0.1f, 0.08f, side);
            b.SetSlot("Metal"); b.Color = Pal.Iron;
            foreach (float h in new[] { 0.9f, 1.9f }) Ring(b, new Vector3(last.x, last.y + h, last.z), Vector3.up, PR + 0.012f, 0.015f);
            // kule duvarı kelepçeleri (iniş tepesi + ortası)
            Vector3 lh = IslandAnchors.LighthouseBase - root;
            foreach (Vector3 at in new[] { p[2], Vector3.Lerp(p[2], p[3], 0.5f) })
            {
                Vector3 d = lh - at; d.y = 0; float dist = d.magnitude; d /= dist;
                float wallR = Mathf.Lerp(LighthouseSpec.TowerBaseRadius, LighthouseSpec.TowerTopRadius, Mathf.InverseLerp(LighthouseSpec.PlinthHeight, LighthouseSpec.TowerTop, at.y + root.y - IslandAnchors.LighthouseBase.y));
                Vector3 wall = at + d * (dist - wallR + 0.02f);
                b.Color = Pal.Iron; b.Rod(at, wall, 0.025f, 5);
                b.Push(); b.TRS(wall, Quaternion.LookRotation(-d, Vector3.up), Vector3.one); b.BevelBox(Vector3.zero, new Vector3(0.18f, 0.18f, 0.03f), 0.005f); b.Pop();
                Ring(b, at, Vector3.up, PR + 0.012f, 0.015f);
            }
        }

        // ================================================================== BORU HATTI: boş kazık noktaları
        static void PipeMarks()
        {
            var S = StationAnchors.PipeGroundSamples; int n = StationAnchors.PipeSamplesPerSegment;
            for (int k = 0; k < StationAnchors.PipeSegments; k++)
            {
                Vector3 root = StationAnchors.PipeStake(k);
                var b = new MeshBuilder(1400 + k) { Jitter = 0.03f };
                int j0 = k * n, jm = j0 + n / 2;
                Vector3 T = S[jm + 1] - S[jm - 1]; T.y = 0; T.Normalize();
                Vector2 t2 = new Vector2(T.x, T.z), left2 = new Vector2(-T.z, T.x);
                bool lng = StationAnchors.PipeLongPiece[k];
                float L = lng ? 2.5f : 1.2f, hw = 0.13f, fw = 0.22f;
                // parça silüeti: gövde + iki flanş + orta kesikli çizgi (+ uzunda iki kişilik tutma halkaları)
                Vector2 A = -t2 * (L * 0.5f), B = t2 * (L * 0.5f);
                ChalkPoly(b, root, 0f, new[] { A + left2 * hw, B + left2 * hw, B - left2 * hw, A - left2 * hw }, true);
                foreach (var e in new[] { A, B }) { Vector2 inw = (Vector2.zero - e).normalized * 0.06f; ChalkPoly(b, root, 0f, new[] { e + left2 * fw, e - left2 * fw, e + inw - left2 * fw, e + inw + left2 * fw }, true); }
                for (float d = -L * 0.5f + 0.2f; d < L * 0.5f - 0.2f; d += 0.3f) ChalkLine(b, root, 0f, t2 * d, t2 * (d + 0.14f), 0.03f);
                if (lng) foreach (int s in new[] { -1, 1 }) ChalkCircle(b, root, 0f, t2 * (s * 0.85f) + left2 * 0.32f, 0.1f, 8);
                // yön oku (yakıtın akış yönü: fenere doğru)
                Vector2 ar = B + t2 * 0.35f;
                ChalkLine(b, root, 0f, B + t2 * 0.1f, ar); ChalkLine(b, root, 0f, ar, ar - t2 * 0.15f + left2 * 0.12f); ChalkLine(b, root, 0f, ar, ar - t2 * 0.15f - left2 * 0.12f);
                // ana kazık (patika tarafı) + tabela
                Vector2 stakeL = left2 * 0.8f;
                Vector3 stakeTop = Stake(b, root, 0f, stakeL, 0.85f, 0.065f, true);
                Vector2 signL = left2 * 0.95f + t2 * 0.62f;
                var anchor = SignBoard(b, OnGround(root, 0f, signL), new Vector3(left2.x, 0, left2.y), 0.95f, PipeIcon);
                s_SignAnchors["PipeMark_" + (k + 1)] = anchor;
                // hat boyunca ip + küçük kazıklar (borunun gideceği yer)
                var pegTops = new List<Vector3>();
                bool stakeAdded = false;
                for (int j = j0; j < j0 + n; j += 2)
                {
                    Vector3 w = S[j] - root;
                    if (Mathf.Abs(j - jm) < 2) { if (!stakeAdded) pegTops.Add(stakeTop); stakeAdded = true; continue; }
                    pegTops.Add(Stake(b, root, 0f, new Vector2(w.x, w.z), 0.32f, 0.04f, false) + Vector3.up * -0.03f);
                }
                for (int i = 1; i < pegTops.Count; i++) SaggyRope(b, pegTops[i - 1], pegTops[i], 0.05f);
                SaveW(b, "PipeMark_" + (k + 1));
            }
        }

        // ================================================================== KİT SANDIĞI (yerel -Z = şablonlu ön yüz; kapak ayrı, menteşe arkada)
        public const float CrateW = 1.1f, CrateD = 0.62f, CrateH = 0.6f;
        static void KitCrate()
        {
            var b = new MeshBuilder(1500) { Jitter = 0.06f };
            float w = CrateW, d = CrateD, h = CrateH, t = 0.04f;
            b.Color = Pal.WoodDark; b.BoxBottom(Vector3.zero, new Vector3(w - 0.06f, 0.05f, d - 0.06f));
            // duvar tahtaları (3 sıra, farklı tonlar)
            for (int row = 0; row < 3; row++)
            {
                float y = 0.02f + row * (h / 3f), hh = h / 3f - 0.012f;
                foreach (int s in new[] { -1, 1 })
                {
                    b.Color = GenUtil.Vary(b, row % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                    b.BoxBottom(new Vector3(0, y, s * (d * 0.5f - t * 0.5f)), new Vector3(w - 0.02f, hh, t));
                    b.Color = GenUtil.Vary(b, row % 2 == 1 ? Pal.WoodLight : Pal.Wood, 0.06f);
                    b.BoxBottom(new Vector3(s * (w * 0.5f - t * 0.5f), y, 0), new Vector3(t, hh, d - 0.02f));
                }
            }
            // köşe dikmeleri + demir köşebentler
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                {
                    b.Color = Pal.WoodDeep; b.BoxBottom(new Vector3(sx * (w * 0.5f - 0.03f), 0, sz * (d * 0.5f - 0.03f)), new Vector3(0.075f, h, 0.075f));
                    b.Color = Pal.Iron;
                    foreach (float y in new[] { 0.04f, h - 0.06f }) b.Box(new Vector3(sx * (w * 0.5f - 0.02f), y, sz * (d * 0.5f - 0.02f)), new Vector3(0.1f, 0.06f, 0.1f));
                }
            // ip tutamaklar (±X)
            foreach (int s in new[] { -1, 1 })
            {
                b.Color = Pal.Rope;
                b.Push(); b.Translate(s * (w * 0.5f + 0.02f), h * 0.62f, 0); b.Rotate(0, 0, s * 90f); b.Rotate(90f, 0, 0);
                b.Torus(Vector3.zero, 0.13f, 0.022f, 10, 4, 180f); b.Pop();
                b.Color = Pal.Mul(Pal.Rope, 0.85f);
                foreach (int z in new[] { -1, 1 }) b.Sphere(new Vector3(s * (w * 0.5f + 0.02f), h * 0.62f, z * 0.13f), 0.035f, 6, 3);
            }
            // şablon boya (ön yüz -Z): fener amblemi + yazı çizgileri + "bu taraf yukarı" okları
            Color ink = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.35f);
            float fz = -d * 0.5f - 0.004f;
            b.Color = ink;
            var tower = new List<Vector2> { new Vector2(-0.07f, -0.14f), new Vector2(0.07f, -0.14f), new Vector2(0.045f, 0.08f), new Vector2(-0.045f, 0.08f) };
            b.Push(); b.Translate(-0.32f, h * 0.5f, fz); b.Extrude(tower, 0.004f);
            b.Box(new Vector3(0, 0.11f, 0), new Vector3(0.08f, 0.05f, 0.004f));
            b.Extrude(new List<Vector2> { new Vector2(-0.06f, 0.135f), new Vector2(0.06f, 0.135f), new Vector2(0f, 0.18f) }, 0.004f);
            b.Box(new Vector3(0.11f, 0.11f, 0), new Vector3(0.1f, 0.012f, 0.004f)); b.Box(new Vector3(-0.11f, 0.11f, 0), new Vector3(0.1f, 0.012f, 0.004f)); // ışın
            b.Pop();
            for (int i = 0; i < 3; i++) b.Box(new Vector3(0.05f + (i == 2 ? -0.05f : 0f), h * 0.5f + 0.1f - i * 0.075f, fz), new Vector3(i == 2 ? 0.22f : 0.32f, 0.035f, 0.004f));
            b.Color = Pal.LhRed;
            foreach (float x in new[] { 0.37f, 0.45f })
            {
                b.Box(new Vector3(x, h * 0.42f, fz), new Vector3(0.018f, 0.12f, 0.004f));
                b.Push(); b.Translate(x, h * 0.42f + 0.07f, fz); b.Extrude(new List<Vector2> { new Vector2(-0.035f, 0f), new Vector2(0.035f, 0f), new Vector2(0f, 0.05f) }, 0.004f); b.Pop();
            }
            // yan etiket (kâğıt, yamuk)
            b.Color = Pal.Paper; b.Push(); b.Translate(w * 0.5f + 0.004f, h * 0.3f, 0.12f); b.Rotate(0, 90f, 4f); b.Box(Vector3.zero, new Vector3(0.16f, 0.11f, 0.004f)); b.Pop();
            SaveP(b, "KitCrate");

            // kapak: pivot = arka üst menteşe; kapalıyken yerel -Z'ye uzanır. Açmak = +X dönüşü (~+110°)
            var l = new MeshBuilder(1501) { Jitter = 0.06f };
            for (int i = 0; i < 4; i++)
            {
                l.Color = GenUtil.Vary(l, i % 2 == 0 ? Pal.WoodLight : Pal.Wood, 0.06f);
                l.BoxBottom(new Vector3(-w * 0.5f + w / 8f + i * w / 4f, 0, -d * 0.5f), new Vector3(w / 4f - 0.01f, 0.045f, d));
            }
            l.Color = Pal.WoodDeep; foreach (float x in new[] { -0.4f, 0.4f }) l.BoxBottom(new Vector3(x, 0.045f, -d * 0.5f), new Vector3(0.08f, 0.03f, d - 0.04f));
            l.Color = Pal.Iron; foreach (float x in new[] { -0.3f, 0.3f }) l.Box(new Vector3(x, 0.02f, 0.01f), new Vector3(0.12f, 0.03f, 0.05f)); // menteşe
            l.Color = Pal.Brass; l.Box(new Vector3(0, -0.04f, -d - 0.01f), new Vector3(0.08f, 0.1f, 0.02f));       // kilit dili
            l.Color = Pal.MetalDark; for (int i = 0; i < 8; i++) l.Box(new Vector3(-w * 0.5f + 0.06f + (i % 4) * (w - 0.12f) / 3f, 0.047f, i < 4 ? -0.06f : -d + 0.06f), new Vector3(0.015f, 0.004f, 0.015f)); // çiviler
            SaveP(l, "KitCrate_Lid");
        }

        // ================================================================== VARİL MANCINIĞI
        static void CatapultModels()
        {
            // ---- çerçeve (kızak + A ayaklar + aks yatakları + nişan çarkı direği + tetik)
            var f = new MeshBuilder(1600) { Jitter = 0.05f };
            foreach (int s in new[] { -1, 1 })
            {
                f.Color = GenUtil.Vary(f, Pal.WoodDark, 0.05f);
                f.Plank(new Vector3(s * 0.85f, 0.06f, -1.9f), new Vector3(s * 0.85f, 0.06f, 1.75f), 0.2f, 0.22f, Vector3.up, 0.02f);
                f.Plank(new Vector3(s * 0.85f, 0.06f, 1.7f), new Vector3(s * 0.85f, 0.2f, 2.0f), 0.2f, 0.2f, Vector3.up, 0.02f); // kalkık burun
                f.Color = GenUtil.Vary(f, Pal.Wood, 0.05f);
                f.Plank(new Vector3(s * 0.85f, 0.15f, -0.78f), new Vector3(s * 0.85f, 1.97f, 0f), 0.16f, 0.16f, Vector3.right, 0.015f);
                f.Plank(new Vector3(s * 0.85f, 0.15f, 0.78f), new Vector3(s * 0.85f, 1.97f, 0f), 0.16f, 0.16f, Vector3.right, 0.015f);
                f.Color = GenUtil.Vary(f, Pal.WoodDark, 0.05f);
                f.Plank(new Vector3(s * 0.85f, 0.95f, -0.45f), new Vector3(s * 0.85f, 0.95f, 0.45f), 0.12f, 0.1f, Vector3.right);
                f.Color = Pal.WoodDeep; f.BevelBox(new Vector3(s * 0.85f, CatAxle.y + 0.02f, 0), new Vector3(0.24f, 0.24f, 0.32f), 0.02f);
                f.SetSlot("Metal"); f.Color = Pal.Iron; f.Box(new Vector3(s * 0.85f, CatAxle.y + 0.15f, 0), new Vector3(0.26f, 0.04f, 0.34f));
                f.Color = Pal.MetalDark; foreach (int z in new[] { -1, 1 }) f.Cylinder(new Vector3(s * 0.85f + 0.13f * s, CatAxle.y + 0.05f, z * 0.12f), 0.02f, 0.02f, 0.12f, 6);
                f.SetSlot("Main");
                // halat bağı (ayak tepesi)
                RopeWrap(f, new Vector3(s * 0.85f, 1.55f, 0f), Vector3.up, 0.14f, 3);
            }
            foreach (float z in new[] { -1.55f, -0.75f, 0.75f, 1.45f })
            {
                f.Color = GenUtil.Vary(f, Pal.Wood, 0.05f);
                f.Plank(new Vector3(-1.0f, 0.24f, z), new Vector3(1.0f, 0.24f, z), 0.16f, 0.14f, Vector3.up, 0.015f);
            }
            // çapraz payandalar
            f.Color = GenUtil.Vary(f, Pal.WoodDark, 0.05f);
            f.Plank(new Vector3(-0.8f, 0.3f, 1.45f), new Vector3(0.8f, 0.3f, 0.75f), 0.1f, 0.06f, Vector3.up);
            f.Plank(new Vector3(0.8f, 0.3f, -1.55f), new Vector3(-0.8f, 0.3f, -0.75f), 0.1f, 0.06f, Vector3.up);
            // aks
            f.SetSlot("Metal"); f.Color = Pal.Iron;
            f.Rod(new Vector3(-1.05f, CatAxle.y, 0), new Vector3(1.05f, CatAxle.y, 0), 0.05f, 8);
            f.Color = Pal.MetalDark; foreach (int s in new[] { -1, 1 }) { f.Push(); f.Translate(s * 1.06f, CatAxle.y, 0); f.Rotate(0, 0, 90f); f.Cylinder(new Vector3(0, -0.03f, 0), 0.08f, 0.08f, 0.06f, 6); f.Pop(); }
            // nişan çarkı direği + aks saplaması (çark ayrı "AimWheel", göbek CatWheelHub)
            f.SetSlot("Main");
            Vector3 wh = CatWheelHub;
            f.Color = GenUtil.Vary(f, Pal.WoodDark, 0.05f);
            f.Plank(new Vector3(0.97f, 0.1f, wh.z), new Vector3(0.97f, wh.y + 0.12f, wh.z), 0.12f, 0.12f, Vector3.forward, 0.015f);
            f.Plank(new Vector3(0.97f, 0.2f, wh.z - 0.45f), new Vector3(0.97f, wh.y - 0.2f, wh.z), 0.08f, 0.07f, Vector3.right);
            f.SetSlot("Metal"); f.Color = Pal.Iron; f.Rod(new Vector3(0.85f, wh.y, wh.z), new Vector3(wh.x + 0.05f, wh.y, wh.z), 0.035f, 6);
            // tetik direği + kanca + ip (kol dinlenmede sepete)
            f.SetSlot("Main");
            f.Color = GenUtil.Vary(f, Pal.WoodDark, 0.05f);
            f.Plank(new Vector3(0, 0.2f, -1.6f), new Vector3(0, 0.62f, -1.6f), 0.12f, 0.12f, Vector3.forward, 0.015f);
            f.SetSlot("Metal"); f.Color = Pal.Iron; f.Torus(new Vector3(0, 0.66f, -1.66f), 0.05f, 0.012f, 8, 3);
            Vector3 basketWorld = CatAxle + ArmBasket;
            SaggyRope(f, new Vector3(0, 0.66f, -1.7f), basketWorld + new Vector3(0, 0.05f, 0.35f), 0.04f, 0.016f);
            // gergi halatı: çark tamburundan arka kirişteki makaraya
            f.Color = Pal.Iron; f.Push(); f.Translate(0.4f, 0.4f, -1.55f); f.Rotate(0, 0, 90f); f.Cylinder(new Vector3(0, -0.04f, 0), 0.09f, 0.09f, 0.08f, 8); f.Pop();
            f.SetSlot("Main");
            SaggyRope(f, new Vector3(0.4f, 0.48f, -1.55f), new Vector3(1.06f, wh.y + 0.12f, wh.z), 0.03f, 0.016f);
            SaggyRope(f, new Vector3(0.4f, 0.32f, -1.55f), new Vector3(0.05f, 0.6f, -1.62f), 0.02f, 0.016f);
            // sepet yastığı (saman çuvalı) dinlenme noktasında
            f.Color = Pal.Mix(Pal.GrassDry, Pal.Rope, 0.5f);
            f.Icosphere(new Vector3(basketWorld.x, 0.06f, basketWorld.z), new Vector3(0.5f, 0.12f, 0.42f), 1, p => 0.03f * Mathf.Sin(p.x * 13f));
            Models.Save(f, "Catapult_Frame", "Props", false, 180f, 1.0f);

            // ---- kol (pivot = aks; dinlenmede uzun uç geri-aşağı; atış = yerel +X dönüşü 0 → ~140°)
            var a = new MeshBuilder(1601) { Jitter = 0.05f };
            Vector3 L = ArmDir * ArmLong, Sh = -ArmDir * ArmShort, up = ArmUp;
            a.Color = GenUtil.Vary(a, Pal.Wood, 0.04f);
            a.Plank(Sh, L * 0.55f, 0.19f, 0.19f, up, 0.02f);
            a.Color = GenUtil.Vary(a, Pal.WoodLight, 0.04f);
            a.Plank(L * 0.5f, L, 0.15f, 0.15f, up, 0.02f);
            a.SetSlot("Metal"); a.Color = Pal.Iron;
            a.Push(); a.Rotate(0, 0, 90f); a.Cylinder(new Vector3(0, -0.22f, 0), 0.14f, 0.14f, 0.44f, 8); a.Pop();
            foreach (float d in new[] { 0.35f, -0.35f }) { a.Push(); a.TRS(ArmDir * d, Quaternion.LookRotation(ArmDir, up), Vector3.one); a.Box(Vector3.zero, new Vector3(0.22f, 0.22f, 0.05f)); a.Pop(); }
            a.SetSlot("Main");
            RopeWrap(a, L * 0.5f, ArmDir, 0.12f, 4);
            RopeWrap(a, L * 0.82f, ArmDir, 0.1f, 3);
            // karşı ağırlık sandığı (kısa uçta, taş dolu)
            a.Color = Pal.WoodDark; a.BevelBox(Sh + new Vector3(0, -0.2f, 0.05f), new Vector3(0.62f, 0.55f, 0.55f), 0.03f);
            a.SetSlot("Metal"); a.Color = Pal.Iron;
            foreach (float y in new[] { -0.38f, -0.02f }) a.Box(Sh + new Vector3(0, y, 0.05f), new Vector3(0.64f, 0.05f, 0.57f));
            a.SetSlot("Main");
            for (int i = 0; i < 6; i++) { a.Color = GenUtil.Vary(a, Pal.Stone, 0.08f); a.Icosphere(Sh + new Vector3(a.Rand(-0.2f, 0.2f), 0.1f, 0.05f + a.Rand(-0.18f, 0.18f)), Vector3.one * a.Rand(0.08f, 0.12f), 0); }
            // varil sepeti (uzun uçta, ağzı kolun "üst" tarafına)
            a.Push(); a.TRS(L, Quaternion.FromToRotation(Vector3.up, up), Vector3.one);
            a.SetSlot("Metal"); a.Color = Pal.Iron;
            a.Torus(new Vector3(0, 0.32f, 0), 0.4f, 0.025f, 14, 4);
            a.Torus(new Vector3(0, 0.08f, 0), 0.3f, 0.022f, 12, 4);
            a.SetSlot("Main");
            for (int i = 0; i < 8; i++)
            {
                float ang = i * 45f + 22.5f;
                a.Color = GenUtil.Vary(a, Pal.WoodLight, 0.06f);
                a.Plank(GenUtil.Polar(ang, 0.22f, -0.02f), GenUtil.Polar(ang, 0.41f, 0.36f), 0.09f, 0.03f, GenUtil.Polar(ang, 1f, 0f));
            }
            a.Color = Pal.WoodDark; a.Cylinder(new Vector3(0, -0.06f, 0), 0.24f, 0.24f, 0.05f, 8);
            a.Pop();
            Models.Save(a, "Catapult_Arm", "Props", false, 180f, 0.01f);

            // ---- nişan çarkı (pivot = göbek; yerel X ekseni etrafında döner; iki kol = iki kişi)
            var w = new MeshBuilder(1602) { Jitter = 0.04f };
            w.Push(); w.Rotate(0, 0, 90f); // yerel Y → -X
            w.Color = Pal.WoodDark; w.Torus(Vector3.zero, 0.48f, 0.04f, 16, 4);
            w.Color = Pal.Wood;
            for (int i = 0; i < 6; i++) w.Plank(Vector3.zero, GenUtil.Polar(i * 60f, 0.46f, 0f), 0.05f, 0.04f, Vector3.up);
            w.SetSlot("Metal"); w.Color = Pal.Iron;
            w.Cylinder(new Vector3(0, -0.06f, 0), 0.08f, 0.08f, 0.12f, 8);
            w.Torus(Vector3.zero, 0.5f, 0.015f, 16, 3);
            w.SetSlot("Main");
            w.Color = Pal.WoodDeep; w.Cylinder(new Vector3(0, 0.04f, 0), 0.11f, 0.11f, 0.2f, 8);
            for (int i = 0; i < 4; i++) { w.Color = GenUtil.Vary(w, Pal.Rope, 0.05f); w.Torus(new Vector3(0, 0.07f + i * 0.04f, 0), 0.115f, 0.018f, 8, 3); }
            foreach (float ang in new[] { 0f, 180f })
            {
                Vector3 pin = GenUtil.Polar(ang, 0.4f, 0f);
                w.SetSlot("Metal"); w.Color = Pal.Iron; w.Rod(pin, pin + Vector3.down * 0.12f, 0.02f, 5);
                w.SetSlot("Main"); w.Color = Pal.ClothRed; w.Rod(pin + Vector3.down * 0.1f, pin + Vector3.down * 0.32f, 0.035f, 6);
            }
            w.Pop();
            SaveP(w, "Catapult_AimWheel");
        }

        static void CatapultMarks()
        {
            Vector3 root = StationAnchors.CatapultPos; float yaw = StationAnchors.CatapultYaw;
            var b = new MeshBuilder(1610) { Jitter = 0.03f };
            ChalkPoly(b, root, yaw, new[] { new Vector2(-1.0f, -1.95f), new Vector2(1.0f, -1.95f), new Vector2(1.0f, 2.0f), new Vector2(-1.0f, 2.0f) }, true);
            foreach (int s in new[] { -1, 1 }) { ChalkLine(b, root, yaw, new Vector2(s * 0.85f, -0.78f), new Vector2(s * 0.85f, 0.78f)); ChalkCircle(b, root, yaw, new Vector2(s * 0.85f, 0f), 0.16f, 8); }
            Vector3 bw = CatAxle + ArmBasket;
            ChalkCircle(b, root, yaw, new Vector2(bw.x, bw.z), 0.42f, 12);
            ChalkLine(b, root, yaw, new Vector2(0, -1.9f), new Vector2(bw.x, bw.z + 0.42f));
            ChalkCircle(b, root, yaw, new Vector2(CatWheelHub.x, CatWheelHub.z), 0.22f, 8);
            // nişan oku (fener kayalığına)
            ChalkLine(b, root, yaw, new Vector2(0, 0.3f), new Vector2(0, 3.2f), 0.06f);
            ChalkLine(b, root, yaw, new Vector2(0, 3.2f), new Vector2(-0.3f, 2.85f), 0.06f); ChalkLine(b, root, yaw, new Vector2(0, 3.2f), new Vector2(0.3f, 2.85f), 0.06f);
            // köşe kazıkları + ip çevre
            var tops = new List<Vector3>();
            foreach (var c in new[] { new Vector2(-1.25f, -2.25f), new Vector2(1.25f, -2.25f), new Vector2(1.25f, 2.3f), new Vector2(-1.25f, 2.3f) })
                tops.Add(Stake(b, root, yaw, c, 0.55f, 0.06f, true));
            for (int i = 0; i < 4; i++) SaggyRope(b, tops[i] + Vector3.down * 0.05f, tops[(i + 1) % 4] + Vector3.down * 0.05f, 0.08f);
            Vector2 sp = new Vector2(-1.65f, -1.6f);
            s_SignAnchors["CatapultMark"] = SignBoard(b, OnGround(root, yaw, sp), new Vector3(-0.7f, 0, -0.7f), 0.95f, CatapultIcon);
            SaveW(b, "CatapultMark");
        }

        static void CatapultIcon(MeshBuilder b)
        {
            b.Color = Pal.Mix(Pal.Black, Pal.WoodDeep, 0.3f);
            b.Box(new Vector3(0, -0.035f, 0), new Vector3(0.24f, 0.02f, 0.004f));
            b.Extrude(new List<Vector2> { new Vector2(-0.07f, -0.03f), new Vector2(0.07f, -0.03f), new Vector2(0f, 0.03f) }, 0.004f);
            b.Push(); b.Translate(0, 0.03f, 0); b.Rotate(0, 0, -35f); b.Box(new Vector3(0.03f, 0, 0), new Vector3(0.2f, 0.016f, 0.004f)); b.Pop();
            b.Color = Pal.BarrelBlue; b.Box(new Vector3(-0.1f, 0.1f, 0), new Vector3(0.05f, 0.06f, 0.004f));
        }

        // ================================================================== YAKALAMA AĞI (yerel -Z mancınığa bakar)
        const float NetHX = 1.3f, NetHZ = 1.2f, NetFrontY = 1.25f, NetBackY = 1.85f, NetSag = 0.85f, BackstopTop = 2.7f;
        static Vector3 NetPoint(float u, float v) => new Vector3(u * NetHX, Mathf.Lerp(NetFrontY, NetBackY, (v + 1f) * 0.5f) - NetSag * (1f - u * u) * (1f - v * v), v * NetHZ);

        static void CatchNetModels()
        {
            var b = new MeshBuilder(1700) { Jitter = 0.04f };
            Color netC = Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.3f);
            // direkler (arka ikisi yüksek: geri kaçanı tutan duvar)
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
                {
                    float top = sz > 0 ? BackstopTop + 0.1f : NetFrontY + 0.12f;
                    b.Color = GenUtil.Vary(b, Pal.WoodDark, 0.05f);
                    b.Plank(new Vector3(sx * (NetHX + 0.06f), -0.3f, sz * (NetHZ + 0.06f)), new Vector3(sx * (NetHX + 0.06f), top, sz * (NetHZ + 0.06f)), 0.12f, 0.12f, Vector3.forward, 0.015f);
                    b.Color = Pal.WoodDeep; b.Cone(new Vector3(sx * (NetHX + 0.06f), top, sz * (NetHZ + 0.06f)), 0.09f, 0.08f, 4, true, 45f);
                }
            // kenar sırıkları
            b.Color = GenUtil.Vary(b, Pal.Wood, 0.05f);
            foreach (int sz in new[] { -1, 1 }) b.Rod(NetPoint(-1, sz) + new Vector3(-0.06f, 0, 0), NetPoint(1, sz) + new Vector3(0.06f, 0, 0), 0.045f, 6);
            foreach (int sx in new[] { -1, 1 }) b.Rod(NetPoint(sx, -1), NetPoint(sx, 1), 0.04f, 6);
            b.Rod(new Vector3(-NetHX - 0.06f, BackstopTop, NetHZ + 0.06f), new Vector3(NetHX + 0.06f, BackstopTop, NetHZ + 0.06f), 0.04f, 6);
            // ağ ızgarası (sarkık)
            int N = 9;
            b.Color = netC;
            for (int i = 0; i <= N; i++)
            {
                float t = -1f + 2f * i / N;
                for (int k = 0; k < N; k++)
                {
                    float s0 = -1f + 2f * k / N, s1 = -1f + 2f * (k + 1) / N;
                    b.Rod(NetPoint(t, s0), NetPoint(t, s1), 0.014f, 3);
                    b.Rod(NetPoint(s0, t), NetPoint(s1, t), 0.014f, 3);
                }
            }
            // arka duvar ağı (dikey)
            for (int i = 0; i <= N; i++)
            {
                float x = -NetHX + 2f * NetHX * i / N;
                b.Rod(new Vector3(x, NetPoint(x / NetHX, 1f).y, NetHZ + 0.04f), new Vector3(x, BackstopTop, NetHZ + 0.04f), 0.013f, 3);
            }
            for (int r = 1; r <= 3; r++)
            {
                float y = Mathf.Lerp(NetBackY, BackstopTop, r / 4f);
                b.Rod(new Vector3(-NetHX, y, NetHZ + 0.04f), new Vector3(NetHX, y, NetHZ + 0.04f), 0.013f, 3);
            }
            // gergi ipleri (arka direklerden geriye kazıklara)
            foreach (int sx in new[] { -1, 1 })
            {
                Vector3 top = new Vector3(sx * (NetHX + 0.06f), BackstopTop, NetHZ + 0.06f), peg = new Vector3(sx * (NetHX + 0.5f), 0.05f, NetHZ + 1.4f);
                SaggyRope(b, top, peg, 0.05f, 0.014f);
                b.Color = Pal.WoodLight; b.BevelBox(peg + new Vector3(0, 0.05f, 0), new Vector3(0.06f, 0.3f, 0.06f), 0.01f);
            }
            var netInfo = SaveP(b, "CatchNet");

            // çarpışma: ağ yatağı (içbükey yüzey) → CatchNet_Col
            var c = new MeshBuilder(1);
            int CN = 6;
            for (int i = 0; i < CN; i++)
                for (int k = 0; k < CN; k++)
                {
                    float u0 = -1f + 2f * i / CN, u1 = -1f + 2f * (i + 1) / CN, v0 = -1f + 2f * k / CN, v1 = -1f + 2f * (k + 1) / CN;
                    c.DoubleQuad(NetPoint(u0, v0), NetPoint(u0, v1), NetPoint(u1, v1), NetPoint(u1, v0));
                }
            Models.SaveCollider(netInfo, c);
        }

        static void CatchNetMarks()
        {
            Vector3 root = StationAnchors.CatchNetPos; float yaw = StationAnchors.CatchNetYaw;
            var b = new MeshBuilder(1710) { Jitter = 0.03f };
            ChalkPoly(b, root, yaw, new[] { new Vector2(-NetHX, -NetHZ), new Vector2(NetHX, -NetHZ), new Vector2(NetHX, NetHZ), new Vector2(-NetHX, NetHZ) }, true);
            ChalkLine(b, root, yaw, new Vector2(-NetHX, -NetHZ), new Vector2(NetHX, NetHZ));
            ChalkLine(b, root, yaw, new Vector2(NetHX, -NetHZ), new Vector2(-NetHX, NetHZ));
            ChalkCircle(b, root, yaw, Vector2.zero, 0.5f, 12);
            var tops = new List<Vector3>();
            foreach (var c in new[] { new Vector2(-NetHX - 0.06f, -NetHZ - 0.06f), new Vector2(NetHX + 0.06f, -NetHZ - 0.06f), new Vector2(NetHX + 0.06f, NetHZ + 0.06f), new Vector2(-NetHX - 0.06f, NetHZ + 0.06f) })
                tops.Add(Stake(b, root, yaw, c, 0.5f, 0.06f, true));
            for (int i = 0; i < 4; i++) SaggyRope(b, tops[i] + Vector3.down * 0.05f, tops[(i + 1) % 4] + Vector3.down * 0.05f, 0.07f);
            s_SignAnchors["NetMark"] = SignBoard(b, OnGround(root, yaw, new Vector2(-NetHX - 0.5f, -NetHZ - 0.2f)), new Vector3(-0.3f, 0, -1f), 0.95f, CatapultIcon);
            SaveW(b, "NetMark");
        }

        // ================================================================== mancınık parçaları (taşınır; pivot = merkez, uzun eksen X)
        static void CatapultItems()
        {
            CatapultMarks();
            CatchNetMarks();
            // çerçeve demeti: 4 kiriş + halat bağı + aks
            var f = new MeshBuilder(1620) { Jitter = 0.05f };
            for (int i = 0; i < 4; i++)
            {
                f.Color = GenUtil.Vary(f, i % 2 == 0 ? Pal.Wood : Pal.WoodDark, 0.05f);
                float y = (i / 2) * 0.17f, z = (i % 2) * 0.17f - 0.085f;
                f.Plank(new Vector3(-1.0f + f.Rand(-0.08f, 0.08f), y, z), new Vector3(1.0f + f.Rand(-0.08f, 0.08f), y, z), 0.16f, 0.16f, Vector3.up, 0.015f);
            }
            foreach (float x in new[] { -0.6f, 0.6f }) RopeWrap(f, new Vector3(x, 0.085f, 0), Vector3.right, 0.25f, 3);
            f.SetSlot("Metal"); f.Color = Pal.Iron; f.Rod(new Vector3(-0.9f, 0.27f, 0), new Vector3(0.9f, 0.27f, 0), 0.04f, 6);
            f.Color = Pal.MetalDark; f.Box(new Vector3(0.3f, 0.26f, 0.08f), new Vector3(0.22f, 0.06f, 0.12f));
            f.PivotCenter(); SaveI(f, "Item_CatapultFrame");

            // kol: kiriş + sepet
            var a = new MeshBuilder(1621) { Jitter = 0.05f };
            a.Color = GenUtil.Vary(a, Pal.Wood, 0.04f);
            a.Plank(new Vector3(-1.2f, 0, 0), new Vector3(0.9f, 0, 0), 0.17f, 0.17f, Vector3.up, 0.02f);
            a.Color = GenUtil.Vary(a, Pal.WoodLight, 0.04f);
            a.Plank(new Vector3(0.8f, 0, 0), new Vector3(1.25f, 0, 0), 0.14f, 0.14f, Vector3.up, 0.02f);
            RopeWrap(a, new Vector3(-0.3f, 0, 0), Vector3.right, 0.12f, 4);
            a.SetSlot("Metal"); a.Color = Pal.Iron; a.Push(); a.Translate(-0.75f, 0, 0); a.Rotate(90f, 0, 0); a.Cylinder(new Vector3(0, -0.15f, 0), 0.13f, 0.13f, 0.3f, 8); a.Pop();
            a.Push(); a.Translate(1.25f, 0.06f, 0);
            a.Torus(new Vector3(0, 0.3f, 0), 0.38f, 0.024f, 14, 4);
            a.SetSlot("Main");
            for (int i = 0; i < 8; i++) { float ang = i * 45f + 22.5f; a.Color = GenUtil.Vary(a, Pal.WoodLight, 0.06f); a.Plank(GenUtil.Polar(ang, 0.2f, 0f), GenUtil.Polar(ang, 0.39f, 0.32f), 0.08f, 0.03f, GenUtil.Polar(ang, 1f, 0f)); }
            a.Color = Pal.WoodDark; a.Cylinder(new Vector3(0, -0.03f, 0), 0.22f, 0.22f, 0.05f, 8);
            a.Pop();
            a.PivotCenter(); SaveI(a, "Item_CatapultArm");

            // ağ rulosu + iki sırık
            var n = new MeshBuilder(1622) { Jitter = 0.06f };
            n.Color = Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.3f);
            n.Push(); n.Rotate(0, 0, 90f); n.Cylinder(new Vector3(0, -0.7f, 0), 0.2f, 0.2f, 1.4f, 10); n.Pop();
            n.Color = Pal.Mul(Pal.Mix(Pal.Rope, Pal.ClothGreen, 0.3f), 0.8f);
            for (int i = 0; i < 6; i++) { n.Push(); n.Translate(-0.6f + i * 0.24f, 0, 0); n.Rotate(0, 0, 90f); n.Torus(Vector3.zero, 0.2f, 0.012f, 10, 3); n.Pop(); }
            foreach (float x in new[] { -0.45f, 0.45f }) RopeWrap(n, new Vector3(x, 0, 0), Vector3.right, 0.215f, 2);
            n.Color = Pal.Wood; foreach (float z in new[] { -0.25f, 0.25f }) n.Rod(new Vector3(-0.9f, -0.1f, z), new Vector3(0.9f, -0.1f, z), 0.04f, 6);
            n.PivotCenter(); SaveI(n, "Item_CatchNet");
        }

        // ================================================================== PREFAB'LAR (ArtPrefabs.BuildAll çağırır)
        internal static GameObject Child(Transform parent, string name, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; return go;
        }

        internal static GameObject MeshChild(string model, string name, Transform parent, Vector3 pos, bool shadows = true)
        {
            var go = ArtPrefabs.MeshObject(name, Models.Get(model), parent);
            go.transform.localPosition = pos;
            if (!shadows) go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static void SignText(Transform parent, string key, Vector3 rootWorld, float rootYaw)
        {
            if (!s_SignAnchors.TryGetValue(key, out var a)) return;
            Child(parent, "SignText", a.pos, a.rot);
        }

        public static void BuildPrefabs()
        {
            string props = ArtIO.EnvPrefabRoot + "/Props";
            string vis = ArtIO.EnvPrefabRoot + "/Visual";

            // ---- kamp ateşi
            {
                var root = new GameObject("Campfire");
                var bm = Models.Get("Campfire_Base");
                var baseGo = MeshChild("Campfire_Base", "Base", root.transform, Vector3.zero);
                var mc = baseGo.AddComponent<MeshCollider>(); mc.sharedMesh = bm.mesh; mc.convex = true;
                MeshChild("Campfire_Embers", "Embers", root.transform, Vector3.zero, false);
                var fl = Child(root.transform, "Flames", new Vector3(0, 0.06f, 0), Quaternion.identity);
                var fm = MeshChild("Campfire_Flames", "FlameMesh", fl.transform, Vector3.zero, false);
                ParticlePresets.CreateCampfire(fl.transform, ArtMaterials.Get(ParticlePresets.MatSpark), ArtMaterials.Get(ParticlePresets.MatSmoke));
                var l = ArtPrefabs.AddLight(fl.transform, "FireLight", new Vector3(0, 0.7f, 0), LightType.Point, new Color(1f, 0.55f, 0.25f), 3.2f, 10f);
                ArtPrefabs.AddFlicker(l, 0.6f, 9f);
                Child(root.transform, "FuelDropPoint", new Vector3(0, 0.45f, 0), Quaternion.identity);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- oturaklar (BenchSeat + SeatPoint: -Z = bakış)
            foreach (var (name, xs) in new[] { ("LogBench", new[] { -0.42f, 0.42f }), ("SitStump", new[] { 0f }) })
            {
                var go = ArtPrefabs.MeshObject(name, Models.Get(name));
                go.AddComponent<BoxCollider>();
                go.AddComponent<Fener.Gameplay.BenchSeat>();
                for (int i = 0; i < xs.Length; i++)
                {
                    var sp = Child(go.transform, "Seat_" + i, new Vector3(xs[i], 0f, 0.02f), Quaternion.identity);
                    sp.AddComponent<Fener.Gameplay.SeatPoint>().Configure(0.46f, 0.0f, 0.36f, 0.17f);
                }
                ArtPrefabs.SaveEnv(go, props);
            }
            // ---- taşınır görseller
            void Item(string model, System.Action<GameObject> extra)
            {
                var go = ArtPrefabs.MeshObject(model, Models.Get(model));
                extra?.Invoke(go);
                ArtPrefabs.All[model] = ArtIO.SavePrefab(go, vis);
            }
            Item("Item_Branch", go => { go.AddComponent<BoxCollider>(); });
            Item("Item_Firewood", go => { go.AddComponent<BoxCollider>(); });
            Item("Item_PipeShort", go => { var c = go.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = 0.2f; c.height = 1.2f; });
            Item("Item_PipeLong", go =>
            {
                var c = go.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = 0.2f; c.height = 2.5f;
                Child(go.transform, "GripA", new Vector3(0, 0, -0.85f), Quaternion.identity); Child(go.transform, "GripB", new Vector3(0, 0, 0.85f), Quaternion.identity);
            });
            Item("Item_CatapultFrame", go => { go.AddComponent<BoxCollider>(); Child(go.transform, "GripA", new Vector3(-0.7f, 0, 0), Quaternion.identity); Child(go.transform, "GripB", new Vector3(0.7f, 0, 0), Quaternion.identity); });
            Item("Item_CatapultArm", go => { go.AddComponent<BoxCollider>(); Child(go.transform, "GripA", new Vector3(-0.9f, 0, 0), Quaternion.identity); Child(go.transform, "GripB", new Vector3(0.6f, 0, 0), Quaternion.identity); });
            Item("Item_CatchNet", go => { go.AddComponent<BoxCollider>(); Child(go.transform, "GripA", new Vector3(-0.55f, 0, 0), Quaternion.identity); Child(go.transform, "GripB", new Vector3(0.55f, 0, 0), Quaternion.identity); });

            // ---- kit sandığı
            {
                var root = ArtPrefabs.MeshObject("KitCrate", Models.Get("KitCrate"));
                var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, CrateH * 0.5f + 0.02f, 0); bc.size = new Vector3(CrateW + 0.06f, CrateH + 0.05f, CrateD);
                MeshChild("KitCrate_Lid", "Lid", root.transform, new Vector3(0, CrateH, CrateD * 0.5f));
                Child(root.transform, "PartsAnchor", new Vector3(0, 0.25f, 0), Quaternion.identity);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- büyük depo
            {
                var root = ArtPrefabs.MeshObject("FuelDepot", Models.Get("FuelDepot"));
                var bc = root.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.85f, 0); bc.size = new Vector3(1.45f, 1.7f, 2.95f);
                var fc = root.AddComponent<BoxCollider>(); fc.center = new Vector3(DepotFunnelMouth.x, DepotFunnelMouth.y * 0.5f, DepotFunnelMouth.z); fc.size = new Vector3(0.5f, DepotFunnelMouth.y, 0.5f);
                MeshChild("FuelDepot_LevelFill", "LevelFill", root.transform, DepotLevelBottom, false);
                var nd = MeshChild("FuelDepot_GaugeNeedle", "GaugeNeedle", root.transform, DepotGaugeCenter + new Vector3(0, 0, -0.03f), false);
                nd.transform.localRotation = Quaternion.Euler(0, 0, -90f); // boş (-90) … dolu (+90)
                Child(root.transform, "FunnelPoint", DepotFunnelMouth, Quaternion.identity);
                Child(root.transform, "Outlet", DepotOutlet, Quaternion.identity);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- boru kazık noktaları (kök = parçanın ortası zeminde, yaw 0; dünyaya bağlı mesh)
            for (int k = 0; k < StationAnchors.PipeSegments; k++)
            {
                string id = (k + 1).ToString();
                var root = new GameObject("PipeInstall_" + id);
                var empty = MeshChild("PipeMark_" + id, "Empty", root.transform, Vector3.zero);
                SignText(empty.transform, "PipeMark_" + id, StationAnchors.PipeStake(k), 0f);
                var inst = MeshChild("PipeSeg_" + id, "Installed", root.transform, Vector3.zero);
                inst.AddComponent<MeshCollider>().sharedMesh = Models.Get("PipeSeg_" + id).collider;
                var fuel = MeshChild("PipeSeg_" + id + "_Fuel", "Fuel", inst.transform, Vector3.zero, false);
                fuel.SetActive(false);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- mancınık kurulum noktası
            {
                var root = new GameObject("CatapultInstall");
                var empty = MeshChild("CatapultMark", "Empty", root.transform, Vector3.zero);
                SignText(empty.transform, "CatapultMark", StationAnchors.CatapultPos, StationAnchors.CatapultYaw);
                var inst = Child(root.transform, "Installed", Vector3.zero, Quaternion.identity);
                var frame = MeshChild("Catapult_Frame", "Frame", inst.transform, Vector3.zero);
                var fb = frame.AddComponent<BoxCollider>(); fb.center = new Vector3(0, 1.0f, 0); fb.size = new Vector3(2.1f, 2.0f, 3.8f);
                var arm = MeshChild("Catapult_Arm", "Arm", inst.transform, CatAxle);
                Child(arm.transform, "BarrelSeat", ArmBasket + ArmUp * 0.15f, Quaternion.LookRotation(ArmDir, ArmUp));
                MeshChild("Catapult_AimWheel", "AimWheel", inst.transform, CatWheelHub);
                Child(inst.transform, "LaunchDir", CatAxle + new Vector3(0, 0.6f, 0.4f), Quaternion.Euler(-40f, 0, 0));
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            // ---- yakalama ağı kurulum noktası
            {
                var root = new GameObject("CatchNetInstall");
                var empty = MeshChild("NetMark", "Empty", root.transform, Vector3.zero);
                SignText(empty.transform, "NetMark", StationAnchors.CatchNetPos, StationAnchors.CatchNetYaw);
                var inst = MeshChild("CatchNet", "Installed", root.transform, Vector3.zero);
                var bed = Child(inst.transform, "NetBed", Vector3.zero, Quaternion.identity);
                bed.AddComponent<MeshCollider>().sharedMesh = Models.Get("CatchNet").collider;
                var back = Child(inst.transform, "Backstop", new Vector3(0, (NetBackY + BackstopTop) * 0.5f - 0.3f, NetHZ + 0.06f), Quaternion.identity);
                var bbc = back.AddComponent<BoxCollider>(); bbc.size = new Vector3(NetHX * 2f + 0.2f, BackstopTop - NetBackY + 1.2f, 0.15f);
                Child(inst.transform, "LandingPoint", NetPoint(0, 0) + Vector3.up * 0.35f, Quaternion.identity);
                inst.SetActive(false);
                ArtPrefabs.SaveEnv(root, props);
            }
            SkewerGen.BuildPrefabs(); // [easter egg] SkewerBasket, Item_SkewerFish, Item_SkewerSucuk
        }
    }
}
