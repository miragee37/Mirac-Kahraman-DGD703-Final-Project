// Küçük görsel animasyon bileşeni (sadece görsel, ağ senkronu gerektirmez).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Işık titremesi (fener, lamba direği, soba ateşi, fişek). Opsiyonel olarak emisyonlu renderer'ı da titretir.</summary>
    public class Flicker : MonoBehaviour
    {
        [Tooltip("Titreyecek ışık (boşsa bu objedeki Light)")]
        [SerializeField] Light targetLight;
        [Tooltip("Emisyonu titreyecek renderer (opsiyonel)")]
        [SerializeField] Renderer emissiveRenderer;
        [Tooltip("Minimum çarpan")]
        [SerializeField, Range(0f, 1f)] float minMultiplier = 0.75f;
        [Tooltip("Titreme hızı")]
        [SerializeField] float speed = 7f;
        [Tooltip("Ara sıra ani sönme olasılığı (saniye başına)")]
        [SerializeField, Range(0f, 2f)] float dropoutChance = 0.0f;
        float _baseIntensity;
        Color _baseEmission;
        float _seed;
        float _dropTimer;
        MaterialPropertyBlock _mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public float BaseIntensity { get => _baseIntensity; set => _baseIntensity = value; }

        void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light>();
            if (targetLight != null) _baseIntensity = targetLight.intensity;
            if (emissiveRenderer != null && emissiveRenderer.sharedMaterial != null && emissiveRenderer.sharedMaterial.HasProperty(EmissionId))
                _baseEmission = emissiveRenderer.sharedMaterial.GetColor(EmissionId);
            _seed = Random.value * 100f;
            _mpb = new MaterialPropertyBlock();
        }

#if UNITY_EDITOR
        public void EditorSetup(Light l, Renderer r, float min, float spd) { targetLight = l; emissiveRenderer = r; minMultiplier = min; speed = spd; }
#endif

        void Update()
        {
            float n = Mathf.PerlinNoise(_seed, Time.time * speed);
            float m = Mathf.Lerp(minMultiplier, 1f, n);
            if (dropoutChance > 0f)
            {
                if (_dropTimer > 0f) { _dropTimer -= Time.deltaTime; m *= 0.15f; }
                else if (Random.value < dropoutChance * Time.deltaTime) _dropTimer = Random.Range(0.05f, 0.2f);
            }
            if (targetLight != null) targetLight.intensity = _baseIntensity * m;
            if (emissiveRenderer != null)
            {
                emissiveRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, _baseEmission * m);
                emissiveRenderer.SetPropertyBlock(_mpb);
            }
        }
    }

}
