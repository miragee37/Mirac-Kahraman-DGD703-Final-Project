// [UI/UX course] Final-project screens: real pause note + Restart / Main Menu on the end screens. Idempotent in-place patch of
// IslandUI.prefab (keeps scene prefab links and the earlier UIFxSetup / PlaytestFixSetup patches); UIBuilder.BuildIslandRoot
// also calls Apply(), so a full rebuild keeps these changes.
//   1. PAUSE: PauseScreen.note = the line under the title ("Game paused" in solo / "Online: the game keeps running").
//   2. RESULTS (PASSED + STRIKE): "Main Menu" brass button bottom-left (everyone), host button bottom-right ("Back to the Cabin" /
//      "Restart" on STRIKE), client wait text in the host button's place, auto-continue line above Main Menu (clear of the stamp).
//      Report sheet 870 → 940 tall so the stamp no longer sits on the buttons; report + vote board go into a "FitContent"
//      container (FitToParentWidth) so they scale down on 4:3 instead of being clipped at the screen edges.
//   3. FIRED + SEASON LETTERS: "Main Menu" brass button bottom-left, "Restart" / "OK" bottom-right, client wait text (Fired).
//   All end-screen buttons: EndButtonsIntro (DOTween staggered fade + scale pop after the stamp) + ButtonPunch (DOTween click juice).
// Batch:   -executeMethod Fener.EditorTools.UIBuild.FinalScreensSetup.ApplyBatch
// Preview: -executeMethod Fener.EditorTools.UIBuild.FinalScreensSetup.PreviewBatch   (needs graphics, writes PNGs to FINALSCREENS_PREVIEW_DIR)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Fener.Gameplay;
using Fener.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static Fener.EditorTools.UIBuild.K;

namespace Fener.EditorTools.UIBuild
{
    public static class FinalScreensSetup
    {
        // ------------------------------------------------------------------ entry points
        [MenuItem("Fener/UI-UX/Final Screens: Real Pause + Restart / Main Menu", priority = 53)]
        public static void Run()
        {
            Patch(UIBuilder.IslandPrefab);
            AssetDatabase.SaveAssets();
        }

        public static void ApplyBatch()
        {
            int code = 0;
            try { Run(); } catch (Exception e) { Debug.LogError("[UIUX] FinalScreensSetup failed: " + e); code = 1; }
            Debug.Log(code == 0 ? "[UIUX] Final screens patch done (OK)" : "[UIUX] Final screens patch done (ERROR)");
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void Patch(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { Debug.LogWarning("[UIUX] Missing " + path); return; }
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Apply(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("[UIUX] Final screens patched: " + path);
        }

        /// <summary>Adds/refreshes the final-screen changes under root. Idempotent.</summary>
        public static void Apply(GameObject root)
        {
            if (root == null) return;
            foreach (var ps in root.GetComponentsInChildren<PauseScreen>(true)) PatchPause(ps);
            foreach (var rs in root.GetComponentsInChildren<ResultsScreen>(true)) PatchResults(rs);
            foreach (var ls in root.GetComponentsInChildren<LetterScreen>(true)) PatchLetter(ls);
        }

        // ------------------------------------------------------------------ 1. pause
        static void PatchPause(PauseScreen ps)
        {
            var note = ps.GetComponentsInChildren<Text>(true).FirstOrDefault(t => t.name == "Note");
            if (note != null)
            {
                note.text = UIStrings.PauseNoteSolo;
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                note.resizeTextForBestFit = true; note.resizeTextMinSize = 11; note.resizeTextMaxSize = note.fontSize;
            }
            ps.note = note;
            EditorUtility.SetDirty(ps);
        }

        // ------------------------------------------------------------------ 2. results
        const float ResMenuW = 210f, ResBtnH = 60f;
        const string FitName = "FitContent";

        static void PatchResults(ResultsScreen rs)
        {
            var sheet = rs.sheet != null ? rs.sheet : (rs.continueButton != null ? (RectTransform)rs.continueButton.transform.parent : null);
            if (sheet == null) return;
            // report + vote board need ~1860 ref px side by side → on 4:3 they were clipped at both edges: put them in a
            // stretched container that scales down uniformly when the canvas is narrower (FitToParentWidth)
            var fit = rs.transform.Find(FitName) as RectTransform;
            if (fit == null)
            {
                fit = R(rs.transform, FitName); fit.Stretch();
                fit.SetSiblingIndex(sheet.parent == rs.transform ? sheet.GetSiblingIndex() : rs.transform.childCount - 1);
            }
            if (sheet.parent != fit) sheet.SetParent(fit, false);
            if (rs.voteBoard != null && rs.voteBoard.transform.parent != fit) rs.voteBoard.transform.SetParent(fit, false);
            if (!fit.TryGetComponent(out FitToParentWidth fw)) fw = fit.gameObject.AddComponent<FitToParentWidth>();
            fw.designWidth = 1860f; fw.designHeight = 0f;
            EditorUtility.SetDirty(fw);
            // 70 px taller sheet: room for the button row under the stamp (was 870; the stamp sat on the host button)
            sheet.sizeDelta = new Vector2(820f, 940f);
            // host button: bottom-right (unchanged place), label is set at runtime (Back to the Cabin / Restart)
            if (rs.continueButton != null)
            {
                ((RectTransform)rs.continueButton.transform).BR(-44f, 26f, 270f, 66f);
                EnsurePunch(rs.continueButton);
            }
            // Main Menu: bottom-left — left of the stamp's lowest corner, so the stamp never sits on it
            var menu = ReplaceBrass(sheet, "MainMenuButton", UIStrings.MainMenu, ResMenuW, ResBtnH, 20);
            ((RectTransform)menu.transform).BL(44f, 26f, ResMenuW, ResBtnH);
            menu.gameObject.SetActive(false);
            rs.menuButton = menu;
            // client: wait text in the host button's place (right-aligned, wraps, best fit)
            if (rs.waitText != null)
            {
                rs.waitText.rectTransform.BR(-44f, 26f, 290f, 66f);
                rs.waitText.alignment = TextAnchor.MiddleRight;
                rs.waitText.horizontalOverflow = HorizontalWrapMode.Wrap;
                rs.waitText.resizeTextForBestFit = true; rs.waitText.resizeTextMinSize = 12; rs.waitText.resizeTextMaxSize = 18;
            }
            // auto-continue countdown: one line above Main Menu, under the stamp's lower edge
            if (rs.autoText != null)
            {
                rs.autoText.rectTransform.BL(50f, 96f, 400f, 24f);
                rs.autoText.alignment = TextAnchor.MiddleLeft;
                rs.autoText.horizontalOverflow = HorizontalWrapMode.Wrap;
                rs.autoText.resizeTextForBestFit = true; rs.autoText.resizeTextMinSize = 10; rs.autoText.resizeTextMaxSize = 14;
            }
            rs.buttonsIntro = EnsureIntro(rs.gameObject, menu.transform, rs.continueButton != null ? rs.continueButton.transform : null);
            EditorUtility.SetDirty(rs);
        }

        // ------------------------------------------------------------------ 3. letters
        static void PatchLetter(LetterScreen ls)
        {
            if (ls.button == null) return;
            var sheet = (RectTransform)ls.button.transform.parent;
            ((RectTransform)ls.button.transform).BR(-40f, 24f, 220f, 62f);
            EnsurePunch(ls.button);
            if (ls.wishlistButton != null) EnsurePunch(ls.wishlistButton);
            // Main Menu bottom-left (stamp's lowest corner is ~114 px above the sheet bottom, the button ends at 86)
            var menu = ReplaceBrass(sheet, "MainMenuButton", UIStrings.MainMenu, 210f, 62f, 20);
            ((RectTransform)menu.transform).BL(40f, 24f, 210f, 62f);
            menu.gameObject.SetActive(false);
            ls.menuButton = menu;
            // client wait text (Fired) in the Restart button's place
            var old = sheet.Find("WaitHost");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var wait = Txt(sheet, "WaitHost", UIStrings.WaitHostRestart, FontRole.Typewriter, 17, UIColors.A(UIColors.Ink, 0.75f), TextAnchor.MiddleRight, FontStyle.Bold, true);
            wait.rectTransform.BR(-40f, 24f, 300f, 62f);
            wait.resizeTextForBestFit = true; wait.resizeTextMinSize = 12; wait.resizeTextMaxSize = 17;
            wait.raycastTarget = false;
            wait.gameObject.SetActive(false);
            ls.waitText = wait;
            ls.buttonsIntro = EnsureIntro(ls.gameObject, menu.transform, ls.button.transform);
            EditorUtility.SetDirty(ls);
        }

        // ------------------------------------------------------------------ helpers
        static BrassButton ReplaceBrass(Transform parent, string name, string label, float w, float h, int font)
        {
            var old = parent.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); // rebuild cleanly (idempotent)
            var bb = Brass(parent, name, label, w, h, font);
            EnsurePunch(bb);
            return bb;
        }

        static void EnsurePunch(BrassButton bb)
        {
            if (!bb.TryGetComponent(out ButtonPunch p)) p = bb.gameObject.AddComponent<ButtonPunch>();
            EditorUtility.SetDirty(p);
        }

        static EndButtonsIntro EnsureIntro(GameObject screen, params Transform[] items)
        {
            if (!screen.TryGetComponent(out EndButtonsIntro fx)) fx = screen.AddComponent<EndButtonsIntro>();
            fx.items = items.Where(t => t != null).Cast<RectTransform>().ToArray();
            EditorUtility.SetDirty(fx);
            return fx;
        }

        // ------------------------------------------------------------------ preview (needs graphics)
        public static void PreviewBatch()
        {
            int code = 0;
            try { Preview(Environment.GetEnvironmentVariable("FINALSCREENS_PREVIEW_DIR")); }
            catch (Exception e) { Debug.LogError("[UIUX] Final screens preview failed: " + e); code = 1; }
            finally { UIClock.Manual = false; UISound.Muted = false; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static Camera s_Cam;
        static Dictionary<string, Texture2D> s_Bg;

        static ResultData DemoResult(bool success)
        {
            var m = typeof(UIPreview).GetMethod("DemoResult", BindingFlags.NonPublic | BindingFlags.Static);
            return (ResultData)m.Invoke(null, new object[] { success });
        }

        public static void Preview(string outDir)
        {
            if (string.IsNullOrEmpty(outDir)) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/FinalScreensPreview"));
            Directory.CreateDirectory(outDir);
            ShaderUtil.allowAsyncCompilation = false;
            UIClock.Manual = true; UISound.Muted = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                var t = typeof(UIPreview);
                t.GetMethod("BuildBackgrounds", BindingFlags.NonPublic | BindingFlags.Static)?.Invoke(null, null);
                s_Bg = t.GetField("s_Bg", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as Dictionary<string, Texture2D>;
            }
            catch (Exception e) { Debug.LogWarning("[UIUX] preview backgrounds failed: " + e.Message); }

            var camGo = new GameObject("UICam");
            s_Cam = camGo.AddComponent<Camera>();
            s_Cam.clearFlags = CameraClearFlags.SolidColor; s_Cam.backgroundColor = new Color(0.08f, 0.1f, 0.18f, 1f);
            s_Cam.cullingMask = 1 << 5; s_Cam.orthographic = true; s_Cam.nearClipPlane = 0.1f; s_Cam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0, 5000, -10);
            var d = camGo.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None;

            var isl = AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.IslandPrefab);
            IslandUIController Hud(GameObject r) { var c = r.GetComponent<IslandUIController>(); c.demoMode = true; c.hud.ApplyDemo("night"); return c; }
            foreach (var (w, h) in new[] { (1920, 1080), (1440, 1080) })
            {
                string sz = "_" + w + "x" + h;
                Shot(outDir, "pause_solo" + sz, isl, "night", w, h, r => { var c = Hud(r); c.pause.DemoOnline = 0; c.pause.OpenImmediate(); });
                Shot(outDir, "pause_online" + sz, isl, "night", w, h, r => { var c = Hud(r); c.pause.DemoOnline = 1; c.pause.DemoCode = "K7Q2MX"; c.pause.OpenImmediate(); });
                Shot(outDir, "results_passed" + sz, isl, "dawn", w, h, r =>
                {
                    var c = Hud(r);
                    c.results.demo = true; c.results.voteBoard.demo = true;
                    c.results.Show(DemoResult(true)); c.results.OpenImmediate(); c.results.SkipToEnd();
                    c.results.voteBoard.panel.SetShown(true);
                });
                Shot(outDir, "results_strike" + sz, isl, "dawn", w, h, r =>
                {
                    var c = Hud(r);
                    c.results.demo = true;
                    c.results.Show(DemoResult(false)); c.results.OpenImmediate(); c.results.SkipToEnd();
                });
                Shot(outDir, "fired" + sz, isl, "night", w, h, r =>
                {
                    var c = Hud(r);
                    c.firedLetter.demo = true; c.firedLetter.ShowFired(); c.firedLetter.OpenImmediate(); c.firedLetter.SkipToEnd();
                });
            }
            Shot(outDir, "results_strike_client_1920x1080", isl, "dawn", 1920, 1080, r =>
            {
                var c = Hud(r);
                c.results.demo = true; c.results.demoIsHost = false;
                c.results.Show(DemoResult(false)); c.results.OpenImmediate(); c.results.SkipToEnd();
            });
            Shot(outDir, "fired_client_1920x1080", isl, "night", 1920, 1080, r =>
            {
                var c = Hud(r);
                c.firedLetter.demo = true; c.firedLetter.demoClient = true; c.firedLetter.ShowFired(); c.firedLetter.OpenImmediate(); c.firedLetter.SkipToEnd();
            });
            Shot(outDir, "season_1920x1080", isl, "dawn", 1920, 1080, r =>
            {
                var c = Hud(r);
                c.seasonLetter.demo = true; c.seasonLetter.ShowSeason(); c.seasonLetter.OpenImmediate(); c.seasonLetter.SkipToEnd();
            });
            Debug.Log("[UIUX] Final screens preview written to " + outDir);
        }

        static void Shot(string outDir, string name, GameObject prefab, string bg, int w, int h, Action<GameObject> setup)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var canvas = go.GetComponent<Canvas>();
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                rt.Create();
                s_Cam.targetTexture = rt; s_Cam.orthographicSize = h * 0.5f / 100f;
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = s_Cam; canvas.planeDistance = 5f;
                var scaler = go.GetComponent<CanvasScaler>(); if (scaler != null) scaler.enabled = false;
                canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w / 1920f, 2f), Mathf.Log(h / 1080f, 2f), 0.5f));
                if (s_Bg != null && s_Bg.TryGetValue(bg, out var tex) && tex != null)
                {
                    var bgR = R(go.transform, "PreviewBackground"); bgR.Stretch(); bgR.SetAsFirstSibling();
                    var bgc = bgR.gameObject.AddComponent<Canvas>(); bgc.overrideSorting = true; bgc.sortingOrder = -100;
                    var raw = bgR.gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
                    float ta = tex.width / (float)tex.height, sa = w / (float)h;
                    raw.uvRect = sa > ta ? new Rect(0, 0.5f - ta / sa * 0.5f, 1, ta / sa) : new Rect(0.5f - sa / ta * 0.5f, 0, sa / ta, 1);
                }
                foreach (var lc in go.GetComponentsInChildren<LoadingCurtain>(true)) if (lc.canvas != null) lc.canvas.enabled = false;
                FontProvider.ApplyAll(go); UIFont.RelocalizeAll(go);
                Canvas.ForceUpdateCanvases();
                setup(go);
                FontProvider.ApplyAll(go);
                UIClock.Advance(go, 1.5f);
                foreach (var t in go.GetComponentsInChildren<Text>(true)) t.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                UIPreview.RenderCam(s_Cam, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0); outTex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(outTex);
                s_Cam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
                Debug.Log("[UIUX] preview shot " + name);
            }
            catch (Exception e) { Debug.LogError("[UIUX] preview shot " + name + " failed: " + e); }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
