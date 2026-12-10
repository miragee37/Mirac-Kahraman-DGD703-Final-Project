// Emote'lar (Z el salla, X işaret et, C dans) ağ üzerinden tetiklenir; basit gövde/kafa/el/ağız transform'larına prosedürel animasyon.
// Ayrıca yürüme sallanması/zıplaması, taşıma pozu, yere serilince kol çırpma, tokat ve sesle ağız açılması (tüm istemcilerde yerel).
using System;
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    public enum EmoteType : byte { None = 0, Wave = 1, Point = 2, Dance = 3, Salute = 4, Shrug = 5, Clap = 6 } // [İFADE ÇARKI] 4-6 yalnız çarktan

    [RequireComponent(typeof(PlayerController))]
    [DefaultExecutionOrder(100)]
    public class PlayerEmotes : NetworkBehaviour
    {
        /// <summary>Tüm istemcilerde: (oyuncu, emote).</summary>
        public static event Action<PlayerController, EmoteType> OnEmote;

        [Header("Transformlar (builder atar)")]
        [Tooltip("Gövde (sallanma/eğilme uygulanır)")] [SerializeField] Transform body;
        [Tooltip("Kafa (bakış eğimi uygulanır)")] [SerializeField] Transform head;
        [Tooltip("Sol el / eldiven")] [SerializeField] Transform leftHand;
        [Tooltip("Sağ el / eldiven")] [SerializeField] Transform rightHand;
        [Tooltip("Ağız (sesle Y ölçeği büyür)")] [SerializeField] Transform mouth;

        [Header("Ayarlar")]
        [Tooltip("El sallama süresi (sn)")] [SerializeField] float waveDuration = 2.2f;
        [Tooltip("İşaret etme süresi (sn)")] [SerializeField] float pointDuration = 2.0f;
        [Tooltip("Dans süresi (sn)")] [SerializeField] float danceDuration = 4.5f;
        [Tooltip("Selam (asker selamı) süresi (sn)")] [SerializeField] float saluteDuration = 1.8f;
        [Tooltip("Omuz silkme (bilmem) süresi (sn)")] [SerializeField] float shrugDuration = 1.5f;
        [Tooltip("Alkış süresi (sn)")] [SerializeField] float clapDuration = 2.2f;
        [Tooltip("Yürüme sallanma şiddeti")] [SerializeField] float walkWobble = 1f;
        [Tooltip("Ağız açılma çarpanı")] [SerializeField] float mouthOpenScale = 3.5f;
        [Tooltip("Kafanın bakış eğimini takip oranı")] [Range(0f, 1f)] [SerializeField] float headPitchFollow = 0.6f;

        /// <summary>[v0.15.1] Sağ el (HeldItemView eldeki eşyayı buna bağlar; 3. şahıs).</summary>
        public Transform RightHand => rightHand;

        PlayerController m_Controller;
        Vector3 m_BodyPos, m_LHPos, m_RHPos, m_MouthScale, m_HeadPos;
        Quaternion m_BodyRot, m_HeadRot, m_LHRot, m_RHRot;
        EmoteType m_Current;
        float m_EmoteTime, m_EmoteDuration;
        float m_WalkPhase;
        float m_SlapT = 1f;
        int m_ClapBeat = -1;
        float m_LastEmoteSent = -10f;
        float m_Mouth;
        Fener.Voice.VoicePlayback m_Playback;
        Fener.Voice.VoiceCapture m_Capture;

        public EmoteType CurrentEmote => m_Current;
        /// <summary>[İFADE KAMERASI] Her yeni emote'ta artar; geçen süre / toplam süre (sn).</summary>
        public int EmoteSerial { get; private set; }
        public float EmoteElapsed => m_EmoteTime;
        public float EmoteDuration => m_EmoteDuration;

        // [B05-6] özçekimde kafa/gözler selfie kamerasına döner (sahip yazar, herkes görür). x = yaw, y = pitch (derece, gövdeye göre); z = 1 açık
        readonly NetworkVariable<Vector3> m_SelfieLook = new NetworkVariable<Vector3>(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        float m_SelfieSendT; Vector3 m_SelfieLast; float m_SelfieBlend;
        Transform m_FootL, m_FootR; Vector3 m_FootLPos, m_FootRPos; // [B05-5] oturma pozu

        /// <summary>SAHİP: özçekim kamerasının dünya konumu (null = kapalı). PhotoMode her kare çağırır.</summary>
        public void SetSelfieTargetOwner(Vector3? camWorld)
        {
            if (!IsSpawned || !IsOwner) return;
            Vector3 v = Vector3.zero;
            if (camWorld.HasValue)
            {
                Vector3 from = head != null ? head.position : transform.position + Vector3.up * 1.5f;
                Vector3 d = Quaternion.Inverse(transform.rotation) * (camWorld.Value - from);
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                v = new Vector3(Mathf.Clamp(yaw, -55f, 55f), Mathf.Clamp(pitch, -35f, 30f), 1f);
            }
            bool change = (v.z > 0.5f) != (m_SelfieLast.z > 0.5f) || (Time.unscaledTime > m_SelfieSendT && (v - m_SelfieLast).sqrMagnitude > 4f);
            if (!change) return;
            m_SelfieSendT = Time.unscaledTime + 0.1f; m_SelfieLast = v;
            m_SelfieLook.Value = v;
        }
        /// <summary>0-1 ağız açıklığı (ses seviyesi).</summary>
        public float MouthLevel => m_Mouth;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            if (GetComponent<EmoteCamera>() == null) gameObject.AddComponent<EmoteCamera>(); // [İFADE KAMERASI] yalnız sahipte çalışır
            m_Playback = GetComponentInChildren<Fener.Voice.VoicePlayback>(true);
            m_Capture = GetComponentInChildren<Fener.Voice.VoiceCapture>(true);
            if (body) { m_BodyPos = body.localPosition; m_BodyRot = body.localRotation; }
            if (head) { m_HeadPos = head.localPosition; m_HeadRot = head.localRotation; }
            if (leftHand) { m_LHPos = leftHand.localPosition; m_LHRot = leftHand.localRotation; }
            if (rightHand) { m_RHPos = rightHand.localPosition; m_RHRot = rightHand.localRotation; }
            if (mouth) m_MouthScale = mouth.localScale;
            var visRoot = head != null ? head.parent : null;
            if (visRoot != null)
            {
                m_FootL = visRoot.Find("FootL"); m_FootR = visRoot.Find("FootR");
                if (m_FootL) m_FootLPos = m_FootL.localPosition;
                if (m_FootR) m_FootRPos = m_FootR.localPosition;
            }
        }

        void Update()
        {
            if (!IsSpawned || !IsOwner || InputBlocker.IsBlocked || m_Controller.IsGhost) return;
            if (GameInput.EmoteWavePressed) RequestEmote(EmoteType.Wave);
            else if (GameInput.EmotePointPressed) RequestEmote(EmoteType.Point);
            else if (GameInput.EmoteDancePressed) RequestEmote(EmoteType.Dance);
        }

        /// <summary>SAHİP: emote başlat (herkeste oynar).</summary>
        public void RequestEmote(EmoteType e)
        {
            if (!IsOwner || !IsSpawned || e == EmoteType.None) return;
            if (Time.time - m_LastEmoteSent < 0.4f) return;
            m_LastEmoteSent = Time.time;
            EmoteRpc((byte)e);
        }

        [Rpc(SendTo.Everyone)]
        void EmoteRpc(byte e)
        {
            var t = (EmoteType)e;
            if (t == EmoteType.None || t > EmoteType.Clap) return;
            StartEmote(t);
            if (t == EmoteType.Wave) Sfx.Play(Sfx.EmoteWave, transform.position + Vector3.up * 1.5f, IsOwner ? 0.5f : 0.8f);
            OnEmote?.Invoke(m_Controller, t);
        }

        void StartEmote(EmoteType t)
        {
            m_Current = t;
            m_EmoteTime = 0f;
            m_EmoteDuration = DurationOf(t);
            EmoteSerial++;
        }

        float DurationOf(EmoteType t)
        {
            switch (t)
            {
                case EmoteType.Wave: return waveDuration;
                case EmoteType.Point: return pointDuration;
                case EmoteType.Salute: return saluteDuration;
                case EmoteType.Shrug: return shrugDuration;
                case EmoteType.Clap: return clapDuration;
                default: return danceDuration;
            }
        }

        /// <summary>Emote zarfı: başta "inSec" içinde 0→1, sonda "outSec" içinde 1→0 (yumuşak).</summary>
        float Env(float inSec, float outSec)
        {
            float a = Mathf.Min(m_EmoteTime / Mathf.Max(0.01f, inSec), (m_EmoteDuration - m_EmoteTime) / Mathf.Max(0.01f, outSec));
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a));
        }

        /// <summary>Yerel tokat el animasyonu.</summary>
        public void PlaySlapLocal() { m_SlapT = 0f; }

        void LateUpdate()
        {
            if (!IsSpawned) return;
            float dt = Time.deltaTime;
            if (m_Current != EmoteType.None)
            {
                m_EmoteTime += dt;
                bool moving = m_Controller.PlanarSpeed > 1.5f;
                if (m_EmoteTime >= m_EmoteDuration || (moving && m_Current == EmoteType.Dance) || m_Controller.IsGhost) m_Current = EmoteType.None;
            }
            if (m_SlapT < 1f) m_SlapT = Mathf.Min(1f, m_SlapT + dt / 0.25f);
            // [İFADE ÇARKI] alkış: eller her buluştuğunda kısa şap (yerel, hafif)
            if (m_Current == EmoteType.Clap)
            {
                int beat = Mathf.FloorToInt(m_EmoteTime * 11f / Mathf.PI);
                if (beat != m_ClapBeat && m_EmoteTime > 0.2f && m_EmoteTime < m_EmoteDuration - 0.2f)
                    Sfx.Play(Sfx.Slap, transform.position + Vector3.up * 1.3f, IsOwner ? 0.18f : 0.3f);
                m_ClapBeat = beat;
            }
            else m_ClapBeat = -1;

            var rag = m_Controller.Ragdoll;
            bool down = rag != null && rag.IsDown;
            bool carrying = m_Controller.Carry != null && m_Controller.Carry.IsCarrying;
            float speed = m_Controller.PlanarSpeed;
            float walk01 = Mathf.Clamp01(speed / Mathf.Max(0.1f, GameBalance.Current.walkSpeed)) * walkWobble;
            if (m_Controller.IsGrounded) m_WalkPhase += dt * Mathf.Lerp(0f, 9f, Mathf.Clamp01(speed / 6f) + 0.15f) * (speed > 0.3f ? 1f : 0f);
            float s = Mathf.Sin(m_WalkPhase), c = Mathf.Cos(m_WalkPhase);
            float t = Time.time;
            bool seated = m_Controller.IsSeated && !m_Controller.IsGhost && !down; // [B05-5]
            var sl = m_SelfieLook.Value;
            m_SelfieBlend = Mathf.MoveTowards(m_SelfieBlend, sl.z > 0.5f ? 1f : 0f, dt * 4f);

            // Gövde
            if (body)
            {
                Vector3 pos = m_BodyPos;
                Quaternion rot = m_BodyRot;
                if (m_Controller.IsGrounded) pos.y += Mathf.Abs(s) * 0.06f * walk01;
                rot *= Quaternion.Euler(walk01 * 4f, 0f, s * 5f * walk01);
                if (m_Controller.IsCrouching) pos.y -= 0.25f;
                if (seated) { rot *= Quaternion.Euler(-6f, 0f, 0f); pos.z -= 0.06f; } // [B05-5] sırt hafif geride, kalça oturakta
                if (m_Current == EmoteType.Shrug) pos.y += Env(0.12f, 0.35f) * 0.05f; // omuzlar kalkar
                if (m_Current == EmoteType.Salute) rot *= Quaternion.Euler(-4f * Env(0.1f, 0.3f), 0f, 0f); // hazır ol: göğüs dik
                if (m_Current == EmoteType.Dance)
                {
                    float k = m_EmoteTime * 7f;
                    pos.y += Mathf.Abs(Mathf.Sin(k)) * 0.12f;
                    rot *= Quaternion.Euler(0f, Mathf.Sin(k * 0.5f) * 35f, Mathf.Sin(k) * 10f);
                }
                body.localPosition = Vector3.Lerp(body.localPosition, pos, 1f - Mathf.Exp(-20f * dt));
                body.localRotation = Quaternion.Slerp(body.localRotation, rot, 1f - Mathf.Exp(-18f * dt));
            }

            // Kafa
            if (head)
            {
                float pitch = m_Controller.Look != null ? m_Controller.Look.Pitch * headPitchFollow : 0f;
                Quaternion hr = m_HeadRot * Quaternion.Euler(pitch, 0f, 0f);
                if (m_SelfieBlend > 0.001f) hr = Quaternion.Slerp(hr, m_HeadRot * Quaternion.Euler(sl.y, sl.x, 0f), m_SelfieBlend); // [B05-6]
                if (m_Current == EmoteType.Dance) hr *= Quaternion.Euler(0f, 0f, Mathf.Sin(m_EmoteTime * 7f) * 12f);
                if (m_Current == EmoteType.Shrug) hr *= Quaternion.Euler(0f, 0f, 14f * Env(0.15f, 0.35f));
                if (m_Current == EmoteType.Clap) hr *= Quaternion.Euler(Mathf.Abs(Mathf.Sin(m_EmoteTime * 11f)) * 5f, 0f, 0f);
                if (down) hr *= Quaternion.Euler(Mathf.Sin(t * 13f) * 15f, Mathf.Sin(t * 9f) * 20f, 0f);
                head.localRotation = Quaternion.Slerp(head.localRotation, hr, 1f - Mathf.Exp(-15f * dt));
            }

            // Eller
            Vector3 lp = m_LHPos, rp = m_RHPos;
            Quaternion lr = m_LHRot, rr = m_RHRot;
            if (down)
            {
                // Kol çırpma
                lp += new Vector3(-0.15f, 0.35f + Mathf.Sin(t * 17f) * 0.25f, Mathf.Cos(t * 15f) * 0.2f);
                rp += new Vector3(0.15f, 0.35f + Mathf.Cos(t * 16f) * 0.25f, Mathf.Sin(t * 14f) * 0.2f);
            }
            else if (seated && m_Current == EmoteType.None)
            {
                // [B05-5] eller dizlerin üstünde
                lp += new Vector3(0.04f, -0.08f, 0.32f);
                rp += new Vector3(-0.04f, -0.08f, 0.32f);
            }
            else if (carrying && HeldItemView.IsHandHeld(m_Controller.Carry.HeldItem))
            {
                // [v0.15.1] tek elde küçük eşya: sağ el önde-yanda tutar (eşya HeldItemView ile ele bağlı), sol el yürürken sallanır
                rp += new Vector3(-0.04f, 0.24f, 0.3f) + new Vector3(0f, Mathf.Abs(c) * 0.015f * walk01, 0f);
                lp += new Vector3(0f, 0f, s * 0.14f * walk01);
                if (m_Controller.Carry.IsCharging) rp += new Vector3(0.04f, 0.12f, -0.22f) * m_Controller.Carry.ThrowCharge01;
            }
            else if (carrying)
            {
                lp += new Vector3(0.12f, 0.3f, 0.35f);
                rp += new Vector3(-0.12f, 0.3f, 0.35f);
            }
            else
            {
                // Yürürken kol sallama
                lp += new Vector3(0f, 0f, s * 0.14f * walk01);
                rp += new Vector3(0f, 0f, -s * 0.14f * walk01);
                lp.y += Mathf.Abs(c) * 0.02f * walk01; rp.y += Mathf.Abs(c) * 0.02f * walk01;
                switch (m_Current)
                {
                    case EmoteType.Wave:
                        rp += new Vector3(0.12f, 0.6f, 0.05f) + new Vector3(Mathf.Sin(m_EmoteTime * 12f) * 0.12f, 0f, 0f);
                        rr *= Quaternion.Euler(0f, 0f, Mathf.Sin(m_EmoteTime * 12f) * 25f);
                        break;
                    case EmoteType.Point:
                        rp += new Vector3(0.05f, 0.35f, 0.45f);
                        break;
                    case EmoteType.Salute:
                    {
                        // sağ el kaşa, kısa titrek bekleyiş (sert asker selamı ama biraz beceriksiz)
                        float e = Env(0.12f, 0.3f);
                        rp += new Vector3(-0.26f, 0.84f, 0.2f) * e + new Vector3(0f, Mathf.Sin(m_EmoteTime * 23f) * 0.008f * e, 0f);
                        rr *= Quaternion.Euler(0f, -20f * e, -55f * e);
                        break;
                    }
                    case EmoteType.Shrug:
                    {
                        float e = Env(0.15f, 0.35f);
                        lp += new Vector3(-0.1f, 0.2f, 0.2f) * e; rp += new Vector3(0.1f, 0.2f, 0.2f) * e;
                        lr *= Quaternion.Euler(0f, 0f, 35f * e); rr *= Quaternion.Euler(0f, 0f, -35f * e);
                        break;
                    }
                    case EmoteType.Clap:
                    {
                        // eller göğüs önünde birleşir-ayrılır
                        float e = Env(0.15f, 0.25f);
                        float gap = 0.05f + Mathf.Abs(Mathf.Sin(m_EmoteTime * 11f)) * 0.11f;
                        lp += new Vector3(0.42f - gap, 0.3f, 0.3f) * e; rp += new Vector3(-(0.42f - gap), 0.3f, 0.3f) * e;
                        lr *= Quaternion.Euler(0f, 0f, -70f * e); rr *= Quaternion.Euler(0f, 0f, 70f * e);
                        break;
                    }
                    case EmoteType.Dance:
                        float k = m_EmoteTime * 7f;
                        lp += new Vector3(-0.05f, 0.45f + Mathf.Sin(k) * 0.2f, 0.05f);
                        rp += new Vector3(0.05f, 0.45f + Mathf.Sin(k + Mathf.PI) * 0.2f, 0.05f);
                        break;
                }
                if (m_SlapT < 1f)
                {
                    float sw = Mathf.Sin(m_SlapT * Mathf.PI);
                    rp += new Vector3(-0.2f * sw, 0.3f * sw, 0.5f * sw);
                }
            }
            if (leftHand)
            {
                leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, lp, 1f - Mathf.Exp(-22f * dt));
                leftHand.localRotation = Quaternion.Slerp(leftHand.localRotation, lr, 1f - Mathf.Exp(-18f * dt));
            }
            if (rightHand)
            {
                rightHand.localPosition = Vector3.Lerp(rightHand.localPosition, rp, 1f - Mathf.Exp(-22f * dt));
                rightHand.localRotation = Quaternion.Slerp(rightHand.localRotation, rr, 1f - Mathf.Exp(-18f * dt));
            }

            // [B05-5] ayaklar: oturunca dizler bükük, botlar öne ve zemine (görsel kök 0.42 m indiği için yukarı)
            if (m_FootL || m_FootR)
            {
                // [B06] görsel kök oturağa (0.24 m yukarı) çıktığı için botlar oturak önünden aşağı sarkar
                Vector3 off = seated ? m_Controller.SeatFootOffset : Vector3.zero; // [A-liste] koltuk başına (SeatPoint.FootOffset)
                float k = 1f - Mathf.Exp(-14f * dt);
                if (m_FootL) m_FootL.localPosition = Vector3.Lerp(m_FootL.localPosition, m_FootLPos + off + (seated ? new Vector3(-0.03f, 0f, 0f) : Vector3.zero), k);
                if (m_FootR) m_FootR.localPosition = Vector3.Lerp(m_FootR.localPosition, m_FootRPos + off + (seated ? new Vector3(0.03f, 0f, 0f) : Vector3.zero), k);
            }

            // Ağız (konuşma)
            float level = 0f;
            if (IsOwner) { if (m_Capture != null) level = m_Capture.IsTransmitting ? m_Capture.Level : 0f; }
            else if (m_Playback != null) level = m_Playback.MouthLevel;
            m_Mouth = Mathf.Lerp(m_Mouth, Mathf.Clamp01(level * 6f), 1f - Mathf.Exp(-25f * dt));
            if (mouth)
            {
                Vector3 ms = m_MouthScale;
                ms.y *= 1f + m_Mouth * mouthOpenScale;
                mouth.localScale = ms;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnEmote = null; }
    }
}
