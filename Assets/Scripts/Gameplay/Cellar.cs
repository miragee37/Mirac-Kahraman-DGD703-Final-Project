// [M3] Kulübe bodrumu (GDD ilke A: kaya düşmesi → bodrumdan KAZMA). Sunucu yetkili:
//  • Kapak: [E] aç/kapat (menteşe X 0 → 105°, NetworkVariable; geç katılan doğru açıyı görür). Üstünde biri dururken açılmaz.
//  • Merdiven: kapak açıkken deliğe bakıp [E] → bodruma iner (ışınlanma); merdiven dibinde [E] → yukarı çıkar (kapak kapalıysa açar).
//  • Lamba: kapak açıkken ya da içeride biri varken yanar.
//  • Raf: kazma + balta, her biri oyuncu sayısı kadar (GDD "alet sayısı = oyuncu sayısı"); kulübe evresinde eksikler doğar, yerdekiler
//    rafa döner (kulübe rafındaki aletler gibi; SpawnDirector bu aletleri kulübe rafına taşımaz). Rafta kinematik asılı durur.
//  • Küçük buluntu: sezon başında (ilk kulübe evresi) parça rafına 0–2 değerli eşya.
//    TODO(M3 parça): parça-parça satın alma sistemi (StationManager/StationCatalog) oturunca buraya rastgele 0–1 yedek kurulum parçası da konmalı.
//  • Bodrum zemini deniz seviyesinin altında: OceanBounds StationAnchors.InsideCellar ile su/kurtarmayı atlar.
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Cellar : NetworkBehaviour
    {
        public static Cellar Instance { get; private set; }

        [Header("Sanat (sahne kurucu bağlar: Island/Buildings/Cabin)")]
        [SerializeField] Transform hatch;
        [SerializeField] GameObject lampGlow;
        [SerializeField] Light lampLight;
        [SerializeField] Transform ladderTop, ladderBottom;
        [SerializeField] Transform slotPickaxe, slotAxe;
        [SerializeField] Transform[] partSpots;
        [Header("Tetikler (prefab)")]
        [SerializeField] Transform lidTrigger;
        [SerializeField] Collider holeTrigger;
        [Header("Ayar")]
        [SerializeField] float openAngle = 105f;
        [SerializeField] float swingSpeed = 170f;
        [SerializeField] int maxFinds = 2;

        readonly NetworkVariable<bool> m_Open = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_Lamp = new NetworkVariable<bool>(false);

        float m_Angle;
        bool m_Moving;
        float m_NextTick;
        bool m_SeededSeason;
        static readonly Vector3 LidTriggerLocal = new Vector3(0f, 0.03f, -0.45f);

        public bool IsOpen => m_Open.Value;
        public bool LampOn => m_Lamp.Value;
        public float HatchAngle => m_Angle;
        /// <summary>Kapağın (kapalı) ortası (dünya).</summary>
        public Vector3 HatchCenter => StationAnchors.CellarHatchWorld;
        /// <summary>Yukarı çıkınca durulan yer (kapak deliğinin güneyi, kulübe zemini).</summary>
        public Vector3 TopExit => (ladderTop != null ? ladderTop.position : StationAnchors.CellarHatchWorld) + new Vector3(0f, 0.08f, -0.95f);
        /// <summary>Aşağı inince durulan yer (merdiven dibinin önü, bodrum zemini).</summary>
        public Vector3 BottomExit => (ladderBottom != null ? ladderBottom.position : StationAnchors.CellarFloorWorld) + new Vector3(0f, 0.08f, -0.55f);
        public Vector3 LadderBottomPos => ladderBottom != null ? ladderBottom.position : StationAnchors.CellarFloorWorld;
        public Transform SlotPickaxe => slotPickaxe;

        void Awake() { FindArtFallback(); }

        /// <summary>Sahne kurucu bağlamadıysa sanatı adından bul (kulübe prefab'ı: Cellar/…, CellarHatch, CellarLamp).</summary>
        void FindArtFallback()
        {
            if (hatch != null && ladderTop != null) return;
            var h = GameObject.Find("CellarHatch");
            var cabin = h != null ? h.transform.parent : null;
            if (cabin == null) return;
            if (hatch == null) hatch = h.transform;
            var cel = cabin.Find("Cellar");
            if (cel != null)
            {
                if (ladderTop == null) ladderTop = cel.Find("LadderTop");
                if (ladderBottom == null) ladderBottom = cel.Find("LadderBottom");
                if (slotPickaxe == null) slotPickaxe = cel.Find("ToolSlot_Pickaxe");
                if (slotAxe == null) slotAxe = cel.Find("ToolSlot_Axe");
                if (partSpots == null || partSpots.Length == 0)
                {
                    var l = new List<Transform>();
                    for (int i = 0; i < 3; i++) { var p = cel.Find("PartSpot_" + i); if (p != null) l.Add(p); }
                    partSpots = l.ToArray();
                }
            }
            var lamp = cabin.Find("CellarLamp");
            if (lamp != null)
            {
                if (lampGlow == null) { var g = lamp.Find("LampGlow"); if (g != null) lampGlow = g.gameObject; }
                if (lampLight == null) { var l = lamp.Find("LampLight"); if (l != null) lampLight = l.GetComponent<Light>(); }
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Open.OnValueChanged += OnOpenChanged;
            m_Lamp.OnValueChanged += OnLampChanged;
            m_Angle = m_Open.Value ? openAngle : 0f;
            ApplyHatch(); ApplyLamp();
            if (IsServer)
            {
                NightManager.OnHubStartedServer += HandleHub;
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnRunResetServer += HandleRunReset;
                PlayerController.OnPlayerSpawned += HandlePlayerSpawned;
                var nm = NightManager.Instance;
                if (nm == null || nm.Phase == GamePhase.Hub) HandleHub();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            m_Open.OnValueChanged -= OnOpenChanged;
            m_Lamp.OnValueChanged -= OnLampChanged;
            NightManager.OnHubStartedServer -= HandleHub;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnRunResetServer -= HandleRunReset;
            PlayerController.OnPlayerSpawned -= HandlePlayerSpawned;
        }

        void OnOpenChanged(bool prev, bool cur)
        {
            m_Moving = true;
            Sfx.Play("trapdoor_creak", HatchCenter, cur ? 1f : 0.75f, cur ? 1f : 1.1f);
            ApplyTriggers();
        }

        void OnLampChanged(bool prev, bool cur)
        {
            ApplyLamp();
            if (cur) Sfx.Play("lantern_click", lampLight != null ? lampLight.transform.position : HatchCenter, 0.5f);
        }

        // ---------------------------------------------------------------- etkileşim
        public string PromptFor(CellarSpot spot, PlayerController viewer)
        {
            if (viewer == null) return "";
            switch (spot)
            {
                case CellarSpot.Lid:
                    if (viewer.IsGhost) return "";
                    if (!IsOpen && SomeoneOnLid()) return Loc.T("cellar.blocked");
                    return Loc.T(IsOpen ? "cellar.close" : "cellar.open");
                case CellarSpot.Hole: return IsOpen ? Loc.T("cellar.down") : "";
                case CellarSpot.LadderBottom: return Loc.T("cellar.up");
            }
            return "";
        }

        public bool CanUse(CellarSpot spot, PlayerController viewer)
        {
            if (viewer == null) return false;
            switch (spot)
            {
                case CellarSpot.Lid: return !viewer.IsGhost && (IsOpen || !SomeoneOnLid());
                case CellarSpot.Hole: return IsOpen;
                case CellarSpot.LadderBottom: return true;
            }
            return false;
        }

        /// <summary>SUNUCU (CellarInteract).</summary>
        public void UseServer(CellarSpot spot, ulong clientId)
        {
            if (!IsServer) return;
            var pc = PlayerController.Get(clientId);
            if (pc == null || !CanUse(spot, pc)) return;
            switch (spot)
            {
                case CellarSpot.Lid: SetOpenServer(!IsOpen); break;
                case CellarSpot.Hole: ClimbServer(pc, true); break;
                case CellarSpot.LadderBottom: if (!IsOpen) SetOpenServer(true); ClimbServer(pc, false); break;
            }
        }

        public void SetOpenServer(bool open)
        {
            if (!IsServer || m_Open.Value == open) return;
            m_Open.Value = open;
            UpdateLampServer();
        }

        /// <summary>SUNUCU: merdivenden in (down) / çık. Basit: ışınlanma + merdiven sesi.</summary>
        public void ClimbServer(PlayerController pc, bool down)
        {
            if (!IsServer || pc == null) return;
            if (pc.Carry != null && pc.Carry.IsCarrying) pc.Carry.ForceDropServer();
            Vector3 to = down ? BottomExit : TopExit;
            pc.TeleportServer(to, Quaternion.Euler(0f, down ? 90f : 180f, 0f));
            Sfx.PlayNet(Sfx.FootstepWood, to);
            UpdateLampServer();
        }

        bool SomeoneOnLid()
        {
            Vector2 mn = StationAnchors.CellarHatchMin, mx = StationAnchors.CellarHatchMax;
            Vector3 b = IslandAnchors.CabinBase;
            foreach (var p in PlayerController.All)
            {
                if (p == null || p.IsGhost) continue;
                Vector3 l = p.transform.position - b;
                if (l.x > mn.x - 0.25f && l.x < mx.x + 0.25f && l.z > mn.y - 0.25f && l.z < mx.y + 0.25f && Mathf.Abs(l.y - CabinSpec.FloorHeight) < 0.6f) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- kare
        void Update()
        {
            if (IsSpawned && IsServer && Time.time >= m_NextTick) { m_NextTick = Time.time + 0.5f; UpdateLampServer(); }
            float target = IsSpawned && m_Open.Value ? openAngle : 0f;
            if (!Mathf.Approximately(m_Angle, target))
            {
                m_Angle = Mathf.MoveTowards(m_Angle, target, swingSpeed * Time.deltaTime);
                ApplyHatch();
            }
            else if (m_Moving)
            {
                m_Moving = false;
                if (target == 0f) Sfx.Play("door_thump", HatchCenter, 0.8f, 0.85f);
            }
            if (lidTrigger != null && hatch != null)
                lidTrigger.SetPositionAndRotation(hatch.TransformPoint(LidTriggerLocal), hatch.rotation);
        }

        void ApplyHatch() { if (hatch != null) hatch.localRotation = Quaternion.Euler(m_Angle, 0f, 0f); }

        void ApplyTriggers() { if (holeTrigger != null) holeTrigger.enabled = m_Open.Value; }

        void ApplyLamp()
        {
            bool on = m_Lamp.Value;
            if (lampGlow != null) lampGlow.SetActive(on);
            if (lampLight != null) lampLight.enabled = on;
            ApplyTriggers();
        }

        void UpdateLampServer()
        {
            if (!IsServer) return;
            bool on = m_Open.Value;
            if (!on) foreach (var p in PlayerController.All) if (p != null && StationAnchors.InsideCellar(p.transform.position)) { on = true; break; }
            if (m_Lamp.Value != on) m_Lamp.Value = on;
        }

        // ---------------------------------------------------------------- aletler + buluntular (sunucu)
        void HandleHub()
        {
            if (!IsServer) return;
            EnsureToolsServer(true);
            var nm = NightManager.Instance;
            if (!m_SeededSeason && (nm == null || nm.NightIndex == 0)) { m_SeededSeason = true; SeedFindsServer(); }
        }

        void HandleNightStarted() { if (IsServer) EnsureToolsServer(false); }
        void HandleRunReset() { m_SeededSeason = false; }

        void HandlePlayerSpawned(PlayerController p)
        {
            if (!IsServer) return;
            var nm = NightManager.Instance;
            if (nm != null && nm.Phase == GamePhase.Hub) EnsureToolsServer(true);
        }

        static GameplayPrefabs Prefabs => SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;

        /// <summary>SUNUCU: her alet türünden oyuncu sayısı kadar olsun; returnLoose → yerdeki (tutulmayan) aletler rafa döner.</summary>
        public void EnsureToolsServer(bool returnLoose)
        {
            if (!IsServer) return;
            var gp = Prefabs;
            var nm = NightManager.Instance;
            int want = nm != null ? nm.PlayerCount : Mathf.Max(1, PlayerController.All.Count);
            var picks = new List<SwingTool>(); var axes = new List<SwingTool>();
            int pickCount = 0, axeCount = 0;
            foreach (var t in ToolItem.All)
            {
                if (t == null || !t.IsSpawned) continue;
                if (t is Pickaxe pk) { pickCount++; if (!pk.IsHeld) picks.Add(pk); }
                else if (t is Axe ax) { axeCount++; if (!ax.IsHeld) axes.Add(ax); }
            }
            if (returnLoose)
            {
                for (int i = 0; i < picks.Count; i++) PlaceOnRack(picks[i], slotPickaxe, i);
                for (int i = 0; i < axes.Count; i++) PlaceOnRack(axes[i], slotAxe, i);
            }
            if (gp == null) return;
            int pi = picks.Count, ai = axes.Count;
            for (int i = pickCount; i < want; i++) SpawnOnRack(gp.pickaxe, slotPickaxe, pi++);
            for (int i = axeCount; i < want; i++) SpawnOnRack(gp.axe, slotAxe, ai++);
        }

        void SpawnOnRack(GameObject prefab, Transform slot, int k)
        {
            if (prefab == null) return;
            RackPose(slot, k, out var pos, out var rot);
            var no = SpawnDirector.SpawnNetworkPrefab(prefab, pos, rot);
            var st = no != null ? no.GetComponent<SwingTool>() : null;
            if (st != null) st.PlaceOnRackServer(pos, rot);
        }

        void PlaceOnRack(SwingTool t, Transform slot, int k)
        {
            RackPose(slot, k, out var pos, out var rot);
            t.PlaceOnRackServer(pos, rot);
        }

        void RackPose(Transform slot, int k, out Vector3 pos, out Quaternion rot)
        {
            pos = slot != null ? slot.position : StationAnchors.CellarFloorWorld + Vector3.up * 1.2f;
            rot = slot != null ? slot.rotation : Quaternion.identity;
            // 2+ alet: rafta yan yana (±z, duvara paralel)
            int side = k % 2 == 0 ? 1 : -1;
            pos += Vector3.forward * (0.14f * ((k + 1) / 2) * side);
        }

        /// <summary>SUNUCU: parça rafına 0–2 küçük değerli eşya.</summary>
        void SeedFindsServer()
        {
            var gp = Prefabs;
            if (gp == null || partSpots == null || partSpots.Length == 0 || SpawnDirector.Instance == null || !SpawnDirector.Instance.AutoSpawnItems) return;
            var rng = new System.Random(System.Environment.TickCount);
            int n = rng.Next(0, Mathf.Min(maxFinds, partSpots.Length) + 1);
            var used = new HashSet<int>();
            for (int k = 0; k < n; k++)
            {
                int s; int guard = 0;
                do { s = rng.Next(0, partSpots.Length); } while (used.Contains(s) && guard++ < 8);
                used.Add(s);
                GameObject prefab = null;
                for (int tries = 0; tries < 8 && prefab == null; tries++)
                {
                    var p = gp.PickValuable(0, rng, false);
                    var rb = p != null ? p.GetComponent<Rigidbody>() : null;
                    if (p != null && rb != null && rb.mass <= 6f) prefab = p; // rafa sığan küçük eşya
                }
                if (prefab == null || partSpots[s] == null) continue;
                SpawnDirector.SpawnNetworkPrefab(prefab, partSpots[s].position + Vector3.up * 0.15f, Quaternion.Euler(0f, rng.Next(0, 360), 0f));
            }
            Debug.Log($"[FENER] Bodrum buluntusu: {n} eşya");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }
    }
}
