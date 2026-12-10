// [A-liste] Dünya QA: (1) bina/dekor yakın çekimleri (baca, alınlıklar, kapılar), (2) her oturma yerinde oturan karakterle
// render (koltuk başına SeatPoint ayarlarıyla, PlayerController/PlayerEmotes'taki pozun aynısı), (3) zemin teması / iç içe geçme raporu.
// Batch: -executeMethod Fener.EditorTools.Art.WorldQA.Run -Graphics  → tools/screens/qa_*.png + tools/screens/qa_world_report.txt
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Fener.Gameplay;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools.Art
{
    public static class WorldQA
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));
        const int W = 1280, H = 720;

        static GameObject Inst(string assetPath, Vector3 pos, Quaternion rot, Transform parent = null)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (p == null) { Debug.LogWarning("[FENER] QA prefab yok " + assetPath); return new GameObject(Path.GetFileNameWithoutExtension(assetPath)); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(p, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go;
        }

        /// <summary>Oturan oyuncu görseli: PlayerController.UpdateSeatPose + PlayerEmotes oturuş pozunun aynısı.</summary>
        static void SeatedPlayer(SeatPoint s, int color, Transform parent)
        {
            var root = new GameObject("Seated_" + s.name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(s.FeetPosition, Quaternion.Euler(0f, s.Yaw, 0f));
            var vis = Inst(ArtIO.EnvPrefabRoot + "/Visual/Player_Visual.prefab", Vector3.zero, Quaternion.identity, root);
            vis.transform.localPosition = s.VisualRootOffset;
            vis.transform.localRotation = Quaternion.Euler(SeatPoint.RootTiltDeg, 0f, 0f);
            var body = vis.transform.Find("Body");
            if (body != null)
            {
                body.localPosition += new Vector3(0f, 0f, -0.06f);
                body.localRotation *= Quaternion.Euler(-6f, 0f, 0f);
                var mr = body.GetComponent<MeshRenderer>();
                if (mr != null) { var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", PlayerModelInfo.OverallColors[color % PlayerModelInfo.OverallColors.Length]); mr.SetPropertyBlock(mpb, PlayerModelInfo.BodyOverallsSubmesh); }
            }
            var hl = vis.transform.Find("HandL"); if (hl) hl.localPosition += new Vector3(0.04f, -0.08f, 0.32f);
            var hr = vis.transform.Find("HandR"); if (hr) hr.localPosition += new Vector3(-0.04f, -0.08f, 0.32f);
            var fl = vis.transform.Find("FootL"); if (fl) fl.localPosition += s.FootOffset + new Vector3(-0.03f, 0f, 0f);
            var fr = vis.transform.Find("FootR"); if (fr) fr.localPosition += s.FootOffset + new Vector3(0.03f, 0f, 0f);
        }

        public static void Run()
        {
            int code = 0;
            try { DoRun(false); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Yalnız kulübe iç/dış yakın çekimleri (kapı pervazı köşesi, soba borusu, her pencere içten+dıştan). Hızlı.</summary>
        public static void RunCabin()
        {
            int code = 0;
            try { DoRun(true); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        /// <summary>Kulübe iç mekân: oyuncunun kapıdan baktığı köşe (pervaz direği + veranda), soba/baca bağlantısı, pencereler.</summary>
        static void CabinInteriorShots(Action<string, Vector3, Vector3, float> shot)
        {
            Vector3 cb = IslandAnchors.CabinBase;
            float F = CabinSpec.FloorHeight, hx = CabinSpec.Width * 0.5f, hz = CabinSpec.Depth * 0.5f;
            Vector3 P(float x, float y, float z) => cb + new Vector3(x, F + y, z);
            float jx = CabinSpec.DoorX + CabinSpec.DoorWidth * 0.5f + 0.06f; // sağ kapı pervazı
            // yayıncı ekran görüntüsünün kamerası: kapı eşiğinde, doğuya (soba) bakış, sağda veranda
            shot("cabin_int_corner", P(-0.35f, 1.6f, -hz + 0.45f), P(3.2f, 1.25f, -hz - 0.9f), 62f);
            shot("cabin_int_jamb_close", P(-0.05f, 1.35f, -hz + 0.25f), P(jx, 1.2f, -hz + 0.1f), 40f);
            shot("cabin_int_jamb_low", P(-0.1f, 0.6f, -hz + 0.3f), P(jx, 0.4f, -hz + 0.1f), 40f);
            shot("cabin_porch_jamb", P(-0.4f, 1.6f, -hz - 1.3f), P(jx, 1.3f, -hz), 45f);
            shot("cabin_porch_lantern", P(0.2f, 1.7f, -hz - 1.6f), P(1.05f, 2.2f, -hz - 0.3f), 45f);
            shot("cabin_int_front_wall", P(0.5f, 1.6f, 1.5f), P(0.5f, 1.3f, -hz), 70f);
            // soba borusu -> doğu duvarı -> taş ocak
            shot("cabin_int_stove", P(0.6f, 1.7f, -0.6f), P(hx - 0.4f, 1.6f, 1.3f), 55f);
            shot("cabin_int_stove_side", P(hx - 1.6f, 1.6f, -1.0f), P(hx - 0.3f, 1.5f, 1.3f), 55f);
            shot("cabin_ext_stove_thimble", P(hx + 2.6f, 2.2f, -0.6f), P(hx + 0.3f, 1.6f, 1.3f), 45f);
            // pencereler: içten + dıştan
            var wins = new (string n, Vector3 c, Vector3 outN)[]
            {
                ("front_w", P(-2.7f, 1.5f, -hz), Vector3.back), ("front_e", P(2.7f, 1.5f, -hz), Vector3.back),
                ("back", P(0f, 1.725f, hz), Vector3.forward), ("west", P(-hx, 1.5f, 1.2f), Vector3.left), ("east", P(hx, 1.5f, -1.2f), Vector3.right),
            };
            foreach (var w in wins)
            {
                Vector3 side = Vector3.Cross(Vector3.up, w.outN);
                shot("cabin_win_" + w.n + "_in", w.c - w.outN * 1.7f + side * 0.6f + Vector3.up * 0.1f, w.c, 50f);
                shot("cabin_win_" + w.n + "_out", w.c + w.outN * 2.0f - side * 0.7f + Vector3.up * 0.2f, w.c, 50f);
            }
        }

        /// <summary>[Kapılar] menteşeli kanatlar: kulübe (veranda + iç), fener, ambar — önce kapalı, sonra gece açılış yönünde açık.</summary>
        static void DoorShots(Transform root, Action<string, Vector3, Vector3, float> shot)
        {
            Vector3 cb = IslandAnchors.CabinBase + Vector3.up * CabinSpec.FloorHeight;
            float hz = CabinSpec.Depth * 0.5f;
            Vector3 lhd = IslandAnchors.LighthouseDoor, bd = IslandAnchors.BarnDoor + Vector3.up * BarnSpec.FloorHeight;
            void All(string suffix)
            {
                shot("door_cabin_porch_" + suffix, cb + new Vector3(1.6f, 1.6f, -hz - 2.6f), cb + new Vector3(-0.1f, 1.1f, -hz), 55f);
                shot("door_cabin_in_" + suffix, cb + new Vector3(1.4f, 1.6f, -hz + 2.6f), cb + new Vector3(-0.1f, 1.1f, -hz), 55f);
                shot("door_lh_" + suffix, lhd + new Vector3(2.8f, 1.7f, -4.5f), lhd + new Vector3(0f, 1.3f, 0.6f), 50f);
                shot("door_barn_" + suffix, bd + new Vector3(-6.5f, 2.2f, -3.5f), bd + new Vector3(1f, 1.5f, 0f), 55f);
            }
            All("closed");
            var doors = root.Find("Props/Doors");
            if (doors == null) { Debug.LogWarning("[FENER] WorldQA: Props/Doors yok"); return; }
            foreach (var d in DoorsGen.Defs)
            {
                var t = doors.Find(d.name);
                if (t != null) t.rotation = Quaternion.Euler(0f, d.yaw + d.autoOpenSign * d.openAngle, 0f);
            }
            Physics.SyncTransforms();
            All("open");
            foreach (var d in DoorsGen.Defs) { var t = doors.Find(d.name); if (t != null) t.rotation = Quaternion.Euler(0f, d.yaw, 0f); }
        }

        static void DoRun(bool cabinOnly)
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);

            // el arabası (iki koltuk) — kulübe önü düzlüğe
            Vector3 cartPos = new Vector3(4.5f, 0f, -83.5f); cartPos.y = IslandShape.MeshHeight(cartPos.x, cartPos.z) + 0.02f;
            var cart = Inst("Assets/Game/Prefabs/Items/HandCart.prefab", cartPos, Quaternion.Euler(0f, 200f, 0f), root);
            foreach (var sp in cart.GetComponentsInChildren<SeatPoint>(true)) sp.gameObject.SetActive(true);

            var report = new StringBuilder();
            report.AppendLine("Fener WorldQA raporu " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            // rüzgârlı (çimen/yaprak) nesnelerde statik batch kapalı mı? (açıksa build'de öbekler kökünden kayar)
            int windAll = 0, windBatched = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.parent == null || !IslandLayout.UsesWind(r.gameObject)) continue;
                windAll++;
                if ((GameObjectUtility.GetStaticEditorFlags(r.gameObject) & StaticEditorFlags.BatchingStatic) != 0) windBatched++;
            }
            report.AppendLine($"Rüzgârlı renderer: {windAll}, statik batch'li: {windBatched} (0 olmalı)");
            Physics.SyncTransforms();
            if (!cabinOnly) { GroundReport(root, report); OverlapReport(root, report); }

            // oturanlar
            var actors = new GameObject("QA_Seated").transform;
            var seats = UnityEngine.Object.FindObjectsByType<SeatPoint>(FindObjectsSortMode.None).OrderBy(s => s.transform.position.x).ThenBy(s => s.transform.position.z).ToList();
            report.AppendLine("\n== Oturma yerleri ==");
            int ci = 0;
            foreach (var s in seats)
            {
                SeatedPlayer(s, ci++, actors);
                report.AppendLine($"{PathOf(s.transform)}  h={s.seatHeight:F2} back={s.hipBack:F2} fwd={s.footForward:F2} feet={s.footHeight:F2}");
            }

            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f)
            {
                dnl.SetPhase(phase);
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, System.IO.Path.Combine(OutDir, "qa_" + name + ".png"));
            }

            CabinInteriorShots((n, p, l, f) => Shot(n, p, l, f));
            DoorShots(root, (n, p, l, f) => Shot(n, p, l, f));
            if (cabinOnly) { Debug.Log("[FENER] WorldQA kulübe çekimleri bitti: " + OutDir); return; }

            // --- kulübe: baca + alınlıklar
            Vector3 cb = IslandAnchors.CabinBase;
            float hx = CabinSpec.Width * 0.5f;
            Vector3 chim = cb + new Vector3(hx + 0.8f, 5.2f, 1.3f);
            Shot("chimney_ne", cb + new Vector3(hx + 6.5f, 6.5f, 7.5f), chim, 45f);
            Shot("chimney_se", cb + new Vector3(hx + 6f, 4.0f, -6.5f), chim, 45f);
            Shot("chimney_top", cb + new Vector3(hx + 3.5f, 10.5f, -2.5f), chim, 45f);
            Shot("cabin_gable_east", cb + new Vector3(hx + 7f, 4.8f, -1.5f), cb + new Vector3(hx, 4.6f, 0f), 45f);
            Shot("cabin_gable_west", cb + new Vector3(-hx - 7f, 4.8f, 1.5f), cb + new Vector3(-hx, 4.6f, 0f), 45f);
            Shot("cabin_back", cb + new Vector3(2f, 4.5f, 12f), cb + new Vector3(0f, 3.5f, 0f), 55f);
            // --- fener, ambar, iskele
            Vector3 lb = IslandAnchors.LighthouseBase;
            Shot("lh_door", IslandAnchors.LighthouseDoor + new Vector3(2.5f, 2.2f, -6f), IslandAnchors.LighthouseDoor + new Vector3(0f, 2.2f, 0f), 50f);
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 20f) * Mathf.Deg2Rad;
                Shot("lh_base_" + i, lb + new Vector3(Mathf.Cos(a) * 13f, 4f, Mathf.Sin(a) * 13f), lb + Vector3.up * 2.5f, 55f);
            }
            Vector3 bc = IslandAnchors.BarnCenter;
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 30f) * Mathf.Deg2Rad;
                Shot("barn_" + i, bc + new Vector3(Mathf.Cos(a) * 13f, 4.5f, Mathf.Sin(a) * 13f), bc + Vector3.up * 3f, 55f);
            }
            Shot("barn_roof", bc + new Vector3(-3f, 13f, -9f), bc + Vector3.up * 6f, 50f);
            Shot("dock", IslandAnchors.DockStart + new Vector3(6f, 3f, 2f), IslandAnchors.DockEnd, 55f);
            Shot("well", IslandAnchors.Well + new Vector3(3f, 2.2f, -3f), IslandAnchors.Well + Vector3.up * 0.8f, 50f);

            // --- oturanlar: her koltuk sahibi (BenchSeat) için önden-yandan ve yandan
            int k = 0;
            foreach (var bs in UnityEngine.Object.FindObjectsByType<BenchSeat>(FindObjectsSortMode.None).OrderBy(b => b.transform.position.x).ThenBy(b => b.transform.position.z))
            {
                var sp = bs.GetComponentsInChildren<SeatPoint>(true);
                if (sp.Length == 0) continue;
                Vector3 c = Vector3.zero; foreach (var s in sp) c += s.FeetPosition; c /= sp.Length;
                Vector3 fwd = -sp[0].transform.forward; fwd.y = 0; fwd.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                string n = "seat_" + k++ + "_" + bs.transform.root.name.Replace(" ", "");
                n = "seat_" + (k - 1) + "_" + (bs.GetComponentInParent<HandCart>() != null ? "cart" : bs.name.Replace("(Clone)", "").Replace(" ", ""));
                Shot(n + "_front", c + fwd * 2.4f + right * 1.0f + Vector3.up * 1.3f, c + Vector3.up * 0.75f, 50f);
                Shot(n + "_side", c + right * 2.6f + fwd * 0.2f + Vector3.up * 0.9f, c + Vector3.up * 0.75f, 45f);
            }
            File.WriteAllText(System.IO.Path.Combine(OutDir, "qa_world_report.txt"), report.ToString());
            Debug.Log("[FENER] WorldQA bitti: " + OutDir + "\n" + report);
        }

        // ------------------------------------------------------------------ [easter egg] şiş sepeti + şişlerin 3 hâli
        /// <summary>Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunSkewer -Graphics → tools/screens/qa_skewer_basket.png, qa_skewer_states.png</summary>
        public static void RunSkewer()
        {
            int code = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.SetQualityLevel(1, true);
                Directory.CreateDirectory(OutDir);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
                var dnl = rig.GetComponent<DayNightLighting>();
                RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
                var root = new GameObject("Island").transform;
                IslandLayout.Populate(root, 1, true);
                var actors = new GameObject("QA_Seated").transform;
                int ci = 0;
                var cf = root.Find("Props/Campfire");
                if (cf != null) foreach (var s in cf.GetComponentsInChildren<SeatPoint>(true)) SeatedPlayer(s, ci++, actors);
                // 3 hâl yan yana: üstte balık, altta sucuk (çiğ / kızarmış / yanık), ateşin doğusunda, havada yatay
                Vector3 C = StationAnchors.Campfire;
                Vector3 row = C + new Vector3(4.5f, 0f, -3.5f); row.y = IslandShape.MeshHeight(row.x, row.z) + 1.1f;
                string[] st = { "Raw", "Cooked", "Burnt" };
                for (int k = 0; k < 2; k++)
                    for (int i = 0; i < 3; i++)
                    {
                        var go = Inst(ArtIO.EnvPrefabRoot + "/Visual/" + (k == 0 ? "Item_SkewerFish" : "Item_SkewerSucuk") + ".prefab", row + new Vector3((i - 1) * 0.3f, -k * 0.25f, 0f),
                            Quaternion.LookRotation(new Vector3(0.6f, 0.8f, 0f), new Vector3(-0.8f, 0.6f, 0f)), actors);
                        for (int j = 0; j < 3; j++) { var t = go.transform.Find(st[j]); if (t != null) t.gameObject.SetActive(j == i); }
                        go.transform.position -= go.transform.rotation * SkewerGenTip();
                    }
                Physics.SyncTransforms();
                foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);
                var camGo = new GameObject("QACam");
                var cam = camGo.AddComponent<Camera>();
                cam.allowHDR = true; cam.nearClipPlane = 0.02f; cam.farClipPlane = 900f;
                var data = camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                void Shot(string name, Vector3 pos, Vector3 look, float fov, float phase)
                {
                    dnl.SetPhase(phase);
                    cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                    RenderTo(cam, Path.Combine(OutDir, "qa_skewer_" + name + ".png"));
                }
                Vector3 B = StationAnchors.SkewerBasket;
                Vector3 outDir = (B - C); outDir.y = 0; outDir.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, outDir);
                Shot("basket", B + outDir * 2.6f + side * 1.6f + Vector3.up * 1.7f, Vector3.Lerp(B, C, 0.35f) + Vector3.up * 0.35f, 55f, 0f);
                Shot("states", row + new Vector3(-0.05f, -0.1f, 0.95f), row + new Vector3(-0.05f, -0.14f, 0f), 50f, 0f);
                Debug.Log($"[FENER] WorldQA skewer bitti. Sepet {B} yaw {StationAnchors.SkewerBasketYaw:F0}");
            }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA skewer failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
        static Vector3 SkewerGenTip() => SkewerGen.TipLocal;

        // ------------------------------------------------------------------ [M2 sanat] kamp ateşi, boru hattı (boş / kurulu), mancınık + ağ
        /// <summary>Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunM2 -Graphics → tools/screens/qa_m2_*.png + qa_m2_report.txt</summary>
        public static void RunM2()
        {
            int code = 0;
            try { DoM2(); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA M2 failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoM2()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);
            var actors = new GameObject("QA_Seated").transform;
            int ci = 0;
            var cf = root.Find("Props/Campfire");
            if (cf != null) foreach (var s in cf.GetComponentsInChildren<SeatPoint>(true)) SeatedPlayer(s, ci++, actors);
            // taşınır parçalar sırası (ambar ağılı içi, güney)
            Vector3 row = IslandAnchors.BarnBase + new Vector3(-5.5f, 0f, -6.5f);
            string V = ArtIO.EnvPrefabRoot + "/Visual/";
            var items = new[] { "Item_Branch", "Item_Firewood", "Item_PipeShort", "Item_PipeLong", "Item_CatapultFrame", "Item_CatapultArm", "Item_CatchNet" };
            for (int i = 0; i < items.Length; i++)
            {
                var go = Inst(V + items[i] + ".prefab", Vector3.zero, Quaternion.identity, actors);
                var bnd = go.GetComponent<Renderer>().bounds;
                Vector3 p = row + (i < 4 ? new Vector3(i * 2.2f, 0f, 0f) : new Vector3(0.6f + (i - 4) * 3.2f, 0f, -1.9f)); p.y = IslandShape.MeshHeight(p.x, p.z) + bnd.extents.y + 0.01f;
                go.transform.position = p;
                if (items[i] == "Item_PipeShort" || items[i] == "Item_PipeLong") { go.transform.rotation = Quaternion.Euler(0, 20f, 0); }
            }
            Inst(ArtIO.EnvPrefabRoot + "/Props/KitCrate.prefab", IslandAnchors.Ground(row.x + 9.5f, row.z + 0.3f), Quaternion.Euler(0, 200f, 0), actors).transform.Find("Lid").localRotation = Quaternion.Euler(110f, 0, 0);
            Physics.SyncTransforms();
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f)
            {
                dnl.SetPhase(phase);
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, "qa_m2_" + name + ".png"));
            }
            var st = root.Find("Props/Stations");
            void SetInstalled(bool on)
            {
                if (st == null) return;
                foreach (Transform t in st)
                {
                    var e = t.Find("Empty"); var ins = t.Find("Installed");
                    if (e == null || ins == null) continue;
                    e.gameObject.SetActive(!on); ins.gameObject.SetActive(on);
                    var fuel = ins.Find("Fuel"); if (fuel != null) fuel.gameObject.SetActive(on);
                }
                Physics.SyncTransforms();
            }

            Vector3 C = StationAnchors.Campfire;
            Shot("campfire_dusk", C + new Vector3(4.2f, 2.1f, -3.4f), C + Vector3.up * 0.5f, 50f, 0f);
            Shot("campfire_night", C + new Vector3(-3.2f, 2.4f, -4.4f), C + Vector3.up * 0.5f, 55f, 1f);
            Vector3 s1 = StationAnchors.PipeStake(1);
            Vector3 L1 = Quaternion.Euler(0, StationAnchors.PipeStakeYaw(1) - 90f, 0) * Vector3.forward;
            Vector3 T1 = Quaternion.Euler(0, StationAnchors.PipeStakeYaw(1), 0) * Vector3.forward;
            Vector3 dp = StationAnchors.DepotPos;
            Vector3 cp = StationAnchors.CatapultPos, np = StationAnchors.CatchNetPos;
            Quaternion cq = Quaternion.Euler(0, StationAnchors.CatapultYaw, 0), nq = Quaternion.Euler(0, StationAnchors.CatchNetYaw, 0);
            void Route(string sfx)
            {
                Shot("pipe_ramp_" + sfx, new Vector3(44f, 24f, 26f), new Vector3(21f, 9f, 46f), 50f);
                Shot("pipe_barn_" + sfx, dp + new Vector3(7f, 4.5f, -5f), dp + new Vector3(-8f, 0f, 7f), 55f);
                Shot("pipe_stake2_" + sfx, s1 + L1 * 3.2f - T1 * 1.6f + Vector3.up * 1.7f, s1 + Vector3.up * 0.4f, 50f);
                Shot("pipe_intake_" + sfx, IslandAnchors.FuelIntakePos + new Vector3(8.5f, 4.0f, -7.5f), IslandAnchors.FuelIntakePos + new Vector3(1.5f, 1.2f, -2.5f), 55f);
                Shot("catapult_" + sfx, cp + cq * new Vector3(-4.8f, 2.6f, -3.6f), cp + Vector3.up * 1.2f, 55f);
                Shot("net_" + sfx, np + nq * new Vector3(-3.6f, 2.8f, -4.2f), np + Vector3.up * 1.0f, 55f);
            }
            SetInstalled(false); Route("empty");
            SetInstalled(true); Route("installed");
            Shot("items", row + new Vector3(5f, 3.2f, -6.2f), row + new Vector3(5f, 0.2f, -0.8f), 60f);
            Shot("overview", new Vector3(70f, 45f, -10f), new Vector3(25f, 8f, 40f), 55f);

            var rep = new StringBuilder();
            rep.AppendLine("M2 istasyon noktaları " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            rep.AppendLine($"Campfire {C}  seats:"); for (int i = 0; i < StationAnchors.CampfireSeats.Length; i++) rep.AppendLine($"  {StationAnchors.CampfireSeats[i].prefab} {StationAnchors.CampfireSeatPos(i)} yaw {StationAnchors.CampfireSeatYaw(i):F0}");
            rep.AppendLine($"Depot {dp} yaw {StationAnchors.DepotYaw:F1}");
            for (int k = 0; k < StationAnchors.PipeSegments; k++) rep.AppendLine($"PipeInstall_{k + 1} {StationAnchors.PipeStake(k)} hatYaw {StationAnchors.PipeStakeYaw(k):F0} {(StationAnchors.PipeLongPiece[k] ? "UZUN" : "kısa")}");
            var gs = StationAnchors.PipeGroundSamples; float minG = 9f, maxG = -9f;
            foreach (var g in gs) { float d = g.y - IslandShape.MeshHeight(g.x, g.z); minG = Mathf.Min(minG, d); maxG = Mathf.Max(maxG, d); }
            rep.AppendLine($"boru-zemin arası: {minG:F2}..{maxG:F2} m ({gs.Length} örnek, parça başı {StationAnchors.PipeSamplesPerSegment})");
            rep.AppendLine($"Catapult {cp} yaw {StationAnchors.CatapultYaw:F1}; CatchNet {np}; KitCrate {StationAnchors.KitCrateSpots[0]}");
            rep.Append("Firewood:"); foreach (var f in StationAnchors.FirewoodSpots) rep.Append($" ({f.x:F1},{f.y:F1},{f.z:F1})"); rep.AppendLine();
            File.WriteAllText(Path.Combine(OutDir, "qa_m2_report.txt"), rep.ToString());
            Debug.Log("[FENER] WorldQA M2 bitti\n" + rep);
        }

        /// <summary>Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunM3 -Graphics → tools/screens/qa_m3_*.png + qa_m3_report.txt</summary>
        public static void RunM3()
        {
            int code = 0;
            try { DoM3(); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA M3 failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoM3()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);
            var st = root.Find("Props/StationsM3");
            void SetInstalled(bool on)
            {
                foreach (Transform t in st)
                {
                    var e = t.Find("Empty"); var ins = t.Find("Installed");
                    if (e == null || ins == null) continue;
                    e.gameObject.SetActive(!on); ins.gameObject.SetActive(on);
                }
            }
            // vinç halatı orta boy, sepet yarı yolda
            var crane = st.Find("CraneInstall/Installed");
            float L = StationAnchors.CraneRopeMax * 0.55f;
            crane.Find("Rope").localScale = new Vector3(1f, L, 1f);
            crane.Find("Hook").localPosition = StationAnchors.CraneRopeTopLocal + Vector3.down * L;
            // zipline makarası kablonun %35'inde
            var zip = st.Find("ZiplineInstall/Installed");
            var tro = zip.Find("Trolley");
            Vector3 zl = Quaternion.Inverse(Quaternion.Euler(0, StationAnchors.ZipYaw, 0)) * (StationAnchors.ZipCablePoint(0.35f) - StationAnchors.ZipTopPos);
            tro.localPosition = zl;
            // bodrum: kapak açık + lamba yanık
            var cabin = root.Find("Buildings/Cabin");
            cabin.Find("CellarHatch").localRotation = Quaternion.Euler(105f, 0, 0);
            var lamp = cabin.Find("CellarLamp"); lamp.Find("LampGlow").gameObject.SetActive(true); lamp.Find("LampLight").GetComponent<Light>().enabled = true;
            // parça sırası (kulübe önü kumluk, batı)
            string V = ArtIO.EnvPrefabRoot + "/Visual/";
            var actors = new GameObject("QA_Items").transform;
            var items = new[] { "Item_Pickaxe", "Item_Axe", "Item_HornClockwork", "Item_HornBellows", "Item_GullHut", "Item_GullHorn", "Item_OilerTank", "Item_OilerPipe", "Item_CraneWinch", "Item_ZipCable", "Item_SlingBand", "Item_CraneMast", "Item_CraneBoom", "Item_ZipPosts" };
            Vector3 row = IslandAnchors.Ground(-14f, -63f);
            for (int i = 0; i < items.Length; i++)
            {
                var go = Inst(V + items[i] + ".prefab", Vector3.zero, Quaternion.identity, actors);
                var r = go.GetComponent<Renderer>(); if (r == null) continue;
                Vector3 p = row + (i < 11 ? new Vector3((i % 6) * 1.0f, 0f, (i / 6) * -1.1f) : new Vector3(0.8f + (i - 11) * 0f, 0f, -2.4f - (i - 11) * 0.9f));
                p.y = IslandShape.MeshHeight(p.x, p.z) + r.bounds.extents.y + 0.02f;
                go.transform.position = p;
            }
            SetInstalled(true);
            Physics.SyncTransforms();
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f)
            {
                dnl.SetPhase(phase);
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, "qa_m3_" + name + ".png"));
            }
            Vector3 cp = StationAnchors.CranePos, cb = StationAnchors.CraneBottomPos, zt = StationAnchors.ZipTopPos, zb = StationAnchors.ZipBottomPos;
            Shot("overview", new Vector3(0f, 42f, 150f), new Vector3(0f, 6f, 70f), 62f);
            Shot("crane", cb + new Vector3(-13f, 6f, -11f), (cp + cb) * 0.5f + Vector3.up * 3f, 55f);
            Shot("zip", new Vector3(52f, 15f, 82f), (zt + zb) * 0.5f + Vector3.up * 2f, 58f);
            Vector3 fh = StationAnchors.FogHornCrankPos, gh = StationAnchors.GullHornPos;
            Shot("horns", (fh + gh) * 0.5f + new Vector3(4.5f, 2.6f, -5.5f), (fh + gh) * 0.5f + Vector3.up * 0.9f, 55f);
            Vector3 cab = IslandAnchors.CabinBase;
            Shot("cellar_hatch", cab + new Vector3(0.6f, 2.4f, -0.6f), cab + new Vector3(2.1f, -1.2f, 1.6f), 60f, 1f);
            Shot("cellar_room", cab + new Vector3(3.5f, -1.0f, -0.95f), cab + new Vector3(0.6f, -1.7f, 2.2f), 70f, 1f);
            Vector3 r1 = StationAnchors.RockfallPos(1);
            Shot("boulders", r1 + new Vector3(-12f, 4.5f, -6f), r1 + new Vector3(0f, 1.2f, 0f), 55f);
            Vector3 gc = IslandAnchors.GearCrankPos, lt = IslandAnchors.LighthouseTop;
            Vector3 din = lt - gc; din.y = 0f; din.Normalize(); Vector3 tan = Vector3.Cross(Vector3.up, din);
            Shot("oiler", gc + tan * 1.25f + din * 0.35f + Vector3.up * 1.75f, gc + Vector3.up * 1.05f, 60f);
            Shot("items", row + new Vector3(2.5f, 3.2f, 3.0f), row + new Vector3(2.5f, 0.2f, -1.6f), 60f);

            var rep = new StringBuilder();
            rep.AppendLine("M3 istasyon noktaları " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            rep.AppendLine($"FogHornCrank / AutoHornInstall {fh} yaw {StationAnchors.FogHornCrankYaw:F1}");
            rep.AppendLine($"GullHornInstall {gh} yaw {StationAnchors.GullHornYaw:F1}");
            rep.AppendLine($"OilerInstall {StationAnchors.OilerPos} yaw {StationAnchors.OilerYaw:F1}");
            rep.AppendLine($"CraneInstall {cp} yaw {StationAnchors.CraneYaw:F0}; RopeTop {StationAnchors.CraneRopeTop}; Bottom {cb}; RopeMin {StationAnchors.CraneRopeMin:F2} RopeMax {StationAnchors.CraneRopeMax:F2}");
            rep.AppendLine($"ZiplineInstall {zt} yaw {StationAnchors.ZipYaw:F1}; Bottom {zb}; CableStart {StationAnchors.ZipCableStart} CableEnd {StationAnchors.ZipCableEnd}");
            float minClr = 99f; for (int i = 1; i < 40; i++) { Vector3 q = StationAnchors.ZipCablePoint(i / 40f); minClr = Mathf.Min(minClr, q.y - StationAnchors.ZipHandleDrop - 1.9f - IslandShape.MeshHeight(q.x, q.z)); }
            rep.AppendLine($"  zipline: binicinin ayağı ile zemin arası en az {minClr:F2} m (ayak = tutamak - 1.9 m)");
            rep.AppendLine($"Slingshot {StationAnchors.SlingshotPos} yaw {StationAnchors.SlingshotYaw:F1}; SlingLanding {StationAnchors.SlingLandingPos}");
            for (int i = 0; i < StationAnchors.RockfallDefs.Length; i++) rep.AppendLine($"Rockfall_{i + 1} {StationAnchors.RockfallPos(i)} yaw {StationAnchors.RockfallDefs[i].yaw:F0} r {StationAnchors.RockfallDefs[i].radius}{(i == StationAnchors.RockfallValuableIndex ? " (değerli eşya)" : "")}");
            rep.AppendLine($"Cellar hatch (dünya) {StationAnchors.CellarHatchWorld}; floor {StationAnchors.CellarFloorWorld}");
            File.WriteAllText(Path.Combine(OutDir, "qa_m3_report.txt"), rep.ToString());
            Debug.Log("[FENER] WorldQA M3 bitti\n" + rep);
        }

        /// <summary>Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunM4 -Graphics → tools/screens/qa_m4_*.png + qa_m4_report.txt</summary>
        public static void RunM4()
        {
            int code = 0;
            try { DoM4(); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA M4 failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoM4()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);
            var st = root.Find("Props/StationsM4");
            void SetInstalled(bool on, string prefix = "")
            {
                foreach (Transform t in st)
                {
                    if (prefix != "" && !t.name.StartsWith(prefix)) continue;
                    var e = t.Find("Empty"); var ins = t.Find("Installed");
                    if (e == null || ins == null) continue;
                    e.gameObject.SetActive(!on); ins.gameObject.SetActive(on);
                    var cab = t.Find("Cable"); if (cab != null) cab.gameObject.SetActive(on);
                }
            }
            void LampsOn(bool on)
            {
                foreach (Transform t in st)
                {
                    if (!t.name.StartsWith("LampPostInstall_")) continue;
                    var h = t.Find("Installed/LampHead"); if (h == null) continue;
                    h.Find("GlassOn").gameObject.SetActive(on); h.Find("GlassOff").gameObject.SetActive(!on);
                    h.Find("LightAnchor").GetComponent<Light>().enabled = on;
                }
                var g = st.Find("GeneratorInstall/Installed/Generator/StatusLamp");
                if (g != null) { g.Find("StatusGlow").gameObject.SetActive(on); g.Find("StatusLight").GetComponent<Light>().enabled = on; }
            }
            SetInstalled(true); LampsOn(true);
            // fırtına ağaçları: 2 ve 3 devrik (patikayı kapatır), 1 çentikli
            foreach (int i in new[] { 2, 3 }) { var t = st.Find("FellTree_" + i); t.Find("Standing").gameObject.SetActive(false); t.Find("Fallen").gameObject.SetActive(true); }
            st.Find("FellTree_1/Standing/Trunk/ChopNotch").gameObject.SetActive(true);
            // parça sırası (ambar ağılı içi, güney)
            string V = ArtIO.EnvPrefabRoot + "/Visual/";
            var actors = new GameObject("QA_Items").transform;
            var items = new[] { "Item_CableReel", "Item_LampHead", "Item_FlareTubes", "Item_FlareCrate", "Item_BufferStop", "Item_GreaseBucket", "FlareShell", "Item_Generator", "Item_FlareRack", "Item_RailSection", "Item_SledRunners", "Sled" };
            Vector3 row = IslandAnchors.BarnBase + new Vector3(-1.5f, 0f, -8.0f);
            for (int i = 0; i < items.Length; i++)
            {
                var go = Inst(V + items[i] + ".prefab", Vector3.zero, Quaternion.identity, actors);
                var r = go.GetComponent<Renderer>(); if (r == null) continue;
                Vector3 p = row + (i < 7 ? new Vector3(i * 1.0f, 0f, 0f) : new Vector3((i - 7) * 2.9f - 1.5f, 0f, -2.0f));
                p.y = IslandShape.MeshHeight(p.x, p.z) + r.bounds.extents.y + 0.02f;
                if (items[i] == "Sled") { p = row + new Vector3(3.5f, 0f, 2.6f); p.y = IslandShape.MeshHeight(p.x, p.z); go.transform.rotation = Quaternion.Euler(0, 90f, 0); }
                go.transform.position = p;
            }
            Physics.SyncTransforms();
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f)
            {
                dnl.SetPhase(phase);
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, "qa_m4_" + name + ".png"));
            }
            Vector3 gp = StationAnchors.GeneratorPos;
            Shot("overview", new Vector3(62f, 40f, -30f), new Vector3(20f, 4f, 15f), 60f);
            Shot("generator", gp + new Vector3(-3.2f, 2.2f, -4.2f), gp + new Vector3(0f, 1.1f, 0.2f), 55f);
            Shot("generator_night", new Vector3(44f, 9.5f, -11f), new Vector3(54f, 5.5f, -1.5f), 62f, 1f);
            Vector3 l5 = StationAnchors.LampPostPos(5), l6 = StationAnchors.LampPostPos(6);
            Shot("lamps_path_night", l5 + new Vector3(-4f, 3.0f, -7.5f), (l5 + l6) * 0.5f + Vector3.up * 1.5f, 62f, 1f);
            Shot("lamp_post_day", StationAnchors.LampPostPos(9) + new Vector3(2.6f, 2.0f, -2.6f), StationAnchors.LampPostPos(9) + Vector3.up * 2.4f, 55f);
            Vector3 fr = StationAnchors.FlareRampPos;
            Shot("flare", fr + Quaternion.Euler(0, StationAnchors.FlareRampYaw, 0) * new Vector3(3.2f, 2.2f, -3.4f), fr + Vector3.up * 0.8f, 55f);
            Shot("rail_ramp", new Vector3(36f, 13f, 30f), new Vector3(20f, 6f, 40f), 55f);
            Shot("rail_meadow", new Vector3(42f, 7f, 0f), new Vector3(24f, 3f, 14f), 55f);
            Vector3 rb = StationAnchors.RailBufferPos;
            Shot("rail_buffer", rb + Quaternion.Euler(0, StationAnchors.RailBufferYaw, 0) * new Vector3(2.6f, 1.8f, -3.8f), rb + Vector3.up * 0.4f, 55f);
            Vector3 sr = StationAnchors.SledRackPos;
            Shot("sled", sr + new Vector3(4.5f, 3.2f, -4.0f), sr + new Vector3(0f, 0.6f, 3.0f), 58f);
            Shot("slide", sr + new Vector3(-6f, 6f, -3f), (sr + StationAnchors.SlideEndPos) * 0.5f, 60f);
            Vector3 t2 = StationAnchors.FellTreePos(1), t3 = StationAnchors.FellTreePos(2);
            Shot("trees_fallen", t2 + new Vector3(-7f, 3.5f, -6f), t2 + new Vector3(1.5f, 0.6f, -3f), 55f);
            Shot("trees_standing", StationAnchors.FellTreePos(0) + new Vector3(4.5f, 2.2f, -4.5f), StationAnchors.FellTreePos(0) + Vector3.up * 2.5f, 60f);
            Vector3 cab = IslandAnchors.CabinBase;
            Shot("hearth_night", cab + new Vector3(0.6f, 2.1f, -1.6f), StationAnchors.HearthPos + new Vector3(0f, 0.7f, 0f), 62f, 1f);
            Shot("items", row + new Vector3(3f, 3.4f, -6.5f), row + new Vector3(3f, 0.2f, -0.8f), 60f);
            // boş hâller (yakın)
            SetInstalled(false); LampsOn(false);
            Shot("generator_empty", gp + new Vector3(-3.2f, 2.2f, -4.2f), gp + new Vector3(0f, 1.1f, 0.2f), 55f);
            Shot("lamp_post_empty", StationAnchors.LampPostPos(9) + new Vector3(2.6f, 2.0f, -2.6f), StationAnchors.LampPostPos(9) + Vector3.up * 2.0f, 55f);
            Shot("rail_meadow_empty", new Vector3(42f, 7f, 0f), new Vector3(24f, 3f, 14f), 55f);
            Shot("flare_empty", fr + Quaternion.Euler(0, StationAnchors.FlareRampYaw, 0) * new Vector3(3.2f, 2.2f, -3.4f), fr + Vector3.up * 0.5f, 55f);
            Shot("sled_empty", sr + new Vector3(4.5f, 3.2f, -4.0f), sr + new Vector3(0f, 0.6f, 3.0f), 58f);

            var rep = new StringBuilder();
            rep.AppendLine("M4 istasyon noktaları " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            rep.AppendLine($"GeneratorInstall {gp} yaw {StationAnchors.GeneratorYaw:F0}; CableOut {StationAnchors.GeneratorCableOut}");
            var decor = StationAnchors.DecorLampSpots;
            for (int i = 0; i < StationAnchors.LampPostCount; i++)
            {
                float dmin = 99f; foreach (var d in decor) dmin = Mathf.Min(dmin, new Vector2(d.x - StationAnchors.LampPostXZ[i].x, d.z - StationAnchors.LampPostXZ[i].y).magnitude);
                float clr = 99f; for (int s = 1; s < 20; s++) { Vector3 q = StationAnchors.LampCablePoint(i, s / 20f); clr = Mathf.Min(clr, q.y - IslandShape.MeshHeight(q.x, q.z)); }
                float span = Vector3.Distance(StationAnchors.LampCableFrom(i), StationAnchors.LampCableTop(i));
                rep.AppendLine($"LampPostInstall_{i + 1} {StationAnchors.LampPostPos(i)} parent {StationAnchors.LampPostParent[i]} armYaw {StationAnchors.LampArmYaw(i):F0} pipeDist {StationAnchors.PipeRouteDistance(StationAnchors.LampPostXZ[i].x, StationAnchors.LampPostXZ[i].y):F1} süsLambaya {dmin:F1} m; kablo {span:F1} m, zeminden en az {clr:F2} m");
            }
            rep.AppendLine($"Süs lambaları ({decor.Length}):" + string.Join(" ", Array.ConvertAll(decor, d => $"({d.x:F1},{d.z:F1})")));
            rep.AppendLine($"FlareRampInstall {fr} yaw {StationAnchors.FlareRampYaw:F0}");
            var rs = StationAnchors.RailSamples; float gmin = 9f, gmax = -9f, pipeMin = 99f, decMin = 99f;
            foreach (var s in rs)
            {
                float d = s.y - StationAnchors.RailTopHeight - IslandShape.MeshHeight(s.x, s.z); gmin = Mathf.Min(gmin, d); gmax = Mathf.Max(gmax, d);
                pipeMin = Mathf.Min(pipeMin, StationAnchors.PipeRouteDistance(s.x, s.z));
                foreach (var dd in decor) decMin = Mathf.Min(decMin, new Vector2(dd.x - s.x, dd.z - s.z).magnitude);
            }
            float lampMin = 99f; foreach (var s in rs) for (int i = 0; i < StationAnchors.LampPostCount; i++) lampMin = Mathf.Min(lampMin, new Vector2(StationAnchors.LampPostXZ[i].x - s.x, StationAnchors.LampPostXZ[i].y - s.z).magnitude);
            float maxSlope = 0f; for (int i = 1; i < rs.Length; i++) { Vector3 d = rs[i] - rs[i - 1]; maxSlope = Mathf.Max(maxSlope, Mathf.Abs(d.y) / Mathf.Max(0.01f, new Vector2(d.x, d.z).magnitude)); }
            rep.AppendLine($"Ray: {rs.Length} örnek, parça başı {StationAnchors.RailSamplesPerSegment}, uzunluk {StationAnchors.RailLength:F1} m; ray-altı − zemin {gmin:F2}..{gmax:F2} m; en dik eğim %{maxSlope * 100f:F0}; boruya en az {pipeMin:F2} m; süs lambasına {decMin:F2} m; yeni direğe {lampMin:F2} m");
            for (int k = 0; k < StationAnchors.RailSegments; k++) rep.AppendLine($"  RailInstall_{k + 1} {StationAnchors.RailStake(k)}");
            rep.AppendLine($"RailBufferInstall {rb} yaw {StationAnchors.RailBufferYaw:F1}");
            rep.AppendLine($"SledRackInstall {sr} yaw {StationAnchors.SledRackYaw:F1}; SlideEnd {StationAnchors.SlideEndPos}");
            rep.Append("  kayma yolu zemini:"); foreach (var w in StationAnchors.SlideRouteXZ) rep.Append($" {IslandShape.MeshHeight(w.x, w.y):F2}"); rep.AppendLine();
            for (int i = 0; i < StationAnchors.FellTreeDefs.Length; i++) { var d = StationAnchors.FellTreeDefs[i]; rep.AppendLine($"FellTree_{i + 1} {StationAnchors.FellTreePos(i)} fallYaw {d.fallYaw:F0} scale {d.scale} {(d.storm ? "FIRTINA (patikaya)" : "kesim")} patikaya {IslandShape.PathDistance(d.x, d.z):F1} m"); }
            rep.AppendLine($"Hearth {StationAnchors.HearthPos}; Firebox {StationAnchors.HearthFirebox}; WarmCenter {StationAnchors.HearthWarmCenter}");
            File.WriteAllText(Path.Combine(OutDir, "qa_m4_report.txt"), rep.ToString());
            Debug.Log("[FENER] WorldQA M4 bitti\n" + rep);
        }

        /// <summary>[M5 sanat] Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunM5 -Graphics → tools/screens/qa_m5_*.png + qa_m5_report.txt</summary>
        public static void RunM5()
        {
            int code = 0;
            try { DoM5(); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA M5 failed: " + e); code = 1; }
            finally { EclipseVisual.Reset(); var sky = AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat"); if (sky != null && sky.HasProperty("_Eclipse")) { sky.SetFloat("_Eclipse", 0f); AssetDatabase.SaveAssets(); } }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoM5()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);
            var m5 = root.Find("Props/M5");
            var hut = m5 != null ? m5.Find(StationAnchors.RadioHutName) : null;
            void Lights(bool on)
            {
                if (hut == null) return;
                hut.Find("RadioSet/DialGlow").gameObject.SetActive(on);
                hut.Find("RadioSet/RadioLight").GetComponent<Light>().enabled = on;
                hut.Find("Antenna/MastTop/MastLightGlow").gameObject.SetActive(on);
                hut.Find("Antenna/MastTop/MastLight").GetComponent<Light>().enabled = on;
                hut.Find("HutLamp").GetComponent<Light>().enabled = on;
            }
            if (hut != null) hut.Find("RadioSet/" + StationAnchors.RadioDialName).localRotation = Quaternion.Euler(0, 0, -40f);
            string V = ArtIO.EnvPrefabRoot + "/Visual/";
            var actors = new GameObject("QA_Items").transform;
            var items = StationAnchors.M5ValuableVisuals;
            Vector3 lp = StationAnchors.LootSpotPos(0, 1);
            for (int i = 0; i < items.Length; i++)
            {
                var go = Inst(V + items[i] + ".prefab", Vector3.zero, Quaternion.identity, actors);
                var r = go.GetComponent<Renderer>(); if (r == null) continue;
                Vector3 p = StationAnchors.RadioHutWorld(new Vector3(-1.6f + i * 0.9f, 0f, StationAnchors.RadioHutDepth * 0.5f + 2.6f));
                p.y = IslandShape.MeshHeight(p.x, p.z) + r.bounds.extents.y + 0.02f;
                go.transform.position = p; go.transform.rotation = Quaternion.Euler(0, StationAnchors.RadioHutYaw + 180f, 0);
            }
            // enkaz 0: LootSpot'lara örnek eşyalar
            for (int k = 0; k < StationAnchors.LootSpotsPerSite; k++)
            {
                var go = Inst(V + items[k % items.Length] + ".prefab", Vector3.zero, Quaternion.identity, actors);
                var r = go.GetComponent<Renderer>(); if (r == null) continue;
                go.transform.position = StationAnchors.LootSpotPos(0, k) + Vector3.up * (r.bounds.extents.y + 0.03f);
            }
            Physics.SyncTransforms();
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f, float eclipse = 0f)
            {
                dnl.SetPhase(phase);
                EclipseVisual.SetAmount(eclipse); dnl.Apply();
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, "qa_m5_" + name + ".png"));
            }
            Vector3 H(Vector3 l) => StationAnchors.RadioHutWorld(l);
            float fl = StationAnchors.RadioHutFloorLocal;
            Shot("hut_front", H(new Vector3(2.8f, fl + 1.6f, 6.5f)), H(new Vector3(-0.3f, fl + 1.4f, 0f)), 58f);
            Shot("hut_back_mast", H(new Vector3(-6.5f, 2.5f, -5.5f)), H(new Vector3(-1.5f, 3.5f, 0f)), 62f);
            Shot("hut_interior", H(new Vector3(0.9f, fl + 1.55f, 1.15f)), StationAnchors.RadioSetPos + Vector3.up * 0.15f, 62f);
            Shot("radio_close", H(new Vector3(-0.3f, fl + 1.25f, -0.35f)), StationAnchors.RadioSetPos + Vector3.up * 0.2f, 45f);
            Shot("trail", StationAnchors.RadioTrailStart + new Vector3(0f, 2.2f, 0f) + (StationAnchors.RadioTrailStart - StationAnchors.RadioHutPos).normalized * 3f, StationAnchors.RadioHutPos + Vector3.up * 1.2f, 60f);
            Shot("items", H(new Vector3(0f, 1.6f, StationAnchors.RadioHutDepth * 0.5f + 4.6f)), H(new Vector3(-0.2f, 0.2f, StationAnchors.RadioHutDepth * 0.5f + 2.6f)), 50f);
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++)
            {
                Vector3 w = StationAnchors.WreckSitePos(i);
                Shot("wreck_" + i, StationAnchors.WreckWorld(i, new Vector3(4.5f, 3.2f, 6.5f)), w + Vector3.up * 0.6f + (StationAnchors.WreckWorld(i, Vector3.forward) - w), 58f);
            }
            Lights(true);
            Vector3 skyFrom = StationAnchors.RadioHutWorld(new Vector3(3f, 2f, 7f));
            Vector3 moonDir = -(Quaternion.Euler(dnl.NightPreset.lightEuler) * Vector3.forward);
            Shot("night_normal", skyFrom, skyFrom + moonDir * 50f + Vector3.down * 8f, 70f, 1f, 0f);
            Shot("night_eclipse", skyFrom, skyFrom + moonDir * 50f + Vector3.down * 8f, 70f, 1f, 1f);
            Shot("hut_eclipse", H(new Vector3(2.8f, fl + 1.6f, 6.5f)), H(new Vector3(-0.3f, fl + 1.4f, 0f)), 58f, 1f, 1f);
            Shot("hut_night", H(new Vector3(2.8f, fl + 1.6f, 6.5f)), H(new Vector3(-0.3f, fl + 1.4f, 0f)), 58f, 1f, 0f);
            Shot("wreck_0_eclipse", StationAnchors.WreckWorld(0, new Vector3(4.5f, 3.2f, 6.5f)), StationAnchors.WreckSitePos(0) + Vector3.up * 0.6f, 58f, 1f, 1f);
            EclipseVisual.Reset();

            var rep = new StringBuilder();
            rep.AppendLine("M5 noktaları " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            Vector3 hp = StationAnchors.RadioHutPos;
            rep.AppendLine($"RadioHut {hp} yaw {StationAnchors.RadioHutYaw:F1} taban(yerel) {fl:F2}; patikaya {IslandShape.PathDistance(hp.x, hp.z):F1} m; RadioUse {StationAnchors.RadioUsePos} yaw {StationAnchors.RadioUseYaw:F0}; RadioSet {StationAnchors.RadioSetPos}; MastTop {StationAnchors.RadioMastTop}; TrailStart {StationAnchors.RadioTrailStart} patikaya {IslandShape.PathDistance(StationAnchors.RadioTrailStart.x, StationAnchors.RadioTrailStart.z):F1} m");
            float cmin = 9f, cmax = -9f; foreach (var c in new[] { new Vector2(-1.8f, -1.5f), new Vector2(1.8f, -1.5f), new Vector2(-1.8f, 1.5f), new Vector2(1.8f, 1.5f) }) { var w = StationAnchors.RadioHutWorld(new Vector3(c.x, 0, c.y)); float h = IslandShape.MeshHeight(w.x, w.z) - hp.y; cmin = Mathf.Min(cmin, h); cmax = Mathf.Max(cmax, h); }
            rep.AppendLine($"  köşe zemin farkı {cmin:F2}..{cmax:F2} m");
            for (int i = 0; i < StationAnchors.WreckSiteCount; i++)
            {
                Vector3 w = StationAnchors.WreckSitePos(i);
                rep.Append($"WreckSite_{i} açı {StationAnchors.WreckSiteAngles[i]} kök {w} yaw {StationAnchors.WreckSiteYaw(i):F0}; LootSpot:");
                for (int k = 0; k < StationAnchors.LootSpotsPerSite; k++) { var l = StationAnchors.LootSpotPos(i, k); rep.Append($" {k}:{l} (z={l.y:F2}, kıyıdan {Vector2.Distance(new Vector2(l.x, l.z), new Vector2(w.x, w.z)):F1} m)"); }
                rep.AppendLine();
            }
            if (hut == null) rep.AppendLine("HATA: Props/M5/RadioHut bulunamadı");
            File.WriteAllText(Path.Combine(OutDir, "qa_m5_report.txt"), rep.ToString());
            Debug.Log("[FENER] WorldQA M5 bitti\n" + rep);
        }

        /// <summary>[M6 sanat] Batch: -executeMethod Fener.EditorTools.Art.WorldQA.RunM6 -Graphics → tools/screens/qa_m6_*.png + qa_m6_report.txt</summary>
        public static void RunM6()
        {
            int code = 0;
            try { DoM6(); }
            catch (Exception e) { Debug.LogError("[FENER] WorldQA M6 failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoM6()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.SetQualityLevel(1, true);
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = Inst(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab", Vector3.zero, Quaternion.identity);
            var dnl = rig.GetComponent<DayNightLighting>();
            RenderSettings.skybox = ArtMaterials.Get("Mat_Sky") ?? AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/Mat_Sky.mat");
            var root = new GameObject("Island").transform;
            IslandLayout.Populate(root, 1, true);
            var m6 = root.Find(StationAnchors.M6GroupPath);
            var decor = m6 != null ? m6.Find(StationAnchors.FinalDecorName) : null;
            string V = ArtIO.EnvPrefabRoot + "/Visual/";
            // yakın gemi (Ship kökü gibi 1.3 ölçek), uzak gemi + karşılaştırma için posta gemisi
            Vector3 sp = new Vector3(-30f, 0f, -190f);
            var ship = Inst(V + StationAnchors.FlagshipVisualName + ".prefab", sp, Quaternion.Euler(0, 90f, 0));
            ship.transform.localScale = Vector3.one * 1.3f;
            Vector3 fp = new Vector3(-185f, 0f, -330f), mp = new Vector3(-70f, 0f, -345f);
            var far = Inst(V + StationAnchors.FlagshipVisualName + ".prefab", fp, Quaternion.Euler(0, 90f, 0)); far.transform.localScale = Vector3.one * 1.3f;
            var mail = Inst(V + "Ship_Visual.prefab", mp, Quaternion.Euler(0, 90f, 0)); mail.transform.localScale = Vector3.one * 1.3f;
            Physics.SyncTransforms();
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);

            var camGo = new GameObject("QACam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 1200f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            void Shot(string name, Vector3 pos, Vector3 look, float fov = 50f, float phase = 0f)
            {
                dnl.SetPhase(phase);
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                RenderTo(cam, Path.Combine(OutDir, "qa_m6_" + name + ".png"));
            }
            Vector3 SW(Vector3 l) => ship.transform.TransformPoint(l);   // gemi yereli → dünya
            Shot("ship_day", sp + new Vector3(-8f, 16f, -105f), sp + new Vector3(0f, 12f, 0f), 50f, 0f);
            Shot("ship_night", sp + new Vector3(-8f, 16f, -105f), sp + new Vector3(0f, 12f, 0f), 50f, 1f);
            Shot("ship_bow_day", SW(new Vector3(-26f, 10f, 62f)), SW(new Vector3(0f, 9f, 18f)), 55f, 0f);
            Shot("ship_bow_night", SW(new Vector3(-26f, 10f, 62f)), SW(new Vector3(0f, 9f, 18f)), 55f, 1f);
            Shot("ship_deck_day", SW(new Vector3(14f, 24f, 2f)), SW(new Vector3(0f, 12f, -4f)), 60f, 0f);
            ship.SetActive(false);   // uzak çekimlerde yakın gemi kadrajı kapatmasın
            Vector3 de = IslandAnchors.DockEnd + new Vector3(0f, 2.2f, 0f), mid = (fp + mp) * 0.5f + Vector3.up * 10f;
            Shot("far_compare_day", de, mid, 45f, 0f);
            Shot("far_compare_night", de, mid, 45f, 1f);
            Vector3 bal = IslandAnchors.LighthouseBalcony + Vector3.up * 1.6f;
            Shot("far_from_lighthouse_night", bal, fp + Vector3.up * 10f, 40f, 1f);
            ship.SetActive(true);
            if (decor != null) decor.gameObject.SetActive(true);
            Vector3 ds = IslandAnchors.DockStart, lb = IslandAnchors.LighthouseBase;
            Shot("decor_dock_day", ds + new Vector3(3.2f, 3.0f, 5f), ds + new Vector3(0f, 1.6f, -14f), 60f, 0f);
            Shot("decor_dock_night", ds + new Vector3(3.2f, 3.0f, 5f), ds + new Vector3(0f, 1.6f, -14f), 60f, 1f);
            Shot("decor_dock_end_day", ds + new Vector3(-1.5f, 1.7f, -12f), ds + new Vector3(0f, 2.0f, -23f), 60f, 0f);
            Shot("decor_lighthouse_day", lb + new Vector3(20f, 8f, -30f), lb + new Vector3(0f, 12f, 0f), 55f, 0f);
            Shot("decor_lighthouse_night", lb + new Vector3(20f, 8f, -30f), lb + new Vector3(0f, 12f, 0f), 55f, 1f);
            Shot("decor_door", IslandAnchors.LighthouseDoor + new Vector3(1.2f, 1.7f, -6.5f), IslandAnchors.LighthouseDoor + new Vector3(0f, 2.6f, 0f), 55f, 0f);
            Shot("decor_balcony", IslandAnchors.LighthouseBalcony + new Vector3(-2.5f, 1.6f, -0.6f), lb + new Vector3(4.6f, LighthouseSpec.DeckTop + 0.6f, -1.5f), 60f, 0f);

            var rep = new StringBuilder();
            rep.AppendLine("M6 sanat " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            var hull = ship.transform.Find(StationAnchors.FlagshipHullName);
            var mf = hull != null ? hull.GetComponent<MeshFilter>() : null;
            if (mf != null) rep.AppendLine($"Ship_Flagship mesh sınırları (yerel, ölçeksiz) {mf.sharedMesh.bounds}; üçgen {mf.sharedMesh.triangles.Length / 3}");
            var mailMf = mail.GetComponentInChildren<MeshFilter>();
            if (mailMf != null) rep.AppendLine($"Ship_Visual (posta) sınırları {mailMf.sharedMesh.bounds}");
            if (ship.transform.GetChild(0).name != StationAnchors.FlagshipHullName) rep.AppendLine("HATA: ilk çocuk Hull değil");
            foreach (Transform c in ship.transform) rep.AppendLine($"  çocuk {c.name} {c.localPosition}");
            if (decor == null) rep.AppendLine("HATA: " + StationAnchors.FinalDecorPath + " bulunamadı");
            else foreach (Transform c in decor) { var r = c.GetComponent<MeshFilter>(); rep.AppendLine($"  {c.name} {c.position} üçgen {(r != null ? r.sharedMesh.triangles.Length / 3 : 0)}"); }
            File.WriteAllText(Path.Combine(OutDir, "qa_m6_report.txt"), rep.ToString());
            Debug.Log("[FENER] WorldQA M6 bitti\n" + rep);
        }

        static string PathOf(Transform t) { var s = t.name; while (t.parent != null && t.parent.name != "Island") { t = t.parent; s = t.name + "/" + s; } return s; }

        static Bounds? RBounds(GameObject go)
        {
            Bounds? b = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                if (b == null) b = r.bounds; else { var x = b.Value; x.Encapsulate(r.bounds); b = x; }
            }
            return b;
        }

        static IEnumerable<GameObject> PlacedProps(Transform root)
        {
            var props = root.Find("Props");
            if (props == null) yield break;
            foreach (Transform grp in props)
                foreach (Transform t in grp)
                {
                    if (t.name.StartsWith("Fence") && t.childCount > 0 && t.GetComponent<Renderer>() == null) { foreach (Transform f in t) yield return f.gameObject; continue; }
                    yield return t.gameObject;
                }
            var bushes = root.Find("Nature");
            if (bushes != null)
                foreach (Transform grp in bushes)
                    if (grp.name == "Misc")
                        foreach (Transform t in grp) yield return t.gameObject;
        }

        /// <summary>Zemin teması: nesnenin kendi collider'ları kapalıyken altına ışın atar; taban ile zemin arası boşluk.</summary>
        static void GroundReport(Transform root, StringBuilder rep)
        {
            rep.AppendLine("\n== Zemin teması (boşluk > 6 cm = havada; tüm köşeler havada ise UÇUYOR) ==");
            int bad = 0, n = 0;
            foreach (var go in PlacedProps(root))
            {
                if (go.name.StartsWith("Buoy") || go.name.StartsWith("Rowboat") || go.name.StartsWith("Shipwreck") || go.name.StartsWith("Lamp")) continue;
                var bb = RBounds(go); if (bb == null) continue;
                var b = bb.Value; n++;
                var own = go.GetComponentsInChildren<Collider>();
                var was = own.Select(c => c.enabled).ToArray();
                foreach (var c in own) c.enabled = false;
                Physics.SyncTransforms();
                Vector3 e = b.extents * 0.6f; e.y = 0;
                var pts = new[] { b.center, b.center + new Vector3(e.x, 0, e.z), b.center + new Vector3(-e.x, 0, e.z), b.center + new Vector3(e.x, 0, -e.z), b.center + new Vector3(-e.x, 0, -e.z) };
                float minGap = float.MaxValue, maxGap = float.MinValue;
                foreach (var p in pts)
                {
                    var o = new Vector3(p.x, b.min.y + 0.6f, p.z);
                    float gap = Physics.Raycast(o, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) ? b.min.y - hit.point.y : -9f; // isabet yok = ışın başlangıcı zeminin altında (köşe gömülü)
                    minGap = Mathf.Min(minGap, gap); maxGap = Mathf.Max(maxGap, gap);
                }
                for (int i = 0; i < own.Length; i++) own[i].enabled = was[i];
                if (minGap > 0.06f) { rep.AppendLine($"UÇUYOR  {PathOf(go.transform)}  en az boşluk {minGap:F2} m"); bad++; }
                else if (maxGap > 0.25f && b.size.y > 0.2f) { rep.AppendLine($"kenar havada  {PathOf(go.transform)}  boşluk {maxGap:F2} m (eğim?)"); bad++; }
                else if (maxGap < -0.6f && maxGap > -8f) { rep.AppendLine($"gömülü  {PathOf(go.transform)}  {(-maxGap):F2} m"); bad++; }
            }
            rep.AppendLine($"({n} nesne, {bad} uyarı)");
        }

        /// <summary>Dekor-dekor iç içe geçme (AABB kesişim hacmi küçük nesnenin %25'inden fazla).</summary>
        static void OverlapReport(Transform root, StringBuilder rep)
        {
            rep.AppendLine("\n== İç içe geçme (AABB kesişimi > %25) ==");
            var list = new List<(GameObject go, Bounds b)>();
            foreach (var go in PlacedProps(root)) { var b = RBounds(go); if (b != null && !go.name.StartsWith("Fence")) list.Add((go, b.Value)); }
            int bad = 0;
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i].b; var c = list[j].b;
                    if (!a.Intersects(c)) continue;
                    Vector3 mn = Vector3.Max(a.min, c.min), mx = Vector3.Min(a.max, c.max), s = mx - mn;
                    if (s.x <= 0 || s.y <= 0 || s.z <= 0) continue;
                    float v = s.x * s.y * s.z, small = Mathf.Min(a.size.x * a.size.y * a.size.z, c.size.x * c.size.y * c.size.z);
                    if (small <= 1e-4f || v / small < 0.25f) continue;
                    rep.AppendLine($"{PathOf(list[i].go.transform)}  <->  {PathOf(list[j].go.transform)}  %{v / small * 100f:F0}");
                    bad++;
                }
            rep.AppendLine($"({list.Count} nesne, {bad} çift)");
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
            catch (Exception e) { Debug.LogWarning("[FENER] render request failed: " + e.Message); }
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
