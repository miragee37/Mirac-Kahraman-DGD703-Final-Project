// Hayalet oyuncu (ruh) görseli: renk/şeffaflık ayarı, süzülme, kuyruk sallanması ve şapka bağlama noktası.
// PlayerHealth/Ghost kodu SetColor / SetVisible / AttachHat çağırır. Malzeme: Fener/Ghost (Mat_Ghost).
using UnityEngine;

namespace Fener.Visual
{
    public class GhostVisual : MonoBehaviour
    {
        [Tooltip("Hayalet gövde renderer'ları (Fener/Ghost malzemeli)")]
        [SerializeField] Renderer[] ghostRenderers;
        [Tooltip("Kuyruk (sallanır, opsiyonel)")]
        [SerializeField] Transform tail;
        [Tooltip("Şapkanın takılacağı nokta")]
        [SerializeField] Transform hatAnchor;
        [Tooltip("Süzülme genliği (m)")]
        [SerializeField] float bobHeight = 0.08f;
        [Tooltip("Süzülme hızı (Hz)")]
        [SerializeField] float bobFrequency = 0.7f;
        [Tooltip("Kuyruk sallanma açısı (derece)")]
        [SerializeField] float tailSwing = 14f;
        [Tooltip("Hayalet rengi (tulum rengine göre açık ton önerilir)")]
        [SerializeField, ColorUsage(false, true)] Color color = new Color(0.55f, 0.9f, 1.0f);

        MaterialPropertyBlock _mpb;
        Transform _body;
        Vector3 _bodyBase;
        Quaternion _tailBase;
        float _alphaMul = 1f;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        float _baseAlpha = 0.22f;

        public Transform HatAnchor => hatAnchor;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _body = ghostRenderers != null && ghostRenderers.Length > 0 && ghostRenderers[0] != null ? ghostRenderers[0].transform : transform;
            _bodyBase = _body.localPosition;
            if (tail != null) _tailBase = tail.localRotation;
            if (ghostRenderers != null && ghostRenderers.Length > 0 && ghostRenderers[0] != null && ghostRenderers[0].sharedMaterial != null
                && ghostRenderers[0].sharedMaterial.HasProperty(AlphaId))
                _baseAlpha = ghostRenderers[0].sharedMaterial.GetFloat(AlphaId);
            ApplyColor();
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer[] rends, Transform tailT, Transform hat) { ghostRenderers = rends; tail = tailT; hatAnchor = hat; }
#endif

        /// <summary>Hayalet rengini ayarla (HDR değil; parlaklık shader'da).</summary>
        public void SetColor(Color c) { color = c; ApplyColor(); }

        /// <summary>Görünürlük çarpanı (0 = görünmez, 1 = normal). Canlılar için hayaleti silik göstermek gibi.</summary>
        public void SetVisibility(float v) { _alphaMul = Mathf.Clamp01(v); ApplyColor(); }

        public void SetVisible(bool v)
        {
            if (ghostRenderers == null) return;
            foreach (var r in ghostRenderers) if (r != null) r.enabled = v;
        }

        /// <summary>Şapka prefab'ını/objesini bağlantı noktasına takar.</summary>
        public void AttachHat(Transform hat)
        {
            if (hat == null) return;
            var parent = hatAnchor != null ? hatAnchor : transform;
            hat.SetParent(parent, false);
            hat.localPosition = Vector3.zero;
            hat.localRotation = Quaternion.identity;
        }

        void ApplyColor()
        {
            if (ghostRenderers == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            foreach (var r in ghostRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(ColorId, color);
                _mpb.SetFloat(AlphaId, _baseAlpha * _alphaMul);
                r.SetPropertyBlock(_mpb);
            }
        }

        void Update()
        {
            float t = Time.time;
            if (_body != null && _body != transform)
                _body.localPosition = _bodyBase + new Vector3(0f, Mathf.Sin(t * bobFrequency * Mathf.PI * 2f) * bobHeight, 0f);
            if (tail != null)
                tail.localRotation = _tailBase * Quaternion.Euler(Mathf.Sin(t * 2.1f) * tailSwing * 0.4f, Mathf.Sin(t * 1.6f) * tailSwing, 0f);
        }
    }
}
