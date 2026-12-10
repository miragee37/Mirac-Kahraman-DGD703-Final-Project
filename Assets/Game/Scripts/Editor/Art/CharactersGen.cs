// Bekçi karakteri (ayrık parçalar): gövde (tulum = boyanabilir submesh 0, çizgili kazak = submesh 1), kafa (ten = submesh 0,
// detaylar = submesh 1), ağız (Y ölçeği ile açılır), eldivenler, botlar ve 8 şapka. Ölçüler PlayerModelInfo ile uyumlu.
using System.Collections.Generic;
using Fener.Visual;
using UnityEngine;

namespace Fener.EditorTools.Art
{
    public static class CharactersGen
    {
        public static void Build()
        {
            Body();
            Head();
            Mouth();
            Hand("Player_HandL", -1);
            Hand("Player_HandR", 1);
            Foot("Player_FootL", -1);
            Foot("Player_FootR", 1);
            Hats();
        }

        static ModelInfo Save(MeshBuilder b, string name) => Models.Save(b, name, "Characters");

        // Gövde yüzeyi yarıçapı (yüksekliğe göre)
        static readonly Vector2[] BodyProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.22f, 0.0f), new Vector2(0.3f, 0.06f), new Vector2(0.335f, 0.18f), new Vector2(0.345f, 0.32f),
            new Vector2(0.34f, 0.46f), new Vector2(0.325f, 0.58f), new Vector2(0.3f, 0.68f), new Vector2(0.26f, 0.77f), new Vector2(0.19f, 0.85f),
            new Vector2(0.1f, 0.895f), new Vector2(0f, 0.9f)
        };

        static float BodyR(float y)
        {
            for (int i = 0; i < BodyProfile.Length - 1; i++)
                if (y >= BodyProfile[i].y && y <= BodyProfile[i + 1].y)
                    return Mathf.Lerp(BodyProfile[i].x, BodyProfile[i + 1].x, Mathf.InverseLerp(BodyProfile[i].y, BodyProfile[i + 1].y, y));
            return 0f;
        }

        static void Body()
        {
            var b = new MeshBuilder(1001) { Jitter = 0.02f };
            const int sides = 14;
            const float waist = 0.5f;
            // alt: tulum
            var lower = new List<Vector2>();
            foreach (var p in BodyProfile) if (p.y <= waist) lower.Add(p);
            lower.Add(new Vector2(BodyR(waist), waist));
            b.SetSlot("Overalls");
            b.Color = Color.white;
            b.Lathe(lower, sides);
            // üst: çizgili kazak (kırmızı-krem)
            var upper = new List<Vector2> { new Vector2(BodyR(waist) - 0.002f, waist) };
            float[] ys = { 0.56f, 0.62f, 0.68f, 0.74f, 0.8f, 0.85f, 0.895f };
            foreach (var y in ys) upper.Add(new Vector2(BodyR(y), y));
            upper.Add(new Vector2(0f, 0.9f));
            b.SetSlot("Main");
            b.Lathe(upper, sides, 0, s => s % 2 == 0 ? Pal.Cream : Pal.ClothBlue);
            // yaka
            b.Color = Pal.Cream;
            b.Tube(new Vector3(0, 0.86f, 0), 0.17f, 0.15f, 0.12f, 0.12f, 0.06f, sides);

            // tulum göğüslüğü (ön, +Z)
            b.SetSlot("Overalls");
            b.Color = Color.white;
            float bibTop = 0.74f;
            int bs = 5;
            for (int i = 0; i < bs; i++)
            {
                float y0 = waist - 0.04f + i * (bibTop - waist + 0.04f) / bs, y1 = y0 + (bibTop - waist + 0.04f) / bs;
                float r0 = BodyR(y0) + 0.012f, r1 = BodyR(y1) + 0.012f;
                float halfA = 34f;
                GenUtil.Sector(b, r0 - 0.03f, r0, 90f - halfA, 90f + halfA, y0, y1, 4);
                _ = r1;
            }
            // cep
            b.Color = new Color(0.82f, 0.82f, 0.85f);
            b.Push(); b.TRS(new Vector3(0, 0.62f, BodyR(0.62f) + 0.01f), Quaternion.Euler(-12f, 0, 0), Vector3.one);
            b.BevelBox(Vector3.zero, new Vector3(0.16f, 0.11f, 0.02f), 0.01f);
            b.Pop();
            // yama (dizde değil, yanda)
            b.Color = new Color(1f, 0.88f, 0.7f);
            b.Push(); b.TRS(GenUtil.Polar(200f, BodyR(0.25f) + 0.005f, 0.25f), Quaternion.LookRotation(GenUtil.Polar(200f, 1f, 0f)) * Quaternion.Euler(0, 0, 12f), Vector3.one);
            b.Box(Vector3.zero, new Vector3(0.11f, 0.1f, 0.012f));
            b.Pop();
            // askılar
            b.Color = Color.white;
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new List<Vector3>();
                for (int k = 0; k <= 8; k++)
                {
                    float t = k / 8f;
                    float y = Mathf.Lerp(bibTop - 0.01f, 0.86f, Mathf.Sin(t * Mathf.PI * 0.5f));
                    float ang = Mathf.Lerp(90f - s * 20f, 270f + s * 22f, t);
                    if (t > 0.5f) y = Mathf.Lerp(0.88f, 0.55f, (t - 0.5f) * 2f);
                    float rr = BodyR(Mathf.Min(y, 0.85f)) + 0.012f;
                    pts.Add(GenUtil.Polar(ang, rr, y));
                }
                for (int k = 0; k < pts.Count - 1; k++)
                    b.Plank(pts[k], pts[k + 1], 0.055f, 0.018f, pts[k].normalized + Vector3.up * 0.2f);
            }
            // düğmeler
            b.SetSlot("Main");
            b.Color = Pal.Brass;
            for (int s = -1; s <= 1; s += 2)
                b.Sphere(GenUtil.Polar(90f - s * 20f, BodyR(bibTop) + 0.025f, bibTop - 0.02f), 0.022f, 6, 3);
            // kemer tokası hissi: belde dikiş
            b.SetSlot("Overalls");
            b.Color = new Color(0.75f, 0.75f, 0.8f);
            b.Tube(new Vector3(0, waist - 0.035f, 0), BodyR(waist - 0.03f) + 0.008f, BodyR(waist) + 0.008f, BodyR(waist - 0.03f) - 0.01f, BodyR(waist) - 0.01f, 0.03f, sides);
            Save(b, "Player_Body");
        }

        // Kafa elipsoidi: merkez (0, 0.3, 0), yarıçap (0.31, 0.3, 0.29)
        static readonly Vector3 HeadC = new Vector3(0, 0.3f, 0);
        static readonly Vector3 HeadR = new Vector3(0.31f, 0.3f, 0.29f);

        static Vector3 HeadSurface(float azimuthDeg, float elevDeg, float extra = 0f)
        {
            float az = azimuthDeg * Mathf.Deg2Rad, el = elevDeg * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
            return HeadC + Vector3.Scale(d, HeadR) + d * extra;
        }

        static void Head()
        {
            var b = new MeshBuilder(1002) { Jitter = 0.015f };
            b.SetSlot("Skin");
            b.Color = Color.white;
            b.Icosphere(HeadC, HeadR, 2);
            // burun
            b.Color = new Color(1f, 0.86f, 0.84f);
            b.Icosphere(HeadSurface(0f, -8f, 0.01f), new Vector3(0.065f, 0.055f, 0.06f), 1);
            // kulaklar
            b.Color = new Color(1f, 0.93f, 0.9f);
            for (int s = -1; s <= 1; s += 2)
                b.Icosphere(HeadSurface(s * 90f, 2f, -0.01f), new Vector3(0.035f, 0.07f, 0.055f), 1);
            // detaylar
            b.SetSlot("Main");
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 eye = HeadSurface(s * 21f, 8f, -0.005f);
                Vector3 n = (eye - HeadC).normalized;
                Quaternion q = Quaternion.LookRotation(n, Vector3.up);
                b.Push(); b.TRS(eye, q, Vector3.one);
                b.Color = Pal.White;
                b.Icosphere(Vector3.zero, new Vector3(0.075f, 0.092f, 0.04f), 1);
                b.Color = Pal.Black;
                b.Icosphere(new Vector3(-s * 0.016f, -0.008f, 0.03f), new Vector3(0.042f, 0.052f, 0.022f), 1);
                b.Color = Pal.White;
                b.Icosphere(new Vector3(-s * 0.002f + 0.012f, 0.018f, 0.048f), new Vector3(0.014f, 0.016f, 0.008f), 0);
                b.Pop();
                // kaşlar
                Vector3 brow = HeadSurface(s * 22f, 25f, 0.005f);
                b.Color = Pal.WoodDeep;
                b.Push(); b.TRS(brow, Quaternion.LookRotation((brow - HeadC).normalized, Vector3.up) * Quaternion.Euler(0, 0, -s * 10f), Vector3.one);
                b.BevelBox(Vector3.zero, new Vector3(0.085f, 0.022f, 0.02f), 0.008f);
                b.Pop();
                // yanaklar
                b.Color = Pal.Blush;
                Vector3 cheek = HeadSurface(s * 38f, -12f, -0.008f);
                b.Push(); b.TRS(cheek, Quaternion.LookRotation((cheek - HeadC).normalized, Vector3.up), Vector3.one);
                b.Icosphere(Vector3.zero, new Vector3(0.05f, 0.03f, 0.012f), 1);
                b.Pop();
            }
            // saç: arkada ve yanlarda kahverengi tutamlar + önde perçem
            b.Color = Pal.WoodDark;
            for (int i = 0; i < 9; i++)
            {
                float az = 110f + i * 17.5f;
                Vector3 p = HeadSurface(az, 18f, -0.02f);
                b.Icosphere(p, new Vector3(0.09f, 0.11f, 0.08f), 1, d => 1f + (Mathf.PerlinNoise(d.x * 3 + i, d.y * 3) - 0.5f) * 0.3f);
            }
            for (int s = -1; s <= 1; s += 2)
                b.Icosphere(HeadSurface(s * 78f, 20f, -0.015f), new Vector3(0.05f, 0.09f, 0.06f), 1);
            Vector3 tuft = HeadSurface(10f, 62f, 0.0f);
            b.Push(); b.Translate(tuft); b.Rotate(-25f, 0, 15f);
            b.Cone(Vector3.zero, 0.05f, 0.12f, 5);
            b.Pop();
            Save(b, "Player_Head");
        }

        static void Mouth()
        {
            // pivot = ağız merkezi; +Z'ye bakar
            var b = new MeshBuilder(1003) { Jitter = 0.01f };
            b.Rotate(20f, 0, 0); // kafa yüzeyine uyması için hafif aşağı bakar
            b.Color = Pal.Mix(Pal.ClothRed, Pal.Black, 0.55f);
            b.Icosphere(Vector3.zero, new Vector3(0.075f, 0.055f, 0.022f), 1);
            b.Color = Pal.Blush;
            b.Icosphere(new Vector3(0, -0.025f, 0.012f), new Vector3(0.045f, 0.022f, 0.012f), 1);
            b.Color = Pal.White;
            b.Box(new Vector3(0, 0.038f, 0.015f), new Vector3(0.07f, 0.016f, 0.01f));
            Save(b, "Player_Mouth");
        }

        static void Hand(string name, int side)
        {
            var b = new MeshBuilder(1004 + side) { Jitter = 0.02f };
            Color glove = Pal.Mix(Pal.Gold, Pal.Wood, 0.35f);
            b.Color = glove;
            b.Icosphere(Vector3.zero, new Vector3(0.085f, 0.1f, 0.07f), 1);
            // başparmak (içe = -side X, öne +Z)
            b.Icosphere(new Vector3(-side * 0.065f, 0.02f, 0.035f), new Vector3(0.035f, 0.05f, 0.035f), 1);
            // manşet
            b.Color = Pal.Mul(glove, 0.8f);
            b.Push(); b.Translate(0, 0.08f, 0);
            b.Cylinder(Vector3.zero, 0.07f, 0.075f, 0.05f, 8);
            b.Pop();
            b.Color = Pal.Mul(glove, 0.7f);
            b.Box(new Vector3(0, -0.02f, 0.066f), new Vector3(0.09f, 0.01f, 0.01f));
            Save(b, name);
        }

        static void Foot(string name, int side)
        {
            var b = new MeshBuilder(1006 + side) { Jitter = 0.02f };
            Color boot = Pal.Mix(Pal.ClothGreen, Pal.PineDark, 0.5f);
            // taban
            b.Color = Pal.WoodDeep;
            b.BevelBox(new Vector3(0, 0.02f, 0.03f), new Vector3(0.17f, 0.04f, 0.3f), 0.015f);
            // gövde + burun
            b.Color = boot;
            b.Icosphere(new Vector3(0, 0.08f, 0.08f), new Vector3(0.085f, 0.06f, 0.1f), 1);
            b.Cylinder(new Vector3(0, 0.04f, -0.04f), 0.08f, 0.075f, 0.16f, 8);
            b.Color = Pal.Mul(boot, 0.75f);
            b.Tube(new Vector3(0, 0.17f, -0.04f), 0.085f, 0.09f, 0.06f, 0.065f, 0.04f, 8);
            b.Color = Pal.Cream;
            b.Box(new Vector3(side * 0.05f, 0.1f, 0.02f), new Vector3(0.01f, 0.02f, 0.1f));
            Save(b, name);
        }

        // ------------------------------------------------------------------ şapkalar (pivot = alt-orta, y=0 kafa halkası r≈0.28)
        static void Hats()
        {
            HatCap(); HatBeanie(); HatCowboy(); HatPirate(); HatBunny(); HatCone(); HatCaptain(); HatTop();
        }

        static void SaveHat(MeshBuilder b, string key) => Models.Save(b, "Hat_" + key, "Characters/Hats");

        static List<Vector2> Dome(float r0, float h, float y0 = 0f, int steps = 6, float squash = 1f)
        {
            var p = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.PI * 0.5f * i / steps;
                p.Add(new Vector2(Mathf.Cos(a) * r0, y0 + Mathf.Sin(a) * h * squash));
            }
            p[p.Count - 1] = new Vector2(0f, y0 + h * squash);
            return p;
        }

        static void HatCap()
        {
            var b = new MeshBuilder(1101) { Jitter = 0.03f };
            Color tweed = Pal.Mix(Pal.WoodGrey, Pal.Wood, 0.35f);
            b.Color = tweed;
            var prof = new List<Vector2> { new Vector2(0f, -0.02f), new Vector2(0.3f, -0.02f) };
            prof.AddRange(Dome(0.31f, 0.14f, 0f, 5));
            b.Push(); b.Translate(0, 0, 0.02f); b.Scale(new Vector3(1f, 1f, 1.08f));
            b.Lathe(prof, 14, 0, s => GenUtil.Vary(b, tweed, 0.04f));
            b.Pop();
            // siper (ön)
            b.Color = Pal.Mul(tweed, 0.85f);
            var visor = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; visor.Add(new Vector2(Mathf.Cos(a) * 0.24f, Mathf.Sin(a) * 0.16f)); }
            b.Push(); b.Translate(0, 0.03f, 0.25f); b.Rotate(80f, 0, 0); b.Extrude(visor, 0.025f); b.Pop();
            b.Color = Pal.Mul(tweed, 0.7f);
            b.Sphere(new Vector3(0, 0.145f, 0.03f), 0.025f, 6, 3);
            SaveHat(b, "Cap");
        }

        static void HatBeanie()
        {
            var b = new MeshBuilder(1102) { Jitter = 0.03f };
            var prof = Dome(0.305f, 0.3f, 0.04f, 7);
            prof.Insert(0, new Vector2(0f, 0.04f));
            b.Lathe(prof, 14, 0, s => s % 2 == 0 ? Pal.ClothRed : Pal.Mul(Pal.ClothRed, 0.88f));
            // kıvrık manşet
            b.Color = Pal.Cream;
            b.Tube(new Vector3(0, -0.04f, 0), 0.32f, 0.32f, 0.27f, 0.27f, 0.1f, 14);
            b.Color = Pal.ClothRed;
            b.Tube(new Vector3(0, 0.0f, 0), 0.323f, 0.323f, 0.3f, 0.3f, 0.025f, 14);
            // ponpon
            b.Color = Pal.Cream;
            b.Icosphere(new Vector3(0, 0.38f, 0), Vector3.one * 0.085f, 1, d => 1f + (Mathf.PerlinNoise(d.x * 5, d.z * 5) - 0.5f) * 0.4f);
            SaveHat(b, "Beanie");
        }

        static void HatCowboy()
        {
            var b = new MeshBuilder(1103) { Jitter = 0.03f };
            Color leather = Pal.Mix(Pal.Wood, Pal.WoodDark, 0.4f);
            // kıvrık geniş kenar (elle)
            int n = 20;
            float rIn = 0.26f, rOut = 0.58f;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 360f / n, a1 = (i + 1) * 360f / n;
                float Curl(float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad); return 0.13f * c * c; }
                Vector3 i0 = GenUtil.Polar(a0, rIn, 0.04f), i1 = GenUtil.Polar(a1, rIn, 0.04f);
                Vector3 o0 = GenUtil.Polar(a0, rOut, 0.03f + Curl(a0)), o1 = GenUtil.Polar(a1, rOut, 0.03f + Curl(a1));
                Vector3 m0 = (i0 + o0) * 0.5f + Vector3.down * 0.01f, m1 = (i1 + o1) * 0.5f + Vector3.down * 0.01f;
                b.Color = GenUtil.Vary(b, leather, 0.03f);
                b.QuadOut(i0, i1, m1, m0, Vector3.up); b.QuadOut(m0, m1, o1, o0, Vector3.up);
                b.QuadOut(i0, m0, m1, i1, Vector3.down); b.QuadOut(m0, o0, o1, m1, Vector3.down);
                b.Color = Pal.Mul(leather, 0.8f);
                b.QuadOut(o0, o1, o1 + Vector3.down * 0.02f, o0 + Vector3.down * 0.02f, GenUtil.Polar((a0 + a1) * 0.5f, 1, 0));
            }
            // tepe (ortası çukur)
            b.Color = leather;
            var crown = new List<Vector2> { new Vector2(0.27f, 0.02f), new Vector2(0.255f, 0.18f), new Vector2(0.24f, 0.3f), new Vector2(0.2f, 0.33f), new Vector2(0.1f, 0.3f), new Vector2(0f, 0.27f) };
            crown.Insert(0, new Vector2(0f, 0.02f));
            b.Push(); b.Scale(new Vector3(1f, 1f, 1.15f));
            b.Lathe(crown, 14);
            b.Color = Pal.WoodDeep;
            b.Tube(new Vector3(0, 0.04f, 0), 0.275f, 0.27f, 0.25f, 0.25f, 0.06f, 14);
            b.Pop();
            b.Color = Pal.Gold;
            b.Sphere(new Vector3(0.25f, 0.07f, 0.12f), 0.02f, 5, 3);
            SaveHat(b, "Cowboy");
        }

        static void HatPirate()
        {
            var b = new MeshBuilder(1104) { Jitter = 0.03f };
            Color black = Pal.Mix(Pal.Black, Pal.ClothBlue, 0.15f);
            b.Color = black;
            var dome = Dome(0.3f, 0.2f, 0.0f, 5);
            dome.Insert(0, new Vector2(0f, 0f));
            b.Lathe(dome, 14);
            // iki kalkık kanat (ön/arka)
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = new List<Vector2>();
                for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10f; wing.Add(new Vector2(Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.3f)); }
                b.Color = black;
                b.Push(); b.Translate(0, 0.0f, s * 0.2f); b.Rotate(-s * 12f, 0, 0);
                b.Extrude(wing, 0.035f);
                b.Color = Pal.Gold;
                // altın kenar
                for (int i = 0; i < 10; i++)
                {
                    Vector3 p0 = new Vector3(wing[i].x, wing[i].y, s * 0.0f), p1 = new Vector3(wing[i + 1].x, wing[i + 1].y, 0f);
                    b.Plank(p0, p1, 0.04f, 0.022f, Vector3.forward);
                }
                b.Pop();
            }
            // kafatası + kemikler (ön)
            b.Push(); b.Translate(0, 0.14f, 0.24f); b.Rotate(-12f, 0, 0);
            b.Color = Pal.White;
            b.Icosphere(new Vector3(0, 0.02f, 0.01f), new Vector3(0.05f, 0.045f, 0.02f), 1);
            b.Box(new Vector3(0, -0.025f, 0.012f), new Vector3(0.05f, 0.03f, 0.02f));
            b.Push(); b.Rotate(0, 0, 35f); b.Box(new Vector3(0, -0.01f, 0.005f), new Vector3(0.16f, 0.018f, 0.012f)); b.Pop();
            b.Push(); b.Rotate(0, 0, -35f); b.Box(new Vector3(0, -0.01f, 0.005f), new Vector3(0.16f, 0.018f, 0.012f)); b.Pop();
            b.Color = Pal.Black;
            b.Box(new Vector3(-0.018f, 0.025f, 0.03f), new Vector3(0.02f, 0.018f, 0.005f));
            b.Box(new Vector3(0.018f, 0.025f, 0.03f), new Vector3(0.02f, 0.018f, 0.005f));
            b.Pop();
            // tüy
            b.Color = Pal.ClothRed;
            b.Push(); b.Translate(-0.22f, 0.2f, 0.0f); b.Rotate(0, 0, 35f);
            b.Icosphere(new Vector3(0, 0.12f, 0), new Vector3(0.04f, 0.16f, 0.015f), 1);
            b.Pop();
            SaveHat(b, "Pirate");
        }

        static void HatBunny()
        {
            var b = new MeshBuilder(1105) { Jitter = 0.03f };
            // taç bandı (kafa üstünden geçen kemer)
            b.Color = Pal.ClothRed;
            b.Push(); b.Translate(0, -0.1f, 0); b.Rotate(-90f, 0, 0);
            b.Torus(Vector3.zero, 0.285f, 0.022f, 14, 4, 180f);
            b.Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                b.Push(); b.Translate(s * 0.12f, 0.2f, 0); b.Rotate(0, 0, -s * (s < 0 ? 12f : 28f));
                if (s > 0) { b.Translate(0, 0.25f, 0); b.Rotate(0, 0, -35f); b.Translate(0, -0.25f, 0); }
                b.Color = Pal.White;
                b.Icosphere(new Vector3(0, 0.25f, 0), new Vector3(0.075f, 0.26f, 0.04f), 1);
                b.Color = Pal.Blush;
                b.Icosphere(new Vector3(0, 0.24f, 0.022f), new Vector3(0.045f, 0.2f, 0.022f), 1);
                b.Pop();
            }
            SaveHat(b, "BunnyEars");
        }

        static void HatCone()
        {
            var b = new MeshBuilder(1106) { Jitter = 0.02f };
            Color orange = new Color(1f, 0.45f, 0.1f);
            b.Color = Pal.Black;
            b.BevelBox(new Vector3(0, 0.015f, 0), new Vector3(0.62f, 0.04f, 0.62f), 0.02f);
            var prof = new List<Vector2> { new Vector2(0f, 0.035f), new Vector2(0.27f, 0.035f), new Vector2(0.22f, 0.15f), new Vector2(0.18f, 0.25f), new Vector2(0.14f, 0.35f), new Vector2(0.1f, 0.45f), new Vector2(0.06f, 0.55f), new Vector2(0.045f, 0.58f), new Vector2(0f, 0.58f) };
            b.Lathe(prof, 14, 0, s => (s == 2 || s == 4) ? Pal.White : orange);
            SaveHat(b, "TrafficCone");
        }

        static void HatCaptain()
        {
            var b = new MeshBuilder(1107) { Jitter = 0.02f };
            Color navy = Pal.Mix(Pal.ClothBlue, Pal.Black, 0.5f);
            b.Color = navy;
            b.Tube(new Vector3(0, -0.02f, 0), 0.3f, 0.31f, 0.27f, 0.28f, 0.1f, 16);
            b.Color = Pal.Gold;
            b.Tube(new Vector3(0, 0.03f, 0), 0.315f, 0.315f, 0.29f, 0.29f, 0.025f, 16);
            b.Color = Pal.White;
            var top = new List<Vector2> { new Vector2(0.31f, 0.08f), new Vector2(0.37f, 0.16f), new Vector2(0.38f, 0.19f), new Vector2(0.3f, 0.22f), new Vector2(0f, 0.23f) };
            top.Insert(0, new Vector2(0f, 0.08f));
            b.Push(); b.Translate(0, 0, -0.02f);
            b.Lathe(top, 16);
            b.Pop();
            // siper (siyah, parlak)
            b.SetSlot("Glossy");
            b.Color = Pal.Black;
            var visor = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.PI * i / 8f; visor.Add(new Vector2(Mathf.Cos(a) * 0.25f, Mathf.Sin(a) * 0.15f)); }
            b.Push(); b.Translate(0, 0.0f, 0.24f); b.Rotate(70f, 0, 0); b.Extrude(visor, 0.02f); b.Pop();
            // çapa rozeti
            b.SetSlot("Metal");
            b.Color = Pal.Gold;
            b.Push(); b.Translate(0, 0.14f, 0.3f); b.Rotate(-20f, 0, 0);
            b.Box(new Vector3(0, 0, 0), new Vector3(0.015f, 0.07f, 0.01f));
            b.Box(new Vector3(0, 0.02f, 0), new Vector3(0.05f, 0.012f, 0.01f));
            b.Torus(new Vector3(0, -0.03f, 0), 0.025f, 0.006f, 8, 3, 180f);
            b.Pop();
            b.Rod(new Vector3(-0.22f, 0.02f, 0.2f), new Vector3(0.22f, 0.02f, 0.2f), 0.008f, 4);
            SaveHat(b, "Captain");
        }

        static void HatTop()
        {
            var b = new MeshBuilder(1108) { Jitter = 0.02f };
            Color black = Pal.Mix(Pal.Black, Pal.ClothBlue, 0.1f);
            // kıvrık kenar
            int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * 360f / n, a1 = (i + 1) * 360f / n;
                float Curl(float a) { float c = Mathf.Cos(a * Mathf.Deg2Rad); return 0.05f * c * c; }
                Vector3 i0 = GenUtil.Polar(a0, 0.25f, 0.02f), i1 = GenUtil.Polar(a1, 0.25f, 0.02f);
                Vector3 o0 = GenUtil.Polar(a0, 0.42f, 0.02f + Curl(a0)), o1 = GenUtil.Polar(a1, 0.42f, 0.02f + Curl(a1));
                b.Color = black;
                b.QuadOut(i0, i1, o1, o0, Vector3.up);
                b.QuadOut(i0 + Vector3.down * 0.02f, o0 + Vector3.down * 0.02f, o1 + Vector3.down * 0.02f, i1 + Vector3.down * 0.02f, Vector3.down);
                b.QuadOut(o0, o1, o1 + Vector3.down * 0.02f, o0 + Vector3.down * 0.02f, GenUtil.Polar((a0 + a1) * 0.5f, 1, 0));
            }
            b.Push(); b.Scale(new Vector3(1f, 1f, 1.1f));
            b.Color = black;
            b.Cylinder(new Vector3(0, 0.0f, 0), 0.26f, 0.28f, 0.52f, 16);
            b.Color = Pal.ClothRed;
            b.Tube(new Vector3(0, 0.03f, 0), 0.268f, 0.27f, 0.25f, 0.25f, 0.08f, 16);
            b.Pop();
            b.Color = Pal.White;
            b.Push(); b.Translate(0.24f, 0.08f, 0.12f); b.Rotate(0, 30f, 0); b.Box(Vector3.zero, new Vector3(0.02f, 0.07f, 0.06f)); b.Pop();
            SaveHat(b, "TopHat");
        }
    }
}
