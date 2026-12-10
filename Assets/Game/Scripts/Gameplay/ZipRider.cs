// [M3] Zipline + insan sapanı — SAHİP tarafı (yerel oyuncuya Zipline/ZiplineControl çalışma anında ekler; oyuncu prefab'ı değişmez).
// Zipline: sunucu Zipline.m_ZipRider'a bu oyuncuyu yazınca kinematik olarak makaraya asılır, Zipline.StepZip'i kendisi koşar (gecikmesiz),
//   tamponda ≥6 m/sn çarpışta elindeki %50 düşer + sarsıntı; durunca sunucu bırakır → alt istasyonun yanına iner. [Boşluk] = yolda bırak.
// Sapan: torbaya kilitlenir (kinematik, torbayı izler, bakış serbest); [E] basılı = kendi çeker; [Boşluk] = in. Uçuş mancınık binicisi gibi:
//   PlayerRagdoll.Knockdown ile savrulur, saman yığını hacmi → yumuşak iniş, yer → takla + oof, deniz → mevcut kurtarma.
// Kamera: kayarken ve uçarken üçüncü şahıs takip kamerası (gövde dönüşüne bağlı değil).
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fener.Gameplay
{
    [DefaultExecutionOrder(225)]
    public class ZipRider : MonoBehaviour
    {
        public enum RideState { None, Zip, SlingSeat, SlingFlight }

        public static ZipRider Local { get; private set; }

        public RideState State { get; private set; }
        public bool IsZipping => State == RideState.Zip;
        public float ZipT => m_T;
        public int ZipRides { get; private set; }
        public int SlingFlights { get; private set; }
        /// <summary>Son sapan uçuşu: 0 yok, 1 saman, 2 yer, 3 deniz.</summary>
        public byte LastLanding { get; private set; }
        public float LastEndTime { get; private set; } = -100f;

        PlayerController m_P;
        RigidbodyInterpolation m_Interp = RigidbodyInterpolation.Interpolate;
        // zipline
        float m_T, m_V, m_EndWait;
        bool m_Bumped, m_Done, m_LetGo;
        // sapan
        bool m_SelfPull, m_Ignoring;
        float m_FlightT, m_IgnoreUntil, m_ClearWait;
        byte m_Landing;
        // kamera
        Vector3 m_Dir = Vector3.forward;
        Transform m_Cam;
        Vector3 m_CamLocalPos; Quaternion m_CamLocalRot; bool m_Cached;
        float m_Blend;
        Vector3 m_Offset; bool m_OffsetInit;
        readonly List<Renderer> m_Shown = new List<Renderer>();

        public static ZipRider Ensure(PlayerController p)
        {
            if (p == null || !p.IsSpawned || !p.IsOwner) return null;
            if (Local != null && Local.m_P == p) return Local;
            var r = p.GetComponent<ZipRider>();
            if (r == null) r = p.gameObject.AddComponent<ZipRider>();
            r.m_P = p;
            Local = r;
            return r;
        }

        void Awake() { m_P = GetComponent<PlayerController>(); }
        void OnDestroy() { if (Local == this) Local = null; }

        void OnDisable()
        {
            if ((State == RideState.Zip || State == RideState.SlingSeat) && m_P != null && m_P.Body != null) { m_P.Body.isKinematic = false; m_P.ExternalControl = false; }
            State = RideState.None;
            SetIgnore(false);
            m_Blend = 0f; RestoreCamera(); ShowBody(false);
        }

        void Lock()
        {
            var rb = m_P.Body;
            if (m_P.Ragdoll != null && m_P.Ragdoll.IsDown) m_P.Ragdoll.ForceRecover();
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            m_Interp = rb.interpolation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.isKinematic = true;
            m_P.ExternalControl = true;
        }

        void Unlock()
        {
            var rb = m_P.Body;
            rb.isKinematic = false;
            rb.interpolation = m_Interp == RigidbodyInterpolation.None ? RigidbodyInterpolation.Interpolate : m_Interp;
            m_P.ExternalControl = false;
        }

        void Place(Vector3 feet)
        {
            m_P.Body.position = feet;
            transform.position = feet;
        }

        // ---------------------------------------------------------------- durum makinesi
        void Update()
        {
            if (m_P == null || !m_P.IsSpawned || !m_P.IsOwner) return;
            var z = Zipline.Instance;
            ulong me = m_P.OwnerClientId;
            switch (State)
            {
                case RideState.None:
                    if (z == null || m_P.IsGhost) break;
                    if (z.HasZipRider && z.ZipRiderId == me) EnterZip(z);
                    else if (z.HasSlingRider && z.SlingRiderId == me) EnterSeat(z);
                    break;
                case RideState.Zip:
                {
                    bool mine = z != null && z.HasZipRider && z.ZipRiderId == me;
                    if (z == null || m_P.IsGhost) { ExitZip(z, false); break; }
                    if (!mine) { ExitZip(z, !m_LetGo); break; } // sunucu bıraktı → aşağıda in
                    if (m_Done) { m_EndWait += Time.deltaTime; if (m_EndWait > 2.5f) { z.RequestZipRelease(false); m_EndWait = -99f; } }
                    if (GameInput.JumpPressed && !InputBlocker.IsBlocked && !m_Done) LetGo(z);
                    break;
                }
                case RideState.SlingSeat:
                {
                    bool mine = z != null && z.HasSlingRider && z.SlingRiderId == me;
                    if (z == null || m_P.IsGhost) { ExitSeat(z); break; }
                    if (!mine)
                    {
                        // fırlatıldı: uçuş RPC'sini bekle (en çok 1.5 sn)
                        m_ClearWait += Time.deltaTime;
                        if (m_ClearWait > 1.5f) ExitSeat(z);
                        else Place(z.SeatFeet);
                        break;
                    }
                    m_ClearWait = 0f;
                    Place(z.SeatFeet);
                    if (m_P.Carry != null && m_P.Carry.IsCarrying) m_P.Carry.RequestDrop();
                    bool pull = GameInput.InteractHeld && !InputBlocker.IsBlocked;
                    if (pull != m_SelfPull) { m_SelfPull = pull; z.RequestSelfPull(pull); }
                    if (!pull && GameInput.JumpPressed && !InputBlocker.IsBlocked && z.Pull01 < 0.3f) z.RequestSlingExit();
                    break;
                }
                case RideState.SlingFlight:
                {
                    m_FlightT += Time.deltaTime;
                    bool down = m_P.Ragdoll != null && m_P.Ragdoll.IsDown;
                    if (m_P.IsGhost || (m_FlightT > 0.5f && !down)) EndFlight();
                    else if (m_FlightT > 20f) { if (m_P.Ragdoll != null) m_P.Ragdoll.ForceRecover(); EndFlight(); }
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- zipline
        void EnterZip(Zipline z)
        {
            Lock();
            State = RideState.Zip;
            m_T = Zipline.TDock; m_V = 1.2f; m_Bumped = false; m_Done = false; m_LetGo = false; m_EndWait = 0f;
            Place(Zipline.FeetAt(m_T));
            m_Dir = FenerUtil.Flat(Zipline.TangentAt(m_T)).normalized;
            if (m_P.Look != null) m_P.Look.SetYaw(Quaternion.LookRotation(m_Dir).eulerAngles.y);
            m_OffsetInit = false;
            ZipRides++;
            Debug.Log("[FENER] Zipline (sahip): makaraya tutundum");
        }

        void LetGo(Zipline z)
        {
            m_LetGo = true;
            Vector3 vel = Zipline.TangentAt(m_T) * m_V;
            Unlock();
            State = RideState.None;
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(vel, 2.5f); else m_P.Body.linearVelocity = vel;
            z.RequestZipRelease(true);
            LastEndTime = Time.time;
            Debug.Log($"[FENER] Zipline (sahip): kabloyu bıraktım t={m_T:F2} v={m_V:F1}");
        }

        void ExitZip(Zipline z, bool dismount)
        {
            State = RideState.None;
            Unlock();
            if (dismount && z != null && !m_P.IsGhost) m_P.TeleportLocal(z.DismountPos, m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y);
            LastEndTime = Time.time;
            Debug.Log($"[FENER] Zipline (sahip): indim (t={m_T:F2})");
        }

        void FixedUpdate()
        {
            if (m_P == null || !m_P.IsOwner) return;
            if (State == RideState.Zip)
            {
                if (!m_Done)
                {
                    Zipline.StepZip(ref m_T, ref m_V, ref m_Bumped, Time.fixedDeltaTime, out float impact, out bool done);
                    if (impact > 0.5f) Bump(impact);
                    if (done) { m_Done = true; m_EndWait = 0f; }
                }
                Place(Zipline.FeetAt(m_T));
                return;
            }
            if (State != RideState.SlingFlight) return;
            if (m_Ignoring && Time.time > m_IgnoreUntil) SetIgnore(false);
            if (m_Landing != 0) return;
            var z = Zipline.Instance;
            Vector3 com = m_P.Body.worldCenterOfMass;
            if (z != null && m_FlightT > 0.2f && z.InHay(com)) { HayLanding(z, com); return; }
            if (com.y < IslandAnchors.SeaLevel + 0.3f) { m_Landing = 3; if (z != null) z.ReportSlingLanding(3, com); }
        }

        void Bump(float impact)
        {
            if (m_P.Look != null) m_P.Look.AddShake(Mathf.Clamp01(impact / 12f));
            if (impact > 6f && m_P.Carry != null && m_P.Carry.IsCarrying && Random.value < 0.5f)
            {
                m_P.Carry.RequestDrop();
                var z = Zipline.Instance; if (z != null) z.ReportZipDrop();
            }
        }

        // ---------------------------------------------------------------- sapan
        void EnterSeat(Zipline z)
        {
            if (m_P.Carry != null && m_P.Carry.IsCarrying) m_P.Carry.RequestDrop();
            Lock();
            State = RideState.SlingSeat;
            m_ClearWait = 0f; m_SelfPull = false;
            Place(z.SeatFeet);
            Vector3 d = FenerUtil.Flat(z.LandingPos - z.SeatFeet);
            if (m_P.Look != null && d.sqrMagnitude > 0.01f) { m_P.Look.SetYaw(Quaternion.LookRotation(d).eulerAngles.y); m_P.Look.SetPitch(-15f); }
            GameplayEvents.RaiseToast(Loc.T("sling.selfHint"), ToastKind.Info);
            Debug.Log("[FENER] Sapan (sahip): torbaya oturdum");
        }

        void ExitSeat(Zipline z)
        {
            State = RideState.None;
            if (m_SelfPull && z != null) z.RequestSelfPull(false);
            m_SelfPull = false;
            Unlock();
            if (!m_P.IsGhost)
            {
                Vector3 p = z != null ? z.SlingPos + (z.SlingPos - z.LandingPos).normalized * 1.2f : transform.position;
                p = IslandAnchors.Ground(p.x, p.z) + Vector3.up * 0.15f;
                m_P.TeleportLocal(p, m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y);
            }
            Debug.Log("[FENER] Sapan (sahip): torbadan indim");
        }

        /// <summary>SAHİP: sunucu fırlattı (feet = çıkış ayak noktası, vel = hız, downTime = savrulma süresi).</summary>
        public void BeginSlingFlight(Zipline z, Vector3 feet, Vector3 vel, float downTime)
        {
            if (m_P == null || !m_P.IsOwner || m_P.IsGhost) return;
            m_SelfPull = false;
            var rb = m_P.Body;
            rb.isKinematic = false;
            if (State == RideState.SlingSeat) rb.interpolation = m_Interp == RigidbodyInterpolation.None ? RigidbodyInterpolation.Interpolate : m_Interp;
            m_P.ExternalControl = false;
            m_P.TeleportLocal(feet, m_P.Look != null ? m_P.Look.Yaw : transform.eulerAngles.y);
            SetIgnore(true); m_IgnoreUntil = Time.time + 1.0f;
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(vel, downTime); else rb.AddForce(vel, ForceMode.VelocityChange);
            State = RideState.SlingFlight;
            m_FlightT = 0f; m_Landing = 0; LastLanding = 0;
            Vector3 f = FenerUtil.Flat(vel);
            m_Dir = f.sqrMagnitude > 0.01f ? f.normalized : transform.forward;
            m_OffsetInit = false;
            SlingFlights++;
            Debug.Log($"[FENER] Sapan (sahip): UÇUŞ {feet}, hız {vel.magnitude:F1} m/sn");
        }

        void EndFlight()
        {
            State = RideState.None;
            SetIgnore(false);
            LastLanding = m_Landing;
            LastEndTime = Time.time;
            Debug.Log($"[FENER] Sapan (sahip): uçuş bitti ({m_FlightT:F1} sn, iniş {m_Landing}) @ {transform.position}");
        }

        void HayLanding(Zipline z, Vector3 com)
        {
            m_Landing = 1;
            var rb = m_P.Body;
            rb.linearVelocity = FenerUtil.Flat(rb.linearVelocity) * 0.08f + Vector3.up * 2.4f;
            rb.angularVelocity *= 0.3f;
            z.ReportSlingLanding(1, com);
        }

        void OnCollisionEnter(Collision c)
        {
            if (State != RideState.SlingFlight || m_Landing != 0 || m_FlightT < 0.25f || c == null || m_P == null || !m_P.IsOwner) return;
            var z = Zipline.Instance;
            Vector3 com = m_P.Body.worldCenterOfMass;
            if (z != null && z.HayRoot != null && c.transform.IsChildOf(z.HayRoot)) { HayLanding(z, com); return; }
            if (c.collider.isTrigger || c.collider.GetComponentInParent<PlayerController>() != null) return;
            m_Landing = 2;
            Vector3 v = c.relativeVelocity.sqrMagnitude > 0.01f ? -c.relativeVelocity : m_P.Body.linearVelocity;
            if (m_P.Ragdoll != null) m_P.Ragdoll.Knockdown(FenerUtil.Flat(v) * 0.35f + Vector3.up * 2.5f, 1.5f);
            if (z != null) z.ReportSlingLanding(2, com);
        }

        void SetIgnore(bool on)
        {
            if (m_Ignoring == on) return;
            m_Ignoring = on;
            var z = Zipline.Instance;
            if (z == null || z.OwnColliders == null || m_P == null || m_P.Colliders == null) return;
            foreach (var a in m_P.Colliders)
            {
                if (a == null) continue;
                foreach (var b in z.OwnColliders) if (b != null) Physics.IgnoreCollision(a, b, on);
            }
        }

        // ---------------------------------------------------------------- takip kamerası (yalnız sahip)
        void LateUpdate()
        {
            if (m_P == null || !m_P.IsSpawned || !m_P.IsOwner) return;
            var look = m_P.Look;
            if (look == null || look.Camera == null) return;
            if (m_Cam == null) m_Cam = look.Camera.transform;
            if (!m_Cached) { m_CamLocalPos = m_Cam.localPosition; m_CamLocalRot = m_Cam.localRotation; m_Cached = true; }
            float dt = Time.deltaTime;
            bool want = (State == RideState.Zip || State == RideState.SlingFlight) && !m_P.IsGhost && !Fener.UI.PhotoMode.SelfieActive;
            float prev = m_Blend;
            m_Blend = Mathf.MoveTowards(m_Blend, want ? 1f : 0f, dt / (want ? 0.2f : 0.4f));
            if (m_Blend <= 0f)
            {
                if (prev > 0f) { RestoreCamera(); ShowBody(false); }
                return;
            }
            ShowBody(true);
            Vector3 focus = m_P.Body.worldCenterOfMass;
            Vector3 vf = State == RideState.Zip ? FenerUtil.Flat(Zipline.TangentAt(m_T)) * Mathf.Sign(m_V == 0f ? 1f : m_V) : FenerUtil.Flat(m_P.Body.linearVelocity);
            if (vf.sqrMagnitude > 0.01f && m_Landing == 0) m_Dir = Vector3.Slerp(m_Dir, vf.normalized, 1f - Mathf.Exp(-2.5f * dt));
            Vector3 wantOff = -m_Dir * 4.2f + Vector3.up * 1.6f;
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
