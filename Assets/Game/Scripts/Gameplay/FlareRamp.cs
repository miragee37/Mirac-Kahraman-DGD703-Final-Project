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

    /// <summary>[M4] Uçan fişek + patlama ışığı (her eşte yerel; host'taki kopya sunucu AI'si için de ışık kaynağı).</summary>
    public class FlareShellFlight : MonoBehaviour
    {
        GameObject m_Shell; Vector3 m_From, m_To; float m_Flight, m_Delay, m_T, m_Range, m_Life; bool m_Mis, m_Burst;
        LightSource m_Ls; Light m_Light; float m_BaseI;

        public void Setup(GameObject prefab, Vector3 from, Vector3 to, float flight, float delay, bool misfire, float range)
        {
            m_From = from; m_To = to; m_Flight = Mathf.Max(0.2f, flight); m_Delay = delay; m_Mis = misfire; m_Range = range;
            transform.position = from;
            if (prefab != null)
            {
                m_Shell = Instantiate(prefab, transform, false);
                foreach (var c in m_Shell.GetComponentsInChildren<Collider>(true)) Destroy(c);
                var spark = m_Shell.transform.Find("Spark");
                try { ParticlePresets.CreateFlareSparks(spark != null ? spark : m_Shell.transform); } catch { }
                m_Shell.SetActive(false);
            }
        }

        Vector3 At(float u)
        {
            // yay: düz hat + yukarı kambur (ters gidende alçak)
            float arc = m_Mis ? 1.5f : 6f;
            return Vector3.Lerp(m_From, m_To, u) + Vector3.up * (4f * arc * u * (1f - u));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (m_Delay > 0f)
            {
                m_Delay -= dt;
                if (m_Delay <= 0f)
                {
                    if (m_Shell != null) m_Shell.SetActive(true);
                    Sfx.Play(Sfx.FlareIgnite, m_From, 0.7f, 1.2f);
                    // [Ses M4–M6] uçan fişek ıslığı (ters giden: yalpalayan cızırtı), fişeği izler
                    m_Whistle = Fener.Audio.AudioManager.PlayAttached(m_Mis ? "flare_dud" : "flare_whistle", m_Shell != null ? m_Shell.transform : transform, false, 1f, m_Mis ? 1f : 2.3f / m_Flight);
                }
                return;
            }
            if (!m_Burst)
            {
                m_T += dt / m_Flight;
                float u = Mathf.Clamp01(m_T);
                Vector3 p = At(u), q = At(Mathf.Min(1f, u + 0.02f));
                if (m_Shell != null) { m_Shell.transform.position = p; if ((q - p).sqrMagnitude > 1e-6f) m_Shell.transform.rotation = Quaternion.LookRotation(q - p); }
                if (u >= 1f) Burst();
                return;
            }
            m_Life -= dt;
            float sink = m_Mis ? 0.2f : 1.1f;
            transform.position += Vector3.down * sink * dt;
            float fade = Mathf.Clamp01(m_Life / 3f);
            if (m_Light != null) m_Light.intensity = m_BaseI * fade * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 9f, m_From.x));
            if (m_Ls != null) m_Ls.intensityFactor = Mathf.Max(0.05f, fade);
            if (m_Life <= 0f) Destroy(gameObject);
        }

        void Burst()
        {
            m_Burst = true;
            if (m_Shell != null) Destroy(m_Shell);
            transform.position = m_To;
            m_Life = m_Mis ? 3f : StationAnchors.FlareBurnSeconds;
            var lgo = new GameObject("BurstLight"); lgo.transform.SetParent(transform, false);
            m_Light = lgo.AddComponent<Light>();
            m_Light.type = LightType.Point; m_Light.color = m_Mis ? new Color(1f, 0.45f, 0.25f) : new Color(1f, 0.82f, 0.62f);
            m_Light.range = m_Mis ? 9f : m_Range + 6f; m_Light.intensity = m_Mis ? 4f : 9f; m_Light.shadows = LightShadows.None;
            m_BaseI = m_Light.intensity;
            m_Ls = lgo.AddComponent<LightSource>();
            m_Ls.shape = LightSourceShape.Sphere; m_Ls.range = m_Mis ? 7f : m_Range; m_Ls.freezesWraiths = true; m_Ls.requireLineOfSight = false;
            m_Ls.controlledLight = null; m_Ls.IsOn = true;
            try { ParticlePresets.SpawnBreakBurst(m_To, m_Mis ? new Color(1f, 0.5f, 0.2f) : new Color(1f, 0.9f, 0.6f), m_Mis ? 14 : 28); } catch { }
            Fener.Audio.AudioManager.StopHandle(m_Whistle, 0.05f);
            Sfx.Play("flare_pop", m_To, m_Mis ? 0.75f : 1f, m_Mis ? 1.25f : 1f); // [Ses M4–M6] "pof" + çıtırtı (ters giden: küçük, tiz)
        }
        Fener.Audio.SoundHandle m_Whistle;
    }
}
