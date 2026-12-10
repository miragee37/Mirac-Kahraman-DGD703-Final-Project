// [M2] Kamp ateşi (GDD "KAMP ATEŞİ"): kulübenin önünde, sunucu yetkili ateş seviyesi 0..1 (gece boyunca yavaşça söner).
// Besleme: halkaya düşen/atılan dal-odun tüketilir (alev parlaması + çıtırtı); elde odunla [E] de atar. Sönmüş ateş: odunla [E basılı tut] ~2 sn.
// Işık çevresi (seviyeyle ölçeklenir) hortlakları dondurur (LightSource küre); yanında durmak ısıtır (IsWarming, soğuk çubuğu M4).
// Dal/odun doğurma da burada: gece başında FirewoodSpots'a birkaç dal (yavaşça yenilenir, üst üste doğmaz) + kulübe yanında küçük odun yığını.
using System.Collections.Generic;
using Fener.Audio;
using Fener.Core;
using Fener.Items;
using Fener.Player;
using Fener.Visual;
using Unity.Netcode;
using UnityEngine;

namespace Fener.Gameplay
{
    public class Campfire : NetworkBehaviour, IInteractable
    {
        public static Campfire Instance { get; private set; }

        [Header("Yakıt")]
        [Tooltip("Dolu ateşin bakımsız sönme süresi (sn)")]
        [SerializeField] float burnSecondsFromFull = 330f;
        [Tooltip("Sönmüş ateşi yakınca en az bu seviye")]
        [SerializeField] float relightMinLevel = 0.2f;
        [Tooltip("Sönmüş ateşi yakma: [E] basılı tutma süresi (sn)")]
        [SerializeField] float relightHoldSeconds = 2f;
        [Tooltip("Bu seviyenin altı 'sönüyor' sayılır (görev notu / bildirim)")]
        [SerializeField] float lowLevel = 0.25f;

        [Header("Işık / ısı")]
        [Tooltip("Işık (hortlak dondurma + ısınma) yarıçapı: seviye ~0 → x, 1 → y (m)")]
        [SerializeField] Vector2 radiusRange = new Vector2(2.5f, 5.5f);
        [Tooltip("Tüketim bölgesi: halka merkezinden yatay yarıçap (m)")]
        [SerializeField] float consumeRadius = 1.0f;

        [Header("Görsel (builder bağlar)")]
        [SerializeField] Transform flames;
        [SerializeField] GameObject embers;
        [SerializeField] Light fireLight;
        [SerializeField] Flicker flicker;
        [SerializeField] Transform dropPoint;
        [SerializeField] LightSource lightSource;

        [Header("Dal / odun doğurma")]
        [Tooltip("Gece boyunca adada aynı anda en fazla bu kadar dal (doğurulan)")]
        [SerializeField] int branchTarget = 6;
        [Tooltip("Eksik dal yenileme aralığı (sn)")]
        [SerializeField] float branchRespawnSeconds = 55f;
        [Tooltip("Kulübe yanı odun yığını (adet)")]
        [SerializeField] int logPile = 4;
        [Tooltip("Yığında 2'den az odun kalınca bir odun ekleme aralığı (sn)")]
        [SerializeField] float logRefillSeconds = 210f;

        /// <summary>Kulübenin batı duvarı dışı: küçük odun yığını.</summary>
        public static Vector3 LogPilePos => new Vector3(-5.7f, IslandShape.MeshHeight(-5.7f, -71.8f), -71.8f);

        readonly NetworkVariable<float> m_Level = new NetworkVariable<float>(1f);
        float m_ServerLevel = 1f;
        float m_SyncTimer;
        bool m_LowWarned;          // bu oturumda "sönüyor" bildirimi verildi mi
        float m_VisLevel = -1f;
        float m_Flare;
        float m_BaseIntensity = -1f, m_BaseRange = 10f;
        SoundHandle m_Loop;
        ParticleSystem[] m_Particles;

        readonly List<Firewood> m_Tmp = new List<Firewood>();
        readonly List<NetworkObject> m_Spawned = new List<NetworkObject>();
        float m_BranchTimer, m_LogTimer;
        System.Random m_Rng = new System.Random(7);

        // ---------------------------------------------------------------- genel API
        /// <summary>Ateş seviyesi 0..1 (herkeste, ağdan).</summary>
        public float Level => IsSpawned ? m_Level.Value : m_ServerLevel;
        public bool IsLit => Level > 0.0001f;
        public bool IsLow => Level < lowLevel;
        /// <summary>Şu anki ışık/ısınma yarıçapı (m). Sönükken 0.</summary>
        public float Radius => IsLit ? Mathf.Lerp(radiusRange.x, radiusRange.y, Level) : 0f;
        public Vector3 Center => dropPoint != null ? dropPoint.position : transform.position;
        public float BurnSecondsFromFull => burnSecondsFromFull;

        /// <summary>Nokta yanan kamp ateşinin ısısında mı? (M4 soğuk çubuğu için; ateş yoksa false)</summary>
        public static bool IsWarming(Vector3 pos)
        {
            var c = Instance;
            if (c == null || !c.IsLit) return false;
            Vector3 d = pos - c.Center; d.y = 0f;
            return d.magnitude <= c.Radius && Mathf.Abs(pos.y - c.Center.y) < 3f;
        }

        void Awake()
        {
            Instance = this;
            if (fireLight != null) { m_BaseIntensity = fireLight.intensity; m_BaseRange = fireLight.range; }
            m_Particles = flames != null ? flames.GetComponentsInChildren<ParticleSystem>(true) : new ParticleSystem[0];
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnNightEndedServer += HandleNightEnded;
                NightManager.OnHubStartedServer += HandleHub;
                SetLevelServer(1f, true);
            }
            m_VisLevel = -1f;
            ApplyVisuals(0f);
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnNightEndedServer -= HandleNightEnded;
            NightManager.OnHubStartedServer -= HandleHub;
            if (m_Loop.IsValid) m_Loop.Stop(0.2f);
            m_Loop = SoundHandle.None;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: ateşi söndür (yağmur/fırtına — M4).</summary>
        public void Extinguish()
        {
            if (!IsServer) return;
            SetLevelServer(0f, true);
        }

        /// <summary>[M4] SUNUCU: ateşi biraz söndür (yağmur). Söndüyse true.</summary>
        public bool DrainServer(float amount)
        {
            if (!IsServer || amount <= 0f || !IsLit) return false;
            SetLevelServer(m_ServerLevel - amount, false);
            return m_ServerLevel <= 0.0001f;
        }

        /// <summary>SUNUCU: seviyeyi doğrudan ayarla (test).</summary>
        public void DebugSetLevelServer(float level) { if (IsServer) SetLevelServer(level, true); }

        /// <summary>SUNUCU: ateşe yakıt ekle (relight=true ise sönmüş ateşi de yakar). Eklenen miktarı döndürür.</summary>
        public float AddFuelServer(float amount, bool relight)
        {
            if (!IsServer || amount <= 0f) return 0f;
            if (!IsLit && !relight) return 0f;
            float before = m_ServerLevel;
            float lvl = Mathf.Clamp01(before + amount);
            if (before <= 0.0001f) lvl = Mathf.Max(lvl, relightMinLevel);
            SetLevelServer(lvl, true);
            FeedFxRpc(before <= 0.0001f);
            Sfx.PlayNet("fire_feed", Center);
            return lvl - before;
        }

        void SetLevelServer(float v, bool push)
        {
            m_ServerLevel = Mathf.Clamp01(v);
            if (push || Mathf.Abs(m_Level.Value - m_ServerLevel) > 0.01f) { m_Level.Value = m_ServerLevel; m_SyncTimer = 1f; }
        }

        void HandleNightStarted()
        {
            SetLevelServer(1f, true);
            m_Rng = new System.Random(NightManager.Instance != null ? NightManager.Instance.NightSeed ^ 0x5A17 : 7);
            SpawnInitialWoodServer();
        }

        void HandleNightEnded(bool success) { CleanupWoodServer(); }
        void HandleHub() { SetLevelServer(1f, true); }

        bool Consume(Firewood w, bool relight)
        {
            if (w == null || w.Grabbable == null || !w.Grabbable.IsSpawned) return false;
            float fuel = w.Fuel;
            w.Grabbable.ReleaseAllServer();
            var no = w.Grabbable.NetworkObject;
            m_Spawned.Remove(no);
            try { no.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Kamp ateşi odun despawn: " + e.Message); }
            AddFuelServer(fuel, relight);
            Debug.Log($"[FENER] Kamp ateşi beslendi: {(w.IsLog ? "odun" : "dal")} → seviye {m_ServerLevel:F2}");
            return true;
        }

        void Update()
        {
            if (IsSpawned && IsServer) ServerTick(Time.deltaTime);
            ApplyVisuals(Time.deltaTime);
        }

        void ServerTick(float dt)
        {
            var nm = NightManager.Instance;
            bool night = nm != null && nm.IsNight;

            // yanma
            if (night && m_ServerLevel > 0f)
            {
                float lvl = m_ServerLevel - dt / Mathf.Max(10f, burnSecondsFromFull);
                if (lvl <= 0f) { SetLevelServer(0f, true); Debug.Log("[FENER] Kamp ateşi söndü (bakımsız)"); }
                else
                {
                    m_ServerLevel = lvl;
                    m_SyncTimer -= dt;
                    if (m_SyncTimer <= 0f || Mathf.Abs(m_Level.Value - lvl) > 0.02f) { m_Level.Value = lvl; m_SyncTimer = 1f; }
                }
                if (!m_LowWarned && m_ServerLevel < lowLevel)
                {
                    m_LowWarned = true;
                    nm.BroadcastToast(Loc.Pack("toast.campfireLow"), ToastKind.Info);
                }
            }

            // halkaya düşen/atılan odun (yanıyorsa)
            if (IsLit)
            {
                Vector3 c = Center;
                m_Tmp.Clear();
                foreach (var w in Firewood.All)
                {
                    if (w == null || w.Grabbable == null || !w.Grabbable.IsSpawned || w.Grabbable.IsHeld || w.Grabbable.IsExternallyControlled) continue;
                    Vector3 p = w.Grabbable.Body != null ? w.Grabbable.Body.worldCenterOfMass : w.transform.position;
                    Vector3 d = p - c; float dy = d.y; d.y = 0f;
                    if (d.magnitude <= consumeRadius && dy > -0.6f && dy < 1.4f) m_Tmp.Add(w);
                }
                foreach (var w in m_Tmp) Consume(w, false);
            }

            // dal / odun yenileme
            if (night && SpawnDirector.Instance != null && SpawnDirector.Instance.AutoSpawnItems)
            {
                m_BranchTimer -= dt;
                if (m_BranchTimer <= 0f)
                {
                    m_BranchTimer = branchRespawnSeconds;
                    if (CountAlive(false) < branchTarget) SpawnBranchesServer(1);
                }
                m_LogTimer -= dt;
                if (m_LogTimer <= 0f)
                {
                    m_LogTimer = logRefillSeconds;
                    if (LogsNearPile() < 2) SpawnLogServer(LogsNearPile());
                }
            }
        }

        // ---------------------------------------------------------------- dal / odun doğurma (sunucu)
        GameplayPrefabs Prefabs => SpawnDirector.Instance != null ? SpawnDirector.Instance.Prefabs : null;

        void SpawnInitialWoodServer()
        {
            m_BranchTimer = branchRespawnSeconds; m_LogTimer = logRefillSeconds;
            if (SpawnDirector.Instance == null || !SpawnDirector.Instance.AutoSpawnItems) return;
            SpawnBranchesServer(Mathf.Max(0, branchTarget - CountAlive(false)));
            int have = LogsNearPile();
            for (int i = have; i < logPile; i++) SpawnLogServer(i);
        }

        int CountAlive(bool logs)
        {
            int n = 0;
            foreach (var w in Firewood.All) if (w != null && w.IsLog == logs && w.Grabbable != null && w.Grabbable.IsSpawned) n++;
            return n;
        }

        int LogsNearPile()
        {
            int n = 0; Vector3 p = LogPilePos;
            foreach (var w in Firewood.All) if (w != null && w.IsLog && w.Grabbable != null && w.Grabbable.IsSpawned && Vector3.Distance(w.transform.position, p) < 2.2f) n++;
            return n;
        }

        void SpawnBranchesServer(int count)
        {
            var pf = Prefabs; if (pf == null || pf.branch == null || count <= 0) return;
            var spots = new List<Vector3>(StationAnchors.FirewoodSpots);
            for (int i = spots.Count - 1; i > 0; i--) { int j = m_Rng.Next(0, i + 1); var t = spots[i]; spots[i] = spots[j]; spots[j] = t; }
            int made = 0;
            foreach (var s in spots)
            {
                if (made >= count) break;
                if (SpawnDirector.ItemNear(s)) continue; // üst üste doğmaz
                Track(SpawnDirector.SpawnNetworkPrefab(pf.branch, s + Vector3.up * 0.25f, Quaternion.Euler(0f, (float)m_Rng.NextDouble() * 360f, 0f)));
                made++;
            }
        }

        void SpawnLogServer(int slot)
        {
            var pf = Prefabs; if (pf == null || pf.firewoodLog == null) return;
            // yan yana yatan odunlar (uzun eksen X), yığın dolarsa ikinci sıra üstte
            for (int k = 0; k < 8; k++)
            {
                int s = (slot + k) % 8;
                Vector3 p = LogPilePos + new Vector3(0f, 0.16f + (s / 4) * 0.24f, -0.45f + (s % 4) * 0.3f);
                if (s < 4 && SpawnDirector.ItemNear(p - Vector3.up * 0.16f)) continue;
                Track(SpawnDirector.SpawnNetworkPrefab(pf.firewoodLog, p, Quaternion.identity));
                return;
            }
        }

        void Track(NetworkObject no) { if (no != null) m_Spawned.Add(no); }

        /// <summary>SUNUCU: gece sonunda yerdeki tüm dal/odunları sil.</summary>
        public void CleanupWoodServer()
        {
            if (!IsServer) return;
            var list = new List<NetworkObject>();
            foreach (var w in Firewood.All) if (w != null && w.Grabbable != null && w.Grabbable.IsSpawned) list.Add(w.Grabbable.NetworkObject);
            foreach (var no in m_Spawned) if (no != null && no.IsSpawned && !list.Contains(no)) list.Add(no);
            m_Spawned.Clear();
            foreach (var no in list)
            {
                var g = no.GetComponent<Grabbable>(); if (g != null) g.ReleaseAllServer();
                try { no.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Odun despawn: " + e.Message); }
            }
        }

        // ---------------------------------------------------------------- görsel (herkeste)
        /// <summary>[DEMO CİLA] Ateşe dal/odun atıldı (herkeste; ilk gece rehberi dinler).</summary>
        public static event System.Action OnFed;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetFedEvent() => OnFed = null;

        [Rpc(SendTo.ClientsAndHost)]
        void FeedFxRpc(bool relit)
        {
            try { OnFed?.Invoke(); } catch (System.Exception e) { Debug.LogException(e); }
            m_Flare = 1f;
            foreach (var ps in m_Particles) if (ps != null && ps.gameObject.activeInHierarchy) ps.Emit(relit ? 6 : 10);
        }

        void ApplyVisuals(float dt)
        {
            float target = Level;
            m_VisLevel = m_VisLevel < 0f ? target : Mathf.MoveTowards(m_VisLevel, target, dt * 0.8f);
            if (target <= 0.0001f) m_VisLevel = 0f;
            m_Flare = Mathf.MoveTowards(m_Flare, 0f, dt / 1.2f);
            bool lit = m_VisLevel > 0.0001f;

            if (flames != null)
            {
                if (flames.gameObject.activeSelf != lit) flames.gameObject.SetActive(lit);
                // 0.6 küçük / 1 normal (~%45) / 1.5 büyük (dolu); besleme anında kısa parlama
                float s = Mathf.Lerp(0.6f, 1.5f, m_VisLevel) * (1f + 0.3f * m_Flare);
                flames.localScale = Vector3.one * s;
            }
            if (embers != null && embers.activeSelf != lit) embers.SetActive(lit);
            if (fireLight != null && m_BaseIntensity >= 0f)
            {
                float k = Mathf.Lerp(0.45f, 1.3f, m_VisLevel) * (1f + 0.6f * m_Flare);
                if (flicker != null) flicker.BaseIntensity = m_BaseIntensity * k; else fireLight.intensity = m_BaseIntensity * k;
                fireLight.range = m_BaseRange * Mathf.Lerp(0.6f, 1.1f, m_VisLevel);
            }
            if (lightSource != null)
            {
                lightSource.IsOn = IsLit;
                lightSource.range = Mathf.Max(0.5f, Radius);
            }

            // çıtırtı döngüsü
            if (lit && !m_Loop.IsValid) m_Loop = AudioManager.PlayAttached("amb_stove_crackle", flames != null ? flames : transform, true, 0f);
            if (m_Loop.IsValid)
            {
                if (!lit) { m_Loop.Stop(0.5f); m_Loop = SoundHandle.None; }
                else AudioManager.SetHandleVolume(m_Loop, Mathf.Lerp(0.35f, 1f, m_VisLevel));
            }
        }

        // ---------------------------------------------------------------- IInteractable
        static Firewood HeldWood(PlayerController p)
        {
            if (p == null || p.Carry == null) return null;
            var g = p.Carry.HeldItem;
            return g != null ? g.GetComponent<Firewood>() : null;
        }

        public string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || viewer.IsGhost) return "";
            var w = HeldWood(viewer);
            if (w != null)
                return IsLit ? Loc.F("fire.feed", w.Grabbable.LocalizedName) : Loc.T("p.holdE") + " " + Loc.T("fire.relight");
            return IsLit ? Loc.F("fire.name", Mathf.RoundToInt(Level * 100f)) : Loc.T("fire.out");
        }

        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && HeldWood(viewer) != null;

        public float HoldDuration => IsLit ? 0f : relightHoldSeconds;

        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer) return;
            var p = PlayerController.Get(clientId);
            var w = HeldWood(p);
            if (w == null) return;
            if (Vector3.Distance(p.transform.position, Center) > 5f) return;
            if (p.Carry != null) p.Carry.ReleaseServer(Vector3.zero);
            Consume(w, true);
        }
    }
}
