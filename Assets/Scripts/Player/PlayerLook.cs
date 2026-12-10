// Birinci şahıs kamera: sadece sahipte Camera + AudioListener açık; fare bakışı, kafa sallanması, FOV, çömelme yüksekliği.
// Bakış eğimi (pitch) ağ üzerinden yayınlanır (uzak oyuncuların kafası/feneri doğru yöne bakar). İmleç kilidi InputBlocker'a uyar.
using Fener.Core;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Player
{
    [DefaultExecutionOrder(-40)]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerLook : NetworkBehaviour
    {
        [Tooltip("Kamera kökü (oyuncunun çocuğu, \"CameraRoot\"). Yükseklik ve eğim buna uygulanır. El noktası (HandAnchor) bunun çocuğu olmalı.")]
        [SerializeField] Transform cameraRoot;
        [Tooltip("Birinci şahıs kamera (CameraRoot/Camera). Sadece sahipte açılır.")]
        [SerializeField] Camera playerCamera;
        [Tooltip("Sahip için gölge-moduna alınacak gövde renderer'ları (kendi kafanı/gövdeni görme). Boşsa dokunulmaz.")]
        [SerializeField] Renderer[] hideForOwner;
        [Tooltip("Aşağı/yukarı bakış sınırı (derece)")]
        [SerializeField] float pitchLimit = 85f;
        [Tooltip("Kafa sallanma genliği (m)")]
        [SerializeField] float bobAmplitude = 0.045f;
        [Tooltip("Koşarken FOV artışı (derece)")]
        [SerializeField] float sprintFovKick = 6f;
        [Tooltip("Kamera yakın kırpma düzlemi")]
        [SerializeField] float nearClip = 0.05f;
        [Header("[v0.15.2 JUICE] Birinci şahıs his")]
        [Tooltip("Adım ritminde kafa yuvarlanması (derece)")]
        [SerializeField] float bobRoll = 0.45f;
        [Tooltip("Yere inişte çökme: düşüş hızı başına aşağı itiş (m/sn per m/sn)")]
        [SerializeField] float landDipPerSpeed = 0.32f;
        [Tooltip("İniş çökmesi üst sınırı (m)")]
        [SerializeField] float landDipMax = 0.2f;
        [Tooltip("FOV geçiş yumuşaklığı (büyük = hızlı)")]
        [SerializeField] float fovSmoothing = 5f;
        [Tooltip("Çok hızlı uçarken (mancınık vb.) ek FOV (derece)")]
        [SerializeField] float speedFovKick = 7f;
        [Tooltip("Ağır yük taşırken göz alçalması (m)")]
        [SerializeField] float carryEyeDrop = 0.05f;
        [Tooltip("Ağır yük taşırken hafif aşağı bakış (derece)")]
        [SerializeField] float carryPitch = 1f;
        [Tooltip("Ağır yük taşırken dönüşte yanal yatma (derece/(derece/sn))")]
        [SerializeField] float carryYawRoll = 0.012f;

        readonly NetworkVariable<short> m_PitchNet = new NetworkVariable<short>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerController m_Controller;
        AudioListener m_Listener;
        float m_Yaw, m_Pitch;
        float m_RemotePitch;
        float m_EyeY;
        float m_BobPhase;
        Vector3 m_BobOffset;
        float m_Fov;
        bool m_CursorLocked;
        // [v0.15.2 JUICE]
        float m_BobRollCur, m_Dip, m_DipVel, m_Load, m_PrevYaw, m_YawVel, m_CarryRoll, m_CarrySide;
        bool m_LandHooked;
        Fener.Items.Grabbable m_LastHeld;

        /// <summary>Bakış yönü sapması (derece, dünya).</summary>
        public float Yaw => IsOwner ? m_Yaw : transform.eulerAngles.y;
        /// <summary>Bakış eğimi (derece, + aşağı).</summary>
        public float Pitch => IsOwner || !IsSpawned ? m_Pitch : m_RemotePitch;
        public Quaternion LookRotation => Quaternion.Euler(Pitch, Yaw, 0f);
        public Vector3 LookDirection => LookRotation * Vector3.forward;
        /// <summary>Göz noktası (dünya).</summary>
        public Vector3 LookOrigin => cameraRoot != null ? cameraRoot.position : transform.position + Vector3.up * (m_Controller != null ? m_Controller.EyeHeight : 1.6f);
        public Camera Camera => playerCamera;
        public Transform CameraRoot => cameraRoot;

        void Awake()
        {
            m_Controller = GetComponent<PlayerController>();
            if (cameraRoot == null) cameraRoot = transform.Find("CameraRoot");
            if (cameraRoot == null)
            {
                cameraRoot = new GameObject("CameraRoot").transform;
                cameraRoot.SetParent(transform, false);
                cameraRoot.localPosition = Vector3.up * 1.6f;
            }
            if (playerCamera == null) playerCamera = cameraRoot.GetComponentInChildren<Camera>(true);
            if (playerCamera != null)
            {
                m_Listener = playerCamera.GetComponent<AudioListener>();
                playerCamera.enabled = false;
                if (m_Listener != null) m_Listener.enabled = false;
            }
            m_EyeY = cameraRoot.localPosition.y;
            m_Yaw = transform.eulerAngles.y;
        }

        public override void OnNetworkSpawn()
        {
            m_Yaw = transform.eulerAngles.y;
            if (IsOwner)
            {
                if (playerCamera == null)
                {
                    var go = new GameObject("Camera");
                    go.transform.SetParent(cameraRoot, false);
                    playerCamera = go.AddComponent<Camera>();
                }
                // Sahnedeki diğer kameraları/dinleyicileri kapat (menü kamerası vb.)
                foreach (var cam in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (cam != playerCamera && cam.CompareTag("MainCamera")) cam.gameObject.SetActive(false);
                foreach (var al in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (al != m_Listener) al.enabled = false;

                if (m_Listener == null) m_Listener = playerCamera.GetComponent<AudioListener>();
                if (m_Listener == null) m_Listener = playerCamera.gameObject.AddComponent<AudioListener>();
                playerCamera.enabled = true;
                m_Listener.enabled = true;
                playerCamera.nearClipPlane = nearClip;
                try { playerCamera.tag = "MainCamera"; } catch { }
                m_Fov = GameSettings.Fov;
                playerCamera.fieldOfView = m_Fov;
                if (hideForOwner != null)
                    foreach (var r in hideForOwner) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                if (!m_LandHooked) { m_Controller.OnLanded += HandleLanded; m_LandHooked = true; }
                m_PrevYaw = m_Yaw;
                Fener.Visual.CameraShake.Clear();
            }
            else
            {
                if (playerCamera != null) playerCamera.enabled = false;
                if (m_Listener != null) m_Listener.enabled = false;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (m_LandHooked) { m_Controller.OnLanded -= HandleLanded; m_LandHooked = false; }
        }

        /// <summary>[v0.15.2 JUICE] Sahip yere indi: düşüş hızına orantılı kısa çökme (+ yüksekten düşüşte sarsıntı).</summary>
        void HandleLanded(float fall)
        {
            if (fall < 0.3f || m_Controller.IsGhost) return;
            float v = Mathf.Sqrt(2f * 9.81f * fall);
            float comfort = GameSettings.HeadBob ? 1f : 0.4f;
            m_DipVel -= Mathf.Clamp(v * landDipPerSpeed, 0.4f, 3.2f) * comfort;
            Fener.Visual.CameraShake.Punch(Mathf.Clamp(fall * 0.6f, 0.3f, 2f), 0f);
            if (fall > 2.2f) Fener.Visual.CameraShake.AddTrauma(Mathf.Clamp(0.12f + (fall - 2.2f) * 0.06f, 0f, 0.45f));
        }

        // [TELGRAF+OMUZ] kısa kamera sarsıntısı (omuz darbesi). Yalnız sahipte uygulanır.
        // [v0.15.2 JUICE] Artık merkezi travma sistemine (Visual/CameraShake) yönlenir; eski çağrı noktaları aynen çalışır.
        public void AddShake(float amount)
        {
            if (!IsOwner) return;
            Fener.Visual.CameraShake.AddTrauma(Mathf.Clamp01(amount));
            if (amount >= 0.4f) LastHitTime = Time.time;
        }
        /// <summary>[İFADE KAMERASI] Son sert sarsıntı (darbe/tokat/omuz) zamanı — ifade kamerası iptal olur.</summary>
        public float LastHitTime { get; private set; } = -100f;

        public void SetYaw(float yaw) { m_Yaw = yaw; }
        public void SetPitch(float pitch) { m_Pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit); }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) OwnerUpdate();
            else m_RemotePitch = Mathf.LerpAngle(m_RemotePitch, m_PitchNet.Value * 0.1f, 1f - Mathf.Exp(-15f * Time.deltaTime));
        }

        void OwnerUpdate()
        {
            UpdateCursor();
            var rag = m_Controller.Ragdoll;
            bool down = rag != null && rag.IsDown;
            Vector2 d = Fener.UI.PhotoMode.SelfieActive ? Vector2.zero : GameInput.LookDelta; // [LEFTOVERS] özçekimde fare kamerayı döndürür
            m_Pitch = Mathf.Clamp(m_Pitch - d.y, -pitchLimit, pitchLimit);
            if (!down)
            {
                m_Yaw += d.x;
                if (m_Yaw > 360f || m_Yaw < -360f) m_Yaw %= 360f;
            }
            short q = (short)Mathf.RoundToInt(m_Pitch * 10f);
            if (Mathf.Abs(q - m_PitchNet.Value) >= 5) m_PitchNet.Value = q;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            var rag = m_Controller.Ragdoll;
            if (rag != null && rag.IsDown) return;
            m_Controller.Body.MoveRotation(Quaternion.Euler(0f, m_Yaw, 0f));
        }

        void LateUpdate()
        {
            if (!IsSpawned || cameraRoot == null) return;
            float dt = Time.deltaTime;
            float targetEye = m_Controller.EyeHeight;
            m_EyeY = FenerUtil.Damp(m_EyeY, targetEye, 12f, dt);

            if (IsOwner)
            {
                var bal = GameBalance.Current;
                bool ghost = m_Controller.IsGhost;
                var rag = m_Controller.Ragdoll;
                bool down = rag != null && rag.IsDown;

                // [v0.15.2 JUICE] ağır yük hissi (fizikli taşıma; elde tutulan küçük eşya hariç). İki kişilikte yük paylaşılır.
                float load = 0f;
                var carry = m_Controller.Carry;
                var held = carry != null && !ghost && !down ? carry.HeldItem : null;
                if (held != null && !HeldItemView.IsHandHeld(held))
                {
                    load = held.RequiresTwo ? 1f : Mathf.Clamp01(held.Mass / Mathf.Max(1f, bal.heavyMassThreshold));
                    load = Mathf.Max(load, 0.2f);
                    if (held.HolderCount >= 2) load *= 0.6f;
                }
                if (held != m_LastHeld)
                {
                    // ağır eşyayı kaldırma anı: kısa "hık" (göz aşağı dürtülür, hafif çökme)
                    if (held != null && load > 0.3f) { Fener.Visual.CameraShake.Punch(1.4f * load, 0f); m_DipVel -= 0.6f * load; }
                    m_LastHeld = held;
                }
                m_Load = FenerUtil.Damp(m_Load, load, 4f, dt);

                // Kafa sallanması — [v0.15.2 JUICE] ayak sesleriyle aynı ritim (adım = yarım faz; ayak basınca en alçak nokta)
                bool bob = GameSettings.HeadBob && m_Controller.IsGrounded && !ghost && !down;
                float sp = m_Controller.PlanarSpeed;
                Vector3 bobTarget = Vector3.zero;
                float rollTarget = 0f;
                if (bob && sp > 0.5f)
                {
                    m_BobPhase = Mathf.PI * ((m_Controller.StepCount & 1) + m_Controller.StepProgress01);
                    float sp01 = sp / Mathf.Max(0.1f, bal.walkSpeed);
                    float amp = bobAmplitude * Mathf.Clamp(sp01, 0.5f, 1.5f) * (1f + 0.5f * m_Load) * (m_Controller.IsCrouching ? 0.6f : 1f);
                    bobTarget = new Vector3(Mathf.Cos(m_BobPhase) * amp * 0.6f, Mathf.Abs(Mathf.Sin(m_BobPhase)) * amp, 0f);
                    rollTarget = -Mathf.Cos(m_BobPhase) * bobRoll * Mathf.Clamp(sp01, 0.4f, 1.4f) * (1f + 2f * m_Load);
                }
                m_BobOffset = FenerUtil.Damp(m_BobOffset, bobTarget, 12f, dt);
                m_BobRollCur = FenerUtil.Damp(m_BobRollCur, rollTarget, 10f, dt);

                // iniş çökmesi (yay)
                if (dt > 0f)
                {
                    float h = Mathf.Min(dt, 1f / 30f);
                    m_DipVel += (-170f * m_Dip - 15f * m_DipVel) * h;
                    m_Dip = Mathf.Clamp(m_Dip + m_DipVel * h, -landDipMax, 0.06f);
                }
                if (ghost || down) { m_Dip = 0f; m_DipVel = 0f; }

                // yük: dönüşte gecikmeli yanal yatma + hafif yana kayma (sallanan yükün ataleti)
                float yawRate = dt > 0f ? Mathf.DeltaAngle(m_PrevYaw, m_Yaw) / dt : 0f;
                m_PrevYaw = m_Yaw;
                m_YawVel = FenerUtil.Damp(m_YawVel, yawRate, 6f, dt);
                m_CarryRoll = FenerUtil.Damp(m_CarryRoll, Mathf.Clamp(-m_YawVel * carryYawRoll * m_Load, -2.5f, 2.5f), 5f, dt);
                m_CarrySide = FenerUtil.Damp(m_CarrySide, Mathf.Clamp(-m_YawVel * 0.00025f * m_Load, -0.03f, 0.03f), 5f, dt);

                cameraRoot.localPosition = new Vector3(0f, m_EyeY, 0f);
                Quaternion lookRot = Quaternion.Euler(m_Pitch, m_Yaw, 0f);
                if (down)
                {
                    // Yere serilmişken gövdeyle birlikte savrul (komik), ama tamamen değil
                    Quaternion bodyRot = transform.rotation * Quaternion.Euler(m_Pitch, 0f, 0f);
                    cameraRoot.rotation = Quaternion.Slerp(lookRot, bodyRot, 0.55f);
                }
                else cameraRoot.rotation = lookRot;
                cameraRoot.position += cameraRoot.rotation * (m_BobOffset + new Vector3(m_CarrySide, -carryEyeDrop * m_Load, 0f)) + Vector3.up * m_Dip;

                // [v0.15.2 JUICE] merkezi sarsıntı (travma² × perlin + dürtme), ayar ve hayalet çarpanı CameraShake'te
                Fener.Visual.CameraShake.SetListener(cameraRoot.position);
                Fener.Visual.CameraShake.Evaluate(dt, ghost, out Vector3 shakeEuler, out Vector3 shakeOffset);
                cameraRoot.position += cameraRoot.rotation * shakeOffset;
                cameraRoot.rotation *= Quaternion.Euler(shakeEuler.x + carryPitch * m_Load, shakeEuler.y, shakeEuler.z + m_BobRollCur + m_CarryRoll);

                if (playerCamera != null)
                {
                    // koşu: hıza göre yumuşak açılma; çok hızlı uçuşta (mancınık/zipline) ek açılma
                    float sprintK = m_Controller.IsSprinting && !ghost ? Mathf.Clamp01((sp - bal.walkSpeed) / Mathf.Max(0.1f, bal.sprintSpeed - bal.walkSpeed)) : 0f;
                    float speedK = ghost ? 0f : Mathf.Clamp01((m_Controller.Velocity.magnitude - 10f) / 14f);
                    float fovTarget = GameSettings.Fov + sprintFovKick * Mathf.Max(sprintK, m_Controller.IsSprinting ? 0.35f : 0f) + speedFovKick * speedK;
                    m_Fov = FenerUtil.Damp(m_Fov, fovTarget, fovSmoothing, dt);
                    playerCamera.fieldOfView = m_Fov;
                }
            }
            else
            {
                cameraRoot.localPosition = new Vector3(0f, m_EyeY, 0f);
                cameraRoot.localRotation = Quaternion.Euler(m_RemotePitch, 0f, 0f);
            }
        }

        void UpdateCursor()
        {
            bool shouldLock = !InputBlocker.CursorUnlocked;
            if (shouldLock != m_CursorLocked || (shouldLock && Cursor.lockState != CursorLockMode.Locked))
            {
                m_CursorLocked = shouldLock;
                Cursor.lockState = shouldLock ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !shouldLock;
            }
        }
    }
}
