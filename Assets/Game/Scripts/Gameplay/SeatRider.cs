// [M4] Binilen kurulum koltuğu — SAHİP tarafı (yerel oyuncuya çalışma anında eklenir; oyuncu prefab'ı değişmez). Yokuş kızağı kullanır.
// Sunucu bir IRideHost'ta bu oyuncuya koltuk yazınca oyuncu kinematik olur ve her karede koltuğa yerleşir (bakış serbest).
// [Boşluk] = host.RequestLeave(). Host EjectLocal(vel) çağırırsa (RPC ile) koltuktan çözülür ve savrulur (Knockdown); koltuk ağdan
// silinene dek o host yok sayılır (gecikmeli ağ değeri oyuncuyu geri oturtmasın). Koltuk silinip normal inişte DismountPos'a iner.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using UnityEngine;

namespace Fener.Gameplay
{
    public interface IRideHost
    {
        bool TryGetSeat(ulong clientId, out Vector3 feet, out Quaternion rot);
        void RequestLeave();
        Vector3 DismountPos { get; }
    }

    public class SeatRider : MonoBehaviour
    {
        static readonly List<IRideHost> s_Hosts = new List<IRideHost>();
        public static void Register(IRideHost h) { if (h != null && !s_Hosts.Contains(h)) s_Hosts.Add(h); }
        public static void Unregister(IRideHost h) { s_Hosts.Remove(h); }
        public static SeatRider Local { get; private set; }

        PlayerController m_P;
        IRideHost m_Host, m_Ignore;
        bool m_Locked;
        RigidbodyInterpolation m_Interp;

        public bool IsRiding => m_Locked;

        public static SeatRider Ensure(PlayerController p)
        {
            if (p == null || !p.IsSpawned || !p.IsOwner) return null;
            if (Local != null && Local.m_P == p) return Local;
            var r = p.GetComponent<SeatRider>();
            if (r == null) r = p.gameObject.AddComponent<SeatRider>();
            r.m_P = p; Local = r;
            return r;
        }

        void Awake() { m_P = GetComponent<PlayerController>(); }
        void OnDestroy() { if (Local == this) Local = null; }
        void OnDisable() { if (m_Locked) Unlock(); m_Host = null; }

        void Lock()
        {
            var rb = m_P.Body;
            if (m_P.Ragdoll != null && m_P.Ragdoll.IsDown) m_P.Ragdoll.ForceRecover();
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            m_Interp = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
            m_P.ExternalControl = true;
            m_Locked = true;
        }

        void Unlock()
        {
            var rb = m_P.Body;
            rb.isKinematic = false;
            rb.interpolation = m_Interp == RigidbodyInterpolation.None ? RigidbodyInterpolation.Interpolate : m_Interp;
            m_P.ExternalControl = false;
            m_Locked = false;
        }

        /// <summary>Host'tan (RPC, sahipte): koltuktan fırlat.</summary>
        public void EjectLocal(IRideHost host, Vector3 vel)
        {
            if (m_Locked) Unlock();
            m_Ignore = host; m_Host = null;
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(vel, 2.2f); else m_P.Body.linearVelocity = vel;
        }

        bool Find(out IRideHost host, out Vector3 feet, out Quaternion rot)
        {
            ulong me = m_P.OwnerClientId;
            for (int i = 0; i < s_Hosts.Count; i++)
            {
                var h = s_Hosts[i];
                if (h == null) continue;
                if (h.TryGetSeat(me, out feet, out rot))
                {
                    if (h == m_Ignore) continue;
                    host = h; return true;
                }
                if (h == m_Ignore) m_Ignore = null; // koltuk ağdan silindi
            }
            host = null; feet = default; rot = default; return false;
        }

        void Update()
        {
            if (m_P == null || !m_P.IsSpawned || !m_P.IsOwner) return;
            IRideHost h = null;
            bool has = !m_P.IsGhost && Find(out h, out _, out _);
            if (has && !m_Locked) { Lock(); m_Host = h; }
            else if (!has && m_Locked)
            {
                var old = m_Host;
                Unlock(); m_Host = null;
                if (old != null && !m_P.IsGhost) m_P.TeleportLocal(old.DismountPos, m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y);
            }
            if (m_Locked && m_Host != null && GameInput.JumpPressed && !InputBlocker.IsBlocked) m_Host.RequestLeave();
            if (m_Locked && m_P.Carry != null && m_P.Carry.IsCarrying && m_P.Carry.HeldItem != null && m_P.Carry.HeldItem.Mass > 20f) m_P.Carry.RequestDrop();
        }

        void FixedUpdate() { Place(); }
        void LateUpdate() { Place(); }

        void Place()
        {
            if (!m_Locked || m_Host == null || m_P == null) return;
            if (!m_Host.TryGetSeat(m_P.OwnerClientId, out var feet, out _)) return;
            m_P.Body.position = feet;
            transform.position = feet;
        }
    }
}
