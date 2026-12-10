// Martı (GDD 3): adanın üstünde daireler çizer; küçük eşya taşıyan oyuncuyu görünce "GAAK!" + yerde gölge (uyarı), sonra dalar,
// eşyayı kapıp adada başka bir yere bırakır. Tokat / anahtar / hayalet itmesi / BÖ! → eşyayı düşürüp kaçar. Öldürmez.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public enum GullState : byte { Circling = 0, Warning = 1, Diving = 2, Carrying = 3, Fleeing = 4 }

    public class Seagull : NetworkBehaviour, IHittable
    {
        static readonly List<Seagull> s_All = new List<Seagull>();
        public static IReadOnlyList<Seagull> All => s_All;
        static readonly HashSet<ulong> s_TargetedItems = new HashSet<ulong>();
        /// <summary>[TELGRAF+OMUZ] SUNUCU: martı bir eşya kaptı (Martı Ganimeti telgrafı).</summary>
        public static event System.Action<Grabbable> OnSnatchedServer;

        [Header("Uçuş")]
        [Tooltip("Daire yarıçapı (m)")] [SerializeField] float circleRadius = 14f;
        [Tooltip("Daire yüksekliği (zeminden m)")] [SerializeField] float circleHeight = 15f;
        [Tooltip("Süzülme hızı (m/sn)")] [SerializeField] float cruiseSpeed = 7f;
        [Tooltip("Dalış hızı (m/sn)")] [SerializeField] float diveSpeed = 15f;
        [Tooltip("Eşya taşıma hızı (m/sn)")] [SerializeField] float carrySpeed = 8f;
        [Tooltip("Hız değişimi keskinliği")] [SerializeField] float steerSharpness = 3f;

        [Header("Hırsızlık")]
        [Tooltip("Hedef arama menzili (m, yatay)")] [SerializeField] float searchRange = 40f;
        [Tooltip("Uyarı süresi: GAAK + gölge, sonra dalış (sn)")] [SerializeField] float warnSeconds = 1.4f;
        [Tooltip("Hırsızlıklar arası bekleme (sn)")] [SerializeField] float stealCooldown = 18f;
        [Tooltip("Eşyayı bu yükseklikten (m) bırakır")] [SerializeField] float dropHeight = 2.2f;
        [Tooltip("Kaçış süresi (sn)")] [SerializeField] float fleeSeconds = 12f;
        [Tooltip("Eşyanın gagadan sarkma mesafesi (m)")] [SerializeField] float carryOffset = 0.6f;
        [Tooltip("Bırakma noktası adanın merkezinden en fazla (m)")] [SerializeField] float dropRadius = 65f;

        [Header("Görsel")]
        [Tooltip("Yerde beliren gölge (uyarı). Dalış/taşıma sırasında zemine yansıtılır.")] [SerializeField] Transform shadow;
        [Tooltip("Kanat çırpma animasyonu için kanat kökleri (isteğe bağlı)")] [SerializeField] Transform[] wings;

        readonly NetworkVariable<GullState> m_State = new NetworkVariable<GullState>(GullState.Circling);
        readonly NetworkVariable<NetworkObjectReference> m_Carried = new NetworkVariable<NetworkObjectReference>(default(NetworkObjectReference));

        Vector3 m_Home;
        float m_Angle, m_StateTimer, m_Cooldown, m_SearchTimer, m_FlapTimer;
        Vector3 m_Vel;
        ulong m_TargetPlayer = ulong.MaxValue;
        Grabbable m_TargetItem, m_CarriedItem;
        Vector3 m_DropPoint;
        bool m_HomeSet;

        public GullState State => m_State.Value;
        public bool IsCarrying => m_CarriedItem != null;

        void Awake()
        {
            var nt = GetComponent<NetworkTransform>();
            if (nt != null) nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            Layers.SetColliderLayers(gameObject, Layers.Enemy);
            var rb = GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            if (IsServer)
            {
                if (!m_HomeSet) { m_Home = new Vector3(transform.position.x, 0f, transform.position.z); m_HomeSet = true; }
                m_Angle = Random.Range(0f, 360f);
                m_Cooldown = Random.Range(8f, 20f);
                GhostPowers.OnBoo += HandleBoo;
            }
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            GhostPowers.OnBoo -= HandleBoo;
            if (IsServer) ReleaseItemServer();
        }

        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        /// <summary>SUNUCU: hırsızlık bekleme süresini sıfırla (olay / test).</summary>
        public void ResetCooldownServer() { m_Cooldown = 0f; m_SearchTimer = 0f; }

        /// <summary>SUNUCU: dönüş merkezi.</summary>
        public void SetHomeServer(Vector3 center, float angleDeg)
        {
            m_Home = new Vector3(center.x, 0f, center.z);
            m_Angle = angleDeg;
            m_HomeSet = true;
        }

        // ---------------------------------------------------------------- sunucu
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            ClientVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            m_Cooldown -= dt;
            var nm = NightManager.Instance;
            bool night = nm == null || nm.IsNight;
            switch (m_State.Value)
            {
                case GullState.Circling:
                    Circle(dt);
                    m_SearchTimer -= dt;
                    if (night && m_Cooldown <= 0f && m_SearchTimer <= 0f) { m_SearchTimer = 0.8f; TryPickTarget(); }
                    break;
                case GullState.Warning:
                    {
                        var p = PlayerController.Get(m_TargetPlayer);
                        if (!TargetStillValid(p)) { AbortToCircle(); break; }
                        FlyTo(m_TargetItem.transform.position + Vector3.up * 6f, cruiseSpeed * 1.3f, dt);
                        m_StateTimer -= dt;
                        if (m_StateTimer <= 0f) { m_State.Value = GullState.Diving; m_StateTimer = 4f; Sfx.PlayNet("gull_flap", transform.position); }
                        break;
                    }
                case GullState.Diving:
                    {
                        if (m_TargetItem == null || !m_TargetItem.IsSpawned || m_TargetItem.IsExternallyControlled || SafeZone.IsInAny(m_TargetItem.transform.position, out _)) { AbortToCircle(); break; }
                        Vector3 tp = m_TargetItem.Body != null ? m_TargetItem.Body.worldCenterOfMass : m_TargetItem.transform.position;
                        FlyTo(tp + Vector3.up * 0.3f, diveSpeed, dt, 6f);
                        m_StateTimer -= dt;
                        if (Vector3.Distance(transform.position, tp) < 1.2f) Grab(m_TargetItem);
                        else if (m_StateTimer <= 0f) AbortToCircle();
                        break;
                    }
                case GullState.Carrying:
                    {
                        if (m_CarriedItem == null || !m_CarriedItem.IsSpawned) { m_CarriedItem = null; m_Carried.Value = default; AbortToCircle(); break; }
                        Vector3 flat = new Vector3(m_DropPoint.x, transform.position.y, m_DropPoint.z);
                        float hd = Vector3.Distance(flat, transform.position);
                        float alt = hd > 8f ? m_DropPoint.y + 9f : m_DropPoint.y + dropHeight;
                        FlyTo(new Vector3(m_DropPoint.x, alt, m_DropPoint.z), carrySpeed, dt);
                        HoldItem();
                        if (hd < 1.2f && transform.position.y < m_DropPoint.y + dropHeight + 0.8f) { ReleaseItemServer(); m_State.Value = GullState.Circling; m_Cooldown = stealCooldown; }
                        break;
                    }
                case GullState.Fleeing:
                    {
                        Vector3 away = transform.position - m_Home; away.y = 0f;
                        if (away.sqrMagnitude < 1f) away = Vector3.forward;
                        FlyTo(transform.position + away.normalized * 20f + Vector3.up * 6f, cruiseSpeed * 1.6f, dt);
                        m_StateTimer -= dt;
                        if (m_StateTimer <= 0f) { m_State.Value = GullState.Circling; m_Cooldown = stealCooldown; }
                        break;
                    }
            }
        }

        void Circle(float dt)
        {
            m_Angle += cruiseSpeed / Mathf.Max(2f, circleRadius) * Mathf.Rad2Deg * dt;
            float a = m_Angle * Mathf.Deg2Rad;
            float ground = GroundY(m_Home);
            Vector3 t = m_Home + new Vector3(Mathf.Cos(a) * circleRadius, Mathf.Max(ground, 0f) + circleHeight + Mathf.Sin(Time.time * 0.7f + m_Angle * 0.01f) * 1.5f, Mathf.Sin(a) * circleRadius);
            FlyTo(t, cruiseSpeed, dt);
        }

        void FlyTo(Vector3 target, float speed, float dt, float sharpness = -1f)
        {
            Vector3 to = target - transform.position;
            Vector3 desired = to.sqrMagnitude > 0.01f ? to.normalized * Mathf.Min(speed, to.magnitude / Mathf.Max(dt, 0.02f)) : Vector3.zero;
            float k = sharpness > 0f ? sharpness : steerSharpness;
            m_Vel = Vector3.Lerp(m_Vel, desired, 1f - Mathf.Exp(-k * dt));
            transform.position += m_Vel * dt;
            Vector3 fwd = m_Vel;
            if (fwd.sqrMagnitude > 0.2f)
            {
                Quaternion look = Quaternion.LookRotation(fwd.normalized);
                float bank = Mathf.Clamp(-Vector3.SignedAngle(transform.forward, fwd, Vector3.up) * 2f, -40f, 40f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look * Quaternion.Euler(0f, 0f, bank), 1f - Mathf.Exp(-5f * dt));
            }
        }

        static float GroundY(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 80f, p.z), Vector3.down, out var hit, 200f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore)) return hit.point.y;
            return 0f;
        }

        bool TargetStillValid(PlayerController p)
        {
            if (p == null || p.IsGhost || m_TargetItem == null || !m_TargetItem.IsSpawned || m_TargetItem.IsExternallyControlled) return false;
            if (!m_TargetItem.IsHeldBy(p.OwnerClientId)) return false;
            if (SafeZone.IsInAny(p.transform.position + Vector3.up, out _)) return false;
            return true;
        }

        /// <summary>Publisher kararı (2026-12-01): martılar oyuncunun elinden eşya KAPMAZ (çok sinir bozucuydu). true yapılırsa eski davranış döner.</summary>
        public static bool StealFromPlayers = false;

        void TryPickTarget()
        {
            if (!StealFromPlayers) return;
            PlayerController best = null; float bd = searchRange;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost || p.Carry == null) continue;
                var item = p.Carry.HeldItem;
                if (item == null || !item.IsSmall || item.RequiresTwo || item.IsExternallyControlled) continue;
                if (s_TargetedItems.Contains(item.NetworkObjectId)) continue;
                if (SafeZone.IsInAny(p.transform.position + Vector3.up, out _)) continue;
                float d = Vector3.Distance(FenerUtil.Flat(p.transform.position), FenerUtil.Flat(transform.position));
                if (d < bd) { bd = d; best = p; }
            }
            if (best == null) return;
            m_TargetPlayer = best.OwnerClientId;
            m_TargetItem = best.Carry.HeldItem;
            s_TargetedItems.Add(m_TargetItem.NetworkObjectId);
            m_State.Value = GullState.Warning;
            m_StateTimer = warnSeconds;
            Sfx.PlayNet("gull_caw", transform.position);
        }

        void AbortToCircle()
        {
            if (m_TargetItem != null) s_TargetedItems.Remove(m_TargetItem.NetworkObjectId);
            m_TargetItem = null;
            m_TargetPlayer = ulong.MaxValue;
            m_State.Value = GullState.Circling;
            m_Cooldown = Mathf.Max(m_Cooldown, 5f);
        }

        void Grab(Grabbable item)
        {
            if (item == null || !item.IsSpawned) { AbortToCircle(); return; }
            item.SetExternalControlServer(true);
            m_CarriedItem = item;
            m_Carried.Value = new NetworkObjectReference(item.NetworkObject);
            s_TargetedItems.Remove(item.NetworkObjectId);
            m_TargetItem = null;
            m_DropPoint = PickDropPoint();
            m_State.Value = GullState.Carrying;
            Sfx.PlayNet("gull_caw", transform.position);
            var nm = NightManager.Instance;
            var p = PlayerController.Get(m_TargetPlayer);
            if (nm != null && p != null) nm.ToastToClient(p.OwnerClientId, Loc.Pack("toast.gullSnatch"), ToastKind.Warning);
            try { OnSnatchedServer?.Invoke(item); } catch (System.Exception e) { Debug.LogException(e); }
        }

        Vector3 PickDropPoint()
        {
            for (int i = 0; i < 12; i++)
            {
                Vector2 r = Random.insideUnitCircle * dropRadius;
                Vector3 p = new Vector3(r.x, 0f, r.y);
                if (!Physics.Raycast(new Vector3(p.x, 80f, p.z), Vector3.down, out var hit, 200f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.point.y < IslandAnchors.SeaLevel + 0.6f) continue;
                if (SafeZone.IsInAny(hit.point + Vector3.up, out _)) continue;
                if (Vector3.Distance(FenerUtil.Flat(hit.point), FenerUtil.Flat(transform.position)) < 12f) continue;
                return hit.point;
            }
            Vector3 f = transform.position; f.y = GroundY(f);
            return f;
        }

        void HoldItem()
        {
            if (m_CarriedItem == null) return;
            Vector3 p = transform.position + Vector3.down * carryOffset;
            m_CarriedItem.transform.position = p;
            if (m_CarriedItem.Body != null) m_CarriedItem.Body.position = p;
        }

        /// <summary>SUNUCU: taşınan eşyayı bırak (düşer).</summary>
        public void ReleaseItemServer()
        {
            if (m_CarriedItem != null && m_CarriedItem.IsSpawned)
            {
                m_CarriedItem.SetExternalControlServer(false);
                if (m_CarriedItem.Body != null && !m_CarriedItem.Body.isKinematic) m_CarriedItem.Body.linearVelocity = m_Vel * 0.3f;
            }
            m_CarriedItem = null;
            if (IsSpawned) m_Carried.Value = default;
        }

        void Flee()
        {
            if (m_TargetItem != null) s_TargetedItems.Remove(m_TargetItem.NetworkObjectId);
            m_TargetItem = null;
            ReleaseItemServer();
            m_State.Value = GullState.Fleeing;
            m_StateTimer = fleeSeconds;
            m_Vel += Vector3.up * 6f;
            Sfx.PlayNet("gull_caw", transform.position);
        }

        public void OnHitServer(HitInfo hit)
        {
            if (!IsServer) return;
            m_Vel += hit.direction * hit.force * 1.5f;
            Flee();
        }

        void HandleBoo(Vector3 pos, float radius)
        {
            if (!IsServer || !IsSpawned) return;
            if ((pos - transform.position).sqrMagnitude <= radius * radius * 1.5f) Flee();
        }

        // ---------------------------------------------------------------- istemci
        void ClientVisuals(float dt)
        {
            var st = m_State.Value;
            if (shadow != null)
            {
                bool show = st == GullState.Warning || st == GullState.Diving || st == GullState.Carrying;
                if (shadow.gameObject.activeSelf != show) shadow.gameObject.SetActive(show);
                if (show && Physics.Raycast(transform.position, Vector3.down, out var hit, 60f, Layers.OcclusionMask, QueryTriggerInteraction.Ignore))
                {
                    shadow.position = hit.point + hit.normal * 0.04f;
                    shadow.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                    float s = Mathf.Lerp(1.6f, 0.6f, Mathf.Clamp01(hit.distance / 20f));
                    shadow.localScale = new Vector3(s, 1f, s);
                }
            }
            if (wings != null && wings.Length > 0)
            {
                float speed = st == GullState.Diving ? 0f : (st == GullState.Carrying || st == GullState.Fleeing ? 14f : 6f);
                m_FlapTimer += dt * speed;
                float a = st == GullState.Diving ? -35f : Mathf.Sin(m_FlapTimer) * 35f;
                for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? a : -a));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_All.Clear(); s_TargetedItems.Clear(); OnSnatchedServer = null; }
    }
}
