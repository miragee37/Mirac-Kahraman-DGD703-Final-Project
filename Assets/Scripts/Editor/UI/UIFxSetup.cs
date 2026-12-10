// [UI/UX] Adds the DOTween panel / HUD effects to the generated UI (idempotent):
//   * Pause, Results, FiredLetter, SeasonLetter screens -> PanelPopIn (panel scale-in + root CanvasGroup fade-in)
//   * Settings (main menu + in-game)                     -> PanelSlideIn (root slide from an offset + fade-in)
//   * HUD quota/money line                                -> "QuotaValuePunch" wrapper + TextPunchOnChange (DOPunchScale on increase)
// Called by UIBuilder when it builds the prefabs; can also patch the existing prefabs in place (keeps scene prefab links):
// Batch: -executeMethod Fener.EditorTools.UIBuild.UIFxSetup.PatchPrefabsBatch
using System;
using Fener.UI;
using UnityEditor;
using UnityEngine;

namespace Fener.EditorTools.UIBuild
{
    public static class UIFxSetup
    {
        public const string QuotaWrapperName = "QuotaValuePunch";

        [MenuItem("Fener/UI-UX/Patch DOTween Panel FX Into UI Prefabs", priority = 51)]
        public static void PatchPrefabs()
        {
            Patch(UIBuilder.MainMenuPrefab);
            Patch(UIBuilder.IslandPrefab);
            AssetDatabase.SaveAssets();
        }

        public static void PatchPrefabsBatch()
        {
            int code = 0;
            try { PatchPrefabs(); } catch (Exception e) { Debug.LogError("[UIUX] UIFxSetup failed: " + e); code = 1; }
            Debug.Log(code == 0 ? "[UIUX] Panel FX patch done (OK)" : "[UIUX] Panel FX patch done (ERROR)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void Patch(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[UIUX] Missing " + path); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Apply(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("[UIUX] Panel FX patched: " + path);
        }

        /// <summary>Adds/refreshes all effects under root. Idempotent.</summary>
        public static void Apply(GameObject root)
        {
            if (root == null) return;
            foreach (var s in root.GetComponentsInChildren<PauseScreen>(true)) AddPopIn(s);
            foreach (var s in root.GetComponentsInChildren<ResultsScreen>(true)) AddPopIn(s);
            foreach (var s in root.GetComponentsInChildren<LetterScreen>(true)) AddPopIn(s);
            foreach (var s in root.GetComponentsInChildren<SettingsPanel>(true)) AddSlideIn(s);
            foreach (var hud in root.GetComponentsInChildren<HudController>(true)) AddQuotaPunch(hud);
        }

        static CanvasGroup RootGroup(GameObject go)
        {
            if (!go.TryGetComponent(out CanvasGroup g)) { g = go.AddComponent<CanvasGroup>(); g.alpha = 1f; g.interactable = true; g.blocksRaycasts = true; }
            return g;
        }

        static void AddPopIn(UIScreen screen)
        {
            if (!screen.TryGetComponent(out PanelPopIn fx)) fx = screen.gameObject.AddComponent<PanelPopIn>();
            fx.target = screen.panel != null ? (RectTransform)screen.panel.transform : null;
            fx.fadeGroup = RootGroup(screen.gameObject);
            EditorUtility.SetDirty(fx);
        }

        static void AddSlideIn(UIScreen screen)
        {
            if (!screen.TryGetComponent(out PanelSlideIn fx)) fx = screen.gameObject.AddComponent<PanelSlideIn>();
            fx.target = (RectTransform)screen.transform;
            fx.fadeGroup = RootGroup(screen.gameObject);
            EditorUtility.SetDirty(fx);
        }

        static void AddQuotaPunch(HudController hud)
        {
            var slip = hud.slip;
            if (slip == null || slip.mainLine == null) return;
            var line = slip.mainLine.rectTransform;
            var parent = line.parent as RectTransform;
            TextPunchOnChange punch;
            if (parent != null && parent.name == QuotaWrapperName && parent.TryGetComponent(out punch)) { }
            else
            {
                // wrapper takes the text's exact rect; the text then fills the wrapper (its own scale stays code-driven)
                var w = new GameObject(QuotaWrapperName, typeof(RectTransform));
                w.layer = line.gameObject.layer;
                var wr = (RectTransform)w.transform;
                wr.SetParent(line.parent, false);
                wr.SetSiblingIndex(line.GetSiblingIndex());
                wr.anchorMin = line.anchorMin; wr.anchorMax = line.anchorMax; wr.pivot = line.pivot;
                wr.anchoredPosition = line.anchoredPosition; wr.sizeDelta = line.sizeDelta;
                wr.localRotation = line.localRotation; wr.localScale = Vector3.one;
                line.SetParent(wr, false);
                line.anchorMin = Vector2.zero; line.anchorMax = Vector2.one;
                line.offsetMin = Vector2.zero; line.offsetMax = Vector2.zero;
                line.localRotation = Quaternion.identity; line.localScale = Vector3.one;
                punch = w.AddComponent<TextPunchOnChange>();
            }
            punch.target = punch.transform;
            slip.valuePunch = punch;
            EditorUtility.SetDirty(punch);
            EditorUtility.SetDirty(hud);
        }
    }
}
