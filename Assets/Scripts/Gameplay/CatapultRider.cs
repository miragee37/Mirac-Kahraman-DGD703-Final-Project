// [M2] MANCINIKLA OYUNCU FIRLATMA — sahip tarafı (yerel oyuncuya BarrelCatapult çalışma anında ekler).
// Sepet: sunucu BarrelCatapult.m_Rider'a bu oyuncuyu yazınca sahip sepete kilitlenir (kinematik, kolu izler, bakış serbest).
//   [Boşluk] → inme isteği (atış başlamadıysa). Ghost / kurulum bozuldu / sunucu indirdi → sepetin yanına iner.
// Uçuş: sunucu bırakma açısında hız + çıkış noktasını RPC ile yollar; sahip PlayerRagdoll ile savrulur (dönme kilidi açık, yerçekimi
//   oyuncu ölçeği → sunucunun balistik çözümüyle aynı yay). Mancınık collider'ları 1.2 sn yok sayılır.
// İniş (sahip algılar, sunucuya bildirir → bildirim + ses + yıldız herkeste): ağ hacmi → yaylı sekme + kısa sersemleme; yer → ek takla + "oof";
//   deniz → mevcut deniz kurtarma (OceanBounds). Hasar/bayılma YOK. Ragdoll ayağa kalkınca kontrol döner.
// Kamera: uçuşta üçüncü şahıs takip kamerası (gövdenin dönüşüne bağlı değil, hız yönünün arkasından, sönümlü) → bulantı yok.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Gameplay
{
    [DefaultExecutionOrder(220)] // BarrelCatapult (kol animasyonu, 0) ve EmoteCamera (200) sonrası
    public class CatapultRider : MonoBehaviour
    {
        public enum RideState { None, Seated, Flight }

        /// <summary>Yerel oyuncunun bileşeni (yoksa null).</summary>
        public static CatapultRider Local { get; private set; }

        public RideState State { get; private set; }
        public bool IsSeated => State == RideState.Seated;
        public bool InFlight => State == RideState.Flight;
        /// <summary>Son uçuşun sonucu: 0 = yok/belirsiz, 1 = ağ, 2 = yer, 3 = deniz.</summary>
        public byte LastLanding { get; private set; }
        public int Flights { get; private set; }
        public float LastFlightEndTime { get; private set; } = -100f;
        /// <summary>Uçuş kamerası görünür mü.</summary>
        public bool ChaseCamActive => m_Blend > 0f;

        PlayerController m_P;
        RigidbodyInterpolation m_Interp = RigidbodyInterpolation.Interpolate;
        float m_ClearWait;
        float m_SeatedAt; int m_AimSent; // [0.15.3] tek başına fırlatma / nişan
        // uçuş
        float m_T, m_IgnoreUntil;
        byte m_Landing;
        bool m_Ignoring;
        BarrelCatapult m_IgnoreCat;
        Vector3 m_Dir = Vector3.forward;
        // kamera
        Transform m_Cam;
        Vector3 m_CamLocalPos; Quaternion m_CamLocalRot; bool m_Cached;
        float m_Blend;
        Vector3 m_Offset; bool m_OffsetInit;
        readonly List<Renderer> m_Shown = new List<Renderer>();

        public static CatapultRider Ensure(PlayerController p)
        {
            if (p == null || !p.IsSpawned || !p.IsOwner) return null;
            if (Local != null && Local.m_P == p) return Local;
            var r = p.GetComponent<CatapultRider>();
            if (r == null) r = p.gameObject.AddComponent<CatapultRider>();
            r.m_P = p;
            Local = r;
            return r;
        }

        void Awake() { m_P = GetComponent<PlayerController>(); }

        void OnDisable()
        {
            if (State == RideState.Seated && m_P != null && m_P.Body != null) { m_P.Body.isKinematic = false; m_P.ExternalControl = false; }
            State = RideState.None;
            SetIgnore(false);
            m_Blend = 0f; RestoreCamera(); ShowBody(false);
        }

        void OnDestroy() { if (Local == this) Local = null; }

        // ---------------------------------------------------------------- durum makinesi
        void Update()
        {
            if (m_P == null || !m_P.IsSpawned || !m_P.IsOwner) return;
            var cat = BarrelCatapult.Instance;
            ulong me = m_P.OwnerClientId;
            switch (State)
            {
                case RideState.None:
                    if (cat != null && cat.HasRider && cat.RiderClientId == me && !m_P.IsGhost) EnterSeat(cat);
                    break;
                case RideState.Seated:
                {
                    if (cat == null || m_P.IsGhost) { ExitSeat(cat); break; }
                    bool mine = cat.HasRider && cat.RiderClientId == me;
                    if (!mine)
                    {
                        // atış sırasında sunucu bırakmayı yolladı: fırlatma RPC'sini bekle (en çok 2 sn)
                        m_ClearWait += Time.deltaTime;
                        if (!cat.IsFiring || m_ClearWait > 2f) { ExitSeat(cat); break; }
                    }
                    else m_ClearWait = 0f;
                    FollowSeat(cat);
                    if (m_P.Carry != null && m_P.Carry.IsCarrying) m_P.Carry.RequestDrop();
                    if (mine && !cat.IsFiring && GameInput.JumpPressed && !InputBlocker.IsBlocked) cat.RequestExit();
                    // [0.15.3] tek başına: [E] ipi kendin çöz, [A]/[D] nişan (sunucu doğrular)
                    if (mine && !cat.IsFiring && !InputBlocker.IsBlocked)
                    {
                        if (GameInput.InteractPressed && Time.time - m_SeatedAt > 0.4f) cat.RequestSelfFire();
                        float mx = GameInput.Move.x;
                        int ad = mx > 0.5f ? 1 : mx < -0.5f ? -1 : 0;
                        if (ad != m_AimSent) { m_AimSent = ad; cat.RequestRiderAim(ad); }
                    }
                    else if (m_AimSent != 0) { m_AimSent = 0; cat.RequestRiderAim(0); }
                    break;
                }
                case RideState.Flight:
                {
                    m_T += Time.deltaTime;
                    bool down = m_P.Ragdoll != null && m_P.Ragdoll.IsDown;
                    if (m_P.IsGhost || (m_T > 0.5f && !down)) EndFlight();
                    else if (m_T > 20f) { if (m_P.Ragdoll != null) m_P.Ragdoll.ForceRecover(); EndFlight(); }
                    break;
                }
            }
        }

        void FollowSeat(BarrelCatapult cat)
        {
            Vector3 p = cat.RiderFeetPosition;
            m_P.Body.position = p;
            transform.position = p;
        }

        void EnterSeat(BarrelCatapult cat)
        {
            var rb = m_P.Body;
            m_SeatedAt = Time.time; m_AimSent = 0;
            if (m_P.Ragdoll != null && m_P.Ragdoll.IsDown) m_P.Ragdoll.ForceRecover();
            if (m_P.Carry != null && m_P.Carry.IsCarrying) m_P.Carry.RequestDrop();
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            m_Interp = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
            m_P.ExternalControl = true;
            State = RideState.Seated;
            m_ClearWait = 0f;
            FollowSeat(cat);
            if (m_P.Look != null) { m_P.Look.SetYaw(cat.LaunchYaw); m_P.Look.SetPitch(-8f); }
            Debug.Log("[FENER] Mancınık (sahip): sepete oturdum");
        }

        void ExitSeat(BarrelCatapult cat)
        {
            State = RideState.None;
            var rb = m_P.Body;
            rb.isKinematic = false;
            rb.interpolation = m_Interp;
            m_P.ExternalControl = false;
            if (!m_P.IsGhost)
            {
                Vector3 pos = cat != null ? cat.UnboardPosition : transform.position + Vector3.up * 0.2f;
                m_P.TeleportLocal(pos, m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y);
            }
            Debug.Log("[FENER] Mancınık (sahip): sepetten indim");
        }

        /// <summary>SAHİP: sunucu fırlattı. feet = çıkış (ayak) noktası, vel = hız, downTime = savrulma süresi (uçuş + sersemleme).</summary>
        public void BeginFlight(BarrelCatapult cat, Vector3 feet, Vector3 vel, float downTime)
        {
            if (m_P == null || !m_P.IsOwner || m_P.IsGhost) return;
            var rb = m_P.Body;
            rb.isKinematic = false;
            rb.interpolation = State == RideState.Seated ? m_Interp : rb.interpolation;
            if (rb.interpolation == RigidbodyInterpolation.None) rb.interpolation = RigidbodyInterpolation.Interpolate;
            m_P.ExternalControl = false;
            float yaw = m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y;
            m_P.TeleportLocal(feet, yaw);
            m_IgnoreCat = cat; SetIgnore(true);
            m_IgnoreUntil = Time.time + 1.2f;
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(vel, downTime);
            else rb.AddForce(vel, ForceMode.VelocityChange);
            State = RideState.Flight;
            m_T = 0f; m_Landing = 0; LastLanding = 0;
            Vector3 f = FenerUtil.Flat(vel);
            m_Dir = f.sqrMagnitude > 0.01f ? f.normalized : transform.forward;
            m_OffsetInit = false;
            Flights++;
            Debug.Log($"[FENER] Mancınık (sahip): UÇUŞ başladı {feet}, hız {vel.magnitude:F1} m/sn, savrulma {downTime:F1} sn");
        }

        void EndFlight()
        {
            State = RideState.None;
            SetIgnore(false);
            LastLanding = m_Landing;
            LastFlightEndTime = Time.time;
            Debug.Log($"[FENER] Mancınık (sahip): uçuş bitti ({m_T:F1} sn, iniş {m_Landing}) @ {transform.position}");
        }

        void SetIgnore(bool on)
        {
            if (m_Ignoring == on) return;
            var cat = m_IgnoreCat;
            m_Ignoring = on;
            if (cat == null || cat.OwnColliders == null || m_P == null || m_P.Colliders == null) return;
            foreach (var a in m_P.Colliders)
            {
                if (a == null) continue;
                foreach (var b in cat.OwnColliders) if (b != null) Physics.IgnoreCollision(a, b, on);
            }
        }

        Vector3 CenterOfMass => transform.position + transform.rotation * m_P.Body.centerOfMass;

        void FixedUpdate()
        {
            if (State != RideState.Flight || m_P == null || !m_P.IsOwner) return;
            if (m_Ignoring && Time.time > m_IgnoreUntil) SetIgnore(false);
            if (m_Landing != 0) return;
            var cat = BarrelCatapult.Instance;
            Vector3 com = m_P.Body.worldCenterOfMass;
            if (cat != null && m_T > 0.2f && cat.InNet(com)) { NetLanding(cat, com); return; }
            if (com.y < IslandAnchors.SeaLevel + 0.3f)
            {
                m_Landing = 3;
                if (cat != null) cat.ReportRiderLanding(3, com);
            }
        }

        void NetLanding(BarrelCatapult cat, Vector3 com)
        {
            m_Landing = 1;
            var rb = m_P.Body;
            // ağ emer: yaylı sekme (boing), sonra yatağa düşer; sersemleme ragdoll süresinin geri kalanı
            rb.linearVelocity = FenerUtil.Flat(rb.linearVelocity) * 0.06f + Vector3.up * 4.2f;
            rb.angularVelocity *= 0.3f;
            cat.ReportRiderLanding(1, com);
        }

        void OnCollisionEnter(Collision c)
        {
            if (State != RideState.Flight || m_Landing != 0 || m_T < 0.25f || c == null || m_P == null || !m_P.IsOwner) return;
            var cat = BarrelCatapult.Instance;
            Vector3 com = m_P.Body.worldCenterOfMass;
            if (cat != null && cat.NetFrame != null && c.transform.IsChildOf(cat.NetFrame) && cat.InNet(com, 0.9f)) { NetLanding(cat, com); return; }
            var other = c.collider.GetComponentInParent<PlayerController>();
            Vector3 v = c.relativeVelocity.sqrMagnitude > 0.01f ? -c.relativeVelocity : m_P.Body.linearVelocity;
            if (other != null && other != m_P)
            {
                if (cat != null) cat.ReportRiderBonk(other, v);
                return; // uçmaya devam (iki kişi birden yerde)
            }
            if (c.collider.isTrigger) return;
            m_Landing = 2;
            // yere çakıldı: ek takla (komik), hasar yok
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(FenerUtil.Flat(v) * 0.35f + Vector3.up * 2.5f, 1.5f);
            if (cat != null) cat.ReportRiderLanding(2, com);
        }

        // ---------------------------------------------------------------- uçuş kamerası (yalnız sahip)
        void LateUpdate()
        {
            if (m_P == null || !m_P.IsSpawned || !m_P.IsOwner) return;
            var look = m_P.Look;
            if (look == null || look.Camera == null) return;
            if (m_Cam == null) m_Cam = look.Camera.transform;
            if (!m_Cached) { m_CamLocalPos = m_Cam.localPosition; m_CamLocalRot = m_Cam.localRotation; m_Cached = true; }
            float dt = Time.deltaTime;
            bool want = State == RideState.Flight && !m_P.IsGhost && !Fener.UI.PhotoMode.SelfieActive;
            float prev = m_Blend;
            m_Blend = Mathf.MoveTowards(m_Blend, want ? 1f : 0f, dt / (want ? 0.18f : 0.4f));
            if (m_Blend <= 0f)
            {
                if (prev > 0f) { RestoreCamera(); ShowBody(false); }
                return;
            }
            ShowBody(true);

            Vector3 focus = CenterOfMass;
            Vector3 vf = FenerUtil.Flat(m_P.Body.linearVelocity);
            if (vf.sqrMagnitude > 1f && m_Landing == 0) m_Dir = Vector3.Slerp(m_Dir, vf.normalized, 1f - Mathf.Exp(-2.5f * dt));
            Vector3 wantOff = -m_Dir * 4.2f + Vector3.up * 1.5f;
            if (!m_OffsetInit) { m_Offset = wantOff; m_OffsetInit = true; }
            else m_Offset = FenerUtil.Damp(m_Offset, wantOff, 3f, dt);
            float dist = m_Offset.magnitude;
            Vector3 dir = m_Offset / Mathf.Max(0.01f, dist);
            if (Physics.SphereCast(focus, 0.25f, dir, out var hit, dist, Layers.CameraObstacleMask, QueryTriggerInteraction.Ignore))
                dist = Mathf.Max(0.9f, hit.distance - 0.1f);
            Vector3 tp = focus + dir * dist;
            Quaternion tr = Quaternion.LookRotation((focus + m_Dir * 1.5f) - tp, Vector3.up);

            var parent = m_Cam.parent;
            Vector3 fpPos = parent != null ? parent.TransformPoint(m_CamLocalPos) : m_Cam.position;
            Quaternion fpRot = parent != null ? parent.rotation * m_CamLocalRot : m_Cam.rotation;
            float e = Mathf.SmoothStep(0f, 1f, m_Blend);
            m_Cam.SetPositionAndRotation(Vector3.Lerp(fpPos, tp, e), Quaternion.Slerp(fpRot, tr, e));
        }

        void RestoreCamera()
        {
            if (m_Cam == null || !m_Cached) return;
            m_Cam.localPosition = m_CamLocalPos;
            m_Cam.localRotation = m_CamLocalRot;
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
