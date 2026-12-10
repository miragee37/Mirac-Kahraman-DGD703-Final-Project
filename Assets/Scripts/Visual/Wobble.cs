// Küçük görsel animasyon bileşeni (sadece görsel, ağ senkronu gerektirmez).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Başlangıç rotasyonu etrafında sinüs sallanma (tabela, fener, kayık, bitki).</summary>
    public class Wobble : MonoBehaviour
    {
        [Tooltip("Her eksende sallanma açısı (derece)")]
        [SerializeField] Vector3 amplitude = new Vector3(0f, 0f, 4f);
        [Tooltip("Sallanma hızı (Hz)")]
        [SerializeField] float frequency = 0.6f;
        [Tooltip("Rastgele faz (objeler senkron sallanmasın)")]
        [SerializeField] bool randomPhase = true;
        Quaternion _base;
        float _phase;

        public Vector3 Amplitude { get => amplitude; set => amplitude = value; }
        public float Frequency { get => frequency; set => frequency = value; }

        void Awake()
        {
            _base = transform.localRotation;
            _phase = randomPhase ? Random.value * 10f : 0f;
        }

        void Update()
        {
            float t = (Time.time + _phase) * frequency * Mathf.PI * 2f;
            var e = new Vector3(Mathf.Sin(t) * amplitude.x, Mathf.Sin(t * 0.83f + 1.1f) * amplitude.y, Mathf.Sin(t * 1.13f + 2.3f) * amplitude.z);
            transform.localRotation = _base * Quaternion.Euler(e);
        }
    }

}
