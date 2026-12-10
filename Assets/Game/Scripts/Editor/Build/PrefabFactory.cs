// Ağ prefab'larını üretir: Oyuncu (+ beden), eşyalar (yakıt, 8 değerli eşya, aletler, el arabası), düşmanlar (hortlak, martı, yengeç,
// bekçi kuşu, gemi), oynanış sistemleri (GameplayRoot, fener/iskele/kulübe sistemleri), NetworkRoot + prefab listesi, GameplayPrefabs, GameBalance.
// Görseller sanat prefab'larının iç içe (nested) örnekleridir: ArtBuild.BuildAll yeniden üretince otomatik güncellenir.
using System.Collections.Generic;
using Fener.AI;
using Fener.Audio;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Visual;
using Fener.Voice;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static Fener.EditorTools.Build.BuildUtil;

namespace Fener.EditorTools.Build
{
    public static class PrefabFactory
    {
        public const string PlayerDir = PrefabRoot + "/Player";
        public const string ItemsDir = PrefabRoot + "/Items";
        public const string EnemiesDir = PrefabRoot + "/Enemies";
        public const string GameplayDir = PrefabRoot + "/Gameplay";

        /// <summary>[M2 UI] Kurulum tabelası boya malzemesi (Fener/SignPaint). Prefab'a bağlı olduğu için build'e girer.</summary>
        public static Material SignPaintMaterial()
        {
            const string path = GameRoot + "/Materials/Mat_SignPaint.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Fener/SignPaint");
            if (sh == null) { Debug.LogError("[FENER][Build] Fener/SignPaint shader yok"); return null; }
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = sh;
            mat.SetColor("_Color", new Color(0.11f, 0.08f, 0.06f, 1f)); // tabela krem boyalı → koyu (is/katran) boya
            mat.SetFloat("_Wear", 0.22f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }
        public const string NetworkDir = PrefabRoot + "/Network";

        public const string PlayerPath = PlayerDir + "/Player.prefab";
        public const string CorpsePath = PlayerDir + "/PlayerCorpse.prefab";
        public const string NetworkRootPath = NetworkDir + "/NetworkRoot.prefab";
        public const string NetworkListPath = NetworkDir + "/NetworkPrefabs.asset";
        public const string GameplayPrefabsPath = SettingsRoot + "/GameplayPrefabs.asset";
        public const string BalancePath = SettingsRoot + "/GameBalance.asset";
        public const string GameplayRootPath = GameplayDir + "/GameplayRoot.prefab";
        public const string LighthouseSysPath = GameplayDir + "/LighthouseSystems.prefab";
        public const string DockSysPath = GameplayDir + "/DockSystems.prefab";
        public const string CabinSysPath = GameplayDir + "/CabinSystems.prefab";
        public const string CampfireSysPath = GameplayDir + "/CampfireSystems.prefab"; // [M2]
        public const string StationSysPath = GameplayDir + "/StationSystems.prefab";   // [M2] kurulumlar
        public const string WheelbarrowPath = ItemsDir + "/Wheelbarrow.prefab";
        public const string AudioManagerPath = PrefabRoot + "/Audio/AudioManager.prefab";

        /// <summary>Değerli eşya tanımı: ad, görsel, kütle, değer, kırılganlık, malzeme, ağırlıklar.</summary>
        struct ValDef
        {
            public string file, visual, display; public float mass; public int value; public float fragility; public ItemMaterial mat;
            public float weight; public int minNight; public float perNight; public float wreckWeight; public string col;
            public ValDef(string file, string visual, string display, float mass, int value, float fragility, ItemMaterial mat, float weight, int minNight, float perNight, float wreckWeight, string col)
            { this.file = file; this.visual = visual; this.display = display; this.mass = mass; this.value = value; this.fragility = fragility; this.mat = mat; this.weight = weight; this.minNight = minNight; this.perNight = perNight; this.wreckWeight = wreckWeight; this.col = col; }
        }

        static readonly ValDef[] Valuables =
        {
            new ValDef("Valuable_MessageBottle", "Item_MessageBottle", "Şişede Mektup", 0.8f, 25, 2.4f, ItemMaterial.Glass, 1.5f, 0, 0f, 0.4f, "capsuleX"),
            new ValDef("Valuable_Vase", "Item_Vase", "Porselen Vazo", 2.5f, 60, 3.0f, ItemMaterial.Ceramic, 1.2f, 0, 0f, 0.6f, "convex"),
            new ValDef("Valuable_Compass", "Item_Compass", "Pirinç Pusula", 1.2f, 45, 0.5f, ItemMaterial.Metal, 1.2f, 0, 0.05f, 1.0f, "box"),
            new ValDef("Valuable_OldClock", "Item_OldClock", "Eski Saat", 6f, 80, 1.2f, ItemMaterial.Wood, 1.0f, 0, 0.05f, 0.8f, "box"),
            new ValDef("Valuable_RumKeg", "Item_RumKeg", "Rom Fıçısı", 24f, 70, 0.35f, ItemMaterial.Wood, 0.8f, 0, 0.05f, 1.0f, "convex"),
            new ValDef("Valuable_CrystalBall", "Item_CrystalBall", "Kristal Küre", 4f, 120, 3.5f, ItemMaterial.Glass, 0.55f, 0, 0.1f, 1.0f, "sphere"),
            new ValDef("Valuable_GoldenBell", "Item_GoldenBell", "Altın Çan", 9f, 150, 0.3f, ItemMaterial.Metal, 0.35f, 0, 0.15f, 1.2f, "convex"),
            new ValDef("Valuable_TreasureChest", "Item_TreasureChest", "Hazine Sandığı", 55f, 230, 0.1f, ItemMaterial.Wood, 0.25f, 1, 0.15f, 1.4f, "box"),
        };

        static GameObject s_Corpse;
        static readonly Dictionary<string, GameObject> s_Built = new Dictionary<string, GameObject>();

        public static void BuildAll()
        {
            s_Built.Clear();
            foreach (var d in new[] { PlayerDir, ItemsDir, EnemiesDir, GameplayDir, NetworkDir, SettingsRoot }) EnsureFolder(d);
            var balance = LoadOrCreateAsset<GameBalance>(BalancePath);
            GameBalance.Current = balance;

            s_Corpse = BuildCorpse();
            var player = BuildPlayer(s_Corpse);

            var gp = LoadOrCreateAsset<GameplayPrefabs>(GameplayPrefabsPath);
            gp.fuelCan = BuildFuel("FuelCan", "Item_FuelCanister", "Yakıt Bidonu", 8f, 36f);   // [0.15.1] publisher: bidon 12 → 36
            gp.fuelBarrel = BuildFuel("FuelBarrel", "Item_FuelBarrel", "Yakıt Varili", 45f, 100f); // [0.15.1] 35 → 100 (iki kişilik = depo dolusu)
            gp.valuables = new List<ValuableEntry>();
            gp.wreckValuables = new List<ValuableEntry>();
            foreach (var v in Valuables)
            {
                var p = BuildValuable(v);
                gp.valuables.Add(new ValuableEntry { prefab = p, weight = v.weight, minNight = v.minNight, weightPerNight = v.perNight });
                if (v.wreckWeight > 0f) gp.wreckValuables.Add(new ValuableEntry { prefab = p, weight = v.wreckWeight, minNight = 0, weightPerNight = 0.05f });
            }
            gp.lantern = BuildLantern();
            gp.flare = BuildFlare();
            gp.wrench = BuildWrench();
            gp.fogWraith = BuildWraith();
            gp.seagull = BuildSeagull();
            gp.crab = BuildCrab();
            gp.keeperBird = BuildKeeperBird();
            gp.ship = BuildShip();
            // [TELGRAF+OMUZ] telgraf görev nesneleri
            gp.telegramBell = s_Built.TryGetValue("Valuable_GoldenBell", out var bellPrefab) ? bellPrefab : null;
            gp.chestKey = BuildChestKey();
            gp.wreckChest = BuildWreckChest();
            gp.wellWinch = BuildWellWinch();
            gp.handCart = BuildHandCart(); // [LEFTOVERS]
            gp.branch = BuildFirewood("Firewood_Branch", "Item_Branch", "Dal", 1.2f, 0.12f, false);     // [M2]
            gp.firewoodLog = BuildFirewood("Firewood_Log", "Item_Firewood", "Odun", 3.5f, 0.35f, true);  // [M2]
            gp.skewerFish = BuildSkewer("Skewer_Fish", "Item_SkewerFish", "Balık şiş");     // [ŞİŞ]
            gp.skewerSucuk = BuildSkewer("Skewer_Sucuk", "Item_SkewerSucuk", "Sucuk şiş");
            gp.pickaxe = BuildSwingTool<Pickaxe>("Pickaxe", "Item_Pickaxe", "Kazma", 2.6f); // [M3] bodrum aletleri
            gp.axe = BuildSwingTool<Axe>("Axe", "Item_Axe", "Balta", 2.2f);
            // [M2] istasyon kurulumları: kit sandığı + parçalar (mancınık agent'ı kendi parçalarını bu listeye ekler)
            gp.kitCrate = BuildKitCrate();
            gp.stationParts = new List<StationPartEntry>
            {
                new StationPartEntry { part = StationPart.PipeShort, prefab = BuildStationPart("Part_PipeShort", "Item_PipeShort", "Kısa Boru", 6f, StationPart.PipeShort, false) },
                new StationPartEntry { part = StationPart.PipeLong, prefab = BuildStationPart("Part_PipeLong", "Item_PipeLong", "Uzun Boru", 26f, StationPart.PipeLong, true) },
                // [M2] varil mancınığı: çerçeve + kol 2 kişi (GripA/B), ağ 1 kişi
                new StationPartEntry { part = StationPart.CatapultFrame, prefab = BuildStationPart("Part_CatapultFrame", "Item_CatapultFrame", "Mancınık Çerçevesi", 30f, StationPart.CatapultFrame, true, true) },
                new StationPartEntry { part = StationPart.CatapultArm, prefab = BuildStationPart("Part_CatapultArm", "Item_CatapultArm", "Mancınık Kolu", 22f, StationPart.CatapultArm, true, true) },
                new StationPartEntry { part = StationPart.CatchNet, prefab = BuildStationPart("Part_CatchNet", "Item_CatchNet", "Yakalama Ağı", 7f, StationPart.CatchNet, false, true) },
                // [M3] sis düdüğü kurulumları (HornBuild.cs): otomatik düdük + martı düdüğü, hepsi 1 kişi
                new StationPartEntry { part = StationPart.HornClockwork, prefab = BuildStationPart("Part_HornClockwork", "Item_HornClockwork", "Düdük Saati", 14f, StationPart.HornClockwork, false, true) },
                new StationPartEntry { part = StationPart.HornBellows, prefab = BuildStationPart("Part_HornBellows", "Item_HornBellows", "Düdük Körüğü", 6f, StationPart.HornBellows, false, true) },
                new StationPartEntry { part = StationPart.GullHut, prefab = BuildStationPart("Part_GullHut", "Item_GullHut", "Martı Kulübesi", 8f, StationPart.GullHut, false, true) },
                new StationPartEntry { part = StationPart.GullHorn, prefab = BuildStationPart("Part_GullHorn", "Item_GullHorn", "Puarlı Korna", 4f, StationPart.GullHorn, false) },
                // [M3] yağlayıcı + kule vinci + zipline/sapan (InstallsM3Build.cs); direk/bom/zipline direkleri 2 kişi (GripA/B)
                new StationPartEntry { part = StationPart.OilerTank, prefab = BuildStationPart("Part_OilerTank", "Item_OilerTank", "Yağ Haznesi", 9f, StationPart.OilerTank, false) },
                new StationPartEntry { part = StationPart.OilerPipe, prefab = BuildStationPart("Part_OilerPipe", "Item_OilerPipe", "Damlatma Borusu", 4f, StationPart.OilerPipe, false) },
                new StationPartEntry { part = StationPart.CraneMast, prefab = BuildStationPart("Part_CraneMast", "Item_CraneMast", "Vinç Direği", 34f, StationPart.CraneMast, true, true) },
                new StationPartEntry { part = StationPart.CraneBoom, prefab = BuildStationPart("Part_CraneBoom", "Item_CraneBoom", "Vinç Bomu", 28f, StationPart.CraneBoom, true, true) },
                new StationPartEntry { part = StationPart.CraneWinch, prefab = BuildStationPart("Part_CraneWinch", "Item_CraneWinch", "Vinç Tamburu", 18f, StationPart.CraneWinch, false) },
                new StationPartEntry { part = StationPart.ZipPosts, prefab = BuildStationPart("Part_ZipPosts", "Item_ZipPosts", "Zipline Direkleri", 30f, StationPart.ZipPosts, true, true) },
                new StationPartEntry { part = StationPart.ZipCable, prefab = BuildStationPart("Part_ZipCable", "Item_ZipCable", "Kablo ve Makara", 10f, StationPart.ZipCable, false) },
                new StationPartEntry { part = StationPart.SlingBand, prefab = BuildStationPart("Part_SlingBand", "Item_SlingBand", "Sapan Lastiği", 3f, StationPart.SlingBand, false, true) },
                // [M4] jeneratör + lamba hattı, fişek rampası, araba rayı, yokuş kızağı (InstallsM4Build.cs); jeneratör/raf/ray/kızak 2 kişi (GripA/B)
                new StationPartEntry { part = StationPart.Generator, prefab = BuildStationPart("Part_Generator", "Item_Generator", "Jeneratör", 40f, StationPart.Generator, true) },
                new StationPartEntry { part = StationPart.CableReel, prefab = BuildStationPart("Part_CableReel", "Item_CableReel", "Kablo Makarası", 8f, StationPart.CableReel, false, true) },
                new StationPartEntry { part = StationPart.LampHead, prefab = BuildStationPart("Part_LampHead", "Item_LampHead", "Lamba Başlıkları", 5f, StationPart.LampHead, false) },
                new StationPartEntry { part = StationPart.FlareRack, prefab = BuildStationPart("Part_FlareRack", "Item_FlareRack", "Fişek Rafı", 24f, StationPart.FlareRack, true, true) },
                new StationPartEntry { part = StationPart.FlareTubes, prefab = BuildStationPart("Part_FlareTubes", "Item_FlareTubes", "Fişek Tüpleri", 6f, StationPart.FlareTubes, false) },
                new StationPartEntry { part = StationPart.FlareCrate, prefab = BuildStationPart("Part_FlareCrate", "Item_FlareCrate", "Fişek Sandığı", 7f, StationPart.FlareCrate, false, true) },
                new StationPartEntry { part = StationPart.RailSection, prefab = BuildStationPart("Part_RailSection", "Item_RailSection", "Ray Parçası", 30f, StationPart.RailSection, true) },
                new StationPartEntry { part = StationPart.BufferStop, prefab = BuildStationPart("Part_BufferStop", "Item_BufferStop", "Ray Tamponu", 12f, StationPart.BufferStop, false, true) },
                new StationPartEntry { part = StationPart.SledRunners, prefab = BuildStationPart("Part_SledRunners", "Item_SledRunners", "Kızak", 22f, StationPart.SledRunners, true, true) },
                new StationPartEntry { part = StationPart.GreaseBucket, prefab = BuildStationPart("Part_GreaseBucket", "Item_GreaseBucket", "Gres Kovası", 6f, StationPart.GreaseBucket, false) },
            };
            EditorUtility.SetDirty(gp);
            var wheelbarrow = BuildWheelbarrow();

            var gameplayRoot = BuildGameplayRoot(gp);
            var lhSys = BuildLighthouseSystems();
            var dockSys = BuildDockSystems();
            var cabinSys = BuildCabinSystems();
            var campfireSys = BuildCampfireSystems(); // [M2]
            var stationSys = BuildStationSystems();   // [M2] kurulum sistemi + boru hattı + depo
            var skewerBasket = BuildSkewerBasket();   // [ŞİŞ]
            var cellarSys = BuildCellarSystems();     // [M3] bodrum kapağı/merdiven/lamba/raf
            var rockfallSys = BuildRockfallSystems(); // [M3] kaya düşmesi

            // Ağ prefab listesi: ağda doğurulan HER prefab
            var list = LoadOrCreateAsset<NetworkPrefabsList>(NetworkListPath);
            var all = new List<GameObject> { player, s_Corpse, wheelbarrow };
            all.AddRange(gp.AllPrefabs());
            all.AddRange(new[] { gameplayRoot, lhSys, dockSys, cabinSys, campfireSys, stationSys, skewerBasket });
            all.AddRange(new[] { cellarSys, rockfallSys }); // [M3]
            all.Add(FogBuild.BuildFogSystems()); // [M3] sis + el sis düdüğü (FogBuild.cs)
            all.Add(WoodBuild.BuildWoodSystems()); // [M4] ağaç kesme + şömine (WoodBuild.cs)
            all.Add(TutorialBuild.BuildTutorialSystems()); // [EĞİTİM] kulübe eğitimi (TutorialBuild.cs)
            all.Add(PlaygroundBuild.BuildPlaygroundSystems()); // [PLAYGROUND] deneme modu (PlaygroundBuild.cs; normal oyunda pasif)
            { var sosLoot = BuildSosLoot(); all.AddRange(sosLoot); all.Add(EclipseBuild.BuildEclipseSystems(sosLoot)); } // [M5 kod] Kör Gece: tutulma + telsiz SOS (EclipseBuild.cs)
            ClearList(list);
            var seen = new HashSet<GameObject>();
            foreach (var p in all) if (p != null && seen.Add(p)) list.Add(new NetworkPrefab { Prefab = p });
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();

            BuildNetworkRoot(list, player, balance);
            AssetDatabase.SaveAssets();
            Debug.Log($"[FENER][Build] Prefab'lar kuruldu: {seen.Count} ağ prefab'ı listede.");
        }

        static void ClearList(NetworkPrefabsList list)
        {
            var copy = new List<NetworkPrefab>(list.PrefabList);
            foreach (var p in copy) list.Remove(p);
        }

        // ================================================================== ortak
        static NetworkTransform AddNetTransform(GameObject go, bool syncScale = false)
        {
            var nt = go.AddComponent<NetworkTransform>();
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = syncScale;
            nt.Interpolate = true;
            return nt;
        }

        static Renderer[] Renderers(GameObject go, bool includeInactive = true) => go.GetComponentsInChildren<Renderer>(includeInactive);

        static GameObject[] AddHats(Transform anchor, float scale)
        {
            var hats = new GameObject[PlayerModelInfo.HatKeys.Length];
            for (int i = 0; i < hats.Length; i++)
            {
                var h = Instance(VisualPrefab("Hat_" + PlayerModelInfo.HatKeys[i]), anchor, Vector3.zero, null, "Hat_" + PlayerModelInfo.HatKeys[i]);
                h.transform.localScale = Vector3.one * scale;
                h.SetActive(false);
                hats[i] = h;
            }
            return hats;
        }

        // ================================================================== oyuncu
        static GameObject BuildPlayer(GameObject corpse)
        {
            var root = new GameObject("Player");
            root.layer = Layers.Player;
            root.AddComponent<NetworkObject>();
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 70f; rb.useGravity = false; rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = 0.35f; cap.height = 1.8f; cap.center = new Vector3(0f, 0.9f, 0f);
            var nt = AddNetTransform(root);
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;

            // Kamera
            var camRoot = Child(root.transform, "CameraRoot", new Vector3(0f, 1.62f, 0f)).transform;
            var camGo = Child(camRoot, "Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 75f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f; cam.allowHDR = true; cam.allowMSAA = true;
            cam.enabled = false;
            var listener = camGo.AddComponent<AudioListener>(); listener.enabled = false;
            var acd = camGo.AddComponent<UniversalAdditionalCameraData>();
            acd.renderPostProcessing = true;
            acd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            acd.antialiasingQuality = AntialiasingQuality.High;
            acd.renderShadows = true;
            var hand = Child(camRoot, "HandAnchor", new Vector3(0.28f, -0.32f, 0.5f)).transform;
            var belt = Child(root.transform, "BeltAnchor", new Vector3(0.24f, 0.92f, 0.2f)).transform;
            Child(root.transform, "NameplateAnchor", PlayerModelInfo.NameplateOffset);

            // Ses (yakınlık sohbeti)
            var voice = Child(root.transform, "Voice", new Vector3(0f, 1.45f, 0.1f));
            var src = voice.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f;
            var lp = voice.AddComponent<AudioLowPassFilter>(); lp.enabled = false;
            var echo = voice.AddComponent<AudioEchoFilter>(); echo.enabled = false;
            voice.AddComponent<VoicePlayback>();

            // Canlı görsel
            var vis = Instance(VisualPrefab("Player_Visual"), root.transform, Vector3.zero, null, "Visual");
            var body = Find(vis.transform, "Body");
            var head = Find(vis.transform, "Head");
            var mouth = Find(vis.transform, "Head/Mouth");
            var hatAnchor = Find(vis.transform, "Head/HatAnchor");
            var hats = AddHats(hatAnchor, 1f);

            // Hayalet görseli
            var ghost = Instance(VisualPrefab("Ghost_Visual"), root.transform, Vector3.zero, null, "GhostVisual");
            var gBody = Find(ghost.transform, "Body");
            var gTail = Find(ghost.transform, "Body/Tail");
            var ghostHats = AddHats(Find(ghost.transform, "Body/HatAnchor"), 0.82f);
            ghost.SetActive(false);
            SetLayerRecursive(vis, Layers.Player);
            SetLayerRecursive(ghost, Layers.Player);

            var pm = LoadOrCreatePhysicMaterial(PlayerDir + "/PM_PlayerFrictionless.asset", 0f, 0f, PhysicsMaterialCombine.Minimum);
            var pc = root.AddComponent<PlayerController>();
            Set(pc, "frictionlessMaterial", pm);
            var look = root.AddComponent<PlayerLook>();
            Set(look, "cameraRoot", camRoot);
            Set(look, "playerCamera", cam);
            Set(look, "hideForOwner", Renderers(vis));
            root.AddComponent<PlayerInteractor>();
            root.AddComponent<PlayerCarry>();
            root.AddComponent<PlayerRagdoll>();
            var life = root.AddComponent<PlayerLife>();
            Set(life, "corpsePrefab", corpse != null ? corpse.GetComponent<NetworkObject>() : null);
            Set(life, "aliveVisualRoot", vis);
            Set(life, "ghostVisualRoot", ghost);
            root.AddComponent<GhostPowers>();
            var inv = root.AddComponent<PlayerInventory>();
            Set(inv, "handAnchor", hand);
            Set(inv, "beltAnchor", belt);
            var cos = root.AddComponent<PlayerCosmetics>();
            Set(cos, "bodyRenderers", new Renderer[] { body.GetComponent<Renderer>() });
            Set(cos, "hats", hats);
            Set(cos, "ghostHats", ghostHats);
            Set(cos, "ghostRenderers", new Renderer[] { gBody.GetComponent<Renderer>(), gTail.GetComponent<Renderer>() });
            var emo = root.AddComponent<PlayerEmotes>();
            Set(emo, "body", body);
            Set(emo, "head", head);
            Set(emo, "leftHand", Find(vis.transform, "HandL"));
            Set(emo, "rightHand", Find(vis.transform, "HandR"));
            Set(emo, "mouth", mouth);
            root.AddComponent<VoiceCapture>();
            return SavePrefab(root, PlayerPath);
        }

        static PhysicsMaterial LoadOrCreatePhysicMaterial(string path, float dyn, float stat, PhysicsMaterialCombine combine)
        {
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m == null) { m = new PhysicsMaterial(System.IO.Path.GetFileNameWithoutExtension(path)); AssetDatabase.CreateAsset(m, path); }
            m.dynamicFriction = dyn; m.staticFriction = stat; m.bounciness = 0f;
            m.frictionCombine = combine; m.bounceCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Ayak sesi / sürtünme için yüzey malzemesi (adı PlayerController ve FootstepSurface tarafından okunur).</summary>
        public static PhysicsMaterial SurfaceMaterial(string surface)
        {
            EnsureFolder(GameplayDir + "/Surfaces");
            float f = surface == "Wood" ? 0.6f : surface == "Stone" ? 0.55f : 0.7f;
            return LoadOrCreatePhysicMaterial($"{GameplayDir}/Surfaces/PM_{surface}.asset", f, f, PhysicsMaterialCombine.Average);
        }

        static GameObject BuildCorpse()
        {
            var root = new GameObject("PlayerCorpse");
            var rb = root.AddComponent<Rigidbody>(); rb.mass = 30f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearDamping = 0.1f; rb.angularDamping = 0.6f;
            root.AddComponent<NetworkObject>();
            AddNetTransform(root);
            root.AddComponent<NetworkRigidbody>();
            var vis = Instance(VisualPrefab("Player_Visual"), root.transform, Vector3.zero, null, "Visual");
            var hats = AddHats(Find(vis.transform, "Head/HatAnchor"), 1f);
            var cap = root.AddComponent<CapsuleCollider>();
            cap.radius = 0.36f; cap.height = 1.75f; cap.center = new Vector3(0f, 0.88f, 0f);
            var g = root.AddComponent<Grabbable>();
            Set(g, "displayName", "Beden");
            Set(g, "mass", 30f);
            Set(g, "material", ItemMaterial.Flesh);
            Set(g, "knocksDownPlayers", false);
            var corpse = root.AddComponent<PlayerCorpse>();
            Set(corpse, "bodyRenderers", new Renderer[] { Find(vis.transform, "Body").GetComponent<Renderer>() });
            Set(corpse, "hats", hats);
            SetLayerRecursive(root, Layers.Item);
            return SavePrefab(root, CorpsePath);
        }

        // ================================================================== eşyalar
        static GameObject ItemBase(string name, string visual, out GameObject vis, float mass)
        {
            var root = new GameObject(name);
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearDamping = 0.05f; rb.angularDamping = 0.25f;
            root.AddComponent<NetworkObject>();
            AddNetTransform(root);
            root.AddComponent<NetworkRigidbody>();
            vis = Instance(VisualPrefab(visual), root.transform, Vector3.zero, null, "Visual");
            return root;
        }

        static void AddItemCollider(GameObject root, GameObject vis, string kind)
        {
            var mf = vis.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : null;
            var b = mesh != null ? mesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.3f);
            switch (kind)
            {
                case "sphere": { var c = root.AddComponent<SphereCollider>(); c.center = b.center; c.radius = Mathf.Max(b.extents.x, b.extents.z, b.extents.y * 0.85f); break; }
                case "capsuleX": { var c = root.AddComponent<CapsuleCollider>(); c.direction = 0; c.center = b.center; c.height = b.size.x; c.radius = Mathf.Max(b.extents.y, b.extents.z); break; }
                case "capsuleY": { var c = root.AddComponent<CapsuleCollider>(); c.direction = 1; c.center = b.center; c.height = b.size.y; c.radius = Mathf.Max(b.extents.x, b.extents.z); break; }
                case "convex": { var c = root.AddComponent<MeshCollider>(); c.sharedMesh = mesh; c.convex = true; break; }
                default: { var c = root.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; break; }
            }
        }

        static Grabbable AddGrabbable(GameObject root, string display, float mass, ItemMaterial mat, bool? requiresTwo = null)
        {
            var g = root.AddComponent<Grabbable>();
            Set(g, "displayName", display);
            Set(g, "mass", mass);
            Set(g, "material", mat);
            if (requiresTwo.HasValue) Set(g, "requiresTwo", requiresTwo.Value);
            return g;
        }

        static GameObject Finish(GameObject root, string path)
        {
            SetLayerRecursive(root, Layers.Item);
            var p = SavePrefab(root, path);
            s_Built[System.IO.Path.GetFileNameWithoutExtension(path)] = p;
            return p;
        }

        static GameObject BuildFuel(string file, string visual, string display, float mass, float capacity)
        {
            var root = ItemBase(file, visual, out var vis, mass);
            AddItemCollider(root, vis, mass >= 40f ? "convex" : "box");
            var g = AddGrabbable(root, display, mass, ItemMaterial.Metal);
            Set(g, "impactSoundOverride", Sfx.ImpactMetal);
            var fc = root.AddComponent<FuelContainer>();
            Set(fc, "capacity", capacity);
            return Finish(root, $"{ItemsDir}/{file}.prefab");
        }

        static GameObject BuildValuable(ValDef v)
        {
            var root = ItemBase(v.file, v.visual, out var vis, v.mass);
            AddItemCollider(root, vis, v.col);
            var g = AddGrabbable(root, v.display, v.mass, v.mat, v.mass >= 40f ? true : (bool?)null);
            if (v.mass >= 40f) Set(g, "holdDistance", 1.9f);
            var val = root.AddComponent<ValuableItem>();
            Set(val, "baseValue", v.value);
            Set(val, "fragility", v.fragility);
            Set(val, "breakSound", v.mat == ItemMaterial.Glass || v.mat == ItemMaterial.Ceramic ? Sfx.BreakGlass : v.mat == ItemMaterial.Metal ? Sfx.ImpactMetal : Sfx.ImpactWood);
            // Karanlıkta fark edilsin diye hafif parıltı
            var sparkle = Instance(Env("FX/FX_Sparkle"), root.transform, Vector3.zero, null, "Sparkle");
            sparkle.transform.localScale = Vector3.one * Mathf.Clamp(vis.GetComponent<MeshFilter>()?.sharedMesh?.bounds.size.magnitude ?? 0.5f, 0.4f, 1.5f);
            return Finish(root, $"{ItemsDir}/{v.file}.prefab");
        }

        // ---------------------------------------------------------------- [TELGRAF+OMUZ] telgraf nesneleri
        static GameObject BuildChestKey()
        {
            var root = ItemBase("ChestKey", "Item_ChestKey", out var vis, 0.6f);
            AddItemCollider(root, vis, "box");
            var g = AddGrabbable(root, "Sandık Anahtarı", 0.6f, ItemMaterial.Metal);
            Set(g, "impactSoundOverride", Sfx.ImpactMetal);
            var sparkle = Instance(Env("FX/FX_Sparkle"), root.transform, Vector3.zero, null, "Sparkle");
            sparkle.transform.localScale = Vector3.one * 0.6f;
            return Finish(root, $"{ItemsDir}/ChestKey.prefab");
        }

        // ---------------------------------------------------------------- [M2] dal / odun (değersiz; kamp ateşi yakıtı)
        static GameObject BuildFirewood(string file, string visual, string display, float mass, float fuel, bool isLog)
        {
            // Görsel prefab'ın kökünde zaten BoxCollider var → kökte ikinci collider eklenmez (sanat notu).
            var root = ItemBase(file, visual, out var vis, mass);
            if (vis.GetComponentInChildren<Collider>(true) == null) AddItemCollider(root, vis, "box");
            AddGrabbable(root, display, mass, ItemMaterial.Wood);
            var fw = root.AddComponent<Firewood>();
            Set(fw, "fuel", fuel);
            Set(fw, "isLog", isLog);
            return Finish(root, $"{ItemsDir}/{file}.prefab");
        }

        /// <summary>[M2] Kamp ateşi ağ nesnesi: sanat prefab'ı (Props/Campfire) + Campfire + hortlak donduran küre ışık + [E] tetiği.</summary>
        static GameObject BuildCampfireSystems()
        {
            var root = new GameObject("CampfireSystems");
            root.AddComponent<NetworkObject>();
            var vis = Instance(Env("Props/Campfire"), root.transform, Vector3.zero, null, "Visual");
            var flames = vis.transform.Find("Flames");
            var light = flames != null ? flames.GetComponentInChildren<Light>(true) : null;
            var lsGo = Child(root.transform, "FireLightSource", new Vector3(0f, 0.8f, 0f));
            var ls = lsGo.AddComponent<LightSource>();
            ls.shape = LightSourceShape.Sphere; ls.range = 5.5f; ls.freezesWraiths = true; ls.requireLineOfSight = true;
            InteractTrigger(root.transform, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 1.3f, 1.9f), "Interact");
            var cf = root.AddComponent<Campfire>();
            Set(cf, "flames", flames);
            var emb = vis.transform.Find("Embers");
            if (emb != null) Set(cf, "embers", emb.gameObject);
            Set(cf, "fireLight", light);
            Set(cf, "flicker", light != null ? light.GetComponent<Flicker>() : null);
            Set(cf, "dropPoint", vis.transform.Find("FuelDropPoint"));
            Set(cf, "lightSource", ls);
            if (flames == null || light == null) Debug.LogError("[FENER][Build] Campfire sanat prefab'ında Flames/FireLight bulunamadı");
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, CampfireSysPath);
        }

        // ---------------------------------------------------------------- [ŞİŞ] easter egg
        public const string SkewerBasketPath = GameplayDir + "/SkewerBasketSystem.prefab";

        static GameObject BuildSkewerBasket()
        {
            var root = new GameObject("SkewerBasketSystem");
            root.AddComponent<NetworkObject>();
            var vis = Instance(Env("Props/SkewerBasket"), root.transform, Vector3.zero, null, "Visual");
            var take = vis.transform.Find("TakePoint");
            InteractTrigger(root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.95f, 0.8f, 0.85f), "Interact");
            var b = root.AddComponent<SkewerBasket>();
            Set(b, "takePoint", take);
            if (take == null) Debug.LogError("[FENER][Build] SkewerBasket sanat prefab'ında TakePoint yok");
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, SkewerBasketPath);
        }

        static GameObject BuildSkewer(string file, string visual, string display)
        {
            var root = ItemBase(file, visual, out var vis, 0.25f);
            if (vis.GetComponentInChildren<Collider>(true) == null) { var c = root.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = 0.06f; c.height = 0.94f; c.center = new Vector3(0f, 0f, 0.47f); }
            var sk = root.AddComponent<Fener.Items.Skewer>();
            Set(sk, "displayName", display);
            Transform F(string n) { var t = vis.transform.Find(n); if (t == null) Debug.LogError($"[FENER][Build] {visual}: '{n}' yok"); return t; }
            Set(sk, "raw", F("Raw") != null ? F("Raw").gameObject : null);
            Set(sk, "cooked", F("Cooked") != null ? F("Cooked").gameObject : null);
            Set(sk, "burnt", F("Burnt") != null ? F("Burnt").gameObject : null);
            Set(sk, "tip", F("Tip"));
            Set(sk, "smokePoint", F("SmokePoint"));
            // kök = sap ucu, +Z çubuk boyu; Grip (z 0.09) ele gelsin.
            // [DEMO CİLA] eskiden (12, -6): çubuk sağ alttan düz ileri-aşağı gidiyor, yemek ateşin sağ altında kalıyordu.
            // Şimdi sağ alttaki elden bakış merkezine doğru (sola 28°, yukarı 20°): uç ≈ kamera (0.10, -0.24, 1.03) →
            // ateşe bakınca balık/sucuk nişangâhın hemen altında, ateşin içinde görünür.
            Set(sk, "handPositionOffset", new Vector3(0f, 0f, -0.09f));
            Set(sk, "handRotationOffset", new Vector3(-20f, -28f, 0f));
            return Finish(root, $"{ItemsDir}/{file}.prefab");
        }

        // ---------------------------------------------------------------- [M2] istasyon kurulumları
        /// <summary>Kurulum parçası (değersiz; sezon boyu yerinde kalır). Görselin kökündeki CapsuleCollider kullanılır.</summary>
        static GameObject BuildStationPart(string file, string visual, string display, float mass, StationPart part, bool twoPerson, bool wood = false)
        {
            var root = ItemBase(file, visual, out var vis, mass);
            if (vis.GetComponentInChildren<Collider>(true) == null) AddItemCollider(root, vis, "box");
            var g = AddGrabbable(root, display, mass, wood ? ItemMaterial.Wood : ItemMaterial.Metal, twoPerson ? true : (bool?)null);
            Set(g, "impactSoundOverride", wood ? Sfx.ImpactWood : Sfx.ImpactMetal);
            if (twoPerson) Set(g, "holdDistance", 1.9f);
            var it = root.AddComponent<StationPartItem>();
            Set(it, "part", part);
            return Finish(root, $"{ItemsDir}/{file}.prefab");
        }

        /// <summary>Kit sandığı (ağda doğar, kapak [E] ile açılır).</summary>
        static GameObject BuildKitCrate()
        {
            var root = new GameObject("KitCrate");
            root.AddComponent<NetworkObject>();
            var vis = Instance(Env("Props/KitCrate"), root.transform, Vector3.zero, null, "Visual");
            var kc = root.AddComponent<KitCrate>();
            Set(kc, "lid", vis.transform.Find("Lid"));
            Set(kc, "partsAnchor", vis.transform.Find("PartsAnchor"));
            if (vis.transform.Find("Lid") == null) Debug.LogError("[FENER][Build] KitCrate sanat prefab'ında Lid yok");
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, $"{GameplayDir}/KitCrate.prefab");
        }

        /// <summary>İstasyon sistemleri (sahnede dünya orijininde): StationManager + büyük depo + boru hattının 5 kazık noktası.
        /// Mancınık agent'ı: buraya "Catapult" Installation'ı + InstallPoint çocuklarını ekler.</summary>
        static GameObject BuildStationSystems()
        {
            var root = new GameObject("StationSystems");
            root.AddComponent<NetworkObject>();
            root.AddComponent<StationManager>();

            // büyük depo (ambar ağılının KB köşesi dışı)
            var depot = ChildAtWorld(root.transform, "FuelDepot", StationAnchors.DepotPos, StationAnchors.DepotYaw);
            var dv = Instance(Env("Props/FuelDepot"), depot.transform, Vector3.zero, null, "Visual");
            var funnel = dv.transform.Find("FunnelPoint");
            var fd = depot.AddComponent<FuelDepot>();
            Set(fd, "funnelPoint", funnel);
            Set(fd, "levelFill", dv.transform.Find("LevelFill"));
            Set(fd, "gaugeNeedle", dv.transform.Find("GaugeNeedle"));
            if (funnel != null) InteractTrigger(depot.transform, depot.transform.InverseTransformPoint(funnel.position), new Vector3(0.9f, 0.9f, 0.9f), "FunnelInteract");
            else Debug.LogError("[FENER][Build] FuelDepot sanat prefab'ında FunnelPoint yok");

            // boru hattı: 5 kazık
            var line = Child(root.transform, "Pipeline");
            var inst = line.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Pipeline);
            var samples = StationAnchors.PipeGroundSamples; int per = StationAnchors.PipeSamplesPerSegment;
            var pts = new List<InstallPoint>();
            for (int k = 0; k < StationAnchors.PipeSegments; k++)
            {
                var pt = ChildAtWorld(line.transform, "PipeInstall_" + (k + 1), StationAnchors.PipeStake(k), 0f);
                var vis = Instance(Env("Props/PipeInstall_" + (k + 1)), pt.transform, Vector3.zero, null, "Visual");
                var ip = pt.AddComponent<InstallPoint>();
                Set(ip, "part", StationAnchors.PipeLongPiece[k] ? StationPart.PipeLong : StationPart.PipeShort);
                var empty = vis.transform.Find("Empty");
                var installed = vis.transform.Find("Installed");
                Set(ip, "emptyRoot", empty != null ? empty.gameObject : null);
                Set(ip, "installedRoot", installed != null ? installed.gameObject : null);
                var fuel = vis.transform.Find("Installed/Fuel");
                Set(ip, "flowVisual", fuel != null ? fuel.gameObject : null);
                var sign = vis.transform.Find("Empty/SignText");
                Set(ip, "signAnchor", sign);
                Set(ip, "signMaterial", SignPaintMaterial()); // [M2 UI]
                if (empty == null || installed == null) Debug.LogError($"[FENER][Build] PipeInstall_{k + 1}: Empty/Installed yok");

                // etkileşim: hat parçası boyunca zemine yakın ince şerit + tabela kutusu (kurulunca kapanır)
                Vector3 a = samples[k * per], b = samples[(k + 1) * per];
                Vector3 dir = b - a;
                var strip = new GameObject("InstallZone"); strip.transform.SetParent(pt.transform, false);
                strip.transform.SetPositionAndRotation((a + b) * 0.5f - Vector3.up * 0.12f, Quaternion.LookRotation(dir.normalized, Vector3.up));
                strip.layer = Layers.Interactable;
                var sb = strip.AddComponent<BoxCollider>(); sb.isTrigger = true; sb.size = new Vector3(0.9f, 0.55f, dir.magnitude + 0.2f);
                var cols = new List<Collider> { sb };
                if (sign != null)
                {
                    var st = new GameObject("SignZone"); st.transform.SetParent(pt.transform, false);
                    st.transform.SetPositionAndRotation(sign.position + Vector3.down * 0.25f, sign.rotation);
                    st.layer = Layers.Interactable;
                    var bc = st.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.7f, 0.9f, 0.35f);
                    cols.Add(bc);
                }
                Set(ip, "interactColliders", cols.ToArray());
                pts.Add(ip);
            }
            Set(inst, "points", pts.ToArray());
            BuildCatapult(root.transform);
            HornBuild.BuildHorns(root.transform); // [M3] otomatik düdük + martı düdüğü (HornBuild.cs)
            InstallsM3Build.BuildAll(root.transform); // [M3] yağlayıcı + kule vinci + zipline/sapan (InstallsM3Build.cs)
            InstallsM4Build.BuildAll(root.transform); // [M4] jeneratör/lambalar, fişek rampası, ray, kızak, boru hattı arızası (InstallsM4Build.cs)
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, StationSysPath);
        }

        /// <summary>[M2] Varil mancınığı: "catapult" Installation (çerçeve → kol → ağ) + BarrelCatapult + kontrol tetikleri.</summary>
        static void BuildCatapult(Transform root)
        {
            var cat = Child(root, "Catapult");
            var inst = cat.AddComponent<Installation>();
            Set(inst, "id", StationCatalog.Catapult);

            // ---- mancınık sahası
            var site = ChildAtWorld(cat.transform, "CatapultSite", StationAnchors.CatapultPos, StationAnchors.CatapultYaw);
            var vis = Instance(Env("Props/CatapultInstall"), site.transform, Vector3.zero, null, "Visual");
            var empty = vis.transform.Find("Empty");
            var installed = vis.transform.Find("Installed");
            var frame = vis.transform.Find("Installed/Frame");
            var arm = vis.transform.Find("Installed/Arm");
            var wheel = vis.transform.Find("Installed/AimWheel");
            var seat = vis.transform.Find("Installed/Arm/BarrelSeat");
            if (empty == null || installed == null || frame == null || arm == null || wheel == null || seat == null) { Debug.LogError("[FENER][Build] CatapultInstall: Empty/Installed/Frame/Arm/AimWheel/BarrelSeat eksik"); return; }
            installed.gameObject.SetActive(true); // parça parça açılır
            frame.gameObject.SetActive(false); arm.gameObject.SetActive(false); wheel.gameObject.SetActive(false);

            // çerçeve noktası (tebeşir + tabela burada)
            var fpGo = Child(site.transform, "FramePoint");
            var fp = fpGo.AddComponent<InstallPoint>();
            Set(fp, "part", StationPart.CatapultFrame);
            Set(fp, "emptyRoot", empty.gameObject);
            Set(fp, "installedRoot", frame.gameObject);
            var sign = vis.transform.Find("Empty/SignText");
            Set(fp, "signAnchor", sign);
            Set(fp, "signMaterial", SignPaintMaterial()); // [M2 UI]
            var fz = InteractTrigger(fpGo.transform, new Vector3(0f, 0.35f, 0f), new Vector3(2.6f, 0.7f, 4.4f), "InstallZone");
            var fcols = new List<Collider> { fz };
            if (sign != null)
            {
                var st = new GameObject("SignZone"); st.transform.SetParent(fpGo.transform, false);
                st.transform.SetPositionAndRotation(sign.position + Vector3.down * 0.25f, sign.rotation);
                st.layer = Layers.Interactable;
                var bc = st.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.7f, 0.9f, 0.35f);
                fcols.Add(bc);
            }
            Set(fp, "interactColliders", fcols.ToArray());

            // kol noktası (çerçeve takılınca açılır; kol + nişan çarkı)
            var apGo = Child(site.transform, "ArmPoint");
            var ap = apGo.AddComponent<InstallPoint>();
            Set(ap, "part", StationPart.CatapultArm);
            Set(ap, "installedRoot", arm.gameObject);
            Set(ap, "extraInstalled", new[] { wheel.gameObject });
            Set(ap, "requires", fp);
            var az = InteractTrigger(apGo.transform, new Vector3(0f, 1.2f, 0f), new Vector3(2.7f, 2.6f, 4.5f), "InstallZone");
            Set(ap, "interactColliders", new Collider[] { az });

            // ---- yakalama ağı
            var netSite = ChildAtWorld(cat.transform, "CatchNetSite", StationAnchors.CatchNetPos, StationAnchors.CatchNetYaw);
            var nvis = Instance(Env("Props/CatchNetInstall"), netSite.transform, Vector3.zero, null, "Visual");
            var nEmpty = nvis.transform.Find("Empty");
            var nInst = nvis.transform.Find("Installed");
            var landing = nvis.transform.Find("Installed/LandingPoint");
            if (nEmpty == null || nInst == null || landing == null) { Debug.LogError("[FENER][Build] CatchNetInstall: Empty/Installed/LandingPoint eksik"); return; }
            var npGo = Child(netSite.transform, "NetPoint");
            var np = npGo.AddComponent<InstallPoint>();
            Set(np, "part", StationPart.CatchNet);
            Set(np, "emptyRoot", nEmpty.gameObject);
            Set(np, "installedRoot", nInst.gameObject);
            var nsign = nvis.transform.Find("Empty/SignText");
            Set(np, "signAnchor", nsign);
            Set(np, "signMaterial", SignPaintMaterial()); // [M2 UI]
            var nz = InteractTrigger(npGo.transform, new Vector3(0f, 0.4f, 0f), new Vector3(3.0f, 0.8f, 2.8f), "InstallZone");
            var ncols = new List<Collider> { nz };
            if (nsign != null)
            {
                var st = new GameObject("SignZone"); st.transform.SetParent(npGo.transform, false);
                st.transform.SetPositionAndRotation(nsign.position + Vector3.down * 0.25f, nsign.rotation);
                st.layer = Layers.Interactable;
                var bc = st.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(0.7f, 0.9f, 0.35f);
                ncols.Add(bc);
            }
            Set(np, "interactColliders", ncols.ToArray());
            Set(inst, "points", new[] { fp, ap, np });

            // ---- işletme: BarrelCatapult + kontrol tetikleri (Installed altında → nişanla döner)
            var bcat = site.AddComponent<BarrelCatapult>();
            Set(bcat, "installation", inst);
            Set(bcat, "aimPivot", installed);
            Set(bcat, "arm", arm);
            Set(bcat, "seat", seat);
            Set(bcat, "wheel", wheel);
            Set(bcat, "netFrame", nInst);
            Set(bcat, "landingPoint", landing);
            var ctl = new List<Collider>();
            void Ctl(string n, Vector3 c, Vector3 s, CatapultControl.Role r)
            {
                var t = InteractTrigger(installed, c, s, n);
                t.enabled = false;
                var cc = t.gameObject.AddComponent<CatapultControl>();
                Set(cc, "role", r); Set(cc, "catapult", bcat);
                ctl.Add(t);
            }
            Vector3 seatL = installed.InverseTransformPoint(seat.position);
            Vector3 hub = installed.InverseTransformPoint(wheel.position);
            Ctl("SeatZone", new Vector3(0f, seatL.y + 0.25f, seatL.z), new Vector3(1.5f, 1.3f, 1.5f), CatapultControl.Role.Seat);
            Ctl("AimRight", hub + new Vector3(0.2f, 0f, 0.36f), new Vector3(0.55f, 1.3f, 0.72f), CatapultControl.Role.AimRight);
            Ctl("AimLeft", hub + new Vector3(0.2f, 0f, -0.36f), new Vector3(0.55f, 1.3f, 0.72f), CatapultControl.Role.AimLeft);
            Ctl("PowerRatchet", new Vector3(-1.28f, 1.0f, 0.55f), new Vector3(0.5f, 1.0f, 0.9f), CatapultControl.Role.Power);
            Ctl("ReleaseRope", new Vector3(-1.28f, 1.0f, -0.75f), new Vector3(0.5f, 1.0f, 0.9f), CatapultControl.Role.Release);
            Set(bcat, "controlColliders", ctl.ToArray());
        }

        static GameObject BuildWreckChest()
        {
            var root = new GameObject("WreckChest");
            root.AddComponent<NetworkObject>();
            var vis = Instance(VisualPrefab("Item_TreasureChest"), root.transform, Vector3.zero, null, "Visual");
            vis.transform.localScale = Vector3.one * 2.4f;
            var mf = vis.GetComponent<MeshFilter>();
            var bnd = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.4f);
            // pivot = sınır kutusu merkezi → kumun üstüne otursun
            vis.transform.localPosition = new Vector3(0f, -bnd.min.y * 2.4f - 0.05f, 0f);
            var col = root.AddComponent<BoxCollider>();
            col.center = vis.transform.localPosition + bnd.center * 2.4f; col.size = bnd.size * 2.4f;
            root.AddComponent<WreckChest>();
            var sparkle = Instance(Env("FX/FX_Sparkle"), root.transform, col.center, null, "Sparkle");
            sparkle.transform.localScale = Vector3.one * 1.4f;
            SetLayerRecursive(root, Layers.Default); // katı gövde; etkileşim ışını Default'a da çarpar
            return SavePrefab(root, $"{GameplayDir}/WreckChest.prefab");
        }

        static GameObject BuildHandCart()
        {
            var root = new GameObject("HandCart");
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 70f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearDamping = 0.6f; rb.angularDamping = 2.5f;
            root.AddComponent<NetworkObject>();
            AddNetTransform(root);
            root.AddComponent<NetworkRigidbody>();
            Instance(VisualPrefab("Item_HandCart"), root.transform, Vector3.zero, null, "Visual");
            var slick = LoadOrCreatePhysicMaterial(SettingsRoot + "/PM_CartWheel.physicMaterial", 0.05f, 0.05f, PhysicsMaterialCombine.Minimum);
            var wood = SurfaceMaterial("wood");
            void Box(string n, Vector3 c, Vector3 s, PhysicsMaterial m) { var go = Child(root.transform, n, c); var bc = go.AddComponent<BoxCollider>(); bc.size = s; bc.sharedMaterial = m; }
            Box("Bed", new Vector3(0f, 0.52f, 0f), new Vector3(1.05f, 0.08f, 1.45f), wood);
            Box("SideL", new Vector3(-0.53f, 0.69f, 0f), new Vector3(0.06f, 0.3f, 1.45f), wood);
            Box("SideR", new Vector3(0.53f, 0.69f, 0f), new Vector3(0.06f, 0.3f, 1.45f), wood);
            Box("Front", new Vector3(0f, 0.69f, 0.71f), new Vector3(1.05f, 0.3f, 0.06f), wood);
            Box("Back", new Vector3(0f, 0.69f, -0.71f), new Vector3(1.05f, 0.3f, 0.06f), wood);
            for (int s = -1; s <= 1; s += 2) { var w = Child(root.transform, s < 0 ? "WheelL" : "WheelR", new Vector3(s * 0.62f, 0.38f, -0.3f)); var sc = w.AddComponent<SphereCollider>(); sc.radius = 0.38f; sc.sharedMaterial = slick; }
            { var leg = Child(root.transform, "Leg", new Vector3(0f, 0.14f, 0.62f)); var sc = leg.AddComponent<SphereCollider>(); sc.radius = 0.14f; sc.sharedMaterial = slick; }
            var cart = root.AddComponent<HandCart>();
            var grips = new Transform[2];
            for (int h = 0; h < 2; h++)
            {
                float x = h == 0 ? -0.4f : 0.4f;
                var g = Child(root.transform, "Grip" + h, new Vector3(x, 0.85f, -1.62f));
                grips[h] = g.transform;
                var trig = InteractTrigger(root.transform, new Vector3(x, 0.95f, -1.6f), new Vector3(0.6f, 1.2f, 0.8f), "Handle" + h); // geniş: arkadan düz bakınca da yakalansın
                var hh = trig.gameObject.AddComponent<HandCartHandle>();
                Set(hh, "handle", h); Set(hh, "cart", cart);
            }
            Set(cart, "grips", grips);
            // binenler: iki koltuk (kasada, arkaya bakar), kapalı başlar (HandCart kararlı kimlikle açar)
            var seatList = new SeatPoint[2];
            var bench = InteractTrigger(root.transform, new Vector3(0f, 0.85f, 0.15f), new Vector3(1.0f, 0.6f, 1.2f), "Seats");
            bench.gameObject.AddComponent<BenchSeat>();
            for (int i = 0; i < 2; i++)
            {
                var sp = Child(bench.transform, "Seat_" + i, Vector3.zero);
                // [A-liste] eskiden yan yana (x ±0.25) ve bank ayarıyla (kalça 0.48 m) oturuluyordu: gövdeler kasanın 0.25 m ÜSTÜNDE
                // havada ve birbirinin içindeydi. Şimdi art arda (kasa 1.45 m boyunda), kasa tabanına oturur, botlar tabanda.
                sp.transform.localPosition = new Vector3(0f, -0.3f, i == 0 ? 0.15f : -0.53f); // ayak noktası kasa üstü (y≈0.55); tetik z=0.15
                sp.transform.localRotation = Quaternion.identity; // yerel -Z bakış = arkaya, iten arkadaşa
                seatList[i] = sp.AddComponent<SeatPoint>();
                seatList[i].Configure(0.02f, 0.0f, 0.28f, 0.02f);
                sp.SetActive(false);
            }
            Set(cart, "seats", seatList);
            SetLayerRecursive(root, Layers.Item);
            foreach (var t in root.GetComponentsInChildren<BoxCollider>(true)) if (t.isTrigger) t.gameObject.layer = Layers.Interactable;
            return SavePrefab(root, $"{ItemsDir}/HandCart.prefab");
        }

        static GameObject BuildWellWinch()
        {
            var root = new GameObject("WellWinch");
            root.AddComponent<NetworkObject>();
            var w = root.AddComponent<WellWinch>();
            var bucket = Instance(Env("Props/Bucket"), root.transform, new Vector3(0f, 0.45f, 0f), null, "Bucket");
            foreach (var c in bucket.GetComponentsInChildren<Collider>(true)) c.enabled = false; // görsel kova: çarpışmasız
            Set(w, "bucket", bucket.transform);
            InteractTrigger(root.transform, new Vector3(0f, 1.2f, 0f), new Vector3(2.5f, 1.5f, 2.5f), "Winch");
            return SavePrefab(root, $"{GameplayDir}/WellWinch.prefab");
        }

        static GameObject BuildLantern()
        {
            var root = ItemBase("Lantern", "Item_Lantern", out var vis, 1.2f);
            AddItemCollider(root, vis, "box");
            var spot = vis.transform.Find("Spot").GetComponent<Light>();
            var cone = vis.transform.Find("LanternCone").gameObject;
            var ls = root.AddComponent<LightSource>();
            ls.shape = LightSourceShape.Cone; ls.range = GameBalance.Current.lanternRange; ls.coneAngle = GameBalance.Current.lanternConeAngle;
            ls.origin = spot.transform; ls.controlledLight = spot; ls.freezesWraiths = true; ls.requireLineOfSight = true;
            var lan = root.AddComponent<Lantern>();
            Set(lan, "displayName", "El Feneri");
            Set(lan, "lightSource", ls);
            Set(lan, "spotLight", spot);
            Set(lan, "glowObject", cone);
            Set(lan, "showOnBelt", true);
            Set(lan, "handPositionOffset", new Vector3(0f, 0.02f, 0.05f));
            Set(lan, "beltPositionOffset", Vector3.zero);
            return Finish(root, $"{ItemsDir}/Lantern.prefab");
        }

        static GameObject BuildFlare()
        {
            var root = ItemBase("Flare", "Item_Flare", out var vis, 0.4f);
            AddItemCollider(root, vis, "capsuleY");
            var glow = vis.transform.Find("Glow").gameObject;
            var sparks = Instance(Env("FX/FX_FlareSparks"), glow.transform, new Vector3(0f, 0.17f, 0f), null, "Sparks");
            var lightGo = Child(root.transform, "FlareLight", new Vector3(0f, 0.2f, 0f));
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.28f, 0.18f); l.intensity = 6f; l.range = GameBalance.Current.flareRadius; l.shadows = LightShadows.None;
            l.enabled = false;
            var ls = root.AddComponent<LightSource>();
            ls.shape = LightSourceShape.Sphere; ls.range = GameBalance.Current.flareRadius; ls.origin = lightGo.transform; ls.controlledLight = l;
            ls.freezesWraiths = true; ls.requireLineOfSight = true;
            var loop = root.AddComponent<AudioSource>();
            loop.playOnAwake = false; loop.loop = true; loop.spatialBlend = 1f; loop.minDistance = 2f; loop.maxDistance = 28f; loop.volume = 0.6f;
            loop.rolloffMode = AudioRolloffMode.Linear;
            var lib = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SettingsRoot + "/SfxLibrary.asset");
            if (lib != null && lib.TryGet("flare_loop", out var e)) loop.clip = e.variations[0];
            var f = root.AddComponent<Fener.Items.Flare>();
            Set(f, "displayName", "İşaret Fişeği");
            Set(f, "lightSource", ls);
            Set(f, "pointLight", l);
            Set(f, "burningFx", glow);
            Set(f, "loopSource", loop);
            Set(f, "handRotationOffset", new Vector3(55f, 0f, 0f));
            Set(f, "handPositionOffset", new Vector3(0f, -0.04f, 0f));
            _ = sparks;
            return Finish(root, $"{ItemsDir}/Flare.prefab");
        }

        static GameObject BuildWrench()
        {
            var root = ItemBase("Wrench", "Item_Wrench", out var vis, 1.5f);
            AddItemCollider(root, vis, "box");
            var w = root.AddComponent<Wrench>();
            Set(w, "displayName", "İngiliz Anahtarı");
            Set(w, "handRotationOffset", new Vector3(-20f, -100f, 15f));
            Set(w, "handPositionOffset", new Vector3(0f, 0.02f, 0.08f));
            return Finish(root, $"{ItemsDir}/Wrench.prefab");
        }

        // ---------------------------------------------------------------- [M3] kazma / balta + bodrum + kaya düşmesi
        /// <summary>Sallanan el aleti. Görsel (Item_Pickaxe/Item_Axe): yerel X = sap, kafa +X ucunda; Grip + StrikePoint; kökte BoxCollider.
        /// Elde: sap yukarı-ileri, vuran uç ileri; Grip ele gelir.</summary>
        static GameObject BuildSwingTool<T>(string file, string visual, string display, float mass) where T : SwingTool
        {
            var root = ItemBase(file, visual, out var vis, mass);
            if (vis.GetComponentInChildren<Collider>(true) == null) AddItemCollider(root, vis, "box");
            var t = root.AddComponent<T>();
            Set(t, "displayName", display);
            var strike = vis.transform.Find("StrikePoint");
            var grip = vis.transform.Find("Grip");
            if (strike == null || grip == null) Debug.LogError($"[FENER][Build] {visual}: Grip/StrikePoint yok");
            Set(t, "strikePoint", strike);
            // kazmanın keski ucu yerel -Y, baltanın ağzı +Y → ikisi de ileri baksın (Euler Z: sap öne eğik)
            Vector3 ro = typeof(T) == typeof(Pickaxe) ? new Vector3(0f, -90f, 65f) : new Vector3(0f, 90f, 115f);
            Vector3 gl = grip != null ? grip.localPosition : new Vector3(-0.3f, 0f, 0f);
            Set(t, "handRotationOffset", ro);
            Set(t, "handPositionOffset", Quaternion.Euler(ro) * -gl + new Vector3(0f, -0.05f, 0.05f));
            return Finish(root, $"{ItemsDir}/{file}.prefab");
        }

        public const string CellarSysPath = GameplayDir + "/CellarSystems.prefab";
        public const string RockfallSysPath = GameplayDir + "/RockfallSystems.prefab";

        /// <summary>Bodrum ağ nesnesi (kök = kulübe pivotu, yaw 0; çocuklar kulübe yereli). Sanat (kapak, lamba, merdiven/raf çapaları)
        /// Island sahnesindeki kulübe prefab'ında; sahne kurucu Cellar alanlarına bağlar. Burada yalnız [E] tetikleri.</summary>
        static GameObject BuildCellarSystems()
        {
            var root = new GameObject("CellarSystems");
            root.AddComponent<NetworkObject>();
            var cellar = root.AddComponent<Cellar>();
            Vector2 hMin = StationAnchors.CellarHatchMin, hMax = StationAnchors.CellarHatchMax;
            float fy = CabinSpec.FloorHeight;
            var lid = InteractTrigger(root.transform, StationAnchors.CellarHingeLocal + new Vector3(0f, 0.03f, -0.45f), new Vector3(hMax.x - hMin.x, 0.14f, hMax.y - hMin.y), "LidTrigger");
            var hole = InteractTrigger(root.transform, new Vector3((hMin.x + hMax.x) * 0.5f, fy - 0.35f, (hMin.y + hMax.y) * 0.5f - 0.05f), new Vector3(hMax.x - hMin.x - 0.08f, 0.55f, hMax.y - hMin.y - 0.15f), "HoleTrigger");
            hole.enabled = false;
            Vector3 lb = Fener.EditorTools.Art.M3Gen.LadderBottom;
            var ladder = InteractTrigger(root.transform, lb + new Vector3(0f, 1.0f, 0.1f), new Vector3(0.9f, 2.0f, 0.7f), "LadderTrigger");
            void Spot(BoxCollider bc, CellarSpot s) { var ci = bc.gameObject.AddComponent<CellarInteract>(); Set(ci, "cellar", cellar); Set(ci, "spot", s); }
            Spot(lid, CellarSpot.Lid); Spot(hole, CellarSpot.Hole); Spot(ladder, CellarSpot.LadderBottom);
            Set(cellar, "lidTrigger", lid.transform);
            Set(cellar, "holeTrigger", hole);
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, CellarSysPath);
        }

        /// <summary>Kaya düşmesi ağ nesnesi (kök dünya orijininde): 3 sanat kayası (Props/Rockfall_1..3) StationAnchors.RockfallPos'ta,
        /// Intact başlangıçta kapalı (Rockfall durumuna göre açılır).</summary>
        static GameObject BuildRockfallSystems()
        {
            var root = new GameObject("RockfallSystems");
            root.AddComponent<NetworkObject>();
            int n = StationAnchors.RockfallDefs.Length;
            var arr = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                var b = Instance(Env("Props/Rockfall_" + (i + 1)), root.transform, StationAnchors.RockfallPos(i), Quaternion.Euler(0f, StationAnchors.RockfallDefs[i].yaw, 0f), "Rockfall_" + (i + 1));
                b.AddComponent<RockfallBoulder>();
                var intact = b.transform.Find("Intact");
                if (intact == null) Debug.LogError($"[FENER][Build] Rockfall_{i + 1}: Intact yok");
                else { Layers.SetColliderLayers(intact.gameObject, Layers.Environment); intact.gameObject.SetActive(false); }
                arr[i] = b.transform;
            }
            var rf = root.AddComponent<Rockfall>();
            Set(rf, "boulders", arr);
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, RockfallSysPath);
        }

        static GameObject BuildWheelbarrow()
        {
            var root = new GameObject("Wheelbarrow");
            var rb = root.AddComponent<Rigidbody>(); rb.mass = 28f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.angularDamping = 0.6f;
            root.AddComponent<NetworkObject>();
            AddNetTransform(root);
            root.AddComponent<NetworkRigidbody>();
            var vis = Instance(Env("Props/Wheelbarrow"), root.transform, Vector3.zero, null, "Visual");
            foreach (var c in vis.GetComponentsInChildren<Collider>(true)) c.enabled = false; // görselin kendi kutusu yerine convex
            var mc = root.AddComponent<MeshCollider>(); mc.sharedMesh = vis.GetComponent<MeshFilter>().sharedMesh; mc.convex = true;
            vis.isStatic = false;
            GameObjectUtility.SetStaticEditorFlags(vis, 0);
            var g = AddGrabbable(root, "El Arabası", 28f, ItemMaterial.Wood);
            Set(g, "holdDistance", 2.0f);
            return Finish(root, WheelbarrowPath);
        }

        // ================================================================== düşmanlar
        static GameObject EnemyBase(string name, string visual, out GameObject vis)
        {
            var root = new GameObject(name);
            root.AddComponent<NetworkObject>();
            AddNetTransform(root);
            vis = Instance(VisualPrefab(visual), root.transform, Vector3.zero, null, "Visual");
            return root;
        }

        static GameObject SaveEnemy(GameObject root, string file)
        {
            SetLayerRecursive(root, Layers.Enemy);
            var p = SavePrefab(root, $"{EnemiesDir}/{file}.prefab");
            s_Built[file] = p;
            return p;
        }

        static GameObject BuildWraith()
        {
            var root = EnemyBase("FogWraith", "Wraith_Visual", out var vis);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var col = root.AddComponent<CapsuleCollider>(); col.isTrigger = true; col.radius = 0.5f; col.height = 2.7f; col.center = new Vector3(0f, 1.35f, 0f);
            var motor = root.AddComponent<AIMotor>();
            Set(motor, "bodyRadius", 0.45f);
            Set(motor, "bodyHeight", 2.6f);
            var fw = root.AddComponent<FogWraith>();
            Set(fw, "visual", vis.GetComponent<WraithVisual>());
            Set(fw, "trembleRoot", Find(vis.transform, "Body"));
            return SaveEnemy(root, "FogWraith");
        }

        static GameObject BuildSeagull()
        {
            var root = EnemyBase("Seagull", "Seagull_Visual", out var vis);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var col = root.AddComponent<SphereCollider>(); col.radius = 0.32f; col.center = new Vector3(0f, 0f, 0.05f);
            // Uyarı gölgesi (yere yansıtılır)
            var shadow = Child(root.transform, "Shadow");
            var quad = Child(shadow.transform, "Blob", Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            quad.transform.localScale = Vector3.one * 1.4f;
            quad.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var mr = quad.AddComponent<MeshRenderer>();
            mr.sharedMaterial = BlobShadowMaterial(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            shadow.SetActive(false);
            var gull = root.AddComponent<Seagull>();
            Set(gull, "shadow", shadow.transform);
            Set(gull, "wings", new[] { Find(vis.transform, "WingL"), Find(vis.transform, "WingR") });
            return SaveEnemy(root, "Seagull");
        }

        static Material BlobShadowMaterial()
        {
            string texPath = EnemiesDir + "/Tex_BlobShadow.png";
            string matPath = EnemiesDir + "/Mat_BlobShadow.mat";
            if (!System.IO.File.Exists(texPath))
            {
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1f, d)) * 0.75f;
                        tex.SetPixel(x, y, new Color(0.04f, 0.05f, 0.1f, a));
                    }
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
                ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.sRGBTexture = true;
                ti.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static GameObject BuildCrab()
        {
            var root = EnemyBase("Crab", "Crab_Visual", out var vis);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 2f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var b = LocalBounds(vis.transform);
            var col = root.AddComponent<BoxCollider>(); col.center = b.center; col.size = new Vector3(b.size.x * 0.85f, Mathf.Max(0.22f, b.size.y), b.size.z * 0.9f);
            var motor = root.AddComponent<AIMotor>();
            Set(motor, "bodyRadius", 0.25f);
            Set(motor, "bodyHeight", 0.35f);
            Set(motor, "maxStep", 0.45f);
            var crab = root.AddComponent<Crab>();
            Set(crab, "claws", new[] { Find(vis.transform, "ClawL"), Find(vis.transform, "ClawR") });
            return SaveEnemy(root, "Crab");
        }

        static GameObject BuildKeeperBird()
        {
            var root = EnemyBase("KeeperBird", "KeeperBird_Visual", out var vis);
            var col = root.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.3f;
            var light = Find(vis.transform, "LanternLight").GetComponent<Light>();
            var ls = light.gameObject.AddComponent<LightSource>();
            ls.shape = LightSourceShape.Sphere; ls.range = 6f; ls.controlledLight = light; ls.freezesWraiths = false;
            var kb = root.AddComponent<KeeperBird>();
            Set(kb, "birdLight", ls);
            Set(kb, "wings", new[] { Find(vis.transform, "WingL"), Find(vis.transform, "WingR") });
            return SaveEnemy(root, "KeeperBird");
        }

        static GameObject BuildShip()
        {
            var root = EnemyBase("Ship", "Ship_Visual", out var vis);
            var lights = new List<GameObject> { Find(vis.transform, "DeckLight").gameObject };
            var hull = vis.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            foreach (var (n, x, mat, col) in new[] { ("NavLight_Port", -1f, "Mat_NavLightRed", new Color(1f, 0.2f, 0.15f)), ("NavLight_Starboard", 1f, "Mat_NavLightGreen", new Color(0.3f, 1f, 0.4f)) })
            {
                var go = Child(root.transform, n, new Vector3(x * hull.extents.x * 0.92f, hull.center.y + hull.extents.y * 0.15f, hull.center.z + hull.extents.z * 0.35f));
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.intensity = 4f; l.range = 14f;
                lights.Add(go);
            }
            var ship = root.AddComponent<Ship>();
            Set(ship, "hullVisual", vis.transform);
            Set(ship, "shipLights", lights.ToArray());
            // [M6] Amiral gemisi görseli (sanat: Visual/Ship_Flagship). Yoksa uyarısız geçilir → Ship normal gövdeyi flagshipScale ile büyütür.
            var flagPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(VisualRoot + "/" + StationAnchors.FlagshipVisualName + ".prefab");
            if (flagPrefab != null)
            {
                var fv = Instance(flagPrefab, root.transform, vis.transform.localPosition, vis.transform.localRotation, "FlagshipVisual");
                Transform Deep(Transform t, string n) { if (t.name == n) return t; foreach (Transform c in t) { var r = Deep(c, n); if (r != null) return r; } return null; }
                Vector3 LocalPos(Transform t) => fv.transform.InverseTransformPoint(t.position);
                var flagLights = new List<GameObject>();
                foreach (var n in new[] { StationAnchors.FlagshipDeckLightName, StationAnchors.FlagshipDeckLightForeName, StationAnchors.FlagshipSpotlightName, StationAnchors.FlagshipBeamName })
                { var t = Deep(fv.transform, n); if (t != null) flagLights.Add(t.gameObject); }
                // seyir ışıkları: yan fenerler Bow/Stern arasında (posta gemisiyle aynı oran), gövde genişliği Hull sınırından; direk feneri MastTop_Fore
                var fHull = Deep(fv.transform, StationAnchors.FlagshipHullName);
                var fmf = fHull != null ? fHull.GetComponent<MeshFilter>() : null;
                Bounds hb = fmf != null && fmf.sharedMesh != null ? fmf.sharedMesh.bounds : new Bounds(new Vector3(0f, 2f, 0f), new Vector3(10f, 6f, 40f));
                Vector3 hc = fHull != null ? fv.transform.InverseTransformPoint(fHull.TransformPoint(hb.center)) : hb.center;
                Vector3 he = fHull != null ? Vector3.Scale(hb.extents, fHull.lossyScale) : hb.extents;
                var bow = Deep(fv.transform, StationAnchors.FlagshipBowName); var stern = Deep(fv.transform, StationAnchors.FlagshipSternName);
                float navZ = bow != null && stern != null ? Mathf.Lerp(LocalPos(stern).z, LocalPos(bow).z, 0.675f) : hc.z + he.z * 0.35f;
                foreach (var (n, x, col) in new[] { ("NavLight_Port", -1f, new Color(1f, 0.2f, 0.15f)), ("NavLight_Starboard", 1f, new Color(0.3f, 1f, 0.4f)) })
                {
                    var go = Child(fv.transform, n, new Vector3(hc.x + x * he.x * 0.92f, hc.y + he.y * 0.15f, navZ));
                    var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.intensity = 5f; l.range = 20f;
                    flagLights.Add(go);
                }
                var mast = Deep(fv.transform, StationAnchors.FlagshipMastTopNames[0]);
                if (mast != null)
                {
                    var go = Child(fv.transform, "NavLight_Masthead", LocalPos(mast) + Vector3.up * 0.3f);
                    var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.95f, 0.85f); l.intensity = 4f; l.range = 18f;
                    flagLights.Add(go);
                }
                fv.SetActive(false);
                Set(ship, "flagshipVisual", fv.transform);
                Set(ship, "flagshipLights", flagLights.ToArray());
                Set(ship, "mailOnlyLights", lights.GetRange(1, lights.Count - 1).ToArray()); // eski gövdeye göre konumlu yan fenerler: amiralde kapanır
            }
            BuildUtil.SetLayerRecursive(root, 0);
            var p = SavePrefab(root, $"{EnemiesDir}/Ship.prefab");
            s_Built["Ship"] = p;
            return p;
        }

        // ================================================================== oynanış sistemleri
        static GameObject BuildGameplayRoot(GameplayPrefabs gp)
        {
            var root = new GameObject("GameplayRoot");
            root.AddComponent<NetworkObject>();
            root.AddComponent<NightManager>();
            root.AddComponent<ModifierSystem>();
            root.AddComponent<RogueWave>();
            var sd = root.AddComponent<SpawnDirector>();
            Set(sd, "prefabs", gp);
            root.AddComponent<BreakdownDirector>();
            root.AddComponent<TelegramDirector>(); // [TELGRAF+OMUZ]
            root.AddComponent<ShipManager>();
            root.AddComponent<OceanBounds>();
            return SavePrefab(root, GameplayRootPath);
        }

        static BoxCollider InteractTrigger(Transform parent, Vector3 localCenter, Vector3 size, string name = "Interact")
        {
            var go = Child(parent, name, localCenter);
            go.layer = Layers.Interactable;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            return bc;
        }

        static GameObject BuildLighthouseSystems()
        {
            Vector3 b = IslandAnchors.LighthouseBase;
            var root = new GameObject("LighthouseSystems");
            root.AddComponent<NetworkObject>();
            var lh = root.AddComponent<Lighthouse>();
            Vector3 L(Vector3 world) => world - b;

            // Yakıt ağzı (doğu yüzü)
            var intake = ChildAtWorld(root.transform, "FuelIntake", L(IslandAnchors.FuelIntakePos), 90f);
            var intakeVis = Instance(Env("Props/FuelIntakeRig"), intake.transform, Vector3.zero, null, "Visual");
            var pour = Child(intake.transform, "PourPoint", new Vector3(0f, 1.0f, -0.17f));
            var fi = intake.AddComponent<FuelIntake>();
            Set(fi, "pourPoint", pour.transform);
            _ = intakeVis;

            // Boru sızıntısı (vana)
            var pipe = ChildAtWorld(root.transform, "PipeLeak", L(IslandAnchors.PipeLeakPos), IslandAnchors.PipeLeakYaw); // [POLISH] ön yüz dışarı
            Instance(Env("Props/PipeValveRig"), pipe.transform, Vector3.zero, null, "Visual");
            var pipeTrig = InteractTrigger(pipe.transform, new Vector3(0f, 0.7f, -0.3f), new Vector3(1.4f, 1.5f, 1.2f));
            var pl = pipe.AddComponent<PipeLeak>();
            Set(pl, "locationName", "kule dibi");
            Set(pl, "interactCollider", pipeTrig);
            Set(pl, "soundPoint", pipe.transform.Find("Visual/PipeValve_Wheel"));
            // [POLISH] sızıntı varken damla + buhar efekti (Breakdown.brokenVisuals)
            var leakFx = Instance(Env("FX/FX_PipeLeak"), pipe.transform, new Vector3(0.21f, 1.0f, 0.02f), null, "LeakFx");
            leakFx.SetActive(false);
            Set(pl, "brokenVisuals", new GameObject[] { leakFx });

            // Lamba odası: dişli kolu, mercek, ruh çanı
            Vector3 top = IslandAnchors.LighthouseTop;
            var crankPos = IslandAnchors.GearCrankPos;
            var crank = ChildAtWorld(root.transform, "GearJam", L(crankPos), YawTo(crankPos, top));
            var crankVis = Instance(Env("Props/GearCrankRig"), crank.transform, Vector3.zero, null, "Visual");
            var crankTrig = InteractTrigger(crank.transform, new Vector3(0f, 0.75f, 0.1f), new Vector3(1.2f, 1.5f, 1.1f));
            var gj = crank.AddComponent<GearJam>();
            Set(gj, "locationName", "lamba odası");
            Set(gj, "interactCollider", crankTrig);
            Set(gj, "crankHandle", crankVis.transform.Find("GearCrank_Handle"));
            Set(gj, "repairLoopSfx", "crank_ratchet");

            var lens = Child(root.transform, "SootyLens", L(IslandAnchors.LampGlassPos));
            var lensTrig = Child(lens.transform, "Interact");
            lensTrig.layer = Layers.Interactable;
            var ls = lensTrig.AddComponent<SphereCollider>(); ls.isTrigger = true; ls.radius = 1.4f; // [LEFTOVERS] mercek korkuluğu collider'ı (r 1.12) dışından ışın tetiğe önce çarpsın (eski 1.05 → silinemiyordu)
            var sl = lens.AddComponent<SootyLens>();
            Set(sl, "locationName", "lamba odası");
            Set(sl, "interactCollider", ls);
            Set(sl, "repairLoopSfx", "wipe");

            var bellPos = IslandAnchors.SpiritBellPos;
            var bell = ChildAtWorld(root.transform, "ReviveBell", L(bellPos), YawTo(bellPos, top));
            var bellVis = Instance(Env("Props/SpiritBell"), bell.transform, Vector3.zero, null, "Visual");
            var revive = ChildAtWorld(bell.transform, "RevivePoint", Vector3.zero, 0f);
            revive.transform.localPosition = new Vector3(0f, 0.05f, 0.6f); // [QA FIX] mercek korkuluğunun (r 1.12) dışında kalsın
            revive.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var room = Child(root.transform, "LampRoomVolume", new Vector3(0f, LighthouseSpec.DeckTop + 1.7f, 0f));
            room.layer = Layers.IgnoreRaycast;
            var rc = room.AddComponent<BoxCollider>(); rc.isTrigger = true;
            rc.size = new Vector3(LighthouseSpec.LampRoomRadius * 2f, 3.4f, LighthouseSpec.LampRoomRadius * 2f);
            var rb = bell.AddComponent<ReviveBell>();
            Set(rb, "roomVolume", rc);
            Set(rb, "revivePoint", revive.transform);
            Set(rb, "bellVisual", bellVis.transform.Find("SpiritBell_Bell"));

            // Kule içi güvenli bölge (lamba odası dahil)
            var safe = Child(root.transform, "SafeZone_Tower", Vector3.zero);
            safe.layer = Layers.IgnoreRaycast;
            var sc = safe.AddComponent<CapsuleCollider>(); sc.isTrigger = true;
            sc.radius = LighthouseSpec.TowerBaseRadius - LighthouseSpec.WallThickness - 0.1f;
            sc.height = LighthouseSpec.DeckTop + 3.6f; sc.center = new Vector3(0f, sc.height * 0.5f, 0f);
            var sz = safe.AddComponent<SafeZone>();
            Set(sz, "volume", sc);
            Set(sz, "zoneName", "Fener Kulesi");

            var lampPoint = Child(root.transform, "LampPoint", new Vector3(0f, LighthouseSpec.LensCenterHeight, 0f));
            Set(lh, "lampPoint", lampPoint.transform);
            Set(lh, "intakePoint", intake.transform);

            AddHingedDoors(root.transform, b, Fener.EditorTools.Art.DoorsGen.Building.Lighthouse); // [Kapılar]

            SetEnvFlagsDynamic(root);
            return SavePrefab(root, LighthouseSysPath);
        }

        static GameObject BuildDockSystems()
        {
            Vector3 b = IslandAnchors.DockEnd;
            var root = new GameObject("DockSystems");
            root.AddComponent<NetworkObject>();
            Vector3 L(Vector3 w) => w - b;

            // Teslim sandığı: açık üstlü kutu (içine eşya düşsün)
            var chest = ChildAtWorld(root.transform, "DeliveryChest", L(IslandAnchors.DeliveryChestPos), 180f);
            var chestVis = Instance(Env("Props/DeliveryChestRig"), chest.transform, Vector3.zero, null, "Visual");
            foreach (var c in chestVis.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var walls = Child(chest.transform, "Walls");
            walls.layer = Layers.Environment;
            var wood = SurfaceMaterial("Wood");
            void Wall(Vector3 c, Vector3 s) { var bc = walls.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; bc.sharedMaterial = wood; }
            Wall(new Vector3(0f, 0.06f, 0f), new Vector3(1.46f, 0.12f, 0.88f));
            Wall(new Vector3(0f, 0.36f, -0.42f), new Vector3(1.5f, 0.72f, 0.08f));
            Wall(new Vector3(0f, 0.36f, 0.42f), new Vector3(1.5f, 0.72f, 0.08f));
            Wall(new Vector3(-0.72f, 0.36f, 0f), new Vector3(0.08f, 0.72f, 0.9f));
            Wall(new Vector3(0.72f, 0.36f, 0f), new Vector3(0.08f, 0.72f, 0.9f));
            var dep = Child(chest.transform, "DepositVolume", new Vector3(0f, 0.62f, 0f));
            dep.layer = Layers.IgnoreRaycast;
            var dc = dep.AddComponent<BoxCollider>(); dc.isTrigger = true; dc.size = new Vector3(1.36f, 1.0f, 0.78f);
            var del = chest.AddComponent<DeliveryChest>();
            Set(del, "depositVolume", dc);
            Set(del, "lid", chestVis.transform.Find("DeliveryChest_Lid"));

            // Sis düdüğü
            var horn = ChildAtWorld(root.transform, "FogHorn", L(IslandAnchors.FogHornPos), 180f);
            Instance(Env("Props/FogHorn"), horn.transform, Vector3.zero, null, "Visual");
            var hornTrig = InteractTrigger(horn.transform, new Vector3(0f, 0.9f, 0f), new Vector3(1.3f, 1.9f, 1.4f));
            var fh = horn.AddComponent<FogHornBroken>();
            Set(fh, "locationName", "iskele");
            Set(fh, "interactCollider", hornTrig);
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, DockSysPath);
        }

        static GameObject BuildCabinSystems()
        {
            Vector3 b = IslandAnchors.CabinBase;
            float fy = CabinSpec.FloorHeight;
            var root = new GameObject("CabinSystems");
            root.AddComponent<NetworkObject>();
            Vector3 L(Vector3 w) => w - b;

            // Vardiya çanı
            var bell = ChildAtWorld(root.transform, "ShiftBell", L(IslandAnchors.CabinShiftBell), -30f);
            var bellVis = Instance(Env("Props/ShiftBell"), bell.transform, Vector3.zero, null, "Visual");
            var sb = bell.AddComponent<ShiftBell>();
            Set(sb, "bellVisual", bellVis.transform.Find("ShiftBell_Bell"));

            // Dükkân panosu (arka duvar)
            var shop = ChildAtWorld(root.transform, "Shop", L(IslandAnchors.CabinShopBoard), 0f);
            Instance(Env("Props/ShopBoard"), shop.transform, Vector3.zero, null, "Visual");
            shop.AddComponent<Shop>();

            // Hazırlık panosu (ön duvar, kapının sağı, içe bakar)
            var ready = ChildAtWorld(root.transform, "ReadyBoard", new Vector3(1.2f, fy + 0.62f, -CabinSpec.Depth * 0.5f + 0.26f), 180f);
            var readyVis = Instance(Env("Props/ShopBoard"), ready.transform, Vector3.zero, null, "Visual");
            readyVis.transform.localScale = Vector3.one * 0.5f;
            var markers = new GameObject[4];
            var green = LoadAsset<Material>(GameRoot + "/Materials/Mat_NavLightGreen.mat");
            var sphere = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            for (int i = 0; i < 4; i++)
            {
                var m = Child(ready.transform, "ReadyMarker_" + i, new Vector3(-0.27f + i * 0.18f, 1.05f, -0.06f));
                m.transform.localScale = Vector3.one * 0.075f;
                m.AddComponent<MeshFilter>().sharedMesh = sphere;
                var r = m.AddComponent<MeshRenderer>(); r.sharedMaterial = green; r.shadowCastingMode = ShadowCastingMode.Off;
                m.SetActive(false);
                markers[i] = m;
            }
            var rbd = ready.AddComponent<ReadyBoard>();
            Set(rbd, "readyMarkers", markers);

            // Değiştirici panoları (batı duvarı, yatağın üstü, doğuya bakar)
            var glow = LoadAsset<Material>(GameRoot + "/Materials/Mat_LampGlow.mat");
            for (int i = 0; i < 3; i++)
            {
                var mb = ChildAtWorld(root.transform, "ModifierBoard_" + i, new Vector3(-CabinSpec.Width * 0.5f + 0.27f, fy + 0.85f, new[] { -0.32f, 0.45f, 2.6f }[i]), -90f);
                var vis = Instance(Env("Props/ShopBoard"), mb.transform, Vector3.zero, null, "Offer");
                vis.transform.localScale = Vector3.one * 0.42f;
                var lead = Child(mb.transform, "LeadingMarker", new Vector3(0f, 1.18f, -0.06f));
                lead.transform.localScale = Vector3.one * 0.08f;
                lead.AddComponent<MeshFilter>().sharedMesh = sphere;
                var lr = lead.AddComponent<MeshRenderer>(); lr.sharedMaterial = glow; lr.shadowCastingMode = ShadowCastingMode.Off;
                lead.SetActive(false);
                var mine = Child(mb.transform, "MyVoteMarker", new Vector3(0.36f, 0.58f, -0.06f));
                mine.transform.localScale = Vector3.one * 0.06f;
                mine.AddComponent<MeshFilter>().sharedMesh = sphere;
                var mr = mine.AddComponent<MeshRenderer>(); mr.sharedMaterial = green; mr.shadowCastingMode = ShadowCastingMode.Off;
                mine.SetActive(false);
                var board = mb.AddComponent<ModifierBoard>();
                Set(board, "optionIndex", i);
                Set(board, "offerVisualRoot", vis);
                Set(board, "leadingMarker", lead);
                Set(board, "myVoteMarker", mine);
            }

            // Kulübe güvenli bölgesi
            var safe = Child(root.transform, "SafeZone_Cabin", L(IslandAnchors.CabinSafeZoneCenter));
            safe.layer = Layers.IgnoreRaycast;
            var bc = safe.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = IslandAnchors.CabinSafeZoneSize - new Vector3(0.3f, 0f, 0.3f);
            var sz = safe.AddComponent<SafeZone>();
            Set(sz, "volume", bc);
            Set(sz, "zoneName", "Kulübe");

            // Veranda lambası: hortlağı kapıda dondurur (GDD: kulübe lambası)
            var porch = Child(root.transform, "PorchLampLight", new Vector3(1.05f, 2.6f, -3.85f));
            var pls = porch.AddComponent<LightSource>();
            pls.shape = LightSourceShape.Sphere; pls.range = 6.5f; pls.freezesWraiths = true; pls.requireLineOfSight = true;

            // [Kapılar] kulübe kapısı + ambar çift kanadı (ambarın ağ sistemi yok; kulübe sisteminin altında, dünya konumunda)
            AddHingedDoors(root.transform, b, Fener.EditorTools.Art.DoorsGen.Building.Cabin, Fener.EditorTools.Art.DoorsGen.Building.Barn);
            SetEnvFlagsDynamic(root);
            return SavePrefab(root, CabinSysPath);
        }

        /// <summary>[Kapılar] Menteşeli kapılar: kök = menteşe (HingedDoor), "Leaf" = dönen kanat (görsel + Interactable katmanında katı kutu:
        /// NavMesh pişirmesi yalnız Default/Environment topladığı için yolu kesmez; oyuncu/etkileşim ışını/emote kamerası çarpar).
        /// Varsayılan: KAPALI (startOpen=false); kulübe dış kapısı hubLock=true (çandan önce / şafaktan sonra kilitli).</summary>
        static void AddHingedDoors(Transform root, Vector3 rootWorld, params Fener.EditorTools.Art.DoorsGen.Building[] which)
        {
            var set = new HashSet<Fener.EditorTools.Art.DoorsGen.Building>(which);
            foreach (var d in Fener.EditorTools.Art.DoorsGen.Defs)
            {
                if (!set.Contains(d.building)) continue;
                Vector3 hinge = Fener.EditorTools.Art.DoorsGen.BaseOf(d.building) + d.hingeLocal - rootWorld;
                var door = ChildAtWorld(root, d.name, hinge, d.yaw);
                var leaf = Child(door.transform, "Leaf");
                Instance(Env("Props/" + d.model), leaf.transform, Vector3.zero, null, "Visual");
                var colGo = Child(leaf.transform, "Collider", new Vector3(d.size.x * 0.5f, d.size.y * 0.5f, 0f));
                colGo.layer = Layers.Interactable;
                var bc = colGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(d.size.x, d.size.y, d.size.z + 0.04f);
                var hd = door.AddComponent<HingedDoor>();
                Set(hd, "leaf", leaf.transform);
                Set(hd, "leafSize", d.size);
                Set(hd, "openAngle", d.openAngle);
                Set(hd, "autoOpenSign", d.autoOpenSign);
                Set(hd, "hubLock", d.building == Fener.EditorTools.Art.DoorsGen.Building.Cabin); // v0.11: kulübe kilidi
                Set(hd, "startOpen", false);
            }
        }

        static void SetEnvFlagsDynamic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        // ================================================================== ağ kökü
        static void BuildNetworkRoot(NetworkPrefabsList list, GameObject player, GameBalance balance)
        {
            var root = new GameObject("NetworkRoot");
            root.SetActive(false);
            var nm = root.AddComponent<NetworkManager>();
            var utp = root.AddComponent<UnityTransport>();
            utp.SetConnectionData("127.0.0.1", 7777, "0.0.0.0");
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = utp,
                TickRate = 30,
                ConnectionApproval = true,
                EnableSceneManagement = true,
                ClientConnectionBufferTimeout = 15,
                ForceSamePrefabs = true,
            };
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists = new List<NetworkPrefabsList> { list };
            nm.RunInBackground = true;
            nm.LogLevel = LogLevel.Normal;
            var cm = root.AddComponent<ConnectionManager>();
            Set(cm, "playerPrefab", player.GetComponent<NetworkObject>());
            Set(cm, "balance", balance);
            root.AddComponent<VoiceNetwork>();
            root.SetActive(true);
            SavePrefab(root, NetworkRootPath);
        }

        // ================================================================== [M5 kod] Kör Gece: SOS enkaz eşyaları
        // Sanat adları (Visual/<ad>): listedeki İLK var olan kullanılır; hiçbiri yoksa mevcut bir değerli eşya görseli yer tutucu olur
        // (sanat gelince BuildAllBatch yeniden çalışınca isimle bağlanır). İki kişilik olanlar requiresTwo (GripA/B varsa sanattan).
        struct SosLootDef
        {
            public string file, display, fallback, col; public string[] visuals; public float mass, fragility; public int value; public ItemMaterial mat; public bool two;
            public SosLootDef(string file, string[] visuals, string fallback, string display, float mass, int value, float fragility, ItemMaterial mat, string col, bool two)
            { this.file = file; this.visuals = visuals; this.fallback = fallback; this.display = display; this.mass = mass; this.value = value; this.fragility = fragility; this.mat = mat; this.col = col; this.two = two; }
        }

        // Sanat (StationAnchors.M5ValuableVisuals): Item_GoldIngotCrate (iki kişilik), Item_ShipBell, Item_SilverCompass, Item_SpyglassBrass.
        static readonly SosLootDef[] SosLoot =
        {
            new SosLootDef("SosLoot_GoldIngotCrate", new[] { "Item_GoldIngotCrate" }, "Item_TreasureChest", "Külçe Sandığı", 50f, 200, 0.1f, ItemMaterial.Metal, "box", true),
            new SosLootDef("SosLoot_ShipBell", new[] { "Item_ShipBell" }, "Item_GoldenBell", "Gemi Çanı", 9f, 90, 0.3f, ItemMaterial.Metal, "convex", false),
            new SosLootDef("SosLoot_SilverCompass", new[] { "Item_SilverCompass" }, "Item_Compass", "Gümüş Pusula", 1.2f, 75, 0.8f, ItemMaterial.Metal, "box", false),
            new SosLootDef("SosLoot_Spyglass", new[] { "Item_SpyglassBrass" }, "Item_Compass", "Pirinç Dürbün", 1.5f, 70, 1.6f, ItemMaterial.Metal, "capsuleX", false),
        };
        /// <summary>[M5] SOS enkaz eşyası prefab'ları (Items/SosLoot_*). EclipseBuild.BuildEclipseSystems bunları SosDirector'a verir.</summary>
        static List<GameObject> BuildSosLoot()
        {
            var list = new List<GameObject>();
            foreach (var d in SosLoot)
            {
                string visual = null;
                foreach (var v in d.visuals) if (AssetDatabase.LoadAssetAtPath<GameObject>(VisualRoot + "/" + v + ".prefab") != null) { visual = v; break; }
                if (visual == null) { visual = d.fallback; Debug.Log($"[FENER][Build] SOS eşyası {d.file}: sanat yok ({string.Join("/", d.visuals)}) → yer tutucu {d.fallback}"); }
                var root = ItemBase(d.file, visual, out var vis, d.mass);
                if (vis.GetComponentInChildren<Collider>(true) == null)
                {
                    if (vis.GetComponent<MeshFilter>() != null) AddItemCollider(root, vis, d.col);
                    else
                    {
                        // çocuk mesh'li sanat: renderer sınırlarından kutu
                        var rs = vis.GetComponentsInChildren<Renderer>(true);
                        var b = new Bounds(Vector3.zero, Vector3.one * 0.4f); bool any = false;
                        foreach (var r in rs) { var lb = new Bounds(root.transform.InverseTransformPoint(r.bounds.center), r.bounds.size); if (!any) { b = lb; any = true; } else b.Encapsulate(lb); }
                        var c = root.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size;
                    }
                }
                var g = AddGrabbable(root, d.display, d.mass, d.mat, d.two ? true : (bool?)null);
                if (d.two) Set(g, "holdDistance", 1.9f);
                Set(g, "impactSoundOverride", d.mat == ItemMaterial.Metal ? Sfx.ImpactMetal : Sfx.ImpactWood);
                var val = root.AddComponent<ValuableItem>();
                Set(val, "baseValue", d.value);
                Set(val, "fragility", d.fragility);
                Set(val, "breakSound", d.mat == ItemMaterial.Metal ? Sfx.ImpactMetal : Sfx.ImpactWood);
                var sparkle = Instance(Env("FX/FX_Sparkle"), root.transform, Vector3.zero, null, "Sparkle");
                sparkle.transform.localScale = Vector3.one * (d.two ? 1.3f : 0.7f);
                list.Add(Finish(root, $"{ItemsDir}/{d.file}.prefab"));
            }
            return list;
        }
    }
}
