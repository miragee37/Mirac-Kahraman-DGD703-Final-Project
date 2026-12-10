// Ana menü arka planı: gerçek ada sahnesine bakan kamera yavaşça süzülür (nefes alır gibi), fareye çok hafif paralaks verir.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.UI
{
    public class MenuCameraDrift : MonoBehaviour
    {
        [Tooltip("Konum salınım genliği (m) — X/Y/Z")] public Vector3 positionAmplitude = new Vector3(2.2f, 0.6f, 1.4f);
        [Tooltip("Bir tam salınımın süresi (sn)")] public float period = 48f;
        [Tooltip("Yatay dönüş salınımı (derece)")] public float yawAmplitude = 3.5f;
        [Tooltip("Dikey dönüş salınımı (derece)")] public float pitchAmplitude = 1.2f;
        [Tooltip("Fare paralaksı (derece)")] public float mouseParallax = 1.4f;
        [Tooltip("İsteğe bağlı: hep bu noktaya bak (ör. fener)")] public Transform lookAt;
        [Tooltip("Bakış hedefine bağlılık (0 = kendi açısı, 1 = tam hedef)")] [Range(0f, 1f)] public float lookAtWeight = 0.35f;

        Vector3 m_BasePos;
        Quaternion m_BaseRot;
        Vector2 m_Parallax;
        float m_T;

        void Start()
        {
            m_BasePos = transform.position;
            m_BaseRot = transform.rotation;
            m_T = Random.Range(0f, period);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            m_T += dt;
            float w = Mathf.PI * 2f / Mathf.Max(1f, period);
            Vector3 off = new Vector3(Mathf.Sin(m_T * w) * positionAmplitude.x,
                                      Mathf.Sin(m_T * w * 1.7f + 1.3f) * positionAmplitude.y,
                                      Mathf.Sin(m_T * w * 0.6f + 0.4f) * positionAmplitude.z);
            transform.position = m_BasePos + m_BaseRot * off;

            Vector2 target = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null && Application.isFocused && Screen.width > 0)
            {
                Vector2 p = mouse.position.ReadValue();
                target = new Vector2(p.x / Screen.width - 0.5f, p.y / Screen.height - 0.5f) * 2f;
                target = Vector2.ClampMagnitude(target, 1.2f);
            }
            m_Parallax = Vector2.Lerp(m_Parallax, target, 1f - Mathf.Exp(-1.5f * dt));

            Quaternion rot = m_BaseRot;
            if (lookAt != null)
            {
                var toTarget = Quaternion.LookRotation(lookAt.position - transform.position, Vector3.up);
                rot = Quaternion.Slerp(m_BaseRot, toTarget, lookAtWeight);
            }
            float yaw = Mathf.Sin(m_T * w * 0.8f + 2f) * yawAmplitude + m_Parallax.x * mouseParallax;
            float pitch = Mathf.Sin(m_T * w * 1.3f) * pitchAmplitude - m_Parallax.y * mouseParallax * 0.6f;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f) * rot * Quaternion.Euler(pitch, 0f, Mathf.Sin(m_T * w * 0.5f) * 0.4f);
        }
    }
}
