// [UI/UX] Builds the course deliverables with code (no hand-written scene YAML):
//   * Assets/Fonts/LiberationSansDynamicSDF.asset  (TMP dynamic font asset, Turkish glyphs included)
//   * Assets/Scenes/Splash.unity                   ("MIRAGE STUDIO" splash, DOTween, async-loads MainMenu)
//   * MainMenuUI prefab juice                      (ButtonPunch on buttons, TitleBreathe on the title, clear hierarchy names)
//   * Assets/Prefabs/UI/StyledButton.prefab        (reusable brass button: TMP label + ButtonPunch)
//   * Build Settings: 0 Splash, 1 MainMenu, 2 Game
// Batch: -executeMethod Fener.EditorTools.UIBuild.CourseSceneBuilder.BuildCourseScenesBatch
using System;
using System.Globalization;
using System.Text;
using Fener.EditorTools.Build;
using Fener.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace Fener.EditorTools.UIBuild
{
    public static class CourseSceneBuilder
    {
        public const string FontPath = "Assets/Fonts/LiberationSans.ttf";
        public const string FontAssetPath = "Assets/Fonts/LiberationSansDynamicSDF.asset";
        public const string StyledButtonPath = "Assets/Prefabs/UI/StyledButton.prefab";
        const string WhiteSprite = "Assets/Art/UI/Gen/UI_Shape_White.png";
        const string BrassNormal = "Assets/Art/UI/UI_Button_BrassNormal.png";
        const string BrassHover = "Assets/Art/UI/UI_Button_BrassHover.png";
        const string BrassPressed = "Assets/Art/UI/UI_Button_BrassPressed.png";

        /// <summary>Main menu rows (MainMenuController.hostItem ... quitItem) — "Host" is the game's Play entry.</summary>
        public static readonly string[] MenuItemNames = { "PlayButton", "JoinButton", "WardrobeButton", "SettingsButton", "QuitButton" };

        const string TurkishAndLatin = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
                                       "ÇĞİÖŞÜçğıöşüÂâÎîÛû·…–—’“”%";

        static readonly Color Night = new Color(0.035f, 0.043f, 0.067f, 1f);
        static readonly Color Ivory = new Color(0.94f, 0.91f, 0.84f, 1f);
        static readonly Color Gold = new Color(0.83f, 0.68f, 0.40f, 1f);
        static readonly Color Muted = new Color(0.62f, 0.64f, 0.70f, 1f);

        // ================================================================== entry points
        [MenuItem("Fener/UI-UX/Build Splash + Menu Juice + Build Settings", priority = 50)]
        static void Menu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildCourseScenes(true);
            EditorSceneManager.OpenScene(ProjectSetup.SplashScene);
        }

        public static void BuildCourseScenesBatch()
        {
            int code = 0;
            try { if (!BuildCourseScenes(true)) code = 1; }
            catch (Exception e) { Debug.LogError("[UIUX] FAILED: " + e); code = 1; }
            Debug.Log(code == 0 ? "[UIUX] Done (OK)" : "[UIUX] Done (ERROR)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Idempotent. Returns false if something essential is missing.</summary>
        public static bool BuildCourseScenes(bool patchMenuPrefab)
        {
            var font = EnsureFontAsset();
            if (font == null) { Debug.LogError("[UIUX] TMP font asset could not be created."); return false; }
            BuildSplash(font);
            if (patchMenuPrefab) PatchMainMenu();
            BuildStyledButton(font);
            ProjectSetup.ApplyBuildScenes();
            AssetDatabase.SaveAssets();
            var scenes = EditorBuildSettings.scenes;
            var sb = new StringBuilder("[UIUX] Build Settings:");
            for (int i = 0; i < scenes.Length; i++) sb.Append($" {i}={scenes[i].path}");
            Debug.Log(sb.ToString());
            return scenes.Length == 3;
        }

        // ================================================================== font
        public static TMP_FontAsset EnsureFontAsset()
        {
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (fa == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
                if (font == null) { Debug.LogError("[UIUX] Missing font: " + FontPath); return null; }
                fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
                if (fa == null) return null;
                fa.name = "LiberationSansDynamicSDF";
                AssetDatabase.CreateAsset(fa, FontAssetPath);
                if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
                {
                    fa.atlasTextures[0].name = fa.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                }
                if (fa.material != null)
                {
                    fa.material.name = fa.name + " Material";
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                }
            }
            fa.TryAddCharacters(TurkishAndLatin, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("[UIUX] Glyphs missing in font: " + missing);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return fa;
        }

        // ================================================================== splash
        public static void BuildSplash(TMP_FontAsset font)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Night;

            // camera: plain dark clear colour (the canvas covers the screen anyway)
            var camGo = new GameObject("SplashCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Night;
            cam.cullingMask = 0;
            camGo.AddComponent<AudioListener>();

            // canvas
            var canvasGo = new GameObject("SplashCanvas", typeof(RectTransform));
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var screenGroup = canvasGo.AddComponent<CanvasGroup>();
            screenGroup.interactable = false; screenGroup.blocksRaycasts = false;
            var root = (RectTransform)canvasGo.transform;

            var white = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSprite);

            var bg = NewImage(root, "Background", white, Night);
            Stretch(bg.rectTransform);

            // logo block
            var logo = NewRect(root, "LogoGroup");
            logo.anchorMin = logo.anchorMax = new Vector2(0.5f, 0.5f);
            logo.sizeDelta = new Vector2(1100f, 360f);
            logo.anchoredPosition = new Vector2(0f, 40f);
            var logoGroup = logo.gameObject.AddComponent<CanvasGroup>();

            var topRule = NewImage(logo, "TopRule", white, Gold);
            Place(topRule.rectTransform, new Vector2(0f, 128f), new Vector2(420f, 2f));
            var name = NewText(logo, "StudioNameText", font, "MIRAGE", 132f, Ivory, 28f, FontStyles.Bold);
            Place(name.rectTransform, new Vector2(0f, 36f), new Vector2(1100f, 160f));
            var sub = NewText(logo, "StudioSubText", font, "STUDIO", 40f, Gold, 70f, FontStyles.Normal);
            Place(sub.rectTransform, new Vector2(0f, -72f), new Vector2(900f, 60f));
            var bottomRule = NewImage(logo, "BottomRule", white, Gold);
            Place(bottomRule.rectTransform, new Vector2(0f, -128f), new Vector2(420f, 2f));

            var presents = NewText(root, "PresentsText", font, "presents", 30f, Muted, 12f, FontStyles.Italic);
            presents.rectTransform.anchorMin = presents.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            Place(presents.rectTransform, new Vector2(0f, -170f), new Vector2(600f, 50f));

            // loading bar (bottom centre)
            var loading = NewRect(root, "LoadingGroup");
            loading.anchorMin = loading.anchorMax = new Vector2(0.5f, 0f);
            loading.sizeDelta = new Vector2(560f, 80f);
            loading.anchoredPosition = new Vector2(0f, 150f);
            var loadingGroup = loading.gameObject.AddComponent<CanvasGroup>();
            var label = NewText(loading, "LoadingText", font, "LOADING", 18f, Muted, 22f, FontStyles.Normal);
            Place(label.rectTransform, new Vector2(0f, 24f), new Vector2(560f, 30f));
            var barBg = NewImage(loading, "LoadingBar", white, new Color(1f, 1f, 1f, 0.12f));
            Place(barBg.rectTransform, new Vector2(0f, -10f), new Vector2(520f, 8f));
            var fill = NewImage(barBg.rectTransform, "LoadingFill", white, Gold);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;

            // controller
            var ctrlGo = new GameObject("SplashController");
            var splash = ctrlGo.AddComponent<SplashScreen>();
            splash.screenGroup = screenGroup;
            splash.logoGroup = logo;
            splash.logoCanvasGroup = logoGroup;
            splash.presentsText = presents;
            splash.loadingGroup = loadingGroup;
            splash.loadingBar = barBg.rectTransform;
            splash.loadingFill = fill;
            splash.nextScene = System.IO.Path.GetFileNameWithoutExtension(ProjectSetup.MainMenuScene);

            EditorSceneManager.MarkSceneDirty(scene);
            BuildUtil.EnsureFolder(System.IO.Path.GetDirectoryName(ProjectSetup.SplashScene).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ProjectSetup.SplashScene)) Debug.LogError("[UIUX] Could not save " + ProjectSetup.SplashScene);
            else Debug.Log("[UIUX] Saved " + ProjectSetup.SplashScene);
        }

        // ================================================================== main menu juice
        /// <summary>Patches the MainMenuUI prefab (and an unpacked copy in the MainMenu scene, if any).</summary>
        public static void PatchMainMenu()
        {
            var prefabPath = UIBuilder.MainMenuPrefab;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                var root = PrefabUtility.LoadPrefabContents(prefabPath);
                try { ApplyMenuJuice(root); PrefabUtility.SaveAsPrefabAsset(root, prefabPath); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                Debug.Log("[UIUX] Patched " + prefabPath);
            }
            else Debug.LogWarning("[UIUX] Missing " + prefabPath);

            if (!System.IO.File.Exists(ProjectSetup.MainMenuScene)) return;
            var scene = EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene, OpenSceneMode.Single);
            bool dirty = false;
            foreach (var mm in UnityEngine.Object.FindObjectsByType<MainMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(mm.gameObject)) continue; // the prefab patch already applies
                ApplyMenuJuice(mm.gameObject);
                dirty = true;
            }
            if (dirty) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
        }

        /// <summary>Adds ButtonPunch/TitleBreathe and gives the main menu objects clear names. Idempotent.</summary>
        public static void ApplyMenuJuice(GameObject root)
        {
            if (root == null) return;
            var mm = root.GetComponent<MainMenuController>() ?? root.GetComponentInChildren<MainMenuController>(true);
            if (mm != null)
            {
                var items = new[] { mm.hostItem, mm.joinItem, mm.wardrobeItem, mm.settingsItem, mm.quitItem };
                for (int i = 0; i < items.Length; i++) if (items[i] != null) items[i].gameObject.name = MenuItemNames[i];
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Title1") t.name = "TitleText";
                else if (t.name == "Title2") t.name = "TitleTextAccent";
                if ((t.name == "TitleText" || t.name == "TitleTextAccent") && t.GetComponent<TitleBreathe>() == null)
                {
                    var b = t.gameObject.AddComponent<TitleBreathe>();
                    b.delay = t.name == "TitleTextAccent" ? 0.35f : 0f;
                }
            }

            foreach (var btn in root.GetComponentsInChildren<Button>(true))
            {
                if (btn.GetComponentInParent<ArrowSelector>(true) != null) continue; // arrows animate their own scale
                var punch = btn.GetComponent<ButtonPunch>() ?? btn.gameObject.AddComponent<ButtonPunch>();
                if (btn.GetComponent<BrassButton>() != null) punch.hoverScale = false; // BrassButton already hover-scales
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string clean = CleanName(t.name);
                if (clean != t.name) t.name = clean;
            }
        }

        /// <summary>"Label_Kamera sarsıntısı" → "Label_KameraSarsintisi": ASCII, no spaces, PascalCase words.</summary>
        public static string CleanName(string n)
        {
            if (string.IsNullOrEmpty(n)) return "Unnamed";
            bool ok = true;
            foreach (char c in n) if (!(c < 128 && (char.IsLetterOrDigit(c) || c == '_'))) { ok = false; break; }
            if (ok) return n;
            var folded = new StringBuilder();
            foreach (char c in n)
            {
                switch (c)
                {
                    case 'ı': folded.Append('i'); continue;
                    case 'İ': folded.Append('I'); continue;
                    case 'ş': folded.Append('s'); continue;
                    case 'Ş': folded.Append('S'); continue;
                    case 'ğ': folded.Append('g'); continue;
                    case 'Ğ': folded.Append('G'); continue;
                }
                folded.Append(c);
            }
            string decomposed = folded.ToString().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            bool upperNext = false;
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (c < 128 && (char.IsLetterOrDigit(c) || c == '_'))
                {
                    sb.Append(upperNext ? char.ToUpperInvariant(c) : c);
                    upperNext = false;
                }
                else upperNext = true;
            }
            return sb.Length > 0 ? sb.ToString() : "Unnamed";
        }

        // ================================================================== reusable styled button prefab
        public static void BuildStyledButton(TMP_FontAsset font)
        {
            BuildUtil.EnsureFolder("Assets/Prefabs/UI");
            var go = new GameObject("StyledButton", typeof(RectTransform));
            try
            {
                go.layer = LayerMask.NameToLayer("UI");
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(360f, 84f);
                var img = go.AddComponent<Image>();
                img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BrassNormal);
                img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                var hover = AssetDatabase.LoadAssetAtPath<Sprite>(BrassHover);
                var pressed = AssetDatabase.LoadAssetAtPath<Sprite>(BrassPressed);
                if (hover != null && pressed != null)
                {
                    btn.transition = Selectable.Transition.SpriteSwap;
                    btn.spriteState = new SpriteState { highlightedSprite = hover, selectedSprite = hover, pressedSprite = pressed };
                }
                go.AddComponent<ButtonPunch>();
                var label = NewText(rt, "LabelText", font, "BUTTON", 30f, new Color(0.17f, 0.13f, 0.08f, 1f), 6f, FontStyles.Bold);
                Stretch(label.rectTransform);
                PrefabUtility.SaveAsPrefabAsset(go, StyledButtonPath);
                Debug.Log("[UIUX] Saved " + StyledButtonPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        // ================================================================== helpers
        static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = NewRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI NewText(Transform parent, string name, TMP_FontAsset font, string text, float size, Color color, float spacing, FontStyles style)
        {
            var rt = NewRect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.characterSpacing = spacing;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
