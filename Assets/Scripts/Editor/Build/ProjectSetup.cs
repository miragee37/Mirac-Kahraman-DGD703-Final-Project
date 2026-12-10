// Proje ayarları: ürün/şirket adı, pencere modu, arka planda çalışma, renk uzayı, katmanlar (GDD 10), fizik çarpışma matrisi,
// kalite seviyesi (PC_RPAsset), açılış ekranı, Build Settings sahne listesi. Idempotent; GameBuilder çağırır.
using System.Collections.Generic;
using Fener.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Build
{
    public static class ProjectSetup
    {
        // [UI/UX] Build sırası: 0 Splash → 1 MainMenu → 2 Game (eski adı Island).
        public const string SplashScene = BuildUtil.ScenesRoot + "/Splash.unity";
        public const string MainMenuScene = BuildUtil.ScenesRoot + "/MainMenu.unity";
        public const string IslandScene = BuildUtil.ScenesRoot + "/Game.unity";
        /// <summary>Build Settings ve exe sahne sırası (Splash ilk sahnedir).</summary>
        public static readonly string[] BuildSceneOrder = { SplashScene, MainMenuScene, IslandScene };

        static readonly Dictionary<int, string> LayerNames = new Dictionary<int, string>
        {
            { Layers.Player, "Player" }, { Layers.Item, "Item" }, { Layers.Enemy, "Enemy" }, { Layers.Ghost, "Ghost" },
            { Layers.Interactable, "Interactable" }, { Layers.Water, "Sea" }, { Layers.Environment, "Environment" },
            // Not: 11 = su yüzeyi. Unity'nin yerleşik 4 numaralı katmanı zaten "Water" adını taşıdığı için aynı ad iki kez kullanılamaz → "Sea".
        };

        public static void ApplyAll()
        {
            ApplyPlayerSettings();
            ApplyLayers();
            ApplyPhysics();
            ApplyQuality();
            AssetDatabase.SaveAssets();
            Debug.Log("[FENER][Build] Proje ayarları uygulandı.");
        }

        // ------------------------------------------------------------------ oyuncu ayarları
        public static void ApplyPlayerSettings()
        {
            // Ad "Beacon Keepers" (2026-11-26; önce "Fener Bekçileri", sonra "Keep It Lit!"). Pencere başlığı = ürün adı.
            // Şirket adı aynı; eski profil/ayarlar LegacyMigration ile eski ürün klasörlerinden/anahtarlarından taşınır.
            PlayerSettings.productName = "Beacon Keepers";
            PlayerSettings.companyName = "Fener Ekibi";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.FenerEkibi.BeaconKeepers");
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.forceSingleInstance = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, true);
            // Açılış ekranı: lisans izin verirse kapalı, vermezse sade (koyu, logo yalnız).
            try
            {
                PlayerSettings.SplashScreen.show = false;
                PlayerSettings.SplashScreen.showUnityLogo = false;
            }
            catch (System.Exception e) { Debug.LogWarning("[FENER][Build] Açılış ekranı kapatılamadı (lisans): " + e.Message); }
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.078f, 0.102f, 0.18f);
            PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static;
            PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
        }

        // ------------------------------------------------------------------ katmanlar
        public static void ApplyLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) { Debug.LogError("[FENER][Build] TagManager bulunamadı"); return; }
            var so = new SerializedObject(assets[0]);
            var layers = so.FindProperty("layers");
            foreach (var kv in LayerNames)
            {
                var el = layers.GetArrayElementAtIndex(kv.Key);
                if (el.stringValue != kv.Value) el.stringValue = kv.Value;
            }
            // Eğimli yüzeyler için etiket (PlayerController 'Slippery' etiketini okur)
            var tags = so.FindProperty("tags");
            bool hasSlip = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == "Slippery") hasSlip = true;
            if (!hasSlip) { tags.arraySize++; tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Slippery"; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ fizik
        public static void ApplyPhysics()
        {
            // core.md / Layers.ApplyCollisionMatrix ile aynı: hayalet sadece Default + Environment ile çarpışır.
            int[] all = { 0, 1, 2, 4, 5, Layers.Player, Layers.Item, Layers.Enemy, Layers.Ghost, Layers.Interactable, Layers.Water, Layers.Environment };
            foreach (int a in all) foreach (int b in all) Physics.IgnoreLayerCollision(a, b, false);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Player, true);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Item, true);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Enemy, true);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Ghost, true);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Interactable, true);
            Physics.IgnoreLayerCollision(Layers.Ghost, Layers.Water, true);
            // Su (görsel deniz) hiçbir şeyle çarpışmasın; deniz davranışı OceanBounds'ta.
            foreach (int a in all) Physics.IgnoreLayerCollision(Layers.Water, a, true);
            Physics.defaultSolverIterations = 8;
            Physics.defaultSolverVelocityIterations = 2;
            Physics.bounceThreshold = 1.5f;
        }

        // ------------------------------------------------------------------ kalite
        public static void ApplyQuality()
        {
            var pc = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var qs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (qs == null || qs.Length == 0) return;
            var so = new SerializedObject(qs[0]);
            var levels = so.FindProperty("m_QualitySettings");
            int pcIndex = -1;
            for (int i = 0; i < levels.arraySize; i++)
            {
                var lv = levels.GetArrayElementAtIndex(i);
                if (lv.FindPropertyRelative("name").stringValue == "PC") pcIndex = i;
            }
            if (pcIndex < 0) pcIndex = levels.arraySize - 1;
            var pcLevel = levels.GetArrayElementAtIndex(pcIndex);
            if (pc != null) pcLevel.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pc;
            pcLevel.FindPropertyRelative("vSyncCount").intValue = 1;
            var per = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < per.arraySize; i++)
            {
                var e = per.GetArrayElementAtIndex(i);
                string plat = e.FindPropertyRelative("first").stringValue;
                if (plat == "Standalone" || plat == "Windows" || plat == "Server") e.FindPropertyRelative("second").intValue = pcIndex;
            }
            so.FindProperty("m_CurrentQuality").intValue = pcIndex;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (pc != null && GraphicsSettings.defaultRenderPipeline == null) GraphicsSettings.defaultRenderPipeline = pc;
        }

        // ------------------------------------------------------------------ build sahneleri
        public static void ApplyBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in BuildSceneOrder)
                if (System.IO.File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
                else Debug.LogWarning("[FENER][Build] Sahne yok: " + p);
            EditorBuildSettings.scenes = list.ToArray();
        }

        /// <summary>Kullanıcı projeyi açtığında MainMenu açılsın (Library/LastSceneManagerSetup.txt).</summary>
        public static void SetLastOpenedScene(string scenePath)
        {
            try
            {
                string lib = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Library"));
                if (!System.IO.Directory.Exists(lib)) return;
                System.IO.File.WriteAllText(System.IO.Path.Combine(lib, "LastSceneManagerSetup.txt"),
                    "sceneSetups:\n- path: " + scenePath + "\n  isLoaded: 1\n  isActive: 1\n  isSubScene: 0\n");
            }
            catch (System.Exception e) { Debug.LogWarning("[FENER][Build] Son sahne yazılamadı: " + e.Message); }
        }
    }
}
