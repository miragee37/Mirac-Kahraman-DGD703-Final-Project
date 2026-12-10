// Oyuncu kökü: Rigidbody kapsül hareketi (yürü/koş+stamina/zıpla/çömel, eğim, hava kontrolü, kaygan zemin, düşük yerçekimi),
// sahip-otoriter NetworkTransform, hayalet uçuşu, ayak sesleri, yüksekten düşünce yere serilme. Ağ: takma ad, renk, şapka, hayalet, konuşuyor.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Network;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Player
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(CapsuleCollider))]
    [DefaultExecutionOrder(-50)]
    public class PlayerController : NetworkBehaviour
    {
        // ---------------------------------------------------------------- kayıt
        static readonly List<PlayerController> s_All = new List<PlayerController>();
        /// <summary>Doğmuş tüm oyuncular (her istemcide).</summary>
        public static IReadOnlyList<PlayerController> All => s_All;
        /// <summary>Bu bilgisayardaki oyuncu (yoksa null).</summary>
        public static PlayerController Local { get; private set; }
        public static event Action<PlayerController> OnPlayerSpawned;
        public static event Action<PlayerController> OnPlayerDespawned;
        public static event Action<PlayerController> OnLocalPlayerSpawned;

        public static PlayerController Get(ulong clientId)
        {
            for (int i = 0; i < s_All.Count; i++) if (s_All[i] != null && s_All[i].OwnerClientId == clientId) return s_All[i];
            return null;
        }

        // ---------------------------------------------------------------- küresel değiştiriciler (her istemcide yerel olarak ayarlanır)
        /// <summary>Düşük Yerçekimi: 0.5 → zıplama ≈ ×2.</summary>
        public static float GlobalGravityMultiplier = 1f;
        /// <summary>Sağlam Botlar: 1.15.</summary>
        public static float GlobalSpeedMultiplier = 1f;
        /// <summary>Kaygan Kayalar değiştiricisi: tüm zemin kaygan.</summary>
        public static bool GlobalSlippery = false;
        /// <summary>Sağlam Botlar: kayma yok (GlobalSlippery ve kaygan yüzeyleri iptal eder).</summary>
        public static bool NoSlip = false;
        /// <summary>Gameplay ek kayganlık sorgusu (ör. yakıt birikintisi bölgesi). null olabilir.</summary>
        public static Func<Vector3, bool> SlipperyQuery;

        // ---------------------------------------------------------------- ayarlar
        [Header("Kapsül")]
        [Tooltip("Ayakta boy (m)")] [SerializeField] float standingHeight = 1.8f;
        [Tooltip("Çömelme boyu (m)")] [SerializeField] float crouchHeight = 1.15f;
        [Tooltip("Hayalet boyu (m)")] [SerializeField] float ghostHeight = 0.8f;
        [Tooltip("Kapsül yarıçapı (m)")] [SerializeField] float radius = 0.35f;
        [Tooltip("Göz yüksekliği / boy oranı")] [SerializeField] float eyeHeightRatio = 0.9f;

        [Header("Zemin")]
        [Tooltip("Zemin algılama mesafesi (m)")] [SerializeField] float groundCheckDistance = 0.2f;
        [Tooltip("Basamak çıkma yüksekliği (m). Merdivenlere görünmez rampa koymak daha iyidir.")] [SerializeField] float stepHeight = 0.35f;
        [Tooltip("Kenardan düştükten sonra hâlâ zıplanabilen süre (sn)")] [SerializeField] float coyoteTime = 0.12f;
        [Tooltip("Zıplama tuşu tamponu (sn)")] [SerializeField] float jumpBuffer = 0.12f;

        [Header("Ayak sesi")]
        [Tooltip("Yürürken adım uzunluğu (m)")] [SerializeField] float strideWalk = 1.7f;
        [Tooltip("Koşarken adım uzunluğu (m)")] [SerializeField] float strideSprint = 2.3f;
        [Tooltip("Yüzey bulunamazsa varsayılan ses")] [SerializeField] string defaultFootstep = Sfx.FootstepSand;

        [Tooltip("Sürtünmesiz fizik malzemesi (boşsa çalışma anında oluşturulur)")]
        [SerializeField] PhysicsMaterial frictionlessMaterial;

        // ---------------------------------------------------------------- ağ değişkenleri
        readonly NetworkVariable<bool> m_IsGhost = new NetworkVariable<bool>(false);
        readonly NetworkVariable<FixedString64Bytes> m_Nickname = new NetworkVariable<FixedString64Bytes>(new FixedString64Bytes("Bekçi"));
        readonly NetworkVariable<int> m_ColorIndex = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_HatIndex = new NetworkVariable<int>(0);
        readonly NetworkVariable<bool> m_IsTalking = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> m_IsCrouching = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // [POLISH] bank oturağı: oturulan koltuk kimliği (-1 = ayakta). Sahip yazar, herkes görür (oturuş pozu).
        readonly NetworkVariable<int> m_Seat = new NetworkVariable<int>(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        Transform m_VisualRoot; float m_SeatBlend;
        public int SeatId => m_Seat.Value;
        public bool IsSeated => m_Seat.Value >= 0;

        /// <summary>Sahip: koltuğa otur (koltuk boşsa).</summary>
        public void SitLocal(int seatId)
        {
            if (!IsOwner || !IsSpawned || IsGhost || IsSeated) return;
            var s = Fener.Gameplay.SeatPoint.Get(seatId);
            if (s == null || s.IsTakenByOther(this)) return;
            if (Carry != null && Carry.IsCarrying) Carry.RequestDrop();
            m_Seat.Value = seatId;
            m_Body.linearVelocity = Vector3.zero;
            m_Body.isKinematic = true;
            transform.position = s.FeetPosition;
            if (Look != null) Look.SetYaw(s.Yaw);
        }

        /// <summary>[TELGRAF+OMUZ] Sahip: stamina harca (omuz atma). Bitirirse yorgun düşer.</summary>
        public void ConsumeStaminaLocal(float amount)
        {
            if (!IsOwner || amount <= 0f) return;
            Stamina = Mathf.Max(0f, Stamina - amount);
            m_StaminaRegenDelay = Mathf.Max(m_StaminaRegenDelay, 0.8f);
            if (Stamina <= 0f) IsExhausted = true;
        }

        // ---------------------------------------------------------------- [OMUZ v2] omuz hamlesi (dash yok)
        // Eski: tıklama anında +2.5 m/sn VelocityChange (havada sönmüyordu → Jett dash hissi).
        // Yeni: yalnız yerdeyken; birkaç FixedUpdate boyunca koşu hızından yumuşakça yavaşlayan "omuz kökleme".
        // Hamle asla hız EKLEMEZ (yalnız yavaşlatır), toplam ileri yol ≤ bashLungeDistance. Sahip-yetkili fizik → ağda ışınlanma yok.
        float m_BashLungeT = -1f, m_BashLungeDur, m_BashLungeV0;
        Vector3 m_BashLungeDir;
        const float BashLungeEndFraction = 0.25f; // hamle sonunda kalan hız oranı (sonra normal koşu devralır)

        /// <summary>Sahip: omuz hamlesi başlatılabilir mi (yerde, ayakta, oturmuyor, zıplamıyor).</summary>
        public bool CanBashLunge => IsOwner && IsSpawned && !IsGhost && !IsSeated && !ExternalControl && !MovementLocked
            && IsGrounded && m_JumpBufferTimer <= 0f && m_BashLungeT < 0f && (Ragdoll == null || !Ragdoll.IsDown);
        public bool IsBashLunging => m_BashLungeT >= 0f;

        /// <summary>Sahip: omuz hamlesini başlat. Havadaysa/uygun değilse false.</summary>
        public bool BeginBashLunge(Vector3 dir)
        {
            if (!CanBashLunge) return false;
            dir = FenerUtil.Flat(dir);
            if (dir.sqrMagnitude < 0.0001f) return false;
            dir.Normalize();
            var b = GameBalance.Current;
            float v0 = Mathf.Clamp(Vector3.Dot(FenerUtil.Flat(m_Body.linearVelocity), dir), 0f, b.sprintSpeed * 1.05f);
            m_BashLungeDir = dir;
            m_BashLungeV0 = v0;
            // yol = v0 * T * (k + (1-k)/2)  →  T = D / (v0 * (1+k)/2)
            m_BashLungeDur = Mathf.Clamp(b.bashLungeDistance / Mathf.Max(0.5f, v0 * (1f + BashLungeEndFraction) * 0.5f), 0.15f, 0.35f);
            m_BashLungeT = 0f;
            return true;
        }

        /// <summary>FixedUpdate (yerde): hamle süresince düzlem hızı değişimi. Yalnız yavaşlatır.</summary>
        Vector3 BashLungeDelta(Vector3 planeVel, Vector3 n, float dt)
        {
            m_BashLungeT += dt;
            float u = Mathf.Clamp01(m_BashLungeT / Mathf.Max(0.01f, m_BashLungeDur));
            if (u >= 1f) m_BashLungeT = -1f;
            float s = u * u * (3f - 2f * u);
            Vector3 dir = Vector3.ProjectOnPlane(m_BashLungeDir, n);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : m_BashLungeDir;
            float along = Mathf.Max(0f, Vector3.Dot(planeVel, dir));
            float spd = Mathf.Min(m_BashLungeV0 * Mathf.Lerp(1f, BashLungeEndFraction, s), along); // asla hızlanmaz
            return Vector3.ClampMagnitude(dir * spd - planeVel, 90f * dt);
        }

        /// <summary>[ŞİŞ] Sahip: bu zamana kadar (Time.time) stamina ×2 dolar, koşu ×0.5 harcar (kızarmış şiş).</summary>
        public float StaminaBoostUntil { get; set; }
        public bool HasStaminaBoost => Time.time < StaminaBoostUntil;

        /// <summary>Sahip: ayağa kalk (koltuğun önüne).</summary>
        public void StandLocal()
        {
            if (!IsOwner || !IsSeated) return;
            var s = Fener.Gameplay.SeatPoint.Get(m_Seat.Value);
            m_Seat.Value = -1;
            if (s != null) transform.position = FindStandSpot(s);
            m_Body.isKinematic = false;
            m_Body.linearVelocity = Vector3.zero;
            m_JumpBufferTimer = 0f;
        }

        // ---------------------------------------------------------------- bileşenler
        Rigidbody m_Body;
        CapsuleCollider m_Capsule;
        Collider[] m_Colliders;
        NetworkTransform m_NetTransform;
        public Rigidbody Body => m_Body;
        public CapsuleCollider Capsule => m_Capsule;
        /// <summary>Oyuncunun tüm collider'ları (eşya çarpışma yoksayma için).</summary>
        public Collider[] Colliders => m_Colliders;
        public PlayerLook Look { get; private set; }
        public PlayerInteractor Interactor { get; private set; }
        public PlayerCarry Carry { get; private set; }
        public PlayerRagdoll Ragdoll { get; private set; }
        public PlayerLife Life { get; private set; }
        public PlayerInventory Inventory { get; private set; }
        public PlayerCosmetics Cosmetics { get; private set; }
        public PlayerEmotes Emotes { get; private set; }
        public GhostPowers Ghost { get; private set; }

        // ---------------------------------------------------------------- durum
        public bool IsGhost => m_IsGhost.Value;
        public string Nickname => m_Nickname.Value.ToString();
        public int ColorIndex => m_ColorIndex.Value;
        public int HatIndex => m_HatIndex.Value;
        public bool IsTalking => m_IsTalking.Value;
        public bool IsCrouching => m_IsCrouching.Value;
        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public Vector3 GroundNormal { get; private set; } = Vector3.up;
        public Collider GroundCollider { get; private set; }
        public float Stamina { get; private set; }
        public float Stamina01 => Stamina / Mathf.Max(0.01f, GameBalance.Current.staminaMax);
        public bool IsExhausted { get; private set; }
        /// <summary>Dünya hızı (sahipte Rigidbody, diğerlerinde konum farkından tahmin).</summary>
        public Vector3 Velocity { get; private set; }
        public float PlanarSpeed => FenerUtil.Flat(Velocity).magnitude;
        public float CurrentHeight => m_Capsule != null ? m_Capsule.height : standingHeight;
        /// <summary>Ayak noktasından göz yüksekliği (m).</summary>
        public float EyeHeight => IsGhost ? ghostHeight * 0.6f : CurrentHeight * eyeHeightRatio + (IsSpawned && IsSeated ? m_SeatRootOff.y - 0.09f : 0f); // [A-liste] bankta +0.15 (eskisi gibi), koltuk yüksekliğine göre
        /// <summary>Gameplay ek hız çarpanı (ör. suda yavaşlama). Sahipte uygulanır.</summary>
        public float SpeedMultiplier { get; set; } = 1f;
        /// <summary>[M4] Soğuk barı (PlayerCold): hız ve stamina dolum çarpanları. Sahipte uygulanır.</summary>
        public float ColdSpeedMultiplier { get; set; } = 1f;
        public float ColdStaminaRegenMultiplier { get; set; } = 1f;
        /// <summary>[POLISH] Bu zamana kadar kısa yavaşlama (%15; çalılık).</summary>
        public float TransientSlowUntil { get; set; }
        /// <summary>Sahip: hareket kilidi (sonuç ekranı vb.).</summary>
        public bool MovementLocked { get; set; }
        /// <summary>[M2] Sahip: konum başka bir sistemde (mancınık sepeti). Hareket fiziği ve girdi tamamen atlanır; bakış serbest.</summary>
        public bool ExternalControl { get; set; }
        /// <summary>Son düşüş yüksekliği (m), istatistik için.</summary>
        public float LastFallHeight { get; private set; }
        /// <summary>[v0.15.2 JUICE] Adım uzunluğu (m; koşu/çömelme dahil) — ayak sesiyle aynı hesap.</summary>
        public float CurrentStride => (IsSprinting ? strideSprint : strideWalk) * (IsCrouching ? 0.75f : 1f);
        /// <summary>[v0.15.2 JUICE] Bir sonraki ayak sesine ilerleme (0 = ayak yere bastı … 1). Kafa sallanması bu ritme bağlı.</summary>
        public float StepProgress01 => Mathf.Clamp01(m_StepAccum / Mathf.Max(0.1f, CurrentStride));
        /// <summary>[v0.15.2 JUICE] Atılan adım sayısı (yerel sayaç; sol/sağ salınım yönü için).</summary>
        public int StepCount { get; private set; }

        public event Action<bool> OnGhostChanged;
        public event Action OnCosmeticsChanged;
        public event Action<string> OnNicknameChanged;
        public event Action<bool> OnTalkingChanged;
        /// <summary>Sahipte: yere indi (düşüş yüksekliği).</summary>
        public event Action<float> OnLanded;

        Vector2 m_MoveInput;
        bool m_SprintInput, m_CrouchInput;
        float m_JumpBufferTimer, m_LastGroundedTime = -10f, m_StaminaRegenDelay;
        bool m_JumpedThisAirborne;
        float m_AirHighestY;
        bool m_WasGrounded = true;
        Vector3 m_LastPos;
        float m_StepAccum;
        readonly RaycastHit[] m_Hits = new RaycastHit[12];
        static readonly Dictionary<Collider, string> s_SurfaceCache = new Dictionary<Collider, string>();

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake()
        {
            m_Body = GetComponent<Rigidbody>();
            m_Capsule = GetComponent<CapsuleCollider>();
            m_NetTransform = GetComponent<NetworkTransform>();
            if (m_NetTransform != null)
            {
                m_NetTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
                m_NetTransform.SyncScaleX = m_NetTransform.SyncScaleY = m_NetTransform.SyncScaleZ = false;
                m_NetTransform.Interpolate = true;
            }
            Look = GetComponent<PlayerLook>();
            Interactor = GetComponent<PlayerInteractor>();
            Carry = GetComponent<PlayerCarry>();
            Ragdoll = GetComponent<PlayerRagdoll>();
            Life = GetComponent<PlayerLife>();
            Inventory = GetComponent<PlayerInventory>();
            Cosmetics = GetComponent<PlayerCosmetics>();
            Emotes = GetComponent<PlayerEmotes>();
            Ghost = GetComponent<GhostPowers>();

            m_Capsule.radius = radius;
            SetCapsuleHeight(standingHeight);
            if (frictionlessMaterial == null)
            {
                frictionlessMaterial = new PhysicsMaterial("PlayerFrictionless")
                {
                    dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum, bounceCombine = PhysicsMaterialCombine.Minimum
                };
            }
            m_Capsule.sharedMaterial = frictionlessMaterial;
            m_Colliders = GetComponentsInChildren<Collider>(true);

            m_Body.useGravity = false;
            m_Body.constraints = RigidbodyConstraints.FreezeRotation;
            m_Body.linearDamping = 0f;
            m_Body.angularDamping = 0.5f;
            if (m_Body.mass < 50f) m_Body.mass = 70f;
            m_Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            gameObject.layer = Layers.Player;
            Stamina = GameBalance.Current.staminaMax;
            m_LastPos = transform.position;
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_LastPos = transform.position;

            if (IsOwner)
            {
                Local = this;
                m_Body.isKinematic = false;
                m_Body.interpolation = RigidbodyInterpolation.Interpolate;
            }
            else
            {
                m_Body.isKinematic = true;
                m_Body.interpolation = RigidbodyInterpolation.None;
            }

            if (IsServer)
            {
                var payload = ConnectionManager.Instance != null ? ConnectionManager.Instance.GetPayload(OwnerClientId) : null;
                if (payload == null && IsOwner) payload = ConnectionPayload.FromLocalProfile(0);
                if (payload != null)
                {
                    m_Nickname.Value = new FixedString64Bytes(TrimToBytes(payload.nickname, 60));
                    m_ColorIndex.Value = Mathf.Clamp(payload.colorIndex, 0, 7);
                    m_HatIndex.Value = Mathf.Clamp(payload.hatIndex, -1, 7);
                }
                else m_Nickname.Value = new FixedString64Bytes("Bekçi " + OwnerClientId);
            }

            m_IsGhost.OnValueChanged += HandleGhostChanged;
            m_ColorIndex.OnValueChanged += HandleCosmeticChanged;
            m_HatIndex.OnValueChanged += HandleCosmeticChanged;
            m_Nickname.OnValueChanged += HandleNicknameChanged;
            m_IsTalking.OnValueChanged += HandleTalkingChanged;
            m_IsCrouching.OnValueChanged += HandleCrouchChanged;

            ApplyGhostPhysics(m_IsGhost.Value);
            if (m_IsCrouching.Value && !IsGhost) SetCapsuleHeight(crouchHeight);
            OnCosmeticsChanged?.Invoke();

            // Mevcut eşyalarla çarpışma yoksaymalarını tazele (geç katılım)
            foreach (var g in Fener.Items.Grabbable.All) if (g != null) g.RefreshCollisionIgnores();

            OnPlayerSpawned?.Invoke(this);
            if (IsOwner) OnLocalPlayerSpawned?.Invoke(this);
            Sfx.Play(Sfx.PlayerJoin, transform.position, IsOwner ? 0f : 0.8f);
        }

        public override void OnNetworkDespawn()
        {
            m_IsGhost.OnValueChanged -= HandleGhostChanged;
            m_ColorIndex.OnValueChanged -= HandleCosmeticChanged;
            m_HatIndex.OnValueChanged -= HandleCosmeticChanged;
            m_Nickname.OnValueChanged -= HandleNicknameChanged;
            m_IsTalking.OnValueChanged -= HandleTalkingChanged;
            m_IsCrouching.OnValueChanged -= HandleCrouchChanged;
            s_All.Remove(this);
            if (Local == this) Local = null;
            if (!IsOwner) Sfx.Play(Sfx.PlayerLeave, transform.position, 0.8f);
            OnPlayerDespawned?.Invoke(this);
        }

        public override void OnDestroy()
        {
            s_All.Remove(this);
            if (Local == this) Local = null;
            base.OnDestroy();
        }

        static string TrimToBytes(string s, int maxBytes)
        {
            if (string.IsNullOrEmpty(s)) return "Bekçi";
            while (System.Text.Encoding.UTF8.GetByteCount(s) > maxBytes && s.Length > 1) s = s.Substring(0, s.Length - 1);
            return s;
        }

        void HandleGhostChanged(bool prev, bool cur)
        {
            ApplyGhostPhysics(cur);
            OnGhostChanged?.Invoke(cur);
        }
        void HandleCosmeticChanged(int a, int b) => OnCosmeticsChanged?.Invoke();
        void HandleNicknameChanged(FixedString64Bytes a, FixedString64Bytes b) => OnNicknameChanged?.Invoke(b.ToString());
        void HandleTalkingChanged(bool a, bool b) => OnTalkingChanged?.Invoke(b);
        void HandleCrouchChanged(bool a, bool b) { if (!IsOwner && !IsGhost) SetCapsuleHeight(b ? crouchHeight : standingHeight); }

        void ApplyGhostPhysics(bool ghost)
        {
            Layers.SetColliderLayers(gameObject, ghost ? Layers.Ghost : Layers.Player);
            SetCapsuleHeight(ghost ? ghostHeight : (m_IsCrouching.Value ? crouchHeight : standingHeight));
            if (ghost) m_Capsule.radius = Mathf.Min(radius, 0.3f); else m_Capsule.radius = radius;
            if (IsOwner && IsSpawned)
            {
                m_Body.constraints = RigidbodyConstraints.FreezeRotation;
                if (ghost)
                {
                    transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                    if (m_IsCrouching.Value) m_IsCrouching.Value = false;
                }
            }
        }

        void SetCapsuleHeight(float h)
        {
            h = Mathf.Max(h, radius * 2f + 0.01f);
            m_Capsule.height = h;
            m_Capsule.center = new Vector3(0f, h * 0.5f, 0f);
        }

        // ---------------------------------------------------------------- güncelleme
        void Update()
        {
            if (!IsSpawned) return;
            float dt = Time.deltaTime;

            if (IsOwner)
            {
                // [POLISH] oturan: hareket/zıplama/hayalet/devrilme → kalk
                if (IsSeated && (IsGhost || (Ragdoll != null && Ragdoll.IsDown) || (!MovementLocked && (GameInput.Move.sqrMagnitude > 0.2f || GameInput.JumpPressed)))) StandLocal();
                if (IsSeated && GameInput.InteractPressed && (Interactor == null || Interactor.CurrentInteractable == null)) StandLocal();
                bool canMove = !MovementLocked && !ExternalControl && (Ragdoll == null || !Ragdoll.IsDown) && !IsSeated;
                m_MoveInput = canMove ? GameInput.Move : Vector2.zero;
                m_SprintInput = canMove && GameInput.SprintHeld;
                m_CrouchInput = canMove && GameInput.CrouchHeld && !IsGhost;
                if (canMove && GameInput.JumpPressed) m_JumpBufferTimer = jumpBuffer;
                else m_JumpBufferTimer -= dt;
                UpdateCrouch();
                Velocity = m_Body.linearVelocity;
            }
            else if (dt > 0f)
            {
                Vector3 v = (transform.position - m_LastPos) / dt;
                if (v.sqrMagnitude > 40f * 40f) v = Vector3.zero; // ışınlanma
                Velocity = Vector3.Lerp(Velocity, v, 1f - Mathf.Exp(-12f * dt));
                // Uzak oyuncu zemin tahmini (ayak sesi ve animasyon için)
                RaycastHit rh = default;
                IsGrounded = !IsGhost && Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out rh, 0.6f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
                if (IsGrounded) GroundCollider = rh.collider;
                IsSprinting = PlanarSpeed > GameBalance.Current.walkSpeed * 1.15f;
            }
            UpdateSeatPose(dt);
            m_LastPos = transform.position;
            UpdateFootsteps(dt);
        }

        /// <summary>[POLISH] Oturuş pozu (herkeste): görsel kök aşağı ve hafif öne iner.</summary>
        void UpdateSeatPose(float dt)
        {
            if (m_VisualRoot == null) m_VisualRoot = transform.Find("Visual");
            if (m_VisualRoot == null) return;
            float prev = m_SeatBlend;
            m_SeatBlend = Mathf.MoveTowards(m_SeatBlend, IsSeated && !IsGhost ? 1f : 0f, dt * 5f);
            if (prev <= 0f && m_SeatBlend <= 0f) return; // ayaktayken görsele dokunma
            // [A-liste] koltuk başına ayar: kalça oturağın üstünde (SeatPoint.seatHeight), sırtlığa göre geride (hipBack).
            // Koltuk verisi sahnede sabit, SeatId ağ değişkeni → her istemcide aynı poz. Kalkarken son koltuğun değerleriyle söner.
            if (IsSeated)
            {
                var s = Fener.Gameplay.SeatPoint.Get(m_Seat.Value);
                if (s != null) { m_SeatRootOff = s.VisualRootOffset; m_SeatFootOff = s.FootOffset; }
            }
            m_VisualRoot.localPosition = m_SeatRootOff * m_SeatBlend;
            m_VisualRoot.localRotation = Quaternion.Euler(Fener.Gameplay.SeatPoint.RootTiltDeg * m_SeatBlend, 0f, 0f);
        }

        Vector3 m_SeatRootOff = new Vector3(0f, 0.24f, -0.08f), m_SeatFootOff = new Vector3(0f, -0.1f, 0.34f);
        /// <summary>[A-liste] Oturulan koltuğun bot ofseti (PlayerEmotes kullanır).</summary>
        public Vector3 SeatFootOffset => m_SeatFootOff;

        /// <summary>[A-liste] Kalkış noktası: önce koltuğun önü, doluysa (masa vb.) yanlar, sonra arkası.</summary>
        Vector3 FindStandSpot(Fener.Gameplay.SeatPoint s)
        {
            Vector3 p = s.FeetPosition, f = -s.transform.forward, r = s.transform.right;
            f.y = 0f; r.y = 0f; f.Normalize(); r.Normalize();
            Vector3[] cands = { s.StandPosition, p + r * 0.8f + Vector3.up * 0.05f, p - r * 0.8f + Vector3.up * 0.05f, p - f * 0.8f + Vector3.up * 0.05f };
            float rad = radius * 0.9f;
            foreach (var c in cands)
            {
                Vector3 a = c + Vector3.up * (rad + 0.08f), b = c + Vector3.up * Mathf.Max(rad + 0.1f, standingHeight - rad);
                if (!Physics.CheckCapsule(a, b, rad, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return c;
            }
            return s.StandPosition;
        }

        void UpdateCrouch()
        {
            if (IsGhost) return;
            bool want = m_CrouchInput;
            bool cur = m_IsCrouching.Value;
            if (want == cur) return;
            if (!want)
            {
                // Ayağa kalkmak için tavan kontrolü
                float castDist = standingHeight - crouchHeight;
                Vector3 o = transform.position + Vector3.up * (crouchHeight - radius);
                if (Physics.SphereCast(o, radius * 0.9f, Vector3.up, out _, castDist, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            }
            m_IsCrouching.Value = want;
            SetCapsuleHeight(want ? crouchHeight : standingHeight);
        }

        // [LEFTOVERS] Koşarken kaya/duvara dalınca: geri sekip kısa sersemleme (1–1.5 sn) + yıldızlar. Yürürken/sürtünürken tetiklenmez.
        Vector3 m_PrevFlatVel; float m_BonkCooldown;
        /// <summary>Oto-test botları ağaç kenarından dolaşırken sürekli sersemlemesin diye kapatılabilir.</summary>
        public static bool BonkEnabled = true;
        void OnCollisionEnter(Collision c)
        {
            if (!BonkEnabled || !IsSpawned || !IsOwner || IsGhost || IsSeated || Ragdoll == null || Ragdoll.IsDown || m_BonkCooldown > 0f) return;
            if (!IsSprinting || (Carry != null && Carry.IsCarrying)) return; // taşırken düşürme cezası yok
            var b = GameBalance.Current;
            float speed = m_PrevFlatVel.magnitude;
            if (speed < b.sprintSpeed * 0.9f) return;
            if (c.rigidbody != null && !c.rigidbody.isKinematic) return; // eşya / oyuncu değil, sabit engel
            int layer = c.collider.gameObject.layer;
            if (layer != Layers.Default && layer != Layers.Environment) return;
            Vector3 n = Vector3.zero; int cnt = c.contactCount; float maxY = -999f;
            for (int i = 0; i < cnt; i++) { var cp = c.GetContact(i); n += cp.normal; maxY = Mathf.Max(maxY, cp.point.y); }
            if (maxY < transform.position.y + 0.55f) return; // basamak/taş kenarı (ayak hizası) sayılmaz, gövde hizasında çarpma
            if (cnt == 0 || Mathf.Abs(n.normalized.y) > 0.45f) return; // zemin / rampa
            Vector3 nf = FenerUtil.Flat(n).normalized;
            if (Mathf.Abs(Vector3.Dot(m_PrevFlatVel / speed, nf)) < 0.88f) return; // sıyırma değil, kafa kafaya
            m_BonkCooldown = 3f;
            Vector3 back = -m_PrevFlatVel / speed;
            Ragdoll.Knockdown(back * 3.2f + Vector3.up * 2.2f, 1.2f);
            BonkFxRpc();
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BonkFxRpc()
        {
            Fener.Visual.ParticlePresets.SpawnDizzyStars(transform, 1.8f);
            Sfx.Play("oof", transform.position + Vector3.up * 1.2f);
            if (IsOwner && Look != null) Look.AddShake(0.8f);
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;
            float dt = Time.fixedDeltaTime;
            var b = GameBalance.Current;
            m_BonkCooldown -= dt;
            if (ExternalControl) { IsGrounded = true; m_WasGrounded = true; m_AirHighestY = transform.position.y; return; } // [M2] mancınık sepeti
            if (!IsGhost && (Ragdoll == null || !Ragdoll.IsDown)) m_PrevFlatVel = FenerUtil.Flat(m_Body.linearVelocity);

            if (IsSeated)
            {
                var seat = Fener.Gameplay.SeatPoint.Get(m_Seat.Value);
                if (seat != null) transform.position = seat.FeetPosition;
                return;
            }
            if (IsGhost) { GhostMove(dt, b); return; }

            GroundCheck(b);
            float gScale = b.playerGravityScale * GlobalGravityMultiplier;
            Vector3 gravity = Physics.gravity * gScale;

            if (Ragdoll != null && Ragdoll.IsDown)
            {
                m_BashLungeT = -1f; // [OMUZ v2]
                m_Body.AddForce(gravity, ForceMode.Acceleration);
                TrackFall(b);
                return;
            }

            // Stamina
            bool moving = m_MoveInput.sqrMagnitude > 0.01f;
            bool wantSprint = m_SprintInput && moving && m_MoveInput.y > -0.1f && !m_IsCrouching.Value;
            if (IsExhausted && Stamina >= b.staminaMax * b.staminaResumeFraction) IsExhausted = false;
            IsSprinting = wantSprint && !IsExhausted && Stamina > 0f && !(Carry != null && Carry.BlocksSprint); // [SOLO] iki kişilik eşyayla tek başına koşu yok
            if (IsSprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - dt * (HasStaminaBoost ? 0.5f : 1f));
                m_StaminaRegenDelay = 0.6f;
                if (Stamina <= 0f) IsExhausted = true;
            }
            else if (moving && Carry != null && Carry.DrainsStamina)
            {
                // [SOLO] yardımcısız ağır taşıma: yürürken stamina azar azar gider (bitince yük daha da yavaşlar)
                Stamina = Mathf.Max(0f, Stamina - dt * b.soloHeavyStaminaDrain);
                m_StaminaRegenDelay = 0.6f;
                if (Stamina <= 0f) IsExhausted = true;
            }
            else
            {
                m_StaminaRegenDelay -= dt;
                if (m_StaminaRegenDelay <= 0f) Stamina = Mathf.Min(b.staminaMax, Stamina + b.staminaRegen * dt * (HasStaminaBoost ? 2f : 1f) * Mathf.Max(0f, ColdStaminaRegenMultiplier));
            }

            float speed = m_IsCrouching.Value ? b.crouchSpeed : (IsSprinting ? b.sprintSpeed : b.walkSpeed);
            speed *= GlobalSpeedMultiplier * Mathf.Max(0f, SpeedMultiplier) * Mathf.Max(0f, ColdSpeedMultiplier);
            if (Time.time < TransientSlowUntil) speed *= 0.85f;
            if (Carry != null) speed *= Carry.CarrySpeedMultiplier;

            float yaw = Look != null ? Look.Yaw : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 wish = yawRot * new Vector3(m_MoveInput.x, 0f, m_MoveInput.y);
            float inputMag = Mathf.Clamp01(wish.magnitude);
            if (inputMag > 0.001f) wish /= wish.magnitude;

            bool slippery = IsSlipperyHere();
            Vector3 vel = m_Body.linearVelocity;

            if (IsGrounded)
            {
                Vector3 n = GroundNormal;
                Vector3 planeVel = Vector3.ProjectOnPlane(vel, n);
                Vector3 target = inputMag > 0.001f ? Vector3.ProjectOnPlane(wish, n).normalized * speed * inputMag : Vector3.zero;
                float control = slippery ? b.slipperyControl : 1f;
                Vector3 delta = Vector3.ClampMagnitude(target - planeVel, b.groundAcceleration * control * dt);
                if (m_BashLungeT >= 0f) delta = BashLungeDelta(planeVel, n, dt); // [OMUZ v2] hamle girişi devralır
                m_Body.AddForce(delta, ForceMode.VelocityChange);

                // Eğimde kaymayı önle: yerçekiminin sadece normal bileşeni (kayganda tamamı)
                if (slippery) m_Body.AddForce(gravity, ForceMode.Acceleration);
                else m_Body.AddForce(Vector3.Project(gravity, n), ForceMode.Acceleration);

                // Zemine yapış (yokuş aşağı sekmeyi azalt)
                if (m_JumpBufferTimer <= 0f && Vector3.Dot(vel, n) > 0.1f && Vector3.Dot(vel, n) < 2f)
                    m_Body.AddForce(-n * Vector3.Dot(vel, n) * 0.5f, ForceMode.VelocityChange);

                if (inputMag > 0.1f) TryStepUp(wish, dt);
            }
            else
            {
                m_BashLungeT = -1f; // [OMUZ v2] havaya çıkınca hamle biter (havada itiş yok)
                Vector3 horiz = FenerUtil.Flat(vel);
                Vector3 target = wish * speed * inputMag;
                Vector3 delta = target - horiz;
                // Havada sadece istenen yönde ivmelen (momentum korunur)
                if (inputMag < 0.01f) delta = Vector3.zero;
                delta = Vector3.ClampMagnitude(delta, b.groundAcceleration * b.airControl * dt);
                m_Body.AddForce(delta, ForceMode.VelocityChange);
                m_Body.AddForce(gravity, ForceMode.Acceleration);
            }

            // Zıplama
            bool canJump = (IsGrounded || Time.time - m_LastGroundedTime < coyoteTime) && !m_JumpedThisAirborne && m_BashLungeT < 0f // [OMUZ v2] hamlede zıplama yok
                && !(Carry != null && Carry.BlocksJump); // [SOLO] yardımcısız ağır taşımada zıplama yok
            if (m_JumpBufferTimer > 0f && canJump && !m_IsCrouching.Value)
            {
                m_JumpBufferTimer = 0f;
                m_JumpedThisAirborne = true;
                float g0 = Physics.gravity.magnitude * b.playerGravityScale; // düşük yerçekiminde aynı hız → daha yüksek zıplama
                float jumpV = Mathf.Sqrt(2f * g0 * b.jumpHeight);
                if (Carry != null && Carry.IsCarrying && Carry.HeldItem != null && Carry.HeldItem.RequiresTwo) jumpV *= 0.5f;
                Vector3 v2 = m_Body.linearVelocity;
                v2.y = Mathf.Max(v2.y, 0f) + jumpV;
                m_Body.linearVelocity = v2;
                IsGrounded = false;
                m_LastGroundedTime = -10f;
                PlayNetSound(Sfx.Jump, transform.position, 0.7f);
            }

            TrackFall(b);
        }

        void GhostMove(float dt, GameBalance b)
        {
            IsGrounded = false;
            Quaternion look = Look != null ? Look.LookRotation : transform.rotation;
            Vector3 wish = look * new Vector3(m_MoveInput.x, 0f, m_MoveInput.y);
            if (GameInput.JumpHeld) wish += Vector3.up;
            if (GameInput.CrouchHeld) wish -= Vector3.up;
            if (MovementLocked) wish = Vector3.zero;
            wish = Vector3.ClampMagnitude(wish, 1f);
            float speed = b.ghostFlySpeed * (m_SprintInput ? 1.5f : 1f);
            Vector3 target = wish * speed;
            // Hafif süzülme
            target.y += Mathf.Sin(Time.time * 2f) * 0.15f;
            Vector3 v = Vector3.Lerp(m_Body.linearVelocity, target, 1f - Mathf.Exp(-6f * dt));
            m_Body.linearVelocity = v;
            m_WasGrounded = false;
            m_AirHighestY = transform.position.y;
        }

        void GroundCheck(GameBalance b)
        {
            float r = m_Capsule.radius * 0.95f;
            Vector3 origin = transform.position + Vector3.up * (r + 0.05f);
            int count = Physics.SphereCastNonAlloc(origin, r, Vector3.down, m_Hits, groundCheckDistance + 0.05f, Layers.GroundMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; RaycastHit bestHit = default; bool found = false;
            var held = Carry != null ? Carry.HeldItem : null;
            for (int i = 0; i < count; i++)
            {
                var h = m_Hits[i];
                if (h.collider == null || h.collider.attachedRigidbody == m_Body) continue;
                if (held != null && h.collider.transform.IsChildOf(held.transform)) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) continue; // başlangıçta içinde
                if (h.distance < best) { best = h.distance; bestHit = h; found = true; }
            }
            bool grounded = false;
            if (found)
            {
                float angle = Vector3.Angle(bestHit.normal, Vector3.up);
                if (angle <= b.maxSlopeAngle && m_Body.linearVelocity.y < 3.5f)
                {
                    grounded = true;
                    GroundNormal = bestHit.normal;
                    GroundCollider = bestHit.collider;
                }
            }
            if (!grounded) { GroundNormal = Vector3.up; }
            IsGrounded = grounded;
            if (grounded) { m_LastGroundedTime = Time.time; if (m_Body.linearVelocity.y <= 0.1f) m_JumpedThisAirborne = false; }
        }

        void TryStepUp(Vector3 wish, float dt)
        {
            if (stepHeight <= 0.01f) return;
            Vector3 feet = transform.position;
            float probe = m_Capsule.radius + 0.12f;
            // Ayak hizasında engel var, basamak yüksekliğinin üstünde yok → yukarı it
            if (!Physics.Raycast(feet + Vector3.up * 0.06f, wish, out var low, probe, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            if (Vector3.Angle(low.normal, Vector3.up) < 60f) return; // zaten rampa
            if (Physics.Raycast(feet + Vector3.up * (stepHeight + 0.05f), wish, probe + 0.1f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            // Basamağın üstü yürünebilir mi?
            Vector3 top = feet + wish * probe + Vector3.up * (stepHeight + 0.1f);
            if (!Physics.Raycast(top, Vector3.down, out var topHit, stepHeight + 0.1f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            float rise = topHit.point.y - feet.y;
            if (rise <= 0.02f || rise > stepHeight) return;
            Vector3 v = m_Body.linearVelocity;
            float needed = Mathf.Sqrt(2f * Physics.gravity.magnitude * rise) * 0.9f + 0.5f;
            if (v.y < needed) { v.y = needed; m_Body.linearVelocity = v; }
        }

        void TrackFall(GameBalance b)
        {
            float y = transform.position.y;
            if (!IsGrounded)
            {
                if (m_WasGrounded) m_AirHighestY = y;
                else m_AirHighestY = Mathf.Max(m_AirHighestY, y);
            }
            else if (!m_WasGrounded)
            {
                float fall = m_AirHighestY - y;
                LastFallHeight = fall;
                float eff = fall * GlobalGravityMultiplier;
                if (eff > b.fallKnockdownHeight && Ragdoll != null && !Ragdoll.IsDown)
                    Ragdoll.Knockdown(Vector3.zero, b.knockdownDuration);
                else if (fall > 0.8f) PlayNetSound(Sfx.Land, transform.position, Mathf.Clamp01(fall / 4f));
                OnLanded?.Invoke(fall);
            }
            m_WasGrounded = IsGrounded;
        }

        bool IsSlipperyHere()
        {
            if (NoSlip) return false;
            if (GlobalSlippery) return true;
            if (SlipperyQuery != null && SlipperyQuery(transform.position)) return true;
            var c = GroundCollider;
            if (c == null) return false;
            var m = c.sharedMaterial;
            if (m != null && m.dynamicFriction < 0.05f && m.name.IndexOf("slip", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            string t = c.tag;
            return t == "Slippery";
        }

        // ---------------------------------------------------------------- ayak sesleri (tüm istemciler yerel)
        void UpdateFootsteps(float dt)
        {
            if (IsGhost || !IsGrounded) { m_StepAccum = Mathf.Min(m_StepAccum, 0.6f); return; }
            if (Ragdoll != null && Ragdoll.IsDown) return;
            float sp = PlanarSpeed;
            if (sp < 0.6f) return;
            m_StepAccum += sp * dt;
            float stride = IsSprinting ? strideSprint : strideWalk;
            if (IsCrouching) stride *= 0.75f;
            if (m_StepAccum < stride) return;
            m_StepAccum = 0f;
            StepCount++;
            string id = GetSurfaceSound(GroundCollider);
            float vol = IsCrouching ? 0.25f : (IsSprinting ? 0.9f : 0.6f);
            if (IsOwner) vol *= 0.7f;
            Sfx.Play(id, transform.position, vol, UnityEngine.Random.Range(0.9f, 1.1f));
        }

        string GetSurfaceSound(Collider c)
        {
            if (c == null) return defaultFootstep;
            if (s_SurfaceCache.TryGetValue(c, out var cached)) return cached;
            string id = ClassifySurface(c.tag) ?? (c.sharedMaterial != null ? ClassifySurface(c.sharedMaterial.name) : null) ?? ClassifySurface(c.gameObject.name);
            if (id == null)
            {
                var r = c.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null) id = ClassifySurface(r.sharedMaterial.name);
            }
            if (id == null && c.transform.parent != null) id = ClassifySurface(c.transform.parent.name);
            if (id == null) id = defaultFootstep;
            if (s_SurfaceCache.Count > 512) s_SurfaceCache.Clear();
            s_SurfaceCache[c] = id;
            return id;
        }

        static string ClassifySurface(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            s = s.ToLowerInvariant();
            if (s.Contains("wood") || s.Contains("plank") || s.Contains("ahşap") || s.Contains("ahsap") || s.Contains("tahta") || s.Contains("pier") || s.Contains("iskele") || s.Contains("floor")) return Sfx.FootstepWood;
            if (s.Contains("stone") || s.Contains("rock") || s.Contains("taş") || s.Contains("tas_") || s.Contains("kaya") || s.Contains("gravel") || s.Contains("çakıl") || s.Contains("cakil") || s.Contains("path") || s.Contains("metal") || s.Contains("stair")) return Sfx.FootstepStone;
            if (s.Contains("sand") || s.Contains("kum") || s.Contains("beach") || s.Contains("grass") || s.Contains("çim") || s.Contains("terrain") || s.Contains("ground")) return Sfx.FootstepSand;
            return null;
        }

        // ---------------------------------------------------------------- yardımcılar
        /// <summary>Gözden ileri raycast (kendi collider'ları ve tutulan eşya hariç).</summary>
        public bool RaycastFromEyes(float range, out RaycastHit hit, float sphereRadius = 0f, int mask = 0)
        {
            if (mask == 0) mask = Layers.InteractMask;
            Vector3 o = Look != null ? Look.LookOrigin : transform.position + Vector3.up * EyeHeight;
            Vector3 d = Look != null ? Look.LookDirection : transform.forward;
            int n = sphereRadius > 0f
                ? Physics.SphereCastNonAlloc(o, sphereRadius, d, m_Hits, range, mask, QueryTriggerInteraction.Collide)
                : Physics.RaycastNonAlloc(o, d, m_Hits, range, mask, QueryTriggerInteraction.Collide);
            float best = float.MaxValue; hit = default; bool found = false;
            var held = Carry != null ? Carry.HeldItem : null;
            for (int i = 0; i < n; i++)
            {
                var h = m_Hits[i];
                if (h.collider == null) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (held != null && h.collider.transform.IsChildOf(held.transform)) continue;
                if (h.collider.isTrigger && h.collider.GetComponentInParent<IInteractable>() == null) continue;
                if (h.distance <= 0f && h.point == Vector3.zero) { h.point = o; }
                if (h.distance < best) { best = h.distance; hit = h; found = true; }
            }
            return found;
        }

        /// <summary>Sesi yerelde çalar ve diğer herkese iletir (sahip istemciden çağrılır).</summary>
        public void PlayNetSound(string id, Vector3 pos, float vol = 1f)
        {
            Sfx.Play(id, pos, vol);
            if (IsSpawned) PlaySoundRpc(new FixedString32Bytes(id), pos, vol);
        }

        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable)]
        void PlaySoundRpc(FixedString32Bytes id, Vector3 pos, float vol) => Sfx.Play(id.ToString(), pos, vol);

        // ---------------------------------------------------------------- sahip / sunucu komutları
        /// <summary>SUNUCU: oyuncuyu ışınla (sahip-otoriter olduğu için sahibe RPC gider).</summary>
        public void TeleportServer(Vector3 position, Quaternion rotation)
        {
            if (!IsServer) return;
            TeleportRpc(position, rotation.eulerAngles.y);
        }
        public void TeleportServer(Vector3 position) => TeleportServer(position, transform.rotation);

        [Rpc(SendTo.Owner)]
        void TeleportRpc(Vector3 position, float yaw) => TeleportLocal(position, yaw);

        /// <summary>SAHİP: anında ışınla.</summary>
        public void TeleportLocal(Vector3 position, float yaw)
        {
            if (!IsOwner) return;
            if (Ragdoll != null && Ragdoll.IsDown) Ragdoll.ForceRecover();
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.position = position; m_Body.rotation = rot;
            transform.SetPositionAndRotation(position, rot);
            if (Look != null) Look.SetYaw(yaw);
            if (m_NetTransform != null && m_NetTransform.IsSpawned) m_NetTransform.Teleport(position, rot, transform.localScale);
            m_WasGrounded = true; m_AirHighestY = position.y;
            m_LastPos = position;
        }

        /// <summary>SUNUCU: oyuncuyu it (hız değişimi, m/sn). Dalga, vuruş vb.</summary>
        public void PushServer(Vector3 velocityChange)
        {
            if (!IsServer) return;
            PushRpc(velocityChange);
        }

        [Rpc(SendTo.Owner)]
        void PushRpc(Vector3 velocityChange) => AddVelocityLocal(velocityChange);

        /// <summary>SAHİP: hız ekle.</summary>
        public void AddVelocityLocal(Vector3 velocityChange)
        {
            if (!IsOwner) return;
            m_Body.AddForce(velocityChange, ForceMode.VelocityChange);
            if (velocityChange.y > 0.5f) { IsGrounded = false; m_LastGroundedTime = -10f; }
        }

        /// <summary>SAHİP: konuşma durumunu yayınla (VoiceCapture çağırır).</summary>
        public void SetTalkingLocal(bool talking)
        {
            if (!IsOwner || !IsSpawned || m_IsTalking.Value == talking) return;
            m_IsTalking.Value = talking;
        }

        /// <summary>SAHİP: kozmetik değiştir (gardırop). Yerel profile kaydeder ve sunucuya yollar.</summary>
        public void RequestCosmetics(int colorIndex, int hatIndex)
        {
            if (!IsOwner) return;
            var p = LocalProfile.Current;
            p.colorIndex = Mathf.Clamp(colorIndex, 0, 7);
            if (p.IsHatUnlocked(hatIndex)) p.hatIndex = Mathf.Clamp(hatIndex, -1, 7);
            p.Save();
            SetCosmeticsRpc(p.colorIndex, p.hatIndex);
        }

        [Rpc(SendTo.Server)]
        void SetCosmeticsRpc(int colorIndex, int hatIndex, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != OwnerClientId) return;
            SetCosmeticsServer(colorIndex, hatIndex);
        }

        public void SetCosmeticsServer(int colorIndex, int hatIndex)
        {
            if (!IsServer) return;
            m_ColorIndex.Value = Mathf.Clamp(colorIndex, 0, 7);
            m_HatIndex.Value = Mathf.Clamp(hatIndex, -1, 7);
        }

        /// <summary>SUNUCU: PlayerLife kullanır. Diğer kod PlayerLife.KnockOutServer/ReviveServer çağırmalı.</summary>
        internal void SetGhostServer(bool ghost)
        {
            if (!IsServer) return;
            m_IsGhost.Value = ghost;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_All.Clear(); Local = null; s_SurfaceCache.Clear();
            GlobalGravityMultiplier = 1f; GlobalSpeedMultiplier = 1f; GlobalSlippery = false; NoSlip = false; SlipperyQuery = null;
            OnPlayerSpawned = null; OnPlayerDespawned = null; OnLocalPlayerSpawned = null;
        }
    }
}
