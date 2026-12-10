// [İFADE KAMERASI] Önizleme: adayı kurar, el sallayan bir bekçi görseli koyar ve EmoteCamera'nın önden kamera pozunu
// (aynı ışın + engel çekme hesabı) kulübe içinde (arka duvara yakın) ve dışarıda render eder → tools/screens/emotecam_*.png
// Batch: -executeMethod Fener.EditorTools.EmoteCamPreview.Run -Graphics
using System;
using System.IO;
using Fener.EditorTools.Art;
using Fener.Player;
using Fener.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools
{
    public static class EmoteCamPreview
    {
        static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/screens"));

        public static void Run()
        {
            int code = 0;
            try { DoRun(); }
            catch (Exception e) { Debug.LogError("[FENER] EmoteCamPreview failed: " + e); code = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }

        static void DoRun()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rigP = AssetDatabase.LoadAssetAtPath<GameObject>(ArtIO.EnvPrefabRoot + "/Lighting_Rig.prefab");
            var rig = rigP != null ? (GameObject)PrefabUtility.InstantiatePrefab(rigP) : null;
            var dnl = rig != null ? rig.GetComponent<DayNightLighting>() : null;
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Materials/Mat_Sky.mat");
            if (sky != null) RenderSettings.skybox = sky;
            var island = new GameObject("Island").transform;
            IslandLayout.Populate(island, 1, true);
            Physics.SyncTransforms();

            var camGo = new GameObject("EmoteCam");
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = true; cam.nearClipPlane = 0.05f; cam.farClipPlane = 900f; cam.fieldOfView = 70f;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            Vector3 cb = IslandAnchors.CabinBase;
            // kulübe içi: arka duvara 1.3 m, sırtı duvara dönük değil → kamera duvara doğru açılır, içeri çekilmeli
            Shot(cam, dnl, "emotecam_cabin", cb + new Vector3(1.2f, CabinSpec.FloorHeight, 2.0f), 0f, 0f); // yüzü arka duvara dönük → kamera duvara çarpar
            Vector3 o = IslandAnchors.CabinDoor + new Vector3(1.5f, 0f, -4.5f); o.y = IslandShape.MeshHeight(o.x, o.z);
            Shot(cam, dnl, "emotecam_outdoor", o, 160f, 0.15f);
            Debug.Log("[FENER] EmoteCamPreview bitti: " + OutDir);
        }

        static void Shot(Camera cam, DayNightLighting dnl, string name, Vector3 feet, float yaw, float phase)
        {
            if (dnl != null) dnl.SetPhase(phase);
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(ArtIO.EnvPrefabRoot + "/Visual/Player_Visual.prefab");
            var vis = p != null ? (GameObject)PrefabUtility.InstantiatePrefab(p) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            vis.transform.SetPositionAndRotation(feet, Quaternion.Euler(0f, yaw, 0f));
            // el sallama pozu (PlayerEmotes Wave ile aynı ofset)
            var hr = vis.transform.Find("HandR"); if (hr) hr.localPosition += new Vector3(0.12f, 0.6f, 0.05f);
            try
            {
                float side = EmoteCamera.BestSide(feet, yaw, 2.3f, 14f);
                float d = EmoteCamera.FrontRay(feet, yaw, 2.3f, side, out var head, out var dir);
                EmoteCamera.FrontPose(feet, head, dir, d, out var pos, out var rot);
                cam.transform.SetPositionAndRotation(pos, rot);
                Debug.Log($"[FENER] EmoteCamPreview {name}: mesafe {d:F2} m, yan açı {side:F0}");
                const int W = 1280, H = 720;
                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                bool done = false;
                try { var req = new RenderPipeline.StandardRequest { destination = rt }; if (RenderPipeline.SupportsRenderRequest(cam, req)) { RenderPipeline.SubmitRenderRequest(cam, req); done = true; } }
                catch (Exception e) { Debug.LogWarning(e.Message); }
                if (!done) cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null; rt.Release();
                File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally { UnityEngine.Object.DestroyImmediate(vis); }
        }
    }
}
