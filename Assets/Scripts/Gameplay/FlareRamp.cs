// [M4] FENER FİŞEĞİ RAMPASI (GDD §3 v3 madde 6, jeneratörün ABSÜRT eşi: "ucuz, kısa süreli aydınlatma, havai fişek kazaları").
// "flareramp" Installation: Raf (2 kişi) → Tüp demeti | Fişek sandığı. Sandığa [E] → sıradaki boş tüpe fişek (sandıkta gece başı 8 fişek);
// fünyeye [E] → 1 sn sonra dolu tüpler sırayla ateşlenir; her fişek tüpün yönünde ~28 m ileri / 22 m yukarı uçar, patlar ve 12 sn boyunca
// yavaşça inen büyük bir ışık olur (küre LightSource ~26 m: hortlakları dondurur, ambar/fener yolunu aydınlatır).
// Risk/komedi: her fişeğin %18'i TERS gider (alçak, rastgele yöne, 1 sn) → patladığı yerde 3.5 m içindekiler savrulur ("fişeğin altında kaldı").
// SUNUCU yetkili: dolu tüpler + sandık sayısı ağda (geç katılan doğru görür); uçuş/ışık her eşte RPC ile aynı anda kurulur (host'taki kopya
// sunucu AI'si için de geçerli ışık kaynağıdır).
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class FlareRamp : NetworkBehaviour, IStationControlHost
    {
        public static FlareRamp Instance { get; private set; }
        public const int RoleCrate = 0, RolePlunger = 1;

        [SerializeField] Installation installation;
        [SerializeField] Transform[] muzzles;
        [SerializeField] Transform[] shellSpots;
        [SerializeField] Transform plunger;
        [SerializeField] GameObject shellPrefab;
        [SerializeField] int shellsPerNight = 8;
        [SerializeField] float misfireChance = 0.18f;
        [SerializeField] float burstRange = 26f;

        readonly NetworkVariable<byte> m_Loaded = new NetworkVariable<byte>(0);
        readonly NetworkVariable<byte> m_Shells = new NetworkVariable<byte>(0);
        float m_FireCd, m_PlungerAnim;
        Vector3 m_PlungerBase; bool m_PlungerInit;
        GameObject[] m_ShellVis;
        struct Pending { public float at; public Vector3 pos; public bool misfire; }
        readonly List<Pending> m_Pending = new List<Pending>();

        public bool IsComplete => installation != null && installation.IsComplete;
        public int Shells => IsSpawned ? m_Shells.Value : 0;
        public int LoadedCount { get { int n = 0; byte m = IsSpawned ? m_Loaded.Value : (byte)0; for (int i = 0; i < 4; i++) if ((m & (1 << i)) != 0) n++; return n; } }
        Vector3 PlungerPos => plunger != null ? plunger.position : transform.position + Vector3.up;

        void Awake() { Instance = this; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += Refill;
                NightManager.OnRunResetServer += HandleReset;
                StationManager.OnInstallationCompleted += HandleCompleted;
            }
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= Refill;
            NightManager.OnRunResetServer -= HandleReset;
            StationManager.OnInstallationCompleted -= HandleCompleted;
        }

        void HandleCompleted(Installation i) { if (IsServer && i == installation) Refill(); }
        void Refill() { if (IsServer && IsComplete) m_Shells.Value = (byte)shellsPerNight; }
        /// <summary>[v0.15.1 PLAYGROUND] SUNUCU: sandığı gece başı gibi doldur ("Hepsini kur + onar").</summary>
        public void DebugRefillServer() => Refill();
        void HandleReset() { m_Loaded.Value = 0; m_Shells.Value = 0; m_Pending.Clear(); }

        // ---------------------------------------------------------------- sunucu
        public bool LoadServer(ulong by)
        {
            if (!IsServer || !IsComplete || m_Shells.Value == 0) return false;
            for (int i = 0; i < 4; i++)
                if ((m_Loaded.Value & (1 << i)) == 0)
                {
                    m_Loaded.Value = (byte)(m_Loaded.Value | (1 << i));
                    m_Shells.Value--;
                    Sfx.PlayNet(Sfx.Drop, shellSpots != null && i < shellSpots.Length && shellSpots[i] != null ? shellSpots[i].position : PlungerPos);
                    return true;
                }
            return false;
        }

        /// <summary>SUNUCU: dolu tüpleri ateşle (fünye). test: force = kurallara bakmadan.</summary>
        public bool FireServer(ulong by)
        {
            if (!IsServer || !IsComplete || m_Loaded.Value == 0 || m_FireCd > 0f) return false;
            m_FireCd = 3f;
            byte mask = m_Loaded.Value;
            m_Loaded.Value = 0;
            double now = NetworkManager.ServerTime.Time;
            int k = 0;
            for (int i = 0; i < 4; i++)
            {
                if ((mask & (1 << i)) == 0 || muzzles == null || i >= muzzles.Length || muzzles[i] == null) continue;
                bool mis = Random.value < misfireChance;
                Vector3 from = muzzles[i].position, to;
                float flight;
                if (mis)
                {
                    Vector3 d = Quaternion.Euler(0f, Random.Range(-150f, 150f), 0f) * FenerUtil.Flat(muzzles[i].forward).normalized;
                    to = from + d * Random.Range(6f, 11f); to.y = IslandShape.MeshHeight(to.x, to.z) + Random.Range(1.5f, 3f);
                    flight = 1.0f;
                }
                else { to = StationAnchors.FlareBurstPoint(i); flight = 2.3f; }
                float delay = 1.0f + 0.35f * k++;
                LaunchRpc((byte)i, from, to, flight, mis, now + delay);
                m_Pending.Add(new Pending { at = Time.time + delay + flight, pos = to, misfire = mis });
            }
            PlungerRpc();
            var nm = NightManager.Instance; var p = PlayerController.Get(by);
            if (nm != null) nm.BroadcastToast(Loc.Pack("flare.fired", p != null ? p.Nickname : Loc.K("toast.someone")), ToastKind.Info);
            Debug.Log($"[FENER] Fişek rampası ateşlendi ({k} fişek)");
            return true;
        }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            Visuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            if (m_FireCd > 0f) m_FireCd -= dt;
            for (int i = m_Pending.Count - 1; i >= 0; i--)
            {
                var pe = m_Pending[i];
                if (Time.time < pe.at) continue;
                m_Pending.RemoveAt(i);
                if (!pe.misfire) continue;
                // ters giden fişek: yakındakiler savrulur
                var nm = NightManager.Instance;
                foreach (var p in PlayerController.All)
                {
                    if (p == null || !p.IsSpawned || p.IsGhost || p.Ragdoll == null) continue;
                    Vector3 d = p.transform.position + Vector3.up - pe.pos;
                    if (d.magnitude > 3.5f) continue;
                    Vector3 push = FenerUtil.Flat(d).normalized * 5f + Vector3.up * 3.5f;
                    p.Ragdoll.KnockdownServer(push, 1.8f);
                    Sfx.PlayNet("oof", p.transform.position + Vector3.up);
                    if (nm != null) nm.BroadcastToast(Loc.Pack("flare.misfireHit", p.Nickname), ToastKind.Warning);
                }
            }
        }

        [Rpc(SendTo.ClientsAndHost)]
        void PlungerRpc() { m_PlungerAnim = 1f; Sfx.Play("flare_fuse", PlungerPos); } // [Ses M4–M6] fünye tunk + fitil cızırtısı (≈1 sn gecikmeyi doldurur)

        [Rpc(SendTo.ClientsAndHost)]
        void LaunchRpc(byte tube, Vector3 from, Vector3 to, float flight, bool misfire, double at)
        {
            float delay = NetworkManager != null ? Mathf.Max(0f, (float)(at - NetworkManager.ServerTime.Time)) : 1f;
            var go = new GameObject("FlareShellFlight");
            var f = go.AddComponent<FlareShellFlight>();
            f.Setup(shellPrefab, from, to, flight, delay, misfire, burstRange);
        }

        // ---------------------------------------------------------------- görsel
        void Visuals(float dt)
        {
            if (plunger != null)
            {
                if (!m_PlungerInit) { m_PlungerBase = plunger.localPosition; m_PlungerInit = true; }
                m_PlungerAnim = Mathf.MoveTowards(m_PlungerAnim, 0f, dt * 1.2f);
                plunger.localPosition = m_PlungerBase + Vector3.down * (0.18f * Mathf.Clamp01(m_PlungerAnim * 2f));
            }
            if (shellSpots == null || shellPrefab == null) return;
            if (m_ShellVis == null)
            {
                m_ShellVis = new GameObject[shellSpots.Length];
                for (int i = 0; i < shellSpots.Length; i++)
                {
                    if (shellSpots[i] == null) continue;
                    var s = Instantiate(shellPrefab, shellSpots[i], false);
                    s.transform.localPosition = Vector3.zero; s.transform.localRotation = Quaternion.identity;
                    foreach (var c in s.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    s.SetActive(false);
                    m_ShellVis[i] = s;
                }
            }
            byte m = IsSpawned && IsComplete ? m_Loaded.Value : (byte)0;
            for (int i = 0; i < m_ShellVis.Length; i++)
                if (m_ShellVis[i] != null) { bool on = (m & (1 << i)) != 0; if (m_ShellVis[i].activeSelf != on) m_ShellVis[i].SetActive(on); }
        }

        // ---------------------------------------------------------------- kontrol
        public bool ControlEnabled(int role) => IsComplete;
        public string ControlPrompt(int role, PlayerController v)
        {
            if (role == RoleCrate)
            {
                if (Shells == 0) return Loc.T("flare.crateEmpty");
                if (LoadedCount >= 4) return Loc.F("flare.crateFull", Shells);
                return Loc.F("flare.load", Shells, LoadedCount);
            }
            if (LoadedCount == 0) return Loc.T("flare.noneLoaded");
            return Loc.F("flare.fire", LoadedCount);
        }
        public bool ControlCan(int role, PlayerController v) => role == RoleCrate ? Shells > 0 && LoadedCount < 4 : LoadedCount > 0 && m_FireCd <= 0f;
        public float ControlHold(int role, PlayerController v) => 0f;
        public void ControlInteractServer(int role, ulong id) { if (role == RoleCrate) LoadServer(id); else FireServer(id); }
        public void ControlHoldServer(int role, ulong id, bool on) { }
    }

}
