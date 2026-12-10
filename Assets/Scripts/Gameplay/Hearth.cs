// [M4] Şömine (kulübedeki demir soba + taş ocak yeri, StationAnchors.Hearth*). GDD Gece 3: şömine ODUN ister.
// Sunucu yetkili yakıt seviyesi 0..1 (Campfire modeli): yalnız GECE yanar; hub'da (kulübe evresi) dolu ve sabit, gece başında nightStartLevel.
// Besleme: elde dal/odunla şömineye bak [E] (sönmüşse [E basılı tut] → yakar) ya da odunu soba kapağının önüne bırak/at → tüketilir.
// Yanarken ısı kaynağı (WarmthSources: HearthWarmCenter çevresi HearthWarmRadius) — kulübe sobasının "hep sıcak" yerleşik kaydı kapatılır.
// Görünüş (herkes): soba ateş camı (FireGlow), soba ışığı (Fire) + kulübe StoveGlow ışığı seviyeyle, baca dumanı, kulübe ses bölgesindeki
// soba çıtırtısı (AudioZone.ExtraScale). Sönükken hepsi kapalı.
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
    public class Hearth : NetworkBehaviour, IInteractable
    {
        public static Hearth Instance { get; private set; }

        [Header("Yakıt")]
        [Tooltip("Dolu şöminenin bakımsız sönme süresi (sn)")]
        [SerializeField] float burnSecondsFromFull = 420f;
        [Tooltip("Gece başında seviye (ilk gece bir süre yanar, sonra odun ister)")]
        [Range(0f, 1f)] [SerializeField] float nightStartLevel = 0.5f;
        [Tooltip("Fırtınalı gece başında seviye")]
        [Range(0f, 1f)] [SerializeField] float stormNightStartLevel = 0.3f;
        [Tooltip("Sönmüşü yakınca en az bu seviye")]
        [SerializeField] float relightMinLevel = 0.2f;
        [Tooltip("Sönmüşü yakma: [E] basılı tutma (sn)")]
        [SerializeField] float relightHoldSeconds = 1.5f;
        [Tooltip("Bu seviyenin altı 'sönüyor' (fırtınalı gecede bir kez bildirim)")]
        [SerializeField] float lowLevel = 0.2f;
        [Tooltip("Atılan odunun tüketildiği yarıçap (soba kapağı önü, yatay m)")]
        [SerializeField] float consumeRadius = 0.75f;

        [Header("Isı")]
        [Tooltip("Isınma yarıçapı (m, HearthWarmCenter çevresi)")]
        [SerializeField] float warmRadius = StationAnchors.HearthWarmRadius;

        [Header("Görsel (sahne kurucu bağlar; boşsa adından aranır)")]
        [SerializeField] GameObject fireGlow;
        [SerializeField] Light fireLight;
        [SerializeField] Light roomGlow;
        [SerializeField] ParticleSystem chimneySmoke;

        readonly NetworkVariable<float> m_Level = new NetworkVariable<float>(1f);
        float m_ServerLevel = 1f, m_SyncTimer;
        bool m_LowWarned, m_OutWarned;
        float m_VisLevel = -1f, m_Flare;
        float m_FireBase = -1f, m_RoomBase = -1f;
        Flicker m_FireFlicker, m_RoomFlicker;
        AudioZone m_Zone;
        WarmthSources.Query m_Warm;
        readonly List<Firewood> m_Tmp = new List<Firewood>();

        public float Level => IsSpawned ? m_Level.Value : m_ServerLevel;
        public bool IsLit => Level > 0.0001f;
        public bool IsLow => Level < lowLevel;
        public Vector3 Firebox => StationAnchors.HearthFirebox;
        public Vector3 WarmCenter => StationAnchors.HearthWarmCenter;
        public float WarmRadius => warmRadius;

        /// <summary>Nokta yanan şöminenin ısısında mı?</summary>
        public static bool IsWarming(Vector3 pos)
        {
            var h = Instance;
            if (h == null || !h.IsLit) return false;
            Vector3 d = pos - h.WarmCenter; float dy = d.y; d.y = 0f;
            return d.sqrMagnitude <= h.warmRadius * h.warmRadius && Mathf.Abs(dy) < 2.5f;
        }

        void Awake()
        {
            Instance = this;
            BindSceneArt();
            if (fireLight != null) { m_FireBase = fireLight.intensity; m_FireFlicker = fireLight.GetComponent<Flicker>(); }
            if (roomGlow != null) { m_RoomBase = roomGlow.intensity; m_RoomFlicker = roomGlow.GetComponent<Flicker>(); }
        }

        /// <summary>Sahne kurucu bağlamadıysa kulübe sanatını adından bulur.</summary>
        void BindSceneArt()
        {
            if (fireGlow != null && fireLight != null && roomGlow != null) return;
            var stove = GameObject.Find("Props/CabinInterior/Stove");
            if (stove != null)
            {
                if (fireGlow == null) { var t = stove.transform.Find("FireGlow"); if (t != null) fireGlow = t.gameObject; }
                if (fireLight == null) { var t = stove.transform.Find("Fire"); if (t != null) fireLight = t.GetComponent<Light>(); }
            }
            var cabin = GameObject.Find("Buildings/Cabin");
            if (cabin != null)
            {
                if (roomGlow == null) { var t = cabin.transform.Find("StoveGlow"); if (t != null) roomGlow = t.GetComponent<Light>(); }
                if (chimneySmoke == null) { var t = cabin.transform.Find("ChimneySmoke"); if (t != null) chimneySmoke = t.GetComponentInChildren<ParticleSystem>(true); }
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            WarmthSources.IncludeCabinStove = false; // soba artık şömineye bağlı (sönükse ısıtmaz)
            m_Warm = IsWarming;
            WarmthSources.Register(m_Warm);
            if (IsServer)
            {
                NightManager.OnNightStartedServer += HandleNightStarted;
                NightManager.OnHubStartedServer += HandleHub;
                NightManager.OnRunResetServer += HandleHub;
                SetLevelServer(1f, true);
            }
            m_VisLevel = -1f;
            ApplyVisuals(0f);
        }

        public override void OnNetworkDespawn()
        {
            NightManager.OnNightStartedServer -= HandleNightStarted;
            NightManager.OnHubStartedServer -= HandleHub;
            NightManager.OnRunResetServer -= HandleHub;
            WarmthSources.Unregister(m_Warm);
            WarmthSources.IncludeCabinStove = true;
            if (m_Zone != null) m_Zone.ExtraScale = 1f;
        }

        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        // ---------------------------------------------------------------- sunucu
        /// <summary>SUNUCU: yakıt ekle (relight=true ise sönmüşü de yakar). Eklenen miktar.</summary>
        public float AddFuelServer(float amount, bool relight)
        {
            if (!IsServer || amount <= 0f) return 0f;
            if (!IsLit && !relight) return 0f;
            float before = m_ServerLevel;
            float lvl = Mathf.Clamp01(before + amount);
            if (before <= 0.0001f) lvl = Mathf.Max(lvl, relightMinLevel);
            SetLevelServer(lvl, true);
            if (lvl >= lowLevel) m_LowWarned = false;
            m_OutWarned = false;
            FeedFxRpc();
            Sfx.PlayNet("fire_feed", Firebox);
            return lvl - before;
        }

        /// <summary>SUNUCU: söndür (olay/test).</summary>
        public void ExtinguishServer() { if (IsServer) SetLevelServer(0f, true); }
        /// <summary>SUNUCU: seviye (test).</summary>
        public void DebugSetLevelServer(float v) { if (IsServer) SetLevelServer(v, true); }

        void SetLevelServer(float v, bool push)
        {
            m_ServerLevel = Mathf.Clamp01(v);
            if (push || Mathf.Abs(m_Level.Value - m_ServerLevel) > 0.01f) { m_Level.Value = m_ServerLevel; m_SyncTimer = 1f; }
        }

        void HandleNightStarted()
        {
            var nm = NightManager.Instance;
            bool storm = StormManager.IsStormy || (nm != null && nm.NightIndex == 2); // fırtına kararı aynı olayda verilebilir (sıra belirsiz)
            SetLevelServer(storm ? stormNightStartLevel : nightStartLevel, true);
            m_LowWarned = false; m_OutWarned = false;
        }

        void HandleHub() { SetLevelServer(1f, true); m_LowWarned = false; m_OutWarned = false; }

        bool Consume(Firewood w, bool relight)
        {
            if (w == null || w.Grabbable == null || !w.Grabbable.IsSpawned) return false;
            float fuel = w.Fuel;
            w.Grabbable.ReleaseAllServer();
            try { w.Grabbable.NetworkObject.Despawn(true); } catch (System.Exception e) { Debug.LogWarning("[FENER] Şömine odun despawn: " + e.Message); }
            AddFuelServer(fuel, relight);
            Debug.Log($"[FENER] Şömine beslendi: {(w.IsLog ? "odun" : "dal")} → seviye {m_ServerLevel:F2}");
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
            if (night && m_ServerLevel > 0f)
            {
                float lvl = m_ServerLevel - dt / Mathf.Max(10f, burnSecondsFromFull);
                if (lvl <= 0f)
                {
                    SetLevelServer(0f, true);
                    Debug.Log("[FENER] Şömine söndü (bakımsız)");
                    if (!m_OutWarned) { m_OutWarned = true; nm.BroadcastToast(Loc.Pack("hearth.out.toast"), ToastKind.Warning); }
                }
                else
                {
                    m_ServerLevel = lvl;
                    m_SyncTimer -= dt;
                    if (m_SyncTimer <= 0f || Mathf.Abs(m_Level.Value - lvl) > 0.02f) { m_Level.Value = lvl; m_SyncTimer = 1f; }
                }
                if (!m_LowWarned && m_ServerLevel > 0f && m_ServerLevel < lowLevel && StormManager.IsStormy)
                {
                    m_LowWarned = true;
                    nm.BroadcastToast(Loc.Pack("hearth.low"), ToastKind.Info);
                }
            }

            // soba kapağının önüne bırakılan/atılan odun (sönükken de yakar: soba içine konmuş sayılır)
            Vector3 c = Firebox;
            m_Tmp.Clear();
            foreach (var w in Firewood.All)
            {
                if (w == null || w.Grabbable == null || !w.Grabbable.IsSpawned || w.Grabbable.IsHeld || w.Grabbable.IsExternallyControlled) continue;
                Vector3 p = w.Grabbable.Body != null ? w.Grabbable.Body.worldCenterOfMass : w.transform.position;
                Vector3 d = p - c; float dy = d.y; d.y = 0f;
                if (d.magnitude <= consumeRadius && dy > -0.7f && dy < 0.9f) m_Tmp.Add(w);
            }
            foreach (var w in m_Tmp) Consume(w, true);
        }

        // ---------------------------------------------------------------- görsel (herkes)
        [Rpc(SendTo.ClientsAndHost)]
        void FeedFxRpc()
        {
            m_Flare = 1f;
            if (chimneySmoke != null && chimneySmoke.gameObject.activeInHierarchy) chimneySmoke.Emit(4);
        }

        void ApplyVisuals(float dt)
        {
            float target = Level;
            m_VisLevel = m_VisLevel < 0f ? target : Mathf.MoveTowards(m_VisLevel, target, dt * 0.8f);
            if (target <= 0.0001f) m_VisLevel = 0f;
            m_Flare = Mathf.MoveTowards(m_Flare, 0f, dt / 1.2f);
            bool lit = m_VisLevel > 0.0001f;

            if (fireGlow != null && fireGlow.activeSelf != lit) fireGlow.SetActive(lit);
            ApplyLight(fireLight, m_FireFlicker, m_FireBase, lit, Mathf.Lerp(0.45f, 1.25f, m_VisLevel) * (1f + 0.6f * m_Flare));
            ApplyLight(roomGlow, m_RoomFlicker, m_RoomBase, lit, Mathf.Lerp(0.35f, 1.15f, m_VisLevel) * (1f + 0.4f * m_Flare));
            if (chimneySmoke != null)
            {
                var em = chimneySmoke.emission;
                if (em.enabled != lit) em.enabled = lit;
            }
            if (m_Zone == null) m_Zone = FindCabinZone();
            if (m_Zone != null) m_Zone.ExtraScale = lit ? Mathf.Lerp(0.45f, 1.15f, m_VisLevel) : 0f;
        }

        static void ApplyLight(Light l, Flicker f, float baseI, bool lit, float k)
        {
            if (l == null || baseI < 0f) return;
            if (l.enabled != lit) l.enabled = lit;
            if (!lit) return;
            if (f != null) f.BaseIntensity = baseI * k; else l.intensity = baseI * k;
        }

        float m_ZoneSearch;
        AudioZone FindCabinZone()
        {
            m_ZoneSearch -= Time.deltaTime;
            if (m_ZoneSearch > 0f) return null;
            m_ZoneSearch = 2f;
            Vector3 p = WarmCenter;
            foreach (var z in AudioZone.All)
                if (z != null && z.ExtraLayerId == "amb_stove_crackle" && z.Contains(p)) return z;
            return null;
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
                return IsLit ? Loc.F("hearth.feed", w.Grabbable.LocalizedName) : Loc.T("p.holdE") + " " + Loc.T("hearth.relight");
            return IsLit ? Loc.F("hearth.name", Mathf.RoundToInt(Level * 100f)) : Loc.T("hearth.out");
        }

        public bool CanInteract(PlayerController viewer) => viewer != null && !viewer.IsGhost && HeldWood(viewer) != null;

        public float HoldDuration => IsLit ? 0f : relightHoldSeconds;

        public void OnInteractServer(ulong clientId)
        {
            if (!IsServer) return;
            var p = PlayerController.Get(clientId);
            var w = HeldWood(p);
            if (w == null) return;
            if (Vector3.Distance(p.transform.position, Firebox) > 4f) return;
            if (p.Carry != null) p.Carry.ReleaseServer(Vector3.zero);
            Consume(w, true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance = null; }
    }
}
