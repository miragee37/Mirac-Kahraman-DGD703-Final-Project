// Deniz feneri dönen ışın görseli: pivotu döndürür, koni görsellerini ölçekler, spot ışıkları yönetir.
// Oyun kodu: SetOn / SetBrightness / SetRotating ve IsPointInBeam(p) (hortlak dondurma kontrolü) kullanır.
using UnityEngine;

namespace Fener.Visual
{
    public class LightBeam : MonoBehaviour
    {
        [Header("Bağlantılar")]
        [Tooltip("Y ekseni etrafında dönen pivot (ışın konileri ve spot ışıklar bunun altında)")]
        [SerializeField] Transform pivot;
        [Tooltip("Koni görselleri (mesh +Z yönünde, uzunluk 1, uç yarıçapı 1). Her biri bir ışın.")]
        [SerializeField] Transform[] beamVisuals;
        [Tooltip("Her ışının spot ışığı (beamVisuals ile aynı sırada, opsiyonel)")]
        [SerializeField] Light[] beamLights;
        [Tooltip("Lamba odasındaki parlak nokta ışığı (opsiyonel)")]
        [SerializeField] Light lampLight;
        [Tooltip("Lamba/mercek parlayan renderer'ları (emisyon kısılır)")]
        [SerializeField] Renderer[] glowRenderers;

        [Header("Ayarlar")]
        [Tooltip("Dönüş hızı (derece/sn)")]
        [SerializeField] float rotationSpeed = 24f;
        [Tooltip("Işın uzunluğu (m)")]
        [SerializeField] float beamLength = 95f;
        [Tooltip("Işın yarım açısı (derece)")]
        [SerializeField] float halfAngle = 6.5f;
        [Tooltip("Işının aşağı eğimi (derece, negatif = aşağı)")]
        [SerializeField] float pitch = -9f;
        [Tooltip("Görsel koni yoğunluğu")]
        [SerializeField] float visualIntensity = 1f;
        [Tooltip("Spot ışık yoğunluğu (tam parlaklıkta)")]
        [SerializeField] float lightIntensity = 60f;
        [Tooltip("Açılma/kapanma geçiş hızı")]
        [SerializeField] float fadeSpeed = 3f;
        [SerializeField] bool startOn = true;

        bool _on;
        bool _rotating = true;
        float _brightness = 1f;     // 0..1 (ör. Cam İsli = 0.5)
        float _current;             // anlık görünür parlaklık
        float _angle;
        MaterialPropertyBlock _mpb;
        float[] _baseLampIntensity;
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        Color[] _baseEmission;

        public bool IsOn => _on;
        public bool IsRotating => _rotating;
        public float Brightness => _brightness;
        /// <summary>Şu anki görünür yoğunluk (0..1), geçişler dahil.</summary>
        public float CurrentIntensity => _current;
        public float BeamLength { get => beamLength; set { beamLength = Mathf.Max(1f, value); ApplyShape(); } }
        public float HalfAngle { get => halfAngle; set { halfAngle = Mathf.Clamp(value, 0.5f, 45f); ApplyShape(); } }
        public float RotationSpeed { get => rotationSpeed; set => rotationSpeed = value; }
        public Transform Pivot => pivot;

        void Awake()
        {
            if (pivot == null) pivot = transform;
            _on = startOn;
            _current = _on ? _brightness : 0f;
            _mpb = new MaterialPropertyBlock();
            if (lampLight != null) _baseLampIntensity = new[] { lampLight.intensity };
            if (glowRenderers != null)
            {
                _baseEmission = new Color[glowRenderers.Length];
                for (int i = 0; i < glowRenderers.Length; i++)
                    _baseEmission[i] = glowRenderers[i] != null && glowRenderers[i].sharedMaterial != null && glowRenderers[i].sharedMaterial.HasProperty(EmissionId)
                        ? glowRenderers[i].sharedMaterial.GetColor(EmissionId) : Color.black;
            }
            ApplyShape();
            ApplyIntensity();
        }

        void OnValidate()
        {
            if (pivot != null) ApplyShape();
        }

        /// <summary>Işını aç/kapat (yumuşak geçiş).</summary>
        public void SetOn(bool on) => _on = on;
        /// <summary>Anında aç/kapat.</summary>
        public void SetOnInstant(bool on) { _on = on; _current = on ? _brightness : 0f; ApplyIntensity(); }
        /// <summary>Parlaklık 0..1 (ör. kurum arızası 0.5).</summary>
        public void SetBrightness(float b) => _brightness = Mathf.Clamp01(b);
        /// <summary>Dönüşü durdur/başlat (dişli sıkıştı arızası).</summary>
        public void SetRotating(bool r) => _rotating = r;

        void Update()
        {
            float target = _on ? _brightness : 0f;
            _current = Mathf.MoveTowards(_current, target, fadeSpeed * Time.deltaTime);
            if (_rotating && _current > 0.001f)
            {
                _angle = Mathf.Repeat(_angle + rotationSpeed * Time.deltaTime, 360f);
                pivot.localRotation = Quaternion.Euler(0f, _angle, 0f);
            }
            ApplyIntensity();
        }

        void ApplyShape()
        {
            if (beamVisuals == null) return;
            float r = Mathf.Tan(halfAngle * Mathf.Deg2Rad) * beamLength;
            for (int i = 0; i < beamVisuals.Length; i++)
            {
                var b = beamVisuals[i];
                if (b == null) continue;
                b.localScale = new Vector3(r, r, beamLength);
                float yaw = i * 360f / beamVisuals.Length;   // ışınlar eşit aralıklı (2 ışın = karşılıklı)
                b.localRotation = Quaternion.Euler(-pitch, yaw, 0f);
                if (beamLights != null && i < beamLights.Length && beamLights[i] != null)
                {
                    var l = beamLights[i];
                    l.type = LightType.Spot;
                    l.range = beamLength * 1.25f;
                    l.spotAngle = halfAngle * 2f + 4f;
                    l.innerSpotAngle = halfAngle * 1.2f;
                    l.transform.localRotation = b.localRotation;
                }
            }
        }

        void ApplyIntensity()
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            if (beamVisuals != null)
                foreach (var b in beamVisuals)
                {
                    if (b == null) continue;
                    var rend = b.GetComponent<Renderer>();
                    if (rend == null) continue;
                    rend.enabled = _current > 0.002f;
                    rend.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(IntensityId, visualIntensity * _current);
                    rend.SetPropertyBlock(_mpb);
                }
            if (beamLights != null)
                foreach (var l in beamLights)
                    if (l != null) { l.intensity = lightIntensity * _current; l.enabled = _current > 0.002f; }
            if (lampLight != null && _baseLampIntensity != null)
            {
                lampLight.intensity = _baseLampIntensity[0] * _current;
                lampLight.enabled = _current > 0.002f;
            }
            if (glowRenderers != null && _baseEmission != null)
                for (int i = 0; i < glowRenderers.Length; i++)
                {
                    var g = glowRenderers[i];
                    if (g == null) continue;
                    g.GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionId, _baseEmission[i] * Mathf.Lerp(0.05f, 1f, _current));
                    g.SetPropertyBlock(_mpb);
                }
        }

        /// <summary>Nokta herhangi bir ışın konisinin içinde mi? (ışık kapalıysa false). extraRadius = hedef yarıçapı.</summary>
        public bool IsPointInBeam(Vector3 worldPoint, float extraRadius = 0.5f)
        {
            if (_current < 0.25f || pivot == null) return false;
            float tan = Mathf.Tan(halfAngle * Mathf.Deg2Rad);
            Vector3 origin = pivot.position;
            int count = beamVisuals != null && beamVisuals.Length > 0 ? beamVisuals.Length : 1;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = GetBeamDirection(i);
                Vector3 v = worldPoint - origin;
                float along = Vector3.Dot(v, dir);
                if (along < 0f || along > beamLength) continue;
                float perp = (v - dir * along).magnitude;
                if (perp <= along * tan + extraRadius + 0.3f) return true;
            }
            return false;
        }

        /// <summary>Işının dünya yönü (i = ışın indeksi).</summary>
        public Vector3 GetBeamDirection(int index = 0)
        {
            if (beamVisuals != null && index < beamVisuals.Length && beamVisuals[index] != null)
                return beamVisuals[index].forward;
            return pivot != null ? pivot.forward : transform.forward;
        }

        public Vector3 Origin => pivot != null ? pivot.position : transform.position;

#if UNITY_EDITOR
        /// <summary>Editör üreticisi bağlantıları kurar.</summary>
        public void EditorSetup(Transform pivotT, Transform[] visuals, Light[] lights, Light lamp, Renderer[] glows)
        {
            pivot = pivotT; beamVisuals = visuals; beamLights = lights; lampLight = lamp; glowRenderers = glows;
            ApplyShape();
        }
#endif

        void OnDrawGizmosSelected()
        {
            if (pivot == null) return;
            Gizmos.color = new Color(1f, 0.9f, 0.4f, 0.6f);
            int count = beamVisuals != null ? beamVisuals.Length : 1;
            for (int i = 0; i < count; i++)
                Gizmos.DrawLine(pivot.position, pivot.position + GetBeamDirection(i) * beamLength);
        }
    }
}
