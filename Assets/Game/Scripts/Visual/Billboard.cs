// Küçük görsel animasyon bileşeni (sadece görsel, ağ senkronu gerektirmez).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Objeyi kameraya döndürür (isim etiketi, ikon, parıltı kartı).</summary>
    public class Billboard : MonoBehaviour
    {
        [Tooltip("Sadece Y ekseninde dön (dik kal)")]
        [SerializeField] bool yAxisOnly = false;
        [Tooltip("Belirli kamera (boşsa Camera.main)")]
        [SerializeField] Camera targetCamera;
        [Tooltip("Ters çevir (mesh -Z'ye bakıyorsa)")]
        [SerializeField] bool flip = false;

        void LateUpdate()
        {
            var cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) return;
            Vector3 dir = transform.position - cam.transform.position;
            if (yAxisOnly) dir.y = 0f;
            if (dir.sqrMagnitude < 1e-6f) return;
            if (flip) dir = -dir;
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        }
    }

}
