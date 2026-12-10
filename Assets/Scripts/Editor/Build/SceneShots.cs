// Kurulan sahnelerden görsel kontrol için ekran görüntüleri (tools/screens/builder_*.png). Sahneleri değiştirmez.
// Batch: tools/unity-run.ps1 -Method Fener.EditorTools.Build.SceneShots.RenderBatch -Graphics
using System;
using System.IO;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools.Build
{
    public static class SceneShots
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));

        [MenuItem("Fener/Kur/Sahne Görüntüleri Al (tools/screens)", priority = 40)]
        public static void Render()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            Simulate();
            var menuCam = GameObject.Find("MenuCamera")?.GetComponent<Camera>();
            if (menuCam != null) Shot(menuCam, "builder_mainmenu");

            EditorSceneManager.OpenScene(ProjectSetup.IslandScene);
            Simulate();
            var sceneCam = GameObject.Find("SceneCamera")?.GetComponent<Camera>();
            var dnl = UnityEngine.Object.FindFirstObjectByType<DayNightLighting>();
            if (sceneCam != null)
            {
                Shot(sceneCam, "builder_island_scenecam");
                var t = sceneCam.transform;
                void At(string n, Vector3 p, Vector3 look, float night, float fov = 60f)
                {
                    if (dnl != null) dnl.SetPhase(night);
                    t.position = p; t.LookAt(look); sceneCam.fieldOfView = fov;
                    Shot(sceneCam, n);
                }
                Vector3 c = IslandAnchors.CabinBase;
                At("builder_cabin_inside", c + new Vector3(-2.8f, 2.1f, -2.6f), c + new Vector3(2.5f, 1.4f, 1.5f), 0f, 70f);
                At("builder_cabin_west_wall", c + new Vector3(1.5f, 2.0f, 0.5f), c + new Vector3(-4.3f, 1.6f, 1.3f), 0f, 70f);
                At("builder_cabin_front_wall", c + new Vector3(0.5f, 2.0f, 2.0f), c + new Vector3(1.5f, 1.6f, -3.4f), 0f, 70f);
                At("builder_dock_night", IslandAnchors.DockEnd + new Vector3(4f, 2.2f, 6f), IslandAnchors.DeliveryChestPos + Vector3.up * 0.5f, 1f, 60f);
                At("builder_lighthouse_base_night", IslandAnchors.LighthouseBase + new Vector3(10f, 2f, -6f), IslandAnchors.FuelIntakePos + Vector3.up, 1f, 60f);
                At("builder_island_night_high", new Vector3(-115f, 62f, -150f), new Vector3(5f, 6f, 5f), 1f, 48f);
            }
            EditorSceneManager.OpenScene(ProjectSetup.MainMenuScene);
            Debug.Log("[FENER][Build] Sahne görüntüleri: " + OutDir);
        }

        /// <summary>[M2 UI] Kurulum tabelaları (boru hattı 1, mancınık, ağ): gündüz yakın, gece el feneriyle yakın + 3.5 m. tools/screens/sign_*.png</summary>
        public static void SignShotsBatch()
        {
            int code = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Directory.CreateDirectory(OutDir);
                EditorSceneManager.OpenScene(ProjectSetup.IslandScene);
                var sceneCam = GameObject.Find("SceneCamera")?.GetComponent<Camera>();
                var dnl = UnityEngine.Object.FindFirstObjectByType<DayNightLighting>();
                var mat = PrefabFactory.SignPaintMaterial();
                var pts = UnityEngine.Object.FindObjectsByType<Fener.Gameplay.InstallPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var lampGo = new GameObject("PreviewLantern"); var lamp = lampGo.AddComponent<Light>(); lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 2.2f; lamp.color = new Color(1f, 0.82f, 0.55f);
                int k = 0;
                foreach (var ip in pts)
                {
                    var so = new SerializedObject(ip);
                    var anchor = so.FindProperty("signAnchor").objectReferenceValue as Transform;
                    if (anchor == null || sceneCam == null) continue;
                    so.FindProperty("signMaterial").objectReferenceValue = mat; so.ApplyModifiedPropertiesWithoutUndo();
                    ip.RefreshSign();
                    string id = ip.Owner != null ? ip.Owner.Id : "x";
                    if (id == "pipeline" && k++ > 0) continue; // boru hattından yalnız ilk kazık
                    var t = sceneCam.transform;
                    void At(string n, float dist, float night, bool lantern)
                    {
                        if (dnl != null) dnl.SetPhase(night);
                        Vector3 eye = anchor.position - anchor.forward * dist + Vector3.up * (0.15f + dist * 0.12f);
                        t.position = eye; t.LookAt(anchor.position); sceneCam.fieldOfView = 60f;
                        lamp.enabled = lantern; lampGo.transform.position = eye + t.right * 0.3f - Vector3.up * 0.3f;
                        Shot(sceneCam, n);
                    }
                    string nm = "sign_" + id + "_" + ip.name;
                    At(nm + "_day", 1.6f, 0f, false);
                    At(nm + "_night_lantern", 1.6f, 1f, true);
                    At(nm + "_night_far", 3.5f, 1f, true);
                }
                UnityEngine.Object.DestroyImmediate(lampGo);
            }
            catch (Exception e) { Debug.LogError("[FENER][Build] SignShots: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        public static void RenderBatch()
        {
            int code = 0;
            try { Render(); } catch (Exception e) { Debug.LogError("[FENER][Build] SceneShots: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static void Simulate()
        {
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(3f, true, true);
        }

        static void Shot(Camera cam, string name)
        {
            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            rt.Create();
            cam.targetTexture = rt;
            var req = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex); rt.Release(); UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
