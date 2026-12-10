// Tüm malzemelerin (Assets/Game/Materials) oluşturulması ve mesh slot adı -> malzeme eşlemesi.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.EditorTools.Art
{
    public static class ArtMaterials
    {
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        public static IReadOnlyDictionary<string, Material> All => _mats;

        static readonly Dictionary<string, string> SlotMap = new Dictionary<string, string>
        {
            { "Main", "Mat_VertexLit" },
            { "Metal", "Mat_VertexLit_Metal" },
            { "Glossy", "Mat_VertexLit_Glossy" },
            { "Terrain", "Mat_Terrain" },
            { "Foliage", "Mat_Foliage" },
            { "Grass", "Mat_Grass" },
            { "Glow", "Mat_WindowGlow" },
            { "WindowDark", "Mat_WindowDark" },
            { "Lamp", "Mat_LampGlow" },
            { "LampCore", "Mat_LampCore" },
            { "DoubleSided", "Mat_VertexLit_DoubleSided" },
            { "Glass", "Mat_Glass" },
            { "LensGlass", "Mat_LensGlass" },
            { "Overalls", "Mat_Player_Overalls" },
            { "Skin", "Mat_Player_Skin" },
            { "WraithBody", "Mat_Wraith" },
            { "WraithEyes", "Mat_WraithEyes" },
            { "Ghost", "Mat_Ghost" },
            { "Flare", "Mat_FlareGlow" },
            { "Spirit", "Mat_SpiritGlow" },
            { "Crystal", "Mat_Crystal" },
            { "ShipLights", "Mat_ShipLights" },
            { "NavRed", "Mat_NavLightRed" },
            { "NavGreen", "Mat_NavLightGreen" },
            { "Beam", "Mat_LightBeam" },
            { "Water", "Mat_Water" },
        };

        public static Material Get(string name)
        {
            if (_mats.TryGetValue(name, out var m) && m != null) return m;
            m = AssetDatabase.LoadAssetAtPath<Material>(ArtIO.MaterialsRoot + "/" + name + ".mat");
            if (m != null) _mats[name] = m;
            return m;
        }

        public static Material ForSlot(string slot)
        {
            if (SlotMap.TryGetValue(slot, out var n)) return Get(n);
            return Get("Mat_VertexLit");
        }

        static Shader S(string name)
        {
            var s = Shader.Find(name);
            if (s == null)
            {
                // Shader henüz import edilmemiş olabilir
                AssetDatabase.Refresh();
                s = Shader.Find(name);
            }
            if (s == null) Debug.LogError("[FENER] Shader not found: " + name);
            return s;
        }

        static Material M(string name, string shader)
        {
            var m = ArtIO.GetOrCreateMaterial(name, S(shader));
            _mats[name] = m;
            return m;
        }

        static void VLit(string name, Color baseColor, float smooth = 0.12f, float metal = 0f, float vertexEmission = 0f, Color? emission = null, float wind = 0f, CullMode cull = CullMode.Back, float rim = 0f)
        {
            var m = M(name, "Fener/VertexColorLit");
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_VertexEmission", vertexEmission);
            m.SetColor("_EmissionColor", emission ?? Color.black);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_WindSpeed", 1.4f);
            m.SetFloat("_Cull", (float)cull);
            m.SetFloat("_RimStrength", rim);
            m.SetColor("_RimColor", new Color(0.55f, 0.65f, 1f));
            m.enableInstancing = true;
        }

        static void Particle(string name, Texture2D tex, Color color, bool additive, float soft = 0.5f)
        {
            var m = M(name, "Fener/Particle");
            m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_SoftDistance", soft);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_FogToBlack", additive ? 1f : 0f);
            m.renderQueue = 3000;
            m.enableInstancing = true;
        }

        static Color HDR(Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);

        public static void BuildAll()
        {
            _mats.Clear();
            // --- Ana vertex renkli malzemeler
            VLit("Mat_VertexLit", Color.white, 0.12f, 0f, 0f, null, 0f, CullMode.Back, 0.25f);
            VLit("Mat_VertexLit_Metal", Color.white, 0.48f, 0.55f);
            VLit("Mat_VertexLit_Glossy", Color.white, 0.62f, 0f);
            VLit("Mat_VertexLit_DoubleSided", Color.white, 0.12f, 0f, 0f, null, 0f, CullMode.Off);
            VLit("Mat_Terrain", Color.white, 0.04f);
            VLit("Mat_Foliage", Color.white, 0.08f, 0f, 0f, null, 0.022f, CullMode.Off, 0.9f);
            VLit("Mat_Grass", Color.white, 0.05f, 0f, 0f, null, 0.16f, CullMode.Off, 0.2f);
            // --- Parlayanlar
            VLit("Mat_WindowGlow", Color.white, 0.3f, 0f, 3.2f);
            VLit("Mat_LampGlow", Color.white, 0.3f, 0f, 3.2f);
            // [LEFTOVERS] koyu, parlak pencere camı: vertex rengi soluk ışır (yalnız ışıklı odalı camlarda sıcak)
            VLit("Mat_WindowDark", Color.white, 0.9f, 0f, 1.3f);
            VLit("Mat_ShipLights", Color.white, 0.3f, 0f, 6f);
            VLit("Mat_NavLightRed", new Color(1f, 0.2f, 0.15f), 0.3f, 0f, 0f, HDR(new Color(1f, 0.15f, 0.1f), 10f));
            VLit("Mat_NavLightGreen", new Color(0.2f, 1f, 0.4f), 0.3f, 0f, 0f, HDR(new Color(0.1f, 1f, 0.35f), 10f));
            VLit("Mat_WraithEyes", new Color(0.5f, 1f, 1f), 0.5f, 0f, 0f, HDR(new Color(0.3f, 0.95f, 1f), 14f));
            VLit("Mat_FlareGlow", new Color(1f, 0.3f, 0.2f), 0.3f, 0f, 0f, HDR(new Color(1f, 0.18f, 0.1f), 12f));
            VLit("Mat_SpiritGlow", new Color(0.6f, 1f, 1f), 0.5f, 0f, 0.6f, HDR(new Color(0.25f, 0.85f, 1f), 2.2f));
            VLit("Mat_LampCore", new Color(1f, 0.95f, 0.8f), 0.3f, 0f, 0f, HDR(new Color(1f, 0.82f, 0.5f), 4f));
            // --- Oyuncu
            VLit("Mat_Player_Overalls", PlayerColors.DefaultOveralls, 0.18f);
            VLit("Mat_Player_Skin", Pal.Skin, 0.22f);

            // --- Cam
            var glass = M("Mat_Glass", "Fener/Glass");
            glass.SetColor("_BaseColor", new Color(0.7f, 0.85f, 0.95f, 0.12f));
            glass.SetColor("_ReflectColor", new Color(0.25f, 0.32f, 0.5f));
            glass.SetColor("_EmissionColor", Color.black);
            glass.SetFloat("_Cull", 0f);
            glass.renderQueue = 3000;
            var lens = M("Mat_LensGlass", "Fener/Glass");
            lens.SetColor("_BaseColor", new Color(1f, 0.92f, 0.7f, 0.45f));
            lens.SetColor("_ReflectColor", HDR(new Color(1f, 0.85f, 0.55f), 0.6f));
            lens.SetColor("_EmissionColor", HDR(new Color(1f, 0.75f, 0.4f), 0.5f));
            lens.SetFloat("_Cull", 0f);
            lens.renderQueue = 3000;
            var crystal = M("Mat_Crystal", "Fener/Glass");
            crystal.SetColor("_BaseColor", new Color(0.75f, 0.65f, 1f, 0.55f));
            crystal.SetColor("_ReflectColor", HDR(new Color(0.7f, 0.6f, 1f), 1.2f));
            crystal.SetColor("_EmissionColor", HDR(new Color(0.45f, 0.3f, 1f), 0.8f));
            crystal.SetFloat("_Cull", 2f);
            crystal.renderQueue = 3000;

            // --- Özel shader'lar
            var water = M("Mat_Water", "Fener/Water");
            water.SetTexture("_NoiseTex", ArtTextures.Noise);
            water.SetColor("_ShallowColor", new Color(0.13f, 0.45f, 0.48f));
            water.SetColor("_DeepColor", new Color(0.02f, 0.06f, 0.12f));
            water.SetColor("_ReflectColor", new Color(0.10f, 0.14f, 0.27f));
            water.SetFloat("_CrestFoam", 0.58f); water.SetFloat("_SpecPower", 28f); water.SetFloat("_SpecIntensity", 0.55f); water.SetFloat("_FoamDistance", 1.8f);
            water.renderQueue = 2900;

            var beam = M("Mat_LightBeam", "Fener/LightBeam");
            beam.SetTexture("_NoiseTex", ArtTextures.Noise);
            beam.SetColor("_Color", HDR(new Color(1f, 0.8f, 0.48f), 0.75f));
            beam.SetFloat("_Intensity", 1f);
            beam.SetFloat("_EdgePower", 2.8f);
            beam.SetFloat("_LengthFade", 1.9f);
            beam.SetFloat("_SoftDepth", 4f);
            beam.SetFloat("_CameraFade", 6f);
            beam.renderQueue = 3010;
            var lanternBeam = M("Mat_LanternBeam", "Fener/LightBeam");
            lanternBeam.SetTexture("_NoiseTex", ArtTextures.Noise);
            lanternBeam.SetColor("_Color", HDR(new Color(1f, 0.85f, 0.6f), 0.35f));
            lanternBeam.SetFloat("_Intensity", 1f);
            lanternBeam.SetFloat("_EdgePower", 1.6f);
            lanternBeam.SetFloat("_LengthFade", 1.8f);
            lanternBeam.SetFloat("_DustScale", 1.2f);
            lanternBeam.SetFloat("_SoftDepth", 0.8f);
            lanternBeam.SetFloat("_CameraFade", 0.6f);
            lanternBeam.renderQueue = 3010;
            var flareBeam = M("Mat_FlareHalo", "Fener/LightBeam");
            flareBeam.SetTexture("_NoiseTex", ArtTextures.Noise);
            flareBeam.SetColor("_Color", HDR(new Color(1f, 0.25f, 0.15f), 0.6f));
            flareBeam.SetFloat("_EdgePower", 1.5f);
            flareBeam.renderQueue = 3010;

            var ghost = M("Mat_Ghost", "Fener/Ghost");
            ghost.SetColor("_BaseColor", new Color(0.55f, 0.9f, 1f, 1f));
            ghost.SetColor("_RimColor", HDR(new Color(0.75f, 1f, 1f), 1.4f));
            ghost.renderQueue = 3050;

            var wraith = M("Mat_Wraith", "Fener/Wraith");
            wraith.SetColor("_BaseColor", new Color(0.09f, 0.10f, 0.16f));
            wraith.SetColor("_RimColor", HDR(new Color(0.22f, 0.7f, 0.95f), 1.3f));
            wraith.SetColor("_EdgeColor", HDR(new Color(0.3f, 1f, 1f), 3f));
            wraith.SetFloat("_HemStart", 0.95f);
            wraith.SetFloat("_HemEnd", 0.0f);
            wraith.renderQueue = 2450;

            var sky = M("Mat_Sky", "Fener/Sky");
            sky.SetFloat("_NightBlend", 1f); sky.SetFloat("_HorizonHaze", 0.85f);
            sky.SetColor("_NightZenith", new Color(0.006f, 0.01f, 0.034f)); sky.SetColor("_NightHorizon", new Color(0.03f, 0.04f, 0.085f)); // [LEFTOVERS] daha karanlık gece (eski 0.05, 0.065, 0.13) sky.SetFloat("_StarBrightness", 2.2f);

            // --- Parçacıklar
            Particle("Mat_FX_Smoke", ArtTextures.Smoke, new Color(1f, 1f, 1f, 1f), false, 1f);
            Particle("Mat_FX_Spray", ArtTextures.Smoke, new Color(0.9f, 0.95f, 1f, 1f), false, 0.6f);
            Particle("Mat_FX_Rain", ArtTextures.RainStreak, new Color(0.75f, 0.85f, 1f, 0.6f), false, 0.2f);
            Particle("Mat_FX_Sparkle", ArtTextures.Sparkle, new Color(1.6f, 1.4f, 1f, 1f), true, 0.1f);
            Particle("Mat_FX_Firefly", ArtTextures.SoftDot, new Color(2.5f, 2.2f, 0.8f, 1f), true, 0.1f);
            Particle("Mat_FX_Dust", ArtTextures.SoftDot, new Color(1f, 0.9f, 0.7f, 0.6f), true, 0.1f);
            Particle("Mat_FX_Spark", ArtTextures.SoftDot, new Color(3f, 1.4f, 0.6f, 1f), true, 0.05f);
            Particle("Mat_FX_Chunk", ArtTextures.Chunk, Color.white, false, 0.01f);
            Particle("Mat_FX_GhostTrail", ArtTextures.SoftDot, new Color(0.6f, 1.4f, 1.8f, 1f), true, 0.1f);

            AssetDatabase.SaveAssets();
        }
    }

    public static class PlayerColors
    {
        public static readonly Color DefaultOveralls = new Color(0.20f, 0.42f, 0.78f);
    }
}
