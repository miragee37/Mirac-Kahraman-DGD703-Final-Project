// [M4] KURULUM ARIZASI: BORU HATTI EKLEMİ KOPAR (GDD §3 v3 madde 7: "fırtına boru eklemini koparır → yakıt fışkırır, kaygan").
// Boru hattı tamamken gece ~4–7 dk'da bir (fırtınada 2 kat sık) [OLAY YÖNETMENİ] KÜÇÜK talep: bir eklem GEVŞER (uyarı + gıcırtı, 40 sn)
// → sıkılmazsa KOPAR: fenere akış durur, eklemden yakıt fışkırır (depo yavaşça boşalır), çevresi kaygan. Onarım: eklemde
// [E basılı tut] — İngiliz anahtarıyla 3 sn, çıplak elle 8 sn. SUNUCU yetkili; eklem + evre ağda (geç katılan fışkırmayı görür).
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class PipelineBreak : NetworkBehaviour, IStationControlHost
    {
        public static PipelineBreak Instance { get; private set; }
        public enum Phase : byte { None = 0, Loose = 1, Burst = 2 }

        [SerializeField] Installation installation;
        [Tooltip("Onarım tetiği (eklemin yerine taşınır)")] [SerializeField] Transform repairTrigger;
        [SerializeField] Vector2 interval = new Vector2(240f, 420f);
        [SerializeField] float looseSeconds = 40f;
        [SerializeField] float leakPerSecond = 0.35f;

        readonly NetworkVariable<sbyte> m_Joint = new NetworkVariable<sbyte>(-1);
        readonly NetworkVariable<byte> m_Phase = new NetworkVariable<byte>(0);
        float m_NextT = 300f, m_LooseT, m_LeakT, m_CreakT;
        EventTicket m_Ticket;
        ParticleSystem m_Spray;
        SlipperyZone m_Puddle;
        int m_ShownJoint = -2;

        public static bool IsBurst => Instance != null && Instance.IsSpawned && Instance.m_Phase.Value == (byte)Phase.Burst;
        public Phase State => (Phase)(IsSpawned ? m_Phase.Value : 0);
        public static int JointCount => StationAnchors.PipeSegments - 1;
        public static Vector3 JointPos(int j)
        {
            var s = StationAnchors.PipeGroundSamples; int per = StationAnchors.PipeSamplesPerSegment;
            int i = Mathf.Clamp((j + 1) * per, 0, s.Length - 1);
            return s[i] + Vector3.up * 0.25f;
        }

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                m_NextT = Random.Range(interval.x, interval.y);
                NightManager.OnHubStartedServer += Clear;
                NightManager.OnRunResetServer += Clear;
            }
        }
        public override void OnNetworkDespawn() { NightManager.OnHubStartedServer -= Clear; NightManager.OnRunResetServer -= Clear; }

        void Clear() { m_Phase.Value = 0; m_Joint.Value = -1; m_NextT = Random.Range(interval.x, interval.y); }

        bool StartLooseServer()
        {
            if (State != Phase.None || installation == null || !installation.IsComplete) return false;
            int j = Random.Range(0, JointCount);
            m_Joint.Value = (sbyte)j; m_Phase.Value = (byte)Phase.Loose; m_LooseT = looseSeconds;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("pipe.loose"), ToastKind.Warning);
            Sfx.PlayNet("pipe_creak", JointPos(j));
            Debug.Log($"[FENER] Boru hattı: eklem {j} gevşedi (uyarı)");
            return true;
        }

        /// <summary>SUNUCU (test): eklemi zorla gevşet/kopar (yönetmeni atlar).</summary>
        public void DebugSetServer(Phase p, int joint = 0)
        {
            if (!IsServer) return;
            m_Joint.Value = (sbyte)(p == Phase.None ? -1 : Mathf.Clamp(joint, 0, JointCount - 1));
            m_Phase.Value = (byte)p; m_LooseT = looseSeconds;
        }

        public void RepairServer(ulong by)
        {
            if (!IsServer || State == Phase.None) return;
            Vector3 pos = JointPos(Mathf.Max(0, m_Joint.Value));
            Clear();
            Sfx.PlayNet("leak_fixed", pos);
            var nm = NightManager.Instance;
            if (nm != null) { nm.BroadcastToast(Loc.Pack("pipe.fixed"), ToastKind.Good); nm.RecordRepairServer(by); }
            Debug.Log("[FENER] Boru hattı: eklem onarıldı");
        }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            Visuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            bool complete = installation != null && installation.IsComplete;
            if (!complete) { if (State != Phase.None) Clear(); return; }
            if (nm == null || !nm.IsNight) return;
            var st = State;
            if (st == Phase.None)
            {
                m_NextT -= dt * (StormManager.IsStormy ? 2f : 1f) * FinaleDirector.FaultRate; // [M6] Büyük Final: daha sık
                if (m_NextT <= 0f && (m_Ticket == null || m_Ticket.IsFinished))
                {
                    m_NextT = Random.Range(interval.x, interval.y);
                    m_Ticket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small, StartLooseServer,
                        () => State != Phase.None, 240f, 0, null, false, 240f);
                }
            }
            else if (st == Phase.Loose)
            {
                m_LooseT -= dt;
                if (m_LooseT <= 0f)
                {
                    m_Phase.Value = (byte)Phase.Burst;
                    Vector3 p = JointPos(Mathf.Max(0, m_Joint.Value));
                    Sfx.PlayNet("pipe_burst", p);
                    nm.BroadcastToast(Loc.Pack("pipe.burst"), ToastKind.Danger);
                    Debug.Log("[FENER] Boru hattı: eklem KOPTU, akış durdu");
                }
            }
            else
            {
                m_LeakT -= dt;
                var d = FuelDepot.Instance;
                if (m_LeakT <= 0f && d != null && d.Level > 0.01f) { m_LeakT = 1f; d.DebugSetLevelServer(d.Level - leakPerSecond); }
            }
        }

        Fener.Audio.SoundHandle m_SpraySnd;
        void Visuals(float dt)
        {
            var st = State;
            int j = st == Phase.None ? -1 : (IsSpawned ? m_Joint.Value : -1);
            if (j != m_ShownJoint && j >= 0)
            {
                Vector3 p = JointPos(j);
                if (repairTrigger != null) repairTrigger.position = p;
                if (m_Spray == null) { var go = new GameObject("PipeBurstSpray"); go.transform.SetParent(transform, false); try { m_Spray = ParticlePresets.CreatePipeLeak(go.transform); } catch { } }
                if (m_Spray != null) m_Spray.transform.parent.position = p;
                if (m_Puddle == null) { var go = new GameObject("PipeBurstPuddle"); go.transform.SetParent(transform, false); m_Puddle = go.AddComponent<SlipperyZone>(); m_Puddle.Radius = 2.4f; }
                m_Puddle.transform.position = p + Vector3.down * 0.25f;
            }
            m_ShownJoint = j;
            bool burst = st == Phase.Burst;
            if (m_Spray != null) { if (burst && !m_Spray.isPlaying) m_Spray.Play(); else if (!burst && m_Spray.isPlaying) m_Spray.Stop(); }
            // [Ses M4–M6] kopuk eklemde fışkırma döngüsü (3D, eklemde)
            if (burst && m_Spray != null)
            {
                if (!m_SpraySnd.IsValid || !m_SpraySnd.IsPlaying) m_SpraySnd = Fener.Audio.AudioManager.PlayAttached("pipe_spray", m_Spray.transform, true, 1f, 1f);
            }
            else if (m_SpraySnd.IsValid) { m_SpraySnd.Stop(0.4f); m_SpraySnd = Fener.Audio.SoundHandle.None; }
            if (m_Puddle != null && m_Puddle.gameObject.activeSelf != burst) m_Puddle.gameObject.SetActive(burst);
            if (st == Phase.Loose && j >= 0)
            {
                m_CreakT -= dt;
                if (m_CreakT <= 0f) { m_CreakT = Random.Range(3f, 5f); var me = PlayerController.Local; if (me != null && Vector3.Distance(me.transform.position, JointPos(j)) < 22f) Sfx.Play("pipe_creak", JointPos(j), 0.75f); }
            }
        }

        // ---------------------------------------------------------------- kontrol (eklem tetiği)
        static bool HasWrench(PlayerController p) => p != null && p.Inventory != null && p.Inventory.HasEquipped<Wrench>();
        public bool ControlEnabled(int role) => State != Phase.None;
        public string ControlPrompt(int role, PlayerController v)
            => Loc.T("p.holdE") + " " + Loc.T(State == Phase.Burst ? "pipe.repairBurst" : "pipe.repairLoose") + (HasWrench(v) ? "" : " " + Loc.T("pipe.noWrench"));
        public bool ControlCan(int role, PlayerController v) => State != Phase.None;
        public float ControlHold(int role, PlayerController v) => HasWrench(v) ? 3f : 8f;
        public void ControlInteractServer(int role, ulong id) { RepairServer(id); }
        public void ControlHoldServer(int role, ulong id, bool on) { }
    }
}
