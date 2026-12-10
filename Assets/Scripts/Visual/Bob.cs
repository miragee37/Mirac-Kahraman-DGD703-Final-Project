// Küçük görsel animasyon bileşeni (sadece görsel, ağ senkronu gerektirmez).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Yukarı-aşağı süzülme (hayalet, eşya, kuş, yüzen şişe).</summary>
    public class Bob : MonoBehaviour
    {
        [Tooltip("Süzülme yüksekliği (m)")]
        [SerializeField] float height = 0.12f;
        [Tooltip("Süzülme hızı (Hz)")]
        [SerializeField] float frequency = 0.5f;
        [Tooltip("Opsiyonel Y dönme hızı (derece/sn)")]
        [SerializeField] float spinSpeed = 0f;
        [SerializeField] bool randomPhase = true;
        Vector3 _base;
        float _phase;

        public float Height { get => height; set => height = value; }

        void Awake()
        {
            _base = transform.localPosition;
            _phase = randomPhase ? Random.value * 10f : 0f;
        }

        void Update()
        {
            float t = (Time.time + _phase) * frequency * Mathf.PI * 2f;
            transform.localPosition = _base + new Vector3(0f, Mathf.Sin(t) * height, 0f);
            if (spinSpeed != 0f) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }

}
