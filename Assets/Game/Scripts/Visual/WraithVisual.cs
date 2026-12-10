// Sis Hortlağı görseli: ışıkta donma titremesi (_Frozen), belirme/kaybolma (_Dissolve), göz parlaklığı.
// AI kodu SetFrozen(bool) ve FadeIn()/FadeOut() çağırır. Malzemeler: Mat_Wraith + Mat_WraithEyes.
using UnityEngine;

namespace Fener.Visual
{
    public class WraithVisual : MonoBehaviour
    {
        [Tooltip("Pelerin renderer'ları (Fener/Wraith)")]
        [SerializeField] Renderer[] bodyRenderers;
        [Tooltip("Göz renderer'ı (emisyonlu)")]
        [SerializeField] Renderer eyeRenderer;
        [Tooltip("Göz ışığı (opsiyonel nokta ışık)")]
        [SerializeField] Light eyeLight;
        [Tooltip("Belirme/kaybolma hızı (1/sn)")]
        [SerializeField] float dissolveSpeed = 0.8f;
        [Tooltip("Hafif süzülme genliği (m)")]
        [SerializeField] float hoverHeight = 0.06f;

        MaterialPropertyBlock _mpb;
        float _frozen, _frozenTarget;
        float _dissolve, _dissolveTarget;
        Color _eyeBase = Color.cyan;
        float _eyeLightBase;
        Transform _body;
        Vector3 _bodyBase;
        static readonly int FrozenId = Shader.PropertyToID("_Frozen");
        static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public bool IsFrozen => _frozenTarget > 0.5f;
        public float Dissolve => _dissolve;

        void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (eyeRenderer != null && eyeRenderer.sharedMaterial != null && eyeRenderer.sharedMaterial.HasProperty(EmissionId))
                _eyeBase = eyeRenderer.sharedMaterial.GetColor(EmissionId);
            if (eyeLight != null) _eyeLightBase = eyeLight.intensity;
            _body = bodyRenderers != null && bodyRenderers.Length > 0 && bodyRenderers[0] != null ? bodyRenderers[0].transform.parent : null;
            if (_body == transform) _body = null;
            if (_body != null) _bodyBase = _body.localPosition;
            Apply();
        }

#if UNITY_EDITOR
        public void EditorSetup(Renderer[] body, Renderer eyes, Light light) { bodyRenderers = body; eyeRenderer = eyes; eyeLight = light; }
#endif

        /// <summary>Işık altında donma görseli (titreme + parlak kenar).</summary>
        public void SetFrozen(bool frozen) => _frozenTarget = frozen ? 1f : 0f;
        /// <summary>Görünür ol (çözülmeden belir).</summary>
        public void FadeIn() => _dissolveTarget = 0f;
        /// <summary>Çözülerek kaybol.</summary>
        public void FadeOut() => _dissolveTarget = 1f;
        /// <summary>Çözülme değerini anında ayarla (0 = tam görünür, 1 = yok).</summary>
        public void SetDissolveInstant(float d) { _dissolve = _dissolveTarget = Mathf.Clamp01(d); Apply(); }

        void Update()
        {
            _frozen = Mathf.MoveTowards(_frozen, _frozenTarget, Time.deltaTime * 6f);
            _dissolve = Mathf.MoveTowards(_dissolve, _dissolveTarget, Time.deltaTime * dissolveSpeed);
            if (_body != null)
                _body.localPosition = _bodyBase + new Vector3(0f, Mathf.Sin(Time.time * 1.3f) * hoverHeight * (1f - _frozen), 0f);
            Apply();
        }

        void Apply()
        {
            if (_mpb == null) return;
            if (bodyRenderers != null)
                foreach (var r in bodyRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(FrozenId, _frozen);
                    _mpb.SetFloat(DissolveId, _dissolve);
                    r.SetPropertyBlock(_mpb);
                }
            float eyeMul = (1f - _dissolve) * (1f + _frozen * 0.8f) * (_frozen > 0.01f ? (0.7f + 0.3f * Mathf.Sin(Time.time * 40f)) : 1f);
            if (eyeRenderer != null)
            {
                eyeRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, _eyeBase * eyeMul);
                eyeRenderer.SetPropertyBlock(_mpb);
                eyeRenderer.enabled = _dissolve < 0.98f;
            }
            if (eyeLight != null) eyeLight.intensity = _eyeLightBase * eyeMul;
        }
    }
}
