// Post-processing profilleri (Night / Dusk) ve URP ayarları (gölge mesafesi, SSAO, HDR). Gölgeler maviye/mora kayar (Art Bible).
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fener.EditorTools.Art
{
    public static class ArtVolumes
    {
        public static VolumeProfile Night, Dusk;

        static VolumeProfile LoadOrCreate(string name)
        {
            ArtIO.EnsureFolder(ArtIO.VolumesRoot);
            string path = ArtIO.VolumesRoot + "/" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path); }
            return p;
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (!p.TryGet(out T c))
            {
                c = p.Add<T>(true);
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, p);
            }
            c.active = true;
            return c;
        }

        public static void BuildAll()
        {
            Night = LoadOrCreate("Night");
            {
                var bloom = Get<Bloom>(Night);
                bloom.threshold.Override(1.05f); bloom.intensity.Override(0.9f); bloom.scatter.Override(0.68f); bloom.tint.Override(new Color(1f, 0.9f, 0.8f));
                var tm = Get<Tonemapping>(Night); tm.mode.Override(TonemappingMode.ACES);
                var ca = Get<ColorAdjustments>(Night);
                ca.postExposure.Override(0.45f); ca.contrast.Override(22f); ca.saturation.Override(4f); ca.colorFilter.Override(new Color(0.96f, 0.98f, 1.03f));
                var st = Get<SplitToning>(Night);
                st.shadows.Override(new Color(0.4f, 0.42f, 0.56f)); st.highlights.Override(new Color(0.72f, 0.62f, 0.48f)); st.balance.Override(-10f);
                var lgg = Get<LiftGammaGain>(Night);
                lgg.lift.Override(new Vector4(0.96f, 0.98f, 1.06f, 0.0f)); lgg.gamma.Override(new Vector4(1f, 1f, 1.03f, 0f)); lgg.gain.Override(new Vector4(1.03f, 1f, 0.97f, 0f));
                var vig = Get<Vignette>(Night); vig.intensity.Override(0.32f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.03f, 0.03f, 0.08f));
                var fg = Get<FilmGrain>(Night); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.18f); fg.response.Override(0.8f);
                EditorUtility.SetDirty(Night);
            }
            Dusk = LoadOrCreate("Dusk");
            {
                var bloom = Get<Bloom>(Dusk);
                bloom.threshold.Override(1.0f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.65f); bloom.tint.Override(new Color(1f, 0.85f, 0.7f));
                var tm = Get<Tonemapping>(Dusk); tm.mode.Override(TonemappingMode.ACES);
                var ca = Get<ColorAdjustments>(Dusk);
                ca.postExposure.Override(0.2f); ca.contrast.Override(10f); ca.saturation.Override(6f); ca.colorFilter.Override(new Color(1.02f, 0.98f, 0.95f));
                var st = Get<SplitToning>(Dusk);
                st.shadows.Override(new Color(0.42f, 0.38f, 0.62f)); st.highlights.Override(new Color(0.85f, 0.62f, 0.42f)); st.balance.Override(5f);
                var vig = Get<Vignette>(Dusk); vig.intensity.Override(0.25f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.12f, 0.05f, 0.08f));
                var fg = Get<FilmGrain>(Dusk); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.12f); fg.response.Override(0.8f);
                EditorUtility.SetDirty(Dusk);
            }
            AssetDatabase.SaveAssets();
            ConfigureUrp();
        }

        /// <summary>PC URP varlığı: HDR, yumuşak gölge, gölge mesafesi 120 m, SSAO ayarı.</summary>
        static void ConfigureUrp()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (asset == null) return;
            asset.shadowDistance = 120f;
            asset.supportsHDR = true;
            var so = new SerializedObject(asset);
            void SetF(string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; }
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
            SetI("m_ShadowCascadeCount", 4);
            SetF("m_Cascade4Split.x", 0.06f);
            var c4 = so.FindProperty("m_Cascade4Split");
            if (c4 != null) c4.vector3Value = new Vector3(0.06f, 0.18f, 0.42f);
            SetI("m_SoftShadowsSupported", 1);
            SetI("m_MainLightShadowmapResolution", 4096);
            SetI("m_AdditionalLightsPerObjectLimit", 8);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (renderer != null)
            {
                foreach (var f in renderer.rendererFeatures)
                {
                    if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    var fso = new SerializedObject(f);
                    var it = fso.FindProperty("m_Settings.Intensity"); if (it != null) it.floatValue = 0.8f;
                    var rad = fso.FindProperty("m_Settings.Radius"); if (rad != null) rad.floatValue = 0.45f;
                    var dls = fso.FindProperty("m_Settings.DirectLightingStrength"); if (dls != null) dls.floatValue = 0.2f;
                    fso.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(renderer);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
