// Görsel doğrulama: bellekte geçici önizleme sahnesi kurar (ada + ışık + gökyüzü + deniz + fener ışını + karakterler + eşyalar + yaratıklar),
// birkaç kameradan render alıp tools/screens/art_*.png olarak kaydeder. Batch: -executeMethod Fener.EditorTools.Art.ArtPreview.Render -Graphics
using System;
using System.Collections.Generic;
using System.IO;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools.Art
{
    public static class ArtPreview
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));
        const int W = 1600, H = 900;

        [MenuItem("Fener/Art/Render Preview Screens")]
        public static void RenderMenu() => DoRender(false);

        public static void Render() => DoRender(true);

        /// <summary>Önce tüm varlıkları üretir, sonra render alır.</summary>
        public static void BuildAndRender()
        {
            try { ArtBuild.Run(); } catch (Exception e) { Debug.LogError("[FENER] build failed " + e); }
            DoRender(true);
        }

        static void DoRender(bool exit)
        {
            int code = 0;
            try { RenderAll(); }
            catch (Exception e) { Debug.LogError("[FENER] ArtPreview failed: " + e); code = 1; }
            if (exit && Application.isBatchMode) EditorApplication.Exit(code);
        }

        static GameObject Prefab(string rel) => AssetDatabase.LoadAssetAtPath<GameObject>(ArtIO.EnvPrefabRoot + "/" + rel + ".prefab");

        static GameObject Inst(string rel, Vector3 pos, float yaw, Transform parent = null)
        {
            var p = Prefab(rel);
            if (p == null) { Debug.LogWarning("[FENER] preview prefab missing " + rel); return new GameObject(rel); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return go;
        }

        static GameObject Player(Vector3 pos, float yaw, int color, int hat, float mouthOpen, Transform parent)
        {
            var go = Inst("Visual/Player_Visual", pos, yaw, parent);
            var body = go.transform.Find("Body").GetComponent<MeshRenderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", PlayerModelInfo.OverallColors[color]);
            body.SetPropertyBlock(mpb, PlayerModelInfo.BodyOverallsSubmesh);
            var head = go.transform.Find("Head");
            head.Find("Mouth").localScale = new Vector3(1f, Mathf.Lerp(PlayerModelInfo.MouthClosedScaleY, 1f, mouthOpen), 1f);
            if (hat >= 0)
            {
                var h = Inst("Visual/Hat_" + PlayerModelInfo.HatKeys[hat], Vector3.zero, 0, head.Find("HatAnchor"));
                h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity;
            }
            // hafif poz: eller
            go.transform.Find("HandL").localRotation = Quaternion.Euler(0, 0, -20f);
            go.transform.Find("HandR").localRotation = Quaternion.Euler(0, 0, 20f);
            return go;
        }

        static void RenderAll()
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var (n, p) in new[] { ("DockStart", IslandAnchors.DockStart), ("DockEnd", IslandAnchors.DockEnd), ("CabinFront", new Vector3(0, 0, -77f)), ("North", new Vector3(0, 0, 92f)), ("Wreck", IslandAnchors.WreckHull), ("Barn", IslandAnchors.BarnBase), ("LhCliff", new Vector3(0, 0, 85f)) })
                Debug.Log($"[FENER] probe {n}: ground={IslandShape.MeshHeight(p.x, p.z):F2} coastDist={IslandShape.CoastDistance(p.x, p.z):F1}");
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var rig = Inst("Lighting_Rig", Vector3.zero, 0);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);

            // karakterler (kulübe önü)
            var actors = new GameObject("Preview_Actors").transform;
            for (int i = 0; i < 8; i++)
            {
                float x = -5.6f + i * 1.6f;
                float z = -79.2f + Mathf.Abs(i - 3.5f) * 0.25f;
                Player(new Vector3(x, IslandShape.MeshHeight(x, z), z), 180f + (i - 3.5f) * 5f, i, i, (i % 3) / 2f, actors);
            }
            Inst("Visual/KeeperBird_Visual", new Vector3(2.2f, 3.4f, -79.5f), 200f, actors);

            // eşyalar (iskele platformu)
            Vector3 de = IslandAnchors.DockEnd;
            string[] items = { "Item_FuelCanister", "Item_FuelBarrel", "Item_Lantern", "Item_Flare", "Item_Wrench", "Item_MessageBottle", "Item_Vase",
                               "Item_Compass", "Item_TreasureChest", "Item_CrystalBall", "Item_OldClock", "Item_RumKeg", "Item_GoldenBell" };
            float ix = -3.3f;
            for (int i = 0; i < items.Length; i++)
            {
                var p = Prefab("Visual/" + items[i]);
                var mf = p != null ? p.GetComponent<MeshFilter>() : null;
                var b = mf != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.3f);
                float w = b.size.x;
                bool row2 = i >= 7;
                if (i == 7) ix = -3.0f;
                var go = Inst("Visual/" + items[i], Vector3.zero, 160f + i * 7f, actors);
                go.transform.position = new Vector3(ix + w * 0.5f, de.y - b.min.y, de.z + (row2 ? 1.0f : 2.4f));
                ix += w + 0.3f;
                if (items[i] == "Item_Flare") { var g = go.transform.Find("Glow"); if (g) g.gameObject.SetActive(true); }
            }

            // yaratıklar (orman patikası)
            Vector3 cpos = new Vector3(7f, 0, -47f);
            Inst("Visual/Wraith_Visual", G(cpos.x - 1.5f, cpos.z + 4f), 200f, actors);
            Inst("Visual/Wraith_Visual", G(cpos.x + 4.5f, cpos.z + 9f), 230f, actors);
            Inst("Visual/Ghost_Visual", G(cpos.x + 2.2f, cpos.z + 1f), 160f, actors);
            Inst("Visual/Crab_Visual", G(cpos.x - 0.3f, cpos.z - 0.8f), 140f, actors);
            Inst("Visual/Seagull_Visual", G(cpos.x + 1f, cpos.z - 1.5f) + Vector3.up * 0.2f, 120f, actors);
            Player(G(cpos.x + 0.8f, cpos.z - 3.2f), 20f, 1, 3, 1f, actors);
            var lantern = Inst("Visual/Item_Lantern", G(cpos.x + 1.25f, cpos.z - 3.0f) + Vector3.up * 0.75f, 15f, actors);
            Inst("Visual/Seagull_Visual", new Vector3(1.2f, IslandAnchors.DockStart.y + 0.32f, -90f), 70f, actors);
            Inst("Visual/Crab_Visual", G(-18f, -80f), 30f, actors);
            Inst("Visual/Ship_Visual", new Vector3(-150f, 0.2f, 165f), 95f, actors);

            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(4f, true, true);

            var camGo = new GameObject("PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.allowMSAA = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1500f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.requiresDepthTexture = true;
            data.requiresColorTexture = true;

            void Shot(string name, float night, Vector3 pos, Vector3 look, float fov)
            {
                dnl.SetPhase(night);
                cam.transform.position = pos;
                cam.transform.LookAt(look);
                cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, name + ".png"));
            }

            Shot("art_island_night", 1f, new Vector3(-115f, 62f, -150f), new Vector3(5f, 6f, 5f), 48f);
            Shot("art_island_dusk", 0f, new Vector3(110f, 55f, -140f), new Vector3(0f, 6f, 0f), 50f);
            Shot("art_cabin_dusk", 0f, new Vector3(10f, 3.6f, -91f), new Vector3(0f, 3.5f, -71f), 52f);
            Shot("art_cabin_night", 1f, new Vector3(10f, 3.6f, -91f), new Vector3(0f, 3.5f, -71f), 52f);
            Shot("art_lighthouse", 1f, new Vector3(22f, 14f, 38f), new Vector3(0f, 24f, 70f), 55f);
            Shot("art_lamproom", 1f, new Vector3(5.5f, 34.6f, 63.5f), new Vector3(0f, 34.2f, 70f), 60f);
            Shot("art_characters", 0f, new Vector3(0f, 2.1f, -85.5f), new Vector3(0f, 1.3f, -79f), 50f);
            Shot("art_items", 1f, new Vector3(0f, 2.3f, de.z + 5.6f), new Vector3(0f, de.y + 0.2f, de.z + 1.5f), 50f);
            Shot("art_creatures", 1f, new Vector3(cpos.x + 1.5f, G(cpos.x, cpos.z - 8f).y + 2.2f, cpos.z - 8f), G(cpos.x + 1f, cpos.z + 3f) + Vector3.up * 1.4f, 55f);
            Shot("art_interior", 0f, new Vector3(1.6f, 2.6f, -72.3f), new Vector3(-1.4f, 1.3f, -68f), 72f);
            Shot("art_forest", 1f, G(5f, -3f) + Vector3.up * 2.4f, G(-14f, 14f) + Vector3.up * 2f, 62f);
            Debug.Log("[FENER] ArtPreview rendered to " + OutDir);
        }

        static Vector3 G(float x, float z) => new Vector3(x, IslandShape.MeshHeight(x, z), z);

        /// <summary>[POLISH] Cila yakın çekimleri: kuyu (4 açı), bank (2 yön), kulübe camı (içeriden/dışarıdan, alacakaranlık/gece),
        /// çam dalı çarpışma mesafesinden birinci şahıs, eldeki fener görünüm modeli. tools/screens/art_polish_*.png</summary>
        public static void RenderPolish()
        {
            int code = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.SetQualityLevel(1, true);
                Directory.CreateDirectory(OutDir);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var rig = Inst("Lighting_Rig", Vector3.zero, 0);
                var dnl = rig.GetComponent<DayNightLighting>();
                RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
                var root = new GameObject("Island").transform;
                IslandLayout.Populate(root, 1, true);
                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                void Shot(string name, float night, Vector3 pos, Vector3 look, float fov)
                {
                    dnl.SetPhase(night);
                    cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                    RenderTo(cam, Path.Combine(OutDir, "art_polish_" + name + ".png"));
                }
                // kuyu
                Vector3 w = G(IslandAnchors.Well.x, IslandAnchors.Well.z);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i * 90f + 35f) * Mathf.Deg2Rad;
                    Shot("well_" + i, 0f, w + new Vector3(Mathf.Cos(a) * 3.2f, 2.0f, Mathf.Sin(a) * 3.2f), w + Vector3.up * 0.8f, 50f);
                }
                // bank (iki yön)
                Vector3 bn = G(-3.5f, -22f);
                Shot("bench_front", 0f, bn + Quaternion.Euler(0, 80f, 0) * new Vector3(0.3f, 1.4f, -2.6f), bn + Vector3.up * 0.5f, 50f);
                Shot("bench_back", 0f, bn + Quaternion.Euler(0, 80f, 0) * new Vector3(-0.4f, 1.5f, 2.6f), bn + Vector3.up * 0.5f, 50f);
                // kulübe camı
                Vector3 cb = IslandAnchors.CabinBase + Vector3.up * CabinSpec.FloorHeight;
                Shot("window_inside_dusk", 0f, cb + new Vector3(-1.4f, 1.55f, 0.4f), cb + new Vector3(-2.7f, 1.45f, -6f), 62f);
                Shot("window_inside_night", 1f, cb + new Vector3(-1.4f, 1.55f, 0.4f), cb + new Vector3(-2.7f, 1.45f, -6f), 62f);
                Shot("window_outside_night", 1f, cb + new Vector3(-1.2f, 1.6f, -7.5f), cb + new Vector3(-2.7f, 1.4f, 0f), 50f);
                Shot("window_outside_dusk", 0f, cb + new Vector3(-1.2f, 1.6f, -7.5f), cb + new Vector3(-2.7f, 1.4f, 0f), 50f);
                // çam: oyuncunun durduğu yerden (dal katmanı collider'ı + kapsül yarıçapı) birinci şahıs
                Transform pine = null;
                foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("PineTree_B")) { pine = t; break; }
                if (pine != null)
                {
                    Vector3 tp = pine.position;
                    Vector3 dir = (new Vector3(0f, 0f, -80f) - tp); dir.y = 0f; dir.Normalize();
                    float stop = 3.2f * 0.6f * pine.lossyScale.x + 0.35f;
                    Vector3 eye = tp + dir * stop; eye.y = IslandShape.MeshHeight(eye.x, eye.z) + 1.55f;
                    Shot("pine_fp", 0f, eye, new Vector3(tp.x, eye.y - 0.1f, tp.z), 75f);
                    Debug.Log($"[FENER] pine_fp: {pine.name} ölçek {pine.lossyScale.x:F2}, durma mesafesi {stop:F2} m");
                }
                // eldeki fener (görünüm modeli: eski ve yeni ofset)
                var lan = Inst("Visual/Item_Lantern", Vector3.zero, 0);
                Vector3 eyeP = cb + new Vector3(0f, 1.6f, -9f), lookP = cb + new Vector3(0f, 1.4f, 0f);
                foreach (var (nm, off) in new[] { ("lantern_old", new Vector3(0.28f, -0.32f, 0.5f)), ("lantern_new", new Vector3(0.38f, -0.45f, 0.6f)) })
                {
                    cam.transform.position = eyeP; cam.transform.LookAt(lookP);
                    lan.transform.SetPositionAndRotation(cam.transform.TransformPoint(off), cam.transform.rotation);
                    Shot(nm, 0f, eyeP, lookP, 75f);
                }
                Debug.Log("[FENER] ArtPreview polish shots rendered");
            }
            catch (Exception e) { Debug.LogError("[FENER] RenderPolish failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>[LEFTOVERS] Fener + ambar pencereleri (koyu cam) gündüz/alacakaranlık/gece: tools/screens/art_win_*.png</summary>
        public static void RenderWindows()
        {
            int code = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.SetQualityLevel(1, true);
                Directory.CreateDirectory(OutDir);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var rig = Inst("Lighting_Rig", Vector3.zero, 0);
                var dnl = rig.GetComponent<DayNightLighting>();
                RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
                var root = new GameObject("Island").transform;
                IslandLayout.Populate(root, 1, true);
                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var phases = new (string, float)[] { ("day", 0f), ("dusk", 0.5f), ("night", 1f) };
                void Shots(string name, Vector3 pos, Vector3 look, float fov)
                {
                    foreach (var (pn, ph) in phases)
                    {
                        dnl.SetPhase(ph);
                        cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                        RenderTo(cam, Path.Combine(OutDir, "art_win_" + name + "_" + pn + ".png"));
                    }
                }
                Vector3 lb = IslandAnchors.LighthouseBase;
                // pencere 1: DoorAngle+135 = 45°, y=5.6 (yakın); kule geneli
                Vector3 dir1 = new Vector3(Mathf.Cos(45f * Mathf.Deg2Rad), 0f, Mathf.Sin(45f * Mathf.Deg2Rad));
                Shots("lh_close", lb + dir1 * 8.5f + Vector3.up * 5.4f, lb + dir1 * 3.5f + Vector3.up * 5.6f, 45f);
                Shots("lh_tower", lb + new Vector3(18f, 8f, -22f), lb + Vector3.up * 12f, 55f);
                Vector3 bc = IslandAnchors.BarnCenter;
                Shots("barn_south", bc + new Vector3(-1f, 2.2f, -11f), bc + new Vector3(0f, 2.2f, 0f), 55f);
                Shots("barn_north", bc + new Vector3(-1f, 2.2f, 11f), bc + new Vector3(0f, 2.2f, 0f), 55f);
                Debug.Log("[FENER] ArtPreview window shots rendered");
            }
            catch (Exception e) { Debug.LogError("[FENER] RenderWindows failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>[POLISH] Kule dibindeki boru + vana yakın çekimleri (gündüz/gece, sızıntı efektiyle): tools/screens/art_pipe_*.png.
        /// Batch: -executeMethod Fener.EditorTools.Art.ArtPreview.RenderPipe -Graphics (önce ArtBuild.BuildAll).</summary>
        public static void RenderPipe()
        {
            int code = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.SetQualityLevel(1, true);
                Directory.CreateDirectory(OutDir);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var rig = Inst("Lighting_Rig", Vector3.zero, 0);
                var dnl = rig.GetComponent<DayNightLighting>();
                RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
                var root = new GameObject("Island").transform;
                IslandLayout.Populate(root, 1, true);
                Vector3 p = IslandAnchors.PipeLeakPos;
                var rot = Quaternion.Euler(0, IslandAnchors.PipeLeakYaw, 0);
                var fx = Inst("FX/FX_PipeLeak", p + rot * new Vector3(0.21f, 1.0f, 0.02f), IslandAnchors.PipeLeakYaw);
                foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(3f, true, true);
                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 800f;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                void Shot(string name, float night, Vector3 local, Vector3 lookLocal, float fov)
                {
                    dnl.SetPhase(night);
                    cam.transform.position = p + rot * local;
                    cam.transform.LookAt(p + rot * lookLocal);
                    cam.fieldOfView = fov;
                    RenderTo(cam, Path.Combine(OutDir, name + ".png"));
                }
                Shot("art_pipe_front", 0f, new Vector3(0.4f, 1.35f, -2.1f), new Vector3(0f, 1.0f, 0.1f), 50f);
                Shot("art_pipe_side", 0f, new Vector3(-1.9f, 1.5f, -1.3f), new Vector3(0.1f, 1.0f, 0.1f), 50f);
                Shot("art_pipe_wide", 0f, new Vector3(1.5f, 1.8f, -4.5f), new Vector3(0f, 1.1f, 0.2f), 55f);
                Shot("art_pipe_night", 1f, new Vector3(0.3f, 1.4f, -2.0f), new Vector3(0f, 1.0f, 0.1f), 52f);
                // [B05-2] sis düdüğü (iskele ucu, yaw 180): yakın ön/ağız/yan
                p = IslandAnchors.FogHornPos; rot = Quaternion.Euler(0, 180f, 0);
                Shot("art_foghorn_front", 0.15f, new Vector3(0.6f, 1.6f, -2.4f), new Vector3(0f, 1.2f, 0f), 50f);
                Shot("art_foghorn_mouth", 0.15f, new Vector3(0.1f, 2.0f, 2.2f), new Vector3(0f, 1.6f, 0.4f), 50f);
                Shot("art_foghorn_side", 0.15f, new Vector3(-2.4f, 1.8f, 0.3f), new Vector3(0f, 1.3f, 0.2f), 50f);
                Debug.Log("[FENER] ArtPreview pipe shots rendered");
            }
            catch (Exception e) { Debug.LogError("[FENER] RenderPipe failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void RenderTo(Camera cam, string path)
        {
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            bool done = false;
            try
            {
                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) { RenderPipeline.SubmitRenderRequest(cam, req); done = true; }
            }
            catch (Exception e) { Debug.LogWarning("[FENER] render request failed, fallback: " + e.Message); }
            if (!done) cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
