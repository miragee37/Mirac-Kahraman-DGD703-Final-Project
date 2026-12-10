// Taşınabilir fizik eşyası (GDD 8): sunucu sahipli Rigidbody; tutan oyuncular "tutma hedefi" yollar, sunucu yay-sönüm kuvveti uygular.
// İki kişilik ağır eşya (requiresTwo): iki kişi kaldırır; başka bekçi varken tek kişi yerde sürükler; [SOLO] yardımcı yoksa tek kişi yavaş kaldırır. Çarpma sesi, OnImpact olayı, oyuncuyu devirme.
using System;
using System.Collections.Generic;
using Fener.Core;
using Fener.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace Fener.Items
{
    public enum ItemMaterial { Wood, Metal, Glass, Ceramic, Stone, Soft, Flesh }

    /// <summary>Etkileşim ipucuna ek bilgi ekleyen bileşenler (ör. "(45$)", "(Yakıt: 25)").</summary>
    public interface IItemDescriber
    {
        string DescribeForPrompt();
    }

    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class Grabbable : NetworkBehaviour
    {
        static readonly List<Grabbable> s_All = new List<Grabbable>();
        /// <summary>Doğmuş tüm taşınabilir eşyalar.</summary>
        public static IReadOnlyList<Grabbable> All => s_All;

        /// <summary>Sunucuda: yerçekimi çarpanı (Düşük Yerçekimi değiştiricisi → 0.5). Tüm eşyalara uygulanır.</summary>
        public static float GravityMultiplier = 1f;

        /// <summary>SUNUCU: (eşya, clientId) tutuldu / bırakıldı.</summary>
        public static event Action<Grabbable, ulong> OnGrabbedServer;
        public static event Action<Grabbable, ulong> OnReleasedServer;

        [Header("Eşya")]
        [Tooltip("İpucunda görünen Türkçe ad (ör. \"Porselen Vazo\")")]
        [SerializeField] string displayName = "Eşya";
        [Tooltip("Kütle (kg). Rigidbody.mass bu değere ayarlanır. ≥40 ise otomatik 2 kişilik.")]
        [SerializeField] float mass = 2f;
        [Tooltip("İki kişi gerekli mi? (tek kişi sadece yerde sürükler)")]
        [SerializeField] bool requiresTwo = false;
        [Tooltip("Kütle ağır eşik değerini (GameBalance.heavyMassThreshold) geçerse otomatik iki kişilik yap")]
        [SerializeField] bool autoRequiresTwoByMass = true;
        [Tooltip("Tutma mesafesi (m). 0 = GameBalance varsayılanı")]
        [SerializeField] float holdDistance = 0f;
        [Tooltip("Küçük eşya mı? (martılar sadece küçük eşyaları kapar). Kütle ≤ 3 ise otomatik.")]
        [SerializeField] bool isSmall = false;
        [Tooltip("Fırlatılabilir mi?")]
        [SerializeField] bool canBeThrown = true;

        [Header("Çarpma")]
        [Tooltip("Malzeme: çarpma sesini belirler")]
        [SerializeField] ItemMaterial material = ItemMaterial.Wood;
        [Tooltip("Boş değilse malzeme yerine bu ses id'si çalınır")]
        [SerializeField] string impactSoundOverride = "";
        [Tooltip("Çarpma sesi için en düşük hız (m/sn)")]
        [SerializeField] float impactSoundMinSpeed = 1.6f;
        [Tooltip("Hızlı çarptığı oyuncuyu yere serer")]
        [SerializeField] bool knocksDownPlayers = true;

        NetworkList<ulong> m_Holders;
        Rigidbody m_Body;
        Collider[] m_Colliders;
        NetworkTransform m_NetTransform;

        // [SPRINT-TAŞIMA] vel: tutanın hızı (sahip yollar). Yay hedefi bu hızla ileri kestirilir ve sönüm bu hıza göre yapılır;
        // eskiden sönüm sıfır hıza çekiyordu → koşarken eşya v·(sönüm/yay) ≈ 0.75 m geride kalıyor, ağır eşyada ivme sınırına takılıp düşüyordu.
        struct HoldTarget { public Vector3 point; public float yaw; public float time; public Vector3 vel; }
        readonly Dictionary<ulong, HoldTarget> m_Targets = new Dictionary<ulong, HoldTarget>();
        readonly Dictionary<ulong, float> m_FarTime = new Dictionary<ulong, float>();
        readonly List<ulong> m_TmpIds = new List<ulong>();
        float m_LastImpactSoundTime;
        Vector3 m_LastVelocity;
        /// <summary>[LEFTOVERS] SUNUCU: son FixedUpdate'teki kendi hızı (çarpma öncesi) ve son ışınlanma/doğma zamanı (hasar muafiyeti).</summary>
        public Vector3 PreImpactVelocity => m_LastVelocity;
        public float LastSettleResetTime { get; private set; } = -100f;
        /// <summary>[BLOK1] SUNUCU: ışınlanmadan (deniz kurtarma vb.) sonra eşya bir kez durdu mu (durana kadar çarpma hasarı yok).</summary>
        public bool SettledSinceReset { get; private set; } = true;
        /// <summary>[BLOK1] SUNUCU: son çevresel itme (dalga, omuz) zamanı — sonraki birkaç sn yalnız sert çarpma hasar verir.</summary>
        public float LastEnvPushTime { get; private set; } = -100f;
        public void MarkEnvPushServer() => LastEnvPushTime = Time.time;
        /// <summary>[BLOK1] SUNUCU: son oyuncu teması (tutma/bırakma/vurma/araba). Uzun süre dokunulmamış eşya yalnız çok sert çarpmada değer kaybeder.</summary>
        public float LastHandledTime { get; private set; } = -100f;
        public void MarkHandledServer() => LastHandledTime = Time.time;
        /// <summary>[v0.10.1] SUNUCU: ağda doğma zamanı (doğduktan sonra hiç dokunulmadıysa LastHandledTime bundan küçüktür).</summary>
        public float SpawnedAtTime { get; private set; } = -100f;
        float m_ExternalLockUntil;
        bool m_ExternalKinematic;

        // ---------------------------------------------------------------- [CEP] küçük eşya envanteri
        /// <summary>Cepte değil.</summary>
        public const ulong NoPocket = ulong.MaxValue;
        // Cepteki eşya ağda DOĞMUŞ kalır (referanslar/kimlik bozulmaz) ama gizli + çarpışmasız + kinematiktir; Grabbable.All'dan çıkar.
        readonly NetworkVariable<ulong> m_PocketOwner = new NetworkVariable<ulong>(NoPocket);
        Renderer[] m_Renderers; bool[] m_RendererOn; bool[] m_ColliderOn; Light[] m_Lights; bool[] m_LightOn;
        bool m_AppliedPocket;
        float m_PocketFollowTimer, m_PocketOrphanTime;
        Vector3 m_PocketLastOwnerPos;
        int m_PocketKind = -1;
        /// <summary>[CEP] Bir oyuncunun envanterinde (gizli) mi?</summary>
        public bool IsPocketed => IsSpawned && m_PocketOwner.Value != NoPocket;
        public ulong PocketOwnerClientId => m_PocketOwner.Value;
        /// <summary>[CEP] Tek kişilik küçük eşya mı (yakıt bidonu, dal/odun, ≤10 kg değerli eşya, sandık anahtarı)? Envantere girer.</summary>
        public bool IsPocketable
        {
            get
            {
                if (m_PocketKind < 0)
                {
                    bool kind = GetComponent<FuelContainer>() != null || GetComponent<Firewood>() != null || GetComponent<ValuableItem>() != null || displayName == "Sandık Anahtarı";
                    m_PocketKind = kind && GetComponent<StationPartItem>() == null ? 1 : 0;
                }
                return m_PocketKind == 1 && !RequiresTwo && Mass <= 10f;
            }
        }
        /// <summary>[CEP] Aynı türden eşyalar aynı yuvada yığılır (prefab'daki Türkçe ad).</summary>
        public string PocketKey => displayName;

        // ---------------------------------------------------------------- genel özellikler
        public string DisplayName { get => displayName; set => displayName = value; }
        /// <summary>[POLISH] Seçili dildeki ad (prefab'daki Türkçe ad tabloda çevrilir).</summary>
        public string LocalizedName => Loc.Name(displayName);
        public Rigidbody Body => m_Body;
        public float Mass => m_Body != null ? m_Body.mass : mass;
        public bool RequiresTwo => requiresTwo || (autoRequiresTwoByMass && Mass >= GameBalance.Current.heavyMassThreshold);
        public int MaxHolders => RequiresTwo ? 2 : 1;
        public bool IsSmall => isSmall || Mass <= 3f;
        public bool CanBeThrown => canBeThrown;
        public ItemMaterial Material => material;
        public float HoldDistance => holdDistance > 0f ? holdDistance : GameBalance.Current.carryHoldDistance;
        float m_ApproxRadius = -1f;
        /// <summary>[B05-3] Eşyanın kabaca yarıçapı (collider sınırlarından, bir kez ölçülür). Büyük eşyalar görüşü kapatmasın diye tutuş ofsetinde kullanılır.</summary>
        public float ApproxRadius
        {
            get
            {
                if (m_ApproxRadius >= 0f) return m_ApproxRadius;
                var cols = GetComponentsInChildren<Collider>();
                bool any = false; Bounds b = default;
                foreach (var c in cols) { if (c == null || c.isTrigger || !c.enabled) continue; if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
                m_ApproxRadius = any ? b.extents.magnitude : 0.25f;
                return m_ApproxRadius;
            }
        }
        public int HolderCount => m_Holders != null && IsSpawned ? m_Holders.Count : 0;
        public bool IsHeld => HolderCount > 0;
        /// <summary>İki kişilik eşya yeterli kişiyle mi tutuluyor? (havada taşınıyor)</summary>
        /// <remarks>[SOLO] Yardım edebilecek başka canlı bekçi yoksa (tek başına oturum / herkes hayalet) tek kişi de kaldırır.</remarks>
        public bool IsLifted => IsHeld && (!RequiresTwo || HolderCount >= 2 || NoHelperAvailable);

        /// <summary>[SOLO] Oturumda yardım edebilecek başka canlı bekçi yok mu? Tüm eşlerde aynı sonuç (oyuncu listesi + IsGhost ağ değişkeni).</summary>
        public static bool NoHelperAvailable
        {
            get
            {
                int n = 0;
                var all = PlayerController.All;
                for (int i = 0; i < all.Count; i++) { var p = all[i]; if (p != null && p.IsSpawned && !p.IsGhost) n++; }
                return n <= 1;
            }
        }
        /// <summary>[SOLO] İki kişilik eşyayı yardımcısız tek kişi havada taşıyor (yavaş, koşu/zıplama/fırlatma yok).</summary>
        public bool IsSoloHeavyLift => RequiresTwo && HolderCount == 1 && NoHelperAvailable;
        /// <summary>[SOLO] İki kişilik eşyayı tek kişi yerde sürüklüyor (başka bekçi var ama tutmuyor).</summary>
        public bool IsDragged => RequiresTwo && HolderCount == 1 && !NoHelperAvailable;
        /// <summary>Son tutan/fırlatan oyuncu (sunucu; istatistik için). ulong.MaxValue = yok.</summary>
        public ulong LastHolderClientId { get; private set; } = ulong.MaxValue;
        public Collider[] Colliders => m_Colliders;

        public ulong GetHolder(int index) => m_Holders[index];
        public bool IsHeldBy(ulong clientId)
        {
            if (m_Holders == null || !IsSpawned) return false;
            for (int i = 0; i < m_Holders.Count; i++) if (m_Holders[i] == clientId) return true;
            return false;
        }
        /// <summary>Tutan oyuncuların listesi (kopya).</summary>
        public List<ulong> Holders
        {
            get
            {
                var l = new List<ulong>();
                if (m_Holders != null && IsSpawned) for (int i = 0; i < m_Holders.Count; i++) l.Add(m_Holders[i]);
                return l;
            }
        }

        /// <summary>SUNUCU: (çarpma hızı, çarpışma). ValuableItem kırılganlık için dinler.</summary>
        public event Action<float, Collision> OnImpact;
        /// <summary>Tüm örneklerde: tutan listesi değişti.</summary>
        public event Action OnHoldersChanged;

        // ---------------------------------------------------------------- yaşam döngüsü
        protected virtual void Awake()
        {
            m_Holders = new NetworkList<ulong>();
            m_Body = GetComponent<Rigidbody>();
            m_Body.mass = Mathf.Max(0.05f, mass);
            m_Colliders = GetComponentsInChildren<Collider>(true);
            m_ColliderOn = new bool[m_Colliders.Length];
            m_Renderers = GetComponentsInChildren<Renderer>(true);
            m_RendererOn = new bool[m_Renderers.Length];
            m_Lights = GetComponentsInChildren<Light>(true);
            m_LightOn = new bool[m_Lights.Length];
            m_NetTransform = GetComponent<NetworkTransform>();
            if (m_NetTransform != null) m_NetTransform.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            if (gameObject.layer == Layers.Default) gameObject.layer = Layers.Item;
        }

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            m_Holders.OnListChanged += HandleListChanged;
            m_PocketOwner.OnValueChanged += HandlePocketChanged;
            if (IsServer)
            {
                // [v0.10.1] doğma = ışınlanma: eşya bir kez durana kadar "yerleşiyor" (gelgit dalgası/enkaz üst üste doğunca itişme hasarı yok)
                LastSettleResetTime = Time.time; SettledSinceReset = false; SpawnedAtTime = Time.time;
                m_Body.isKinematic = m_ExternalKinematic;
                m_Body.interpolation = RigidbodyInterpolation.Interpolate;
                m_Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }
            else
            {
                m_Body.isKinematic = true;
                m_Body.interpolation = RigidbodyInterpolation.None;
            }
            RefreshCollisionIgnores();
            m_AppliedPocket = false; // geç katılan: cepteki eşyayı gizli görsün
            if (IsPocketed) ApplyPocketState();
        }

        /// <summary>[v0.15.5] Tüm istemcilerde: eşya ağdan kalktı (teslim, ateşe atılma, kırılma…). Yerel görsel kopyalar
        /// (HeldItemView eldeki kopya / bırakma geçişi, ItemJuice iniş squash'ı) bunu dinleyip AYNI KAREDE temizlenir.</summary>
        public static event Action<Grabbable> OnAnyDespawned;

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            m_Holders.OnListChanged -= HandleListChanged;
            m_PocketOwner.OnValueChanged -= HandlePocketChanged;
            if (m_AppliedPocket) { m_AppliedPocket = false; SetPocketVisuals(false); }
            if (IsServer) ReleaseAllServer();
            m_Targets.Clear();
            // [v0.15.5] yerleştirme tween'i yarıda kaldıysa (yuva/eşya despawn) durumu sıfırla: çarpışma yoksaymaları geri, takılı m_PlaceT kalmasın
            if (m_PlaceT >= 0f)
            {
                m_PlaceT = -1f; m_PlaceFollow = null; m_PlaceHadFollow = false;
                if (IsServer) { m_ExternalKinematic = false; SetPlaceIgnoresServer(null, false); }
            }
            try { OnAnyDespawned?.Invoke(this); } catch (Exception e) { Debug.LogException(e); }
        }

        public override void OnDestroy()
        {
            s_All.Remove(this);
            base.OnDestroy();
        }

        void HandleListChanged(NetworkListEvent<ulong> e)
        {
            RefreshCollisionIgnores();
            OnHoldersChanged?.Invoke();
            if (HolderCount == 0 && !IsPocketed) Fener.Visual.ItemJuice.TrackRelease(this); // [v0.15.2 JUICE] "tok" iniş (yerel görsel)
        }

        /// <summary>Tutan oyuncularla bu eşya arasındaki çarpışmayı kapatır (kendini kaldırmasın), diğerlerinde açar.</summary>
        public void RefreshCollisionIgnores()
        {
            if (m_Colliders == null) return;
            foreach (var pc in PlayerController.All)
            {
                if (pc == null) continue;
                bool ignore = IsHeldBy(pc.OwnerClientId);
                var pcs = pc.Colliders;
                if (pcs == null) continue;
                foreach (var a in m_Colliders)
                {
                    if (a == null) continue;
                    foreach (var b in pcs) if (b != null) Physics.IgnoreCollision(a, b, ignore);
                }
            }
        }

        // ---------------------------------------------------------------- ipucu
        public bool CanBeGrabbedBy(ulong clientId)
        {
            if (!IsSpawned || m_ExternalKinematic || IsPocketed) return false;
            if (IsHeldBy(clientId)) return false;
            return HolderCount < MaxHolders;
        }

        public virtual string GetPrompt(PlayerController viewer)
        {
            if (viewer == null || !IsSpawned) return "";
            if (IsHeldBy(viewer.OwnerClientId)) return "";
            if (!CanBeGrabbedBy(viewer.OwnerClientId)) return "";
            string extra = "";
            foreach (var d in GetComponents<IItemDescriber>())
            {
                var s = d.DescribeForPrompt();
                if (!string.IsNullOrEmpty(s)) extra += " " + s;
            }
            if (RequiresTwo)
            {
                if (HolderCount > 0) return Loc.F("it.help", LocalizedName, extra);
                return Loc.F(NoHelperAvailable ? "it.carryHeavySolo" : "it.carryHeavy", LocalizedName, extra);
            }
            // [CEP] küçük eşya envantere girer (yer yoksa eskisi gibi elde taşınır)
            if (viewer.Inventory != null && viewer.Inventory.CanPocket(this)) return Loc.F("it.pocket", LocalizedName, extra);
            return Loc.F("it.carry", LocalizedName, extra);
        }

        // ---------------------------------------------------------------- sunucu API
        /// <summary>SUNUCU: PlayerCarry tarafından çağrılır. Başka kod için PlayerCarry.GrabServer kullanın.</summary>
        internal bool AddHolderServer(ulong clientId, Vector3 initialTarget, float yaw)
        {
            if (!IsServer || !CanBeGrabbedBy(clientId)) return false;
            m_Holders.Add(clientId);
            m_Targets[clientId] = new HoldTarget { point = initialTarget, yaw = yaw, time = Time.time };
            m_FarTime[clientId] = 0f;
            LastHolderClientId = clientId;
            m_Body.WakeUp();
            RefreshCollisionIgnores();
            OnGrabbedServer?.Invoke(this, clientId);
            return true;
        }

        /// <summary>SUNUCU: PlayerCarry tarafından çağrılır.</summary>
        internal void RemoveHolderServer(ulong clientId)
        {
            if (!IsServer) return;
            bool had = false;
            for (int i = m_Holders.Count - 1; i >= 0; i--) if (m_Holders[i] == clientId) { m_Holders.RemoveAt(i); had = true; }
            m_Targets.Remove(clientId);
            m_FarTime.Remove(clientId);
            RefreshCollisionIgnores();
            if (had) { LastHandledTime = Time.time; OnReleasedServer?.Invoke(this, clientId); }
        }

        internal void SetHoldTargetServer(ulong clientId, Vector3 point, float yaw, Vector3 holderVelocity = default)
        {
            if (!m_Targets.ContainsKey(clientId)) return;
            m_Targets[clientId] = new HoldTarget { point = point, yaw = yaw, time = Time.time, vel = Vector3.ClampMagnitude(holderVelocity, 20f) };
        }

        /// <summary>SUNUCU: herkes bıraksın (martı kapınca, eşya teslim edilince, despawn'da).</summary>
        public void ReleaseAllServer()
        {
            if (!IsServer || m_Holders == null) return;
            m_TmpIds.Clear();
            for (int i = 0; i < m_Holders.Count; i++) m_TmpIds.Add(m_Holders[i]);
            foreach (var id in m_TmpIds)
            {
                var carry = PlayerCarry.FindByClient(id);
                if (carry != null) carry.ReleaseServer(Vector3.zero);
                else RemoveHolderServer(id);
            }
            if (IsSpawned && m_Holders.Count > 0) m_Holders.Clear();
            m_Targets.Clear();
        }

        /// <summary>SUNUCU: dış kontrol (ör. martı taşıyor). true → kinematik, tutulamaz.</summary>
        public void SetExternalControlServer(bool on)
        {
            if (!IsServer) return;
            if (on) ReleaseAllServer();
            m_ExternalKinematic = on;
            m_Body.isKinematic = on;
            if (!on) m_Body.WakeUp();
        }
        /// <summary>Dış kontrol (martı vb.) ya da [CEP] bir oyuncunun envanterinde: dünyadaki sistemler bu eşyayı yok sayar.</summary>
        public bool IsExternallyControlled => m_ExternalKinematic || IsPocketed;

        // ---------------------------------------------------------------- [CEP] envanter (sunucu)
        /// <summary>SUNUCU: eşyayı oyuncunun envanterine al (gizle). PlayerInventory çağırır.</summary>
        internal void PocketServer(ulong ownerClientId)
        {
            if (!IsServer || !IsSpawned) return;
            ReleaseAllServer();
            if (!m_Body.isKinematic) { m_Body.linearVelocity = Vector3.zero; m_Body.angularVelocity = Vector3.zero; }
            LastHolderClientId = ownerClientId;
            LastHandledTime = Time.time;
            m_PocketOrphanTime = 0f; m_PocketFollowTimer = 0f;
            var pc = PlayerController.Get(ownerClientId);
            m_PocketLastOwnerPos = pc != null ? pc.transform.position : transform.position;
            if (m_PocketOwner.Value == NoPocket) Fener.Visual.ItemJuice.PocketFly(this, ownerClientId); // [v0.15.2 JUICE] gizlenmeden önce
            m_PocketOwner.Value = ownerClientId;
            ApplyPocketState();
        }

        /// <summary>SUNUCU: envanterden dünyaya çıkar (çekme, bırakma, ölüm, ayrılma).</summary>
        internal void UnpocketServer(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            if (!IsServer || !IsSpawned) return;
            m_PocketOwner.Value = NoPocket;
            ApplyPocketState();
            TeleportServer(position, rotation);
            if (!m_Body.isKinematic && velocity.sqrMagnitude > 0.0001f) { m_Body.linearVelocity = velocity; m_Body.WakeUp(); }
        }

        void HandlePocketChanged(ulong a, ulong b)
        {
            // [v0.15.2 JUICE] cebe uçuş (gizlenmeden önce) / cepten çıkınca iniş izleme — yalnız yerel görsel
            if (a == NoPocket && b != NoPocket && !m_AppliedPocket) Fener.Visual.ItemJuice.PocketFly(this, b);
            ApplyPocketState();
            if (b == NoPocket && HolderCount == 0) Fener.Visual.ItemJuice.TrackRelease(this);
        }

        void ApplyPocketState()
        {
            bool p = IsPocketed;
            if (p == m_AppliedPocket) return;
            m_AppliedPocket = p;
            SetPocketVisuals(p);
            if (p) s_All.Remove(this); else if (IsSpawned && !s_All.Contains(this)) s_All.Add(this);
            if (IsServer && m_Body != null)
            {
                m_Body.isKinematic = p || m_ExternalKinematic;
                if (!m_Body.isKinematic) m_Body.WakeUp();
            }
        }

        void SetPocketVisuals(bool pocketed)
        {
            // gizlerken o anki açık/kapalı durumlar kaydedilir, çıkarınca aynen geri yüklenir
            if (m_Colliders != null) for (int i = 0; i < m_Colliders.Length; i++) { var c = m_Colliders[i]; if (c == null) continue; if (pocketed) { m_ColliderOn[i] = c.enabled; c.enabled = false; } else c.enabled = m_ColliderOn[i]; }
            if (m_Renderers != null) for (int i = 0; i < m_Renderers.Length; i++) { var r = m_Renderers[i]; if (r == null) continue; if (pocketed) { m_RendererOn[i] = r.enabled; r.enabled = false; } else r.enabled = m_RendererOn[i]; }
            if (m_Lights != null) for (int i = 0; i < m_Lights.Length; i++) { var l = m_Lights[i]; if (l == null) continue; if (pocketed) { m_LightOn[i] = l.enabled; l.enabled = false; } else l.enabled = m_LightOn[i]; }
        }

        /// <summary>SUNUCU: cepteki eşya sahibini kabaca izler (2 Hz; yakındaki "yığın sayımları" doğru kalsın). Sahip yoksa yere düşer.</summary>
        void PocketServerTick()
        {
            var pc = PlayerController.Get(m_PocketOwner.Value);
            if (pc == null || !pc.IsSpawned)
            {
                m_PocketOrphanTime += Time.deltaTime;
                if (m_PocketOrphanTime > 1.5f) UnpocketServer(m_PocketLastOwnerPos + Vector3.up * 1f, transform.rotation, Vector3.up);
                return;
            }
            m_PocketOrphanTime = 0f;
            m_PocketLastOwnerPos = pc.transform.position;
            m_PocketFollowTimer -= Time.deltaTime;
            if (m_PocketFollowTimer > 0f) return;
            m_PocketFollowTimer = 0.5f;
            Vector3 p = pc.transform.position + Vector3.up * 1f;
            if ((transform.position - p).sqrMagnitude > 1f) { transform.position = p; m_Body.position = p; }
        }

        void Update()
        {
            if (IsServer && IsSpawned && m_AppliedPocket) PocketServerTick();
        }

        /// <summary>SUNUCU: ışınla (teleport) ve hızı sıfırla.</summary>
        public void TeleportServer(Vector3 position, Quaternion rotation)
        {
            LastSettleResetTime = Time.time; SettledSinceReset = false;
            if (!IsServer) return;
            ReleaseAllServer();
            if (!m_Body.isKinematic) { m_Body.linearVelocity = Vector3.zero; m_Body.angularVelocity = Vector3.zero; }
            m_Body.position = position; m_Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            if (m_NetTransform != null && m_NetTransform.IsSpawned) m_NetTransform.Teleport(position, rotation, transform.localScale);
        }

        /// <summary>SUNUCU: itme (hayalet itmesi, dalga, vuruş).</summary>
        public void AddImpulseServer(Vector3 impulse, Vector3? atPoint = null)
        {
            if (!IsServer || m_Body.isKinematic) return;
            m_Body.WakeUp();
            if (atPoint.HasValue) m_Body.AddForceAtPosition(impulse, atPoint.Value, ForceMode.Impulse);
            else m_Body.AddForce(impulse, ForceMode.Impulse);
        }

        /// <summary>SUNUCU: fırlatma hızı uygula (PlayerCarry çağırır).</summary>
        internal void ApplyThrowServer(Vector3 velocityChange, ulong thrower)
        {
            LastHolderClientId = thrower;
            if (m_Body.isKinematic) return;
            m_Body.WakeUp();
            m_Body.AddForce(velocityChange, ForceMode.VelocityChange);
            m_Body.AddTorque(UnityEngine.Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
        }

        // ---------------------------------------------------------------- [v0.15.1] [E] Yerleştir tween'i (sunucu)
        Transform m_PlaceFollow; Vector3 m_PlaceFrom, m_PlaceTo; Quaternion m_PlaceRotFrom, m_PlaceRotTo; float m_PlaceT = -1f, m_PlaceDur;
        /// <summary>Yerleştirme tween'inde mi (kinematik, tutulamaz)?</summary>
        public bool IsBeingPlaced => m_PlaceT >= 0f;

        /// <summary>SUNUCU: herkes bırakır, eşya kısa bir yay ile (kütle merkezi) comTarget'a kayar, sonra fiziğe döner (hızsız, hasar muafiyetli).
        /// follow verilirse hedef onun yerelinde izlenir (hareketli araba).</summary>
        public bool PlaceTweenServer(Vector3 comTarget, Quaternion rot, Transform follow, float duration)
        {
            if (!IsServer || !IsSpawned || IsPocketed || m_ExternalKinematic || m_PlaceT >= 0f) return false;
            SetExternalControlServer(true); // herkes bırakır (taşıma yayı bu karede kesilir), kinematik
            Vector3 root = comTarget - rot * m_Body.centerOfMass;
            m_PlaceFollow = follow; m_PlaceHadFollow = follow != null;
            m_PlaceTo = follow != null ? follow.InverseTransformPoint(root) : root;
            m_PlaceRotTo = follow != null ? Quaternion.Inverse(follow.rotation) * rot : rot;
            m_PlaceFrom = m_Body.position; m_PlaceRotFrom = m_Body.rotation;
            m_PlaceDur = Mathf.Max(0.05f, duration); m_PlaceT = 0f;
            // [v0.15.2 FIRLAMA FIX] kinematik eşya yay boyunca arabanın yan duvarından/kasasından GEÇİYORDU: kinematik = sonsuz kütle →
            // 70 kg'lık el arabası bir karede metrelerce/sn itiliyor, HandCart.OnCollisionEnter bunu "sabit engele sert çarpma" sanıp
            // deviriyor (yukarı fırlatma + kasadakileri saçma). Tween boyunca eşya hedefin ve oyuncuların collider'larıyla çarpışmaz.
            m_PlaceArc = Mathf.Clamp(0.3f + Mathf.Max(0f, root.y - m_PlaceFrom.y), 0.3f, 0.9f);
            SetPlaceIgnoresServer(follow, true);
            LastHandledTime = Time.time; LastSettleResetTime = Time.time; SettledSinceReset = false;
            return true;
        }

        float m_PlaceArc = 0.3f;
        bool m_PlaceHadFollow;
        readonly List<Collider> m_PlaceIgnored = new List<Collider>();
        float m_DepenRestoreAt = -1f, m_DepenSaved = -1f;
        static readonly Collider[] s_PlaceOverlap = new Collider[24];

        /// <summary>SUNUCU: yerleştirme süresince eşya ↔ hedef (araba/kızak kökü) + oyuncu collider çiftlerini yok say / geri aç.</summary>
        void SetPlaceIgnoresServer(Transform follow, bool on)
        {
            if (on)
            {
                m_PlaceIgnored.Clear();
                if (follow != null)
                {
                    var rb = follow.GetComponentInParent<Rigidbody>();
                    var rootT = rb != null ? rb.transform : follow;
                    foreach (var c in rootT.GetComponentsInChildren<Collider>(true)) if (c != null && !c.isTrigger) m_PlaceIgnored.Add(c);
                }
                foreach (var pc in PlayerController.All)
                    if (pc != null && pc.Colliders != null) foreach (var c in pc.Colliders) if (c != null && !c.isTrigger) m_PlaceIgnored.Add(c);
            }
            foreach (var a in m_Colliders)
            {
                if (a == null || a.isTrigger) continue;
                foreach (var b in m_PlaceIgnored) if (b != null) Physics.IgnoreCollision(a, b, on);
            }
            if (!on) { m_PlaceIgnored.Clear(); RefreshCollisionIgnores(); } // tutan-oyuncu yoksaymaları doğru duruma
        }

        /// <summary>SUNUCU: bırakılacak pozda başka collider'a gömülüyse (araba kasası, kasadaki eşya, duvar) yukarı doğru çıkar.
        /// Gömülü eşya fiziğe dönünce PhysX depenetrasyonu onu ve arabayı fırlatıyordu.</summary>
        Vector3 ResolvePlaceOverlap(Vector3 pos, Quaternion rot, Vector3 up)
        {
            float r = Mathf.Clamp(ApproxRadius + 0.3f, 0.4f, 2.5f);
            for (int iter = 0; iter < 6; iter++)
            {
                transform.SetPositionAndRotation(pos, rot);
                Vector3 com = pos + rot * m_Body.centerOfMass;
                int n = Physics.OverlapSphereNonAlloc(com, r, s_PlaceOverlap, ~0, QueryTriggerInteraction.Ignore);
                Vector3 push = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    var o = s_PlaceOverlap[i];
                    if (o == null || o.isTrigger || !o.enabled) continue;
                    if (Array.IndexOf(m_Colliders, o) >= 0) continue;
                    if (o.GetComponentInParent<PlayerController>() != null) continue;
                    foreach (var a in m_Colliders)
                    {
                        if (a == null || a.isTrigger || !a.enabled) continue;
                        if (!Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, o, o.transform.position, o.transform.rotation, out var dir, out var dist)) continue;
                        if (dist < 0.005f) continue;
                        // yanal çıkış duvardan dışarı atabilir: kasadan taşmasın diye çoğunlukla yukarı
                        float upDot = Vector3.Dot(dir, up);
                        Vector3 step = upDot > 0.35f ? dir * dist : up * Mathf.Min(dist / Mathf.Max(0.35f, Mathf.Abs(upDot)), 0.6f);
                        if (Vector3.Dot(step, up) > Vector3.Dot(push, up)) push = step;
                    }
                }
                if (push.sqrMagnitude < 0.0001f) break;
                pos += push + up * 0.01f;
            }
            return pos;
        }

        void PlaceTick(float dt)
        {
            m_PlaceT += dt;
            // [v0.15.5] hedef (araba/kızak) tween sırasında yok olduysa yerel hedef anlamsız: olduğu yerde bitir, fiziğe dön (havada asılı kalmasın)
            if (m_PlaceHadFollow && m_PlaceFollow == null)
            {
                m_PlaceHadFollow = false;
                m_PlaceFollow = null;
                m_PlaceTo = m_Body.position; m_PlaceRotTo = m_Body.rotation;
                m_PlaceFrom = m_PlaceTo; m_PlaceRotFrom = m_PlaceRotTo;
                m_PlaceT = m_PlaceDur;
            }
            float k = Mathf.Clamp01(m_PlaceT / m_PlaceDur);
            float e = k * k * (3f - 2f * k);
            Vector3 to = m_PlaceFollow != null ? m_PlaceFollow.TransformPoint(m_PlaceTo) : m_PlaceTo;
            Quaternion rto = m_PlaceFollow != null ? m_PlaceFollow.rotation * m_PlaceRotTo : m_PlaceRotTo;
            Vector3 p = Vector3.Lerp(m_PlaceFrom, to, e) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * m_PlaceArc);
            Quaternion r = Quaternion.Slerp(m_PlaceRotFrom, rto, e);
            m_Body.MovePosition(p); m_Body.MoveRotation(r);
            if (k < 1f) return;
            m_PlaceT = -1f;
            Vector3 up = m_PlaceFollow != null ? m_PlaceFollow.up : Vector3.up;
            if (Vector3.Dot(up, Vector3.up) < 0.5f) up = Vector3.up;
            to = ResolvePlaceOverlap(to, rto, up);
            m_Body.position = to; m_Body.rotation = rto; transform.SetPositionAndRotation(to, rto);
            SetExternalControlServer(false);
            SetPlaceIgnoresServer(null, false);
            var frb = m_PlaceFollow != null ? m_PlaceFollow.GetComponentInParent<Rigidbody>() : null;
            if (!m_Body.isKinematic)
            {
                // taşıyıcının hızını al ama sınırla (araba o an sarsılıyorsa eşya da fırlamasın)
                m_Body.linearVelocity = frb != null && !frb.isKinematic ? Vector3.ClampMagnitude(frb.linearVelocity, 3f) : Vector3.zero;
                m_Body.angularVelocity = Vector3.zero;
                // kısa süre: kalan küçük gömülme yumuşakça çözülsün (patlama yok)
                if (m_DepenSaved < 0f) m_DepenSaved = m_Body.maxDepenetrationVelocity;
                m_Body.maxDepenetrationVelocity = 1.2f;
                m_DepenRestoreAt = Time.time + 1.5f;
            }
            LastSettleResetTime = Time.time; SettledSinceReset = false; LastHandledTime = Time.time;
            m_PlaceFollow = null; m_PlaceHadFollow = false;
            Sfx.PlayNet(material == ItemMaterial.Metal ? Sfx.ImpactMetal : Sfx.ImpactWood, to);
        }

        // ---------------------------------------------------------------- fizik (sunucu)
        protected virtual void FixedUpdate()
        {
            if (IsServer && IsSpawned && m_PlaceT >= 0f) { PlaceTick(Time.fixedDeltaTime); return; }
            if (m_DepenRestoreAt > 0f && Time.time >= m_DepenRestoreAt)
            { m_DepenRestoreAt = -1f; if (m_DepenSaved >= 0f) m_Body.maxDepenetrationVelocity = m_DepenSaved; m_DepenSaved = -1f; }
            if (!IsServer || !IsSpawned || m_Body.isKinematic) return;
            float dt = Time.fixedDeltaTime;

            if (!Mathf.Approximately(GravityMultiplier, 1f) && m_Body.useGravity)
                m_Body.AddForce(Physics.gravity * (GravityMultiplier - 1f), ForceMode.Acceleration);

            m_LastVelocity = m_Body.linearVelocity;
            // [BLOK1] ışınlanma sonrası eşya bir kez durana kadar (en çok 10 sn) "yerleşiyor" sayılır
            if (!SettledSinceReset && (m_LastVelocity.sqrMagnitude < 0.09f || Time.time - LastSettleResetTime > 10f)) SettledSinceReset = true;
            if (m_Holders.Count > 0) { SettledSinceReset = true; LastHandledTime = Time.time; }
            if (m_Holders.Count == 0) return;

            var b = GameBalance.Current;
            Vector3 com = m_Body.worldCenterOfMass;

            // Geçerli hedefler
            Vector3 sum = Vector3.zero; Vector3 velSum = Vector3.zero; Vector3 yawSum = Vector3.zero; int n = 0;
            // [SOLO] sürüklemede eşya yerde, hedef havada: kayma kontrolü yatay mesafeyle ve biraz daha toleranslı
            bool noHelper = NoHelperAvailable;
            bool dragCheck = RequiresTwo && m_Holders.Count == 1 && !noHelper;
            bool snagged = false;
            m_TmpIds.Clear();
            for (int i = 0; i < m_Holders.Count; i++)
            {
                ulong id = m_Holders[i];
                if (!NetworkManager.ConnectedClients.ContainsKey(id) || !m_Targets.TryGetValue(id, out var t) || Time.time - t.time > 2f)
                { m_TmpIds.Add(id); continue; }
                // [SPRINT-TAŞIMA] hedef 30 Hz gelir: son paketten bu yana geçen süre kadar (en çok 0.12 sn) tutanın hızıyla ileri kestir
                Vector3 tp = t.point + t.vel * Mathf.Min(Time.time - t.time, 0.12f);
                sum += tp; velSum += t.vel; n++;
                yawSum += Quaternion.Euler(0f, t.yaw, 0f) * Vector3.forward;

                // Elden kayma kontrolü
                float far = dragCheck ? FenerUtil.Flat(tp - com).magnitude : Vector3.Distance(tp, com);
                float brk = dragCheck ? b.carryBreakDistance * 1.3f : b.carryBreakDistance;
                float ft = m_FarTime.TryGetValue(id, out var f) ? f : 0f;
                // [QA FIX] Koşu/dönüş/merdivende düşmesin: uzun süre (1.4 sn) uzak kalırsa ya da çok uzağa (2× eşik) savrulursa kayar.
                // [CEP/DÜŞME FIX] "Değerli eşya çarpınca durduk yere düşüyor": ağır eşya (kütle → düşük tutma ivmesi) kapı pervazına/kayaya/ağaca
                // takılınca oyuncu yürümeye devam ediyor, mesafe eşiği 1.4 sn'de (ya da koşarken 2× eşikte anında) aşılıp eşya elden kayıyordu.
                // Artık takılan eşya önce tutma noktasına "kurtarılır" (aşağıda), yalnız gerçekten kopmuşsa (3 sn uzak / 3× eşik) düşer.
                ft = far > brk * 0.5f ? ft + dt : Mathf.Max(0f, ft - dt * 2f);
                m_FarTime[id] = ft;
                if (ft > 0.45f && far > brk * 0.5f) snagged = true;
                if (ft > (dragCheck ? 3.5f : 3f) || far > brk * 3f) m_TmpIds.Add(id);
            }
            foreach (var id in m_TmpIds)
            {
                var carry = PlayerCarry.FindByClient(id);
                if (carry != null && carry.HeldItem == this) carry.ReleaseServer(Vector3.zero);
                else RemoveHolderServer(id);
            }
            if (n == 0) return;

            Vector3 target = sum / n;
            Vector3 targetVel = velSum / n;
            Vector3 vel = m_Body.linearVelocity;
            Vector3 err = target - com;
            float massFactor = Mathf.Clamp(b.carryMassReference / Mathf.Max(b.carryMassReference, m_Body.mass), 0.12f, 1f);
            bool lifted = !RequiresTwo || n >= 2 || noHelper; // [SOLO] yardımcı yoksa tek kişi kaldırır (ağır: yavaş)

            // [CEP/DÜŞME FIX] takılma kurtarma: havada taşınan eşya bir engele takılı kaldıysa ve tutma noktası boşsa oraya ışınlanır
            if (snagged && lifted && Time.time - m_LastUnsnag > 0.6f && TryUnsnagServer(target, targetVel))
            {
                m_LastUnsnag = Time.time;
                m_TmpIds.Clear();
                for (int i = 0; i < m_Holders.Count; i++) m_TmpIds.Add(m_Holders[i]);
                foreach (var id in m_TmpIds) m_FarTime[id] = 0f;
                return;
            }

            if (lifted)
            {
                // [SPRINT-TAŞIMA] sönüm göreli hıza: tutanla aynı hızda giden eşyaya fren uygulanmaz (sabit hızda ~0 sapma)
                Vector3 acc = err * b.carrySpring + (targetVel - vel) * b.carryDamper;
                float maxA = b.carryMaxAcceleration * (RequiresTwo ? massFactor : Mathf.Max(massFactor, 0.4f)) * (RequiresTwo ? Mathf.Max(1f, n * 0.75f) : 1f);
                acc = Vector3.ClampMagnitude(acc, maxA);
                if (m_Body.useGravity) acc -= Physics.gravity * GravityMultiplier; // yerçekimini dengele
                m_Body.AddForce(acc, ForceMode.Acceleration);

                // Dönmeyi sönümle ve tutanın bakış yönüne yavaşça hizala
                m_Body.angularVelocity = Vector3.Lerp(m_Body.angularVelocity, Vector3.zero, 1f - Mathf.Exp(-5f * dt));
                if (yawSum.sqrMagnitude > 0.01f)
                {
                    Vector3 fwd = FenerUtil.Flat(transform.forward);
                    if (fwd.sqrMagnitude > 0.01f)
                    {
                        float ang = Vector3.SignedAngle(fwd, yawSum.normalized, Vector3.up);
                        m_Body.AddTorque(Vector3.up * (ang * Mathf.Deg2Rad * 4f * massFactor), ForceMode.Acceleration);
                    }
                }
            }
            else
            {
                DragServer(err, targetVel, vel, dt, b);
            }
        }

        float m_LastUnsnag = -10f;
        /// <summary>[CEP/DÜŞME FIX] SUNUCU: takılan eşyayı (tutma noktası boşsa) oraya ışınla. Işınlanma sonrası 3 sn çarpma hasarı yok.</summary>
        bool TryUnsnagServer(Vector3 target, Vector3 vel)
        {
            float r = Mathf.Clamp(ApproxRadius * 0.6f, 0.1f, 0.8f);
            int mask = (1 << Layers.Default) | (1 << Layers.Environment);
            if (Physics.CheckSphere(target, r, mask, QueryTriggerInteraction.Ignore)) return false;
            Vector3 p = target + (m_Body.position - m_Body.worldCenterOfMass);
            m_Body.position = p; transform.position = p;
            m_Body.linearVelocity = vel; m_Body.angularVelocity = Vector3.zero;
            LastSettleResetTime = Time.time;
            if (m_NetTransform != null && m_NetTransform.IsSpawned) m_NetTransform.Teleport(p, transform.rotation, transform.localScale);
            return true;
        }

        // ---------------------------------------------------------------- [SOLO] tek kişi sürükleme (sunucu)
        float m_DragStuck;
        float m_DragScrapeTimer;

        /// <summary>
        /// [SOLO] Başka bekçi varken tek kişi iki kişilik eşyayı yerde sürükler: yatay çekiş (tutanın hızına göre sönüm, eskiden sıfıra
        /// çekiyordu → ağır eşya yürürken hep geride kalıp elden kayıyordu), tutulan uç (oyuncuya en yakın nokta) bel hizasına kalkar,
        /// öbür uç yerde sürtünür; basamak/tümsekte takılırsa kısa bir "zorlanma" kaldırışı. İkinci kişi tutunca normal havada taşımaya döner.
        /// </summary>
        void DragServer(Vector3 err, Vector3 targetVel, Vector3 vel, float dt, GameBalance b)
        {
            float g = m_Body.useGravity ? Physics.gravity.magnitude * GravityMultiplier : 0f;

            // yatay çekiş (kütle merkezinden)
            Vector3 fe = FenerUtil.Flat(err);
            Vector3 fv = FenerUtil.Flat(vel);
            Vector3 acc = fe * (b.carrySpring * 0.25f) + (FenerUtil.Flat(targetVel) - fv) * (b.carryDamper * 0.4f);
            acc = Vector3.ClampMagnitude(acc, Mathf.Max(b.singleDragAcceleration, b.dragPullAcceleration));
            m_Body.AddForce(acc, ForceMode.Acceleration);

            // tutulan ucu kaldır (görsel: bir ucu elde, öbürü yerde) — tüm ağırlığı asla kaldırmaz
            var holder = m_Holders.Count > 0 ? PlayerController.Get(m_Holders[0]) : null;
            if (holder != null && g > 0f)
            {
                Vector3 feet = holder.transform.position;
                Vector3 hand = feet + Vector3.up * 0.9f;
                Vector3 grip = Vector3.Lerp(ClosestPointOnItem(hand), m_Body.worldCenterOfMass, 0.15f);
                float liftFrac = Mathf.Lerp(b.dragLiftCompact, b.dragLiftLong, Mathf.Clamp01((ApproxRadius - 0.7f) / 0.6f));
                float upA = (feet.y + b.dragGripHeight - grip.y) * 30f - m_Body.GetPointVelocity(grip).y * 6f + g * 0.5f;
                upA = Mathf.Clamp(upA, 0f, g * liftFrac);
                m_Body.AddForceAtPosition(Vector3.up * (upA * m_Body.mass), grip, ForceMode.Force);
            }

            // takıldıysa (çekiyor ama kımıldamıyor) kısa zorlanma: basamak/tümsek/kök üstünden geçsin
            bool pulling = fe.magnitude > 0.7f;
            m_DragStuck = pulling && fv.magnitude < 0.3f ? m_DragStuck + dt : Mathf.Max(0f, m_DragStuck - dt * 2f);
            if (m_DragStuck > 0.35f && g > 0f)
            {
                m_Body.AddForce(Vector3.up * (g * 0.55f) + fe.normalized * 4f, ForceMode.Acceleration);
                if (m_DragStuck > 1.2f) m_DragStuck = 0.2f; // nefes: sürekli havada kalmasın
            }

            // dönmeyi biraz sönümle (fırıldak olmasın), yerde sürtünme sesi
            m_Body.angularVelocity = Vector3.Lerp(m_Body.angularVelocity, Vector3.zero, 1f - Mathf.Exp(-1.5f * dt));
            m_DragScrapeTimer -= dt;
            if (fv.magnitude > 0.6f && m_DragScrapeTimer <= 0f)
            {
                m_DragScrapeTimer = 1.2f + UnityEngine.Random.value * 0.6f;
                Sfx.PlayNet(GetImpactSoundId(), transform.position);
            }
        }

        /// <summary>[SOLO] Eşyanın katı collider'larında bu noktaya en yakın nokta (yoksa kütle merkezi).</summary>
        Vector3 ClosestPointOnItem(Vector3 p)
        {
            Vector3 best = m_Body.worldCenterOfMass; float bd = float.MaxValue;
            if (m_Colliders == null) return best;
            foreach (var c in m_Colliders)
            {
                if (c == null || c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                Vector3 q = c is MeshCollider mc && !mc.convex ? c.ClosestPointOnBounds(p) : c.ClosestPoint(p);
                float d = (q - p).sqrMagnitude;
                if (d < bd) { bd = d; best = q; }
            }
            return best;
        }

        protected virtual void OnCollisionEnter(Collision c)
        {
            if (!IsServer || !IsSpawned) return;
            float speed = c.relativeVelocity.magnitude;
            Vector3 point = c.contactCount > 0 ? c.GetContact(0).point : transform.position;

            if (speed >= impactSoundMinSpeed && Time.time - m_LastImpactSoundTime > 0.12f)
            {
                m_LastImpactSoundTime = Time.time;
                Sfx.PlayNet(GetImpactSoundId(), point);
            }

            if (knocksDownPlayers && m_Body.mass >= GameBalance.Current.itemKnockdownMinMass)
            {
                var pc = c.collider.GetComponentInParent<PlayerController>();
                if (pc != null && !IsHeldBy(pc.OwnerClientId) && m_LastVelocity.magnitude >= GameBalance.Current.itemKnockdownSpeed)
                {
                    var rag = pc.GetComponent<PlayerRagdoll>();
                    if (rag != null) rag.KnockdownServer(m_LastVelocity.normalized * Mathf.Min(8f, m_LastVelocity.magnitude * 0.6f) + Vector3.up * 2f, GameBalance.Current.knockdownDuration);
                }
            }

            try { OnImpact?.Invoke(speed, c); }
            catch (Exception e) { Debug.LogException(e); }
        }

        public string GetImpactSoundId()
        {
            if (!string.IsNullOrEmpty(impactSoundOverride)) return impactSoundOverride;
            switch (material)
            {
                case ItemMaterial.Metal: return Sfx.ImpactMetal;
                case ItemMaterial.Glass:
                case ItemMaterial.Ceramic: return Sfx.ImpactGlass;
                default: return Sfx.ImpactWood;
            }
        }

        protected virtual void OnValidate()
        {
            if (mass < 0.05f) mass = 0.05f;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.mass = mass;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_All.Clear(); GravityMultiplier = 1f; OnGrabbedServer = null; OnReleasedServer = null; OnAnyDespawned = null; }
    }
}
