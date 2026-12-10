// Sis Hortlağı (GDD 3): sadece ışık almıyorken hareket eder; ışıkta donar, titrer ve cızırdar. En yakın canlı oyuncuyu avlar
// (güvenli bölgelere giremez). Yakalamadan önce 1 sn uyarı (gözler parlar, fısıltı yükselir) → ışık tutulursa iptal. BÖ! 2 sn dondurur.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum WraithState : byte { Appearing = 0, Hunting = 1, WindUp = 2, Vanishing = 3, Idle = 4 }

    [RequireComponent(typeof(AIMotor))]
    public class FogWraith : NetworkBehaviour
    {
        static readonly List<FogWraith> s_All = new List<FogWraith>();
        public static IReadOnlyList<FogWraith> All => s_All;

        [Header("Hareket")]
        [Tooltip("Av hızı (m/sn) — yürüyen oyuncudan yavaş, koşandan çok yavaş")]
        [SerializeField] float huntSpeed = 2.9f;
        [Tooltip("Her gece eklenen hız (m/sn)")]
        [SerializeField] float speedPerNight = 0.12f;
        [Tooltip("En yüksek hız (m/sn)")]
        [SerializeField] float maxSpeed = 3.8f;
        [Tooltip("Hedef yokken dolaşma hızı (m/sn)")]
        [SerializeField] float wanderSpeed = 1.3f;
        [Tooltip("Oyuncuları bu mesafeden (m) sezer")]
        [SerializeField] float aggroRange = 60f;

        [Header("Yakalama")]
        [Tooltip("Bu mesafede (m) yakalama hazırlığı başlar")]
        [SerializeField] float catchRange = 1.6f;
        [Tooltip("Yakalama öncesi uyarı süresi (sn) — ışık tutulursa iptal")]
        [SerializeField] float windUpSeconds = 1.0f;
        [Tooltip("Uyarı bitince hedef bu mesafedeyse (m) yakalanır")]
        [SerializeField] float catchConfirmRange = 2.6f;

        [Header("Işık / görünüm")]
        [Tooltip("Gövde boyu (m) — ışık testi ayak, bel, baş noktalarından yapılır")]
        [SerializeField] float bodyHeight = 2.4f;
        [Tooltip("Işık kontrol aralığı (sn)")]
        [SerializeField] float litCheckInterval = 0.1f;
        [Tooltip("Belirme / kaybolma süresi (sn)")]
        [SerializeField] float fadeSeconds = 1.6f;
        [Tooltip("Yakaladıktan veya kaybolduktan sonra bu mesafeden (m) uzağa yeniden doğar")]
        [SerializeField] float respawnMinDistance = 35f;
        [Tooltip("Görsel (Fener.Visual.WraithVisual). Boşsa çocuklarda aranır.")]
        [SerializeField] WraithVisual visual;
        [Tooltip("Donunca titreyen görsel kök (boşsa visual'ın transform'u)")]
        [SerializeField] Transform trembleRoot;
        [Tooltip("Uyarıda kalkan kollar vb. için açılan obje (isteğe bağlı)")]
        [SerializeField] GameObject windUpPose;

        [Header("Ses")]
        [Tooltip("Fısıltı döngüsünün duyulduğu en uzak mesafe (m)")]
        [SerializeField] float whisperMaxDistance = 28f;

        readonly NetworkVariable<WraithState> m_State = new NetworkVariable<WraithState>(WraithState.Appearing);
        readonly NetworkVariable<bool> m_Frozen = new NetworkVariable<bool>(false);
        readonly NetworkVariable<ulong> m_Target = new NetworkVariable<ulong>(ulong.MaxValue);

        AIMotor m_Motor;
        float m_StateTimer, m_LitTimer, m_TargetTimer, m_BooUntil, m_FreezeSfxCooldown, m_LonelyTimer, m_WindUpCooldown;
        Vector3 m_WanderTarget;
        bool m_LitServer;
        // istemci
        SoundHandle m_Whisper;
        Vector3 m_TrembleBase;
        bool m_TrembleBaseSet;

        public WraithState State => m_State.Value;
        public bool IsFrozen => m_Frozen.Value;
        /// <summary>Görünür tehdit mi? (belirme/kaybolma değil)</summary>
        public bool IsVisibleThreat => m_State.Value == WraithState.Hunting || m_State.Value == WraithState.WindUp;
        public ulong TargetClientId => m_Target.Value;
        public float BodyHeight => bodyHeight;

        void Awake()
        {
            m_Motor = GetComponent<AIMotor>();
            if (visual == null) visual = GetComponentInChildren<WraithVisual>(true);
            if (trembleRoot == null && visual != null && visual.transform != transform) trembleRoot = visual.transform;
            var nt = GetComponent<NetworkTransform>();
            if (nt != null) nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            Layers.SetColliderLayers(gameObject, Layers.Enemy);
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.isTrigger = true;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Motor.Init(IsServer);
            m_Motor.IsBlocked = SafeZone.IsSafeFromWraiths;
            m_State.OnValueChanged += HandleState;
            m_Frozen.OnValueChanged += HandleFrozen;
            if (IsServer)
            {
                m_State.Value = WraithState.Appearing;
                m_StateTimer = fadeSeconds;
                GhostPowers.OnBoo += HandleBoo;
            }
            if (visual != null) { visual.SetDissolveInstant(1f); if (m_State.Value != WraithState.Vanishing) visual.FadeIn(); visual.SetFrozen(m_Frozen.Value); }
            if (windUpPose != null) windUpPose.SetActive(m_State.Value == WraithState.WindUp);
            m_Whisper = AudioManager.PlayAttached("wraith_whisper", transform, true, 0f);
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            m_State.OnValueChanged -= HandleState;
            m_Frozen.OnValueChanged -= HandleFrozen;
            GhostPowers.OnBoo -= HandleBoo;
            if (m_Whisper.IsValid) m_Whisper.Stop(0.3f);
            m_Whisper = SoundHandle.None;
        }

        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        void HandleState(WraithState a, WraithState b)
        {
            if (visual != null)
            {
                if (b == WraithState.Vanishing) visual.FadeOut();
                else if (b == WraithState.Appearing) { visual.SetDissolveInstant(1f); visual.FadeIn(); }
            }
            if (windUpPose != null) windUpPose.SetActive(b == WraithState.WindUp);
        }

        void HandleFrozen(bool a, bool b) { if (visual != null) visual.SetFrozen(b); if (b) Fener.Gameplay.GameplayEvents.RaiseWraithFrozen(this); }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            ClientTick(Time.deltaTime);
        }

        float HuntSpeed
        {
            get
            {
                int night = NightManager.Instance != null ? NightManager.Instance.NightIndex : 0;
                return Mathf.Min(maxSpeed, huntSpeed + speedPerNight * night);
            }
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (nm != null && !nm.IsNight) { m_Motor.Stop(); return; }
            m_FreezeSfxCooldown -= dt;
            m_WindUpCooldown -= dt;

            // Işık kontrolü
            m_LitTimer -= dt;
            if (m_LitTimer <= 0f)
            {
                m_LitTimer = litCheckInterval;
                m_LitServer = LightSource.IsBodyLit(transform.position, bodyHeight);
            }
            bool frozen = (m_LitServer || Time.time < m_BooUntil) && m_State.Value != WraithState.Vanishing && m_State.Value != WraithState.Appearing;
            if (frozen != m_Frozen.Value)
            {
                m_Frozen.Value = frozen;
                if (frozen && m_FreezeSfxCooldown <= 0f) { m_FreezeSfxCooldown = 1.2f; Sfx.PlayNet("wraith_freeze", transform.position + Vector3.up * bodyHeight * 0.6f); }
            }

            switch (m_State.Value)
            {
                case WraithState.Appearing:
                    m_StateTimer -= dt;
                    if (m_StateTimer <= 0f) SetState(WraithState.Hunting);
                    break;
                case WraithState.Hunting: Hunt(dt, frozen); break;
                case WraithState.WindUp: WindUp(dt, frozen); break;
                case WraithState.Vanishing:
                    m_StateTimer -= dt;
                    if (m_StateTimer <= 0f)
                    {
                        if (m_Retire) { m_Motor.Stop(); if (NetworkObject != null && NetworkObject.IsSpawned) NetworkObject.Despawn(true); return; } // [M5] Kör Gece: ay geri gelince çekilir
                        RelocateServer();
                    }
                    break;
                case WraithState.Idle:
                    SetState(WraithState.Hunting);
                    break;
            }
        }

        void SetState(WraithState s)
        {
            m_State.Value = s;
            switch (s)
            {
                case WraithState.Appearing: m_StateTimer = fadeSeconds; break;
                case WraithState.WindUp: m_StateTimer = windUpSeconds; break;
                case WraithState.Vanishing: m_StateTimer = fadeSeconds; m_Target.Value = ulong.MaxValue; break;
            }
        }

        PlayerController FindTarget()
        {
            PlayerController best = null; float bd = aggroRange;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost) continue;
                Vector3 pp = p.transform.position;
                if (SafeZone.IsSafeFromWraiths(pp + Vector3.up * 0.5f)) continue;
                float d = Vector3.Distance(pp, transform.position);
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        void Hunt(float dt, bool frozen)
        {
            m_TargetTimer -= dt;
            PlayerController target = PlayerController.Get(m_Target.Value);
            if (m_TargetTimer <= 0f || target == null || target.IsGhost)
            {
                m_TargetTimer = 0.5f;
                target = FindTarget();
                ulong id = target != null ? target.OwnerClientId : ulong.MaxValue;
                if (m_Target.Value != id) m_Target.Value = id;
            }

            // Yalnızlık: uzun süre kimse yakında değilse oyunculara yakın bir yere taşın
            float nearest = NearestLivingDistance();
            if (nearest > aggroRange + 20f) m_LonelyTimer += dt; else m_LonelyTimer = 0f;
            if (m_LonelyTimer > 25f) { m_LonelyTimer = 0f; SetState(WraithState.Vanishing); return; }

            if (frozen) { m_Motor.Stop(); return; }

            if (target == null)
            {
                // Dolaş
                if ((m_WanderTarget - transform.position).sqrMagnitude < 4f || m_Motor.IsStuck || m_WanderTarget == Vector3.zero)
                    m_WanderTarget = transform.position + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(6f, 16f);
                m_Motor.MoveTo(m_WanderTarget, wanderSpeed, dt, 1f);
                return;
            }

            Vector3 tp = target.transform.position;
            float dist = Vector3.Distance(FenerUtil.Flat(tp), FenerUtil.Flat(transform.position));
            if (dist <= catchRange && Mathf.Abs(tp.y - transform.position.y) < 2.2f && m_WindUpCooldown <= 0f)
            {
                m_Motor.Stop();
                m_Motor.Face(tp - transform.position, 1f);
                SetState(WraithState.WindUp);
                return;
            }
            m_Motor.MoveTo(tp, HuntSpeed, dt, catchRange * 0.7f);
        }

        void WindUp(float dt, bool frozen)
        {
            var target = PlayerController.Get(m_Target.Value);
            if (frozen || target == null || target.IsGhost || SafeZone.IsSafeFromWraiths(target.transform.position + Vector3.up * 0.5f))
            {
                m_WindUpCooldown = 0.6f;
                SetState(WraithState.Hunting);
                return;
            }
            m_Motor.Face(target.transform.position - transform.position, dt);
            m_StateTimer -= dt;
            if (m_StateTimer > 0f) return;
            float dist = Vector3.Distance(target.transform.position, transform.position);
            if (dist <= catchConfirmRange && target.Life != null)
            {
                Sfx.PlayNet("wraith_scream", transform.position + Vector3.up * bodyHeight * 0.7f);
                target.Life.KnockOutServer("wraith");
                SetState(WraithState.Vanishing);
            }
            else
            {
                m_WindUpCooldown = 0.4f;
                SetState(WraithState.Hunting);
            }
        }

        float NearestLivingDistance()
        {
            float m = float.MaxValue;
            foreach (var p in PlayerController.All) if (p != null && !p.IsGhost) m = Mathf.Min(m, Vector3.Distance(p.transform.position, transform.position));
            return m;
        }

        /// <summary>SUNUCU: oyunculardan uzak bir doğum noktasına ışınlan ve yeniden belir.</summary>
        public void RelocateServer()
        {
            if (!IsServer) return;
            Vector3 p = SpawnDirector.Instance != null ? SpawnDirector.Instance.FindWraithSpawn(respawnMinDistance) : transform.position + Random.insideUnitSphere * 30f;
            m_Motor.Warp(p);
            var nt = GetComponent<NetworkTransform>();
            if (nt != null && nt.IsSpawned) nt.Teleport(transform.position, transform.rotation, transform.localScale);
            m_Frozen.Value = false;
            SetState(WraithState.Appearing);
        }

        bool m_Retire;
        /// <summary>[M5] SUNUCU: hortlak solup gider ve silinir (yeniden doğmaz). Kör Gece'de ay geri gelince ek hortlaklar için.</summary>
        public void RetireServer()
        {
            if (!IsServer || !IsSpawned || m_Retire) return;
            m_Retire = true;
            m_Frozen.Value = false;
            SetState(WraithState.Vanishing);
        }

        /// <summary>SUNUCU: dondur (BÖ! vb.).</summary>
        public void FreezeForServer(float seconds) { if (IsServer) m_BooUntil = Mathf.Max(m_BooUntil, Time.time + seconds); }

        void HandleBoo(Vector3 pos, float radius)
        {
            if (!IsServer || !IsSpawned) return;
            if ((pos - transform.position).sqrMagnitude <= radius * radius) FreezeForServer(GameBalance.Current.ghostBooWraithFreeze);
        }

        /// <summary>SUNUCU/Test: bu karede ışık testini hemen yap.</summary>
        public bool CheckLitNow() { m_LitServer = LightSource.IsBodyLit(transform.position, bodyHeight); m_LitTimer = litCheckInterval; return m_LitServer; }

        // ---------------------------------------------------------------- istemci (ses + titreme)
        void ClientTick(float dt)
        {
            // Fısıltı: yaklaştıkça yükselir, uyarıda en yüksek, donunca kısılır
            if (m_Whisper.IsValid)
            {
                float vol = 0f;
                var cam = Camera.main;
                Vector3 listener = cam != null ? cam.transform.position : (PlayerController.Local != null ? PlayerController.Local.transform.position : transform.position);
                float d = Vector3.Distance(listener, transform.position);
                if (m_State.Value != WraithState.Vanishing)
                {
                    vol = Mathf.Clamp01(1f - d / Mathf.Max(1f, whisperMaxDistance));
                    vol = vol * vol * 0.9f + (vol > 0f ? 0.1f : 0f);
                    if (m_State.Value == WraithState.WindUp) vol = Mathf.Max(vol, 1f);
                    if (m_Frozen.Value) vol *= 0.35f;
                    if (m_State.Value == WraithState.Appearing) vol *= 0.5f;
                }
                AudioManager.SetHandleVolume(m_Whisper, vol);
                AudioManager.SetHandlePitch(m_Whisper, m_State.Value == WraithState.WindUp ? 1.25f : 1f);
            }

            if (trembleRoot != null)
            {
                if (!m_TrembleBaseSet) { m_TrembleBase = trembleRoot.localPosition; m_TrembleBaseSet = true; }
                if (m_Frozen.Value)
                    trembleRoot.localPosition = m_TrembleBase + new Vector3(Mathf.PerlinNoise(Time.time * 35f, 1.3f) - 0.5f, 0f, Mathf.PerlinNoise(2.7f, Time.time * 35f) - 0.5f) * 0.08f;
                else if (m_State.Value == WraithState.WindUp)
                    trembleRoot.localPosition = m_TrembleBase + Vector3.up * 0.15f * Mathf.Sin(Time.time * 18f);
                else trembleRoot.localPosition = Vector3.Lerp(trembleRoot.localPosition, m_TrembleBase, 1f - Mathf.Exp(-10f * dt));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
