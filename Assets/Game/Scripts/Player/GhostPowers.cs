// Hayalet güçleri (GDD 3): İt (LMB, 8 sn), BÖ! (RMB, 15 sn; küçük düşmanları kaçırır, hortlağı dondurur), İşaret (Q, herkes görür).
// Hayalet sayısı ≥2 iken bekleme süreleri yarıya iner. Sunucu doğrular; AI GhostPowers.OnBoo'ya, UI PingSystem.OnPing'e abone olur.
using System;
using Fener.Core;
using Fener.Items;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    /// <summary>Ağ üzerinden yayınlanan dünya işaretleri. UI agent OnPing ile ikon çizer.</summary>
    public static class PingSystem
    {
        /// <summary>Tüm istemcilerde: (dünya konumu, gönderen clientId).</summary>
        public static event Action<Vector3, ulong> OnPing;
        internal static void Raise(Vector3 pos, ulong from) { try { OnPing?.Invoke(pos, from); } catch (Exception e) { Debug.LogException(e); } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnPing = null; }
    }

    [RequireComponent(typeof(PlayerController))]
    public class GhostPowers : NetworkBehaviour
    {
        /// <summary>SUNUCUDA: (konum, yarıçap) BÖ! yapıldı. AI (martı, yengeç, hortlak) abone olur.</summary>
        public static event Action<Vector3, float> OnBoo;
        /// <summary>Tüm istemcilerde: (hayalet, konum) BÖ! efekti.</summary>
        public static event Action<PlayerController, Vector3> OnBooFx;
        /// <summary>Tüm istemcilerde: (hayalet, hedef nokta) itme efekti.</summary>
        public static event Action<PlayerController, Vector3> OnPushFx;

        [Tooltip("Canlı oyuncular da işaret (Q) koyabilsin mi?")]
        [SerializeField] bool allowPingWhenAlive = true;
        [Tooltip("İşaret raycast menzili (m)")]
        [SerializeField] float pingRange = 120f;
        [Tooltip("İtme kalınlığı (m)")]
        [SerializeField] float pushCastRadius = 0.5f;

        PlayerController m_Controller;
        float m_PushReadyLocal, m_BooReadyLocal, m_PingReadyLocal;
        float m_PushReadyServer, m_BooReadyServer, m_PingReadyServer;

        public float PushCooldown => GameBalance.Current.ghostPushCooldown * CooldownScale;
        public float BooCooldown => GameBalance.Current.ghostBooCooldown * CooldownScale;
        /// <summary>Hayalet sayısı eşiği geçince 0.5.</summary>
        public static float CooldownScale => PlayerLife.GhostCount >= GameBalance.Current.ghostCooldownHalveAt ? 0.5f : 1f;
        /// <summary>HUD: kalan bekleme (sn).</summary>
        public float PushCooldownRemaining => Mathf.Max(0f, m_PushReadyLocal - Time.time);
        public float BooCooldownRemaining => Mathf.Max(0f, m_BooReadyLocal - Time.time);
        public float PushCooldown01 => PushCooldown > 0f ? PushCooldownRemaining / PushCooldown : 0f;
        public float BooCooldown01 => BooCooldown > 0f ? BooCooldownRemaining / BooCooldown : 0f;

        void Awake() { m_Controller = GetComponent<PlayerController>(); }

        void Update()
        {
            if (!IsSpawned || !IsOwner || InputBlocker.IsBlocked) return;
            bool ghost = m_Controller.IsGhost;

            if (GameInput.PingPressed && (ghost || allowPingWhenAlive) && Time.time >= m_PingReadyLocal)
            {
                m_PingReadyLocal = Time.time + GameBalance.Current.pingCooldown;
                Vector3 o = m_Controller.Look != null ? m_Controller.Look.LookOrigin : transform.position + Vector3.up;
                Vector3 d = m_Controller.Look != null ? m_Controller.Look.LookDirection : transform.forward;
                Vector3 p = o + d * 25f;
                if (m_Controller.RaycastFromEyes(pingRange, out var hit, 0f, ~((1 << Layers.Ghost) | (1 << Layers.IgnoreRaycast)))) p = hit.point;
                PingRpc(p);
            }

            if (!ghost) return;

            if (GameInput.PrimaryPressed && Time.time >= m_PushReadyLocal)
            {
                m_PushReadyLocal = Time.time + PushCooldown;
                Vector3 o = m_Controller.Look.LookOrigin, d = m_Controller.Look.LookDirection;
                PushRpc(o, d);
            }
            if (GameInput.SecondaryPressed && Time.time >= m_BooReadyLocal)
            {
                m_BooReadyLocal = Time.time + BooCooldown;
                BooRpc();
            }
        }

        [Rpc(SendTo.Server)]
        void PingRpc(Vector3 point, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            if (!m_Controller.IsGhost && !allowPingWhenAlive) return;
            if (Time.time < m_PingReadyServer) return;
            m_PingReadyServer = Time.time + GameBalance.Current.pingCooldown * 0.8f;
            if ((point - transform.position).sqrMagnitude > (pingRange + 10f) * (pingRange + 10f)) return;
            PingBroadcastRpc(point);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PingBroadcastRpc(Vector3 point)
        {
            Sfx.Play(Sfx.Ping, point, 0.8f);
            PingSystem.Raise(point, OwnerClientId);
        }

        [Rpc(SendTo.Server)]
        void PushRpc(Vector3 origin, Vector3 dir, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || !m_Controller.IsGhost) return;
            if (Time.time < m_PushReadyServer) return;
            m_PushReadyServer = Time.time + PushCooldown * 0.9f;
            var b = GameBalance.Current;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : transform.forward;
            Vector3 head = transform.position + Vector3.up * m_Controller.EyeHeight;
            if ((origin - head).sqrMagnitude > 9f) origin = head;

            // Önündeki fizik eşyası / düşman
            int mask = (1 << Layers.Item) | (1 << Layers.Enemy) | (1 << Layers.Default) | (1 << Layers.Interactable);
            Vector3 fxPoint = origin + dir * b.ghostPushRange;
            var hits = Physics.SphereCastAll(origin, pushCastRadius, dir, b.ghostPushRange, mask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.transform.IsChildOf(transform)) continue;
                var go = h.collider.gameObject;
                var info = new HitInfo { point = h.point, direction = dir, force = b.ghostPushImpulse, attackerClientId = OwnerClientId, kind = HitKind.GhostPush };
                bool affected;
                var grab = go.GetComponentInParent<Grabbable>();
                if (grab != null) { grab.MarkHandledServer(); grab.AddImpulseServer((dir + Vector3.up * 0.3f).normalized * b.ghostPushImpulse * Mathf.Clamp(grab.Mass * 0.35f, 1f, 8f), h.point); affected = true; }
                else affected = HitResolver.ApplyServer(go, info, 0f, false);
                if (affected) { fxPoint = h.point; break; }
                if (h.collider.attachedRigidbody == null) { fxPoint = h.point; break; } // duvar
            }
            Sfx.PlayNet(Sfx.GhostPush, fxPoint);
            PushFxRpc(fxPoint);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PushFxRpc(Vector3 point) => OnPushFx?.Invoke(m_Controller, point);

        [Rpc(SendTo.Server)]
        void BooRpc(RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId || !m_Controller.IsGhost) return;
            if (Time.time < m_BooReadyServer) return;
            m_BooReadyServer = Time.time + BooCooldown * 0.9f;
            Vector3 p = transform.position;
            float r = GameBalance.Current.ghostBooRadius;
            try { OnBoo?.Invoke(p, r); } catch (Exception e) { Debug.LogException(e); }
            Sfx.PlayNet(Sfx.GhostBoo, p);
            BooFxRpc(p);
            BooStatRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BooFxRpc(Vector3 p) => OnBooFx?.Invoke(m_Controller, p);

        [Rpc(SendTo.Owner)]
        void BooStatRpc() => LocalProfile.Current.ModifyStats(s => s.ghostBoos++, false);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnBoo = null; OnBooFx = null; OnPushFx = null; }
    }
}
