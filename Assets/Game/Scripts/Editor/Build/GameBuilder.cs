// Oyunu baştan kurar: proje ayarları → ağ/oyuncu/eşya/düşman prefab'ları → MainMenu + Island sahneleri → Build Settings → (isteğe bağlı) exe.
// SADECE menüden (Fener/Kur/...) veya batchmode'dan elle çalışır; kendiliğinden çalışmaz (kullanıcının sahne değişikliklerini ezmesin).
// Batch: tools/unity-run.ps1 -Method Fener.EditorTools.Build.GameBuilder.BuildAllBatch   (BuildPrefabsBatch / BuildScenesBatch / BuildPlayerBatch)
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools.Build
{
    public static class GameBuilder
    {
        public static string BuildDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build"));
        public static string ExePath => Path.Combine(BuildDir, "BeaconKeepers.exe");
        // [DEMO] demo sürümü: FENER_DEMO tanımıyla ayrı klasöre (ilk 3 gece, sonunda "Demo sonu" mektubu)
        public static string DemoBuildDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Build_Demo"));
        public static string DemoExePath => Path.Combine(DemoBuildDir, "BeaconKeepers_Demo.exe");
        // [PLAYGROUND] deneme sürümü: sürüm klasörleri gibi proje kökünün yanında (oyun\BeaconKeepers_Playground_0.15)
        public static string PlaygroundBuildDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../BeaconKeepers_Playground_" + Fener.Core.Playground.Version));
        public static string PlaygroundExePath => Path.Combine(PlaygroundBuildDir, "BeaconKeepers_Playground.exe");

        // ------------------------------------------------------------------ menü
        [MenuItem("Fener/Kur/Her Şeyi Yeniden Kur (Dikkat: sahneleri ezer)", priority = 1)]
        static void MenuBuildAll()
        {
            if (!EditorUtility.DisplayDialog("Fener Bekçileri — Her şeyi yeniden kur",
                "MainMenu ve Island sahneleri ile Prefabs/{Player, Items, Enemies, Gameplay, Network} yeniden üretilecek.\n" +
                "Sahnelerde elle yaptığın değişiklikler EZİLİR. Devam edilsin mi?", "Kur", "Vazgeç")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
        }

        [MenuItem("Fener/Kur/Sadece Prefab'ları Kur", priority = 2)]
        static void MenuPrefabs() { ProjectSetup.ApplyAll(); PrefabFactory.BuildAll(); }

        [MenuItem("Fener/Kur/Sadece Sahneleri Kur (Dikkat: sahneleri ezer)", priority = 3)]
        static void MenuScenes()
        {
            if (!EditorUtility.DisplayDialog("Sahneleri yeniden kur", "MainMenu ve Island yeniden üretilecek; elle yapılan değişiklikler ezilir.", "Kur", "Vazgeç")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildScenes();
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
        }

        [MenuItem("Fener/Kur/Windows Exe Al (Build klasörü)", priority = 20)]
        static void MenuPlayer()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool ok = BuildPlayer();
            EditorUtility.DisplayDialog("Build", ok ? "Exe hazır:\n" + ExePath : "Build başarısız — Console'a bak.", "Tamam");
        }

        [MenuItem("Fener/Kur/Proje Ayarlarını Uygula", priority = 30)]
        static void MenuSettings() { ProjectSetup.ApplyAll(); ProjectSetup.ApplyBuildScenes(); }

        // ------------------------------------------------------------------ batch
        public static void BuildAllBatch() => RunBatch(() => { BuildAll(); return Validate(); });
        public static void BuildPrefabsBatch() => RunBatch(() => { ProjectSetup.ApplyAll(); PrefabFactory.BuildAll(); return true; });
        public static void BuildScenesBatch() => RunBatch(() => { ProjectSetup.ApplyAll(); BuildScenes(); return Validate(); });
        public static void BuildPlayerBatch() => RunBatch(BuildPlayer);
        /// <summary>Hepsini kur + exe al.</summary>
        public static void BuildEverythingBatch() => RunBatch(() => { BuildAll(); return Validate() && BuildPlayer(); });
        public static void ValidateBatch() => RunBatch(Validate);
        /// <summary>[DEMO] Mevcut sahne/prefablarla demo exe al (Build_Demo\BeaconKeepers_Demo.exe).</summary>
        public static void BuildDemoBatch() => RunBatch(() => BuildPlayer(true));
        /// <summary>[PLAYGROUND] Mevcut sahne/prefablarla deneme exe'si (FENER_PLAYGROUND): ..\BeaconKeepers_Playground_0.15\BeaconKeepers_Playground.exe.
        /// Island "hepsi kurulu" modda açılır (Core/Playground, Gameplay/PlaygroundDirector; oyunda F4 menüsü).</summary>
        public static void BuildPlaygroundBatch() => RunBatch(() => BuildPlayer(PlaygroundExePath, "FENER_PLAYGROUND"));

        static void RunBatch(Func<bool> f)
        {
            int code = 0;
            try { if (!f()) code = 1; }
            catch (Exception e) { Debug.LogError("[FENER][Build] HATA: " + e); code = 1; }
            Debug.Log(code == 0 ? "[FENER][Build] Bitti (OK)" : "[FENER][Build] Bitti (HATA)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        // ------------------------------------------------------------------ adımlar
        public static void BuildAll()
        {
            var t0 = DateTime.Now;
            ProjectSetup.ApplyAll();
            PrefabFactory.BuildAll();
            BuildScenes();
            Debug.Log($"[FENER][Build] Her şey kuruldu ({(DateTime.Now - t0).TotalSeconds:F0} sn).");
        }

        public static void BuildScenes()
        {
            SceneFactory.BuildIsland();
            SceneFactory.BuildMainMenu();
            ProjectSetup.ApplyBuildScenes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            ProjectSetup.SetLastOpenedScene(ProjectSetup.MainMenuScene);
        }

        public static bool BuildPlayer() => BuildPlayer(false);

        public static bool BuildPlayer(bool demo) => BuildPlayer(demo ? DemoExePath : ExePath, demo ? "FENER_DEMO" : null);

        static bool BuildPlayer(string exe, string define)
        {
            ProjectSetup.ApplyPlayerSettings();
            ProjectSetup.ApplyBuildScenes();
            string dir = Path.GetDirectoryName(exe);
            // Temiz build: eski ad kalıntıları (KeepItLit.exe, KeepItLit_Data, *_BurstDebugInformation_DoNotShip) birikmesin.
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
            catch (System.Exception e) { Debug.LogWarning("[FENER][Build] Build klasörü temizlenemedi (exe açık olabilir): " + e.Message); }
            Directory.CreateDirectory(dir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.MainMenuScene, ProjectSetup.IslandScene },
                locationPathName = exe,
                extraScriptingDefines = define != null ? new[] { define } : null,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            // Oyuncuya gitmemesi gereken Burst debug klasörünü sil.
            foreach (var d in Directory.GetDirectories(dir, "*_BurstDebugInformation_DoNotShip"))
                try { Directory.Delete(d, true); } catch { }
            Debug.Log($"[FENER][Build] Exe: {s.result} {s.totalSize / (1024 * 1024)} MB, {s.totalTime.TotalSeconds:F0} sn, hata {s.totalErrors}, uyarı {s.totalWarnings} → {exe}");
            return s.result == BuildResult.Succeeded;
        }

        // ------------------------------------------------------------------ doğrulama
        /// <summary>Sahneleri açar, ağ nesnelerini ve referansları denetler.</summary>
        public static bool Validate()
        {
            bool ok = true;
            void Fail(string m) { ok = false; Debug.LogError("[FENER][Build] DOĞRULAMA: " + m); }

            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabFactory.NetworkListPath);
            if (list == null) Fail("NetworkPrefabs listesi yok");
            var hashes = new HashSet<uint>();
            if (list != null)
                foreach (var p in list.PrefabList)
                {
                    var no = p.Prefab != null ? p.Prefab.GetComponent<NetworkObject>() : null;
                    if (no == null) { Fail("Listede NetworkObject'siz prefab: " + p.Prefab); continue; }
                    uint h = GetHash(no);
                    if (h == 0) Fail("GlobalObjectIdHash 0: " + p.Prefab.name);
                    else if (!hashes.Add(h)) Fail("Yinelenen hash: " + p.Prefab.name);
                    if (p.Prefab.GetComponentsInChildren<NetworkObject>(true).Length > 1) Fail("İç içe NetworkObject: " + p.Prefab.name);
                }

            foreach (var path in new[] { ProjectSetup.IslandScene, ProjectSetup.MainMenuScene })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int nos = 0;
                foreach (var no in UnityEngine.Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    nos++;
                    uint h = GetHash(no);
                    if (h == 0) Fail($"{path}: sahne nesnesi hash 0: {no.name}");
                    if (no.GetComponentsInChildren<NetworkObject>(true).Length > 1) Fail($"{path}: iç içe NetworkObject: {no.name}");
                }
                // Eksik referanslar (Missing)
                int missing = 0;
                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    foreach (var c in go.GetComponents<Component>()) if (c == null) { missing++; if (missing < 5) Fail($"{path}: eksik script: {go.name}"); }
                var find = GameObject.Find("SpawnPoints/Players");
                Debug.Log($"[FENER][Build] {path}: {nos} sahne NetworkObject'i, GameObject.Find(SpawnPoints/Players)={(find != null ? "bulundu" : "YOK")}, Respawn etiketli={GameObject.FindGameObjectsWithTag("Respawn").Length}");
                if (path == ProjectSetup.IslandScene)
                {
                    if (UnityEngine.Object.FindFirstObjectByType<Fener.Gameplay.NightManager>() == null) Fail("Island: NightManager yok");
                    if (UnityEngine.Object.FindFirstObjectByType<Fener.Gameplay.PlaygroundDirector>(FindObjectsInactive.Include) == null) Fail("Island: PlaygroundDirector yok"); // [PLAYGROUND]
                    if (UnityEngine.Object.FindFirstObjectByType<Unity.AI.Navigation.NavMeshSurface>()?.navMeshData == null) Fail("Island: NavMesh verisi yok");
                    var lh = UnityEngine.Object.FindFirstObjectByType<Fener.Gameplay.Lighthouse>();
                    if (lh == null || new SerializedObject(lh).FindProperty("beamVisual").objectReferenceValue == null) Fail("Island: Lighthouse.beamVisual boş");
                }
            }
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            Debug.Log(ok ? "[FENER][Build] Doğrulama OK" : "[FENER][Build] Doğrulama HATALI");
            return ok;
        }

        static uint GetHash(NetworkObject no)
        {
            var so = new SerializedObject(no);
            var p = so.FindProperty("GlobalObjectIdHash");
            return p != null ? (uint)p.longValue : 0;
        }
    }

    /// <summary>Proje ilk açıldığında boş sahne açıksa MainMenu'yü açar (bir kez, sahneleri değiştirmez).</summary>
    [InitializeOnLoad]
    static class OpenMainMenuOnFirstLoad
    {
        static OpenMainMenuOnFirstLoad()
        {
            if (Application.isBatchMode || SessionState.GetBool("Fener.OpenedMainMenu", false)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.SetBool("Fener.OpenedMainMenu", true);
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                var s = EditorSceneManager.GetActiveScene();
                if (EditorSceneManager.sceneCount == 1 && string.IsNullOrEmpty(s.path) && !s.isDirty && File.Exists(ProjectSetup.MainMenuScene))
                    EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            };
        }
    }
}
