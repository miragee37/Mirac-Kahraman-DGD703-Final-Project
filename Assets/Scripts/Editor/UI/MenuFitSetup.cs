// [UI/UX course] Main menu on narrow screens (4:3, 5:4, 16:10): the logbook (left) and the open page (right) need ~1900 reference px
// side by side, but a 4:3 canvas is only ~1660 wide, so Settings / Wardrobe were cut off at the right edge.
// The pages now shrink uniformly from the left edge (FitToParentWidth, pivot 0,0.5). 16:9 and wider look exactly as before.
// Idempotent in-place patch of MainMenuUI.prefab; UIBuilder.BuildMainMenuRoot also calls Apply().
// Batch:   -executeMethod Fener.EditorTools.UIBuild.MenuFitSetup.ApplyBatch
// Preview: -executeMethod Fener.EditorTools.UIBuild.MenuFitSetup.PreviewBatch   (needs graphics, writes PNGs to MENUFIT_PREVIEW_DIR)
using System;
using System.IO;
using System.Reflection;
using Fener.UI;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.UIBuild
{
    public static class MenuFitSetup
    {
        const string GroupName = "MenuPagesFit";
        const float DesignWidth = 1900f;

        [MenuItem("Fener/UI-UX/Main Menu: Fit Narrow Screens", priority = 54)]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.MainMenuPrefab);
            try { Apply(root); PrefabUtility.SaveAsPrefabAsset(root, UIBuilder.MainMenuPrefab); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        public static void ApplyBatch()
        {
            int code = 0;
            try { Run(); } catch (Exception e) { Debug.LogError("[UIUX] MenuFitSetup failed: " + e); code = 1; }
            Debug.Log(code == 0 ? "[UIUX] Menu fit patch done (OK)" : "[UIUX] Menu fit patch done (ERROR)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        public static void Apply(GameObject root)
        {
            var mm = root != null ? root.GetComponent<MainMenuController>() : null;
            if (mm == null || mm.logbook == null) return;

            // logbook + host/join forms sit directly on the canvas: group them so they shrink together
            var group = root.transform.Find(GroupName) as RectTransform;
            if (group == null)
            {
                group = K.R(root.transform, GroupName);
                group.SetSiblingIndex(mm.logbook.transform.GetSiblingIndex());
            }
            Fit(group);
            foreach (var n in new[] { mm.logbook.name, "HostForm", "JoinForm" })
            {
                var t = root.transform.Find(n);
                if (t != null) t.SetParent(group, false);
            }
            // these screens already have their own stretched root
            if (mm.settings != null) Fit((RectTransform)mm.settings.transform);
            if (mm.wardrobe != null) Fit((RectTransform)mm.wardrobe.transform);
        }

        static void Fit(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0f, 0.5f); // shrink toward the left edge
            r.offsetMin = r.offsetMax = Vector2.zero;
            if (!r.TryGetComponent(out FitToParentWidth f)) f = r.gameObject.AddComponent<FitToParentWidth>();
            f.designWidth = DesignWidth; f.designHeight = 0f;
            EditorUtility.SetDirty(r.gameObject);
        }

        public static void PreviewBatch()
        {
            int code = 0;
            try
            {
                string dir = Environment.GetEnvironmentVariable("MENUFIT_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/MenuFitPreview"));
                FinalScreensSetup.Preview(dir); // camera + backgrounds
                var shot = typeof(FinalScreensSetup).GetMethod("Shot", BindingFlags.NonPublic | BindingFlags.Static);
                foreach (var (w, h) in new[] { (1440, 1080), (1280, 1024), (1920, 1200), (1920, 1080), (2560, 1080) })
                {
                    void Shot(string name, string prefab, string bg, Action<GameObject> setup) => shot.Invoke(null, new object[]
                        { dir, name + "_" + w + "x" + h, AssetDatabase.LoadAssetAtPath<GameObject>(prefab), bg, w, h, setup });
                    void Menu(string name, Action<MainMenuController> setup) => Shot(name, UIBuilder.MainMenuPrefab, "menu", r => setup(r.GetComponent<MainMenuController>()));
                    IslandUIController Hud(GameObject r, string mode) { var c = r.GetComponent<IslandUIController>(); c.demoMode = true; c.hud.ApplyDemo(mode); return c; }

                    Menu("menu_main", m => m.ApplyDemo("root"));
                    Menu("menu_host", m => m.ApplyDemo("host"));
                    Menu("menu_join", m => m.ApplyDemo("join"));
                    Menu("menu_settings", m => { m.ApplyDemo("settings"); m.settings.LoadValues(); m.settings.SelectTab(0); });
                    Menu("menu_wardrobe", m => { m.ApplyDemo("wardrobe"); m.wardrobe.Refresh(); });
                    Shot("hud_night", UIBuilder.IslandPrefab, "night", r => Hud(r, "night"));
                    Shot("hud_hub", UIBuilder.IslandPrefab, "dusk", r => Hud(r, "hub"));
                    Shot("game_settings", UIBuilder.IslandPrefab, "night", r => { var c = Hud(r, "night"); c.settings.OpenImmediate(); c.settings.LoadValues(); c.settings.SelectTab(0); });
                    Shot("game_shop", UIBuilder.IslandPrefab, "dusk", r => { var c = Hud(r, "hub"); c.shop.demo = true; c.shop.demoMoney = 90; c.shop.OpenImmediate(); c.shop.SelectTab(1); });
                }
                Debug.Log("[UIUX] Menu fit preview written to " + dir);
            }
            catch (Exception e) { Debug.LogError("[UIUX] Menu fit preview failed: " + e); code = 1; }
            finally { UIClock.Manual = false; UISound.Muted = false; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
