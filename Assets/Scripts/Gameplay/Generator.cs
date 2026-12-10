// [M4] JENERATÖR + LAMBA HATTI (GDD §3 v3 madde 6 "Yollar: Jeneratör + lambalar"; madde 9 "jeneratör lambaları → hortlak güvenli yollar
// → gece taşımacılığı"). "generator" Installation: Jeneratör (1 parça, 2 kişi) → 3 kol × (Kablo Makarası → Lamba Başlıkları).
// Kol A = direk 0..3 (ambar → kavşak), B = 4..8 (kuzey → fener kapısı), C = 9..12 (güney → kulübe önü); B ve C, A'nın kablosundan beslenir.
// Çalışma: yalnız GECE. Çekme ipine [E basılı tut] 0.8 sn → çalışır (şans; 3. çekişte kesin) — yakıt yoksa öksürür. Çalışırken yakıt
// yer (dolu depo ~7 dk); huniye elde bidon/varil [E basılı tut] → doldurur. Çalışırken bağlı kolun lambaları yanar: her ampul
// 9 m küre LightSource (hortlakları dondurur, patikayı aydınlatır). Şafakta/kulübede durur.
// GDD madde 7 arıza: ~3–5 dk çalışma sonra karbüratör TIKANIR → [OLAY YÖNETMENİ] KÜÇÜK talep: uyarı + 45 sn tekleme (lambalar titrer);
// bu sürede İngiliz anahtarıyla [E basılı tut] 3 sn temizlenmezse motor durur (temizle + ipi yeniden çek). SUNUCU yetkili, durum ağda.
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Generator : NetworkBehaviour, IStationControlHost
    {
        public static Generator Instance { get; private set; }
        public enum GenState : byte { Off = 0, Running = 1, Sputter = 2, Clogged = 3 }
        public const int RoleCord = 0, RoleFunnel = 1;

        [SerializeField] Installation installation;
        [SerializeField] InstallPoint genPoint;
        [Tooltip("Kol başına kablo noktası (A, B, C)")] [SerializeField] InstallPoint[] cablePoints;
        [Tooltip("Kol başına lamba noktası (A, B, C)")] [SerializeField] InstallPoint[] lampPoints;
        [Tooltip("Direk i hangi kola bağlı (0..2)")] [SerializeField] int[] lampBranch;
        [SerializeField] GameObject[] glassOn, glassOff;
        [SerializeField] LightSource[] lampLights;
        [SerializeField] Transform flywheel, pullCord, cord, fuelLevel, exhaust;
        [SerializeField] GameObject statusGlow;
        [SerializeField] Light statusLight;
        [Header("Ayar")]
        [Tooltip("Dolu depo kaç sn çalıştırır")] [SerializeField] float burnSeconds = 420f;
        [Tooltip("Boş depoyu doldurmak için yakıt birimi (bidon 12)")] [SerializeField] float fuelForFull = 10f;
        [Tooltip("İlk çekişte çalışma şansı")] [SerializeField] float startChance = 0.4f;
        [Tooltip("Tıkanmadan önce çalışma süresi aralığı (sn, gece)")] [SerializeField] Vector2 clogAfter = new Vector2(180f, 320f);
        [Tooltip("Uyarıdan sonra tekleme süresi (sn) — temizlenmezse durur")] [SerializeField] float sputterSeconds = 45f;
        [Tooltip("İngiliz anahtarıyla temizleme (sn)")] [SerializeField] float repairSeconds = 3f;

        readonly NetworkVariable<float> m_Fuel = new NetworkVariable<float>(0.6f);
        readonly NetworkVariable<byte> m_State = new NetworkVariable<byte>(0);
        float m_ServerFuel = 0.6f, m_RunT, m_ClogAt = 240f, m_SputterT, m_LastStopT = -99f, m_SyncT, m_Spin, m_CordAnim, m_ShownFuel = -1f;
        int m_Pulls;
        bool m_LowWarned;
        EventTicket m_ClogTicket;
        SoundHandle m_Loop;
        ParticleSystem m_Smoke;
        readonly bool[] m_BranchLit = new bool[3];
        bool m_WasRunning, m_SoundInit;
        float m_SputSfxT = 0.6f;

        public bool GenInstalled => genPoint != null && genPoint.IsInstalled;
        public GenState State => (GenState)(IsSpawned ? m_State.Value : 0);
        public bool IsRunning => State == GenState.Running || State == GenState.Sputter;
        public float Fuel01 => IsSpawned ? m_Fuel.Value : 0f;
        public Vector3 BodyPos => fuelLevel != null ? fuelLevel.position : transform.position + Vector3.up;
        /// <summary>Kol b'nin lambaları bağlı mı (kablo + başlık takılı)?</summary>
        public bool BranchReady(int b) => cablePoints != null && lampPoints != null && b < cablePoints.Length && b < lampPoints.Length
                                          && cablePoints[b] != null && cablePoints[b].IsInstalled && lampPoints[b] != null && lampPoints[b].IsInstalled;
        /// <summary>Şu an yanan lamba kolu var mı (HUD/test).</summary>
        public bool LampsLit { get { if (!IsRunning) return false; for (int b = 0; b < 3; b++) if (BranchReady(b)) return true; return false; } }

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; StopLoop(); base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_ShownFuel = -1f;
            if (IsServer)
            {
                m_ServerFuel = m_Fuel.Value;
                m_ClogAt = Random.Range(clogAfter.x, clogAfter.y);
                NightManager.OnNightStartedServer += HandleNightStart;
                NightManager.OnHubStartedServer += HandleHub;
                NightManager.OnRunResetServer += HandleReset;
                StationManager.OnPointInstalled += HandlePoint;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStart;
            NightManager.OnHubStartedServer -= HandleHub;
            NightManager.OnRunResetServer -= HandleReset;
            StationManager.OnPointInstalled -= HandlePoint;
            StopLoop();
        }

        void HandlePoint(Installation inst, int idx)
        {
            if (!IsServer || inst != installation || genPoint == null || inst.IndexOf(genPoint) != idx) return;
            SetFuelServer(0.6f); // yeni jeneratör yarı dolu gelir
        }
        void HandleNightStart() { SetStateServer(GenState.Off); m_Pulls = 0; }
        void HandleHub() { SetStateServer(GenState.Off); }
        void HandleReset() { SetStateServer(GenState.Off); SetFuelServer(0.6f); m_RunT = 0f; m_ClogAt = Random.Range(clogAfter.x, clogAfter.y); }

        void SetStateServer(GenState s) { if (IsServer && m_State.Value != (byte)s) m_State.Value = (byte)s; }
        void SetFuelServer(float v)
        {
            if (!IsServer) return;
            m_ServerFuel = Mathf.Clamp01(v); m_Fuel.Value = m_ServerFuel;
            if (m_ServerFuel > 0.25f) m_LowWarned = false;
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: ipi çek. Çalıştı mı?</summary>
        public bool PullServer(ulong by)
        {
            var nm = NightManager.Instance;
            if (!IsServer || !GenInstalled || State != GenState.Off || nm == null || !nm.IsNight) return false;
            m_Pulls++;
            bool ok = m_ServerFuel > 0.005f && (Random.value < startChance || m_Pulls >= 3 || Time.time - m_LastStopT < 20f);
            PullRpc(ok);
            if (ok)
            {
                m_Pulls = 0;
                SetStateServer(GenState.Running);
                var p = PlayerController.Get(by);
                if (BranchCount() > 0) nm.BroadcastToast(Loc.Pack("gen.started", p != null ? p.Nickname : Loc.K("toast.someone")), ToastKind.Good);
                Debug.Log("[FENER] Jeneratör çalıştı");
            }
            else if (m_ServerFuel <= 0.005f) nm.BroadcastToast(Loc.Pack("gen.noFuel"), ToastKind.Info);
            return ok;
        }

        int BranchCount() { int n = 0; for (int b = 0; b < 3; b++) if (BranchReady(b)) n++; return n; }

        [Rpc(SendTo.ClientsAndHost)]
        void PullRpc(bool ok)
        {
            m_CordAnim = 1f;
            Sfx.Play(ok ? "gen_start" : "gen_pull", BodyPos); // [Ses M4–M6] ip + öksürük / tutma
        }

        /// <summary>SUNUCU: elindeki kaptan doldur.</summary>
        public bool RefillServer(FuelContainer fc, ulong by)
        {
            if (!IsServer || fc == null || !GenInstalled || fc.IsEmpty) return false;
            float want = (1f - m_ServerFuel) * fuelForFull;
            if (want < 0.05f) return false;
            float got = fc.TakeFuelServer(want);
            if (got <= 0f) return false;
            SetFuelServer(m_ServerFuel + got / fuelForFull);
            Sfx.PlayNet("fuel_pour", BodyPos);
            var nm = NightManager.Instance;
            if (nm != null) nm.RecordRepairServer(by);
            Debug.Log($"[FENER] Jeneratör dolduruldu: %{Mathf.RoundToInt(m_ServerFuel * 100f)}");
            return true;
        }

        /// <summary>SUNUCU: karbüratörü temizle (tekleme → çalışır; tıkalı → durur, ip yeniden çekilir).</summary>
        public void RepairServer(ulong by)
        {
            if (!IsServer || (State != GenState.Sputter && State != GenState.Clogged)) return;
            SetStateServer(State == GenState.Sputter ? GenState.Running : GenState.Off);
            m_RunT = 0f; m_ClogAt = Random.Range(clogAfter.x, clogAfter.y);
            m_LastStopT = Time.time; // temizlenmiş motor ilk çekişte çalışır
            Sfx.PlayNet("wrench_tighten", BodyPos);
            var nm = NightManager.Instance;
            if (nm != null) { nm.BroadcastToast(Loc.Pack("gen.cleaned"), ToastKind.Good); nm.RecordRepairServer(by); }
            Debug.Log("[FENER] Jeneratör: karbüratör temizlendi");
        }

        /// <summary>SUNUCU (test): durumu/yakıtı zorla (yönetmeni atlar).</summary>
        public void DebugSetServer(GenState s, float fuel) { if (!IsServer) return; SetFuelServer(fuel); SetStateServer(s); if (s == GenState.Sputter) m_SputterT = sputterSeconds; }

        bool ClogStartServer()
        {
            if (State != GenState.Running) return false;
            SetStateServer(GenState.Sputter);
            m_SputterT = sputterSeconds;
            var nm = NightManager.Instance;
            if (nm != null) nm.BroadcastToast(Loc.Pack("gen.clogWarn"), ToastKind.Warning);
            Sfx.PlayNet("gen_sputter", BodyPos);
            Debug.Log("[FENER] Jeneratör: TIKANIYOR (uyarı)");
            return true;
        }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            Visuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            if (!GenInstalled || nm == null || !nm.IsNight) { if (State != GenState.Off && State != GenState.Clogged) SetStateServer(GenState.Off); return; }
            var st = State;
            if (st != GenState.Running && st != GenState.Sputter) return;
            m_ServerFuel = Mathf.Max(0f, m_ServerFuel - dt / Mathf.Max(30f, burnSeconds));
            m_SyncT -= dt;
            if (m_SyncT <= 0f || m_ServerFuel <= 0f) { m_SyncT = 1f; m_Fuel.Value = m_ServerFuel; }
            if (!m_LowWarned && m_ServerFuel < 0.15f) { m_LowWarned = true; nm.BroadcastToast(Loc.Pack("gen.lowFuel"), ToastKind.Info); }
            if (m_ServerFuel <= 0f)
            {
                SetStateServer(GenState.Off); m_LastStopT = -99f;
                nm.BroadcastToast(Loc.Pack("gen.outOfFuel"), ToastKind.Warning);
                Debug.Log("[FENER] Jeneratör: yakıt bitti, durdu"); // durma sesi (gen_stop) Visuals'ta, durum geçişinde herkeste
                return;
            }
            if (st == GenState.Running)
            {
                m_RunT += dt * FinaleDirector.FaultRate; // [M6] Büyük Final: daha sık tıkanır
                // [OLAY YÖNETMENİ] tıkanma = KÜÇÜK talep (kurulum uyarısı); izin gelene dek motor sağlam çalışır
                if (m_RunT >= m_ClogAt && (m_ClogTicket == null || m_ClogTicket.IsFinished))
                    m_ClogTicket = EventDirector.Request(EventKind.InstallWarning, EventSize.Small, ClogStartServer,
                        () => State == GenState.Sputter || State == GenState.Clogged, 300f, 0, null, false, 180f);
            }
            else
            {
                m_SputterT -= dt;
                if (m_SputterT <= 0f)
                {
                    SetStateServer(GenState.Clogged);
                    nm.BroadcastToast(Loc.Pack("gen.clogged"), ToastKind.Danger);
                    Sfx.PlayNet("gen_sputter", BodyPos);
                    Debug.Log("[FENER] Jeneratör: TIKANDI, durdu");
                }
            }
        }

        // ---------------------------------------------------------------- görsel (herkeste)
        void Visuals(float dt)
        {
            var nm = NightManager.Instance;
            bool inst = GenInstalled;
            var st = State;
            bool running = inst && (st == GenState.Running || st == GenState.Sputter);
            bool sputter = st == GenState.Sputter;
            float flick = sputter ? (Mathf.PerlinNoise(Time.time * 7f, 0.3f) > 0.42f ? 1f : 0.15f) : 1f;
            bool night = nm != null && nm.IsNight;
            // [Ses M4–M6] kol yanınca "tık-vızz" (kolun ilk lambasında); ilk karede yalnız durum alınır (geç katılan ses duymaz)
            for (int b = 0; b < 3; b++)
            {
                bool litB = inst && running && night && BranchReady(b);
                if (litB && !m_BranchLit[b] && m_SoundInit)
                {
                    Transform at = null;
                    if (lampLights != null)
                        for (int i = 0; i < lampLights.Length && at == null; i++)
                            if (lampLights[i] != null && (lampBranch != null && i < lampBranch.Length ? lampBranch[i] : 0) == b) at = lampLights[i].transform;
                    Sfx.Play("lamp_line_on", at != null ? at.position : BodyPos, 0.9f, 1f + 0.04f * b);
                }
                m_BranchLit[b] = litB;
            }
            // lambalar
            if (lampLights != null)
                for (int i = 0; i < lampLights.Length; i++)
                {
                    int b = lampBranch != null && i < lampBranch.Length ? lampBranch[i] : 0;
                    bool lit = running && night && BranchReady(b);
                    var ls = lampLights[i];
                    if (ls != null) { if (ls.IsOn != lit) ls.IsOn = lit; if (lit) ls.SetVisualFlicker(flick); }
                    bool glow = lit && flick > 0.5f;
                    if (glassOn != null && i < glassOn.Length && glassOn[i] != null && glassOn[i].activeSelf != glow) glassOn[i].SetActive(glow);
                    if (glassOff != null && i < glassOff.Length && glassOff[i] != null && glassOff[i].activeSelf == glow) glassOff[i].SetActive(!glow);
                }
            // gövde
            if (m_SoundInit && m_WasRunning && !running) Sfx.Play("gen_stop", BodyPos); // [Ses M4–M6] motor durdu (yakıt/tıkanma/şafak)
            m_WasRunning = running; m_SoundInit = true;
            if (!inst) { StopLoop(); return; }
            m_Spin = Mathf.MoveTowards(m_Spin, running ? (sputter ? 900f * flick : 1100f) : 0f, dt * 700f);
            if (flywheel != null) flywheel.localRotation *= Quaternion.AngleAxis(m_Spin * dt, Vector3.right);
            m_CordAnim = Mathf.MoveTowards(m_CordAnim, 0f, dt * 2.2f);
            float pull = Mathf.Sin(m_CordAnim * Mathf.PI) * 0.55f;
            if (pullCord != null) pullCord.localPosition = m_CordBase + Vector3.forward * pull;
            if (cord != null) { var s = cord.localScale; s.z = Mathf.Max(0.02f, pull); cord.localScale = s; }
            float f = Fuel01;
            m_ShownFuel = m_ShownFuel < 0f ? f : Mathf.MoveTowards(m_ShownFuel, f, dt * 0.4f);
            if (fuelLevel != null) { var s = fuelLevel.localScale; s.y = Mathf.Max(0.001f, m_ShownFuel); fuelLevel.localScale = s; }
            if (statusGlow != null && statusGlow.activeSelf != running) statusGlow.SetActive(running);
            if (statusLight != null)
            {
                statusLight.enabled = running || st == GenState.Clogged;
                statusLight.color = sputter || st == GenState.Clogged ? new Color(1f, 0.45f, 0.2f) : new Color(0.55f, 1f, 0.45f);
            }
            if (exhaust != null)
            {
                if (m_Smoke == null && running) { try { m_Smoke = Fener.Visual.ParticlePresets.CreateChimneySmoke(exhaust); } catch { } }
                if (m_Smoke != null) { if (running && !m_Smoke.isPlaying) m_Smoke.Play(); else if (!running && m_Smoke.isPlaying) m_Smoke.Stop(); }
            }
            // [Ses M4–M6] motor döngüsü (3D, mesafeyle söner); teklemede perde/ses titrer + ara sıra geri tepme
            if (running)
            {
                if (!m_Loop.IsValid || !m_Loop.IsPlaying) m_Loop = AudioManager.PlayAttached("gen_engine", flywheel != null ? flywheel : transform, true, 1f, 1f);
                if (m_Loop.IsValid)
                {
                    AudioManager.SetHandlePitch(m_Loop, sputter ? 0.78f + 0.22f * flick : 1f);
                    AudioManager.SetHandleVolume(m_Loop, sputter ? 0.55f + 0.45f * flick : 1f);
                }
                if (sputter)
                {
                    m_SputSfxT -= dt;
                    if (m_SputSfxT <= 0f) { m_SputSfxT = Random.Range(0.9f, 2.2f); Sfx.Play("gen_sputter", BodyPos, 0.7f); }
                }
                else m_SputSfxT = 0.6f;
            }
            else StopLoop();
        }

        Vector3 m_CordBase; bool m_CordInit;
        void Start() { if (pullCord != null && !m_CordInit) { m_CordBase = pullCord.localPosition; m_CordInit = true; } }

        void StopLoop() { if (m_Loop.IsValid) { m_Loop.Stop(0.3f); m_Loop = SoundHandle.None; } }

        // ---------------------------------------------------------------- kontrol (StationControl)
        static FuelContainer HeldFuel(PlayerController p) { var g = p != null && p.Carry != null ? p.Carry.HeldItem : null; return g != null ? g.GetComponent<FuelContainer>() : null; }
        static bool HasWrench(PlayerController p) => p != null && p.Inventory != null && p.Inventory.HasEquipped<Wrench>();
        bool NeedsRepair => State == GenState.Sputter || State == GenState.Clogged;
        static string Pct(float v) { int n = Mathf.RoundToInt(v * 100f); return Loc.IsTurkish ? "%" + n : n + "%"; }

        public bool ControlEnabled(int role) => GenInstalled;

        public string ControlPrompt(int role, PlayerController v)
        {
            var nm = NightManager.Instance;
            if (NeedsRepair) return HasWrench(v) ? Loc.T("p.holdE") + " " + Loc.T("gen.repair") : Loc.T("gen.needWrench");
            if (role == RoleFunnel)
            {
                var h = HeldFuel(v);
                if (Fuel01 >= 0.97f) return Loc.F("gen.info", Pct(Fuel01));
                if (h == null) return Loc.F("gen.info", Pct(Fuel01));
                if (h.IsEmpty) return Loc.T("intake.empty");
                return Loc.T("p.holdE") + " " + Loc.F("gen.refill", Pct(Fuel01));
            }
            if (IsRunning) return Loc.F("gen.running", Pct(Fuel01));
            if (nm == null || !nm.IsNight) return Loc.T("gen.dayOff");
            if (Fuel01 <= 0.005f) return Loc.T("gen.noFuel");
            return Loc.T("p.holdE") + " " + Loc.T("gen.pull");
        }

        public bool ControlCan(int role, PlayerController v)
        {
            if (NeedsRepair) return HasWrench(v);
            if (role == RoleFunnel) { var h = HeldFuel(v); return h != null && !h.IsEmpty && Fuel01 < 0.97f; }
            var nm = NightManager.Instance;
            return State == GenState.Off && nm != null && nm.IsNight && Fuel01 > 0.005f;
        }

        public float ControlHold(int role, PlayerController v) => NeedsRepair ? repairSeconds : (role == RoleFunnel ? 2.2f : 0.8f);

        public void ControlInteractServer(int role, ulong id)
        {
            var p = PlayerController.Get(id);
            if (p == null || !ControlCan(role, p)) return;
            if (NeedsRepair) { RepairServer(id); return; }
            if (role == RoleFunnel) RefillServer(HeldFuel(p), id);
            else PullServer(id);
        }

        public void ControlHoldServer(int role, ulong id, bool on) { }
    }
}
