// Kaygan bölge (ör. boru sızıntısının yerde bıraktığı yakıt birikintisi): içindeki oyuncular kayar.
// PlayerController.SlipperyQuery üzerinden sorgulanır (GameplayModifiers.SlipperyQuery). Etkin/edilgin hali tüm istemcilerde aynı olmalı.
using System.Collections.Generic;
using UnityEngine;

namespace Fener.Gameplay
{
    public class SlipperyZone : MonoBehaviour
    {
        static readonly List<SlipperyZone> s_All = new List<SlipperyZone>();
        public static IReadOnlyList<SlipperyZone> All => s_All;

        [Tooltip("Birikinti yarıçapı (m), yatay")]
        [SerializeField] float radius = 2.4f;
        [Tooltip("Birikintinin üstündeki/altındaki etki yüksekliği (m)")]
        [SerializeField] float heightTolerance = 1.2f;

        public float Radius { get => radius; set => radius = Mathf.Max(0.1f, value); }

        void OnEnable() { if (!s_All.Contains(this)) s_All.Add(this); }
        void OnDisable() { s_All.Remove(this); }

        public bool Contains(Vector3 p)
        {
            Vector3 c = transform.position;
            float dy = p.y - c.y;
            if (dy < -heightTolerance * 0.5f || dy > heightTolerance) return false;
            float dx = p.x - c.x, dz = p.z - c.z;
            return dx * dx + dz * dz <= radius * radius;
        }

        public static bool AnyContains(Vector3 p)
        {
            for (int i = 0; i < s_All.Count; i++)
                if (s_All[i] != null && s_All[i].Contains(p)) return true;
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.9f, 0.7f, 0.1f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
