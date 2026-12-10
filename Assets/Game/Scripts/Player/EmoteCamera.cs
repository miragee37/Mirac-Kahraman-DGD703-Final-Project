// [İFADE KAMERASI] Yerel oyuncu bir ifade (çark ya da Z/X/C) oynatınca birinci şahıs kamerası kısa süre karakterin ÖNÜNE geçer
// (kendi el sallamanı/dansını görürsün), ifade bitince (en çok 4 sn) yumuşakça (~0.3 sn) gözlere döner. Yalnız sahipte; başkaları etkilenmez.
// Hareket/zıplama girdisi, darbe (sert sarsıntı), yere serilme, hayalet, özçekim, menü → anında birinci şahsa döner.
// Duvar/kulübe içi: göz→kamera küre taraması, engel varsa kamera karaktere yaklaşır. Kendi gövden (sahipte ShadowsOnly) bu sürede görünür.
using System.Collections.Generic;
using Fener.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Player
{
    [DefaultExecutionOrder(200)] // PlayerLook (-40) ve PlayerEmotes (100) LateUpdate'inden sonra
    public class EmoteCamera : MonoBehaviour
    {
        [Tooltip("Kameranın karakterden uzaklığı (m)")] public float distance = 2.3f;
        [Tooltip("Önden bakışta hafif yan açı (derece)")] public float sideAngle = 14f;
        [Tooltip("Geçiş süresi (sn)")] public float blendTime = 0.3f;
        [Tooltip("En uzun kalış (sn)")] public float maxHold = 4f;

        PlayerController m_Controller;
        PlayerEmotes m_Emotes;
        Transform m_Cam;
        Vector3 m_CamLocalPos; Quaternion m_CamLocalRot; bool m_Cached;
        int m_SeenSerial;
        bool m_Active;      // ifade kamerası istenen durum
        float m_Blend;      // 0 = birinci şahıs, 1 = önden
        float m_StartTime;
        Vector3 m_StartPos;
        float m_SmoothDist = -1f;
        float m_Side;       // bu ifade için seçilen yan açı (dar yerde en açık yön)
        readonly List<Renderer> m_Shown = new List<Renderer>();

        /// <summary>İfade kamerası şu an görünür mü (0'dan büyük karışım).</summary>
        public bool IsShowing => m_Blend > 0f;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            m_Emotes = GetComponent<PlayerEmotes>();
        }

        /// <summary>Hemen birinci şahsa dön (özçekim girişi vb.).</summary>
        public void CancelNow()
        {
            m_Active = false;
            if (m_Blend > 0f) { m_Blend = 0f; Apply(); }
        }

        void OnDisable() { m_Active = false; m_Blend = 0f; RestoreCamera(); ShowBody(false); }

        void LateUpdate()
        {
            if (m_Controller == null || m_Emotes == null || !m_Controller.IsSpawned || !m_Controller.IsOwner) return;
            var look = m_Controller.Look;
            if (look == null || look.Camera == null) return;
            if (m_Cam == null) m_Cam = look.Camera.transform;
            if (!m_Cached) { m_CamLocalPos = m_Cam.localPosition; m_CamLocalRot = m_Cam.localRotation; m_Cached = true; }

            // yeni ifade başladı mı?
            if (m_Emotes.EmoteSerial != m_SeenSerial)
            {
                m_SeenSerial = m_Emotes.EmoteSerial;
                if (m_Emotes.CurrentEmote != EmoteType.None)
                {
                    // [v0.11 DÜZELTME] başlangıç zamanı/konumu MustCancel'dan ÖNCE yazılmalı: eskiden bayat m_StartPos (ilk seferde
                    // Vector3.zero) ile "itildi" kontrolü her ifadede anında iptal ediyordu → kamera hiç önden geçmiyordu.
                    m_StartTime = Time.time; m_StartPos = transform.position;
                    string why = CancelReason();
                    if (why == null)
                    {
                        m_Active = true;
                        m_Side = BestSide(transform.position, transform.eulerAngles.y, distance, sideAngle);
                        if (m_Blend <= 0f) m_SmoothDist = -1f;
                        Debug.Log($"[FENER] EmoteCam aktif ({m_Emotes.CurrentEmote})");
                    }
                    else Debug.Log($"[FENER] EmoteCam başlamadı: {why}");
                }
            }

            if (m_Active)
            {
                string why = CancelReason();
                if (why != null) { m_Active = false; m_Blend = 0f; Debug.Log($"[FENER] EmoteCam iptal: {why}"); } // anında
                else
                {
                    float hold = Mathf.Min(maxHold, m_Emotes.EmoteDuration);
                    bool ended = m_Emotes.CurrentEmote == EmoteType.None || Time.time - m_StartTime >= hold - blendTime;
                    if (ended) m_Active = false;
                }
            }
            m_Blend = Mathf.MoveTowards(m_Blend, m_Active ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, blendTime));
            Apply();
        }

        /// <summary>İptal nedeni (null = devam). m_StartTime / m_StartPos bu ifade için yazılmış olmalı.</summary>
        string CancelReason()
        {
            var c = m_Controller;
            if (c.IsGhost) return "hayalet";
            if (c.MovementLocked) return "hareket kilitli";
            if (c.Ragdoll != null && c.Ragdoll.IsDown) return "yere serildi";
            if (Fener.UI.PhotoMode.SelfieActive) return "özçekim";
            if (InputBlocker.IsBlocked) return "menü";
            if (GameInput.Move.sqrMagnitude > 0.01f || GameInput.JumpPressed) return "hareket girdisi";
            if (c.Look != null && c.Look.LastHitTime > m_StartTime) return "darbe";
            if ((transform.position - m_StartPos).sqrMagnitude > 0.6f * 0.6f) return "itildi"; // itildi / sürüklendi
            return null;
        }

        void Apply()
        {
            if (m_Cam == null) return;
            if (m_Blend <= 0f) { RestoreCamera(); ShowBody(false); return; }
            ShowBody(true);

            float want = FrontRay(transform.position, transform.eulerAngles.y, distance, m_Side, out var head, out var dir);
            // engelden içeri hemen, dışarı yavaş
            m_SmoothDist = m_SmoothDist < 0f || want < m_SmoothDist ? want : Mathf.MoveTowards(m_SmoothDist, want, Time.deltaTime * 3f);
            FrontPose(transform.position, head, dir, m_SmoothDist, out var tpPos, out var tpRot);

            // birinci şahıs pozu (PlayerLook bu karede CameraRoot'u yerleştirdi)
            var parent = m_Cam.parent;
            Vector3 fpPos = parent != null ? parent.TransformPoint(m_CamLocalPos) : m_Cam.position;
            Quaternion fpRot = parent != null ? parent.rotation * m_CamLocalRot : m_Cam.rotation;
            float e = Mathf.SmoothStep(0f, 1f, m_Blend);
            m_Cam.SetPositionAndRotation(Vector3.Lerp(fpPos, tpPos, e), Quaternion.Slerp(fpRot, tpRot, e));
        }

        /// <summary>Dar yerde (kulübe içi) önden birkaç yan açıyı dener, en uzağa açılanı seçer (eşitlikte varsayılan).</summary>
        public static float BestSide(Vector3 feet, float bodyYaw, float distance, float baseSide)
        {
            // önden kalmak öncelikli: açı sırayla büyür, karakteri rahat gösteren (≥1.3 m) ilk yön seçilir; yoksa en uzağı
            float best = baseSide, bestD = -1f;
            foreach (float a in new[] { baseSide, baseSide + 25f, baseSide - 40f, baseSide + 45f, baseSide - 60f })
            {
                float d = FrontRay(feet, bodyYaw, distance, a, out _, out _);
                if (d >= Mathf.Min(1.3f, distance - 0.01f)) return a;
                if (d > bestD + 0.1f) { best = a; bestD = d; }
            }
            return best;
        }
        /// <summary>Önden kamera ışını: baş noktası, yön ve engele göre izinli mesafe (önizleme aracı da kullanır).</summary>
        public static float FrontRay(Vector3 feet, float bodyYaw, float distance, float sideAngle, out Vector3 head, out Vector3 dir)
        {
            head = feet + Vector3.up * 1.45f;
            dir = (Quaternion.Euler(0f, bodyYaw + sideAngle, 0f) * Vector3.forward + Vector3.up * 0.12f).normalized;
            if (Physics.SphereCast(head, 0.22f, dir, out var hit, distance, Layers.CameraObstacleMask, QueryTriggerInteraction.Ignore))
                return Mathf.Max(0.55f, hit.distance - 0.08f);
            return distance;
        }

        public static void FrontPose(Vector3 feet, Vector3 head, Vector3 dir, float dist, out Vector3 pos, out Quaternion rot)
        {
            pos = head + dir * dist;
            Vector3 focus = feet + Vector3.up * Mathf.Lerp(1.25f, 1.05f, Mathf.InverseLerp(0.8f, 2f, dist)); // yakında yüze, uzakta göğse
            rot = Quaternion.LookRotation(focus - pos, Vector3.up);
        }

        void RestoreCamera()
        {
            if (m_Cam == null || !m_Cached) return;
            if (m_Cam.localPosition != m_CamLocalPos) m_Cam.localPosition = m_CamLocalPos;
            if (m_Cam.localRotation != m_CamLocalRot) m_Cam.localRotation = m_CamLocalRot;
        }

        void ShowBody(bool on)
        {
            if (on)
            {
                if (m_Shown.Count > 0) return;
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    if (r != null && r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) { r.shadowCastingMode = ShadowCastingMode.On; m_Shown.Add(r); }
            }
            else
            {
                if (m_Shown.Count == 0) return;
                foreach (var r in m_Shown) if (r != null) r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                m_Shown.Clear();
            }
        }
    }
}
