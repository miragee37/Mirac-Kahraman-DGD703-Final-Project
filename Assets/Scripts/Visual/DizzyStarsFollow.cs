// Split from ParticlePresets.cs (one type per file).
using UnityEngine;

namespace Fener.Visual
{
    /// <summary>[TELGRAF+OMUZ] Yıldızcıkları hedefin baş hizasında tutar, süre dolunca siler.</summary>
    public class DizzyStarsFollow : MonoBehaviour
    {
        public Transform target; public float height = 1.95f, until;
        void LateUpdate()
        {
            if (target == null || Time.time > until) { Destroy(gameObject); return; }
            transform.SetPositionAndRotation(target.position + Vector3.up * height, Quaternion.identity);
        }
    }
}
