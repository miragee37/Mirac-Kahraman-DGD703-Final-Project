// İngiliz Anahtarı (GDD 3 Aletler): LMB ile vur (yengeç/martı/eşya itme, IHittable), boru sızıntısını hızlı tamir eder.
// Gameplay sızıntı tamiri için PlayerInventory.HasEquipped<Wrench>() kontrol eder.
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Items
{
    public class Wrench : ToolItem
    {
        [Header("İngiliz Anahtarı")]
        [Tooltip("Sallanma animasyonu süresi (sn)")]
        [SerializeField] float swingDuration = 0.28f;
        [Tooltip("Sallanma açısı (derece)")]
        [SerializeField] float swingAngle = 70f;

        float m_SwingT = 1f;
        float m_LastUse = -10f;

        public override ToolType Type => ToolType.Wrench;
        public override string UseHint => Loc.T("it.wrenchUse");

        protected override void Awake()
        {
            base.Awake();
            if (string.IsNullOrEmpty(displayName) || displayName == "Alet") displayName = "İngiliz Anahtarı";
        }

        protected override void LateUpdate()
        {
            if (m_SwingT < 1f) m_SwingT = Mathf.Min(1f, m_SwingT + Time.deltaTime / Mathf.Max(0.05f, swingDuration));
            base.LateUpdate();
        }

        protected override void GetHeldPose(Transform anchor, PlayerController holder, bool onBelt, out Vector3 pos, out Quaternion rot)
        {
            base.GetHeldPose(anchor, holder, onBelt, out pos, out rot);
            if (!onBelt && m_SwingT < 1f)
            {
                float s = Mathf.Sin(m_SwingT * Mathf.PI);
                rot = rot * Quaternion.Euler(swingAngle * s, 0f, -swingAngle * 0.3f * s);
                pos += anchor.forward * 0.15f * s;
            }
        }

        protected override void OnUsePrimaryOwner(PlayerController owner)
        {
            var b = GameBalance.Current;
            if (Time.time - m_LastUse < b.wrenchCooldown) return;
            m_LastUse = Time.time;
            m_SwingT = 0f;
            var look = owner.Look;
            Vector3 origin = look != null ? look.LookOrigin : owner.transform.position + Vector3.up * 1.5f;
            Vector3 dir = look != null ? look.LookDirection : owner.transform.forward;
            GameObject target = null; Vector3 point = origin + dir * b.wrenchRange;
            if (owner.RaycastFromEyes(b.wrenchRange, out RaycastHit hit, 0.15f))
            {
                target = hit.collider.gameObject; point = hit.point;
                if (hit.collider.GetComponentInParent<Unity.Netcode.NetworkObject>() == null)
                    Sfx.Play(Sfx.WrenchHit, point, 0.7f); // statik yüzey: sadece yerel ses
            }
            SendUse(0, origin, dir, target, point);
        }

        protected override void OnUseServer(PlayerController holder, byte action, Vector3 origin, Vector3 direction, GameObject target, Vector3 point)
        {
            BroadcastUseFx(0);
            if (target == null) return;
            var b = GameBalance.Current;
            if (!HitResolver.InRange(holder.transform.position + Vector3.up * 1.2f, target, point, b.wrenchRange)) return;
            var info = new HitInfo { point = point, direction = direction, force = b.wrenchImpulse, attackerClientId = holder.OwnerClientId, kind = HitKind.Wrench };
            if (HitResolver.ApplyServer(target, info, 1.2f)) Sfx.PlayNet(Sfx.WrenchHit, point);
        }

        protected override void OnUseFx(byte action) { m_SwingT = 0f; }
    }
}
