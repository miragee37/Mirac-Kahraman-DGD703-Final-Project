// [EĞİTİM] Kulübe içi oynanabilir eğitim (publisher kararı, 2026-12-03). Yeni koşunun ilk kulübe evresinde (gece 1'den ÖNCE),
// kulübede ve doğu avlusunda 8 kısa adım: 1) yürü/koş/zıpla → tebeşir dairesi, 2) dal al + fırlat, 3) iki kişilik varil taşı
// (solo: yavaş tek kişi kaldırma), 4) şömineyi dalla besle, 5) eğitim vanasını tamir et ([E basılı tut], arıza sisteminin aynı hissi;
// EventDirector/BreakdownDirector'a dokunmaz), 6) bedava kısa boruyu eğitim kazığına tak (gerçek StationPartItem + [E basılı tut]),
// 7) mancınık: yalnız bilgi kartı (mancınık eğitimde kurulu değil), 8) "Çanı çal, gece başlasın" → normal akış.
// SUNUCU yetkili: adım/ilerleme NetworkVariable (geç katılan mevcut adımı görür). Adımı takımdan biri yapınca geçer.
// Atla: kaptan (host) F2 ya da Ayarlar → Kontrol → "Eğitimi atla". Gece, eğitim son adıma (çan) gelmeden BAŞLAMAZ
// (NightManager.StartNightServer + ShiftBell bakar). Test argümanları (-autotest, -notutorial, batchmode, -nightseconds) eğitimi açmaz.
// Yeniden kullanım: TrainingValve / TrainingStake (TrainingProps.cs) ve CabinTutorialHud (UI) bağımsız parçalardır; ileride
// "Playground" sahnesi aynı prefab'ı (TutorialSystems) koyup StartServer() çağırabilir.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class CabinTutorial : NetworkBehaviour
    {
        public static CabinTutorial Instance { get; private set; }

        public const int SMove = 0, SThrow = 1, SHeavy = 2, SHearth = 3, SRepair = 4, SInstall = 5, SCatapult = 6, SBell = 7;
        public const int StepCount = 8;
        public const byte OutcomeNone = 0, OutcomeDone = 1, OutcomeSkipped = 2;

        /// <summary>Herkeste: adım değişti (eski, yeni). UI tik/damga için.</summary>
        public static event Action<int, int> OnStepChanged;

        [Header("Noktalar (TutorialBuild bağlar)")]
        [SerializeField] Transform yardPoint;
        [SerializeField] Transform[] branchSpots;
        [SerializeField] Transform barrelSpot;
        [SerializeField] Transform partSpot;
        [SerializeField] TrainingValve valve;
        [SerializeField] TrainingStake stake;
        [Tooltip("Yalnız eğitim sürerken görünen eğitim nesneleri (tebeşir dairesi, vana, kazık)")]
        [SerializeField] GameObject propsRoot;

        [Header("Ayar")]
        [SerializeField] float moveRadius = 2.4f;
        [SerializeField] float heavyCarryMeters = 3.5f;
        [SerializeField] float valveRepairSeconds = 4f;
        [SerializeField] float twoPersonSpeedMultiplier = 1.5f;
        [SerializeField] float catapultCardSeconds = 11f;
        [SerializeField] float hearthStartLevel = 0.25f;
        [Tooltip("Kulübe evresi başladıktan sonra eğitimin açılması için bekleme (yükleme perdesi)")]
        [SerializeField] float startDelay = 2.5f;
        [SerializeField] StationPart trainingPart = StationPart.PipeShort;

        readonly NetworkVariable<bool> m_Running = new NetworkVariable<bool>(false);
        readonly NetworkVariable<byte> m_Step = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Outcome = new NetworkVariable<byte>(OutcomeNone);
        readonly NetworkVariable<bool> m_ValveBroken = new NetworkVariable<bool>(false);
        readonly NetworkVariable<float> m_ValveProgress = new NetworkVariable<float>(0f);
        readonly NetworkVariable<int> m_ValveHolders = new NetworkVariable<int>(0);
        readonly NetworkVariable<bool> m_StakeDone = new NetworkVariable<bool>(false);
        readonly NetworkVariable<ulong> m_BarrelId = new NetworkVariable<ulong>(ulong.MaxValue);
        readonly NetworkVariable<ulong> m_PartId = new NetworkVariable<ulong>(ulong.MaxValue);

        // sunucu
        readonly List<NetworkObject> m_Spawned = new List<NetworkObject>();
        readonly Dictionary<ulong, float> m_Holders = new Dictionary<ulong, float>();
        readonly List<ulong> m_Tmp = new List<ulong>();
        bool m_Decided, m_ThrowSeen;
        float m_HubTimer, m_StepTimer, m_ValveServer, m_ValveSync, m_TickTimer, m_HearthRef;
        Vector3 m_BarrelStart;

        // ---------------------------------------------------------------- statik API
        static bool s_ForceNext;
        const string PrefKey = "fener.tutorial.auto";

        public static bool IsRunning => Instance != null && Instance.IsSpawned && Instance.m_Running.Value;
        /// <summary>Eğitim sürüyor ve henüz son adıma (çan) gelinmedi → gece başlamaz.</summary>
        public static bool BlocksNight => IsRunning && Instance.m_Step.Value < SBell;
        /// <summary>Bu oturumda eğitim sonuna kadar oynandı mı (atlanmadı)?</summary>
        public static bool WasCompleted => Instance != null && Instance.IsSpawned && Instance.m_Outcome.Value == OutcomeDone;

        /// <summary>Yeni koşuda eğitim kendiliğinden açılsın mı (PlayerPrefs; ilk bitişte/atlamada kapanır).</summary>
        public static bool AutoEnabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 1) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Ana menü "Eğitimi tekrar oyna": bir sonraki oturumda (koşul aramadan) eğitim açılır.</summary>
        public static void ForceNextSession() { s_ForceNext = true; }

        /// <summary>Test/otomasyon argümanları eğitimi açmaz ("-tutorial" zorla açar).</summary>
        public static bool TestArgsSkip
        {
            get
            {
                if (Playground.IsActive) return true; // [PLAYGROUND] eğitim yok
                if (FenerUtil.HasArg("-tutorial")) return false;
                if (Application.isBatchMode) return true;
                if (FenerUtil.HasArg("-autotest") || FenerUtil.HasArg("-notutorial") || FenerUtil.HasArg("-nightseconds")) return true;
                return Environment.GetEnvironmentVariable("FENER_AUTOTEST") == "1";
            }
        }

        public int Step => IsSpawned ? m_Step.Value : 0;
        public bool Running => IsSpawned && m_Running.Value;
        public bool ValveBroken => IsSpawned && m_ValveBroken.Value;
        public float ValveProgress01 => IsSpawned ? m_ValveProgress.Value : 0f;
        public int ValveHolderCount => IsSpawned ? m_ValveHolders.Value : 0;
        public bool StakeDone => IsSpawned && m_StakeDone.Value;
        public bool InstallActive => Running && m_Step.Value == SInstall && !m_StakeDone.Value;
        public StationPart TrainingPart => trainingPart;
        public Vector3 YardPoint => yardPoint != null ? yardPoint.position : transform.position;
        public TrainingValve Valve => valve;
        public TrainingStake Stake => stake;
        public float ValveRepairSeconds => valveRepairSeconds;
        public float TwoPersonSpeedMultiplier => twoPersonSpeedMultiplier;
        public float CatapultCardSeconds => catapultCardSeconds;

        public Grabbable Barrel => Resolve(m_BarrelId.Value);
        public Grabbable TrainingPartItem => Resolve(m_PartId.Value);

        Grabbable Resolve(ulong id)
        {
            if (id == ulong.MaxValue || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
            return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(id, out var no) && no != null ? no.GetComponent<Grabbable>() : null;
        }

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake() { Instance = this; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Step.OnValueChanged += HandleStep;
            m_Running.OnValueChanged += HandleRunning;
            ApplyProps();
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                PlayerCarry.OnAnyThrow += HandleThrow;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Step.OnValueChanged -= HandleStep;
            m_Running.OnValueChanged -= HandleRunning;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            PlayerCarry.OnAnyThrow -= HandleThrow;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        void HandleStep(byte a, byte b)
        {
            try { OnStepChanged?.Invoke(a, b); } catch (Exception e) { Debug.LogException(e); }
        }

        void HandleRunning(bool a, bool b) => ApplyProps();

        void ApplyProps()
        {
            if (propsRoot != null && propsRoot.activeSelf != (IsSpawned && m_Running.Value)) propsRoot.SetActive(IsSpawned && m_Running.Value);
        }

        // ---------------------------------------------------------------- sunucu: başlat / bitir
        /// <summary>SUNUCU: eğitimi baştan başlat (önceki eğitim nesneleri silinir).</summary>
        public void StartServer()
        {
            if (!IsServer || !IsSpawned) return;
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase != GamePhase.Hub) return;
            CleanupServer();
            m_Outcome.Value = OutcomeNone;
            m_StakeDone.Value = false;
            m_ValveBroken.Value = false; m_ValveProgress.Value = 0f; m_ValveServer = 0f;
            m_Holders.Clear(); m_ValveHolders.Value = 0;
            m_Running.Value = true;
            EnterStep(SMove);
            Debug.Log("[FENER] Kulübe eğitimi başladı");
        }

        /// <summary>SUNUCU: eğitimi bitir. skipped: atlandı (gece başladı / kaptan atladı).</summary>
        public void EndServer(bool skipped)
        {
            if (!IsServer || !IsSpawned || !m_Running.Value) return;
            m_Running.Value = false;
            if (m_Outcome.Value != OutcomeDone) m_Outcome.Value = skipped ? OutcomeSkipped : OutcomeDone;
            m_ValveBroken.Value = false;
            m_Holders.Clear(); m_ValveHolders.Value = 0;
            CleanupServer();
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase == GamePhase.Hub && Hearth.Instance != null) Hearth.Instance.DebugSetLevelServer(1f);
            AutoEnabled = false;
            Debug.Log($"[FENER] Kulübe eğitimi bitti ({(skipped ? "atlandı" : "tamam")}, adım {m_Step.Value + 1}/{StepCount})");
        }

        void CleanupServer()
        {
            foreach (var no in m_Spawned)
            {
                if (no == null || !no.IsSpawned) continue;
                var g = no.GetComponent<Grabbable>();
                if (g != null) g.ReleaseAllServer();
                try { no.Despawn(true); } catch (Exception e) { Debug.LogWarning("[FENER] Eğitim nesnesi silinemedi: " + e.Message); }
            }
            m_Spawned.Clear();
            m_BarrelId.Value = ulong.MaxValue; m_PartId.Value = ulong.MaxValue;
        }

        void HandleNightStarted()
        {
            // gece başladı (çan ya da test zorlaması): eğitim kapanır; son adımdaysa "tamam" sayılır
            if (m_Running.Value) EndServer(m_Step.Value < SBell);
        }

        void HandleThrow(PlayerController p, Grabbable g)
        {
            if (IsServer && m_Running.Value && m_Step.Value == SThrow) m_ThrowSeen = true;
        }

        // ---------------------------------------------------------------- istemci → sunucu
        /// <summary>Yerel oyuncu: eğitimi atla (yalnız kaptan; diğerleri yok sayılır).</summary>
        public void RequestSkip() { if (IsSpawned) SkipRpc(); }
        /// <summary>Yerel oyuncu: eğitimi baştan oyna (yalnız kaptan, kulübe evresinde).</summary>
        public void RequestRestart() { if (IsSpawned) RestartRpc(); }

        [Rpc(SendTo.Server)]
        void SkipRpc(RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            if (!m_Running.Value) return;
            bool early = m_Step.Value < SBell; // [v0.15.5] son adımda (çan) F2 = fişi kapat: eğitim "tamam" sayılır, "atlandı" duyurusu yok
            EndServer(early);
            var nm = NightManager.Instance;
            if (nm != null && early) nm.BroadcastToast(Loc.Pack("ctut.toast.skipped"), ToastKind.Info);
        }

        [Rpc(SendTo.Server)]
        void RestartRpc(RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            StartServer();
        }

        // ---------------------------------------------------------------- sunucu: adımlar
        void EnterStep(int i)
        {
            m_Step.Value = (byte)Mathf.Clamp(i, 0, StepCount - 1);
            m_StepTimer = 0f; m_ThrowSeen = false;
            switch (i)
            {
                case SThrow:
                    EnsureBranches(branchSpots != null ? branchSpots.Length : 1);
                    break;
                case SHeavy:
                    SpawnBarrel();
                    break;
                case SHearth:
                    EnsureBranches(1);
                    if (Hearth.Instance != null) { Hearth.Instance.DebugSetLevelServer(hearthStartLevel); m_HearthRef = Hearth.Instance.Level; }
                    break;
                case SRepair:
                    m_ValveServer = 0f; m_ValveProgress.Value = 0f;
                    m_Holders.Clear(); m_ValveHolders.Value = 0;
                    m_ValveBroken.Value = true;
                    if (valve != null) Sfx.PlayNet("breakdown_alarm", valve.transform.position);
                    break;
                case SInstall:
                    SpawnPart();
                    break;
            }
            Debug.Log($"[FENER] Kulübe eğitimi: adım {i + 1}/{StepCount}");
        }

        void Advance()
        {
            int s = m_Step.Value;
            if (s >= SBell) return;
            EnterStep(s + 1);
            if (s + 1 == SBell) { m_Outcome.Value = OutcomeDone; AutoEnabled = false; }
        }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            var nm = NightManager.Instance;
            if (nm == null || !nm.IsSpawned) return;

            if (!m_Decided)
            {
                if (nm.Phase != GamePhase.Hub) { m_Decided = true; return; }
                bool hostReady = false;
                foreach (var p in PlayerController.All) if (p != null && p.IsSpawned && p.OwnerClientId == NetworkManager.ServerClientId) hostReady = true;
                if (!hostReady) return;
                m_HubTimer += Time.deltaTime;
                if (m_HubTimer < startDelay) return;
                m_Decided = true;
                bool force = s_ForceNext; s_ForceNext = false;
                bool auto = AutoEnabled && nm.NightIndex == 0 && nm.Strikes == 0 && !TestArgsSkip;
                if (force || auto) StartServer();
                return;
            }

            if (!m_Running.Value) return;
            if (nm.Phase != GamePhase.Hub) { EndServer(m_Step.Value < SBell); return; }
            float dt = Time.deltaTime;
            m_StepTimer += dt;
            switch (m_Step.Value)
            {
                case SMove:
                    {
                        Vector3 c = YardPoint;
                        foreach (var p in PlayerController.All)
                        {
                            if (p == null || !p.IsSpawned || p.IsGhost) continue;
                            if (FenerUtil.Flat(p.transform.position - c).magnitude <= moveRadius && Mathf.Abs(p.transform.position.y - c.y) < 2.5f) { Advance(); break; }
                        }
                        break;
                    }
                case SThrow:
                    if (m_ThrowSeen) Advance();
                    else if (m_StepTimer > 3f && CountLiveBranches() == 0) EnsureBranches(1);
                    break;
                case SHeavy:
                    {
                        var b = Barrel;
                        if (b == null || !b.IsSpawned) { SpawnBarrel(); break; }
                        if (b.IsHeld && FenerUtil.Flat(b.transform.position - m_BarrelStart).magnitude >= heavyCarryMeters) Advance();
                        break;
                    }
                case SHearth:
                    {
                        var h = Hearth.Instance;
                        if (h == null) { Advance(); break; }
                        if (h.Level > m_HearthRef + 0.02f) { Advance(); break; }
                        m_HearthRef = Mathf.Min(m_HearthRef, h.Level);
                        if (m_StepTimer > 3f && CountLiveBranches() == 0) { EnsureBranches(1); m_StepTimer = 0f; }
                        break;
                    }
                case SRepair:
                    ValveTick(dt);
                    break;
                case SInstall:
                    {
                        if (m_StakeDone.Value) { Advance(); break; }
                        var part = TrainingPartItem;
                        if (part == null || !part.IsSpawned) SpawnPart();
                        break;
                    }
                case SCatapult:
                    if (m_StepTimer >= catapultCardSeconds) Advance();
                    break;
            }
        }

        // ---------------------------------------------------------------- sunucu: doğurma
        int CountLiveBranches()
        {
            int n = 0;
            foreach (var no in m_Spawned) if (no != null && no.IsSpawned && no.GetComponent<Firewood>() != null) n++;
            return n;
        }

        void EnsureBranches(int want)
        {
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            if (pf == null || pf.branch == null) { Debug.LogWarning("[FENER] Eğitim: dal prefab'ı yok"); return; }
            int have = CountLiveBranches();
            for (int k = have; k < want; k++)
            {
                Vector3 p = SpotPos(branchSpots, k);
                var no = SpawnDirector.SpawnNetworkPrefab(pf.branch, p + Vector3.up * 0.35f, Quaternion.Euler(0f, 30f + 47f * k, 90f));
                if (no != null) m_Spawned.Add(no);
            }
        }

        void SpawnBarrel()
        {
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            var prefab = pf != null ? pf.fuelBarrel : null;
            if (prefab == null) { Debug.LogWarning("[FENER] Eğitim: varil prefab'ı yok → adım geçildi"); Advance(); return; }
            var old = Barrel;
            if (old != null && old.IsSpawned) { old.ReleaseAllServer(); try { old.NetworkObject.Despawn(true); } catch { } }
            Vector3 p = barrelSpot != null ? barrelSpot.position : YardPoint + Vector3.right * 2f;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, p + Vector3.up * 0.6f, Quaternion.identity);
            if (no == null) { Advance(); return; }
            m_Spawned.Add(no);
            m_BarrelId.Value = no.NetworkObjectId;
            m_BarrelStart = no.transform.position;
        }

        void SpawnPart()
        {
            var pf = SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;
            var prefab = pf != null ? pf.PartPrefab(trainingPart) : null;
            if (prefab == null) { Debug.LogWarning("[FENER] Eğitim: parça prefab'ı yok → adım geçildi"); Advance(); return; }
            Vector3 p = partSpot != null ? partSpot.position : YardPoint;
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, p + Vector3.up * 0.4f, Quaternion.Euler(0f, 20f, 0f));
            if (no == null) { Advance(); return; }
            m_Spawned.Add(no);
            m_PartId.Value = no.NetworkObjectId;
        }

        Vector3 SpotPos(Transform[] spots, int k)
        {
            if (spots != null && spots.Length > 0 && spots[k % spots.Length] != null) return spots[k % spots.Length].position + Vector3.right * 0.4f * (k / spots.Length);
            return YardPoint + new Vector3(0.8f * k, 0f, -1f);
        }

        // ---------------------------------------------------------------- sunucu: eğitim vanası (TrainingValve çağırır)
        internal void ValveHoldStartServer(ulong clientId)
        {
            if (!IsServer || !m_ValveBroken.Value) return;
            m_Holders[clientId] = Time.time;
            m_ValveHolders.Value = m_Holders.Count;
        }

        internal void ValveHoldEndServer(ulong clientId)
        {
            if (!IsServer) return;
            if (m_Holders.Remove(clientId)) m_ValveHolders.Value = m_Holders.Count;
        }

        internal void ValveInteractServer(ulong clientId)
        {
            if (!IsServer || !m_ValveBroken.Value) return;
            if (m_ValveServer >= 0.6f) ValveRepairedServer();
        }

        void ValveTick(float dt)
        {
            if (!m_ValveBroken.Value) { Advance(); return; }
            if (m_Holders.Count == 0 || valve == null) return;
            m_Tmp.Clear();
            foreach (var kv in m_Holders)
            {
                var p = PlayerController.Get(kv.Key);
                bool far = p != null && Vector3.Distance(p.transform.position, valve.transform.position) > 7f;
                bool timeout = Time.time - kv.Value > valveRepairSeconds * 2f + 4f;
                if (p == null || p.IsGhost || far || timeout) m_Tmp.Add(kv.Key);
            }
            foreach (var id in m_Tmp) m_Holders.Remove(id);
            if (m_ValveHolders.Value != m_Holders.Count) m_ValveHolders.Value = m_Holders.Count;
            if (m_Holders.Count == 0) return;
            float rate = 1f / Mathf.Max(0.5f, valveRepairSeconds) * (m_Holders.Count >= 2 ? twoPersonSpeedMultiplier : 1f);
            m_ValveServer = Mathf.Min(1f, m_ValveServer + rate * dt);
            m_ValveSync -= dt;
            if (m_ValveSync <= 0f || m_ValveServer >= 1f) { m_ValveSync = 0.1f; m_ValveProgress.Value = m_ValveServer; }
            m_TickTimer -= dt;
            if (m_TickTimer <= 0f) { m_TickTimer = 0.75f; Sfx.PlayNet("wrench_tighten", valve.transform.position); }
            if (m_ValveServer >= 1f) ValveRepairedServer();
        }

        void ValveRepairedServer()
        {
            if (!m_ValveBroken.Value) return;
            m_ValveServer = 1f; m_ValveProgress.Value = 1f;
            m_Holders.Clear(); m_ValveHolders.Value = 0;
            m_ValveBroken.Value = false;
            if (valve != null) Sfx.PlayNet("wrench_tighten", valve.transform.position);
            Advance();
        }

        // ---------------------------------------------------------------- sunucu: eğitim kazığı (TrainingStake çağırır)
        internal void StakeInstalledServer(ulong clientId, StationPartItem it)
        {
            if (!IsServer || !InstallActive || it == null) return;
            var g = it.Grabbable;
            if (g != null) g.ReleaseAllServer();
            var no = it.GetComponent<NetworkObject>();
            try { if (no != null && no.IsSpawned) no.Despawn(true); } catch (Exception e) { Debug.LogWarning("[FENER] Eğitim parçası silinemedi: " + e.Message); }
            m_PartId.Value = ulong.MaxValue;
            m_StakeDone.Value = true;
            if (stake != null) { Sfx.PlayNet("wrench_tighten", stake.transform.position + Vector3.up * 0.5f); Sfx.PlayNet(Sfx.ImpactMetal, stake.transform.position + Vector3.up * 0.4f); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { OnStepChanged = null; }
    }
}
