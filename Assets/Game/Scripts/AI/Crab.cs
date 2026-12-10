// Yengeç (GDD 3): kumsalda yan yan dolaşır. Biri 2.5 m'ye yaklaşınca çıtırtı uyarısı + kıskaçlar kalkar; 1 sn sonra hâlâ yakındaysa
// kıstırır → oyuncu 2 sn yere serilir, elindekini düşürür. Tokat/anahtar/tekme ile uçar; BÖ! ile kaçar.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum CrabState : byte { Wander = 0, Warn = 1, Launched = 2, Dazed = 3, Fleeing = 4 }

    [RequireComponent(typeof(AIMotor))]
    [RequireComponent(typeof(Rigidbody))]
    public class Crab : NetworkBehaviour, IHittable
    {
        static readonly List<Crab> s_All = new List<Crab>();
        public static IReadOnlyList<Crab> All => s_All;

        [Header("Dolaşma")]
        [Tooltip("Evinden en fazla bu kadar (m) uzaklaşır")] [SerializeField] float wanderRadius = 6f;
        [Tooltip("Yürüme hızı (m/sn)")] [SerializeField] float wanderSpeed = 1.1f;
        [Tooltip("Kaçma hızı (m/sn)")] [SerializeField] float fleeSpeed = 3.2f;

        [Header("Kıstırma")]
        [Tooltip("Uyarı mesafesi (m)")] [SerializeField] float warnRange = 2.5f;
        [Tooltip("Uyarıdan sonra kıstırma gecikmesi (sn)")] [SerializeField] float pinchDelay = 1f;
        [Tooltip("Kıstırma için en fazla mesafe (m), gecikme payı dahil")] [SerializeField] float pinchRange = 3f;
        [Tooltip("Oyuncunun yerde kalma süresi (sn)")] [SerializeField] float knockdownSeconds = 2f;
        [Tooltip("İki kıstırma arası bekleme (sn)")] [SerializeField] float pinchCooldown = 5f;

        [Header("Tekme")]
        [Tooltip("Vuruş gücü çarpanı")] [SerializeField] float launchMultiplier = 1.5f;
        [Tooltip("Uçarken yukarı hız (m/sn)")] [SerializeField] float launchUp = 5f;
        [Tooltip("Yere düştükten sonra sersemleme (sn)")] [SerializeField] float dazedSeconds = 2.5f;

        [Header("Görsel")]
        [Tooltip("Uyarıda kalkan kıskaçlar (isteğe bağlı)")] [SerializeField] Transform[] claws;
        [Tooltip("Kıskaç kalkma açısı (derece)")] [SerializeField] float clawRaiseAngle = -50f;

        readonly NetworkVariable<CrabState> m_State = new NetworkVariable<CrabState>(CrabState.Wander);

        AIMotor m_Motor;
        Rigidbody m_Body;
        Vector3 m_Home, m_WanderTarget, m_FleeFrom;
        float m_Timer, m_Cooldown, m_RepathTimer;
        ulong m_Victim = ulong.MaxValue;
        bool m_HomeSet;
        Quaternion[] m_ClawBase;
        float m_ClawT;

        public CrabState State => m_State.Value;

        void Awake()
        {
            m_Motor = GetComponent<AIMotor>();
            m_Motor.FaceMovement = false;
            m_Body = GetComponent<Rigidbody>();
            m_Body.isKinematic = true;
            m_Body.useGravity = true;
            m_Body.mass = Mathf.Max(m_Body.mass, 1.5f);
            var nt = GetComponent<NetworkTransform>();
            if (nt != null) nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            Layers.SetColliderLayers(gameObject, Layers.Enemy);
            if (claws != null) { m_ClawBase = new Quaternion[claws.Length]; for (int i = 0; i < claws.Length; i++) if (claws[i] != null) m_ClawBase[i] = claws[i].localRotation; }
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Body.isKinematic = true;
            m_Motor.Init(IsServer);
            m_Motor.IsBlocked = SafeZone.IsSafeFromWraiths;
            if (IsServer)
            {
                if (!m_HomeSet) { m_Home = transform.position; m_HomeSet = true; }
                m_WanderTarget = transform.position;
                GhostPowers.OnBoo += HandleBoo;
            }
        }

        public override void OnNetworkDespawn() { s_All.Remove(this); GhostPowers.OnBoo -= HandleBoo; }
        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        public void SetHomeServer(Vector3 p) { m_Home = p; m_HomeSet = true; }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            AnimateClaws(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            m_Cooldown -= dt;
            var nm = NightManager.Instance;
            bool active = nm == null || nm.IsNight;
            switch (m_State.Value)
            {
                case CrabState.Wander:
                    Wander(dt);
                    if (active && m_Cooldown <= 0f)
                    {
                        var p = NearestLiving(warnRange);
                        if (p != null)
                        {
                            m_Victim = p.OwnerClientId;
                            m_Timer = pinchDelay;
                            m_State.Value = CrabState.Warn;
                            m_Motor.Stop();
                            Sfx.PlayNet("crab_click", transform.position);
                        }
                    }
                    break;
                case CrabState.Warn:
                    {
                        var p = PlayerController.Get(m_Victim);
                        if (p == null || p.IsGhost) { m_State.Value = CrabState.Wander; break; }
                        FaceSideways(p.transform.position - transform.position, dt);
                        m_Timer -= dt;
                        if (m_Timer > 0f) break;
                        if (Vector3.Distance(p.transform.position, transform.position) <= pinchRange) Pinch(p);
                        m_Cooldown = pinchCooldown * 0.5f;
                        m_State.Value = CrabState.Wander;
                        break;
                    }
                case CrabState.Launched:
                    m_Timer += dt;
                    if ((m_Timer > 1.2f && m_Body.linearVelocity.magnitude < 0.6f) || m_Timer > 5f || transform.position.y < IslandAnchors_SeaLevel - 3f) Land();
                    break;
                case CrabState.Dazed:
                    m_Timer -= dt;
                    if (m_Timer <= 0f) m_State.Value = CrabState.Wander;
                    break;
                case CrabState.Fleeing:
                    {
                        Vector3 away = transform.position - m_FleeFrom; away.y = 0f;
                        m_Motor.MoveDirection(away, fleeSpeed, dt);
                        FaceSideways(away, dt);
                        m_Timer -= dt;
                        if (m_Timer <= 0f) { m_State.Value = CrabState.Wander; m_Home = transform.position; }
                        break;
                    }
            }
        }

        static float IslandAnchors_SeaLevel => Fener.Visual.IslandAnchors.SeaLevel;

        void Wander(float dt)
        {
            m_RepathTimer -= dt;
            Vector3 flat = m_WanderTarget - transform.position; flat.y = 0f;
            if (flat.magnitude < 0.4f || m_RepathTimer <= 0f || m_Motor.IsStuck)
            {
                m_RepathTimer = Random.Range(3f, 7f);
                Vector2 r = Random.insideUnitCircle * wanderRadius;
                m_WanderTarget = m_Home + new Vector3(r.x, 0f, r.y);
            }
            // Ara sıra dur
            if (m_RepathTimer > 5.5f) { m_Motor.Stop(); return; }
            m_Motor.MoveTo(m_WanderTarget, wanderSpeed, dt, 0.3f);
            FaceSideways(flat, dt);
        }

        /// <summary>Yengeç yan yürür: yüzü hareket yönüne dik.</summary>
        void FaceSideways(Vector3 moveDir, float dt)
        {
            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.001f) return;
            Vector3 side = Vector3.Cross(Vector3.up, moveDir.normalized);
            if (Vector3.Dot(side, transform.forward) < 0f) side = -side;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(side), 1f - Mathf.Exp(-6f * dt));
        }

        PlayerController NearestLiving(float range)
        {
            PlayerController best = null; float bd = range;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost) continue;
                if (p.Ragdoll != null && p.Ragdoll.IsDown) continue;
                float d = Vector3.Distance(p.transform.position, transform.position);
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        void Pinch(PlayerController p)
        {
            Sfx.PlayNet("crab_pinch", transform.position);
            if (p.Carry != null) p.Carry.ForceDropServer();
            Vector3 away = p.transform.position - transform.position; away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = transform.forward;
            if (p.Ragdoll != null) p.Ragdoll.KnockdownServer(away.normalized * 2.5f + Vector3.up * 2.5f, knockdownSeconds);
            var nm = NightManager.Instance;
            if (nm != null) nm.ToastToClient(p.OwnerClientId, Loc.Pack("toast.crabPinch"), ToastKind.Warning);
        }

        public void OnHitServer(HitInfo hit)
        {
            if (!IsServer || m_State.Value == CrabState.Launched) return;
            m_Motor.Stop();
            var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            m_Body.isKinematic = false;
            m_Body.WakeUp();
            Vector3 dir = hit.direction; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Random.insideUnitSphere; dir.y = 0f;
            m_Body.linearVelocity = dir.normalized * Mathf.Max(3f, hit.force * launchMultiplier) + Vector3.up * launchUp;
            m_Body.angularVelocity = Random.insideUnitSphere * 12f;
            m_Timer = 0f;
            m_State.Value = CrabState.Launched;
            Sfx.PlayNet("crab_click", transform.position);
        }

        void Land()
        {
            m_Body.linearVelocity = Vector3.zero;
            m_Body.angularVelocity = Vector3.zero;
            m_Body.isKinematic = true;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (transform.position.y < IslandAnchors_SeaLevel - 1f) transform.position = m_Home + Vector3.up * 0.3f;
            m_Motor.Init(true);
            m_Motor.SnapToGround();
            m_Home = transform.position;
            m_Timer = dazedSeconds;
            m_Cooldown = Mathf.Max(m_Cooldown, dazedSeconds + 2f);
            m_State.Value = CrabState.Dazed;
        }

        void HandleBoo(Vector3 pos, float radius)
        {
            if (!IsServer || !IsSpawned || m_State.Value == CrabState.Launched) return;
            if ((pos - transform.position).sqrMagnitude > radius * radius) return;
            m_FleeFrom = pos;
            m_Timer = 4f;
            m_Cooldown = Mathf.Max(m_Cooldown, 6f);
            m_State.Value = CrabState.Fleeing;
            Sfx.PlayNet("crab_click", transform.position);
        }

        void AnimateClaws(float dt)
        {
            if (claws == null || m_ClawBase == null) return;
            float target = m_State.Value == CrabState.Warn ? 1f : 0f;
            m_ClawT = Mathf.MoveTowards(m_ClawT, target, dt * 5f);
            float snap = m_State.Value == CrabState.Warn ? Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 12f : 0f;
            for (int i = 0; i < claws.Length; i++)
                if (claws[i] != null) claws[i].localRotation = m_ClawBase[i] * Quaternion.Euler(clawRaiseAngle * m_ClawT - snap, 0f, 0f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
