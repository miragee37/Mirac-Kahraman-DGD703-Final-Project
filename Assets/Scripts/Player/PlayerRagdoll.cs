// "Flop" yere serilme (GDD 3): yengeç, dalga, yüksekten düşme, eşya çarpması → Rigidbody dönüş kilidi açılır, savrulur, sonra ayağa kalkar.
// Sunucu KnockdownServer ile sahibe RPC yollar; sahip fiziği uygular, durum herkese yayınlanır (uzak görünüm kollarını sallar).
using System;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(PlayerController))]
    public class PlayerRagdoll : NetworkBehaviour
    {
        /// <summary>Tüm istemcilerde: bir oyuncu yere serildi.</summary>
        public static event Action<PlayerController> OnAnyKnockedDown;

        [Tooltip("Rastgele dönme kuvveti (savrulma)")]
        [SerializeField] float tumbleTorque = 6f;
        [Tooltip("Ayağa kalkma süresi (sn)")]
        [SerializeField] float getUpDuration = 0.45f;
        [Tooltip("Yere serilince en az bu kadar yukarı savrul (m/sn)")]
        [SerializeField] float minUpwardPop = 1.5f;
        [Tooltip("Yere serilmişken açısal sönüm")]
        [SerializeField] float downAngularDamping = 1.5f;

        readonly NetworkVariable<bool> m_IsDown = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerController m_Controller;
        bool m_LocalDown;
        bool m_Recovering;
        float m_DownTimer, m_Duration, m_RecoverT;
        Quaternion m_RecoverFrom;
        float m_DefaultAngularDamping;

        /// <summary>Yerde mi? (sahipte anlık, diğerlerinde ağdan)</summary>
        public bool IsDown => IsOwner ? m_LocalDown : m_IsDown.Value;
        /// <summary>Yerdeyken geçen süre / toplam (0-1), sahipte.</summary>
        public float DownProgress01 => m_Duration > 0f ? Mathf.Clamp01(m_DownTimer / m_Duration) : 0f;
        public event Action<bool> OnDownChanged;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
        }

        public override void OnNetworkSpawn()
        {
            m_DefaultAngularDamping = m_Controller.Body.angularDamping;
            m_IsDown.OnValueChanged += HandleDownChanged;
        }

        public override void OnNetworkDespawn() { m_IsDown.OnValueChanged -= HandleDownChanged; }

        void HandleDownChanged(bool a, bool b)
        {
            if (IsServer && b && m_Controller.Carry != null) m_Controller.Carry.ReleaseServer(Vector3.zero);
            if (b) OnAnyKnockedDown?.Invoke(m_Controller);
            OnDownChanged?.Invoke(b);
        }

        /// <summary>Yere ser: sahipte doğrudan, sunucuda RPC ile. Diğer istemcilerde etkisiz.</summary>
        public void Knockdown(Vector3 velocityChange, float duration)
        {
            if (IsOwner) KnockdownLocal(velocityChange, duration);
            else if (IsServer) KnockdownServer(velocityChange, duration);
        }

        /// <summary>SUNUCU: oyuncuyu yere ser (elindekini düşürür).</summary>
        public void KnockdownServer(Vector3 velocityChange, float duration)
        {
            if (!IsServer || !IsSpawned || m_Controller.IsGhost) return;
            if (m_Controller.Carry != null) m_Controller.Carry.ReleaseServer(Vector3.zero);
            KnockdownRpc(velocityChange, duration);
        }

        [Rpc(SendTo.Owner)]
        void KnockdownRpc(Vector3 velocityChange, float duration) => KnockdownLocal(velocityChange, duration);

        void KnockdownLocal(Vector3 velocityChange, float duration)
        {
            if (!IsOwner || m_Controller.IsGhost) return;
            if (duration <= 0f) duration = GameBalance.Current.knockdownDuration;
            var rb = m_Controller.Body;
            if (m_LocalDown && !m_Recovering)
            {
                m_Duration = Mathf.Max(m_Duration, m_DownTimer + duration * 0.5f);
                rb.AddForce(velocityChange, ForceMode.VelocityChange);
                return;
            }
            m_LocalDown = true;
            m_Recovering = false;
            m_DownTimer = 0f;
            m_Duration = duration;
            if (IsSpawned) m_IsDown.Value = true;
            if (m_Controller.Carry != null) m_Controller.Carry.RequestDrop();

            rb.constraints = RigidbodyConstraints.None;
            rb.angularDamping = downAngularDamping;
            Vector3 v = velocityChange;
            if (v.y < minUpwardPop) v.y = minUpwardPop;
            rb.AddForce(v, ForceMode.VelocityChange);
            Vector3 axis = Vector3.Cross(Vector3.up, velocityChange.sqrMagnitude > 0.01f ? velocityChange.normalized : transform.forward);
            if (axis.sqrMagnitude < 0.01f) axis = transform.right;
            rb.AddTorque((axis.normalized + UnityEngine.Random.insideUnitSphere * 0.6f) * tumbleTorque, ForceMode.VelocityChange);

            m_Controller.PlayNetSound(Sfx.Ragdoll, transform.position, 1f);
            // [v0.15.2 JUICE] devrilme sarsıntısı (yalnız sahip, yerel; şiddet itme hızına göre)
            Fener.Visual.CameraShake.AddTrauma(Mathf.Clamp(0.35f + velocityChange.magnitude * 0.04f, 0.35f, 0.7f));
            Fener.Visual.CameraShake.Punch(2.5f, UnityEngine.Random.Range(-1.5f, 1.5f));
            LocalProfile.Current.ModifyStats(s => s.ragdolls++, false);
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner || !m_LocalDown) return;
            var rb = m_Controller.Body;
            float dt = Time.deltaTime;
            m_DownTimer += dt;
            if (!m_Recovering)
            {
                bool slow = rb.linearVelocity.magnitude < 1.5f && rb.angularVelocity.magnitude < 3f;
                if (m_DownTimer >= m_Duration && (slow || m_DownTimer > m_Duration + 2.5f))
                {
                    m_Recovering = true;
                    m_RecoverT = 0f;
                    m_RecoverFrom = rb.rotation;
                    rb.angularVelocity = Vector3.zero;
                    rb.constraints = RigidbodyConstraints.FreezeRotation;
                    // Zemine gömülmesin
                    rb.position += Vector3.up * 0.25f;
                }
            }
            else
            {
                m_RecoverT += dt / Mathf.Max(0.05f, getUpDuration);
                Vector3 fwd = FenerUtil.Flat(m_RecoverFrom * Vector3.forward);
                if (fwd.sqrMagnitude < 0.01f) fwd = FenerUtil.Flat(m_RecoverFrom * Vector3.up);
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Quaternion upright = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                rb.MoveRotation(Quaternion.Slerp(m_RecoverFrom, upright, Mathf.SmoothStep(0f, 1f, m_RecoverT)));
                if (m_RecoverT >= 1f) FinishRecover(upright);
            }
        }

        void FinishRecover(Quaternion upright)
        {
            var rb = m_Controller.Body;
            m_LocalDown = false;
            m_Recovering = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.angularDamping = m_DefaultAngularDamping;
            rb.MoveRotation(upright);
            if (m_Controller.Look != null) { m_Controller.Look.SetYaw(upright.eulerAngles.y); }
            if (IsSpawned) m_IsDown.Value = false;
        }

        /// <summary>SAHİP: anında ayağa kalk (ışınlanma / hayalet olma).</summary>
        public void ForceRecover()
        {
            if (!IsOwner || !m_LocalDown) return;
            var rb = m_Controller.Body;
            rb.angularVelocity = Vector3.zero;
            Vector3 fwd = FenerUtil.Flat(transform.forward);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var upright = Quaternion.LookRotation(fwd.normalized, Vector3.up);
            transform.rotation = upright;
            rb.rotation = upright;
            FinishRecover(upright);
        }
    }
}
