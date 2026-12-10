// Arayüz doğrulama: UI prefablarını geçici sahnede sahte verilerle (demo modu) açar, gerçek ada sahnesinin render'ı üstüne
// Screen Space Camera ile basar ve tools/screens/ui_*.png kaydeder. Batch: -executeMethod Fener.EditorTools.UIBuild.UIPreview.Render -Graphics
using System;
using System.Collections.Generic;
using System.IO;
using Fener.Gameplay;
using Fener.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Fener.EditorTools.UIBuild
{
    public static class UIPreview
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));
        static readonly Dictionary<string, Texture2D> s_Bg = new Dictionary<string, Texture2D>();
        static Camera s_UICam;

        // [POLISH] dil seçimli önizleme: RenderTR → ui_*_tr.png yerine ui_*.png (Türkçe), RenderEN → ui_*_en.png
        static string s_Suffix = "";
        public static void RenderEN() { Fener.Core.Loc.Set(Fener.Core.GameLanguage.English, false); s_Suffix = "_en"; Render(); }
        public static void RenderTR() { Fener.Core.Loc.Set(Fener.Core.GameLanguage.Turkish, false); s_Suffix = ""; Render(); }
        public static void BuildAndRenderBoth()
        {
            try { UIBuilder.BuildPrefabs(); } catch (Exception e) { Debug.LogError("[FENER] UIBuilder failed: " + e); }
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.Turkish, false); s_Suffix = "";
            try { RenderAll(); } catch (Exception e) { Debug.LogError("[FENER] UIPreview TR failed: " + e); }
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.English, false); s_Suffix = "_en";
            RenderEN();
        }

        // [DEMO CİLA] yalnız demo cilası çekimleri (TR + EN): ana menü demo, rehber fişi, demo sonu mektubu
        static HashSet<string> s_Only;
        public static void DemoPolishShots()
        {
            try { UIBuilder.BuildPrefabs(); } catch (Exception e) { Debug.LogError("[FENER] UIBuilder failed: " + e); }
            s_Only = new HashSet<string> { "ui_mainmenu_demo", "ui_hud_night", "ui_hud_guide_depot", "ui_hud_guide_mail", "ui_demo_end" };
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.Turkish, false); s_Suffix = "";
            try { RenderAll(); } catch (Exception e) { Debug.LogError("[FENER] UIPreview TR failed: " + e); }
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.English, false); s_Suffix = "_en";
            Render();
        }

        // [M3 UI] yalnız M3 UI çekimleri: TR hepsi, EN dükkân + etiket + gösterge + rapor
        public static void M3UIShots()
        {
            try { UIBuilder.BuildPrefabs(); } catch (Exception e) { Debug.LogError("[FENER] UIBuilder failed: " + e); }
            s_Only = new HashSet<string> { "ui_shop", "ui_shop_kits", "ui_hud_night", "ui_hud_hub", "ui_hud_tag_flash", "ui_hud_tag_done", "ui_hud_g_crane", "ui_hud_g_sling", "ui_hud_g_spring", "ui_hud_g_oil", "ui_results" };
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.Turkish, false); s_Suffix = "";
            try { RenderAll(); } catch (Exception e) { Debug.LogError("[FENER] UIPreview TR failed: " + e); }
            s_Only = new HashSet<string> { "ui_shop", "ui_shop_kits", "ui_hud_tag_flash", "ui_hud_g_sling", "ui_results" };
            Fener.Core.Loc.Set(Fener.Core.GameLanguage.English, false); s_Suffix = "_en";
            Render();
        }

        public static void Render()
        {
            int code = 0;
            try { RenderAll(); }
            catch (Exception e) { Debug.LogError("[FENER] UIPreview failed: " + e); code = 1; }
            finally { UIClock.Manual = false; UISound.Muted = false; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Dokular + ikonlar + prefablar + ekran görüntüleri (tam tur).</summary>
        public static void FullBatch()
        {
            try { UIGen.BuildAll(true); } catch (Exception e) { Debug.LogError("[FENER] UIGen failed: " + e); }
            BuildAndRender();
        }

        /// <summary>Önce prefabları yeniden kurar, sonra render alır.</summary>
        public static void BuildAndRender()
        {
            try { UIBuilder.BuildPrefabs(); } catch (Exception e) { Debug.LogError("[FENER] UIBuilder failed: " + e); }
            Render();
        }

        static void RenderAll()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(OutDir);
            UIClock.Manual = true; UISound.Muted = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try { Debug.Log("[FENER] fonts: " + string.Join(", ", Font.GetOSInstalledFontNames()).Substring(0, 400)); } catch { }
            foreach (FontRole r in Enum.GetValues(typeof(FontRole))) Debug.Log("[FENER] font " + r + " = " + FontProvider.Describe(r));
            BuildBackgrounds();

            var camGo = new GameObject("UICam");
            s_UICam = camGo.AddComponent<Camera>();
            s_UICam.clearFlags = CameraClearFlags.SolidColor; s_UICam.backgroundColor = new Color(0.08f, 0.1f, 0.18f, 1f);
            s_UICam.cullingMask = 1 << 5; s_UICam.orthographic = true; s_UICam.nearClipPlane = 0.1f; s_UICam.farClipPlane = 100f;
            camGo.transform.position = new Vector3(0, 5000, -10);
            var d = camGo.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = false; d.antialiasing = AntialiasingMode.None;

            var menuP = AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.MainMenuPrefab);
            var islP = AssetDatabase.LoadAssetAtPath<GameObject>(UIBuilder.IslandPrefab);

            Shot("ui_mainmenu", menuP, "menu", 1920, 1080, root => root.GetComponent<MainMenuController>().ApplyDemo("root"), 1.2f);
            Shot("ui_mainmenu_demo", menuP, "menu", 1920, 1080, root => { var mm = root.GetComponent<MainMenuController>(); mm.ApplyDemo("root"); mm.ShowDemoBadge(); }, 1.2f); // [DEMO CİLA]
            Shot("ui_mainmenu_1610", menuP, "menu", 1920, 1200, root => root.GetComponent<MainMenuController>().ApplyDemo("root"), 1.2f);
            Shot("ui_mainmenu_219", menuP, "menu", 2560, 1080, root => root.GetComponent<MainMenuController>().ApplyDemo("root"), 1.2f);
            Shot("ui_menu_host", menuP, "menu", 1920, 1080, root => root.GetComponent<MainMenuController>().ApplyDemo("host"), 1.2f);
            Shot("ui_menu_join", menuP, "menu", 1920, 1080, root => root.GetComponent<MainMenuController>().ApplyDemo("join"), 1.2f);
            Shot("ui_wardrobe", menuP, "menu", 1920, 1080, root =>
            {
                var mm = root.GetComponent<MainMenuController>();
                mm.ApplyDemo("wardrobe");
                mm.wardrobe.Refresh();
                mm.wardrobe.DemoHover(7);
                var prev = mm.wardrobe.preview;
                prev.Build(); prev.Pose(1.3f);
                if (prev.StageCamera != null) RenderCam(prev.StageCamera, prev.Texture);
            }, 1.2f);
            Shot("ui_settings", menuP, "menu", 1920, 1080, root =>
            {
                var mm = root.GetComponent<MainMenuController>();
                mm.ApplyDemo("settings");
                mm.settings.demoLevel = 0.045f;
                mm.settings.LoadValues();
                mm.settings.SelectTab(3);
            }, 1.2f);
            // [POLISH] Görüntü (dil satırı) ve Kontrol (ipuçları + hedef işaretleri) sekmeleri
            Shot("ui_settings_display", menuP, "menu", 1920, 1080, root =>
            {
                var mm = root.GetComponent<MainMenuController>();
                mm.ApplyDemo("settings"); mm.settings.LoadValues(); mm.settings.SelectTab(0);
            }, 1.2f);
            Shot("ui_settings_controls", menuP, "menu", 1920, 1080, root =>
            {
                var mm = root.GetComponent<MainMenuController>();
                mm.ApplyDemo("settings"); mm.settings.LoadValues(); mm.settings.SelectTab(1);
            }, 1.2f);
            Shot("ui_settings_audio", menuP, "menu", 1920, 1080, root =>
            {
                var mm = root.GetComponent<MainMenuController>();
                mm.ApplyDemo("settings"); mm.settings.LoadValues(); mm.settings.SelectTab(2);
            }, 1.2f);

            Shot("ui_hud_night", islP, "night", 1920, 1080, root => Hud(root, "night"), 1.5f);
            Shot("ui_emote_wheel", islP, "night", 1920, 1080, root => // [İFADE ÇARKI] açık çark, "Dans" seçili
            {
                Hud(root, "night");
                root.GetComponentInChildren<EmoteWheel>(true).DemoShow(2);
            }, 1.2f);
            Shot("ui_hud_guide_depot", islP, "night", 1920, 1080, root => Hud(root, "guide_depot"), 1.5f); // [DEMO CİLA]
            Shot("ui_hud_guide_mail", islP, "night", 1920, 1080, root => Hud(root, "guide_mail"), 1.5f);
            Shot("ui_hud_night_219", islP, "night", 2560, 1080, root => Hud(root, "night"), 1.5f);
            Shot("ui_hud_night_1610", islP, "night", 1920, 1200, root => Hud(root, "night"), 1.5f);
            Shot("ui_hud_ghost", islP, "night", 1920, 1080, root => Hud(root, "ghost"), 1.5f);
            Shot("ui_hud_hub", islP, "dusk", 1920, 1080, root => Hud(root, "hub"), 1.5f);
            Shot("ui_shop", islP, "dusk", 1920, 1080, root =>
            {
                Hud(root, "hub");
                var c = root.GetComponent<IslandUIController>();
                c.shop.demo = true; c.shop.demoMoney = 340; c.shop.demoOwnedMask = (1 << 1);
                c.shop.demoKitBuiltMask = 1; // [M2 UI] boru hattı kurulu, mancınık alınabilir
                c.shop.OpenImmediate();
            }, 1.2f);
            Shot("ui_shop_kits", islP, "dusk", 1920, 1080, root => // [M3 UI] Kurulumlar sekmesi: 7 kurulum, çiftler yan yana
            {
                Hud(root, "hub");
                var c = root.GetComponent<IslandUIController>();
                c.shop.demo = true; c.shop.demoMoney = 90;
                c.shop.demoKitBuiltMask = (1 << 0) | (1 << 4); // boru hattı + otomatik düdük kurulu
                c.shop.kits[1].partRows[0].demoOwned = 1; // mancınık çerçevesi geldi; kol 100 kasa yetmez, ağ 80 alınabilir
                c.shop.kits[2].partRows[0].demoOwned = 1; // vinç direği geldi
                c.shop.kits[5].partRows[0].demoOwned = 1; // martı kulübesi geldi
                c.shop.OpenImmediate(); c.shop.SelectTab(1);
            }, 1.2f);
            Shot("ui_hud_catapult", islP, "night", 1920, 1080, root => Hud(root, "catapult"), 1.5f); // [M2 UI] nişan/gerginlik
            // [M3 UI] istasyon etiketi hâlleri + kurulum göstergeleri
            Shot("ui_hud_tag_flash", islP, "night", 1920, 1080, root => Hud(root, "tag_flash"), 1.5f);
            Shot("ui_hud_tag_done", islP, "night", 1920, 1080, root => Hud(root, "tag_done"), 1.5f);
            Shot("ui_hud_g_crane", islP, "night", 1920, 1080, root => Hud(root, "g_crane"), 1.5f);
            Shot("ui_hud_g_sling", islP, "night", 1920, 1080, root => Hud(root, "g_sling"), 1.5f);
            Shot("ui_hud_g_spring", islP, "night", 1920, 1080, root => Hud(root, "g_spring"), 1.5f);
            Shot("ui_hud_g_oil", islP, "night", 1920, 1080, root => Hud(root, "g_oil"), 1.5f);
            Shot("ui_results", islP, "dawn", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.results.demo = true; c.results.voteBoard.demo = true;
                c.results.Show(DemoResult(true));
                c.results.OpenImmediate();
                c.results.SkipToEnd();
                c.results.voteBoard.panel.SetShown(true);
            }, 1.2f);
            Shot("ui_results_typing", islP, "dawn", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.results.demo = true; c.results.voteBoard.demo = true;
                c.results.Show(DemoResult(false));
                c.results.OpenImmediate();
            }, 2.6f);
            Shot("ui_results_fail", islP, "dawn", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.results.demo = true;
                c.results.Show(DemoResult(false));
                c.results.OpenImmediate();
                c.results.SkipToEnd();
            }, 1.2f);
            Shot("ui_pause", islP, "night", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.pause.DemoCode = "K7Q2MX";
                c.pause.OpenImmediate();
                c.pause.resumeItem.ForceHover(true);
            }, 1.2f);
            Shot("ui_players", islP, "night", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.players.demo = new List<PlayersPanel.DemoPlayer>
                {
                    new PlayersPanel.DemoPlayer { name = "Kaptan Rıza", color = 0, host = true, you = true, ping = 0 },
                    new PlayersPanel.DemoPlayer { name = "Ayşe", color = 4, talking = true, ping = 38 },
                    new PlayersPanel.DemoPlayer { name = "Mehmet", color = 2, ghost = true, ping = 61 },
                    new PlayersPanel.DemoPlayer { name = "Deniz", color = 6, muted = true, ping = 112 },
                };
                c.players.OpenImmediate();
            }, 1.2f);
            Shot("ui_fired", islP, "night", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.firedLetter.demo = true; c.firedLetter.ShowFired(); c.firedLetter.OpenImmediate(); c.firedLetter.SkipToEnd();
            }, 1.2f);
            Shot("ui_season", islP, "dawn", 1920, 1080, root =>
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.seasonLetter.demo = true; c.seasonLetter.ShowSeason(); c.seasonLetter.OpenImmediate(); c.seasonLetter.SkipToEnd();
            }, 1.2f);
            Shot("ui_demo_end", islP, "dawn", 1920, 1080, root => // [DEMO]
            {
                Hud(root, "night");
                var c = root.GetComponent<IslandUIController>();
                c.seasonLetter.demo = true; c.seasonLetter.ShowDemoEnd(); c.seasonLetter.OpenImmediate(); c.seasonLetter.SkipToEnd();
            }, 1.2f);
            Shot("ui_loading", menuP, "menu", 1920, 1080, root =>
            {
                var lc = root.GetComponentInChildren<LoadingCurtain>(true);
                lc.ShowImmediate(UIStrings.LoadToIsland);
            }, 0.6f);
            Debug.Log("[FENER] UIPreview rendered to " + OutDir);
        }

        static void Hud(GameObject root, string scenario)
        {
            var c = root.GetComponent<IslandUIController>();
            c.demoMode = true;
            c.hud.ApplyDemo(scenario);
        }

        static ResultData DemoResult(bool success)
        {
            var players = new[]
            {
                new PlayerNightStats { clientId = 0, name = new Unity.Collections.FixedString64Bytes("Kaptan Rıza"), itemsBroken = 1, deaths = 0, fuelPoured = 64, akceDelivered = 140, itemsDelivered = 4, longestFall = 3.1f, repairs = 2 },
                new PlayerNightStats { clientId = 1, name = new Unity.Collections.FixedString64Bytes("Ayşe"), itemsBroken = 3, deaths = 2, fuelPoured = 22, akceDelivered = 74, itemsDelivered = 2, revivesGiven = 1 },
                new PlayerNightStats { clientId = 2, name = new Unity.Collections.FixedString64Bytes("Mehmet"), itemsBroken = 0, deaths = 1, fuelPoured = 40, akceDelivered = 0, longestFall = 7.4f, launches = 2 },
            };
            return new ResultData
            {
                success = success, failReason = (byte)(success ? 0 : 3), nightIndex = 2, earnings = success ? 236 : 168, keptEarnings = success ? 236 : 84,
                quota = 210, teamMoneyAfter = success ? 576 : 424, strikesAfter = success ? 1 : 2, maxStrikes = 3, shipsSaluted = 3, shipsCrashed = 1,
                itemsDelivered = 6, itemsBroken = 4, revives = 1, repairs = 2, fuelPoured = 126, modifier = (byte)ModifierType.Moonlight, nightSeconds = 600, players = players,
                // [M2 UI] kurulumlar + mancınık satırı + uçan bekçi ödülü
                stationsBuiltMask = success ? (1u << Fener.Gameplay.StationCatalog.AllIds.Length) - 1u : 0u, // [M4 UI] 11 kurulumun hepsi (taşma testi) catapultHits = success ? 3 : 0, catapultMisses = success ? 2 : 0,
                telegramsDone = 2, telegramsTotal = 3, mailState = (byte)MailState.Passed,
            };
        }

        // ------------------------------------------------------------------ arka planlar
        static void BuildBackgrounds()
        {
            try
            {
                var rigP = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Environment/Lighting_Rig.prefab");
                var rig = rigP != null ? (GameObject)PrefabUtility.InstantiatePrefab(rigP) : null;
                var dnl = rig != null ? rig.GetComponent<Fener.Visual.DayNightLighting>() : null;
                var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Mat_Sky.mat");
                if (sky != null) RenderSettings.skybox = sky;
                var island = new GameObject("Island").transform;
                Fener.EditorTools.Art.IslandLayout.Populate(island, 1, true);
                foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(4f, true, true);
                var camGo = new GameObject("BgCam");
                var cam = camGo.AddComponent<Camera>();
                cam.allowHDR = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f; cam.cullingMask = ~(1 << 5);
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.requiresDepthTexture = true; data.requiresColorTexture = true;
                Vector3 G(float x, float z) => new Vector3(x, Fener.Visual.IslandShape.MeshHeight(x, z), z);
                void Bg(string key, float night, Vector3 pos, Vector3 look, float fov)
                {
                    if (dnl != null) dnl.SetPhase(night);
                    cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                    var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                    rt.Create();
                    RenderCam(cam, rt);
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
                    RenderTexture.active = prev; cam.targetTexture = null; rt.Release();
                    s_Bg[key] = tex;
                }
                Bg("menu", 1f, new Vector3(-62f, 26f, -128f), new Vector3(10f, 14f, 30f), 46f);
                Vector3 eye = G(-6f, -96f) + Vector3.up * 1.6f;
                Bg("night", 1f, eye, G(2f, -60f) + Vector3.up * 4f, 75f);
                Bg("dusk", 0f, G(4f, -86f) + Vector3.up * 1.6f, new Vector3(0f, 2.4f, -71f), 75f);
                Bg("dawn", 0.45f, new Vector3(-40f, 20f, -120f), new Vector3(0f, 10f, 0f), 60f);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
            catch (Exception e) { Debug.LogWarning("[FENER] UIPreview background failed (koyu zemin kullanılacak): " + e.Message); }
        }

        public static void RenderCam(Camera cam, RenderTexture rt)
        {
            cam.targetTexture = rt;
            bool done = false;
            try
            {
                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) { RenderPipeline.SubmitRenderRequest(cam, req); done = true; }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] render request failed: " + e.Message); }
            if (!done) cam.Render();
        }

        // ------------------------------------------------------------------ çekim
        static void Shot(string name, GameObject prefab, string bg, int w, int h, Action<GameObject> setup, float seconds)
        {
            if (s_Only != null && !s_Only.Contains(name)) return; // [DEMO CİLA] alt küme çekimi
            if (prefab == null) { Debug.LogError("[FENER] UIPreview: prefab yok"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var canvas = go.GetComponent<Canvas>();
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                rt.Create();
                s_UICam.targetTexture = rt;
                s_UICam.orthographicSize = h * 0.5f / 100f;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = s_UICam; canvas.planeDistance = 5f;
                var scaler = go.GetComponent<CanvasScaler>();
                if (scaler != null) scaler.enabled = false;
                float scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w / 1920f, 2f), Mathf.Log(h / 1080f, 2f), 0.5f));
                canvas.scaleFactor = scale;
                // arka plan
                if (s_Bg.TryGetValue(bg, out var tex))
                {
                    var bgR = K.R(go.transform, "PreviewBackground"); bgR.Stretch(); bgR.SetAsFirstSibling();
                    var bgc = bgR.gameObject.AddComponent<Canvas>(); bgc.overrideSorting = true; bgc.sortingOrder = -100;
                    var raw = bgR.gameObject.AddComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
                    float ta = tex.width / (float)tex.height, sa = w / (float)h;
                    raw.uvRect = sa > ta ? new Rect(0, 0.5f - ta / sa * 0.5f, 1, ta / sa) : new Rect(0.5f - sa / ta * 0.5f, 0, sa / ta, 1);
                }
                // perdeler kapalı (menü hariç ui_loading)
                foreach (var lc in go.GetComponentsInChildren<LoadingCurtain>(true)) if (lc.canvas != null) lc.canvas.enabled = false;
                FontProvider.ApplyAll(go);
                UIFont.RelocalizeAll(go);
                Canvas.ForceUpdateCanvases();
                setup(go);
                FontProvider.ApplyAll(go);
                UIClock.Advance(go, seconds);
                foreach (var t in go.GetComponentsInChildren<Text>(true)) t.SetAllDirty();
                Canvas.ForceUpdateCanvases();
                RenderCam(s_UICam, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
                outTex.ReadPixels(new Rect(0, 0, w, h), 0, 0); outTex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(OutDir, name + s_Suffix + ".png"), outTex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(outTex);
                s_UICam.targetTexture = null; rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
                Debug.Log("[FENER] UIPreview shot " + name);
            }
            catch (Exception e) { Debug.LogError("[FENER] UIPreview shot " + name + " failed: " + e); }
            finally
            {
                foreach (var s in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (s != null && s.name == "WardrobeStage") UnityEngine.Object.DestroyImmediate(s.gameObject);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
