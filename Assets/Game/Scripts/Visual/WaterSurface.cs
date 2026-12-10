// Deniz yüzeyi: Fener/Water shader'ındaki dalga formülünün CPU kopyası. Yüzen eşyalar / kaldırma kuvveti için
// WaterSurface.GetWaveHeight(x, z) kullanın (dünya Y değeri döner). Dalga ayarları malzemeden okunur.
using UnityEngine;

namespace Fener.Visual
{
    [DisallowMultipleComponent]
    public class WaterSurface : MonoBehaviour
    {
        [Tooltip("Su malzemesi (Fener/Water). Boşsa bu objenin Renderer'ındaki malzeme kullanılır.")]
        [SerializeField] Material waterMaterial;
        [Tooltip("Dalga yüksekliği çarpanı (Fırtına değiştiricisi için artırılabilir). Shader'a da uygulanır.")]
        [SerializeField, Range(0f, 3f)] float amplitudeScale = 1f;

        public static WaterSurface Instance { get; private set; }

        // Varsayılanlar shader ile aynı
        Vector4 _a = new Vector4(1f, 0.35f, 0.32f, 22f);
        Vector4 _b = new Vector4(-0.4f, 1f, 0.20f, 13f);
        Vector4 _c = new Vector4(0.7f, -0.8f, 0.12f, 7.5f);
        Vector4 _d = new Vector4(-0.9f, -0.3f, 0.07f, 4.2f);
        float _speed = 1f;
        Vector4 _baseA, _baseB, _baseC, _baseD;
        float _appliedScale = -1f;

        static readonly int WaveA = Shader.PropertyToID("_WaveA");
        static readonly int WaveB = Shader.PropertyToID("_WaveB");
        static readonly int WaveC = Shader.PropertyToID("_WaveC");
        static readonly int WaveD = Shader.PropertyToID("_WaveD");
        static readonly int WaveSpeed = Shader.PropertyToID("_WaveSpeed");

        public float SeaLevel => transform.position.y;
        public float AmplitudeScale { get => amplitudeScale; set { amplitudeScale = Mathf.Max(0f, value); ApplyScale(); } }

        void OnEnable()
        {
            Instance = this;
            if (waterMaterial == null)
            {
                var r = GetComponent<Renderer>();
                if (r != null) waterMaterial = r.sharedMaterial;
            }
            ReadMaterial();
            ApplyScale();
        }

        void OnDisable()
        {
            // Malzemeyi orijinal genliğe döndür (asset kirlenmesin)
            if (waterMaterial != null && _appliedScale >= 0f)
            {
                waterMaterial.SetVector(WaveA, _baseA); waterMaterial.SetVector(WaveB, _baseB);
                waterMaterial.SetVector(WaveC, _baseC); waterMaterial.SetVector(WaveD, _baseD);
            }
            _appliedScale = -1f;
            if (Instance == this) Instance = null;
        }

        void ReadMaterial()
        {
            if (waterMaterial == null) { _baseA = _a; _baseB = _b; _baseC = _c; _baseD = _d; return; }
            if (waterMaterial.HasProperty(WaveA)) _a = waterMaterial.GetVector(WaveA);
            if (waterMaterial.HasProperty(WaveB)) _b = waterMaterial.GetVector(WaveB);
            if (waterMaterial.HasProperty(WaveC)) _c = waterMaterial.GetVector(WaveC);
            if (waterMaterial.HasProperty(WaveD)) _d = waterMaterial.GetVector(WaveD);
            if (waterMaterial.HasProperty(WaveSpeed)) _speed = waterMaterial.GetFloat(WaveSpeed);
            _baseA = _a; _baseB = _b; _baseC = _c; _baseD = _d;
        }

        void ApplyScale()
        {
            _a = Scale(_baseA); _b = Scale(_baseB); _c = Scale(_baseC); _d = Scale(_baseD);
            if (waterMaterial != null && Application.isPlaying)
            {
                waterMaterial.SetVector(WaveA, _a); waterMaterial.SetVector(WaveB, _b);
                waterMaterial.SetVector(WaveC, _c); waterMaterial.SetVector(WaveD, _d);
            }
            _appliedScale = amplitudeScale;
        }

        Vector4 Scale(Vector4 w) => new Vector4(w.x, w.y, w.z * amplitudeScale, w.w);

        void OnValidate() { if (isActiveAndEnabled && Application.isPlaying) ApplyScale(); }

        /// <summary>Shader'daki _Time.y ile aynı zaman.</summary>
        public static float ShaderTime => Application.isPlaying ? Time.timeSinceLevelLoad : Time.realtimeSinceStartup;

        static float Wave(Vector4 w, float x, float z, float t, float speed)
        {
            Vector2 d = new Vector2(w.x, w.y).normalized;
            float k = 6.2831853f / Mathf.Max(w.w, 0.01f);
            float c = Mathf.Sqrt(9.8f / k) * speed;
            return w.z * Mathf.Sin(k * (d.x * x + d.y * z - c * t));
        }

        /// <summary>Bu yüzey örneğinde dalga yüksekliği (dünya Y).</summary>
        public float SampleHeight(float x, float z)
        {
            float t = ShaderTime;
            float fade = Mathf.Clamp01(1f - (Mathf.Sqrt(x * x + z * z) - 190f) / 40f);
            return SeaLevel + fade * ( Wave(_a, x, z, t, _speed) + Wave(_b, x, z, t, _speed) + Wave(_c, x, z, t, _speed) + Wave(_d, x, z, t, _speed));
        }

        /// <summary>Dalga yüksekliği (dünya Y). Sahnede WaterSurface yoksa varsayılan dalgalarla deniz seviyesi 0 kabul edilir.</summary>
        public static float GetWaveHeight(float x, float z)
        {
            if (Instance != null) return Instance.SampleHeight(x, z);
            float t = ShaderTime;
            return Wave(new Vector4(1f, 0.35f, 0.32f, 22f), x, z, t, 1f) + Wave(new Vector4(-0.4f, 1f, 0.20f, 13f), x, z, t, 1f)
                 + Wave(new Vector4(0.7f, -0.8f, 0.12f, 7.5f), x, z, t, 1f) + Wave(new Vector4(-0.9f, -0.3f, 0.07f, 4.2f), x, z, t, 1f);
        }

        public static float GetWaveHeight(Vector3 p) => GetWaveHeight(p.x, p.z);

        /// <summary>Yaklaşık yüzey normali.</summary>
        public static Vector3 GetWaveNormal(float x, float z, float e = 0.5f)
        {
            float hl = GetWaveHeight(x - e, z), hr = GetWaveHeight(x + e, z);
            float hd = GetWaveHeight(x, z - e), hu = GetWaveHeight(x, z + e);
            return new Vector3(hl - hr, 2f * e, hd - hu).normalized;
        }

        /// <summary>Nokta suyun altında mı? (derinlik pozitif döner)</summary>
        public static bool IsUnderwater(Vector3 p, out float depth)
        {
            depth = GetWaveHeight(p.x, p.z) - p.y;
            return depth > 0f;
        }
    }
}
