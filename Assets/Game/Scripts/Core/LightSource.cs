// Oyun mantığı için genel ışık kaynağı (el feneri, fişek, fener ışını, kulübe lambası): koni veya küre.
// AI "bu nokta aydınlık mı?" diye LightSource.IsPointLit(p) ile sorar (Sis Hortlağı donar). Ağ durumu sahibi bileşen tarafından IsOn ile ayarlanır.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Core
{
    public enum LightSourceShape { Cone, Sphere }

    public class LightSource : MonoBehaviour
    {
        static readonly List<LightSource> s_All = new List<LightSource>();
        /// <summary>Etkin (OnEnable olmuş) tüm ışık kaynakları.</summary>
        public static IReadOnlyList<LightSource> All => s_All;

        [Tooltip("Işık şekli: Koni (el feneri, fener ışını) veya Küre (fişek, lamba)")]
        public LightSourceShape shape = LightSourceShape.Cone;
        [Tooltip("Menzil / yarıçap (m)")]
        public float range = 18f;
        [Tooltip("Koni tam açısı (derece). Sadece Koni için.")]
        [Range(1f, 179f)] public float coneAngle = 25f;
        [Tooltip("Işığın çıktığı nokta ve yönü (forward). Boşsa bu nesnenin transform'u.")]
        public Transform origin;
        [Tooltip("Açık mı? Ağ durumu sahibi bileşen (Lantern, Flare, Lighthouse) tarafından ayarlanır.")]
        [SerializeField] bool isOn = true;
        [Tooltip("Işık gücü çarpanı (0-1). Örn. Cam İsli → 0.5. Menzili de ölçekler.")]
        [Range(0f, 1f)] public float intensityFactor = 1f;
        [Tooltip("Duvar arkasını aydınlatmasın (görüş hattı raycast'i)")]
        public bool requireLineOfSight = true;
        [Tooltip("Görüş hattını engelleyen katmanlar")]
        public LayerMask occlusionMask = (1 << Layers.Default) | (1 << Layers.Environment);
        [Tooltip("Hortlakları dondurur mu? (Kulübe lambası/fener ışını/el feneri/fişek: evet)")]
        public bool freezesWraiths = true;
        [Tooltip("İsteğe bağlı Unity Light bileşeni: açık/kapalı ve menzil/açı bu bileşenle eşitlenir")]
        public Light controlledLight;
        [Tooltip("controlledLight'ın menzil/açısını bu bileşenden ayarla")]
        public bool syncLightShape = true;

        float m_BaseLightIntensity = -1f;

        public bool IsOn
        {
            get => isOn;
            set { if (isOn == value) return; isOn = value; ApplyToLight(); }
        }

        public Transform Origin => origin != null ? origin : transform;
        public float EffectiveRange => range * Mathf.Lerp(0.5f, 1f, intensityFactor);

        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); ApplyToLight(); }
        void OnDisable() { s_All.Remove(this); }

        void OnValidate() { if (range < 0.1f) range = 0.1f; }

        /// <summary>Unity Light bileşenini bu duruma göre günceller.</summary>
        public void ApplyToLight()
        {
            if (controlledLight == null) return;
            if (m_BaseLightIntensity < 0f) m_BaseLightIntensity = controlledLight.intensity;
            controlledLight.enabled = isOn && isActiveAndEnabled;
            controlledLight.intensity = m_BaseLightIntensity * intensityFactor;
            if (syncLightShape)
            {
                controlledLight.range = range;
                if (shape == LightSourceShape.Cone) { controlledLight.type = LightType.Spot; controlledLight.spotAngle = coneAngle; }
            }
        }

        /// <summary>Titreme vb. için görsel yoğunluk çarpanı (oyun mantığını etkilemez).</summary>
        public void SetVisualFlicker(float multiplier)
        {
            if (controlledLight == null) return;
            if (m_BaseLightIntensity < 0f) m_BaseLightIntensity = controlledLight.intensity;
            controlledLight.intensity = m_BaseLightIntensity * intensityFactor * multiplier;
        }

        /// <summary>Bu ışık noktayı aydınlatıyor mu? (kapalıysa false)</summary>
        public bool Illuminates(Vector3 point)
        {
            if (!isOn || !isActiveAndEnabled || intensityFactor <= 0f) return false;
            Transform o = Origin;
            Vector3 from = o.position;
            Vector3 to = point - from;
            float dist = to.magnitude;
            float r = EffectiveRange;
            if (dist > r) return false;
            if (dist > 0.05f && shape == LightSourceShape.Cone)
            {
                float angle = Vector3.Angle(o.forward, to);
                // Yakında koni biraz daha geniş kabul edilir (hortlak gövdesi koninin kenarına değiyorsa).
                float slack = Mathf.Lerp(8f, 0f, Mathf.Clamp01(dist / 4f));
                if (angle > coneAngle * 0.5f + slack) return false;
            }
            if (requireLineOfSight && dist > 0.3f)
            {
                if (Physics.Raycast(from + to / dist * 0.15f, to / dist, out RaycastHit hit, dist - 0.3f, occlusionMask, QueryTriggerInteraction.Ignore))
                {
                    // Işığı taşıyan nesnenin kendi collider'ı engel sayılmaz.
                    if (!hit.transform.IsChildOf(transform.root)) return false;
                }
            }
            return true;
        }

        /// <summary>Herhangi bir açık ışık noktayı aydınlatıyor mu?</summary>
        public static bool IsPointLit(Vector3 point, bool onlyWraithFreezing = true)
            => IsPointLit(point, out _, onlyWraithFreezing);

        public static bool IsPointLit(Vector3 point, out LightSource source, bool onlyWraithFreezing = true)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                var l = s_All[i];
                if (l == null) continue;
                if (onlyWraithFreezing && !l.freezesWraiths) continue;
                if (l.Illuminates(point)) { source = l; return true; }
            }
            source = null;
            return false;
        }

        /// <summary>Gövdeli hedef için: merkez, baş ve ayak noktalarından biri aydınlıksa true.</summary>
        public static bool IsBodyLit(Vector3 feet, float height, bool onlyWraithFreezing = true)
        {
            return IsPointLit(feet + Vector3.up * (height * 0.5f), onlyWraithFreezing)
                || IsPointLit(feet + Vector3.up * (height * 0.9f), onlyWraithFreezing)
                || IsPointLit(feet + Vector3.up * 0.2f, onlyWraithFreezing);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.4f, 0.5f);
            Transform o = Origin;
            if (shape == LightSourceShape.Sphere) Gizmos.DrawWireSphere(o.position, range);
            else
            {
                float rad = Mathf.Tan(coneAngle * 0.5f * Mathf.Deg2Rad) * range;
                Vector3 end = o.position + o.forward * range;
                Gizmos.DrawLine(o.position, end + o.up * rad); Gizmos.DrawLine(o.position, end - o.up * rad);
                Gizmos.DrawLine(o.position, end + o.right * rad); Gizmos.DrawLine(o.position, end - o.right * rad);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
