// [M2] VARİL MANCINIĞI (GDD ÇEKİRDEK DÖNGÜ v3 madde 6, absürt yakıt seçeneği; ilke B "klip anı").
// Kurulum: "catapult" Installation (çerçeve + kol + yakalama ağı). Tamamlanınca:
//   * Sepet (BarrelSeat): elde yakıt varili/bidonu ile [E] → sepete koyar; ya da kap sepete sürüklenip bırakılınca kendiliğinden oturur.
//     Doluyken eli boş [E] → kabı geri alır.
//   * Nişan çarkı (AimWheel): ön yarısı [E basılı tut] → sağa, arka yarısı → sola (±25°, 10°/sn). Bırakınca 0°'a ±1.2° içindeyse
//     "tık" diye merkeze oturur. İki kişi zıt yönde tutarsa birbirini götürür (halat çekme).
//   * Gerginlik mandalı (sol ön): [E] → 1..5 (varsayılan 3 = ağa tam atış; her kademe menzili %10 değiştirir).
//   * Atış ipi (sol arka): [E] → kol 0→140° savrulur, 115°'de kap gerçek fizik mermisi olarak bırakılır.
//     Hız balistik çözülür: varsayılan nişan + gerginlik 3 → ağın LandingPoint'ine. Rüzgâr: her atışta küçük sapma, %15 "sert esinti".
// Sonuç: ağda yakalanırsa (NetBed hacmi) ağ hızı emer, 0.9 sn sonra yakıt kendiliğinden fenere (gece; fener doluysa/gündüz büyük depoya)
// dökülür → "İSABET". Oyuncuya çarparsa BONK (devrilme + yıldızlar + "oof"). Yere sert düşerse %50 patlar (yakıt gider, 25 sn kaygan
// birikinti), yoksa yarısını kaybedip yuvarlanır. Denize düşen kayıp. Hepsi "ıska".
// SUNUCU yetkili; durum NetworkVariable (geç katılan nişan/gerginlik/sepet doğru görür; kol dinlenmede).
// UI / rapor API: Instance, NightHits / NightMisses / NightBonks (gece başında sıfırlanır), TotalHits / TotalMisses (sezon),
//   Aim, Power, IsLoaded, IsReady, static OnShotResolved(bool hit) (herkeste). ResultData.catapultHits/Misses vardiya raporunda.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public partial class BarrelCatapult : NetworkBehaviour
    {
        public static BarrelCatapult Instance { get; private set; }
        /// <summary>Herkeste: bir atış sonuçlandı (true = ağa düştü).</summary>
        public static event Action<bool> OnShotResolved;
        /// <summary>Test: rüzgâr sapmasını kapat (belirlenimci otomatik test).</summary>
        public static bool DebugNoWind;

        [Header("Bağlantılar (PrefabFactory doldurur)")]
        [SerializeField] Installation installation;
        [Tooltip("Nişanla Y'de dönen kök (CatapultInstall/Installed)")]
        [SerializeField] Transform aimPivot;
        [SerializeField] Transform arm;
        [SerializeField] Transform seat;
        [SerializeField] Transform wheel;
        [Tooltip("Ağın kökü (CatchNetInstall/Installed): yakalama hacmi bunun yerelinde")]
        [SerializeField] Transform netFrame;
        [SerializeField] Transform landingPoint;
        [Tooltip("Kurulum bitince açılan kontrol tetikleri")]
        [SerializeField] Collider[] controlColliders;

        [Header("Nişan / gerginlik")]
        [SerializeField] float aimLimit = 25f;
        [SerializeField] float aimRate = 10f;
        [SerializeField] float aimDetent = 1.2f;
        [SerializeField] float powerStep = 0.10f;

        [Header("Atış")]
        [SerializeField] float launchAngle = 45f;
        [SerializeField] float armMax = 140f;
        [SerializeField] float releaseAngle = 115f;
        [SerializeField] float swingTime = 0.3f;
        [SerializeField] float holdTop = 0.9f;
        [SerializeField] float returnTime = 2.2f;

        [Header("Rüzgâr (m, iniş noktasında)")]
        [SerializeField] float windLateral = 0.7f;
        [SerializeField] float windRange = 0.6f;
        [SerializeField] float gustChance = 0.15f;
        [SerializeField] Vector2 gustLateral = new Vector2(2.2f, 3.4f);

        [Header("Sonuç")]
        [SerializeField] float burstSpeed = 13f;
        [SerializeField] float burstChance = 0.5f;
        [SerializeField] float pourDelay = 0.9f;
        [SerializeField] float shotTimeout = 9f;

        readonly NetworkVariable<float> m_Aim = new NetworkVariable<float>(0f);
        readonly NetworkVariable<byte> m_Power = new NetworkVariable<byte>(3);
        readonly NetworkVariable<ulong> m_Loaded = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<int> m_ShotSeq = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_NightHits = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_NightMisses = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_NightBonks = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_TotalHits = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_TotalMisses = new NetworkVariable<int>(0);
        // [M2] oyuncu fırlatma: sepetteki oyuncu (clientId + 1; 0 = yok), bu geceki oyuncu fırlatma sayısı
        readonly NetworkVariable<ulong> m_Rider = new NetworkVariable<ulong>(0);
        readonly NetworkVariable<int> m_NightLaunches = new NetworkVariable<int>(0);
        float m_RiderFar, m_RiderScan;

        // yerel görsel
        Quaternion m_ArmRest = Quaternion.identity, m_WheelRest = Quaternion.identity, m_PivotRest = Quaternion.identity;
        float m_AnimT = -1f, m_ShownAim;
        bool m_ThunkDone, m_ControlsOn = true;

        // sunucu
        readonly Dictionary<ulong, int> m_AimHolders = new Dictionary<ulong, int>();
        ulong m_Shooter = ulong.MaxValue;
        bool m_Released;
        float m_CreakTimer, m_LoadScan;
        Collider[] m_OwnColliders;
        readonly List<Shot> m_Shots = new List<Shot>();

        class Shot
        {
            public Grabbable g; public FuelContainer fuel; public ulong shooter;
            public float t0, damping, caughtAt = -1f, touchAt = -1f; public bool resolved;
            public Action<float, Collision> handler;
            public float bonkCd;
        }

        // ---------------------------------------------------------------- genel API
        public bool IsComplete => installation != null && installation.IsComplete;
        public float Aim => m_Aim.Value;
        public int Power => m_Power.Value;
        public const int PowerMax = 5, PowerDefault = 3;
        /// <summary>[M2 UI] Nişan sınırı (±derece) — HUD nişan göstergesi.</summary>
        public float AimLimit => aimLimit;
        public bool IsLoaded => m_Loaded.Value != 0;
        public bool IsFiring => m_AnimT >= 0f && m_AnimT < swingTime + holdTop + returnTime;
        /// <summary>Atışa hazır: kurulu, dolu, kol dinlenmede.</summary>
        public bool IsReady => IsComplete && (IsLoaded || HasRider) && !IsFiring;
        // [M2] oyuncu fırlatma
        /// <summary>Sepette oyuncu var mı (herkeste).</summary>
        public bool HasRider => m_Rider.Value != 0;
        public ulong RiderClientId => m_Rider.Value != 0 ? m_Rider.Value - 1 : ulong.MaxValue;
        public PlayerController Rider => HasRider ? PlayerController.Get(RiderClientId) : null;
        /// <summary>Bu gece mancınıkla fırlatılan oyuncu sayısı (takım; gece başında sıfır).</summary>
        public int NightPlayerLaunches => m_NightLaunches.Value;
        /// <summary>Oyuncunun sepetteki ayak noktası (kolu izler).</summary>
        public Vector3 RiderFeetPosition => seat != null ? seat.position + seat.up * 0.05f : transform.position;
        /// <summary>Sepetten inince durulan yer (sepetin yanı).</summary>
        public Vector3 UnboardPosition
        {
            get
            {
                Vector3 side = aimPivot != null ? aimPivot.right : Vector3.right;
                Vector3 p = SeatPosition + side * 1.4f;
                return IslandAnchors.Ground(p.x, p.z) + Vector3.up * 0.1f;
            }
        }
        /// <summary>Ağa bakan yön (sepete binen oyuncu bu yöne döner).</summary>
        public float LaunchYaw
        {
            get
            {
                Vector3 d = (landingPoint != null ? landingPoint.position : transform.position + transform.forward) - transform.position; d.y = 0f;
                return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d).eulerAngles.y : transform.eulerAngles.y;
            }
        }
        public Collider[] OwnColliders => m_OwnColliders;
        /// <summary>Oyuncu kütle merkezinin ayaktan yüksekliği (balistik çözüm bunu hedefler).</summary>
        public const float RiderComHeight = 0.9f;
        public int NightHits => m_NightHits.Value;
        public int NightMisses => m_NightMisses.Value;
        public int NightBonks => m_NightBonks.Value;
        public int TotalHits => m_TotalHits.Value;
        public int TotalMisses => m_TotalMisses.Value;
        public Vector3 SeatPosition => seat != null ? seat.position : transform.position;
        public Transform LandingPoint => landingPoint;
        public Transform NetFrame => netFrame;
        public FuelContainer LoadedContainer
        {
            get
            {
                if (!IsLoaded || NetworkManager == null || NetworkManager.SpawnManager == null) return null;
                return NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(m_Loaded.Value, out var no) && no != null ? no.GetComponent<FuelContainer>() : null;
            }
        }

        void Awake()
        {
            Instance = this;
            if (arm != null) m_ArmRest = arm.localRotation;
            if (wheel != null) m_WheelRest = wheel.localRotation;
            if (aimPivot != null) m_PivotRest = aimPivot.localRotation;
            var l = new List<Collider>();
            if (aimPivot != null) foreach (var c in aimPivot.GetComponentsInChildren<Collider>(true)) if (c != null && !c.isTrigger) l.Add(c);
            m_OwnColliders = l.ToArray();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_ShotSeq.OnValueChanged += HandleShot;
            m_ShownAim = m_Aim.Value;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnRunResetServer += HandleRunReset;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_ShotSeq.OnValueChanged -= HandleShot;
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnRunResetServer -= HandleRunReset;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        void HandleNightStarted() { m_NightHits.Value = 0; m_NightMisses.Value = 0; m_NightBonks.Value = 0; m_NightLaunches.Value = 0; }
        /// <summary>[v0.15.1 SEZON KAYDI] SUNUCU: sezon toplam isabet/ıska.</summary>
        public void RestoreTotalsServer(int hits, int misses) { if (!IsServer) return; m_TotalHits.Value = Mathf.Max(0, hits); m_TotalMisses.Value = Mathf.Max(0, misses); }
        void HandleRunReset() { m_TotalHits.Value = 0; m_TotalMisses.Value = 0; m_Aim.Value = 0f; m_Power.Value = PowerDefault; UnloadServer(); m_Rider.Value = 0; BetCancelServer(); }

        // ---------------------------------------------------------------- kol animasyonu (herkeste)
        void HandleShot(int a, int b) { if (b > a) { m_AnimT = 0f; m_ThunkDone = false; } }

        float ArmAngle(float t)
        {
            if (t < 0f) return 0f;
            if (t < swingTime) { float u = t / swingTime; return armMax * u * u; }
            t -= swingTime;
            if (t < holdTop) return armMax;
            t -= holdTop;
            if (t < returnTime) return Mathf.Lerp(armMax, 0f, Mathf.SmoothStep(0f, 1f, t / returnTime));
            return 0f;
        }

        float m_SettleT = -1f;

        /// <summary>[v0.15.2 JUICE] Kol esnemesi (derece): atış başında geri gerilme (anticipation), tepede ileri taşma + sönümlü salınım,
        /// dinlenmeye dönünce küçük geri sekme. Yalnız görsel; bırakma anında 0.</summary>
        float ArmJuice()
        {
            float j = 0f;
            if (m_AnimT >= 0f)
            {
                if (m_AnimT < swingTime)
                {
                    float u = m_AnimT / Mathf.Max(0.01f, swingTime);
                    if (u < 0.45f) j -= 9f * Mathf.Sin(Mathf.PI * u / 0.45f);
                }
                else
                {
                    float tau = m_AnimT - swingTime;
                    j += 12f * Mathf.Exp(-4.5f * tau) * Mathf.Sin(tau * 17f);
                }
            }
            if (m_SettleT >= 0f) j -= 6f * Mathf.Exp(-5f * m_SettleT) * Mathf.Sin(m_SettleT * 18f);
            return j;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool complete = IsComplete;
            // kontrol tetikleri yalnız kurulum tamamken
            // [0.15.1] gerçek collider durumuna bak: baştan kurulu gelince (Playground / sezon kaydı) da açılsın
            if (controlColliders != null) foreach (var c in controlColliders) if (c != null && c.enabled != complete) c.enabled = complete;
            // nişan (yumuşak)
            m_ShownAim = Mathf.MoveTowards(m_ShownAim, m_Aim.Value, Mathf.Max(aimRate * 2f, Mathf.Abs(m_Aim.Value - m_ShownAim) * 8f) * dt);
            if (aimPivot != null) aimPivot.localRotation = m_PivotRest * Quaternion.Euler(0f, m_ShownAim, 0f);
            if (wheel != null) wheel.localRotation = m_WheelRest * Quaternion.Euler(m_ShownAim * 9f, 0f, 0f);
            // kol
            float ang = 0f;
            if (m_AnimT >= 0f)
            {
                float prev = m_AnimT;
                m_AnimT += dt;
                ang = ArmAngle(m_AnimT);
                if (!m_ThunkDone && m_AnimT >= swingTime)
                {
                    m_ThunkDone = true;
                    var me = PlayerController.Local;
                    if (me != null && me.Look != null)
                    {
                        float d = Vector3.Distance(me.transform.position, transform.position);
                        if (d < 14f) me.Look.AddShake(Mathf.Lerp(0.45f, 0.12f, d / 14f));
                    }
                }
                if (prev < swingTime + holdTop + returnTime && m_AnimT >= swingTime + holdTop + returnTime) { m_AnimT = -1f; m_SettleT = 0f; }
            }
            if (m_SettleT >= 0f) { m_SettleT += dt; if (m_SettleT > 1.2f) m_SettleT = -1f; }
            // [v0.15.2 JUICE] görsel kol açısı = mantık açısı + esneme. Mantık (bırakma açısı, sunucu ServerUpdate) "ang" ile aynen çalışır;
            // esneme bırakma anında (u≈0.9) sıfırdır → atış noktası/balistik değişmez.
            if (arm != null) arm.localRotation = m_ArmRest * Quaternion.Euler(ang + ArmJuice(), 0f, 0f);
            // [M2] yerel oyuncuya sepet/uçuş bileşeni (sahipte çalışır)
            if (IsSpawned) CatapultRider.Ensure(PlayerController.Local);

            if (!IsSpawned || !IsServer) return;
            ServerUpdate(dt, complete, ang);
        }

        // ---------------------------------------------------------------- sunucu döngüsü
        void ServerUpdate(float dt, bool complete, float armAngle)
        {
            BetTickServer(); // [İDDİA]
            // nişan
            if (m_AimHolders.Count > 0)
            {
                List<ulong> drop = null;
                int dir = 0;
                foreach (var kv in m_AimHolders)
                {
                    var p = PlayerController.Get(kv.Key);
                    if (p == null || p.IsGhost || !complete || Vector3.Distance(p.transform.position, wheel != null ? wheel.position : transform.position) > 5f) (drop ??= new List<ulong>()).Add(kv.Key);
                    else dir += kv.Value;
                }
                if (drop != null) foreach (var id in drop) m_AimHolders.Remove(id);
                if (dir != 0 && !IsFiring)
                {
                    float a = Mathf.Clamp(m_Aim.Value + Mathf.Sign(dir) * aimRate * dt, -aimLimit, aimLimit);
                    if (!Mathf.Approximately(a, m_Aim.Value)) m_Aim.Value = a;
                    m_CreakTimer -= dt;
                    if (m_CreakTimer <= 0f) { m_CreakTimer = 0.75f; Sfx.PlayNet("catapult_creak", wheel != null ? wheel.position : transform.position); }
                }
            }
            if (m_AimHolders.Count == 0 && m_Aim.Value != 0f && Mathf.Abs(m_Aim.Value) < aimDetent)
            {
                m_Aim.Value = 0f;
                Sfx.PlayNet(Sfx.LanternClick, wheel != null ? wheel.position : transform.position); // merkez tıkı
            }

            // kurulum bozulduysa (sezon sıfırlama) sepeti boşalt
            if (!complete && IsLoaded) UnloadServer();

            // sepetteki kap: kolu izler; bırakma açısında fırlat
            var loaded = LoadedContainer;
            if (IsLoaded && loaded == null) m_Loaded.Value = 0;
            if (loaded != null)
            {
                PlaceAtSeat(loaded.Grabbable);
                if (m_AnimT >= 0f && !m_Released && armAngle >= releaseAngle) LaunchServer(loaded);
            }
            // [M2] sepetteki oyuncu: geçerlilik + bırakma açısında fırlat
            if (HasRider)
            {
                var rp = Rider;
                if (rp == null || !rp.IsSpawned || rp.IsGhost || rp.IsSeated || !complete) { ClearRiderServer("geçersiz binici"); }
                else
                {
                    bool far = Vector3.Distance(rp.transform.position, RiderFeetPosition) > 3.5f;
                    m_RiderFar = far && !IsFiring ? m_RiderFar + dt : 0f;
                    if (m_RiderFar > 2f) ClearRiderServer("sepetten uzaklaştı");
                    else if (m_AnimT >= 0f && !m_Released && armAngle >= releaseAngle) LaunchRiderServer(rp);
                }
            }
            else if (loaded == null && complete && !IsFiring)
            {
                // yere serilmiş oyuncu (omuz/sprint çarpması, devrilme) sepete düşerse içine oturur
                m_RiderScan -= dt;
                if (m_RiderScan <= 0f)
                {
                    m_RiderScan = 0.25f;
                    var sp = SeatPosition;
                    foreach (var p in PlayerController.All)
                    {
                        if (p == null || !p.IsSpawned || p.IsGhost || p.Ragdoll == null || !p.Ragdoll.IsDown) continue;
                        if (Vector3.Distance(p.transform.position + Vector3.up * 0.5f, sp) > 1.2f) continue;
                        if (BoardServer(p.OwnerClientId, true)) break;
                    }
                }
            }
            if (complete && !IsFiring && loaded == null && !HasRider)
            {
                // sürüklenip sepete bırakılan kap kendiliğinden oturur
                m_LoadScan -= dt;
                if (m_LoadScan <= 0f)
                {
                    m_LoadScan = 0.25f;
                    var sp = SeatPosition;
                    foreach (var g in Grabbable.All)
                    {
                        if (g == null || !g.IsSpawned || g.IsHeld || g.IsExternallyControlled || IsTracked(g)) continue;
                        var fc = g.GetComponent<FuelContainer>();
                        if (fc == null || fc.IsEmpty) continue;
                        if (Vector3.Distance(g.Body.worldCenterOfMass, sp) > 1.0f || g.Body.linearVelocity.magnitude > 2.5f) continue;
                        LoadServer(fc, g.LastHolderClientId);
                        break;
                    }
                }
            }
            if (m_AnimT < 0f) m_Released = false;
        }

        void FixedUpdate()
        {
            if (!IsSpawned || !IsServer || m_Shots.Count == 0) return;
            float now = Time.time;
            for (int i = m_Shots.Count - 1; i >= 0; i--)
            {
                var s = m_Shots[i];
                if (s.resolved) { m_Shots.RemoveAt(i); continue; }
                if (s.g == null || !s.g.IsSpawned) { Resolve(s, false, null); continue; }
                s.bonkCd -= Time.fixedDeltaTime;
                Vector3 pos = s.g.Body.worldCenterOfMass;
                bool inNet = InNet(pos);
                if (s.caughtAt < 0f && inNet)
                {
                    // ağ hızı emer
                    s.caughtAt = now;
                    s.g.Body.linearVelocity *= 0.12f;
                    s.g.Body.angularVelocity *= 0.2f;
                    Sfx.PlayNet("catapult_net", pos);
                }
                if (s.caughtAt >= 0f && now - s.caughtAt >= pourDelay)
                {
                    if (inNet || InNet(pos, 0.8f)) PourServer(s);
                    else Resolve(s, false, "cat.toast.bounced");
                    continue;
                }
                if (pos.y < IslandAnchors.SeaLevel + 0.15f)
                {
                    Sfx.PlayNet(Sfx.Drop, pos);
                    DespawnSafe(s.g);
                    Resolve(s, false, "cat.toast.sea");
                    continue;
                }
                if (s.caughtAt < 0f && s.touchAt >= 0f && now - s.touchAt > 2.5f) { Resolve(s, false, null); continue; }
                if (now - s.t0 > shotTimeout) Resolve(s, false, null);
            }
        }

        bool IsTracked(Grabbable g) { foreach (var s in m_Shots) if (s.g == g && !s.resolved) return true; return false; }

        /// <summary>Nokta yakalama ağının hacminde mi? (ağ yereli: x ±1.3, z ±1.2, ağ yatağı ~0.55–1.85 m)</summary>
        public bool InNet(Vector3 world, float pad = 0f)
        {
            if (netFrame == null || !netFrame.gameObject.activeInHierarchy) return false;
            Vector3 l = netFrame.InverseTransformPoint(world);
            return Mathf.Abs(l.x) <= 1.5f + pad && l.z >= -1.45f - pad && l.z <= 1.45f + pad && l.y >= 0.1f - pad && l.y <= 3.0f + pad;
        }

        void PlaceAtSeat(Grabbable g)
        {
            if (g == null || seat == null) return;
            Vector3 p = seat.position + seat.up * 0.18f;
            Quaternion r = seat.rotation;
            g.Body.position = p; g.Body.rotation = r;
            g.transform.SetPositionAndRotation(p, r);
        }

        void SetIgnore(Grabbable g, bool ignore)
        {
            if (g == null || g.Colliders == null || m_OwnColliders == null) return;
            foreach (var a in g.Colliders)
            {
                if (a == null || !a.enabled || !a.gameObject.activeInHierarchy) continue;
                foreach (var b in m_OwnColliders) if (b != null && b.enabled && b.gameObject.activeInHierarchy) Physics.IgnoreCollision(a, b, ignore);
            }
        }

        // ---------------------------------------------------------------- sunucu eylemleri
        /// <summary>SUNUCU: kabı sepete koy (elde tutulsa da bırakılır).</summary>
        public bool LoadServer(FuelContainer fc, ulong by = ulong.MaxValue)
        {
            if (!IsServer || fc == null || fc.IsEmpty || IsLoaded || HasRider || IsFiring || !IsComplete) return false;
            var g = fc.Grabbable;
            if (g == null || !g.IsSpawned || g.IsExternallyControlled) return false;
            g.SetExternalControlServer(true); // herkes bırakır, kinematik, tutulamaz
            SetIgnore(g, true);
            m_Loaded.Value = fc.NetworkObjectId;
            PlaceAtSeat(g);
            Sfx.PlayNet(Sfx.ImpactWood, SeatPosition);
            Debug.Log($"[FENER] Mancınık: sepete {g.DisplayName} ({fc.Fuel:F0} yakıt) kondu");
            return true;
        }

        /// <summary>SUNUCU: sepetteki kabı çıkar (sepetin yanına bırakır).</summary>
        public void UnloadServer(ulong to = ulong.MaxValue)
        {
            if (!IsServer) return;
            var fc = LoadedContainer;
            m_Loaded.Value = 0;
            if (fc == null) return;
            var g = fc.Grabbable;
            g.SetExternalControlServer(false);
            SetIgnore(g, false);
            Vector3 side = aimPivot != null ? aimPivot.right : Vector3.right;
            g.TeleportServer(SeatPosition + side * 1.3f + Vector3.up * 0.4f, Quaternion.identity);
            var p = PlayerController.Get(to);
            // [SOLO] varil de ele verilir (tek başına: kaldırır ya da sürükler; ikinci kişi tutarsa kalkar)
            if (p != null && p.Carry != null) p.Carry.GrabServer(g);
        }

        public void HoldAimServer(ulong clientId, int dir, bool on)
        {
            if (!IsServer) return;
            if (on && IsComplete) m_AimHolders[clientId] = dir; else m_AimHolders.Remove(clientId);
        }

        public void CyclePowerServer()
        {
            if (!IsServer || !IsComplete) return;
            int p = m_Power.Value + 1; if (p > PowerMax) p = 1;
            m_Power.Value = (byte)p;
            Sfx.PlayNet("valve_squeak", transform.position + Vector3.up * 1f);
        }

        public void SetAimServer(float deg) { if (IsServer) m_Aim.Value = Mathf.Clamp(deg, -aimLimit, aimLimit); }
        public void SetPowerServer(int p) { if (IsServer) m_Power.Value = (byte)Mathf.Clamp(p, 1, PowerMax); }

        /// <summary>SUNUCU: atış ipini çöz. Kol savrulur, bırakma açısında kap fırlar.</summary>
        public bool FireServer(ulong shooter = ulong.MaxValue)
        {
            if (!IsServer || !IsReady) return false;
            m_Shooter = shooter;
            m_Released = false;
            m_ShotSeq.Value++;      // herkeste kol animasyonu (sunucuda da HandleShot → m_AnimT = 0)
            if (m_AnimT < 0f) { m_AnimT = 0f; m_ThunkDone = false; }
            Sfx.PlayNet("catapult_creak", transform.position + Vector3.up * 1.5f);
            Debug.Log($"[FENER] Mancınık ATEŞ: nişan {m_Aim.Value:F1}°, gerginlik {m_Power.Value}/{PowerMax}");
            return true;
        }

        void LaunchServer(FuelContainer fc)
        {
            m_Released = true;
            var g = fc.Grabbable;
            m_Loaded.Value = 0;
            g.SetExternalControlServer(false);
            Vector3 from = g.Body.position;
            Vector3 vel = SolveLaunch(from, out Vector3 target, out bool gust);
            var s = new Shot { g = g, fuel = fc, shooter = m_Shooter, t0 = Time.time, damping = g.Body.linearDamping };
            g.Body.linearDamping = 0f;
            g.Body.linearVelocity = vel;
            g.Body.angularVelocity = new Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-4f, 4f));
            s.handler = (speed, c) => HandleImpact(s, speed, c);
            g.OnImpact += s.handler;
            m_Shots.Add(s);
            Sfx.PlayNet("catapult_whoosh", from);
            Sfx.PlayNet("catapult_thunk", transform.position + Vector3.up * 2f);
            if (gust && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("cat.toast.gust"), ToastKind.Info);
            Debug.Log($"[FENER] Mancınık: fırlatıldı {from} → hedef {target} (hız {vel.magnitude:F1} m/sn{(gust ? ", SERT ESİNTİ" : "")})");
        }

        // ---------------------------------------------------------------- [M2] oyuncu fırlatma (sunucu)
        /// <summary>SUNUCU: oyuncuyu sepete oturt. shoved = yere serilmiş hâlde sepete düştü (omuz/sprint çarpması).</summary>
        public bool BoardServer(ulong clientId, bool shoved = false)
        {
            if (!IsServer || !IsComplete || IsLoaded || HasRider || IsFiring) return false;
            var p = PlayerController.Get(clientId);
            if (p == null || !p.IsSpawned || p.IsGhost || p.IsSeated) return false;
            if (!shoved && p.Ragdoll != null && p.Ragdoll.IsDown) return false;
            if (p.Inventory != null) p.Inventory.StowDrawnServer(); // [v0.15.1] cepten çekilmiş küçük eşya çantaya döner (yere düşmez)
            if (p.Carry != null) p.Carry.ReleaseServer(Vector3.zero);
            m_Rider.Value = clientId + 1;
            m_RiderFar = 0f;
            Sfx.PlayNet(Sfx.ImpactWood, SeatPosition);
            Sfx.PlayNet("catapult_creak", SeatPosition);
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("cat.toast.boarded", p.Nickname), ToastKind.Info);
            Debug.Log($"[FENER] Mancınık: {p.Nickname} sepete bindi{(shoved ? " (itildi)" : "")}");
            BetOpenServer(p); // [İDDİA]
            return true;
        }

        /// <summary>SUNUCU: sepetteki oyuncuyu indir (sahibi sepetin yanına iner).</summary>
        public void ClearRiderServer(string why = null)
        {
            if (!IsServer || !HasRider) return;
            Debug.Log($"[FENER] Mancınık: binici indi ({why ?? "-"})");
            m_Rider.Value = 0;
            BetCancelServer(); // [İDDİA] fırlatılmadan indi → defter iptal
        }

        /// <summary>SAHİP: sepetten inmek iste ([Boşluk]).</summary>
        public void RequestExit() { if (IsSpawned) RequestExitRpc(); }

        // [0.15.3] TEK BAŞINA FIRLATMA (publisher: "illa 2. kişi mi lazım"): sepetteki oyuncu ipi kendisi çözer ([E]) ve [A]/[D] ile nişan alır.
        // Arkadaşın atış ipinden fırlatması aynen çalışır; çift istek IsFiring ile elenir.
        public void RequestSelfFire() { if (IsSpawned) SelfFireRpc(); }
        public void RequestRiderAim(int dir) { if (IsSpawned) RiderAimRpc((sbyte)Mathf.Clamp(dir, -1, 1)); }

        [Rpc(SendTo.Server)]
        void SelfFireRpc(RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (!HasRider || RiderClientId != id || IsFiring) return;
            m_AimHolders.Remove(id);
            FireServer(id);
        }

        [Rpc(SendTo.Server)]
        void RiderAimRpc(sbyte dir, RpcParams rp = default)
        {
            ulong id = rp.Receive.SenderClientId;
            if (!HasRider || RiderClientId != id || IsFiring) { m_AimHolders.Remove(id); return; }
            HoldAimServer(id, dir, dir != 0);
        }

        [Rpc(SendTo.Server)]
        void RequestExitRpc(RpcParams rp = default)
        {
            if (RiderClientId == rp.Receive.SenderClientId && !IsFiring) ClearRiderServer("[Boşluk]");
        }

        void LaunchRiderServer(PlayerController p)
        {
            m_Released = true;
            ulong id = RiderClientId;
            m_Rider.Value = 0;
            Vector3 feet = RiderFeetPosition;
            Vector3 com = feet + Vector3.up * RiderComHeight;
            float g = -Physics.gravity.y * GameBalance.Current.playerGravityScale * PlayerController.GlobalGravityMultiplier;
            Vector3 vel = SolveLaunch(com, g, out Vector3 target, out bool gust);
            Vector3 fv = FenerUtil.Flat(vel), fd = FenerUtil.Flat(target - com);
            float flight = fd.magnitude / Mathf.Max(1f, fv.magnitude);
            LaunchRiderRpc(feet, vel, flight + 1.6f, RpcTarget.Single(id, RpcTargetUse.Temp));
            m_NightLaunches.Value++;
            BetLockServer(id); // [İDDİA] defter kapanır, sonuç inişte
            var nm = NightManager.Instance;
            if (nm != null)
            {
                nm.RecordLaunchServer(id);
                nm.BroadcastToast(Loc.Pack("cat.toast.launched", p.Nickname), ToastKind.Good);
                if (gust) nm.BroadcastToast(Loc.Pack("cat.toast.gust"), ToastKind.Info);
            }
            RiderFxRpc(new NetworkObjectReference(p.NetworkObject), 0, feet);
            Sfx.PlayNet("catapult_whoosh", feet);
            Sfx.PlayNet("catapult_thunk", transform.position + Vector3.up * 2f);
            Debug.Log($"[FENER] Mancınık: OYUNCU FIRLATILDI {p.Nickname} {feet} → hedef {target} (hız {vel.magnitude:F1} m/sn, uçuş ~{flight:F1} sn{(gust ? ", SERT ESİNTİ" : "")})");
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void LaunchRiderRpc(Vector3 feet, Vector3 vel, float downTime, RpcParams rp)
        {
            var me = PlayerController.Local;
            var r = CatapultRider.Ensure(me);
            if (r != null) r.BeginFlight(this, feet, vel, downTime);
        }

        /// <summary>SAHİP: uçuş sonucu (1 = ağ, 2 = yer, 3 = deniz). Sunucu bildirim + ses + efekt yayar.</summary>
        public void ReportRiderLanding(byte kind, Vector3 pos) { if (IsSpawned) RiderLandedRpc(kind, pos); }

        [Rpc(SendTo.Server)]
        void RiderLandedRpc(byte kind, Vector3 pos, RpcParams rp = default)
        {
            var p = PlayerController.Get(rp.Receive.SenderClientId);
            if (p == null) return;
            string key = kind == 1 ? "cat.toast.riderNet" : kind == 3 ? "cat.toast.riderSea" : "cat.toast.riderGround";
            if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(key, p.Nickname), kind == 1 ? ToastKind.Good : ToastKind.Info);
            RiderFxRpc(new NetworkObjectReference(p.NetworkObject), kind, pos);
            Debug.Log($"[FENER] Mancınık: {p.Nickname} indi → {(kind == 1 ? "AĞ" : kind == 3 ? "DENİZ" : "YER")} @ {pos}");
            BetResolveServer(rp.Receive.SenderClientId, kind); // [İDDİA]
        }

        /// <summary>SAHİP: uçan oyuncu başka bir oyuncuya çarptı → o da devrilir (BONK).</summary>
        public void ReportRiderBonk(PlayerController victim, Vector3 vel) { if (IsSpawned && victim != null) RiderBonkRpc(new NetworkObjectReference(victim.NetworkObject), vel); }

        [Rpc(SendTo.Server)]
        void RiderBonkRpc(NetworkObjectReference victim, Vector3 vel, RpcParams rp = default)
        {
            if (!victim.TryGet(out NetworkObject no) || no == null) return;
            var pc = no.GetComponent<PlayerController>();
            if (pc == null || pc.OwnerClientId == rp.Receive.SenderClientId || pc.Ragdoll == null || pc.Ragdoll.IsDown) return;
            pc.Ragdoll.KnockdownServer(FenerUtil.Flat(vel).normalized * Mathf.Min(8f, vel.magnitude * 0.4f) + Vector3.up * 3f, 2f);
            m_NightBonks.Value++;
            BetNoteBonkServer(rp.Receive.SenderClientId); // [İDDİA]
            BonkRpc(victim);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void RiderFxRpc(NetworkObjectReference player, byte kind, Vector3 pos)
        {
            PlayerController pc = null;
            if (player.TryGet(out NetworkObject no) && no != null) pc = no.GetComponent<PlayerController>();
            var me = PlayerController.Local;
            float d = me != null ? Vector3.Distance(me.transform.position, pos) : 999f;
            switch (kind)
            {
                case 0: // fırlatıldı: çığlık oyuncuyla birlikte uçar
                    if (pc != null) Fener.Audio.AudioManager.PlayAttached("catapult_wheee", pc.transform, false);
                    else Sfx.Play("catapult_wheee", pos);
                    break;
                case 1: // ağ
                    Sfx.Play("catapult_boing", pos);
                    Sfx.Play("catapult_net", pos, 0.8f);
                    if (pc != null) ParticlePresets.SpawnDizzyStars(pc.transform, 2f);
                    if (me != null && me.Look != null && d < 10f) me.Look.AddShake(me == pc ? 0.5f : 0.25f);
                    break;
                case 2: // yer
                    Sfx.Play("oof", pos + Vector3.up * 0.8f);
                    Sfx.Play(Sfx.ImpactWood, pos, 0.9f, 0.7f);
                    Sfx.Play(Sfx.Land, pos);
                    if (pc != null) ParticlePresets.SpawnDizzyStars(pc.transform, 2.6f);
                    if (me != null && me.Look != null && d < 12f) me.Look.AddShake(me == pc ? 0.9f : 0.3f);
                    break;
                case 3: // deniz
                    Sfx.Play(Sfx.Drop, pos, 1f, 0.6f);
                    break;
            }
        }

        /// <summary>Nişan + gerginlik + rüzgârla hedef noktası; oradan geçen balistik hız (yarı örtük Euler düzeltmesiyle).</summary>
        public Vector3 SolveLaunch(Vector3 from, out Vector3 target, out bool gust) =>
            SolveLaunch(from, -Physics.gravity.y * Grabbable.GravityMultiplier, out target, out gust);

        /// <summary>Aynı çözüm, verilen yerçekimiyle (oyuncu: playerGravityScale).</summary>
        public Vector3 SolveLaunch(Vector3 from, float gravity, out Vector3 target, out bool gust)
        {
            Vector3 lp = landingPoint != null ? landingPoint.position : transform.position + transform.forward * 70f;
            Vector3 pivot = transform.position;
            Vector3 d0 = lp - pivot; d0.y = 0f;
            float pf = 1f + (m_Power.Value - PowerDefault) * powerStep;
            Vector3 dXZ = Quaternion.Euler(0f, m_Aim.Value, 0f) * d0 * pf;
            Vector3 fwd = dXZ.normalized, lat = Vector3.Cross(Vector3.up, fwd);
            target = pivot + dXZ; target.y = lp.y;
            gust = false;
            if (!DebugNoWind)
            {
                target += lat * UnityEngine.Random.Range(-windLateral, windLateral) + fwd * UnityEngine.Random.Range(-windRange, windRange);
                if (UnityEngine.Random.value < gustChance)
                {
                    gust = true;
                    target += lat * (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(gustLateral.x, gustLateral.y);
                }
            }
            float g = gravity;
            Vector3 delta = target - from;
            Vector3 flat = new Vector3(delta.x, 0f, delta.z);
            float dist = flat.magnitude, dy = delta.y;
            float th = launchAngle * Mathf.Deg2Rad;
            float denom = 2f * Mathf.Cos(th) * Mathf.Cos(th) * (dist * Mathf.Tan(th) - dy);
            float v = denom > 0.01f ? Mathf.Sqrt(g * dist * dist / denom) : 30f;
            Vector3 vel = flat.normalized * (v * Mathf.Cos(th)) + Vector3.up * (v * Mathf.Sin(th));
            vel.y += g * Time.fixedDeltaTime * 0.5f; // ayrık entegrasyonun fazladan düşüşü
            return vel;
        }

        void HandleImpact(Shot s, float speed, Collision c)
        {
            if (s.resolved || s.caughtAt >= 0f || c == null) return;
            if (netFrame != null && c.transform.IsChildOf(netFrame)) return; // ağ: InNet halleder
            var pc = c.collider.GetComponentInParent<PlayerController>();
            if (pc != null)
            {
                if (s.bonkCd > 0f || speed < 4f) return;
                s.bonkCd = 1.5f;
                if (pc.Ragdoll != null && !pc.Ragdoll.IsDown)
                {
                    Vector3 v = s.g.PreImpactVelocity;
                    pc.Ragdoll.KnockdownServer(FenerUtil.Flat(v).normalized * Mathf.Min(9f, v.magnitude * 0.45f) + Vector3.up * 3.5f, 2.2f);
                }
                m_NightBonks.Value++;
                BonkRpc(new NetworkObjectReference(pc.NetworkObject));
                if (NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack("cat.toast.bonk", pc.Nickname), ToastKind.Warning);
                if (s.touchAt < 0f) s.touchAt = Time.time;
                return;
            }
            if (s.touchAt < 0f) s.touchAt = Time.time;
            float sp = Mathf.Max(speed, s.g.PreImpactVelocity.magnitude);
            if (sp < burstSpeed || s.fuel == null) return;
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : s.g.transform.position;
            if (UnityEngine.Random.value < burstChance)
            {
                // patladı: yakıt gitti, kaygan birikinti
                BurstRpc(point);
                Sfx.PlayNet(Sfx.ImpactMetal, point);
                Sfx.PlayNet("fuel_pour", point);
                DespawnSafe(s.g);
                Resolve(s, false, "cat.toast.burst");
            }
            else
            {
                // ezildi: yarısı döküldü, yuvarlanıyor (ıska)
                s.fuel.TakeFuelServer(s.fuel.Fuel * 0.5f);
                Sfx.PlayNet(Sfx.ImpactMetal, point);
                Resolve(s, false, "cat.toast.dent");
            }
        }

        void PourServer(Shot s)
        {
            var nm = NightManager.Instance;
            float total = s.fuel != null ? s.fuel.Fuel : 0f, lamp = 0f, depot = 0f;
            if (s.fuel != null && total > 0f)
            {
                if (nm != null && nm.IsNight) lamp = nm.AddFuelServer(total, s.shooter);
                float rest = total - lamp;
                if (rest > 0.01f && FuelDepot.Instance != null) depot = FuelDepot.Instance.AddFuelServer(rest);
                float used = lamp + depot;
                if (used > 0f) s.fuel.TakeFuelServer(used); // boşalınca kap kendiliğinden kalkar
            }
            Vector3 pos = s.g != null ? s.g.transform.position : (landingPoint != null ? landingPoint.position : transform.position);
            Sfx.PlayNet("fuel_pour", pos);
            Sfx.PlayNet("deposit", pos + Vector3.up * 0.5f);
            Resolve(s, true, null);
            if (nm != null)
            {
                string who = PlayerController.Get(s.shooter) is PlayerController p && p != null ? p.Nickname : Loc.K("toast.someone");
                if (lamp > 0.5f) nm.BroadcastToast(Loc.Pack("cat.toast.hit", who, Mathf.RoundToInt(lamp)), ToastKind.Good);
                else if (depot > 0.5f) nm.BroadcastToast(Loc.Pack("cat.toast.hitDepot", who, Mathf.RoundToInt(depot)), ToastKind.Good);
                else nm.BroadcastToast(Loc.Pack("cat.toast.hitFull", who), ToastKind.Info);
            }
            Debug.Log($"[FENER] Mancınık İSABET: {total:F0} yakıt → fener {lamp:F0}, depo {depot:F0}");
        }

        void Resolve(Shot s, bool hit, string toastKey)
        {
            if (s.resolved) return;
            s.resolved = true;
            if (s.g != null)
            {
                if (s.handler != null) s.g.OnImpact -= s.handler;
                if (s.g.Body != null) s.g.Body.linearDamping = s.damping;
                SetIgnore(s.g, false);
            }
            if (hit) { m_NightHits.Value++; m_TotalHits.Value++; }
            else { m_NightMisses.Value++; m_TotalMisses.Value++; }
            if (!string.IsNullOrEmpty(toastKey) && NightManager.Instance != null) NightManager.Instance.BroadcastToast(Loc.Pack(toastKey), ToastKind.Info);
            ResolvedRpc(hit);
            Debug.Log($"[FENER] Mancınık atışı sonuç: {(hit ? "İSABET" : "ISKA")} ({toastKey ?? "-"}) — bu gece {m_NightHits.Value}/{m_NightMisses.Value}");
        }

        static void DespawnSafe(Grabbable g)
        {
            if (g == null || !g.IsSpawned) return;
            g.ReleaseAllServer();
            try { g.NetworkObject.Despawn(true); } catch (Exception e) { Debug.LogWarning("[FENER] Mancınık despawn: " + e.Message); }
        }

        // ---------------------------------------------------------------- RPC (herkeste)
        [Rpc(SendTo.ClientsAndHost)]
        void ResolvedRpc(bool hit)
        {
            try { OnShotResolved?.Invoke(hit); } catch (Exception e) { Debug.LogException(e); }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BonkRpc(NetworkObjectReference player)
        {
            if (!player.TryGet(out NetworkObject no) || no == null) return;
            var pc = no.GetComponent<PlayerController>();
            if (pc == null) return;
            ParticlePresets.SpawnDizzyStars(pc.transform, 2.6f);
            Sfx.Play("oof", pc.transform.position + Vector3.up * 1.2f);
            Sfx.Play(Sfx.ImpactMetal, pc.transform.position + Vector3.up * 1.6f);
            if (pc.IsOwner && pc.Look != null) pc.Look.AddShake(1f);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void BurstRpc(Vector3 point)
        {
            ParticlePresets.SpawnBreakBurst(point + Vector3.up * 0.2f, new Color(0.16f, 0.12f, 0.06f), 34);
            // kaygan yakıt birikintisi (25 sn) — yerel, herkeste aynı anda
            var go = new GameObject("CatapultFuelPuddle");
            go.transform.position = point;
            var z = go.AddComponent<SlipperyZone>();
            z.Radius = 1.8f;
            Destroy(go, 25f);
            var me = PlayerController.Local;
            if (me != null && me.Look != null && Vector3.Distance(me.transform.position, point) < 10f) me.Look.AddShake(0.3f);
        }
    }

}
