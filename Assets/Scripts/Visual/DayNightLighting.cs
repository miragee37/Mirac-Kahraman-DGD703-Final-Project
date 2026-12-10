// Gün batımı (kulübe/hub) ile gece aydınlatması arasında geçiş: yönlü ışık, ortam ışığı, sis, gökyüzü ve Volume ağırlıkları.
// Kullanım: SetPhase(0) = gün batımı, SetPhase(1) = gece; ya da TransitionTo(1, 4f) ile yumuşak geçiş.
using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Visual
{
    [ExecuteAlways]
    public class DayNightLighting : MonoBehaviour
    {
        [Serializable]
        public class LightingPreset
        {
            [Tooltip("Güneş/ay rengi")] public Color lightColor = Color.white;
            [Tooltip("Güneş/ay yoğunluğu")] public float lightIntensity = 1f;
            [Tooltip("Işık yönü (Euler)")] public Vector3 lightEuler = new Vector3(40f, 30f, 0f);
            [Tooltip("Gökyüzü ortam rengi")] public Color ambientSky = Color.gray;
            [Tooltip("Ufuk ortam rengi")] public Color ambientEquator = Color.gray;
            [Tooltip("Zemin ortam rengi")] public Color ambientGround = Color.black;
            [Tooltip("Sis rengi")] public Color fogColor = Color.gray;
            [Tooltip("Sis yoğunluğu (Exponential Squared)")] public float fogDensity = 0.01f;
            [Tooltip("Gölge gücü")] public float shadowStrength = 0.8f;
        }

        [Tooltip("Ana yönlü ışık (güneş/ay)")]
        [SerializeField] Light mainLight;
        [Tooltip("Gökyüzü malzemesi (Fener/Sky). Boşsa RenderSettings.skybox")]
        [SerializeField] Material skyMaterial;
        [Tooltip("Gece post-processing Volume'u")]
        [SerializeField] Volume nightVolume;
        [Tooltip("Gün batımı post-processing Volume'u")]
        [SerializeField] Volume duskVolume;
        [Tooltip("Su malzemesi (yansıma rengi ayarlanır, opsiyonel)")]
        [SerializeField] Material waterMaterial;

        [SerializeField] LightingPreset dusk = new LightingPreset
        {
            lightColor = new Color(1f, 0.62f, 0.38f), lightIntensity = 1.5f, lightEuler = new Vector3(9f, 172f, 0f),
            ambientSky = new Color(0.52f, 0.42f, 0.52f), ambientEquator = new Color(0.62f, 0.42f, 0.36f), ambientGround = new Color(0.18f, 0.13f, 0.13f),
            fogColor = new Color(0.78f, 0.52f, 0.46f), fogDensity = 0.0045f, shadowStrength = 0.75f
        };
        [SerializeField] LightingPreset night = new LightingPreset
        {
            // [LEFTOVERS] yayıncı: gece belirgin daha karanlık olsun (fener ışını + el fenerleri önemli). Eski: ay 1.55, ortam ~×2.
            lightColor = new Color(0.7f, 0.79f, 1f), lightIntensity = 0.8f, lightEuler = new Vector3(40f, -152f, 0f),
            ambientSky = new Color(0.1f, 0.12f, 0.22f), ambientEquator = new Color(0.075f, 0.08f, 0.13f), ambientGround = new Color(0.05f, 0.045f, 0.05f),
            fogColor = new Color(0.05f, 0.06f, 0.12f), fogDensity = 0.0062f, shadowStrength = 0.75f
        };
        [Tooltip("Su yansıma rengi: gün batımı / gece")]
        [SerializeField] Color waterReflectDusk = new Color(0.85f, 0.55f, 0.5f);
        [SerializeField] Color waterReflectNight = new Color(0.10f, 0.14f, 0.27f);

        [Tooltip("0 = gün batımı, 1 = gece")]
        [SerializeField, Range(0f, 1f)] float nightBlend = 1f;

        float _target = -1f, _speed;
        static readonly int NightBlendId = Shader.PropertyToID("_NightBlend");
        static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
        static readonly int SunDirId = Shader.PropertyToID("_SunDir");
        static readonly int ReflectId = Shader.PropertyToID("_ReflectColor");

        public float NightBlend => nightBlend;
        public LightingPreset DuskPreset => dusk;
        public LightingPreset NightPreset => night;
        public Light MainLight => mainLight;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        /// <summary>Anında faz ayarla: 0 = gün batımı, 1 = gece.</summary>
        public void SetPhase(float blend)
        {
            nightBlend = Mathf.Clamp01(blend);
            _target = -1f;
            Apply();
        }

        /// <summary>Belirtilen sürede hedef faza yumuşak geçiş.</summary>
        public void TransitionTo(float blend, float seconds)
        {
            _target = Mathf.Clamp01(blend);
            _speed = seconds <= 0.01f ? 1000f : Mathf.Abs(_target - nightBlend) / seconds;
            if (seconds <= 0.01f) SetPhase(blend);
        }

        public void SetDusk() => SetPhase(0f);
        public void SetNight() => SetPhase(1f);

        void Update()
        {
            if (Application.isPlaying) EclipseVisual.Tick(Time.deltaTime); // [M5 sanat]
            if (_target >= 0f)
            {
                nightBlend = Mathf.MoveTowards(nightBlend, _target, _speed * Time.deltaTime);
                if (Mathf.Approximately(nightBlend, _target)) _target = -1f;
                Apply();
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(Light light, Material sky, Volume nightVol, Volume duskVol, Material water)
        {
            mainLight = light; skyMaterial = sky; nightVolume = nightVol; duskVolume = duskVol; waterMaterial = water;
            Apply();
        }
#endif

        /// <summary>Mevcut nightBlend değerini sahneye uygular.</summary>
        public void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, nightBlend);
            Color lc = Color.Lerp(dusk.lightColor, night.lightColor, t);
            float li = Mathf.Lerp(dusk.lightIntensity, night.lightIntensity, t);
            Quaternion rot = Quaternion.Slerp(Quaternion.Euler(dusk.lightEuler), Quaternion.Euler(night.lightEuler), t);
            if (mainLight != null)
            {
                mainLight.color = lc;
                mainLight.intensity = li;
                mainLight.transform.rotation = rot;
                mainLight.shadowStrength = Mathf.Lerp(dusk.shadowStrength, night.shadowStrength, t);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(dusk.ambientSky, night.ambientSky, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(dusk.ambientEquator, night.ambientEquator, t);
            RenderSettings.ambientGroundColor = Color.Lerp(dusk.ambientGround, night.ambientGround, t);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(dusk.fogColor, night.fogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(dusk.fogDensity, night.fogDensity, t);
            if (mainLight != null) RenderSettings.sun = mainLight;

            var sky = skyMaterial != null ? skyMaterial : RenderSettings.skybox;
            if (sky != null && sky.HasProperty(NightBlendId))
            {
                sky.SetFloat(NightBlendId, t);
                Vector3 toLight = -(rot * Vector3.forward);
                // Ay: gece ışığı yönü; güneş: gün batımı ışığı yönü
                Vector3 moon = -(Quaternion.Euler(night.lightEuler) * Vector3.forward);
                Vector3 sun = -(Quaternion.Euler(dusk.lightEuler) * Vector3.forward);
                sky.SetVector(MoonDirId, new Vector4(moon.x, Mathf.Max(0.05f, moon.y), moon.z, 0f));
                sky.SetVector(SunDirId, new Vector4(sun.x, sun.y, sun.z, 0f));
                _ = toLight;
            }
            if (waterMaterial != null && waterMaterial.HasProperty(ReflectId))
                waterMaterial.SetColor(ReflectId, Color.Lerp(waterReflectDusk, waterReflectNight, t));
            if (nightVolume != null) nightVolume.weight = t;
            if (duskVolume != null) duskVolume.weight = 1f - t;
            EclipseVisual.Modulate(mainLight, sky, waterMaterial, t); // [M5 sanat] ay tutulması (0 = etkisiz)
        }
    }
}
