// [M2] Ambar yanındaki BÜYÜK DEPO (boru hattının kaynağı): oyuncular bidon/varili FunnelPoint'e döker ([E basılı tut], FuelIntake
// ile aynı akış). Boru hattı TAMAMSA depo gece boyunca fenere sabit hızla akar (fener doluysa beklemede); depo boşsa akış yok.
// Hat tamam değilken depo yalnız biriktirir. Seviye sezon boyu kalır (3 ihtarda sıfırlanır). Görsel: LevelFill Y ölçeği,
// GaugeNeedle Z açısı (-90 boş … +90 dolu), akarken boru hattının Installed/Fuel çocukları ışır.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FuelDepot : NetworkBehaviour, IHoldInteractable
    {
        public static FuelDepot Instance { get; private set; }

        [Header("Ayar")]
        [Tooltip("Depo kapasitesi (fener yakıt birimi; bidon 12, varil 35). 2 kişi 20 dk'lık gece ~310 birim yakar.")]
        [SerializeField] float capacity = 150f;
        [Tooltip("Hat tamamken fenere akış hızı (birim/sn). Fener tüketimi 0.20–0.38/sn → depo dolu oldukça fener dolu kalır.")]
        [SerializeField] float flowRate = 0.6f;
        [Tooltip("Döküm hızı (birim/sn)")]
        [SerializeField] float pourRate = 9f;
        [Tooltip("Taşınan kap huniye en fazla bu kadar uzak olabilir (m)")]
        [SerializeField] float maxContainerDistance = 4.5f;
        [Tooltip("Hangi kurulum bu depoyu fenere bağlar")]
        [SerializeField] string pipelineId = StationCatalog.Pipeline;

        [Header("Görsel (builder bağlar)")]
        [SerializeField] Transform funnelPoint;
        [SerializeField] Transform levelFill;
        [SerializeField] Transform gaugeNeedle;

        readonly NetworkVariable<float> m_Level = new NetworkVariable<float>(0f);
        readonly NetworkVariable<bool> m_Flowing = new NetworkVariable<bool>(false);
        readonly NetworkVariable<int> m_Pourers = new NetworkVariable<int>(0);
        float m_ServerLevel;
        float m_SyncTimer, m_SoundTimer, m_FlowSoundTimer;
        readonly Dictionary<ulong, float> m_Active = new Dictionary<ulong, float>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        float m_VisLevel = -1f;
        Vector3 m_FillScale = Vector3.one;
        bool m_FlowVis;

        // ---------------------------------------------------------------- genel API
        public float Level => IsSpawned ? m_Level.Value : m_ServerLevel;
        public float Capacity => capacity;
        public float Level01 => capacity > 0f ? Mathf.Clamp01(Level / capacity) : 0f;
        /// <summary>Şu an fenere yakıt akıyor mu (hat tamam + depo dolu + fener dolu değil + gece)?</summary>
        public bool IsFlowing => m_Flowing.Value;
        public float FlowRate => flowRate;
        public bool IsPouring => m_Pourers.Value > 0;
        public Vector3 FunnelPos => funnelPoint != null ? funnelPoint.position : transform.position + Vector3.up;
        Installation Pipeline => StationManager.Instance != null ? StationManager.Instance.Get(pipelineId) : null;
        public bool PipelineComplete { get { var p = Pipeline; return p != null && p.IsComplete; } }

        void Awake()
        {
            Instance = this;
            if (levelFill != null) m_FillScale = levelFill.localScale;
        }

        public override void OnNetworkSpawn() { Instance = this; m_VisLevel = -1f; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: depoya yakıt ekle, kabul edilen miktarı döndürür.</summary>
        public float AddFuelServer(float amount)
        {
            if (!IsServer || amount <= 0f) return 0f;
            float add = Mathf.Min(amount, Mathf.Max(0f, capacity - m_ServerLevel));
            if (add <= 0f) return 0f;
            SetLevelServer(m_ServerLevel + add, false);
            return add;
        }
        public void DebugSetLevelServer(float v) { if (IsServer) SetLevelServer(v, true); }
        public void ResetServer() { if (!IsServer) return; SetLevelServer(0f, true); m_Active.Clear(); m_Pourers.Value = 0; m_Flowing.Value = false; }

        void SetLevelServer(float v, bool push)
        {
            m_ServerLevel = Mathf.Clamp(v, 0f, capacity);
            if (push || Mathf.Abs(m_Level.Value - m_ServerLevel) >= 0.5f || m_ServerLevel <= 0f || m_ServerLevel >= capacity) { m_Level.Value = m_ServerLevel; m_SyncTimer = 1f; }
        }

        static FuelContainer HeldContainer(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<FuelContainer>() : null;
        }

        float PourServer(PlayerController p, float maxAmount)
        {
            var can = HeldContainer(p);
            if (!IsServer || can == null || can.IsEmpty) return 0f;
            Vector3 fp = FunnelPos;
            if (Vector3.Distance(can.transform.position, fp) > maxContainerDistance + 1.5f && Vector3.Distance(p.transform.position, fp) > maxContainerDistance + 1f) return 0f;
            float accepted = AddFuelServer(Mathf.Min(maxAmount, can.Fuel));
            if (accepted > 0f) can.TakeFuelServer(accepted);
            return accepted;
        }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            ApplyVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            // döküm
            if (m_Active.Count > 0)
            {
                m_Tmp.Clear();
                bool poured = false;
                foreach (var kv in m_Active)
                {
                    var p = PlayerController.Get(kv.Key);
                    if (p == null || p.IsGhost || Time.time - kv.Value > 30f || !CanInteract(p)) { m_Tmp.Add(kv.Key); continue; }
                    if (PourServer(p, pourRate * dt) > 0f) poured = true; else m_Tmp.Add(kv.Key);
                }
                foreach (var id in m_Tmp) m_Active.Remove(id);
                if (m_Pourers.Value != m_Active.Count) m_Pourers.Value = m_Active.Count;
                if (poured) { m_SoundTimer -= dt; if (m_SoundTimer <= 0f) { m_SoundTimer = 0.9f; Sfx.PlayNet("fuel_pour", FunnelPos); } }
            }

            // fenere akış
            var nm = NightManager.Instance;
            bool flowing = false;
            if (nm != null && nm.IsNight && m_ServerLevel > 0.001f && PipelineComplete && !PipelineBreak.IsBurst && nm.ServerFuel < nm.MaxFuel - 0.25f)
            {
                float want = Mathf.Min(flowRate * dt, m_ServerLevel);
                float got = nm.AddFuelServer(want, ulong.MaxValue);
                if (got > 0f) { m_ServerLevel -= got; flowing = true; }
            }
            // hat tamam + depoda yakıt varken fener dolu olsa da "akış hazır" görseli açık kalsın (titreşmesin)
            bool vis = flowing || (nm != null && nm.IsNight && PipelineComplete && !PipelineBreak.IsBurst && m_ServerLevel > 0.001f);
            if (m_Flowing.Value != vis) m_Flowing.Value = vis;
            m_SyncTimer -= dt;
            if (m_SyncTimer <= 0f || Mathf.Abs(m_Level.Value - m_ServerLevel) >= 0.5f || (m_ServerLevel <= 0f && m_Level.Value > 0f))
            { m_Level.Value = m_ServerLevel; m_SyncTimer = 1f; }
            if (flowing) { m_FlowSoundTimer -= dt; if (m_FlowSoundTimer <= 0f) { m_FlowSoundTimer = 6f; Sfx.PlayNet("fuel_pour", transform.position + Vector3.up * 0.5f); } }
        }

        // ---------------------------------------------------------------- görsel (herkeste)
        void ApplyVisuals(float dt)
        {
            float t = Level01;
            m_VisLevel = m_VisLevel < 0f ? t : Mathf.MoveTowards(m_VisLevel, t, dt * 0.5f);
            if (levelFill != null)
            {
                levelFill.localScale = new Vector3(m_FillScale.x, m_FillScale.y * Mathf.Max(0.001f, m_VisLevel), m_FillScale.z);
                bool on = m_VisLevel > 0.002f;
                if (levelFill.gameObject.activeSelf != on) levelFill.gameObject.SetActive(on);
            }
            if (gaugeNeedle != null) gaugeNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-90f, 90f, m_VisLevel));
            bool flow = IsSpawned && m_Flowing.Value;
            var pipe = Pipeline;
            if (pipe != null && (flow != m_FlowVis || flow != pipe.FlowVisual)) { m_FlowVis = flow; pipe.SetFlowVisual(flow); }
        }

        // ---------------------------------------------------------------- IInteractable
        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            int lv = Mathf.RoundToInt(Level), cap = Mathf.RoundToInt(capacity);
            var can = HeldContainer(viewer);
            string tail = PipelineComplete ? Loc.T("depot.linked") : Loc.T("depot.unlinked");
            if (Level >= capacity - 0.5f) return Loc.F("depot.full", lv, cap) + " " + tail;
            if (can == null) return Loc.F("depot.name", lv, cap) + " " + tail;
            if (can.IsEmpty) return Loc.T("intake.empty");
            return Loc.T("p.holdE") + " " + Loc.F("depot.pour", Mathf.CeilToInt(can.Fuel), lv, cap);
        }

        public bool CanInteract(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return false;
            var can = HeldContainer(viewer);
            return can != null && !can.IsEmpty && Level < capacity - 0.5f;
        }

        public float HoldDuration
        {
            get
            {
                var can = HeldContainer(PlayerController.Local);
                if (can == null) return 1f;
                float amount = Mathf.Min(can.Fuel, Mathf.Max(0f, capacity - Level));
                return Mathf.Max(0.5f, amount / Mathf.Max(0.1f, pourRate));
            }
        }

        public void OnHoldStartServer(ulong clientId)
        {
            if (!IsServer) return;
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            m_Active[clientId] = Time.time;
            m_Pourers.Value = m_Active.Count;
            m_SoundTimer = 0f;
        }

        public void OnHoldEndServer(ulong clientId, bool completed)
        {
            if (!IsServer) return;
            if (m_Active.Remove(clientId)) m_Pourers.Value = m_Active.Count;
        }

        public void OnInteractServer(ulong clientId)
        {
            var p = PlayerController.Get(clientId);
            if (!CanInteract(p)) return;
            PourServer(p, float.MaxValue);
        }
    }
}
