// Güvenli bölge (kulübe içi, kule içi): Sis Hortlakları giremez ve hedef almaz; el fenerleri burada şarj olur.
// Kutu/küre/kapsül tetik collider'ı ile ya da collider yoksa yarıçap ile çalışır. Ağ gerektirmez (her istemcide aynı).
using System.Collections.Generic;
using Fener.Items;
using Fener.Core;
using UnityEngine;

namespace Fener.Gameplay
{
    public class SafeZone : MonoBehaviour
    {
        static readonly List<SafeZone> s_All = new List<SafeZone>();
        public static IReadOnlyList<SafeZone> All => s_All;

        [Tooltip("Bölge hacmi (isTrigger önerilir). Boşsa bu nesnedeki collider, o da yoksa yarıçap kullanılır.")]
        [SerializeField] Collider volume;
        [Tooltip("Collider yoksa küre yarıçapı (m)")]
        [SerializeField] float fallbackRadius = 4f;
        [Tooltip("Hortlaklar bu bölgeye giremez / içerdekini yakalayamaz")]
        [SerializeField] bool blocksWraiths = true;
        [Tooltip("El fenerleri burada şarj olur")]
        [SerializeField] bool chargesLanterns = true;
        [Tooltip("Bölgenin Türkçe adı (ipucu / hedef yazıları için, ör. \"Kulübe\")")]
        [SerializeField] string zoneName = "Kulübe";

        public bool BlocksWraiths => blocksWraiths;
        public bool ChargesLanterns => chargesLanterns;
        public string ZoneName => Loc.Name(zoneName);
        public Collider Volume => volume;

        void Awake()
        {
            if (volume == null) volume = GetComponent<Collider>();
            if (volume != null) volume.isTrigger = true;
        }

        void OnEnable()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            Lantern.ChargeZoneQuery = IsChargePoint;
        }

        void OnDisable() { s_All.Remove(this); }

        /// <summary>Test/kurulum: hacmi koddan ata.</summary>
        public void Configure(Collider col, float radius, bool wraithBlock, bool charge, string name)
        {
            volume = col; fallbackRadius = radius; blocksWraiths = wraithBlock; chargesLanterns = charge; zoneName = name;
            if (volume != null) volume.isTrigger = true;
        }

        public bool Contains(Vector3 p)
        {
            if (volume != null && volume.enabled)
            {
                if (!volume.bounds.Contains(p)) return false;
                if (volume is BoxCollider || volume is SphereCollider || volume is CapsuleCollider || (volume is MeshCollider mc && mc.convex))
                    return (volume.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
                return true;
            }
            return (p - transform.position).sqrMagnitude <= fallbackRadius * fallbackRadius;
        }

        /// <summary>Nokta herhangi bir hortlak-geçirmez güvenli bölgede mi?</summary>
        public static bool IsSafeFromWraiths(Vector3 p)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                var z = s_All[i];
                if (z != null && z.blocksWraiths && z.Contains(p)) return true;
            }
            return false;
        }

        /// <summary>Nokta herhangi bir güvenli bölgede mi? (zone = bulunan bölge)</summary>
        public static bool IsInAny(Vector3 p, out SafeZone zone)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                var z = s_All[i];
                if (z != null && z.Contains(p)) { zone = z; return true; }
            }
            zone = null;
            return false;
        }

        /// <summary>Lantern.ChargeZoneQuery: el feneri şarj noktası mı?</summary>
        public static bool IsChargePoint(Vector3 p)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                var z = s_All[i];
                if (z != null && z.chargesLanterns && z.Contains(p)) return true;
            }
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.25f);
            var c = volume != null ? volume : GetComponent<Collider>();
            if (c != null) Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
            else Gizmos.DrawWireSphere(transform.position, fallbackRadius);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
