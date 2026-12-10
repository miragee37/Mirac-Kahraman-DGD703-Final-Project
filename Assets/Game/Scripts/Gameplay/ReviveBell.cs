// Lamba odasındaki Ruh Çanı (GDD 3): odada en az bir hayalet varken canlı biri [E basılı tut] 4 sn → hayalet canlanır, fenerden 8 yakıt düşer.
// Hayaletler lamba odası hacmine (tetik collider) girmelidir. Sınırsız ama her diriltmenin yakıt bedeli var.
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class ReviveBell : NetworkBehaviour, IHoldInteractable
    {
        public static ReviveBell Instance { get; private set; }

        [Tooltip("Lamba odası hacmi (isTrigger). Hayaletler bunun içinde olmalı. Boşsa çan çevresinde yarıçap.")]
        [SerializeField] Collider roomVolume;
        [Tooltip("Hacim yoksa oda yarıçapı (m)")]
        [SerializeField] float fallbackRoomRadius = 4.5f;
        [Tooltip("Dirilen oyuncunun belireceği nokta (boşsa çanın önü)")]
        [SerializeField] Transform revivePoint;
        [Tooltip("Sallanan çan görseli (isteğe bağlı)")]
        [SerializeField] Transform bellVisual;
        [Tooltip("Dirilince açılan efekt (yerel, isteğe bağlı)")]
        [SerializeField] GameObject reviveFxPrefab;
        [Tooltip("Sadece gece mi çalınır?")]
        [SerializeField] bool onlyAtNight = true;

        readonly NetworkVariable<int> m_Ringers = new NetworkVariable<int>(0);
        readonly HashSet<ulong> m_Holding = new HashSet<ulong>();
        float m_Swing;
        Quaternion m_BellBase = Quaternion.identity;

        void Awake()
        {
            Instance = this;
            if (bellVisual != null) m_BellBase = bellVisual.localRotation;
        }
        public override void OnNetworkSpawn() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public bool InRoom(Vector3 p)
        {
            if (roomVolume != null && roomVolume.enabled)
            {
                if (!roomVolume.bounds.Contains(p)) return false;
                if (roomVolume is BoxCollider || roomVolume is SphereCollider || roomVolume is CapsuleCollider)
                    return (roomVolume.ClosestPoint(p) - p).sqrMagnitude < 0.0001f;
                return true;
            }
            return (p - transform.position).sqrMagnitude <= fallbackRoomRadius * fallbackRoomRadius;
        }

        /// <summary>Lamba odasındaki hayaletler.</summary>
        public List<PlayerController> GhostsInRoom()
        {
            var l = new List<PlayerController>();
            foreach (var p in PlayerController.All)
                if (p != null && p.IsGhost && InRoom(p.transform.position + Vector3.up * 0.3f)) l.Add(p);
            return l;
        }

        public int GhostsInRoomCount { get { int n = 0; foreach (var p in PlayerController.All) if (p != null && p.IsGhost && InRoom(p.transform.position + Vector3.up * 0.3f)) n++; return n; } }

        bool PhaseOk => !onlyAtNight || (NightManager.Instance != null && NightManager.Instance.IsNight);
        float Cost => GameBalance.Current.reviveFuelCost;

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null) return "";
            if (viewer.IsGhost) return Loc.T("rev.ghost");
            if (!PhaseOk) return Loc.T("rev.name");
            int n = GhostsInRoomCount;
            if (n == 0) return PlayerLife.GhostCount > 0 ? Loc.T("rev.needGhost") : Loc.T("rev.name");
            return Loc.T("p.holdE") + " " + Loc.F("rev.ring", n, Mathf.RoundToInt(Cost));
        }

        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && PhaseOk && GhostsInRoomCount > 0;
        public float HoldDuration => GameBalance.Current.reviveHoldSeconds;

        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer) return;
            m_Holding.Add(clientId);
            m_Ringers.Value = m_Holding.Count;
            RingFxRpc(0.5f);
        }

        public void OnHoldEndServer(ulong clientId, bool completed)
        {
            if (!IsServer) return;
            m_Holding.Remove(clientId);
            m_Ringers.Value = m_Holding.Count;
        }

        public void OnInteractServer(ulong clientId)
        {
            var reviver = PlayerController.Get(clientId);
            if (!CanInteract(reviver)) return;
            PlayerController best = null; float bd = float.MaxValue;
            foreach (var g in GhostsInRoom())
            {
                float d = Vector3.Distance(g.transform.position, transform.position);
                if (d < bd) { bd = d; best = g; }
            }
            if (best != null) ReviveGhostServer(best, clientId);
        }

        /// <summary>SUNUCU: hayaleti çanın önünde dirilt, yakıt düş, ses + bildirim. Doğrulama yapmaz (test/olay için de kullanılır).</summary>
        public bool ReviveGhostServer(PlayerController ghost, ulong reviverClientId)
        {
            if (!IsServer || ghost == null || !ghost.IsGhost || ghost.Life == null) return false;
            var nm = NightManager.Instance;
            Vector3 pos = FreeRevivePos(revivePoint != null ? revivePoint.position : transform.position + transform.forward * 1.2f + Vector3.up * 0.1f);
            Quaternion rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.position - pos, Vector3.up).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(transform.position - pos, Vector3.up) : Vector3.forward);
            ghost.Life.ReviveServer(pos, rot);
            Sfx.PlayNet("spirit_bell", transform.position);
            RingFxRpc(1f);
            ReviveFxRpc(pos);
            if (nm != null)
            {
                nm.ConsumeFuelServer(Cost);
                nm.RecordReviveServer(reviverClientId);
                var r = PlayerController.Get(reviverClientId);
                nm.BroadcastToast(r != null && r != ghost ? Loc.Pack("toast.revivedBy", r.Nickname, ghost.Nickname, Mathf.RoundToInt(Cost)) : Loc.Pack("toast.revived", ghost.Nickname, Mathf.RoundToInt(Cost)), ToastKind.Good);
                if (reviverClientId != ulong.MaxValue && reviverClientId != ghost.OwnerClientId) nm.GrantAchievementServer(reviverClientId, Achievements.Reviver);
            }
            return true;
        }

        /// <summary>[LEFTOVERS] Diriltme noktası çanın önünde duran (çalan) oyuncunun içine düşmesin: çevrede boş bir yer seç.
        /// (İç içe doğan kapsüller çalanı çan çerçevesiyle cam arasına sıkıştırıyordu.)</summary>
        Vector3 FreeRevivePos(Vector3 basePos)
        {
            Vector3 c = transform.position; c.y = basePos.y;
            Vector3 off = basePos - c;
            // boş adaylar arasından merdiven ağzına (iniş yolu) en uzak olanı: dirilen, çalanın inişini kapatmasın
            Vector3 stair = Fener.Visual.IslandAnchors.LampRoomStairArrival;
            Vector3 best = basePos; float bestD = -1f;
            foreach (float a in new[] { 0f, 35f, -35f, 70f, -70f, 110f, -110f })
            {
                Vector3 p = c + Quaternion.Euler(0f, a, 0f) * off;
                bool busy = false;
                foreach (var pl in PlayerController.All)
                    if (pl != null && !pl.IsGhost && FenerUtil.Flat(pl.transform.position - p).magnitude < 0.9f) { busy = true; break; }
                if (busy) continue;
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.5f, 0.33f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                float d = FenerUtil.Flat(p - stair).magnitude;
                if (d > bestD) { bestD = d; best = p; }
            }
            return best;
        }

        [Rpc(SendTo.ClientsAndHost)]
        void RingFxRpc(float strength) { m_Swing = Mathf.Max(m_Swing, strength); }

        [Rpc(SendTo.ClientsAndHost)]
        void ReviveFxRpc(Vector3 pos)
        {
            if (reviveFxPrefab != null) { var fx = Instantiate(reviveFxPrefab, pos, Quaternion.identity); Destroy(fx, 6f); }
        }

        void Update()
        {
            if (bellVisual == null) return;
            if (m_Ringers.Value > 0) m_Swing = Mathf.Max(m_Swing, 0.35f);
            if (m_Swing <= 0f) return;
            m_Swing = Mathf.Max(0f, m_Swing - Time.deltaTime * 0.5f);
            float a = Mathf.Sin(Time.time * 11f) * 24f * m_Swing;
            bellVisual.localRotation = m_BellBase * Quaternion.Euler(a, 0f, 0f);
        }
    }
}
