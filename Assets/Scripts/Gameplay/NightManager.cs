// Gece döngüsünün beyni (GDD 3/8): Kulübe → Gece → Sonuç (→ Kovuldunuz), fener yakıtı, kota, ihtarlar, sezon, gece istatistikleri.
// Sunucu otoriter; durum NetworkVariable'larla yayınlanır, UI statik olaylara ve salt-okunur özelliklere bağlanır.
using System;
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
    [DefaultExecutionOrder(-20)]
    public class NightManager : NetworkBehaviour
    {
        public static NightManager Instance { get; private set; }

        // ---------------------------------------------------------------- olaylar (tüm istemcilerde)
        /// <summary>(önceki, yeni) evre. Tüm istemcilerde.</summary>
        public static event Action<GamePhase, GamePhase> OnPhaseChanged;
        /// <summary>Gece bitti: VARDİYA RAPORU verisi. Tüm istemcilerde.</summary>
        public static event Action<ResultData> OnNightResult;

        // ---------------------------------------------------------------- olaylar (SUNUCU)
        public static event Action OnNightStartedServer;
        /// <summary>SUNUCU: gece bitti (başarılı mı).</summary>
        public static event Action<bool> OnNightEndedServer;
        /// <summary>SUNUCU: kulübe evresi başladı (aletler rafa).</summary>
        public static event Action OnHubStartedServer;
        public static event Action OnMidnightServer;
        /// <summary>SUNUCU: kovulduktan sonra koşu sıfırlandı.</summary>
        public static event Action OnRunResetServer;

        /// <summary>Son gelen sonuç (bu istemcide).</summary>
        public static bool HasLastResult { get; private set; }
        public static ResultData LastResult { get; private set; }
        /// <summary>Test: yerel profile yazmayı kapatır.</summary>
        public static bool ProfileUpdatesEnabled = true;
        /// <summary>Test: herkes hayaletken geceyi bitirme.</summary>
        public static bool DebugSuppressAllGhostFail;

        // ---------------------------------------------------------------- ayarlar
        [Header("Süreler")]
        [Tooltip("Gece süresi (gerçek sn). 0 = GameBalance.nightDurationSeconds (varsayılan 600)")]
        [SerializeField] float nightDurationOverride = 0f;
        [Tooltip("Sonuç ekranı kaç sn sonra kendiliğinden kulübeye dönsün (host 'Devam' da diyebilir)")]
        [SerializeField] float resultsAutoContinueSeconds = 25f;
        [Tooltip("'Kovuldunuz!' ekranı kaç sn sonra koşuyu sıfırlasın")]
        [SerializeField] float gameOverAutoResetSeconds = 15f;
        [Tooltip("[v0.15.1] Yaşayan bekçi kalmayınca (solo ölüm / herkes baygın; kulübede her hayalet) kulübede otomatik dirilişe kadar bekleme (sn). Gece BAŞARISIZ sayılmaz.")]
        [SerializeField] float faintReviveSeconds = 6f;
        [Tooltip("[v0.15.1] Gece bayılma cezası: oyuncu başına gece kazancından kesinti (akçe; eksiye düşmez, Playground'da yok)")]
        [SerializeField] int faintPenaltyPerPlayer = 25;

        [Header("Uyarılar")]
        [Tooltip("Yakıt bu oranın altına düşünce uyarı + gergin müzik")]
        [Range(0f, 1f)] [SerializeField] float lowFuelFraction = 0.25f;
        [Tooltip("Hortlak yerel oyuncuya bu mesafeden (m) yakınsa gergin müzik")]
        [SerializeField] float tenseWraithDistance = 12f;

        [Header("Oyuncular")]
        [Tooltip("Kulübe doğum noktaları (çocukları kullanılır). Boşsa 'SpawnPoints/Players', o da yoksa IslandAnchors.PlayerSpawns")]
        [SerializeField] Transform playerSpawnPoints;
        [Tooltip("Sonuç / Kovuldunuz ekranında oyuncu hareketini kilitle")]
        [SerializeField] bool lockMovementDuringResults = true;

        [Header("Atmosfer")]
        [Tooltip("DayNightLighting (sahnede varsa) gece/gün batımı geçişlerini yönet")]
        [SerializeField] bool driveLighting = true;
        [Tooltip("Ses evresini yönet (AmbienceController.SetMood)")]
        [SerializeField] bool driveAudioMood = true;
        [Tooltip("Gün batımı ↔ gece ışık geçiş süresi (sn)")]
        [SerializeField] float lightingTransitionSeconds = 6f;

        // ---------------------------------------------------------------- ağ durumu
        readonly NetworkVariable<GamePhase> m_Phase = new NetworkVariable<GamePhase>(GamePhase.Hub);
        readonly NetworkVariable<int> m_NightIndex = new NetworkVariable<int>(0);
        /// <summary>SUNUCU: biten gece başarısız mıydı? (Devam'da gece ilerlemez → aynı gece tekrar)</summary>
        bool m_LastNightFailed;
        readonly NetworkVariable<double> m_NightStart = new NetworkVariable<double>(0);
        readonly NetworkVariable<float> m_NightDuration = new NetworkVariable<float>(600f);
        readonly NetworkVariable<float> m_EndedElapsed = new NetworkVariable<float>(0f);
        readonly NetworkVariable<float> m_Fuel = new NetworkVariable<float>(100f);
        readonly NetworkVariable<float> m_MaxFuel = new NetworkVariable<float>(100f);
        readonly NetworkVariable<float> m_OutTimer = new NetworkVariable<float>(0f);
        readonly NetworkVariable<bool> m_LampOn = new NetworkVariable<bool>(false);
        readonly NetworkVariable<int> m_TeamMoney = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_NightEarnings = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Quota = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_Strikes = new NetworkVariable<int>(0);
        readonly NetworkVariable<ModifierType> m_ActiveModifier = new NetworkVariable<ModifierType>(ModifierType.None);
        readonly NetworkVariable<int> m_Upgrades = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_ShipsSaved = new NetworkVariable<int>(0);
        readonly NetworkVariable<int> m_ShipsCrashed = new NetworkVariable<int>(0);
        readonly NetworkVariable<bool> m_SeasonComplete = new NetworkVariable<bool>(false);
        readonly NetworkVariable<int> m_NightSeed = new NetworkVariable<int>(0);
        readonly NetworkVariable<double> m_PhaseDeadline = new NetworkVariable<double>(0);
        readonly NetworkVariable<bool> m_QuotaReached = new NetworkVariable<bool>(false);
        readonly NetworkVariable<bool> m_MidnightPassed = new NetworkVariable<bool>(false);
        readonly NetworkVariable<int> m_RunNightsSucceeded = new NetworkVariable<int>(0);
        NetworkList<ulong> m_Ready;
        // [v0.15.1] Bayılma: yaşayan kalmadı → bu sunucu saatinde kulübede otomatik diriliş (0 = yok). Geç katılan da görür.
        readonly NetworkVariable<double> m_FaintReviveAt = new NetworkVariable<double>(0);
        /// <summary>[v0.15.1] Otomatik kulübe dirilişi bekleniyor mu (yaşayan bekçi yok).</summary>
        public bool FaintPending => IsSpawned && m_FaintReviveAt.Value > 0;
        /// <summary>[v0.15.1] Otomatik dirilişe kalan sn.</summary>
        public float FaintSecondsLeft => FaintPending ? Mathf.Max(0f, (float)(m_FaintReviveAt.Value - NetworkManager.ServerTime.Time)) : 0f;
        // [POSTA] posta gemisi: geçiş saati (oyun saati, -1 yok) ve durumu
        readonly NetworkVariable<float> m_MailHour = new NetworkVariable<float>(-1f);
        readonly NetworkVariable<MailState> m_MailState = new NetworkVariable<MailState>(MailState.None);
        public float MailHour => m_MailHour.Value;
        public MailState Mail => m_MailState.Value;
        /// <summary>"03:00" biçiminde posta gemisi saati.</summary>
        public string MailClockText => ClockTextForHour(m_MailHour.Value);
        /// <summary>[M1] "04:25" biçimi; dakika en yakın 5'e yuvarlanır (duyurularda ve hedef notunda aynı saat).</summary>
        public static string ClockTextForHour(float hour)
        {
            int total = Mathf.RoundToInt(hour * 60f / 5f) * 5;
            total = ((total % 1440) + 1440) % 1440;
            return $"{total / 60:00}:{total % 60:00}";
        }
        /// <summary>İstemcide: posta gemisi uyarısı (telgraf şeridi).</summary>
        public static event Action OnMailWarning;
        /// <summary>[M1] İstemcide: posta gemisi duyurusu. stage 0 = ufukta belirdi, 1 = yarı yol. hourA/hourB = geçiş saatleri (hourB &lt; 0 → tek gemi).</summary>
        public static event Action<int, float, float> OnMailNotice;
        public void SetMailServer(float hour, MailState s) { if (!IsServer) return; if (hour >= 0f) m_MailHour.Value = hour; m_MailState.Value = s; }
        public void MailWarnServer() { if (IsServer && IsSpawned) MailWarnRpc(); }
        [Rpc(SendTo.ClientsAndHost)] void MailWarnRpc() { try { OnMailWarning?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        /// <summary>[M1] SUNUCU: posta gemisi duyurusu (telgraf) herkese.</summary>
        public void MailNoticeServer(int stage, float hourA, float hourB) { if (IsServer && IsSpawned) MailNoticeRpc((byte)stage, hourA, hourB); }
        [Rpc(SendTo.ClientsAndHost)] void MailNoticeRpc(byte stage, float hourA, float hourB) { try { OnMailNotice?.Invoke(stage, hourA, hourB); } catch (Exception e) { Debug.LogException(e); } }
        /// <summary>Gece saati (oyun saati) → gece başından sn.</summary>
        public float ElapsedForHour(float hour) { var b = GameBalance.Current; float span = b.nightEndHour + 24f - b.nightStartHour; if (span > 24f) span -= 24f; float h = hour < b.nightStartHour ? hour + 24f : hour; return Mathf.Clamp01((h - b.nightStartHour) / span) * m_NightDuration.Value; }
        /// <summary>[M1] Gece başından sn → oyun saati (22.0 → 30.0).</summary>
        public float HourForElapsed(float elapsed) { var b = GameBalance.Current; float span = b.nightEndHour + 24f - b.nightStartHour; if (span > 24f) span -= 24f; return b.nightStartHour + span * (m_NightDuration.Value > 0f ? Mathf.Clamp01(elapsed / m_NightDuration.Value) : 0f); }

        // ---------------------------------------------------------------- salt-okunur durum (UI)
        public GamePhase Phase => m_Phase.Value;
        public bool IsNight => m_Phase.Value == GamePhase.Night;
        /// <summary>0 tabanlı gece indeksi (ekranda NightNumber kullanın).</summary>
        public int NightIndex => m_NightIndex.Value;
        public int NightNumber => m_NightIndex.Value + 1;
        public int SeasonNights => GameBalance.Current.seasonNights;
        /// <summary>Sezon (3 gece, GameBalance.seasonNights) bitti mi? Sonrası sonsuz mod.</summary>
        public bool SeasonComplete => m_SeasonComplete.Value;
        public bool IsEndless => m_NightIndex.Value >= GameBalance.Current.seasonNights;
        public float NightDuration => m_NightDuration.Value;
        public float NightElapsed
        {
            get
            {
                if (m_Phase.Value != GamePhase.Night || !IsSpawned) return m_EndedElapsed.Value;
                return Mathf.Clamp((float)(NetworkManager.ServerTime.Time - m_NightStart.Value), 0f, m_NightDuration.Value);
            }
        }
        /// <summary>Gecenin ilerlemesi 0 (22:00) → 1 (06:00).</summary>
        public float TimeOfNight01 => m_NightDuration.Value > 0f ? Mathf.Clamp01(NightElapsed / m_NightDuration.Value) : 0f;
        /// <summary>Oyun saati (22.0 → 30.0 = 06:00). 24'ün üstü ertesi gün.</summary>
        public float ClockHours
        {
            get
            {
                var b = GameBalance.Current;
                float span = b.nightEndHour + 24f - b.nightStartHour;
                if (span > 24f) span -= 24f;
                return b.nightStartHour + span * TimeOfNight01;
            }
        }
        /// <summary>"23:45" biçiminde saat.</summary>
        public string ClockText
        {
            get
            {
                float h = ClockHours % 24f;
                int hh = Mathf.FloorToInt(h);
                int mm = Mathf.FloorToInt((h - hh) * 60f / 5f) * 5;
                return $"{hh:00}:{mm:00}";
            }
        }
        public float SecondsUntilDawn => Mathf.Max(0f, m_NightDuration.Value - NightElapsed);
        public float Fuel => m_Fuel.Value;
        public float MaxFuel => m_MaxFuel.Value;
        public float Fuel01 => m_MaxFuel.Value > 0f ? Mathf.Clamp01(m_Fuel.Value / m_MaxFuel.Value) : 0f;
        public bool IsFuelLow => IsNight && Fuel01 < lowFuelFraction;
        public bool LampOn => m_LampOn.Value;
        /// <summary>Fener kaç sn'dir sönük (20 sn → başarısız).</summary>
        public float OutTimer => m_OutTimer.Value;
        public float OutFailSeconds => GameBalance.Current.lighthouseOutFailSeconds;
        public float OutTimer01 => OutFailSeconds > 0f ? Mathf.Clamp01(m_OutTimer.Value / OutFailSeconds) : 0f;
        public int TeamMoney => m_TeamMoney.Value;
        public int NightEarnings => m_NightEarnings.Value;
        public int Quota => m_Quota.Value;
        public bool QuotaReached => m_QuotaReached.Value;
        public int Strikes => m_Strikes.Value;
        public int MaxStrikes => GameBalance.Current.maxStrikes;
        public ModifierType ActiveModifier => m_ActiveModifier.Value;
        public int OwnedUpgrades => m_Upgrades.Value;
        public bool HasUpgrade(UpgradeType u) => UpgradeCatalog.Has(m_Upgrades.Value, u);
        public int ShipsSaved => m_ShipsSaved.Value;
        public int ShipsCrashed => m_ShipsCrashed.Value;
        public int NightSeed => m_NightSeed.Value;
        public bool MidnightPassed => m_MidnightPassed.Value;
        public float EarningsMultiplier => ModifierCatalog.EarningsMultiplier(m_ActiveModifier.Value);
        /// <summary>Sonuç/Kovuldunuz ekranının otomatik geçişine kalan sn.</summary>
        public float PhaseSecondsRemaining => IsSpawned && (Phase == GamePhase.Results || Phase == GamePhase.GameOver) ? Mathf.Max(0f, (float)(m_PhaseDeadline.Value - NetworkManager.ServerTime.Time)) : 0f;
        public int PlayerCount => Mathf.Max(1, PlayerController.All.Count);

        // Hazır listesi
        public IReadOnlyList<ulong> ReadyClientIds { get { var l = new List<ulong>(); if (m_Ready != null && IsSpawned) foreach (var id in m_Ready) l.Add(id); return l; } }
        public bool IsReady(ulong clientId) { if (m_Ready == null || !IsSpawned) return false; foreach (var id in m_Ready) if (id == clientId) return true; return false; }
        public int ReadyCount { get { int n = 0; foreach (var p in PlayerController.All) if (p != null && (IsReady(p.OwnerClientId) || p.OwnerClientId == NetworkManager.ServerClientId)) n++; return n; } }
        /// <summary>Host dışındaki herkes hazır mı? (host çanı çalarak hazır sayılır)</summary>
        public bool AllReady { get { foreach (var p in PlayerController.All) if (p != null && p.OwnerClientId != NetworkManager.ServerClientId && !IsReady(p.OwnerClientId)) return false; return true; } }

        // ---------------------------------------------------------------- sunucu iç durumu
        float m_FuelServer, m_OutServer;
        int m_Faints, m_FaintLost; // [v0.15.1] bu gece bayılma sayısı / kesilen akçe
        bool m_FaintPenalize;
        bool m_PendingHubInit = true;
        bool m_LowFuelWarned;
        readonly Dictionary<ulong, PlayerNightStats> m_Stats = new Dictionary<ulong, PlayerNightStats>();
        struct FallTrack { public bool air; public float maxY; }
        readonly Dictionary<ulong, FallTrack> m_Falls = new Dictionary<ulong, FallTrack>();
        int m_ItemsDelivered, m_ItemsBroken, m_Revives, m_Repairs;
        float m_FuelPoured;

        // istemci iç durumu
        DayNightLighting m_Lighting;
        float m_LightingSearchTimer, m_MoodTimer, m_LightingTimer;
        bool m_LocalLockedByUs;

        // ---------------------------------------------------------------- yaşam döngüsü
        void Awake()
        {
            m_Ready = new NetworkList<ulong>();
            if (Instance != null && Instance != this) Debug.LogWarning("[FENER] Sahnede birden fazla NightManager var!");
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Phase.OnValueChanged += HandlePhaseChanged;
            m_ActiveModifier.OnValueChanged += HandleModifierChanged;
            m_Upgrades.OnValueChanged += HandleUpgradesChanged;
            m_LampOn.OnValueChanged += HandleLampChanged;
            m_QuotaReached.OnValueChanged += HandleQuotaReached;
            m_MidnightPassed.OnValueChanged += HandleMidnight;

            if (IsServer)
            {
                var b = GameBalance.Current;
                // [M5] test: "-startnight N" → koşu N. geceden başlar (ör. 4 = Kör Gece). Demoda yok.
                int sn = DebugStartNightArg;
                if (sn > 1 && !Demo.IsDemo && m_NightIndex.Value == 0) { m_NightIndex.Value = sn - 1; Debug.Log($"[FENER] Test: koşu {sn}. geceden başlıyor (-startnight)"); }
                // [v0.15.1 SEZON KAYDI] ana menü "Sezona devam et": çekirdek durum burada (kota/yakıt aşağıda buna göre hesaplanır),
                // kurulumlar/ağaçlar/depo ilk sunucu karesinde (SeasonSaveWorld). -startnight kayıttan bağımsız (test argümanı → kayıt kapalı).
                bool wantContinue = SeasonSave.ContinueRequested;
                SeasonSave.ContinueRequested = false;
                if (wantContinue && sn <= 0 && SeasonSaveAllowed && m_NightIndex.Value == 0)
                {
                    var save = SeasonSave.Load();
                    if (save != null) ApplySeasonCoreServer(save);
                    else Debug.LogWarning("[FENER] Sezona devam istendi ama geçerli kayıt yok → yeni sezon.");
                }
                m_MaxFuel.Value = MaxFuelFor(m_Upgrades.Value);
                m_Fuel.Value = m_MaxFuel.Value;
                m_FuelServer = m_MaxFuel.Value;
                m_NightDuration.Value = DurationSetting;
                m_Quota.Value = Mathf.RoundToInt(b.GetQuota(m_NightIndex.Value, PlayerCount));
                PlayerLife.OnKnockedOutServer += HandleKnockedOutServer;
                ValuableItem.OnBrokenServer += HandleItemBrokenServer;
                m_PendingHubInit = true;
            }
            GameplayModifiers.Apply(m_ActiveModifier.Value, m_Upgrades.Value);
            ApplyPhaseLocal(GamePhase.Hub, m_Phase.Value, true);
        }

        public override void OnNetworkDespawn()
        {
            m_Phase.OnValueChanged -= HandlePhaseChanged;
            m_ActiveModifier.OnValueChanged -= HandleModifierChanged;
            m_Upgrades.OnValueChanged -= HandleUpgradesChanged;
            m_LampOn.OnValueChanged -= HandleLampChanged;
            m_QuotaReached.OnValueChanged -= HandleQuotaReached;
            m_MidnightPassed.OnValueChanged -= HandleMidnight;
            PlayerLife.OnKnockedOutServer -= HandleKnockedOutServer;
            ValuableItem.OnBrokenServer -= HandleItemBrokenServer;
            GameplayModifiers.ResetAll();
            if (m_LocalLockedByUs && PlayerController.Local != null) PlayerController.Local.MovementLocked = false;
            m_LocalLockedByUs = false;
        }

        public override void OnDestroy()
        {
            if (Instance == this) Instance = null;
            base.OnDestroy();
        }

        // [M1] Gece 1–2 = 20 dk, Gece 3 = 25 dk, sonsuz mod 20 dk (GameBalance.GetNightDuration). Test/hata ayıklama:
        // "-nightseconds N" komut satırı argümanı veya sahnedeki nightDurationOverride tüm geceleri N sn yapar.
        float DurationSetting
        {
            get
            {
                if (Playground.IsActive) return PlaygroundNightSeconds; // [PLAYGROUND] saat neredeyse durur
                float dbg = DebugNightSecondsArg;
                if (dbg > 0f) return dbg;
                return nightDurationOverride > 0f ? nightDurationOverride : GameBalance.Current.GetNightDuration(m_NightIndex.Value);
            }
        }
        static float s_DebugNightSeconds = -1f;
        /// <summary>[M1] "-nightseconds N" (test): gece süresi N gerçek sn. Yoksa 0.</summary>
        public static float DebugNightSecondsArg
        {
            get
            {
                if (s_DebugNightSeconds < 0f)
                {
                    s_DebugNightSeconds = 0f;
                    try
                    {
                        var a = Environment.GetCommandLineArgs();
                        for (int i = 0; i + 1 < a.Length; i++)
                            if (a[i] == "-nightseconds" && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) && v >= 10f) s_DebugNightSeconds = v;
                    }
                    catch { }
                }
                return s_DebugNightSeconds;
            }
        }
        /// <summary>[M5] "-startnight N" (test): koşunun ilk gecesi N (1 tabanlı). Yoksa 0.</summary>
        public static int DebugStartNightArg
        {
            get
            {
                try
                {
                    var a = Environment.GetCommandLineArgs();
                    for (int i = 0; i + 1 < a.Length; i++)
                        if (a[i] == "-startnight" && int.TryParse(a[i + 1], out int v) && v >= 1 && v <= 99) return v;
                }
                catch { }
                return 0;
            }
        }
        float MaxFuelFor(int upgrades) => GameBalance.Current.maxFuel + (UpgradeCatalog.Has(upgrades, UpgradeType.BigTank) ? GameBalance.Current.upgradeBigTankFuel : 0f);

        // ---------------------------------------------------------------- güncelleme
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && GamePause.IsPaused) ShiftClocksServer(GamePause.FrozenDelta); // [UI/UX] solo pause freezes the night clock
            if (IsServer) ServerUpdate(Time.deltaTime);
            ClientUpdate(Time.deltaTime);
        }

        /// <summary>[UI/UX] Solo pause: ServerTime keeps running on unscaled time, so push every ServerTime-based clock forward.</summary>
        void ShiftClocksServer(float secs)
        {
            if (secs <= 0f) return;
            if (m_Phase.Value == GamePhase.Night) m_NightStart.Value += secs;
            if (m_PhaseDeadline.Value > 0) m_PhaseDeadline.Value += secs;
            if (m_FaintReviveAt.Value > 0) m_FaintReviveAt.Value += secs;
        }

        void ServerUpdate(float dt)
        {
            if (m_PendingWorldRestore != null) TryRestoreWorldServer(dt); // [v0.15.1 SEZON KAYDI]
            if (m_PendingHubInit)
            {
                m_PendingHubInit = false;
                if (m_Phase.Value == GamePhase.Hub) SafeInvoke(OnHubStartedServer);
            }
            CleanupReadyList();
            FaintTick();

            switch (m_Phase.Value)
            {
                case GamePhase.Night: NightTick(dt); break;
                case GamePhase.Results:
                    if (NetworkManager.ServerTime.Time >= m_PhaseDeadline.Value) ContinueFromResultsServer();
                    break;
                case GamePhase.GameOver:
                    if (NetworkManager.ServerTime.Time >= m_PhaseDeadline.Value) ContinueFromResultsServer();
                    break;
            }
        }

        const float PlaygroundNightSeconds = 3600f;

        /// <summary>[PLAYGROUND] Gece: yakıt hep dolu, fener yanık, başarısızlık/şafak/kota yok; saat %90'a gelince %10'a sarılır.</summary>
        void PlaygroundNightTick()
        {
            if (m_FuelServer < m_MaxFuel.Value) { m_FuelServer = m_MaxFuel.Value; SyncFuel(); }
            if (!m_LampOn.Value) m_LampOn.Value = true;
            if (m_OutServer != 0f || m_OutTimer.Value != 0f) { m_OutServer = 0f; m_OutTimer.Value = 0f; }
            if (NightElapsed > m_NightDuration.Value * 0.9f) m_NightStart.Value = NetworkManager.ServerTime.Time - m_NightDuration.Value * 0.1f;
            TrackFalls();
        }

        /// <summary>[PLAYGROUND] SUNUCU: gece → gündüz (kulübe evresi) sonuç ekranı, kota, ihtar, ışınlama olmadan.</summary>
        public void PlaygroundDayServer()
        {
            if (!IsServer || m_Phase.Value != GamePhase.Night) return;
            m_EndedElapsed.Value = NightElapsed;
            m_LampOn.Value = false;
            m_OutServer = 0f; m_OutTimer.Value = 0f;
            m_ActiveModifier.Value = ModifierType.None;
            GameplayModifiers.Apply(ModifierType.None, m_Upgrades.Value);
            m_Phase.Value = GamePhase.Hub;
            SafeInvoke(OnNightEndedServer, true);
            m_FuelServer = m_MaxFuel.Value; m_Fuel.Value = m_FuelServer;
            m_NightEarnings.Value = 0;
            m_QuotaReached.Value = false;
            m_Ready.Clear();
            SafeInvoke(OnHubStartedServer);
            Debug.Log("[FENER] Playground: gündüz (kulübe evresi)");
        }

        void NightTick(float dt)
        {
            if (Playground.IsActive) { PlaygroundNightTick(); return; } // [PLAYGROUND]
            var b = GameBalance.Current;
            float elapsed = NightElapsed;

            // Yakıt tüketimi
            float drain = b.GetFuelDrain(PlayerCount);
            if (Breakdown.IsTypeActive(BreakdownType.PipeLeak)) drain *= b.leakDrainMultiplier;
            if (m_FuelServer > 0f) m_FuelServer = Mathf.Max(0f, m_FuelServer - drain * dt);
            SyncFuel();

            bool lit = m_FuelServer > 0f;
            if (m_LampOn.Value != lit) m_LampOn.Value = lit;

            // Düşük yakıt uyarısı
            float f01 = m_MaxFuel.Value > 0f ? m_FuelServer / m_MaxFuel.Value : 0f;
            if (!m_LowFuelWarned && f01 < lowFuelFraction && lit)
            {
                m_LowFuelWarned = true;
                Sfx.PlayNet("fuel_low_warning", LighthousePosition);
                BroadcastToast(Loc.Pack("toast.fuelLow"), ToastKind.Warning);
            }
            else if (m_LowFuelWarned && f01 > lowFuelFraction + 0.1f) m_LowFuelWarned = false;

            // Sönük sayaç
            if (!lit)
            {
                if (m_OutServer <= 0f) BroadcastToast(Loc.Pack("toast.lampOut"), ToastKind.Danger);
                m_OutServer += dt;
            }
            else m_OutServer = 0f;
            if (Mathf.Abs(m_OutTimer.Value - m_OutServer) >= 0.1f || (m_OutServer == 0f && m_OutTimer.Value != 0f)) m_OutTimer.Value = m_OutServer;

            // Gece yarısı
            if (!m_MidnightPassed.Value && TimeOfNight01 >= MidnightFraction)
            {
                m_MidnightPassed.Value = true;
                SafeInvoke(OnMidnightServer);
            }

            TrackFalls();

            // Başarısızlık koşulları
            if (m_OutServer >= b.lighthouseOutFailSeconds) { EndNightServer(false, NightFailReason.LampOut); return; }
            // [v0.15.1] Herkes baygın artık geceyi bitirmez → FaintTick (kulübede otomatik diriliş + küçük kesinti).

            // Şafak
            if (elapsed >= m_NightDuration.Value)
            {
                bool quotaOk = m_NightEarnings.Value >= m_Quota.Value;
                bool mailOk = m_MailState.Value != MailState.Crashed; // [POSTA] posta gemisi battıysa gece başarısız (+1 ihtar)
                EndNightServer(quotaOk && mailOk, !mailOk ? NightFailReason.MailShip : (quotaOk ? NightFailReason.None : NightFailReason.QuotaMissed));
            }
        }

        /// <summary>[v0.15.1] SUNUCU: yaşayan bekçi kalmadıysa (gece: hepsi hayalet; kulübe: herhangi bir hayalet — çan yalnız gece çalar)
        /// faintReviveSeconds sonra hayaletler kulübe doğum noktalarında dirilir. Gece ise bayılma sayılır ve gece kazancından
        /// faintPenaltyPerPlayer × oyuncu kesilir (eksiye düşmez; Playground'da ceza yok). Co-op'ta biri yaşıyorsa gece eski yol (Ruh Çanı).
        /// Sonuç/Kovuldunuz evresinde çalışmaz (ContinueFromResultsServer zaten diriltir).</summary>
        void FaintTick()
        {
            var ph = m_Phase.Value;
            bool need = !DebugSuppressAllGhostFail && PlayerController.All.Count > 0 &&
                        (ph == GamePhase.Night ? PlayerLife.AllGhosts : ph == GamePhase.Hub && PlayerLife.GhostCount > 0);
            if (!need) { if (m_FaintReviveAt.Value != 0) m_FaintReviveAt.Value = 0; return; }
            double now = NetworkManager.ServerTime.Time;
            if (m_FaintReviveAt.Value <= 0)
            {
                m_FaintReviveAt.Value = now + Mathf.Max(1f, faintReviveSeconds);
                m_FaintPenalize = ph == GamePhase.Night && !Playground.IsActive;
                if (ph == GamePhase.Night) BroadcastToast(Loc.Pack("toast.allGhosts"), ToastKind.Danger);
                return;
            }
            if (now < m_FaintReviveAt.Value) return;
            m_FaintReviveAt.Value = 0;
            // [0.15.1 publisher] gece HERKES aynı anda baygınsa = başarısız gece + İHTAR (aynı gece tekrar; sonuç ekranı "Devam" diriltir).
            // Playground'da ve kulübe evresinde ihtar yok → kulübede otomatik diriliş.
            if (ph == GamePhase.Night && m_FaintPenalize) { EndNightServer(false, NightFailReason.AllGhosts); return; }
            FaintReviveAllServer(ph == GamePhase.Night, false);
        }

        void FaintReviveAllServer(bool night, bool penalize)
        {
            var spawns = GetPlayerSpawns();
            var ghosts = new List<PlayerController>();
            foreach (var p in PlayerController.All) if (p != null && p.IsGhost && p.Life != null) ghosts.Add(p);
            if (ghosts.Count == 0) return;
            int i = 0;
            foreach (var p in ghosts) { Vector3 pos = spawns[i++ % spawns.Count]; p.Life.ReviveServer(pos, SpawnFacing(pos)); }
            int cut = 0;
            if (night)
            {
                m_Faints++;
                if (penalize)
                {
                    cut = Mathf.Min(Mathf.Max(0, faintPenaltyPerPlayer) * PlayerCount, m_NightEarnings.Value);
                    if (cut > 0)
                    {
                        m_NightEarnings.Value -= cut;
                        m_FaintLost += cut;
                        if (m_QuotaReached.Value && m_NightEarnings.Value < m_Quota.Value) m_QuotaReached.Value = false;
                    }
                }
            }
            BroadcastToast(cut > 0 ? Loc.Pack("toast.faintCut", cut) : Loc.Pack("toast.faintWake"), night ? ToastKind.Warning : ToastKind.Info);
            Debug.Log($"[FENER] Bayılma → kulübede otomatik diriliş ({ghosts.Count} bekçi, gece {night}, kesinti {cut}).");
        }

        /// <summary>Gece yarısı (00:00) gecenin hangi oranına denk gelir.</summary>
        public static float MidnightFraction
        {
            get
            {
                var b = GameBalance.Current;
                float span = b.nightEndHour + 24f - b.nightStartHour; if (span > 24f) span -= 24f;
                return span > 0f ? Mathf.Clamp01((24f - b.nightStartHour) / span) : 0.25f;
            }
        }

        void SyncFuel()
        {
            float cur = m_Fuel.Value;
            if (Mathf.Abs(cur - m_FuelServer) >= 0.05f || (m_FuelServer <= 0f && cur > 0f) || (m_FuelServer >= m_MaxFuel.Value && cur < m_MaxFuel.Value))
                m_Fuel.Value = m_FuelServer;
        }

        void TrackFalls()
        {
            foreach (var p in PlayerController.All)
            {
                if (p == null) continue;
                ulong id = p.OwnerClientId;
                m_Falls.TryGetValue(id, out var ft);
                float y = p.transform.position.y;
                if (p.IsGhost) { ft.air = false; m_Falls[id] = ft; continue; }
                if (!p.IsGrounded)
                {
                    if (!ft.air) { ft.air = true; ft.maxY = y; }
                    else ft.maxY = Mathf.Max(ft.maxY, y);
                }
                else if (ft.air)
                {
                    ft.air = false;
                    float fall = ft.maxY - y;
                    if (fall > 1.5f)
                    {
                        var s = GetStats(id);
                        if (fall > s.longestFall) { s.longestFall = fall; m_Stats[id] = s; }
                    }
                }
                m_Falls[id] = ft;
            }
        }

        void CleanupReadyList()
        {
            if (m_Ready == null || m_Ready.Count == 0) return;
            for (int i = m_Ready.Count - 1; i >= 0; i--)
                if (!NetworkManager.ConnectedClients.ContainsKey(m_Ready[i])) m_Ready.RemoveAt(i);
        }

        // ---------------------------------------------------------------- evre geçişleri (SUNUCU)
        /// <summary>SUNUCU: geceyi başlat. force=false iken herkes hazır değilse başlamaz.</summary>
        public bool StartNightServer(bool force = false)
        {
            if (!IsServer || !IsSpawned || m_Phase.Value != GamePhase.Hub) return false;
            // [DEMO] 3. geceden sonrası tam sürümde: gece başlamaz, mektup yeniden gösterilir
            if (Demo.IsDemo && m_NightIndex.Value >= Demo.LastNight) { DemoEndRpc(); return true; }
            if (!force && !AllReady) return false;
            // [EĞİTİM] kulübe eğitimi son adıma (çan) gelmeden gece başlamaz; zorlama (test) eğitimi kapatır (OnNightStartedServer)
            if (!force && CabinTutorial.BlocksNight) return false;
            var b = GameBalance.Current;
            int pc = PlayerCount;

            // Değiştirici (oylama sonucu) — eşyalar doğmadan önce uygulanmalı
            ModifierType mod = ModifierSystem.Instance != null ? ModifierSystem.Instance.ResolveChosenServer() : ModifierType.None;
            m_ActiveModifier.Value = mod;
            GameplayModifiers.Apply(mod, m_Upgrades.Value);

            m_Quota.Value = Mathf.Max(1, Mathf.RoundToInt(b.GetQuota(m_NightIndex.Value, pc, ModifierCatalog.QuotaMultiplier(mod))));
            m_MaxFuel.Value = MaxFuelFor(m_Upgrades.Value);
            m_FuelServer = Mathf.Min(b.startFuel + (HasUpgrade(UpgradeType.BigTank) ? b.upgradeBigTankFuel : 0f), m_MaxFuel.Value);
            m_Fuel.Value = m_FuelServer;
            m_OutServer = 0f; m_OutTimer.Value = 0f;
            m_FaintReviveAt.Value = 0; m_Faints = 0; m_FaintLost = 0; // [v0.15.1]
            m_LowFuelWarned = false;
            m_NightEarnings.Value = 0;
            m_QuotaReached.Value = false;
            m_MidnightPassed.Value = false;
            m_ShipsSaved.Value = 0; m_ShipsCrashed.Value = 0;
            m_MailHour.Value = -1f; m_MailState.Value = MailState.None; // [POSTA] ShipManager gece başında planlar
            m_ItemsDelivered = m_ItemsBroken = m_Revives = m_Repairs = 0; m_FuelPoured = 0f;
            m_Stats.Clear(); m_Falls.Clear();
            foreach (var p in PlayerController.All) if (p != null) GetStats(p.OwnerClientId);
            m_NightSeed.Value = UnityEngine.Random.Range(1, int.MaxValue);
            m_NightDuration.Value = DurationSetting;
            m_NightStart.Value = NetworkManager.ServerTime.Time;
            m_EndedElapsed.Value = 0f;
            m_Ready.Clear();

            // Herkes canlı başlasın
            var spawns = GetPlayerSpawns();
            int i = 0;
            foreach (var p in PlayerController.All)
            {
                if (p == null) continue;
                if (p.IsGhost && p.Life != null) { var sp = spawns[i++ % spawns.Count]; p.Life.ReviveServer(sp, SpawnFacing(sp)); }
            }

            // [v0.15.1 SEZON KAYDI] kulübe alışverişi/kurulumları da deftere: gece ortasında çıkılırsa bu gecenin kulübesinden devam
            SaveSeasonServer(m_NightIndex.Value, "gece başı");

            m_LampOn.Value = m_FuelServer > 0f;
            m_Phase.Value = GamePhase.Night;
            BroadcastToast(mod != ModifierType.None ? Loc.Pack("toast.nightStartMod", NightNumber, m_Quota.Value, Loc.K(ModifierCatalog.Key(mod))) : Loc.Pack("toast.nightStart", NightNumber, m_Quota.Value), ToastKind.Info);
            SafeInvoke(OnNightStartedServer);
            Debug.Log($"[FENER] Gece {NightNumber} başladı (oyuncu {pc}, kota {m_Quota.Value}, değiştirici {mod}).");
            return true;
        }

        /// <summary>SUNUCU: geceyi bitir (şafak veya başarısızlık).</summary>
        public void EndNightServer(bool success, NightFailReason reason)
        {
            if (!IsServer || m_Phase.Value != GamePhase.Night) return;
            var b = GameBalance.Current;
            m_EndedElapsed.Value = NightElapsed;
            int earnings = m_NightEarnings.Value;
            int kept = success ? earnings : Mathf.FloorToInt(earnings * b.failKeepEarningsFraction);
            m_TeamMoney.Value += kept;
            if (!success) m_Strikes.Value += 1;
            else m_RunNightsSucceeded.Value += 1;
            bool fired = m_Strikes.Value >= b.maxStrikes;
            m_LastNightFailed = !success;
            bool seasonJust = success && !m_SeasonComplete.Value && m_NightIndex.Value + 1 >= b.seasonNights;
            if (seasonJust) m_SeasonComplete.Value = true;

            var data = new ResultData
            {
                success = success,
                failReason = (byte)(success ? NightFailReason.None : reason),
                nightIndex = m_NightIndex.Value,
                earnings = earnings,
                keptEarnings = kept,
                quota = m_Quota.Value,
                teamMoneyAfter = m_TeamMoney.Value,
                strikesAfter = m_Strikes.Value,
                maxStrikes = b.maxStrikes,
                fired = fired,
                seasonCompleted = seasonJust,
                endless = m_NightIndex.Value + 1 > b.seasonNights,
                shipsSaluted = m_ShipsSaved.Value,
                shipsCrashed = m_ShipsCrashed.Value,
                itemsDelivered = m_ItemsDelivered,
                itemsBroken = m_ItemsBroken,
                revives = m_Revives,
                faints = m_Faints, faintLost = m_FaintLost, // [v0.15.1]
                repairs = m_Repairs,
                fuelPoured = m_FuelPoured,
                modifier = (byte)m_ActiveModifier.Value,
                nightSeconds = m_EndedElapsed.Value,
                players = BuildPlayerStats(),
                mailState = (byte)m_MailState.Value, // [POSTA]
                telegramsDone = TelegramDirector.Instance != null ? TelegramDirector.Instance.DoneCount : 0,
                telegramsTotal = TelegramDirector.Instance != null ? TelegramDirector.Instance.IssuedCount : 0,
                catapultHits = BarrelCatapult.Instance != null ? BarrelCatapult.Instance.NightHits : 0, // [M2]
                catapultMisses = BarrelCatapult.Instance != null ? BarrelCatapult.Instance.NightMisses : 0,
                stationsBuiltMask = StationManager.Instance != null ? StationCatalog.MaskOf(StationManager.Instance.CompletedThisNight) : 0u, // [M2 UI] [M4 UI] bit maskesi (taşmaz)
            };
            // [M5] Kör Gece satırı (tutulma + telsiz SOS)
            if (EclipseManager.IsEclipseNight)
            {
                data.eclipse = true;
                data.eclipseDarkSeconds = EclipseManager.Instance != null ? Mathf.RoundToInt(EclipseManager.Instance.DarkSecondsServer) : 0;
                var sos = SosDirector.Instance;
                if (sos != null) { data.sosCalls = (byte)Mathf.Min(255, sos.CallsServer); data.sosAnswered = (byte)Mathf.Min(255, sos.AnsweredServer); data.sosFound = (byte)Mathf.Min(255, sos.FoundServer); data.sosTotal = (byte)Mathf.Min(255, sos.TotalServer); data.sosBonus = sos.BonusServer; }
            }

            // [M6] Büyük Final satırı (3 gemi) + sezon mektubu istatistiği
            data.runNightsOk = m_RunNightsSucceeded.Value;
            var fin = FinaleDirector.Instance;
            if (fin != null && fin.ActiveServer) { data.finale = true; data.finaleShips = fin.PackedShipsServer; }

            m_LampOn.Value = false;
            m_OutServer = 0f; m_OutTimer.Value = 0f;
            m_Phase.Value = fired ? GamePhase.GameOver : GamePhase.Results;
            m_PhaseDeadline.Value = NetworkManager.ServerTime.Time + (fired ? gameOverAutoResetSeconds : resultsAutoContinueSeconds);

            // Gece etkileri biter
            m_ActiveModifier.Value = ModifierType.None;
            GameplayModifiers.Apply(ModifierType.None, m_Upgrades.Value);

            SafeInvoke(OnNightEndedServer, success && !fired);
            NightResultRpc(data);

            // [v0.15.1 SEZON KAYDI] şafak checkpoint'i: başarılı → sıradaki gece, ihtarlı → aynı gece; kovuldunuz → kayıt silinir.
            // 5. gece şafağı (sezon bitti) → kayıt sonsuz mod durumunda kalır (seasonComplete + gece 6).
            m_SeasonNightsPlayed++; if (!success) m_SeasonNightsFailed++;
            m_SeasonEarned += kept; m_SeasonShipsSaluted += m_ShipsSaved.Value; m_SeasonShipsCrashed += m_ShipsCrashed.Value;
            if (fired) { if (SeasonSaveAllowed) SeasonSave.Delete("kovuldunuz"); }
            else SaveSeasonServer(success ? m_NightIndex.Value + 1 : m_NightIndex.Value, success ? "şafak" : "şafak (ihtar)");
            Debug.Log($"[FENER] Gece {data.NightNumber} bitti: {(success ? "BAŞARILI" : "İHTAR (" + reason + ")")}, kazanç {earnings}, kasa {m_TeamMoney.Value}, ihtar {m_Strikes.Value}{(fired ? " → KOVULDUNUZ" : "")}");
        }

        /// <summary>SUNUCU: sonuç ekranından kulübeye geç (host "Devam" veya süre doldu). Kovulduysanız koşuyu sıfırlar.</summary>
        public void ContinueFromResultsServer()
        {
            if (!IsServer) return;
            var ph = m_Phase.Value;
            if (ph != GamePhase.Results && ph != GamePhase.GameOver) return;
            bool demoReplayAfterWin = Demo.IsDemo && ph != GamePhase.GameOver && !m_LastNightFailed; // [DEMO CİLA]
            if (ph == GamePhase.GameOver) ResetRunServer();
            // [A-LİSTESİ] Başarısız gece → AYNI gece tekrar (+1 ihtar zaten EndNightServer'da). Gece numarası ve kota değişmez.
            // 3. ihtarda GameOver → ResetRunServer (1. geceye dönüş).
            // [M1] Demo = tek uzun gece: başarıdan sonra Demo Sonu mektubu (sonuç ekranında) gösterilir, gece ilerlemez →
            // ekip aynı geceyi başka bir değiştiriciyle tekrar oynayabilir ("Bir gece daha").
            else if (!m_LastNightFailed && !(Demo.IsDemo && m_NightIndex.Value + 1 >= Demo.LastNight)) m_NightIndex.Value += 1;
            m_LastNightFailed = false;

            var b = GameBalance.Current;
            m_MaxFuel.Value = MaxFuelFor(m_Upgrades.Value);
            m_FuelServer = m_MaxFuel.Value; m_Fuel.Value = m_FuelServer;
            m_NightEarnings.Value = 0;
            m_QuotaReached.Value = false;
            m_Quota.Value = Mathf.Max(1, Mathf.RoundToInt(b.GetQuota(m_NightIndex.Value, PlayerCount)));
            m_Ready.Clear();

            // Herkes kulübeye: hayaletler dirilir
            var spawns = GetPlayerSpawns();
            int i = 0;
            foreach (var p in PlayerController.All)
            {
                if (p == null) continue;
                Vector3 pos = spawns[i++ % spawns.Count];
                // [QA FIX] Kulübeye dönüşte odanın ortasına bakarak (duvara burun dayamadan)
                Quaternion rot = SpawnFacing(pos);
                if (p.IsGhost && p.Life != null) p.Life.ReviveServer(pos, rot);
                else p.TeleportServer(pos, rot);
            }
            m_Phase.Value = GamePhase.Hub;
            SafeInvoke(OnHubStartedServer);
            if (demoReplayAfterWin) DemoCatapultAdvanceServer();
        }

        /// <summary>[DEMO CİLA → GDD 2b parça parça] Demo "Bir gece daha": kasa + takılı parçalar kalır. Mancınığın SIRADAKİ parçası
        /// (nokta sırası: çerçeve → kol → ağ; ısmarlanmamış ilk tür) kasaya yetmiyorsa küçük avans (en çok Demo.ReplayCatapultAdvanceMax)
        /// → tekrar gecesinde en az bir mancınık parçası kesin alınabilir. Tam mancınık garanti DEĞİL (GDD: demoda 1–2 parça).</summary>
        void DemoCatapultAdvanceServer()
        {
            var sm = StationManager.Instance;
            var cat = sm != null ? sm.Get(StationCatalog.Catapult) : null;
            if (cat == null || cat.IsComplete) return;
            int price = 0;
            foreach (var p in cat.Points)
                if (p != null && !p.IsInstalled && sm.StillNeededOf(cat, p.Part) > 0) { price = StationCatalog.PartPrice(p.Part); break; }
            if (price <= 0) return; // eksik parçaların hepsi zaten ısmarlanmış
            int need = price - m_TeamMoney.Value;
            if (need <= 0) return;
            int add = Mathf.Min(need, Demo.ReplayCatapultAdvanceMax);
            m_TeamMoney.Value += add;
            BroadcastToast(Loc.Pack("demo.replayAdvance", add), ToastKind.Good);
            Debug.Log($"[FENER] Demo tekrarı: mancınık parça avansı +{add} (kasa {m_TeamMoney.Value}/{price})");
        }
        void ResetRunServer()
        {
            m_NightIndex.Value = 0;
            m_TeamMoney.Value = 0;
            m_Strikes.Value = 0;
            m_Upgrades.Value = 0;
            m_SeasonComplete.Value = false;
            m_RunNightsSucceeded.Value = 0;
            m_SeasonNightsPlayed = m_SeasonNightsFailed = m_SeasonEarned = m_SeasonShipsSaluted = m_SeasonShipsCrashed = 0; // [v0.15.1 SEZON KAYDI]
            m_PendingWorldRestore = null;
            m_ActiveModifier.Value = ModifierType.None;
            GameplayModifiers.Apply(ModifierType.None, 0);
            if (ModifierSystem.Instance != null) ModifierSystem.Instance.ClearServer();
            SafeInvoke(OnRunResetServer);
            BroadcastToast(Loc.Pack("toast.newKeepers"), ToastKind.Info);
        }

        /// <summary>Host istemci: sonuç ekranında "Devam".</summary>
        public void RequestContinue() { if (IsSpawned) ContinueRpc(); }

        [Rpc(SendTo.Server)]
        void ContinueRpc(RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != NetworkManager.ServerClientId) return; // sadece host
            ContinueFromResultsServer();
        }

        /// <summary>Host istemci: geceyi başlat (force: hazır olmayanları bekleme).</summary>
        public void RequestStartNight(bool force) { if (IsSpawned) StartNightRpc(force); }

        /// <summary>[DEMO] Tüm istemcilerde "Demo sonu" mektubunu aç (UI dinler).</summary>
        public static event System.Action OnDemoEndRequested;
        [Rpc(SendTo.ClientsAndHost)]
        void DemoEndRpc() { try { OnDemoEndRequested?.Invoke(); } catch (System.Exception e) { Debug.LogException(e); } }

        [Rpc(SendTo.Server)]
        void StartNightRpc(bool force, RpcParams rp = default)
        {
            if (rp.Receive.SenderClientId != NetworkManager.ServerClientId) return;
            if (!StartNightServer(force) && !force)
                BroadcastToast(Loc.Pack("toast.notReady", ReadyCount, PlayerCount), ToastKind.Warning);
        }

        // ---------------------------------------------------------------- hazır
        public void SetReadyServer(ulong clientId, bool ready)
        {
            if (!IsServer || m_Phase.Value != GamePhase.Hub) return;
            bool has = IsReady(clientId);
            if (ready && !has) m_Ready.Add(clientId);
            else if (!ready && has) m_Ready.Remove(clientId);
        }

        /// <summary>Yerel oyuncu: hazır durumunu değiştir (UI için).</summary>
        public void RequestSetReady(bool ready) { if (IsSpawned) SetReadyRpc(ready); }

        [Rpc(SendTo.Server)]
        void SetReadyRpc(bool ready, RpcParams rp = default) => SetReadyServer(rp.Receive.SenderClientId, ready);

        // ---------------------------------------------------------------- ekonomi / yakıt API (SUNUCU)
        /// <summary>SUNUCU: gece kazancına ekle. delivery=true ise oyuncunun teslim istatistiğine yazılır.</summary>
        public void AddEarningsServer(int amount, ulong clientId, bool delivery)
        {
            if (!IsServer || amount <= 0) return;
            m_NightEarnings.Value += amount;
            if (delivery)
            {
                m_ItemsDelivered++;
                if (clientId != ulong.MaxValue)
                {
                    var s = GetStats(clientId); s.akceDelivered += amount; s.itemsDelivered++; m_Stats[clientId] = s;
                }
            }
            if (!m_QuotaReached.Value && m_Phase.Value == GamePhase.Night && m_NightEarnings.Value >= m_Quota.Value)
            {
                m_QuotaReached.Value = true;
                BroadcastToast(Loc.Pack("toast.quotaDone"), ToastKind.Good);
            }
        }

        /// <summary>SUNUCU: fenere yakıt ekle; kabul edilen miktarı döndürür (depo doluysa daha az).</summary>
        public float AddFuelServer(float amount, ulong clientId)
        {
            if (!IsServer || amount <= 0f) return 0f;
            float space = Mathf.Max(0f, m_MaxFuel.Value - m_FuelServer);
            float add = Mathf.Min(space, amount);
            if (add <= 0f) return 0f;
            bool wasOut = m_FuelServer <= 0f;
            m_FuelServer += add;
            m_FuelPoured += add;
            if (clientId != ulong.MaxValue) { var s = GetStats(clientId); s.fuelPoured += add; m_Stats[clientId] = s; }
            SyncFuel();
            if (wasOut && m_Phase.Value == GamePhase.Night)
            {
                m_LampOn.Value = true;
                m_OutServer = 0f; m_OutTimer.Value = 0f;
                BroadcastToast(Loc.Pack("toast.lampRelit"), ToastKind.Good);
            }
            return add;
        }

        /// <summary>SUNUCU: yakıt düş (Ruh Çanı vb.).</summary>
        public void ConsumeFuelServer(float amount)
        {
            if (!IsServer || amount <= 0f) return;
            m_FuelServer = Mathf.Max(0f, m_FuelServer - amount);
            SyncFuel();
        }

        /// <summary>SUNUCU: takım kasasından harca (dükkân). Yetmiyorsa false.</summary>
        public bool TrySpendServer(int amount)
        {
            if (!IsServer || amount < 0 || m_TeamMoney.Value < amount) return false;
            m_TeamMoney.Value -= amount;
            return true;
        }

        /// <summary>SUNUCU: yükseltme ekle (Shop çağırır).</summary>
        public void AddUpgradeServer(UpgradeType u)
        {
            if (!IsServer) return;
            m_Upgrades.Value |= UpgradeCatalog.Bit(u);
            GameplayModifiers.Apply(m_ActiveModifier.Value, m_Upgrades.Value);
            if (u == UpgradeType.BigTank && m_Phase.Value != GamePhase.Night)
            {
                m_MaxFuel.Value = MaxFuelFor(m_Upgrades.Value);
                m_FuelServer = m_MaxFuel.Value; m_Fuel.Value = m_FuelServer;
            }
        }

        public void RecordRepairServer(ulong clientId) { if (!IsServer) return; m_Repairs++; if (clientId != ulong.MaxValue) { var s = GetStats(clientId); s.repairs++; m_Stats[clientId] = s; } }
        public void RecordReviveServer(ulong reviver) { if (!IsServer) return; m_Revives++; if (reviver != ulong.MaxValue) { var s = GetStats(reviver); s.revivesGiven++; m_Stats[reviver] = s; } }
        /// <summary>[TELGRAF+OMUZ] SUNUCU: omuz atma isabeti ("Gecenin Tokatçısı").</summary>
        /// <summary>[M2] Mancınıkla fırlatılan oyuncu (vardiya raporu "Gecenin Uçan Bekçisi").</summary>
        public void RecordLaunchServer(ulong rider) { if (!IsServer || rider == ulong.MaxValue) return; var s = GetStats(rider); s.launches++; m_Stats[rider] = s; }
        /// <summary>[İDDİA] SUNUCU: mancınık iddiası sonucu (net akçe, + kazanç / − kayıp) → "Gecenin İddiacısı".</summary>
        public void RecordBetServer(ulong bettor, int net) { if (!IsServer || bettor == ulong.MaxValue) return; var s = GetStats(bettor); s.betNet += net; m_Stats[bettor] = s; }
        /// <summary>[İDDİA] SUNUCU: iddia hesabını kasaya işle (+ kazanç / − kayıp). Kasa eksiye düşmez.</summary>
        public void ApplyBetServer(int delta) { if (IsServer && delta != 0) m_TeamMoney.Value = Mathf.Max(0, m_TeamMoney.Value + delta); }
        public void RecordBashServer(ulong attacker) { if (!IsServer || m_Phase.Value != GamePhase.Night || attacker == ulong.MaxValue) return; var s = GetStats(attacker); s.bashes++; m_Stats[attacker] = s; }
        /// <summary>[ŞİŞ] SUNUCU: şiş yendi (kızarmış → "Gecenin Aşçısı", yanık → "Kömür Ustası"). Yalnız gece sayılır.</summary>
        public void RecordSkewerEatenServer(ulong eater, bool cooked, bool burnt)
        {
            if (!IsServer || m_Phase.Value != GamePhase.Night || eater == ulong.MaxValue || (!cooked && !burnt)) return;
            var s = GetStats(eater); if (cooked) s.skewersCooked++; if (burnt) s.skewersBurnt++; m_Stats[eater] = s;
        }
        public void RecordShipServer(bool saluted) { if (!IsServer) return; if (saluted) m_ShipsSaved.Value++; else m_ShipsCrashed.Value++; }

        void HandleKnockedOutServer(PlayerController p, string cause)
        {
            if (p == null || m_Phase.Value != GamePhase.Night) return;
            var s = GetStats(p.OwnerClientId); s.deaths++; m_Stats[p.OwnerClientId] = s;
            BroadcastToast(Loc.Pack(cause == "wraith" ? "toast.caughtWraith" : "toast.knockedOut", p.Nickname), ToastKind.Danger);
        }

        void HandleItemBrokenServer(ValuableItem item, ulong lastHolder)
        {
            if (m_Phase.Value != GamePhase.Night) return;
            m_ItemsBroken++;
            if (lastHolder != ulong.MaxValue && NetworkManager.ConnectedClients.ContainsKey(lastHolder))
            {
                var s = GetStats(lastHolder); s.itemsBroken++; m_Stats[lastHolder] = s;
            }
        }

        PlayerNightStats GetStats(ulong id)
        {
            if (m_Stats.TryGetValue(id, out var s)) return s;
            s = new PlayerNightStats { clientId = id, name = new Unity.Collections.FixedString64Bytes(SafeName(id)) };
            m_Stats[id] = s;
            return s;
        }

        static string SafeName(ulong id)
        {
            var p = PlayerController.Get(id);
            string n = p != null ? p.Nickname : "Bekçi " + id;
            while (System.Text.Encoding.UTF8.GetByteCount(n) > 60 && n.Length > 1) n = n.Substring(0, n.Length - 1);
            return n;
        }

        PlayerNightStats[] BuildPlayerStats()
        {
            foreach (var p in PlayerController.All) if (p != null) GetStats(p.OwnerClientId);
            var list = new List<PlayerNightStats>();
            foreach (var kv in m_Stats)
            {
                var s = kv.Value;
                var p = PlayerController.Get(kv.Key);
                if (p != null) s.name = new Unity.Collections.FixedString64Bytes(SafeName(kv.Key));
                list.Add(s);
            }
            return list.ToArray();
        }

        // ---------------------------------------------------------------- yardımcılar
        public Vector3 LighthousePosition => Lighthouse.Instance != null ? Lighthouse.Instance.LampPosition : IslandAnchors.LighthouseBeamPivot;

        /// <summary>Kulübe doğum noktasında bakılacak yön: odanın ortası.</summary>
        public static Quaternion SpawnFacing(Vector3 pos)
        {
            Vector3 d = IslandAnchors.CabinBase + new Vector3(0f, 0f, 0.8f) - pos; d.y = 0f;
            return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d.normalized) : Quaternion.identity;
        }

        /// <summary>Kulübe doğum noktaları (en az 1).</summary>
        public List<Vector3> GetPlayerSpawns()
        {
            var l = new List<Vector3>();
            Transform root = playerSpawnPoints;
            if (root == null) { var go = GameObject.Find("SpawnPoints/Players"); if (go != null) root = go.transform; }
            if (root != null) foreach (Transform c in root) l.Add(c.position + Vector3.up * 0.1f);
            if (l.Count == 0) foreach (var p in IslandAnchors.PlayerSpawns) l.Add(p + Vector3.up * 0.1f);
            return l;
        }

        /// <summary>SUNUCU: herkese bildirim.</summary>
        public void BroadcastToast(string text, ToastKind kind)
        {
            if (!IsServer || !IsSpawned || string.IsNullOrEmpty(text)) return;
            ToastRpc(text, (byte)kind);
        }

        /// <summary>SUNUCU: tek oyuncuya bildirim.</summary>
        public void ToastToClient(ulong clientId, string text, ToastKind kind)
        {
            if (!IsServer || !IsSpawned || string.IsNullOrEmpty(text)) return;
            ToastTargetRpc(text, (byte)kind, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.ClientsAndHost)]
        void ToastRpc(string text, byte kind) => GameplayEvents.RaiseToast(text, (ToastKind)kind);

        [Rpc(SendTo.SpecifiedInParams)]
        void ToastTargetRpc(string text, byte kind, RpcParams rp) => GameplayEvents.RaiseToast(text, (ToastKind)kind);

        /// <summary>SUNUCU: herkeste uçan yazı ("+45 akçe").</summary>
        public void ShowFloatingTextServer(Vector3 pos, string text, Color color)
        {
            if (!IsServer || !IsSpawned) return;
            FloatingTextRpc(pos, text, color);
        }

        [Rpc(SendTo.ClientsAndHost)]
        void FloatingTextRpc(Vector3 pos, string text, Color color) => FloatingTextEvents.Show(pos, text, color);

        /// <summary>SUNUCU: herkeste başarı aç (ör. gemi kazası).</summary>
        public void GrantAchievementAllServer(string id) { if (IsServer && IsSpawned) AchievementRpc(id); }
        /// <summary>SUNUCU: tek oyuncuya başarı aç (ör. diriltme).</summary>
        public void GrantAchievementServer(ulong clientId, string id) { if (IsServer && IsSpawned) AchievementTargetRpc(id, RpcTarget.Single(clientId, RpcTargetUse.Temp)); }

        [Rpc(SendTo.ClientsAndHost)]
        void AchievementRpc(string id) => Achievements.Grant(id);

        [Rpc(SendTo.SpecifiedInParams)]
        void AchievementTargetRpc(string id, RpcParams rp) => Achievements.Grant(id);

        static void SafeInvoke(Action a) { try { a?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
        static void SafeInvoke<T>(Action<T> a, T v) { try { a?.Invoke(v); } catch (Exception e) { Debug.LogException(e); } }

        // ---------------------------------------------------------------- debug / test (SUNUCU)
        /// <summary>Test: yakıtı doğrudan ayarla.</summary>
        public void DebugSetFuelServer(float fuel) { if (!IsServer) return; m_FuelServer = Mathf.Clamp(fuel, 0f, m_MaxFuel.Value); SyncFuel(); m_Fuel.Value = m_FuelServer; }
        /// <summary>Test: gecenin geçen süresini ayarla (sn).</summary>
        public void DebugSetElapsedServer(float elapsed) { if (!IsServer || m_Phase.Value != GamePhase.Night) return; m_NightStart.Value = NetworkManager.ServerTime.Time - elapsed; }
        public void DebugAddMoneyServer(int amount) { if (IsServer) m_TeamMoney.Value = Mathf.Max(0, m_TeamMoney.Value + amount); }
        public float ServerFuel => m_FuelServer;

        // ---------------------------------------------------------------- [v0.15.1] SEZON KAYDI (SUNUCU)
        // Kayıt yalnız host'ta: Core/SeasonSave (dosya), Gameplay/SeasonSaveWorld (kurulum/ağaç/depo/mancınık). Hepsi NetworkVariable →
        // geç katılan arkadaş yüklenen durumu normal senkronla görür.
        SeasonSaveData m_PendingWorldRestore;
        float m_RestoreWait;
        int m_SeasonNightsPlayed, m_SeasonNightsFailed, m_SeasonEarned, m_SeasonShipsSaluted, m_SeasonShipsCrashed;

        /// <summary>Bu oturumda sezon kaydı okunur/yazılır mı (demo/playground/test/batch → hayır; GameplayTest ProfileUpdatesEnabled=false).</summary>
        public static bool SeasonSaveAllowed => SeasonSave.Enabled && ProfileUpdatesEnabled && !Demo.IsDemo && !Playground.IsActive;

        /// <summary>SUNUCU (OnNetworkSpawn): kaydın çekirdek alanları. Dünya durumu ilk sunucu karelerinde (TryRestoreWorldServer).</summary>
        void ApplySeasonCoreServer(SeasonSaveData d)
        {
            m_NightIndex.Value = Mathf.Clamp(d.nightIndex, 0, 98);
            m_TeamMoney.Value = Mathf.Max(0, d.teamMoney);
            m_Strikes.Value = Mathf.Clamp(d.strikes, 0, Mathf.Max(0, GameBalance.Current.maxStrikes - 1));
            m_Upgrades.Value = d.upgrades;
            m_SeasonComplete.Value = d.seasonComplete || d.nightIndex >= GameBalance.Current.seasonNights;
            m_RunNightsSucceeded.Value = Mathf.Max(0, d.runNightsSucceeded);
            m_SeasonNightsPlayed = d.nightsPlayed; m_SeasonNightsFailed = d.nightsFailed; m_SeasonEarned = d.totalEarned;
            m_SeasonShipsSaluted = d.totalShipsSaluted; m_SeasonShipsCrashed = d.totalShipsCrashed;
            m_LastNightFailed = false;
            m_PendingWorldRestore = d;
            m_RestoreWait = 0f;
            Debug.Log($"[FENER] Sezon kaydı yüklendi: {d.NightNumber}. gece kulübesi, kasa {d.teamMoney}, ihtar {d.strikes}, yükseltme 0x{d.upgrades:X}, sonsuz {m_SeasonComplete.Value} (kayıt {d.savedAt}).");
        }

        void TryRestoreWorldServer(float dt)
        {
            m_RestoreWait += dt;
            bool ready = SeasonSaveWorld.WorldReady;
            if (!ready && m_RestoreWait < 8f) return; // sahne nesneleri henüz doğmadıysa bekle (en çok 8 sn)
            var d = m_PendingWorldRestore;
            m_PendingWorldRestore = null;
            try { SeasonSaveWorld.ApplyServer(d); }
            catch (Exception e) { Debug.LogException(e); }
            BroadcastToast(Loc.Pack(d.seasonComplete ? "season.toastLoadedEndless" : "season.toastLoaded", d.NightNumber), ToastKind.Info);
        }

        /// <summary>SUNUCU: şu anki sezon durumunu deftere yaz. nightIndexToSave = yüklenince başlanacak gece (0 tabanlı).</summary>
        void SaveSeasonServer(int nightIndexToSave, string why)
        {
            if (!IsServer || !SeasonSaveAllowed) return;
            try
            {
                var d = new SeasonSaveData
                {
                    nightIndex = nightIndexToSave,
                    teamMoney = m_TeamMoney.Value,
                    strikes = m_Strikes.Value,
                    upgrades = m_Upgrades.Value,
                    seasonComplete = m_SeasonComplete.Value,
                    runNightsSucceeded = m_RunNightsSucceeded.Value,
                    nightsPlayed = m_SeasonNightsPlayed,
                    nightsFailed = m_SeasonNightsFailed,
                    totalEarned = m_SeasonEarned,
                    totalShipsSaluted = m_SeasonShipsSaluted,
                    totalShipsCrashed = m_SeasonShipsCrashed,
                };
                SeasonSaveWorld.CaptureServer(d);
                if (SeasonSave.Write(d)) Debug.Log($"[FENER] Sezon kaydı ({why}).");
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Sezon kaydı hazırlanamadı: " + e.Message); }
        }

        // ---------------------------------------------------------------- istemci tarafı
        void HandlePhaseChanged(GamePhase prev, GamePhase cur) => ApplyPhaseLocal(prev, cur, false);

        void ApplyPhaseLocal(GamePhase prev, GamePhase cur, bool initial)
        {
            if (!initial)
            {
                switch (cur)
                {
                    case GamePhase.Night: Sfx.PlayUI("night_start"); break;
                    case GamePhase.Results: Sfx.PlayUI("dawn"); break;
                }
            }
            var local = PlayerController.Local;
            bool lockMove = lockMovementDuringResults && (cur == GamePhase.Results || cur == GamePhase.GameOver);
            if (local != null)
            {
                if (lockMove) { local.MovementLocked = true; m_LocalLockedByUs = true; }
                else if (m_LocalLockedByUs) { local.MovementLocked = false; m_LocalLockedByUs = false; }
            }
            UpdateLighting(true);
            UpdateMood();
            try { OnPhaseChanged?.Invoke(prev, cur); } catch (Exception e) { Debug.LogException(e); }
        }

        void HandleModifierChanged(ModifierType a, ModifierType b) { GameplayModifiers.Apply(b, m_Upgrades.Value); UpdateLighting(true); }
        void HandleUpgradesChanged(int a, int b) => GameplayModifiers.Apply(m_ActiveModifier.Value, b);
        void HandleLampChanged(bool a, bool b)
        {
            // Fener yanınca (gece başı / yeniden yakıt) ve sönünce (yakıt bitti / şafak) lambanın yanında ses
            Sfx.Play(b ? "lamp_on" : "lamp_off", LighthousePosition);
            GameplayEvents.RaiseLampChanged(b);
        }
        void HandleQuotaReached(bool a, bool b) { if (b) { Sfx.PlayUI("quota_reached"); GameplayEvents.RaiseQuotaReached(); } }
        void HandleMidnight(bool a, bool b) { if (b) GameplayEvents.RaiseMidnight(); }

        [Rpc(SendTo.ClientsAndHost)]
        void NightResultRpc(ResultData data)
        {
            LastResult = data;
            HasLastResult = true;
            Sfx.PlayUI(data.fired ? "fired" : (data.success ? "success_jingle" : "fail_jingle"));
            UpdateLocalProfile(data);
            try { OnNightResult?.Invoke(data); } catch (Exception e) { Debug.LogException(e); }
        }

        void UpdateLocalProfile(ResultData data)
        {
            if (!ProfileUpdatesEnabled) return;
            try
            {
                var prof = LocalProfile.Current;
                ulong me = NetworkManager.LocalClientId;
                data.TryGetPlayer(me, out var mine);
                prof.ModifyStats(s =>
                {
                    s.nightsPlayed++;
                    if (data.success) s.nightsSucceeded++; else s.nightsFailed++;
                    if (data.fired) s.timesFired++;
                    if (data.seasonCompleted) s.seasonsCompleted++;
                    s.itemsDelivered += mine.itemsDelivered;
                    s.moneyEarned += mine.akceDelivered;
                    s.itemsBroken += mine.itemsBroken;
                    s.fuelPoured += mine.fuelPoured;
                    s.repairsDone += mine.repairs;
                    s.shipsSaluted += data.shipsSaluted;
                    s.revivesGiven += mine.revivesGiven;
                }, false);
                if (data.success) Achievements.Grant(Achievements.FirstNight, false);
                if (data.seasonCompleted) Achievements.Grant(Achievements.Season, false);
                if (data.fired) Achievements.Grant(Achievements.Fired, false);
                if (mine.akceDelivered >= Achievements.RichThreshold) Achievements.Grant(Achievements.Rich, false);
                prof.Save();
            }
            catch (Exception e) { Debug.LogWarning("[FENER] Profil güncellenemedi: " + e.Message); }
        }

        void ClientUpdate(float dt)
        {
            m_MoodTimer -= dt;
            if (m_MoodTimer <= 0f) { m_MoodTimer = 0.3f; UpdateMood(); }
            m_LightingTimer -= dt;
            if (m_LightingTimer <= 0f) { m_LightingTimer = 0.5f; UpdateLighting(false); }
            ObjectiveTracker.Tick(this, dt);
        }

        void LateUpdate()
        {
            // Kalın Sis: sis yoğunluğunu DayNightLighting'in değerinin üstüne çıkar
            if (!IsSpawned || !driveLighting || m_Lighting == null) return;
            if (m_ActiveModifier.Value == ModifierType.ThickFog && m_Phase.Value == GamePhase.Night)
            {
                float t = Mathf.SmoothStep(0f, 1f, m_Lighting.NightBlend);
                RenderSettings.fogDensity = Mathf.Lerp(m_Lighting.DuskPreset.fogDensity, m_Lighting.NightPreset.fogDensity, t) * 1.8f;
            }
        }

        void UpdateMood()
        {
            if (!driveAudioMood) return;
            AudioMood mood;
            switch (m_Phase.Value)
            {
                case GamePhase.Night: mood = IsTense() ? AudioMood.NightTense : AudioMood.Night; break;
                case GamePhase.Results: mood = AudioMood.Results; break;
                case GamePhase.GameOver: mood = AudioMood.GameOver; break;
                default: mood = AudioMood.Hub; break;
            }
            AmbienceController.SetMood(mood);
        }

        /// <summary>Gergin an: yakıt az, fener sönük veya hortlak yerel oyuncuya yakın.</summary>
        public bool IsTense()
        {
            if (m_Phase.Value != GamePhase.Night) return false;
            if (!m_LampOn.Value || Fuel01 < lowFuelFraction) return true;
            var local = PlayerController.Local;
            if (local == null) return false;
            Vector3 p = local.transform.position;
            float r2 = tenseWraithDistance * tenseWraithDistance;
            foreach (var w in Fener.AI.FogWraith.All)
                if (w != null && w.IsVisibleThreat && (w.transform.position - p).sqrMagnitude < r2) return true;
            return false;
        }

        void UpdateLighting(bool phaseChanged)
        {
            if (!driveLighting) return;
            if (m_Lighting == null)
            {
                m_LightingSearchTimer -= 0.5f;
                if (m_LightingSearchTimer > 0f && !phaseChanged) return;
                m_LightingSearchTimer = 3f;
                m_Lighting = FindFirstObjectByType<DayNightLighting>();
                if (m_Lighting == null) return;
                phaseChanged = true;
            }
            float target;
            switch (m_Phase.Value)
            {
                case GamePhase.Night:
                    {
                        float baseNight = m_ActiveModifier.Value == ModifierType.Moonlight ? 0.72f : 1f;
                        float t = TimeOfNight01;
                        // 05:00'ten sonra ufuk ağarır
                        target = t < 0.88f ? baseNight : Mathf.Lerp(baseNight, 0.45f, Mathf.InverseLerp(0.88f, 1f, t));
                        break;
                    }
                case GamePhase.Results: target = 0.15f; break;
                case GamePhase.GameOver: target = 0.6f; break;
                default: target = 0f; break;
            }
            if (phaseChanged) m_Lighting.TransitionTo(target, lightingTransitionSeconds);
            else if (Mathf.Abs(m_Lighting.NightBlend - target) > 0.02f && m_Phase.Value == GamePhase.Night && TimeOfNight01 >= 0.88f)
                m_Lighting.TransitionTo(target, 0.5f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null; OnPhaseChanged = null; OnNightResult = null;
            OnNightStartedServer = null; OnNightEndedServer = null; OnHubStartedServer = null; OnMidnightServer = null; OnRunResetServer = null;
            HasLastResult = false; LastResult = default; ProfileUpdatesEnabled = true; DebugSuppressAllGhostFail = false;
        }
    }
}
