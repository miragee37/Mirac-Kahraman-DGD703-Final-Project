// Üretilen mesh'lerden prefab'lar: çevre (çarpışmalı, layer 12), ışın rig'i, deniz, parçacık efektleri, ışık rig'i ve
// görsel rig'ler (oyuncu/yaratık/şapka/eşya — ağ bileşeni yok, sadece görsel; oynanış agent'ı kendi prefab'ına ekler).
using System.Collections.Generic;
using Fener.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools.Art
{
    public static class ArtPrefabs
    {
        public const int EnvLayer = 12;
        public const int WaterLayer = 11;
        public static readonly Dictionary<string, GameObject> All = new Dictionary<string, GameObject>();
        static string VisualRoot => ArtIO.EnvPrefabRoot + "/Visual";
        static string FxRoot => ArtIO.EnvPrefabRoot + "/FX";

        enum Col { None, Mesh, Box, Capsule, Convex, CustomMesh }

        internal static GameObject MeshObject(string name, ModelInfo m, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = Models.MaterialsFor(m);
            return go;
        }

        static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }

        internal static GameObject SaveEnv(GameObject go, string folder = null)
        {
            SetLayer(go, EnvLayer);
            var p = ArtIO.SavePrefab(go, folder ?? ArtIO.EnvPrefabRoot);
            All[p.name] = p;
            return p;
        }

        static GameObject Env(string model, Col col, string prefabName = null, string folder = null)
        {
            var m = Models.Get(model);
            var go = MeshObject(prefabName ?? model, m);
            switch (col)
            {
                case Col.Mesh: go.AddComponent<MeshCollider>().sharedMesh = m.collider != null ? m.collider : m.mesh; break;
                case Col.Convex: { var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m.mesh; mc.convex = true; break; }
                case Col.Box: go.AddComponent<BoxCollider>(); break;
            }
            return go;
        }

        internal static Light AddLight(Transform parent, string name, Vector3 pos, LightType type, Color color, float intensity, float range, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = type; l.color = color; l.intensity = intensity; l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        internal static void AddFlicker(Light l, float min, float speed)
        {
            var f = l.gameObject.AddComponent<Flicker>();
            f.EditorSetup(l, null, min, speed);
        }

        public static Mesh BuildBeamCone()
        {
            // +Z boyunca açık koni, uzunluk 1, uç yarıçapı 1; UV.y = mesafe; yumuşak normaller
            int sides = 28, segs = 10;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int s = 0; s <= segs; s++)
            {
                float z = s / (float)segs;
                float r = Mathf.Lerp(0.03f, 1f, z);
                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z));
                    n.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -0.97f / 1f * 0.05f).normalized);
                    uv.Add(new Vector2(i / (float)sides, z));
                }
            }
            for (int s = 0; s < segs; s++)
                for (int i = 0; i < sides; i++)
                {
                    int a = s * (sides + 1) + i, b = a + 1, c = a + sides + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { name = "Beam_Cone" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            m = ArtIO.SaveMesh(m, "Environment");
            Models.All["Beam_Cone"] = new ModelInfo { name = "Beam_Cone", category = "Environment", mesh = m, slots = new List<string> { "Beam" } };
            return m;
        }

        public static void BuildAll()
        {
            All.Clear();
            ArtIO.EnsureFolder(ArtIO.EnvPrefabRoot);
            BuildBeamCone();

            // --- Arazi + deniz
            {
                var go = Env("Terrain_Island", Col.Mesh, "IslandTerrain");
                SaveEnv(go);
                var water = new GameObject("Sea");
                MeshObject("Water_Near", Models.Get("Water_Near"), water.transform).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                MeshObject("Water_Far", Models.Get("Water_Far"), water.transform).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                water.AddComponent<WaterSurface>();
                SetLayer(water, WaterLayer);
                All["Sea"] = ArtIO.SavePrefab(water, ArtIO.EnvPrefabRoot);
            }

            // --- Binalar
            {
                var lh = Env("Lighthouse", Col.Mesh);
                lh.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                AddLight(lh.transform, "InteriorLight_Low", new Vector3(0, 3.5f, 0), LightType.Point, new Color(1f, 0.75f, 0.45f), 2.2f, 7f);
                AddLight(lh.transform, "InteriorLight_High", new Vector3(0, 14f, 0), LightType.Point, new Color(1f, 0.75f, 0.45f), 2.2f, 8f);
                AddLight(lh.transform, "DoorLight", new Vector3(0, 3.2f, -5.2f), LightType.Point, new Color(1f, 0.7f, 0.4f), 1.5f, 6f);
                SaveEnv(lh);
            }
            {
                var cabin = Env("Cabin", Col.Mesh);
                var l1 = AddLight(cabin.transform, "InteriorLight", new Vector3(0, 2.8f, 0.3f), LightType.Point, new Color(0.95f, 0.9f, 0.82f), 2.4f, 9f, true);
                var l2 = AddLight(cabin.transform, "PorchLantern", new Vector3(1.05f, 2.65f, -3.85f), LightType.Point, new Color(1f, 0.7f, 0.4f), 2.5f, 7f);
                AddFlicker(l2, 0.8f, 5f);
                var l3 = AddLight(cabin.transform, "StoveGlow", new Vector3(3.6f, 1.0f, 0.8f), LightType.Point, new Color(1f, 0.5f, 0.2f), 1.5f, 4f);
                AddFlicker(l3, 0.55f, 9f);
                var smokeAnchor = new GameObject("ChimneySmoke");
                smokeAnchor.transform.SetParent(cabin.transform, false);
                smokeAnchor.transform.localPosition = new Vector3(5.52f, 7.55f, 1.3f); // [A-liste] saçak dışına taşınan baca ağzı (BuildingsGen)
                ParticlePresets.CreateChimneySmoke(smokeAnchor.transform, ArtMaterials.Get(ParticlePresets.MatSmoke));
                M3Gen.AddCellarToCabin(cabin.transform); // [M3 sanat] bodrum + kapak (kapalı) + lamba
                SaveEnv(cabin);
            }
            { var barn = Env("Barn", Col.Mesh); AddLight(barn.transform, "BarnLamp", new Vector3(-5.9f, 3.3f, 1.9f), LightType.Point, new Color(1f, 0.7f, 0.4f), 1.6f, 6f); SaveEnv(barn); }
            SaveEnv(Env("Dock", Col.Mesh));

            // --- Doğa
            // [QA FIX] Ağaçlar: gövde kapsülü görünen gövde+kök kalınlığında (eskiden 0.18-0.3 m, karakterler gövdenin içine giriyordu)
            // ve alçak dallı çamlarda (dallar < 1.9 m) dal örtüsünün iç kısmına sekizgen collider: oyuncu/kamera dalların içinden geçmez.
            // Değerler NatureGen.Pine parametreleriyle aynı: (boy, katman tabanı yarıçapı, dalların başladığı yükseklik).
            var treeDims = new Dictionary<string, Vector3>
            {
                { "PineTree_A", new Vector3(9.5f, 2.6f, 1.6f) }, { "PineTree_B", new Vector3(7.0f, 3.2f, 1.2f) }, { "PineTree_C", new Vector3(4.2f, 1.9f, 0.8f) },
                { "PineTree_D", new Vector3(11.5f, 2.2f, 2.4f) }, { "PineTree_E", new Vector3(8.0f, 2.9f, 1.4f) },
                { "DeadTree_A", new Vector3(6.5f, 0f, 99f) }, { "DeadTree_B", new Vector3(3.6f, 0f, 99f) },
            };
            foreach (var kv in treeDims)
            {
                string n = kv.Key; Vector3 dim = kv.Value;
                var go = Env(n, Col.None);
                var cc = go.AddComponent<CapsuleCollider>();
                float trunkR = n.StartsWith("Dead") ? 0.2f + dim.x * 0.015f : 0.14f + dim.x * 0.02f;
                cc.radius = trunkR * 1.25f + 0.1f; cc.height = Mathf.Max(4f, dim.x * 0.7f); cc.center = new Vector3(0, cc.height * 0.5f, 0);
                // [POLISH] Bütün çamlar alt dal katmanında durdurur: katman tabanı yarıçapının ~%60'ı (sekizgen = 2 döndürülmüş kutu),
                // oyuncu dalların içine değil kenarına kadar gelir. Gövde kapsülü ve NavMesh (yeniden pişirilir) bununla tutarlı.
                if (!n.StartsWith("Dead"))
                {
                    float a = dim.y * 0.6f * 0.924f, y0 = Mathf.Max(0.3f, dim.z - 0.15f), h = 2.6f;
                    for (int k = 0; k < 2; k++)
                    {
                        var fc = new GameObject("FoliageCollider_" + k);
                        fc.transform.SetParent(go.transform, false);
                        fc.transform.localRotation = Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                        var bc = fc.AddComponent<BoxCollider>();
                        bc.size = new Vector3(a * 2f, h, a * 2f); bc.center = new Vector3(0f, y0 + h * 0.5f, 0f);
                    }
                }
                SaveEnv(go, ArtIO.EnvPrefabRoot + "/Nature");
            }
            foreach (var n in new[] { "Rock_A", "Rock_B", "Rock_C", "Rock_D", "Rock_E" }) SaveEnv(Env(n, Col.Convex), ArtIO.EnvPrefabRoot + "/Nature");
            foreach (var n in new[] { "Bush_A", "Bush_B", "Grass_A", "Grass_B", "Grass_Beach", "Mushrooms", "Pebbles_A", "Pebbles_Beach", "Flowers_Patch", "Shells" })
            {
                var go = Env(n, Col.None);
                go.GetComponent<MeshRenderer>().shadowCastingMode = n.StartsWith("Bush") ? ShadowCastingMode.On : ShadowCastingMode.Off;
                // [POLISH] çalılar içinden geçilir ama hışırdar ve kısa süre yavaşlatır (collider yok)
                if (n.StartsWith("Bush")) { var mb = go.GetComponent<MeshFilter>().sharedMesh.bounds; var br = go.AddComponent<Fener.Gameplay.BushRustle>(); br.radius = Mathf.Max(0.3f, Mathf.Max(mb.extents.x, mb.extents.z) * 0.85f); br.height = Mathf.Max(0.4f, mb.max.y); }
                SaveEnv(go, ArtIO.EnvPrefabRoot + "/Nature");
            }
            SaveEnv(Env("Stump", Col.Box), ArtIO.EnvPrefabRoot + "/Nature");
            SaveEnv(Env("Log_Fallen", Col.Box), ArtIO.EnvPrefabRoot + "/Nature");
            SaveEnv(Env("Driftwood", Col.Box), ArtIO.EnvPrefabRoot + "/Nature");

            // --- Dekor / mobilya
            string props = ArtIO.EnvPrefabRoot + "/Props";
            foreach (var n in new[] { "Fence_Segment", "Fence_Broken", "Gravestone_A", "Gravestone_B", "Gravestone_C", "Crate", "Crate_Small", "Barrel",
                                      "Signpost", "Table", "Chair", "Shelf", "Bed", "ShopBoard", "Wardrobe", "Wheelbarrow", "HayBale", "Bench", "Logbook",
                                      "Anchor", "Rowboat", "FogHorn", "GearCrank", "PipeValve", "FuelIntake", "DeliveryChest",
                                      "RopeCoil", "Bucket", "LobsterTrap", "Oars" })
            {
                var go = Env(n, Col.Box);
                // [POLISH] oturulabilir: bank 2 yuva, sandalye 1 yuva (SeatPoint = zeminde ayak noktası, -Z = bakış)
                if (n == "Bench" || n == "Chair")
                {
                    go.AddComponent<Fener.Gameplay.BenchSeat>();
                    float[] xs = n == "Bench" ? new[] { -0.4f, 0.4f } : new[] { 0f };
                    for (int i = 0; i < xs.Length; i++)
                    {
                        var sp = new GameObject("Seat_" + i); sp.transform.SetParent(go.transform, false);
                        // [A-liste] koltuk başına oturuş ayarı (PropsGen ölçüleriyle): bank oturak üstü 0.475, sandalye minderi 0.50.
                        // Eskiden ayak noktası z=-0.04 + kalça 0.08 geride → gövde (yarıçap 0.34) sırtlığın 0.2 m ARKASINA taşıyordu
                        // (sırtlık gövdenin içinde kayboluyordu). Şimdi gövde merkezi oturakta z≈-0.08: sırt, sırtlığa (z≈0.23) dayanır.
                        sp.transform.localPosition = new Vector3(xs[i], 0f, -0.16f);
                        var seat = sp.AddComponent<Fener.Gameplay.SeatPoint>();
                        if (n == "Bench") seat.Configure(0.48f, 0.02f, 0.34f, 0.19f);
                        else seat.Configure(0.50f, 0.02f, 0.34f, 0.17f);
                    }
                }
                SaveEnv(go, props);
            }
            SaveEnv(Env("Well", Col.Mesh), props);
            { var net = Env("FishingNet", Col.None); net.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; SaveEnv(net, props); }
            SaveEnv(Env("Shipwreck", Col.Mesh), props);
            {
                var stove = Env("Stove", Col.Box);
                // [M4 sanat] ateş camı ayrı çocuk: kod söndürünce FireGlow + Fire ışığı kapanır (şömine = soba + Props/Hearth)
                MeshObject("FireGlow", Models.Get("Stove_FireGlow"), stove.transform).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var l = AddLight(stove.transform, "Fire", new Vector3(0, 0.55f, -0.5f), LightType.Point, new Color(1f, 0.5f, 0.2f), 1.2f, 3.5f);
                AddFlicker(l, 0.5f, 10f);
                SaveEnv(stove, props);
            }
            {
                var lp = Env("LampPost", Col.None);
                var cc = lp.AddComponent<CapsuleCollider>(); cc.radius = 0.25f; cc.height = 3.4f; cc.center = new Vector3(0, 1.7f, 0);
                var l = AddLight(lp.transform, "Lamp", new Vector3(0, 3.2f, 0), LightType.Point, new Color(1f, 0.72f, 0.42f), 3.5f, 11f);
                AddFlicker(l, 0.85f, 4f);
                SaveEnv(lp, props);
            }
            {
                var buoy = Env("Buoy", Col.None);
                var w = buoy.AddComponent<Wobble>(); w.Amplitude = new Vector3(6f, 0f, 8f); w.Frequency = 0.35f;
                AddLight(buoy.transform, "Blink", new Vector3(0, 1.5f, 0), LightType.Point, new Color(1f, 0.25f, 0.2f), 1.5f, 4f);
                SaveEnv(buoy, props);
            }
            // Hareketli parçalı oynanış görselleri
            Composite("ShiftBell", props, ("ShiftBell_Frame", Vector3.zero, Quaternion.identity), ("ShiftBell_Bell", new Vector3(0, 1.6f, 0), Quaternion.identity));
            Composite("SpiritBell", props, ("SpiritBell_Frame", Vector3.zero, Quaternion.identity), ("SpiritBell_Bell", new Vector3(0, 1.5f, 0), Quaternion.identity));
            Composite("GearCrankRig", props, ("GearCrank", Vector3.zero, Quaternion.identity), ("GearCrank_Handle", new Vector3(0, 0.85f, 0.28f), Quaternion.identity));
            Composite("PipeValveRig", props, ("PipeValve", Vector3.zero, Quaternion.identity), ("PipeValve_Wheel", new Vector3(0, GameplayPropsGen.PipeValveY, GameplayPropsGen.PipeWheelZ), Quaternion.identity));
            Composite("FuelIntakeRig", props, ("FuelIntake", Vector3.zero, Quaternion.identity), ("FuelIntake_Lid", new Vector3(0, 0.98f, -0.17f), Quaternion.identity));
            Composite("DeliveryChestRig", props, ("DeliveryChest", Vector3.zero, Quaternion.identity), ("DeliveryChest_Lid", new Vector3(0, 0.7f, 0.425f), Quaternion.identity));
            // [Kapılar] menteşeli kanat görselleri (collider yok: PrefabFactory kanada Interactable katmanında kutu ekler)
            foreach (var dn in new[] { "Door_Cabin", "Door_BarnL", "Door_BarnR", "Door_Lighthouse" })
            {
                var dgo = Env(dn, Col.None);
                dgo.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                SaveEnv(dgo, props);
            }

            StationGen.BuildPrefabs(); // [M2 sanat] kamp ateşi, boru hattı, depo, kit sandığı, mancınık, ağ
            M3Gen.BuildPrefabs();      // [M3 sanat] düdükler, yağlayıcı, vinç, zipline/sapan, kayalar, aletler, parçalar
            M5Gen.BuildPrefabs();      // [M5 sanat] telsiz kulübesi (RadioHut), enkazlar (WreckSite_i), değerli eşyalar
            M4Gen.BuildPrefabs();      // [M4 sanat] jeneratör + lamba hattı, fişek rampası, ray + tampon, kızak, fırtına ağaçları, şömine, parçalar
            M6Gen.BuildPrefabs();      // [M6 sanat] amiral gemisi (Visual/Ship_Flagship), final süsü (Visual/FinalDecor)
            BuildBeamRig();
            BuildFx();
            BuildVisualRigs();
            BuildLightingRig();
            AssetDatabase.SaveAssets();
        }

        static void Composite(string name, string folder, params (string model, Vector3 pos, Quaternion rot)[] parts)
        {
            var root = new GameObject(name);
            bool first = true;
            foreach (var (model, pos, rot) in parts)
            {
                var m = Models.Get(model);
                var go = MeshObject(model, m, root.transform);
                go.transform.localPosition = pos; go.transform.localRotation = rot;
                if (first) go.AddComponent<BoxCollider>();
                first = false;
            }
            SaveEnv(root, folder);
        }

        // ------------------------------------------------------------------ fener ışını
        static void BuildBeamRig()
        {
            var root = new GameObject("LighthouseBeam");
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            var lens = MeshObject("Lens", Models.Get("Lighthouse_Lens"), pivot);
            lens.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            lens.transform.localScale = Vector3.one * 0.8f; // [QA FIX] lamba odasında merceğin ekranı doldurmaması için biraz küçük
            var visuals = new Transform[2];
            var lights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var cone = MeshObject("BeamCone_" + i, Models.Get("Beam_Cone"), pivot);
                var r = cone.GetComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                r.sharedMaterial = ArtMaterials.Get("Mat_LightBeam");
                cone.transform.localPosition = Vector3.zero;
                visuals[i] = cone.transform;
                var l = AddLight(pivot, "BeamSpot_" + i, Vector3.zero, LightType.Spot, new Color(1f, 0.88f, 0.62f), 60f, 120f, i == 0);
                l.transform.localRotation = Quaternion.Euler(0, i * 180f, 0);
                lights[i] = l;
            }
            var lamp = AddLight(root.transform, "LampRoomGlow", new Vector3(0, -0.4f, 0), LightType.Point, new Color(1f, 0.78f, 0.45f), 4.5f, 10f);
            var beam = root.AddComponent<LightBeam>();
            beam.EditorSetup(pivot, visuals, lights, lamp, new Renderer[] { lens.GetComponent<MeshRenderer>() });
            var dust = new GameObject("Dust"); dust.transform.SetParent(root.transform, false);
            ParticlePresets.CreateBeamDust(dust.transform, new Vector3(5f, 3f, 5f), ArtMaterials.Get(ParticlePresets.MatDust));
            All["LighthouseBeam"] = ArtIO.SavePrefab(root, ArtIO.EnvPrefabRoot);
        }

        // ------------------------------------------------------------------ parçacıklar
        static void BuildFx()
        {
            ArtIO.EnsureFolder(FxRoot);
            void Save(string name, System.Action<Transform> make)
            {
                var root = new GameObject(name);
                make(root.transform);
                All[name] = ArtIO.SavePrefab(root, FxRoot);
            }
            Save("FX_Rain", t => ParticlePresets.CreateRain(t, 40f, 1800f, ArtMaterials.Get(ParticlePresets.MatRain)));
            Save("FX_SeaSpray", t => ParticlePresets.CreateSeaSpray(t, 6f, ArtMaterials.Get(ParticlePresets.MatSpray)));
            Save("FX_ChimneySmoke", t => ParticlePresets.CreateChimneySmoke(t, ArtMaterials.Get(ParticlePresets.MatSmoke)));
            Save("FX_Fireflies", t => ParticlePresets.CreateFireflies(t, 10f, 40, ArtMaterials.Get(ParticlePresets.MatFirefly)));
            Save("FX_BeamDust", t => ParticlePresets.CreateBeamDust(t, new Vector3(4f, 3f, 4f), ArtMaterials.Get(ParticlePresets.MatDust)));
            Save("FX_FlareSparks", t => ParticlePresets.CreateFlareSparks(t, ArtMaterials.Get(ParticlePresets.MatSpark), ArtMaterials.Get(ParticlePresets.MatSmoke)));
            Save("FX_Sparkle", t => ParticlePresets.CreateSparkle(t, 0.35f, ArtMaterials.Get(ParticlePresets.MatSparkle)));
            Save("FX_WaveFoam", t => ParticlePresets.CreateWaveFoam(t, 30f, ArtMaterials.Get(ParticlePresets.MatSpray)));
            Save("FX_GhostTrail", t => ParticlePresets.CreateGhostTrail(t, new Color(0.6f, 1f, 1f, 0.8f), ArtMaterials.Get(ParticlePresets.MatGhostTrail)));
            Save("FX_PipeLeak", t => ParticlePresets.CreatePipeLeak(t, ArtMaterials.Get(ParticlePresets.MatSmoke), ArtMaterials.Get(ParticlePresets.MatSpray))); // [POLISH]
        }

        // ------------------------------------------------------------------ görsel rig'ler
        static GameObject Part(string model, Transform parent, Vector3 pos, string name = null)
        {
            var go = MeshObject(name ?? model, Models.Get(model), parent);
            go.transform.localPosition = pos;
            return go;
        }

        public static GameObject BuildPlayerVisualInstance()
        {
            var root = new GameObject("Player_Visual");
            Part("Player_Body", root.transform, PlayerModelInfo.BodyOffset, "Body");
            var head = Part("Player_Head", root.transform, PlayerModelInfo.HeadOffset, "Head");
            head.transform.localRotation = Quaternion.Euler(6f, 0, 0); // kafa hafif öne eğik
            Part("Player_Mouth", head.transform, PlayerModelInfo.MouthOffsetInHead, "Mouth").transform.localScale = new Vector3(1f, 0.45f, 1f);
            var hat = new GameObject("HatAnchor"); hat.transform.SetParent(head.transform, false); hat.transform.localPosition = PlayerModelInfo.HatOffsetInHead;
            Part("Player_HandL", root.transform, PlayerModelInfo.LeftHandOffset, "HandL");
            Part("Player_HandR", root.transform, PlayerModelInfo.RightHandOffset, "HandR");
            Part("Player_FootL", root.transform, PlayerModelInfo.LeftFootOffset, "FootL");
            Part("Player_FootR", root.transform, PlayerModelInfo.RightFootOffset, "FootR");
            return root;
        }

        static void BuildVisualRigs()
        {
            ArtIO.EnsureFolder(VisualRoot);
            void Save(GameObject go) { All[go.name] = ArtIO.SavePrefab(go, VisualRoot); }

            Save(BuildPlayerVisualInstance());
            foreach (var key in PlayerModelInfo.HatKeys)
            {
                var go = MeshObject("Hat_" + key, Models.Get("Hat_" + key));
                Save(go);
            }
            // hortlak
            {
                var root = new GameObject("Wraith_Visual");
                var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
                var cloak = Part("Wraith_Body", body.transform, Vector3.zero, "Cloak");
                var eyes = Part("Wraith_Eyes", body.transform, Vector3.zero, "Eyes");
                eyes.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var l = AddLight(body.transform, "EyeGlow", new Vector3(0, 2.25f, 0.6f), LightType.Point, new Color(0.4f, 0.95f, 1f), 1.2f, 3.5f);
                root.AddComponent<WraithVisual>().EditorSetup(new Renderer[] { cloak.GetComponent<Renderer>() }, eyes.GetComponent<Renderer>(), l);
                Save(root);
            }
            // hayalet
            {
                var root = new GameObject("Ghost_Visual");
                var body = Part("Ghost_Body", root.transform, new Vector3(0, 1.2f, 0), "Body");
                var tail = Part("Ghost_Tail", body.transform, new Vector3(0, -0.2f, 0), "Tail");
                var hat = new GameObject("HatAnchor"); hat.transform.SetParent(body.transform, false); hat.transform.localPosition = new Vector3(0, 0.3f, 0);
                foreach (var r in new[] { body.GetComponent<Renderer>(), tail.GetComponent<Renderer>() }) r.shadowCastingMode = ShadowCastingMode.Off;
                root.AddComponent<GhostVisual>().EditorSetup(new Renderer[] { body.GetComponent<Renderer>(), tail.GetComponent<Renderer>() }, tail.transform, hat.transform);
                Save(root);
            }
            // martı
            {
                var root = new GameObject("Seagull_Visual");
                Part("Seagull_Body", root.transform, Vector3.zero, "Body");
                Part("Seagull_WingL", root.transform, new Vector3(-0.07f, 0.05f, 0.02f), "WingL");
                Part("Seagull_WingR", root.transform, new Vector3(0.07f, 0.05f, 0.02f), "WingR");
                Save(root);
            }
            // yengeç
            {
                var root = new GameObject("Crab_Visual");
                Part("Crab_Body", root.transform, Vector3.zero, "Body");
                Part("Crab_ClawL", root.transform, new Vector3(-0.15f, 0.12f, 0.08f), "ClawL");
                Part("Crab_ClawR", root.transform, new Vector3(0.15f, 0.12f, 0.08f), "ClawR");
                Part("Crab_LegsL", root.transform, Vector3.zero, "LegsL");
                Part("Crab_LegsR", root.transform, Vector3.zero, "LegsR");
                Save(root);
            }
            // bekçi kuşu
            {
                var root = new GameObject("KeeperBird_Visual");
                var body = Part("KeeperBird_Body", root.transform, Vector3.zero, "Body");
                Part("KeeperBird_WingL", root.transform, new Vector3(-0.1f, 0.02f, 0f), "WingL");
                Part("KeeperBird_WingR", root.transform, new Vector3(0.1f, 0.02f, 0f), "WingR");
                AddLight(root.transform, "LanternLight", new Vector3(0, -0.32f, 0.01f), LightType.Point, new Color(1f, 0.78f, 0.45f), 2.5f, 8f);
                Save(root);
            }
            // gemi
            {
                var root = new GameObject("Ship_Visual");
                Part("Ship", root.transform, Vector3.zero, "Hull");
                AddLight(root.transform, "DeckLight", new Vector3(0, 11f, -12f), LightType.Point, new Color(1f, 0.75f, 0.45f), 6f, 25f);
                Save(root);
            }
            // eşyalar
            foreach (var n in new[] { "Item_FuelCanister", "Item_FuelBarrel", "Item_Lantern", "Item_Flare", "Item_Wrench", "Item_MessageBottle", "Item_Vase", "Item_Compass",
                                      "Item_TreasureChest", "Item_CrystalBall", "Item_OldClock", "Item_RumKeg", "Item_GoldenBell", "Item_ChestKey", "Item_HandCart" })
            {
                var go = MeshObject(n, Models.Get(n));
                if (n == "Item_Flare")
                {
                    var g = Part("Item_Flare_Glow", go.transform, Vector3.zero, "Glow");
                    g.SetActive(false);
                }
                if (n == "Item_Lantern")
                {
                    var cone = MeshObject("LanternCone", Models.Get("Beam_Cone"), go.transform);
                    cone.GetComponent<MeshRenderer>().sharedMaterial = ArtMaterials.Get("Mat_LanternBeam");
                    cone.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    cone.transform.localPosition = new Vector3(0, 0.0f, 0.12f);
                    cone.transform.localScale = new Vector3(2.2f, 2.2f, 9f);
                    var spot = AddLight(go.transform, "Spot", new Vector3(0, 0f, 0.12f), LightType.Spot, new Color(1f, 0.85f, 0.6f), 8f, 18f, true);
                    spot.spotAngle = 25f;
                }
                Save(go);
            }
        }

        // ------------------------------------------------------------------ ışık rig'i
        static void BuildLightingRig()
        {
            var root = new GameObject("Lighting_Rig");
            var sunGo = new GameObject("Moon_Sun"); sunGo.transform.SetParent(root.transform, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.7f;
            var night = MakeVolume(root.transform, "Volume_Night", ArtVolumes.Night, 1f);
            var dusk = MakeVolume(root.transform, "Volume_Dusk", ArtVolumes.Dusk, 0f);
            var dnl = root.AddComponent<DayNightLighting>();
            dnl.EditorSetup(sun, ArtMaterials.Get("Mat_Sky"), night, dusk, ArtMaterials.Get("Mat_Water"));
            All["Lighting_Rig"] = ArtIO.SavePrefab(root, ArtIO.EnvPrefabRoot);
        }

        static Volume MakeVolume(Transform parent, string name, VolumeProfile profile, float weight)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = profile; v.weight = weight; v.priority = 10;
            return v;
        }
    }
}
