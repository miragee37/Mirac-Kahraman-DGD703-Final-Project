// [UI/UX course] Project cleanliness pass (idempotent). Everything goes through AssetDatabase so GUIDs and every
// prefab / scene / ScriptableObject reference survive:
//   1. UI images → UI_<Type>_<Purpose>.png (Assets/Art/UI, Assets/Art/UI/Gen)
//   2. Audio clips → PascalCase (amb_crickets.wav → AmbCrickets.wav, axe_thunk_1.wav → AxeThunk1.wav). Code still plays
//      sounds by their snake_case SfxLibrary ids; only the files change (SoundGenerator.ClipFileName writes the same names).
//   3. UI texture import settings: Sprite (2D and UI), Max Size = smallest power of two ≥ largest side.
//   4. Hierarchy names in Assets/Prefabs/**.prefab and Assets/Scenes/*.unity: ASCII PascalCase, no spaces/Turkish letters,
//      generic "Text"/"Label"/"Icon"/"Button" prefixed with their owner (K.ObjectName, also used by the UI builders),
//      "--- AUDIO ---" separators → "AudioGroup" (same names SceneFactory now creates).
// Batch: -executeMethod Fener.EditorTools.ProjectCleanup.ApplyBatch
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Fener.EditorTools.AudioGen;
using Fener.EditorTools.UIBuild;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fener.EditorTools
{
    public static class ProjectCleanup
    {
        const string UIRoot = "Assets/Art/UI";
        const string AudioRoot = "Assets/Audio";
        const string PrefabRoot = "Assets/Prefabs";
        const string SceneRoot = "Assets/Scenes";

        /// <summary>Old sprite name → UI_&lt;Type&gt;_&lt;Purpose&gt;. "G_Icon_X" → "UI_Icon_X" is handled by prefix.</summary>
        public static readonly Dictionary<string, string> UISpriteNames = new Dictionary<string, string>
        {
            { "G_Arc", "UI_Shape_Arc" },
            { "G_ArrowL", "UI_Icon_ArrowLeft" },
            { "G_ArrowR", "UI_Icon_ArrowRight" },
            { "G_Bar", "UI_Bar_Fill" },
            { "G_Battery", "UI_Icon_Battery" },
            { "G_Bell", "UI_Icon_Bell" },
            { "G_Clip", "UI_Decor_PaperClip" },
            { "G_Coin", "UI_Icon_Coin" },
            { "G_Cork", "UI_Background_Cork" },
            { "G_Crease", "UI_Overlay_Crease" },
            { "G_Disc", "UI_Shape_Disc" },
            { "G_Divider", "UI_Decor_Divider" },
            { "G_Dot", "UI_Shape_Dot" },
            { "G_Ghost", "UI_Icon_Ghost" },
            { "G_Glow", "UI_Effect_Glow" },
            { "G_Groove", "UI_Bar_Groove" },
            { "G_InkBox", "UI_Frame_InkCheckbox" },
            { "G_InkCircle", "UI_Decor_InkCircle" },
            { "G_InkLineV", "UI_Decor_InkLineVertical" },
            { "G_InkRing", "UI_Decor_InkRing" },
            { "G_InkTick", "UI_Icon_InkTick" },
            { "G_InkX", "UI_Icon_InkCross" },
            { "G_Kraft", "UI_Panel_Kraft" },
            { "G_Lamp", "UI_Icon_Lamp" },
            { "G_Lever", "UI_Slider_LeverHandle" },
            { "G_Mic", "UI_Icon_Mic" },
            { "G_MouseL", "UI_Icon_MouseLeft" },
            { "G_MouseR", "UI_Icon_MouseRight" },
            { "G_Paper", "UI_Panel_PaperSheet" },
            { "G_PaperTorn", "UI_Panel_PaperTorn" },
            { "G_Person", "UI_Icon_Person" },
            { "G_PhotoFrame", "UI_Frame_Photo" },
            { "G_Pin", "UI_Decor_Pin" },
            { "G_PingFill", "UI_Icon_PingFill" },
            { "G_PingLine", "UI_Icon_PingOutline" },
            { "G_Ring", "UI_Shape_Ring" },
            { "G_Ruled", "UI_Background_Ruled" },
            { "G_RulerTrack", "UI_Slider_RulerTrack" },
            { "G_Shadow", "UI_Effect_Shadow" },
            { "G_Ship", "UI_Icon_Ship" },
            { "G_Slot", "UI_Frame_Slot" },
            { "G_SlotSel", "UI_Frame_SlotSelected" },
            { "G_Speaker", "UI_Icon_Speaker" },
            { "G_StampBox", "UI_Stamp_Box" },
            { "G_Swatch", "UI_Shape_Swatch" },
            { "G_Tab", "UI_Button_Tab" },
            { "G_Tape", "UI_Decor_Tape" },
            { "G_Telegram", "UI_Panel_Telegram" },
            { "G_Underline", "UI_Decor_Underline" },
            { "G_Vignette", "UI_Effect_Vignette" },
            { "G_WaxSeal", "UI_Stamp_WaxSeal" },
            { "G_White", "UI_Shape_White" },
            { "UI_BrassButton_Normal", "UI_Button_BrassNormal" },
            { "UI_BrassButton_Hover", "UI_Button_BrassHover" },
            { "UI_BrassButton_Pressed", "UI_Button_BrassPressed" },
            { "UI_Emblem", "UI_Icon_Emblem" },
            { "UI_Emblem_Navy", "UI_Icon_EmblemNavy" },
            { "UI_GaugeDial", "UI_Gauge_Dial" },
            { "UI_GaugeNeedle", "UI_Gauge_Needle" },
            { "UI_Keycap", "UI_Frame_Keycap" },
            { "UI_PaperPanel", "UI_Panel_Paper" },
            { "UI_PocketWatch", "UI_Gauge_PocketWatch" },
            { "UI_StampRing", "UI_Stamp_Ring" },
            { "UI_WatchHandHour", "UI_Gauge_WatchHandHour" },
            { "UI_WatchHandMinute", "UI_Gauge_WatchHandMinute" },
        };

        static readonly List<string> s_Log = new List<string>();
        static int s_Errors;

        [MenuItem("Fener/UI-UX/Project Cleanup (names + import settings)", priority = 60)]
        static void Menu() => Run();

        public static void ApplyBatch()
        {
            int code = 0;
            try { Run(); if (s_Errors > 0) code = 1; }
            catch (Exception e) { Debug.LogError("[CLEANUP] failed: " + e); code = 1; }
            Debug.Log(code == 0 ? "[CLEANUP] done (OK)" : "[CLEANUP] done (ERROR)");
            EditorApplication.Exit(code);
        }

        public static void Run()
        {
            s_Log.Clear(); s_Errors = 0;
            int ui = RenameUISprites();
            int audio = RenameAudio();
            int import = FixUIImportSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            int prefabNames = CleanPrefabHierarchies();
            int sceneNames = CleanSceneHierarchies();
            AssetDatabase.SaveAssets();
            string summary = $"[CLEANUP] UI sprites renamed: {ui}, audio clips renamed: {audio}, UI import settings changed: {import}, " +
                             $"prefab object names: {prefabNames}, scene object names: {sceneNames}, errors: {s_Errors}";
            s_Log.Insert(0, summary);
            Debug.Log(summary);
            string dir = Environment.GetEnvironmentVariable("CLEANUP_REPORT_DIR");
            if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp"));
            Directory.CreateDirectory(dir);
            File.WriteAllLines(Path.Combine(dir, "cleanup_report.txt"), s_Log);
        }

        static void Error(string msg) { s_Errors++; s_Log.Add("ERROR " + msg); Debug.LogError("[CLEANUP] " + msg); }

        // ------------------------------------------------------------------ 1. UI sprites
        public static string NewUISpriteName(string oldName)
        {
            if (UISpriteNames.TryGetValue(oldName, out var n)) return n;
            if (oldName.StartsWith("G_Icon_", StringComparison.Ordinal)) return "UI_Icon_" + oldName.Substring(7);
            return oldName;
        }

        static int RenameUISprites()
        {
            int count = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { UIRoot }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList())
            {
                string old = Path.GetFileNameWithoutExtension(path);
                string nw = NewUISpriteName(old);
                if (nw == old) continue;
                string err = AssetDatabase.RenameAsset(path, nw);
                if (!string.IsNullOrEmpty(err)) { Error("rename " + path + " → " + nw + ": " + err); continue; }
                s_Log.Add("UI   " + path + " → " + nw + Path.GetExtension(path));
                count++;
            }
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { UIRoot }).Select(AssetDatabase.GUIDToAssetPath))
                if (!Path.GetFileName(path).StartsWith("UI_", StringComparison.Ordinal)) Error("UI image still off-convention: " + path);
            return count;
        }

        // ------------------------------------------------------------------ 2. audio
        /// <summary>"axe_thunk_1" → "AxeThunk1", "ui_click" → "UIClick" (same rule as SoundGenerator.ClipFileName).</summary>
        public static string PascalAudioName(string snake)
        {
            if (snake.IndexOf('_') < 0 && snake.Length > 0 && char.IsUpper(snake[0])) return snake; // already PascalCase
            var sb = new StringBuilder();
            foreach (var part in snake.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part == "ui") { sb.Append("UI"); continue; }
                sb.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1));
            }
            return sb.ToString();
        }

        static int RenameAudio()
        {
            int count = 0;
            var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot }).Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in paths)
            {
                string old = Path.GetFileNameWithoutExtension(path);
                string nw = PascalAudioName(old);
                string target = Path.GetDirectoryName(path).Replace('\\', '/') + "/" + nw;
                if (!targets.Add(target)) { Error("audio name collision: " + target); continue; }
                if (nw == old) continue;
                string err = AssetDatabase.RenameAsset(path, nw);
                if (!string.IsNullOrEmpty(err)) { Error("rename " + path + " → " + nw + ": " + err); continue; }
                s_Log.Add("AUD  " + path + " → " + nw + Path.GetExtension(path));
                count++;
            }

            // Cross-check: every library clip now carries the name the generator would write for it.
            var lib = AssetDatabase.LoadAssetAtPath<Fener.Audio.SfxLibrary>(SoundGenerator.LibraryPath);
            if (lib != null)
            {
                foreach (var e in lib.entries)
                {
                    if (e == null || e.variations == null) continue;
                    for (int i = 0; i < e.variations.Length; i++)
                    {
                        var c = e.variations[i]; if (c == null) { Error("library entry '" + e.id + "' has a null clip"); continue; }
                        string want = SoundGenerator.ClipFileName(e.id, e.variations.Length > 1 ? i + 1 : 0);
                        string have = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(c));
                        if (want != have) s_Log.Add("NOTE audio id '" + e.id + "' clip " + have + " (generator would write " + want + ")");
                    }
                }
            }
            else Error("SfxLibrary missing at " + SoundGenerator.LibraryPath);
            return count;
        }

        // ------------------------------------------------------------------ 3. import settings
        public static int FitMaxSize(int w, int h) => UIRaster.FitMaxSize(w, h);

        static int FixUIImportSettings()
        {
            int count = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { UIRoot }).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                imp.GetSourceTextureWidthAndHeight(out int w, out int h);
                int size = FitMaxSize(w, h);
                bool changed = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                if (imp.spriteImportMode == SpriteImportMode.None) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (imp.maxTextureSize != size) { imp.maxTextureSize = size; changed = true; }
                if (!changed) continue;
                imp.SaveAndReimport();
                s_Log.Add("IMP  " + path + " " + w + "x" + h + " → Sprite, max " + size);
                count++;
            }
            return count;
        }

        // ------------------------------------------------------------------ 4. hierarchy names
        static readonly Regex Separator = new Regex(@"^-{2,}\s*(.+?)\s*-{2,}$");

        public static string CleanObjectName(Transform t)
        {
            var m = Separator.Match(t.name);
            if (m.Success)
            {
                var sb = new StringBuilder();
                foreach (var w in m.Groups[1].Value.Split(new[] { ' ', '_' }, StringSplitOptions.RemoveEmptyEntries))
                    sb.Append(w.ToUpperInvariant() == "UI" ? "UI" : char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant());
                return CourseSceneBuilder.CleanName(sb.ToString()) + "Group";
            }
            return K.ObjectName(t.parent, t.name);
        }

        /// <summary>Renames top-down so children see their owner's clean name. Skips the insides of nested prefab instances
        /// (those are cleaned in their own prefab asset).</summary>
        static int CleanTree(Transform root, string where)
        {
            int count = 0;
            var stack = new Stack<Transform>(); stack.Push(root);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                var nearest = PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject);
                bool insideNested = nearest != null && nearest != t.gameObject;
                if (!insideNested)
                {
                    string clean = CleanObjectName(t);
                    if (clean != t.name)
                    {
                        s_Log.Add("NAME " + where + " :: " + HierarchyPath(t) + " → " + clean);
                        t.name = clean; count++;
                    }
                }
                for (int i = t.childCount - 1; i >= 0; i--) stack.Push(t.GetChild(i));
            }
            return count;
        }

        static string HierarchyPath(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }

        static int CleanPrefabHierarchies()
        {
            int total = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p))
            {
                GameObject root = null;
                try
                {
                    root = PrefabUtility.LoadPrefabContents(path);
                    int n = CleanTree(root.transform, path);
                    if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); total += n; }
                }
                catch (Exception e) { Error("prefab " + path + ": " + e.Message); }
                finally { if (root != null) PrefabUtility.UnloadPrefabContents(root); }
            }
            return total;
        }

        // ------------------------------------------------------------------ sanity preview (needs graphics)
        /// <summary>Renders the end screens (FinalScreensSetup) plus main menu / settings / wardrobe / HUD / shop / splash into
        /// CLEANUP_PREVIEW_DIR, to eyeball that every renamed sprite is still wired (missing sprites render as white boxes).</summary>
        public static void PreviewBatch()
        {
            int code = 0;
            try
            {
                string outDir = Environment.GetEnvironmentVariable("CLEANUP_PREVIEW_DIR");
                if (string.IsNullOrEmpty(outDir)) outDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Temp/CleanupPreview"));
                FinalScreensSetup.Preview(outDir); // sets up the camera + backgrounds and writes the pause/results/fired shots
                var shot = typeof(FinalScreensSetup).GetMethod("Shot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                void Shot(string name, string prefabPath, string bg, Action<GameObject> setup) =>
                    shot.Invoke(null, new object[] { outDir, name, AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), bg, 1920, 1080, setup });
                Fener.UI.IslandUIController Hud(GameObject r, string mode) { var c = r.GetComponent<Fener.UI.IslandUIController>(); c.demoMode = true; c.hud.ApplyDemo(mode); return c; }

                Shot("menu_main", UIBuilder.MainMenuPrefab, "menu", r => r.GetComponent<Fener.UI.MainMenuController>().ApplyDemo("root"));
                Shot("menu_settings_controls", UIBuilder.MainMenuPrefab, "menu", r => { var mm = r.GetComponent<Fener.UI.MainMenuController>(); mm.ApplyDemo("settings"); mm.settings.LoadValues(); mm.settings.SelectTab(1); });
                Shot("menu_wardrobe", UIBuilder.MainMenuPrefab, "menu", r => { var mm = r.GetComponent<Fener.UI.MainMenuController>(); mm.ApplyDemo("wardrobe"); mm.wardrobe.Refresh(); });
                Shot("hud_night", UIBuilder.IslandPrefab, "night", r => Hud(r, "night"));
                Shot("shop_kits", UIBuilder.IslandPrefab, "dusk", r =>
                {
                    var c = Hud(r, "hub"); c.shop.demo = true; c.shop.demoMoney = 90; c.shop.demoKitBuiltMask = 1;
                    c.shop.OpenImmediate(); c.shop.SelectTab(1);
                });
                SplashShot(outDir);
                Debug.Log("[CLEANUP] preview written to " + outDir);
            }
            catch (Exception e) { Debug.LogError("[CLEANUP] preview failed: " + e); code = 1; }
            finally { Fener.UI.UIClock.Manual = false; Fener.UI.UISound.Muted = false; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void SplashShot(string outDir)
        {
            const string splash = SceneRoot + "/Splash.unity";
            if (!File.Exists(splash)) return;
            EditorSceneManager.OpenScene(splash, OpenSceneMode.Single); // never saved
            int w = 1920, h = 1080;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            rt.Create();
            var camGo = new GameObject("CleanupPreviewCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.cullingMask = 1 << 5;
            cam.orthographic = true; cam.orthographicSize = h * 0.5f / 100f; cam.targetTexture = rt;
            camGo.transform.position = new Vector3(0, 9000, -10);
            foreach (var cg in UnityEngine.Object.FindObjectsByType<CanvasGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) cg.alpha = 1f;
            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f;
            }
            Canvas.ForceUpdateCanvases();
            UIPreview.RenderCam(cam, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(System.IO.Path.Combine(outDir, "splash_1920x1080.png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); cam.targetTexture = null; rt.Release();
        }

        static int CleanSceneHierarchies()
        {
            int total = 0;
            foreach (var path in Directory.GetFiles(SceneRoot, "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                try
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    int n = 0;
                    foreach (var go in scene.GetRootGameObjects()) n += CleanTree(go.transform, path);
                    if (n > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); total += n; }
                }
                catch (Exception e) { Error("scene " + path + ": " + e.Message); }
            }
            return total;
        }
    }
}
