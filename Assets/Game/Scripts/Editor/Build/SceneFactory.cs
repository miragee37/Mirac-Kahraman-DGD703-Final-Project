// Sahneleri kurar ve kaydeder: MainMenu (gün batımında ada manzarası, dönen fener ışını, menü kamerası, ana menü arayüzü) ve
// Island (ada + ışık + oynanış sistemleri + doğum noktaları + gemi rotası + NavMesh + yüzey malzemeleri + güvenli/ses bölgeleri + arayüz).
// Hierarchy grupları: --- NETWORK --- / --- ENVIRONMENT --- / --- GAMEPLAY --- / --- SPAWN POINTS --- / --- LIGHTING --- / --- AUDIO --- / --- UI ---
using System;
using System.Collections.Generic;
using System.Linq;
using Fener.Audio;
using Fener.Core;
using Fener.EditorTools.Art;
using Fener.Gameplay;
using Fener.Network;
using Fener.Visual;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using static Fener.EditorTools.Build.BuildUtil;
using Object = UnityEngine.Object;

namespace Fener.EditorTools.Build
{
    public static class SceneFactory
    {
        public const int IslandSeed = 1;
        const string UIDir = PrefabRoot + "/UI";
        const string NavMeshPath = ScenesRoot + "/Island/NavMesh_Island.asset";

        // ================================================================== ortak
        static Transform Group(string name)
        {
            var go = new GameObject(name);
            return go.transform;
        }

        static void SetupRenderSettings()
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(GameRoot + "/Materials/Mat_Sky.mat");
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.6f;
        }

        static GameObject MakeBootstrap(Transform parent, bool autoSolo)
        {
            var go = Child(parent, "NetworkBootstrap");
            var nb = go.AddComponent<NetworkBootstrap>();
            Set(nb, "networkRootPrefab", LoadPrefab(PrefabFactory.NetworkRootPath));
            Set(nb, "autoStartSoloIfOffline", autoSolo);
            Set(nb, "autoStartOnlyInEditor", true);
            return go;
        }

        static DayNightLighting LightingRig(Transform parent, float nightBlend)
        {
            var rig = Instance(Env("Lighting_Rig"), parent, Vector3.zero, null, "Lighting_Rig");
            var dnl = rig.GetComponent<DayNightLighting>();
            if (dnl != null) dnl.SetPhase(nightBlend);
            return dnl;
        }

        static Camera MakeCamera(Transform parent, string name, Vector3 pos, Vector3 lookAt, float fov)
        {
            var go = Child(parent, name);
            go.transform.position = pos;
            go.transform.LookAt(lookAt);
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov; cam.nearClipPlane = 0.2f; cam.farClipPlane = 2000f; cam.allowHDR = true; cam.allowMSAA = true;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            go.AddComponent<AudioListener>();
            return cam;
        }

        static GameObject PlaceUI(Transform parent, string prefabName, string builderMethod)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{UIDir}/{prefabName}.prefab");
            GameObject ui = null;
            if (prefab != null) ui = Instance(prefab, parent, Vector3.zero, null, prefabName);
            else
            {
                var t = Type.GetType("Fener.EditorTools.UIBuild.UIBuilder, Assembly-CSharp-Editor");
                var m = t?.GetMethod(builderMethod, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static, null, new[] { typeof(Transform) }, null);
                if (m != null)
                {
                    var r = m.Invoke(null, new object[] { parent });
                    ui = r as GameObject ?? (r as Component)?.gameObject;
                    Debug.Log($"[FENER][Build] Arayüz {builderMethod} ile kuruldu.");
                }
                else Debug.LogWarning($"[FENER][Build] {prefabName} henüz yok (UI agent). Sahneye arayüz konmadı.");
            }
            EnsureEventSystem(parent);
            return ui;
        }

        static void EnsureEventSystem(Transform parent)
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>(FindObjectsInactive.Include) != null) return;
            var go = Child(parent, "EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        static void SaveScene(Scene s, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path));
            EditorSceneManager.MarkSceneDirty(s);
            if (!EditorSceneManager.SaveScene(s, path)) Debug.LogError("[FENER][Build] Sahne kaydedilemedi: " + path);
            else Debug.Log("[FENER][Build] Sahne kaydedildi: " + path);
        }

        // ================================================================== ANA MENÜ
        public static void BuildMainMenu()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupRenderSettings();
            var net = Group("--- NETWORK ---");
            var env = Group("--- ENVIRONMENT ---");
            var lighting = Group("--- LIGHTING ---");
            var audio = Group("--- AUDIO ---");
            var ui = Group("--- UI ---");

            MakeBootstrap(net, false);
            Instance(LoadPrefab(PrefabFactory.AudioManagerPath), audio, Vector3.zero, null, "AudioManager");
            LightingRig(lighting, 0f);

            var island = Child(env, "Island").transform;
            IslandLayout.Populate(island, IslandSeed, true);

            // Menü kamerası: güney-doğu denizinden, koyun ve fenerin üstünden; yavaşça süzülür (Wobble + Bob)
            var pivot = Child(lighting, "MenuCameraRig").transform;
            pivot.position = new Vector3(58f, 16f, -128f);
            var cam = MakeCamera(pivot, "MenuCamera", pivot.position, new Vector3(-6f, 14f, 30f), 46f);
            cam.transform.localPosition = Vector3.zero;
            var wob = pivot.gameObject.AddComponent<Wobble>();
            wob.Amplitude = new Vector3(1.2f, 6f, 0.5f); wob.Frequency = 0.022f;
            var bob = cam.gameObject.AddComponent<Bob>();
            Set(bob, "height", 0.6f); Set(bob, "frequency", 0.05f);

            PlaceUI(ui, "MainMenuUI", "BuildMainMenuUI");
            SaveScene(scene, ProjectSetup.MainMenuScene);
        }

        /// <summary>[M3] Bodrum ağ nesnesi (kulübe pivotunda; sanatı sahnedeki Cabin prefab'ından bağlar, kapak/lamba statik değil)
        /// + kaya düşmesi ağ nesnesi (dünya orijininde).</summary>
        static void PlaceM3Systems(Transform gameplay, Transform island)
        {
            var cel = Instance(LoadPrefab(PrefabFactory.CellarSysPath), gameplay, Vector3.zero, null, "Cellar");
            cel.transform.position = IslandAnchors.CabinBase;
            var cellar = cel.GetComponent<Cellar>();
            var cabin = island.Find("Buildings/Cabin");
            if (cabin == null || cellar == null) { Debug.LogError("[FENER][Build] Bodrum: Buildings/Cabin ya da Cellar bileşeni yok"); }
            else
            {
                var room = cabin.Find("Cellar");
                var hatch = cabin.Find("CellarHatch");
                var lamp = cabin.Find("CellarLamp");
                if (room == null || hatch == null || lamp == null) Debug.LogError("[FENER][Build] Bodrum sanatı eksik (Cellar/CellarHatch/CellarLamp)");
                foreach (var t in new[] { hatch, lamp })
                    if (t != null) foreach (var c in t.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, 0);
                Set(cellar, "hatch", hatch);
                if (lamp != null)
                {
                    var glow = lamp.Find("LampGlow"); var ll = lamp.Find("LampLight");
                    Set(cellar, "lampGlow", glow != null ? glow.gameObject : null);
                    Set(cellar, "lampLight", ll != null ? ll.GetComponent<Light>() : null);
                }
                if (room != null)
                {
                    Set(cellar, "ladderTop", room.Find("LadderTop"));
                    Set(cellar, "ladderBottom", room.Find("LadderBottom"));
                    Set(cellar, "slotPickaxe", room.Find("ToolSlot_Pickaxe"));
                    Set(cellar, "slotAxe", room.Find("ToolSlot_Axe"));
                    var spots = new List<Transform>();
                    for (int i = 0; i < 3; i++) { var s = room.Find("PartSpot_" + i); if (s != null) spots.Add(s); }
                    Set(cellar, "partSpots", spots.ToArray());
                }
            }
            Instance(LoadPrefab(PrefabFactory.RockfallSysPath), gameplay, Vector3.zero, null, "Rockfall");
        }

        // ================================================================== ADA
        public static void BuildIsland()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupRenderSettings();
            var net = Group("--- NETWORK ---");
            var env = Group("--- ENVIRONMENT ---");
            var gameplay = Group("--- GAMEPLAY ---");
            var spawn = Group("--- SPAWN POINTS ---");
            var lighting = Group("--- LIGHTING ---");
            var audio = Group("--- AUDIO ---");
            var ui = Group("--- UI ---");

            MakeBootstrap(net, true);
            Instance(LoadPrefab(PrefabFactory.AudioManagerPath), audio, Vector3.zero, null, "AudioManager");
            LightingRig(lighting, 0f);
            // Oyuncu doğana kadar (yükleme) kulübeye bakan sahne kamerası; oyuncu kamerası açılınca kapanır.
            MakeCamera(lighting, "SceneCamera", new Vector3(9f, 4.2f, -92f), new Vector3(0f, 3f, -71f), 55f);

            // ---------------- çevre
            var island = Child(env, "Island").transform;
            IslandLayout.Populate(island, IslandSeed, false);
            var ci = island.Find("Props/CabinInterior");
            Instance(Env("Props/Wardrobe"), ci, Vector3.zero, null, "Wardrobe").transform.SetPositionAndRotation(IslandAnchors.CabinWardrobe, Quaternion.Euler(0f, -90f, 0f));
            Instance(Env("Props/Logbook"), ci, Vector3.zero, null, "Logbook").transform.SetPositionAndRotation(IslandAnchors.CabinLogbook, Quaternion.Euler(0f, 15f, 0f));
            ApplySurfaces(island);
            var shelfPoints = FixShelfColliders(island.Find("Props/CabinInterior/Shelf"));
            BuildRamps(env);
            Physics.SyncTransforms();

            // ---------------- oynanış
            var root = Instance(LoadPrefab(PrefabFactory.GameplayRootPath), gameplay, Vector3.zero, null, "GameplayRoot");
            var lh = Instance(LoadPrefab(PrefabFactory.LighthouseSysPath), gameplay, Vector3.zero, null, "Lighthouse");
            lh.transform.position = IslandAnchors.LighthouseBase;
            var dock = Instance(LoadPrefab(PrefabFactory.DockSysPath), gameplay, Vector3.zero, null, "Dock");
            dock.transform.position = IslandAnchors.DockEnd;
            var cabin = Instance(LoadPrefab(PrefabFactory.CabinSysPath), gameplay, Vector3.zero, null, "Cabin");
            cabin.transform.position = IslandAnchors.CabinBase;
            var wb = Instance(LoadPrefab(PrefabFactory.WheelbarrowPath), gameplay, Vector3.zero, null, "Wheelbarrow");
            wb.transform.SetPositionAndRotation(PhysGround(G(IslandAnchors.WheelbarrowPos.x, IslandAnchors.WheelbarrowPos.z)) + Vector3.up * 0.05f, Quaternion.Euler(0f, 35f, 0f));
            // [M2] kamp ateşi (ağ nesnesi; sanat yerleşimi oyun sahnesinde ateşi koymaz)
            var fire = Instance(LoadPrefab(PrefabFactory.CampfireSysPath), gameplay, Vector3.zero, null, "Campfire");
            fire.transform.position = Fener.Visual.StationAnchors.Campfire;
            // [ŞİŞ] şiş sepeti (ağ nesnesi; ateşin yanında, iki bank arasında)
            var basket = Instance(LoadPrefab(PrefabFactory.SkewerBasketPath), gameplay, Vector3.zero, null, "SkewerBasket");
            basket.transform.SetPositionAndRotation(Fener.Visual.StationAnchors.SkewerBasket, Quaternion.Euler(0f, Fener.Visual.StationAnchors.SkewerBasketYaw, 0f));
            // [M2] istasyon kurulumları (büyük depo + boru hattı kazıkları; prefab içi dünya koordinatlı → orijinde)
            Instance(LoadPrefab(PrefabFactory.StationSysPath), gameplay, Vector3.zero, null, "Stations");
            PlaceM3Systems(gameplay, island); // [M3] bodrum + kaya düşmesi
            FogBuild.PlaceFogSystems(gameplay); // [M3] sis + el sis düdüğü (FogBuild.cs)
            WoodBuild.PlaceWoodSystems(gameplay, island); // [M4] ağaç kesme + şömine (WoodBuild.cs)
            TutorialBuild.PlaceTutorialSystems(gameplay); // [EĞİTİM] kulübe eğitimi (TutorialBuild.cs)
            PlaygroundBuild.PlacePlaygroundSystems(gameplay); // [PLAYGROUND] deneme modu (PlaygroundBuild.cs; normal oyunda pasif)
            EclipseBuild.PlaceEclipseSystems(gameplay); // [M5 kod] Kör Gece: tutulma + telsiz SOS (EclipseBuild.cs)

            var beam = island.GetComponentInChildren<LightBeam>(true);
            var lighthouse = lh.GetComponent<Lighthouse>();
            if (beam != null)
            {
                Set(lighthouse, "beamVisual", beam);
                var glow = beam.transform.Find("LampRoomGlow");
                if (glow != null) Set(lighthouse, "lampLight", glow.GetComponent<Light>());
            }
            else Debug.LogError("[FENER][Build] Sahnede LightBeam yok");

            var shore = BuildShoreVolumes(gameplay);
            Set(root.GetComponent<RogueWave>(), "shoreVolumes", shore);

            // ---------------- NavMesh (AI için)
            BakeNavMesh(env);

            // ---------------- doğum noktaları
            var sp = Child(spawn, "SpawnPoints").transform;
            // [QA FIX] Doğum yönü: her nokta odanın ortasına (sobaya/rafa değil, duvara burun dayamadan) baksın.
            Vector3 roomLook = IslandAnchors.CabinBase + new Vector3(0f, 0f, 0.8f);
            var players = Points(sp, "Players", IslandAnchors.PlayerSpawns.Select(p => (p, Mathf.Atan2(roomLook.x - p.x, roomLook.z - p.z) * Mathf.Rad2Deg)), "Respawn");
            var fuel = Points(sp, "Fuel", FuelPoints().Select(p => (SafeItemPoint(p), 0f)));
            var vals = Points(sp, "Valuables", ValuablePoints().Select(p => (SafeItemPoint(p), 0f)));
            var wraiths = Points(sp, "Wraiths", WraithPoints().Select(p => (OnNav(p), 0f)));
            var crabs = Points(sp, "Crabs", CrabPoints().Select(p => (OnNav(p), 0f)));
            var gulls = Points(sp, "Gulls", new[] { IslandAnchors.WreckBeach, IslandAnchors.DockStart, IslandAnchors.Crossroads, IslandAnchors.BarnBase, G(18f, 58f), G(-40f, -60f) }.Select(p => (p, 0f)));
            var tools = Points(sp, "Tools", shelfPoints.Select(p => (p, 0f)));
            var wreck = Points(sp, "WreckBeach", WreckPoints().Select(p => (SafeItemPoint(p), 0f)));
            var routes = Child(spawn, "ShipRoutes").transform;
            var main = Points(routes, "Main", IslandAnchors.ShipRoute.Select(p => (new Vector3(p.x, 0f, p.z), 0f)), null, "WP");
            var rocks = Child(spawn, "ShipRocks");
            rocks.transform.position = IslandAnchors.ShipRocks;
            var shoreReturn = Points(spawn, "ShoreReturnPoints", ShoreReturnPoints().Select(p => (p, 0f)));

            var sd = root.GetComponent<SpawnDirector>();
            Set(sd, "fuelPoints", fuel); Set(sd, "valuablePoints", vals); Set(sd, "wraithPoints", wraiths); Set(sd, "crabPoints", crabs);
            Set(sd, "gullPoints", gulls); Set(sd, "toolPoints", tools); Set(sd, "wreckBeachPoints", wreck);
            Set(root.GetComponent<NightManager>(), "playerSpawnPoints", players);
            var sm = root.GetComponent<ShipManager>();
            Set(sm, "routeParent", main); Set(sm, "rocks", rocks.transform);
            var ob = root.GetComponent<OceanBounds>();
            Set(ob, "itemRescuePoints", Children(wreck));
            Set(ob, "shoreReturnPoints", Children(shoreReturn));

            // ---------------- ses bölgeleri
            var cabinZone = Child(audio, "AudioZone_Cabin");
            cabinZone.transform.position = IslandAnchors.CabinSafeZoneCenter;
            cabinZone.layer = Layers.IgnoreRaycast;
            var czc = cabinZone.AddComponent<BoxCollider>(); czc.isTrigger = true; czc.size = IslandAnchors.CabinSafeZoneSize;
            var cz = cabinZone.AddComponent<AudioZone>();
            Set(cz, "extraLayerId", "amb_stove_crackle"); Set(cz, "priority", 1);
            var towerZone = Child(audio, "AudioZone_Tower");
            towerZone.transform.position = IslandAnchors.LighthouseBase;
            towerZone.layer = Layers.IgnoreRaycast;
            var tzc = towerZone.AddComponent<CapsuleCollider>(); tzc.isTrigger = true;
            tzc.radius = LighthouseSpec.TowerBaseRadius - LighthouseSpec.WallThickness - 0.05f; tzc.height = LighthouseSpec.DeckTop + 1.0f; tzc.center = new Vector3(0f, tzc.height * 0.5f, 0f);
            var tz = towerZone.AddComponent<AudioZone>();
            Set(tz, "extraLayerId", "amb_lamp_hum"); Set(tz, "extraVolume", 0.35f); Set(tz, "outdoorVolume", 0.55f);

            // ---------------- arayüz
            PlaceUI(ui, "IslandUI", "BuildIslandUI");
            SaveScene(scene, ProjectSetup.IslandScene);
        }

        static Vector3 G(float x, float z) => IslandAnchors.Ground(x, z);

        static Transform Points(Transform parent, string name, IEnumerable<(Vector3 pos, float yaw)> pts, string tag = null, string childName = "P")
        {
            var g = Child(parent, name).transform;
            int i = 0;
            foreach (var (p, yaw) in pts)
            {
                var c = Child(g, $"{childName}_{i++:00}");
                c.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, yaw, 0f));
                if (tag != null) c.tag = tag;
            }
            return g;
        }

        static Transform[] Children(Transform t) { var l = new List<Transform>(); foreach (Transform c in t) l.Add(c); return l.ToArray(); }

        // ================================================================== yüzeyler
        static void ApplySurfaces(Transform island)
        {
            var wood = PrefabFactory.SurfaceMaterial("Wood");
            var stone = PrefabFactory.SurfaceMaterial("Stone");
            var sand = PrefabFactory.SurfaceMaterial("Sand");
            void Apply(Transform t, PhysicsMaterial pm, SurfaceType s)
            {
                if (t == null) return;
                foreach (var c in t.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) c.sharedMaterial = pm;
                var fs = t.GetComponent<FootstepSurface>() ?? t.gameObject.AddComponent<FootstepSurface>();
                fs.Surface = s;
            }
            var b = island.Find("Buildings");
            Apply(b.Find("Dock"), wood, SurfaceType.Wood);
            Apply(b.Find("Cabin"), wood, SurfaceType.Wood);
            Apply(b.Find("Barn"), wood, SurfaceType.Wood);
            Apply(b.Find("Lighthouse"), stone, SurfaceType.Stone);
            var rocks = island.Find("Nature/Rocks");
            if (rocks != null) foreach (Transform r in rocks) Apply(r, stone, SurfaceType.Stone);
            var terrain = island.Find("Terrain");
            if (terrain != null) foreach (Transform t in terrain) Apply(t, sand, SurfaceType.Sand);
            var props = island.Find("Props");
            if (props != null)
                foreach (var c in props.GetComponentsInChildren<Collider>(true))
                {
                    string n = c.gameObject.name;
                    if (n.StartsWith("Well") || n.StartsWith("Gravestone") || n.StartsWith("Anchor")) c.sharedMaterial = stone;
                    else if (!c.isTrigger) c.sharedMaterial = wood;
                }
        }

        /// <summary>Raf tek kutu collider'lıdır; raf tahtalarını mesh'ten bulup ayrı collider'lar kurar, alet noktalarını döndürür.</summary>
        static List<Vector3> FixShelfColliders(Transform shelf)
        {
            var pts = new List<Vector3>();
            if (shelf == null) { Debug.LogWarning("[FENER][Build] Raf bulunamadı"); for (int i = 0; i < 8; i++) pts.Add(IslandAnchors.CabinToolShelf + new Vector3(-0.6f + i * 0.17f, 1.2f, 0f)); return pts; }
            var mf = shelf.GetComponent<MeshFilter>();
            var mesh = mf.sharedMesh;
            var b = mesh.bounds;
            // Yukarı bakan geniş yüzeylerin yüksekliklerini topla
            var verts = mesh.vertices; var tris = mesh.triangles;
            var areaByY = new Dictionary<int, float>();
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]], bb = verts[tris[i + 1]], c = verts[tris[i + 2]];
                var n = Vector3.Cross(bb - a, c - a);
                float area = n.magnitude * 0.5f;
                if (area < 1e-5f || n.normalized.y < 0.95f) continue;
                int key = Mathf.RoundToInt((a.y + bb.y + c.y) / 3f * 20f); // 5 cm kutular
                areaByY.TryGetValue(key, out float s); areaByY[key] = s + area;
            }
            float minArea = b.size.x * b.size.z * 0.45f;
            var boards = areaByY.Where(kv => kv.Value >= minArea).Select(kv => kv.Key / 20f).OrderBy(y => y).ToList();
            // Birbirine çok yakın değerleri birleştir
            var merged = new List<float>();
            foreach (var y in boards) if (merged.Count == 0 || y - merged[merged.Count - 1] > 0.12f) merged.Add(y);
            if (merged.Count < 2) { Debug.LogWarning("[FENER][Build] Raf tahtaları bulunamadı; kutu collider kalıyor."); for (int i = 0; i < 8; i++) pts.Add(shelf.TransformPoint(new Vector3(-0.6f + i * 0.17f, b.max.y + 0.05f, 0f))); return pts; }
            foreach (var c in shelf.GetComponents<Collider>()) c.enabled = false;
            var colGo = Child(shelf, "ShelfColliders");
            colGo.layer = Layers.Environment;
            var pm = PrefabFactory.SurfaceMaterial("Wood");
            void Box(Vector3 c, Vector3 s) { var bc = colGo.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; bc.sharedMaterial = pm; }
            float t = 0.04f;
            foreach (var y in merged) Box(new Vector3(b.center.x, y - t * 0.5f, b.center.z), new Vector3(b.size.x - 0.04f, t, b.size.z));
            Box(new Vector3(b.min.x + 0.03f, b.center.y, b.center.z), new Vector3(0.06f, b.size.y, b.size.z));
            Box(new Vector3(b.max.x - 0.03f, b.center.y, b.center.z), new Vector3(0.06f, b.size.y, b.size.z));
            Box(new Vector3(b.center.x, b.center.y, b.max.z - 0.02f), new Vector3(b.size.x, b.size.y, 0.04f));
            // Alet noktaları: göz hizasına en yakın iki raf (0.8–1.6 m)
            var usable = merged.Where(y => y > 0.55f && y < 1.7f).OrderBy(y => Mathf.Abs(y - 1.15f)).Take(2).ToList();
            if (usable.Count == 0) usable.Add(merged[merged.Count - 1]);
            foreach (var y in usable)
                for (int i = 0; i < 5; i++)
                    pts.Add(shelf.TransformPoint(new Vector3(b.min.x + 0.2f + i * (b.size.x - 0.4f) / 4f, y + 0.08f, b.center.z - 0.03f)));
            Debug.Log($"[FENER][Build] Raf tahtaları: {string.Join(", ", merged.Select(y => y.ToString("F2")))} → {pts.Count} alet noktası");
            return pts;
        }

        /// <summary>Görünmez rampalar (adım yardımı sadece 0.35 m). Fener merdiveni/kaidesi ve kulübe verandası sanat collider'ında rampalıdır;
        /// burada ek olarak iskelenin kara ucu ve ambar kapısı eşiği için yumuşatıcılar konur.</summary>
        static void BuildRamps(Transform env)
        {
            var g = Child(env, "StairRamps").transform;
            var stone = PrefabFactory.SurfaceMaterial("Stone");
            var wood = PrefabFactory.SurfaceMaterial("Wood");
            void Ramp(string name, Vector3 low, Vector3 high, float width, PhysicsMaterial pm)
            {
                Vector3 d = high - low;
                float len = d.magnitude;
                var go = Child(g, name);
                go.layer = Layers.Environment;
                go.transform.position = (low + high) * 0.5f - Vector3.up * 0.06f;
                go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
                var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(width, 0.12f, len + 0.1f); bc.sharedMaterial = pm;
            }
            // Ambar kapı eşiği (zemin 0.15 m)
            Vector3 bd = IslandAnchors.BarnBase + new Vector3(-BarnSpec.Length * 0.5f, 0f, 0f);
            Ramp("Ramp_BarnDoor", PhysGround(bd + new Vector3(-1.2f, 0f, 0f)), bd + new Vector3(0.2f, BarnSpec.FloorHeight + 0.01f, 0f), BarnSpec.DoorWidth, wood);
            _ = stone;
        }

        // ================================================================== kıyı (dev dalga)
        static Collider[] BuildShoreVolumes(Transform gameplay)
        {
            var g = Child(gameplay, "ShoreVolumes").transform;
            var list = new List<Collider>();
            void Vol(string name, Vector3 c, Vector3 size, float yaw)
            {
                var go = Child(g, name);
                go.layer = Layers.IgnoreRaycast;
                go.transform.SetPositionAndRotation(c, Quaternion.Euler(0f, yaw, 0f));
                var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
                list.Add(bc);
            }
            Vol("Shore_WreckBeach", new Vector3(-82f, 2f, -4f), new Vector3(26f, 9f, 44f), 0f);
            Vol("Shore_SouthBeach", new Vector3(-24f, 2f, -82f), new Vector3(34f, 9f, 18f), 10f);
            Vol("Shore_Dock", new Vector3(0f, 3f, -94f), new Vector3(12f, 9f, 30f), 0f);
            // Diğer yönler: kıyı çizgisini tarayıp alçak kumsal parçalarına kutu koy
            for (int k = 0; k < 8; k++)
            {
                float a = (k * 45f + 22.5f) * Mathf.Deg2Rad;
                float r = IslandShape.CoastRadius(a) - 7f;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                float h = IslandShape.MeshHeight(p.x, p.z);
                if (h > 3.5f || h < 0.1f) continue;
                bool near = false; foreach (var c in list) if (Vector3.Distance(c.transform.position, p) < 30f) near = true;
                if (near) continue;
                Vol("Shore_" + k, new Vector3(p.x, h + 1.5f, p.z), new Vector3(22f, 9f, 16f), -a * Mathf.Rad2Deg + 90f);
            }
            return list.ToArray();
        }

        // ================================================================== NavMesh
        static void BakeNavMesh(Transform env)
        {
            var go = Child(env, "NavMesh");
            var s = go.AddComponent<NavMeshSurface>();
            s.collectObjects = CollectObjects.All;
            s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            s.layerMask = (1 << Layers.Default) | (1 << Layers.Environment);
            s.overrideVoxelSize = true; s.voxelSize = 0.2f;
            s.overrideTileSize = true; s.tileSize = 128;
            s.BuildNavMesh();
            if (s.navMeshData == null) { Debug.LogError("[FENER][Build] NavMesh pişirilemedi"); return; }
            EnsureFolder(System.IO.Path.GetDirectoryName(NavMeshPath));
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null) AssetDatabase.DeleteAsset(NavMeshPath);
            var data = s.navMeshData;
            data.name = "NavMesh_Island";
            AssetDatabase.CreateAsset(data, NavMeshPath);
            s.navMeshData = data;
            Debug.Log("[FENER][Build] NavMesh pişirildi: " + NavMeshPath);
        }

        static Vector3 OnNav(Vector3 p)
        {
            if (NavMesh.SamplePosition(p, out var hit, 6f, NavMesh.AllAreas)) return hit.position;
            return PhysGround(p);
        }

        /// <summary>Eşya noktası: fizik zeminine oturt; ağaç/kaya içine denk gelirse çevresinde boş yer ara.</summary>
        static Vector3 SafeItemPoint(Vector3 p)
        {
            Vector3 g = PhysGround(p);
            int mask = (1 << Layers.Default) | (1 << Layers.Environment);
            for (int ring = 0; ring < 6; ring++)
            {
                int n = ring == 0 ? 1 : ring * 6;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    Vector3 q = ring == 0 ? g : PhysGround(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * 0.7f);
                    if (!Physics.CheckSphere(q + Vector3.up * 0.55f, 0.38f, mask, QueryTriggerInteraction.Ignore) && q.y > IslandAnchors.SeaLevel + 0.3f)
                        return q + Vector3.up * 0.05f;
                }
            }
            return g + Vector3.up * 0.05f;
        }

        // ================================================================== nokta listeleri
        static IEnumerable<Vector3> FuelPoints()
        {
            // Ambar (yoğun): içeride ve kapı önünde
            Vector3 bb = IslandAnchors.BarnBase + Vector3.up * BarnSpec.FloorHeight;
            foreach (var o in new[] { new Vector3(-3.5f, 0f, -2.6f), new Vector3(-2.2f, 0f, 2.8f), new Vector3(-0.6f, 0f, -2.9f), new Vector3(0.8f, 0f, 2.6f), new Vector3(1.6f, 0f, 0.2f), new Vector3(-2.8f, 0f, 0.4f), new Vector3(3.6f, 0f, -0.8f) })
                yield return bb + o;
            yield return G(53.5f, 2.5f); yield return G(54.5f, -3.5f); yield return G(58f, 11f);
            // Fener çevresi (yakıt ağzının uzağında, batı yüzü)
            yield return IslandAnchors.LighthouseBase + new Vector3(-6.5f, 0.1f, -2.5f);
            yield return G(14f, 55f);
            // Orman / patika
            yield return G(13f, -55f); yield return G(-3f, -38f); yield return G(9f, -10f); yield return G(20f, 14f);
            yield return G(-16f, 16f); yield return G(30f, 33f);
            // Mezarlık, kuyu, kumsallar, iskele başı
            yield return G(-26f, 36f); yield return G(-9f, -24f); yield return G(-70f, 6f); yield return G(6f, -79f);
            yield return G(-45f, -14f); yield return G(38f, -12f);
        }

        static IEnumerable<Vector3> ValuablePoints()
        {
            Vector3 w = IslandAnchors.WreckBeach;
            foreach (var o in new[] { new Vector2(2f, 4f), new Vector2(-3f, -6f), new Vector2(5f, -10f), new Vector2(-1f, 10f), new Vector2(6f, 1f), new Vector2(-4f, 3f) })
                yield return G(w.x + o.x, w.z + o.y);
            yield return G(-74f, 14f); yield return G(-20f, -78f); yield return G(-30f, -74f);   // yengeç kumsalları
            yield return G(-33f, 29f); yield return G(-28f, 35f); yield return G(-36f, 34f);   // mezarlık
            yield return G(-12f, 3f); yield return G(-20f, 8f); yield return G(-6f, 14f); yield return G(-24f, -2f); yield return G(12f, -30f); yield return G(-14f, -45f); // orman
            yield return IslandAnchors.BarnBase + new Vector3(2.8f, BarnSpec.FloorHeight + 0.9f, -3f); yield return G(66f, 12f);                                             // ambar
            yield return G(-9f, 66f); yield return G(12f, 78f);                               // fener tepesi
            yield return G(-5f, -28f);                                                          // kuyu
            yield return G(4f, -16f); yield return G(24f, 22f); yield return G(-40f, -10f); yield return G(44f, -2f);  // patika kenarları
            yield return G(78f, 30f); yield return G(-60f, 60f); yield return G(55f, -55f); yield return G(-55f, -50f); yield return G(70f, -30f); // kıyı kayalıkları
        }

        static IEnumerable<Vector3> WraithPoints()
        {
            // Kulübeden uzak (≥ 50 m): kuzey ormanı, mezarlık, doğu yamaçları, batı, fener platosu kenarı
            yield return G(-30f, 45f); yield return G(-45f, 20f); yield return G(-55f, -25f); yield return G(-20f, 25f);
            yield return G(25f, 45f); yield return G(40f, 25f); yield return G(70f, 25f); yield return G(75f, -15f);
            yield return G(-15f, 58f); yield return G(15f, 62f); yield return G(-62f, 35f); yield return G(50f, -30f);
        }

        static IEnumerable<Vector3> CrabPoints()
        {
            Vector3 a = IslandAnchors.CrabBeachWest, b = IslandAnchors.CrabBeachSouth, w = IslandAnchors.WreckBeach;
            yield return a; yield return G(a.x + 4f, a.z - 5f); yield return G(a.x - 2f, a.z + 6f);
            yield return b; yield return G(b.x + 6f, b.z + 2f); yield return G(b.x - 6f, b.z - 1f);
            yield return G(w.x + 3f, w.z - 14f); yield return G(w.x - 2f, w.z + 14f);
        }

        static IEnumerable<Vector3> WreckPoints()
        {
            Vector3 w = IslandAnchors.WreckBeach;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                float r = 4f + (i % 3) * 2.5f;
                yield return G(w.x + Mathf.Cos(a) * r * 0.7f, w.z + Mathf.Sin(a) * r * 1.4f);
            }
        }

        static IEnumerable<Vector3> ShoreReturnPoints()
        {
            yield return G(IslandAnchors.WreckBeach.x + 8f, IslandAnchors.WreckBeach.z);
            yield return G(IslandAnchors.CrabBeachSouth.x, IslandAnchors.CrabBeachSouth.z + 4f);
            yield return IslandAnchors.DockStart + new Vector3(0f, 0.1f, 1.5f);
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                float r = IslandShape.CoastRadius(a) - 10f;
                var p = G(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                if (p.y > 0.5f && p.y < 14f) yield return SafeItemPoint(p);
            }
        }
    }
}

