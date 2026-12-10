// Küçük görsel animasyon bileşeni (sadece görsel, ağ senkronu gerektirmez).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>Sabit eksende sürekli dönme (dişli, pervane, mercek).</summary>
    public class RotateSpin : MonoBehaviour
    {
        [Tooltip("Dönme ekseni (yerel)")]
        [SerializeField] Vector3 axis = Vector3.up;
        [Tooltip("Hız (derece/sn)")]
        [SerializeField] float speed = 45f;
        public float Speed { get => speed; set => speed = value; }
        public Vector3 Axis { get => axis; set => axis = value; }

        void Update() => transform.Rotate(axis, speed * Time.deltaTime, Space.Self);
    }

}
