// Tokat / İngiliz anahtarı / hayalet itmesi vuruşlarını SUNUCUDA uygulayan ortak yardımcı.
// Hedef: IHittable (düşman) → OnHitServer, oyuncu → kısa yere serilme, fizik eşyası → impulse.
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Items
{
    public static class HitResolver
    {
        /// <summary>SUNUCU: vuruşu uygular. true = bir şeye etki etti.</summary>
        public static bool ApplyServer(GameObject target, HitInfo hit, float playerKnockdownSeconds = 1.2f, bool affectPlayers = true)
        {
            if (target == null) return false;
            bool any = false;

            var hittable = target.GetComponentInParent<IHittable>();
            if (hittable == null) hittable = target.GetComponentInChildren<IHittable>();
            if (hittable != null)
            {
                try { hittable.OnHitServer(hit); } catch (System.Exception e) { Debug.LogException(e); }
                any = true;
            }

            var pc = target.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                if (affectPlayers && !pc.IsGhost && pc.OwnerClientId != hit.attackerClientId)
                {
                    var rag = pc.GetComponent<PlayerRagdoll>();
                    if (rag != null && playerKnockdownSeconds > 0f) rag.KnockdownServer(hit.direction * hit.force + Vector3.up * 1.5f, playerKnockdownSeconds);
                    else pc.PushServer(hit.direction * hit.force * 0.5f);
                    any = true;
                }
                return any;
            }

            var grab = target.GetComponentInParent<Grabbable>();
            if (grab != null)
            {
                grab.MarkHandledServer(); grab.AddImpulseServer(hit.direction * hit.force * Mathf.Max(1f, grab.Mass * 0.25f), hit.point);
                return true;
            }

            var rb = target.GetComponentInParent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.AddForceAtPosition(hit.direction * hit.force, hit.point, ForceMode.Impulse);
                any = true;
            }
            return any;
        }

        /// <summary>NetworkObjectReference'tan hedef GameObject (yoksa null).</summary>
        public static GameObject Resolve(NetworkObjectReference r)
        {
            if (r.TryGet(out NetworkObject no) && no != null) return no.gameObject;
            return null;
        }

        /// <summary>Sunucu tarafı menzil doğrulaması (gecikme payı dahil).</summary>
        public static bool InRange(Vector3 attackerPos, GameObject target, Vector3 hitPoint, float range)
        {
            if (target == null) return false;
            float slack = 2.5f;
            float d1 = Vector3.Distance(attackerPos, hitPoint);
            float d2 = Vector3.Distance(hitPoint, target.transform.position);
            return d1 <= range + slack && d2 <= 4f;
        }
    }
}
