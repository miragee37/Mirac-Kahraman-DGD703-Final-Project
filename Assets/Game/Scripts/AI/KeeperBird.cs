// Bekçi Kuşu (GDD 4): tek kişide bedava, çok oyunculuda yükseltme. Oyuncunun omzunun üstünde küçük bir ışıkla uçar;
// fener yakıtı azalınca en yakın dolu bidonun üstüne gidip cıvıldar (yol gösterir). Varsayılan ışığı hortlak dondurmaz.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.AI
{
    public class KeeperBird : NetworkBehaviour
    {
        static readonly List<KeeperBird> s_All = new List<KeeperBird>();
        public static IReadOnlyList<KeeperBird> All => s_All;

        [Tooltip("Kuşun taşıdığı küçük ışık (küre). Boşsa çocuklarda aranır, yoksa eklenir.")]
        [SerializeField] LightSource birdLight;
        [Tooltip("Işık yarıçapı (m)")]
        [SerializeField] float lightRadius = 6f;
        [Tooltip("Kuşun ışığı hortlakları dondursun mu? (varsayılan: hayır — sadece yolu aydınlatır)")]
        [SerializeField] bool freezesWraiths = false;
        [Tooltip("Oyuncuya göre takip ofseti (sağ, yukarı, ileri)")]
        [SerializeField] Vector3 followOffset = new Vector3(0.9f, 2.1f, -0.5f);
        [Tooltip("Takip yumuşaklığı")]
        [SerializeField] float followSharpness = 2.5f;
        [Tooltip("En yüksek uçuş hızı (m/sn)")]
        [SerializeField] float maxSpeed = 11f;
        [Tooltip("Yakıt bu oranın altına düşünce bidon gösterir")]
        [Range(0f, 1f)] [SerializeField] float lowFuelFraction = 0.35f;
        [Tooltip("Bidon arama menzili (m)")]
        [SerializeField] float searchRange = 90f;
        [Tooltip("Cıvıltı aralığı (sn)")]
        [SerializeField] float chirpInterval = 3f;
        [Tooltip("Bidonun üstünde süzülme yüksekliği (m)")]
        [SerializeField] float guideHoverHeight = 2.2f;
        [Tooltip("Kanatlar (isteğe bağlı çırpma)")]
        [SerializeField] Transform[] wings;

        readonly NetworkVariable<ulong> m_Follow = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<bool> m_Guiding = new NetworkVariable<bool>(false);

        Vector3 m_Vel;
        float m_ChirpTimer, m_SearchTimer, m_Flap;
        FuelContainer m_GuideTarget;

        /// <summary>Şu an bir yakıt bidonunu mu gösteriyor?</summary>
        public bool IsGuiding => m_Guiding.Value;
        public ulong FollowClientId => m_Follow.Value;

        void Awake()
        {
            var nt = GetComponent<NetworkTransform>();
            if (nt != null) nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            if (birdLight == null) birdLight = GetComponentInChildren<LightSource>(true);
            if (birdLight == null) { birdLight = gameObject.AddComponent<LightSource>(); }
            birdLight.shape = LightSourceShape.Sphere;
            birdLight.range = lightRadius;
            birdLight.freezesWraiths = freezesWraiths;
            birdLight.requireLineOfSight = true;
            if (birdLight.controlledLight == null) birdLight.controlledLight = GetComponentInChildren<Light>(true);
            birdLight.IsOn = true;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.isTrigger = true;
            Layers.SetColliderLayers(gameObject, Layers.IgnoreRaycast);
        }

        public override void OnNetworkSpawn() { if (!s_All.Contains(this)) s_All.Add(this); }
        public override void OnNetworkDespawn() { s_All.Remove(this); }
        public override void OnDestroy() { s_All.Remove(this); base.OnDestroy(); }

        /// <summary>SUNUCU: takip edilecek oyuncu.</summary>
        public void SetFollowTargetServer(ulong clientId) { if (IsServer) m_Follow.Value = clientId; }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer) ServerTick(Time.deltaTime);
            if (wings != null)
            {
                m_Flap += Time.deltaTime * (m_Vel.magnitude > 3f ? 22f : 14f);
                for (int i = 0; i < wings.Length; i++) if (wings[i] != null) wings[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(m_Flap) * 40f * (i % 2 == 0 ? 1f : -1f));
            }
        }

        void ServerTick(float dt)
        {
            var target = PlayerController.Get(m_Follow.Value);
            if (target == null || target.IsGhost)
            {
                PlayerController alt = null; float bd = float.MaxValue;
                foreach (var p in PlayerController.All)
                {
                    if (p == null || p.IsGhost) continue;
                    float d = Vector3.Distance(p.transform.position, transform.position);
                    if (d < bd) { bd = d; alt = p; }
                }
                if (alt != null) { m_Follow.Value = alt.OwnerClientId; target = alt; }
            }

            var nm = NightManager.Instance;
            bool lowFuel = nm != null && nm.IsNight && nm.Fuel01 < lowFuelFraction;
            m_SearchTimer -= dt;
            if (lowFuel && target != null && m_SearchTimer <= 0f)
            {
                m_SearchTimer = 1.5f;
                m_GuideTarget = FindFuel(target.transform.position);
            }
            if (!lowFuel) m_GuideTarget = null;
            if (m_GuideTarget != null && (!m_GuideTarget.IsSpawned || m_GuideTarget.IsEmpty || m_GuideTarget.Grabbable.IsHeld || m_GuideTarget.Grabbable.IsPocketed)) m_GuideTarget = null;
            if (m_GuideTarget != null && target != null && Vector3.Distance(target.transform.position, m_GuideTarget.transform.position) < 3f) m_GuideTarget = null;

            bool guiding = m_GuideTarget != null;
            if (m_Guiding.Value != guiding) m_Guiding.Value = guiding;

            Vector3 goal;
            if (guiding)
            {
                goal = m_GuideTarget.transform.position + Vector3.up * (guideHoverHeight + Mathf.Sin(Time.time * 3f) * 0.3f);
                m_ChirpTimer -= dt;
                if (m_ChirpTimer <= 0f) { m_ChirpTimer = chirpInterval; Sfx.PlayNet("bird_chirp", transform.position); }
            }
            else if (target != null)
            {
                float yaw = target.Look != null ? target.Look.Yaw : target.transform.eulerAngles.y;
                goal = target.transform.position + Quaternion.Euler(0f, yaw, 0f) * followOffset + Vector3.up * Mathf.Sin(Time.time * 2.1f) * 0.2f;
                m_ChirpTimer = Mathf.Min(m_ChirpTimer, 1f);
            }
            else goal = transform.position;

            Vector3 desired = (goal - transform.position) * followSharpness;
            desired = Vector3.ClampMagnitude(desired, maxSpeed);
            m_Vel = Vector3.Lerp(m_Vel, desired, 1f - Mathf.Exp(-4f * dt));
            transform.position += m_Vel * dt;
            Vector3 look = m_Vel.sqrMagnitude > 0.3f ? m_Vel : (target != null ? target.transform.forward : transform.forward);
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), 1f - Mathf.Exp(-5f * dt));
        }

        FuelContainer FindFuel(Vector3 from)
        {
            FuelContainer best = null; float bd = searchRange;
            foreach (var g in Grabbable.All)
            {
                if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled) continue;
                var f = g.GetComponent<FuelContainer>();
                if (f == null || f.IsEmpty) continue;
                float d = Vector3.Distance(from, g.transform.position);
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_All.Clear();
    }
}
