// HUD bağlayıcısı: her kare NightManager / yerel oyuncu / ses / hedeflerden değer okur ve HUD görünümlerine verir.
// Demo modunda (önizleme) oyuna bağlanmaz; ApplyDemo sahte değerler basar.
using System.Collections.Generic;
using Fener.Core;
using Fener.Gameplay;
using Fener.Items;
using Fener.Network;
using Fener.Player;
using Fener.Voice;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class HudController : UIWidget
    {
        [Tooltip("HUD'un bağlı olduğu Canvas")] public Canvas canvas;
        [Tooltip("Dünya bağlı katman (ekran ortasına sabitli, tam ekran)")] public RectTransform worldLayer;
        [Tooltip("Ekranlar açıkken soluklaşan ana HUD grubu")] public CanvasGroup mainGroup;
        public UISkin skin;

        public FuelGaugeView fuel = new FuelGaugeView();
        public WatchView watch = new WatchView();
        public QuotaSlipView slip = new QuotaSlipView();
        public ObjectiveNoteView objectives = new ObjectiveNoteView();
        public PromptView prompt = new PromptView();
        public CrosshairView crosshair = new CrosshairView();
        public StaminaView stamina = new StaminaView();
        public ToolSlotsView tools = new ToolSlotsView();
        public GhostHudView ghost = new GhostHudView();
        public VoiceView voice = new VoiceView();
        public BannerView warning = new BannerView();
        public HubView hub = new HubView();
        public ToastFeedView toasts = new ToastFeedView();
        public FloatingTextView floating = new FloatingTextView();
        public PingView pings = new PingView();
        public NameplateView plates = new NameplateView();
        [Tooltip("[POLISH] İlk gece rehberi fişi")] public TutorialSlipView tutorial = new TutorialSlipView();
        readonly FirstNightGuide m_Guide = new FirstNightGuide();
        readonly CabinTutorialHud m_CabinTut = new CabinTutorialHud(); // [EĞİTİM]
        readonly EclipseIntroHud m_EclipseIntro = new EclipseIntroHud(); // [M5] Kör Gece girişi
        [Tooltip("[POLISH] Bağlama duyarlı hedef işareti")] public DestinationMarkerView dest = new DestinationMarkerView();
        [Tooltip("[TELGRAF+OMUZ] Müdürlük telgraf şeridi (yeni telgraf gelince daktiloyla akar)")] public TelegramStrip telegram;
        [Tooltip("[M1] Posta gemisi yön işareti (ufuk bandı)")] public ShipBearingView shipBearing = new ShipBearingView();
        [Tooltip("[M2 UI] İstasyon etiketi (kota fişinin altında)")] public StationTagView stationTag = new StationTagView();
        [Tooltip("[M2 UI] Mancınık nişan/gerginlik okuması (yalnız çark/mandal/ip kullanılırken)")] public CatapultGaugeView catapultGauge = new CatapultGaugeView();
        [Tooltip("[M3 UI] Vinç / sapan / düdük yayı / yağlayıcı okuması (yalnız onlarla etkileşirken)")] public InstallGaugeView installGauge = new InstallGaugeView();
        float m_ToastBaseY = float.NaN;

        [Tooltip("Önizleme/demo: oyun verisine bağlanma")] public bool demoMode;

        /// <summary>Sonuç/dükkân gibi ekranlar açık: ana HUD gizlenir.</summary>
        public bool Covered { get; set; }
        public bool InputLocked { get; set; }

        readonly List<ObjectiveNoteView.Line> m_Lines = new List<ObjectiveNoteView.Line>();
        readonly List<PlateData> m_Plates = new List<PlateData>();
        readonly Dictionary<ulong, (float t, bool occ)> m_Occlusion = new Dictionary<ulong, (float, bool)>();
        float m_PingReadyAt, m_ToolHintTimer, m_CoverAlpha = 1f;
        int m_LastSelected = -2;
        float m_PocketHintTimer; int m_LastPocketTotal; // [CEP]
        Camera m_DemoCam;

        [Tooltip("İsim etiketi temel ölçeği")] public float plateScale = 0.82f;
        [Tooltip("Uçan para yazısı temel ölçeği")] public float floatScale = 0.8f;

        struct Scaled { public RectTransform rt; public Vector2 pos; public Vector3 scale; }
        readonly List<Scaled> m_Scaled = new List<Scaled>();
        float m_AppliedScale = -1f;
        Canvas m_OwnCanvas;

        protected override void OnInit()
        {
            if (skin != null) UISkin.Current = skin;
            m_OwnCanvas = GetComponent<Canvas>();
            m_Scaler = GetComponentInParent<UnityEngine.UI.CanvasScaler>(true); // HUD iç içe tuval: kök ölçekleyici (arayüz boyutu tüm ada arayüzüne uygulanır)
            if (m_Scaler != null && m_Scaler.uiScaleMode == UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize) m_BaseRef = m_Scaler.referenceResolution; else m_Scaler = null;
            if (m_OwnCanvas != null) m_OwnCanvas.pixelPerfect = true; // [B05-1]
            SharpenTexts();
            CollectScaled(mainGroup != null ? mainGroup.transform : null);
            if (toasts.root != null) Add(toasts.root);
        }

        UnityEngine.UI.CanvasScaler m_Scaler; Vector2 m_BaseRef;

        /// <summary>[B05-1] Küçük HUD yazıları: en az 14 punto, tam sayı boyut, best-fit kapalı (best-fit ara boyutlarda bulanıklaşıyordu).</summary>
        void SharpenTexts()
        {
            foreach (var tx in GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (tx == null) continue;
                if (tx.resizeTextForBestFit) { tx.fontSize = Mathf.Max(tx.resizeTextMaxSize > 0 ? Mathf.Min(tx.fontSize, tx.resizeTextMaxSize) : tx.fontSize, 14); tx.resizeTextForBestFit = false; tx.horizontalOverflow = HorizontalWrapMode.Wrap; tx.verticalOverflow = VerticalWrapMode.Overflow; }
                if (tx.fontSize < 14) tx.fontSize = 14;
            }
        }

        void CollectScaled(Transform parent)
        {
            if (parent == null) return;
            foreach (Transform c in parent) if (c is RectTransform r && r != warning.root) Add(r);
        }

        void Add(RectTransform r) { m_Scaled.Add(new Scaled { rt = r, pos = r.anchoredPosition, scale = r.localScale }); }

        /// <summary>HUD boyutunu uygular (Ayarlar → Arayüz boyutu). Köşedeki öğeler kenara yapışık kalır.</summary>
        void ApplyScale(float s)
        {
            if (Mathf.Approximately(s, m_AppliedScale)) return;
            m_AppliedScale = s;
            // [B05-1] keskin yazı: HUD boyutu öğelerin localScale'ı yerine CanvasScaler referans çözünürlüğüyle uygulanır
            // (yazı ölçeklenmiş dokudan küçültülmez, doğru piksel boyutunda rasterize edilir).
            if (m_Scaler != null)
            {
                m_Scaler.referenceResolution = m_BaseRef / Mathf.Max(0.5f, s);
                foreach (var e in m_Scaled) { if (e.rt == null) continue; e.rt.localScale = e.scale; e.rt.anchoredPosition = e.pos; if (e.rt == fuel.root) fuel.SetBasePosition(e.pos); }
                warning.Scale = 1f;
                return;
            }
            foreach (var e in m_Scaled)
            {
                if (e.rt == null) continue;
                e.rt.localScale = e.scale * s;
                e.rt.anchoredPosition = e.pos * s;
                if (e.rt == fuel.root) fuel.SetBasePosition(e.pos * s);
            }
            warning.Scale = s;
        }

        void OnEnable()
        {
            GameplayEvents.OnToast += HandleToast;
            FloatingTextEvents.OnShow += HandleFloat;
            PingSystem.OnPing += HandlePing;
            GameplayEvents.OnColdWater += HandleCold;
            TelegramDirector.OnTelegramReceived += HandleTelegram;
            NightManager.OnMailWarning += HandleMailWarning;
            NightManager.OnMailNotice += HandleMailNotice;
            StationManager.OnTelegraph += HandleStationTelegraph; // [M2] istasyon telgrafı (Gece 1 boru parçaları)
            StationManager.OnPointInstalled += HandlePointInstalled; // [M2 UI]
            StationManager.OnInstallationCompleted += HandleInstallCompleted;
            if (!demoMode && Application.isPlaying)
                foreach (var t in GameplayEvents.RecentToasts) if (Time.unscaledTime - t.time < 4f) HandleToast(t);
        }

        void OnDisable()
        {
            GameplayEvents.OnToast -= HandleToast;
            FloatingTextEvents.OnShow -= HandleFloat;
            PingSystem.OnPing -= HandlePing;
            GameplayEvents.OnColdWater -= HandleCold;
            TelegramDirector.OnTelegramReceived -= HandleTelegram;
            NightManager.OnMailWarning -= HandleMailWarning;
            NightManager.OnMailNotice -= HandleMailNotice;
            StationManager.OnTelegraph -= HandleStationTelegraph;
            StationManager.OnPointInstalled -= HandlePointInstalled;
            StationManager.OnInstallationCompleted -= HandleInstallCompleted;
            m_Guide.Unhook();
        }

        static int StationIndex(Installation inst)
        {
            var sm = StationManager.Instance;
            if (sm == null || inst == null) return -1;
            var list = sm.Installations;
            for (int i = 0; i < list.Count; i++) if (list[i] == inst) return i;
            return -1;
        }
        void HandlePointInstalled(Installation inst, int point) { if (!demoMode && inst != null && !inst.IsComplete) stationTag.Flash(StationIndex(inst), false); }
        void HandleInstallCompleted(Installation inst) { if (!demoMode) stationTag.Flash(StationIndex(inst), true); }

        void HandleStationTelegraph(string text)
        {
            if (demoMode) return;
            Sfx.PlayUI("telegraph");
            if (telegram != null) telegram.Show(text, false, 12f);
            else GameplayEvents.RaiseToast(text, ToastKind.Info);
        }

        void HandleMailWarning() { if (demoMode) return; Sfx.PlayUI("telegraph"); if (telegram != null) telegram.Show(Loc.T("mail.warn"), false, 10f); shipBearing.Nudge(); }

        /// <summary>[M1] Posta gemisi duyurusu: 0 = ufukta, 1 = yarı yol.</summary>
        void HandleMailNotice(int stage, float hourA, float hourB)
        {
            if (demoMode) return;
            string a = NightManager.ClockTextForHour(hourA);
            bool two = hourB > 0f;
            string text = stage == 0
                ? (two ? Loc.F("mail.horizon2", a, NightManager.ClockTextForHour(hourB)) : Loc.F("mail.horizon", a))
                : (two ? Loc.F("mail.half2", a, NightManager.ClockTextForHour(hourB)) : Loc.F("mail.half", a));
            Sfx.PlayUI("telegraph");
            if (telegram != null) telegram.Show(text, false, 10f);
            shipBearing.Nudge();
        }

        void HandleTelegram(TelegramState t) { if (!demoMode && telegram != null) telegram.Show(TelegramDirector.StripText(t), false, 9f); }

        void HandleToast(Toast t) { if (!demoMode) toasts.Push(t.text, (int)t.kind); }
        void HandleFloat(Vector3 p, string s, Color c) { if (!demoMode) floating.Show(p, s, MapFloatColor(c)); }
        void HandleCold() { if (!demoMode) warning.Show(UIStrings.ColdWater, 3f); }
        void HandlePing(Vector3 p, ulong from)
        {
            if (demoMode) return;
            var pc = PlayerController.Get(from);
            pings.Add(p, PlayerCosmetics.GetColor(pc != null ? pc.ColorIndex : 0));
            if (PlayerController.Local != null && from == PlayerController.Local.OwnerClientId) m_PingReadyAt = Time.time + GameBalance.Current.pingCooldown;
        }

        /// <summary>Oyunun yeşil/kırmızı uçan yazısını paletimize çevirir: para = sıcak altın, kayıp = kırmızı.</summary>
        public static Color MapFloatColor(Color c)
        {
            if (c.g > c.r + 0.1f) return new Color(1f, 0.84f, 0.45f);
            if (c.r > c.g + 0.1f) return new Color(1f, 0.43f, 0.35f);
            return new Color(0.96f, 0.93f, 0.85f);
        }

        Camera Cam
        {
            get
            {
                if (demoMode && m_DemoCam != null) return m_DemoCam;
                var lp = PlayerController.Local;
                if (lp != null && lp.Look != null && lp.Look.Camera != null && lp.Look.Camera.isActiveAndEnabled) return lp.Look.Camera;
                return Camera.main;
            }
        }

        bool Project(Vector3 world, out Vector2 local, out bool behind)
        {
            local = Vector2.zero; behind = false;
            var cam = Cam;
            if (cam == null || worldLayer == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(world);
            behind = sp.z < 0f;
            if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(worldLayer, sp, uiCam, out local)) return false;
            if (behind) local = -local;
            return true;
        }

        protected override void Step(float dt)
        {
            ApplyScale(UIPrefs.HudScale);
            if (m_OwnCanvas != null) m_OwnCanvas.enabled = !UIPrefs.HideHud && !PhotoMode.SelfieActive; // [B05-4] özçekimde tüm HUD gizli
            float hs = m_Scaler != null ? 1f : UIPrefs.HudScale; plates.Scale = plateScale * hs; floating.Scale = floatScale * hs;
            if (!demoMode) BindLive(dt);
            m_CoverAlpha = Mathf.MoveTowards(m_CoverAlpha, Covered ? 0f : 1f, dt * 5f);
            if (mainGroup != null) mainGroup.alpha = m_CoverAlpha;
            var s = skin != null ? skin : UISkin.Current;
            fuel.Step(dt); watch.Step(dt); slip.Step(dt); objectives.Step(dt); stationTag.Step(dt); catapultGauge.Step(dt); installGauge.Step(dt);
            PushToastsBelowTag();
            prompt.Step(dt, s != null ? s.mouseLeft : null, s != null ? s.mouseRight : null);
            crosshair.Step(dt); stamina.Step(dt); tools.Step(dt); ghost.Step(dt); voice.Step(dt);
            warning.Step(dt); hub.Step(dt); toasts.Step(dt);
            floating.Step(dt, Project);
            var cam = Cam;
            Vector2 half = worldLayer != null ? worldLayer.rect.size * 0.5f : new Vector2(960, 540);
            pings.Step(dt, Project, cam != null ? cam.transform.position : Vector3.zero, half);
            plates.Step(dt, m_Plates, Project);
            if (demoMode) tutorial.Step(dt);
        }

        // ------------------------------------------------------------------ canlı bağlama
        void BindLive(float dt)
        {
            var nm = NightManager.Instance;
            var lp = PlayerController.Local;
            bool hasNm = nm != null && nm.IsSpawned;
            GamePhase phase = hasNm ? nm.Phase : GamePhase.Hub;
            bool night = hasNm && phase == GamePhase.Night;
            bool hubPhase = hasNm && phase == GamePhase.Hub;
            bool isGhost = lp != null && lp.IsGhost;
            bool blocked = InputBlocker.IsBlocked || InputLocked;

            // yakıt
            fuel.Visible = hasNm && (night || hubPhase);
            if (hasNm)
            {
                fuel.Target01 = nm.Fuel01;
                fuel.LampOn = !night || nm.LampOn;
                fuel.Critical = nm.IsFuelLow;
                fuel.OutSecondsLeft = night && !nm.LampOn ? Mathf.Max(0f, nm.OutFailSeconds - nm.OutTimer) : -1f;
            }
            // saat
            watch.Visible = night;
            if (hasNm) watch.Hours = nm.ClockHours;
            // fiş
            slip.Visible = hasNm && (night || hubPhase);
            if (hasNm)
            {
                string mod = nm.ActiveModifier != ModifierType.None && night ? " · " + ModifierCatalog.Name(nm.ActiveModifier) : "";
                slip.Night = UIStrings.Upper(UIStrings.F(nm.IsEndless ? UIStrings.EndlessNight : UIStrings.NightLabel, nm.NightNumber)) + mod;
                slip.Earnings = nm.NightEarnings; slip.Quota = nm.Quota; slip.HubMode = hubPhase; slip.Money = nm.TeamMoney;
                slip.Strikes = nm.Strikes; slip.MaxStrikes = nm.MaxStrikes; slip.QuotaDone = nm.QuotaReached;
            }
            // [M2 UI] istasyon etiketi
            {
                var sm = StationManager.Instance;
                bool has = hasNm && sm != null && sm.IsSpawned && sm.InstallationCount > 0;
                stationTag.Visible = has && (night || hubPhase);
                stationTag.Hub = hubPhase; // [M3 UI] kulübede liste hep açık; gece kısa hâl
                if (has)
                {
                    var list = sm.Installations;
                    stationTag.SetCount(list.Count);
                    for (int i = 0; i < list.Count; i++)
                    {
                        var ins = list[i];
                        if (ins == null) continue;
                        string key = "st.short." + ins.Id;
                        stationTag.SetItem(i, Loc.Has(key) ? Loc.T(key) : ins.DisplayName, ins.InstalledCount, ins.Total);
                    }
                }
            }
            // [M2 UI] mancınık nişan/gerginlik: yalnız çark / mandal / ip hedefteyken
            {
                var bc = BarrelCatapult.Instance;
                var cc = lp != null && lp.Interactor != null ? lp.Interactor.CurrentInteractable as CatapultControl : null;
                bool use = !blocked && bc != null && bc.IsComplete && cc != null && cc.ControlRole != CatapultControl.Role.Seat;
                catapultGauge.Visible = use;
                if (bc != null) { catapultGauge.Aim = bc.Aim; catapultGauge.AimLimit = bc.AimLimit; catapultGauge.Power = bc.Power; }
            }
            // [M3 UI] kurulum göstergesi: vinç tamburu / sapan / düdük saati / yağ haznesi
            installGauge.Visible = !blocked && lp != null && !isGhost && BindInstallGauge(lp);
            // hedefler
            m_Lines.Clear();
            var cur = ObjectiveTracker.Current;
            for (int i = 0; i < cur.Count && m_Lines.Count < 3; i++)
            {
                var o = cur[i];
                if (o.id == "quota" && night && m_Lines.Count >= 2) continue;
                int u = o.urgency == ObjectiveUrgency.Danger ? 2 : o.urgency == ObjectiveUrgency.Warning ? 1 : o.urgency == ObjectiveUrgency.Done ? 3 : 0;
                var line = new ObjectiveNoteView.Line { text = o.text, urgency = u };
                if (o.id != null && o.id.StartsWith("tg_") && TelegramDirector.Instance != null && int.TryParse(o.id.Substring(3), out int tuid))
                {
                    float left = TelegramDirector.Instance.SecondsLeftByUid(tuid);
                    if (left >= 0f) { line.hasCountdown = true; line.secondsLeft = left; }
                }
                m_Lines.Add(line);
            }
            objectives.Set(m_Lines);
            objectives.Visible = hasNm && (night || hubPhase);
            var kbd = UnityEngine.InputSystem.Keyboard.current;
            objectives.ForceExpanded = kbd != null && kbd.tabKey.isPressed;
            objectives.SuppressAutoExpand = tutorial.Visible; // [A-LİSTESİ] büyüyen not rehber fişinin üstüne binmesin

            // ipucu / nişangâh / taşıma
            string main = "", second = ""; float hold = 0f; bool act = true, carrying = false; float charge = 0f;
            if (lp != null && !blocked)
            {
                if (lp.Interactor != null) { main = lp.Interactor.CurrentPrompt; hold = lp.Interactor.HoldProgress01; act = lp.Interactor.PromptActionable; }
                if (lp.Carry != null) { carrying = lp.Carry.IsCarrying; charge = lp.Carry.ThrowCharge01; if (carrying) second = lp.Carry.CarryHint; }
                { var rh = Fener.Gameplay.RailCart.LocalHint; if (!string.IsNullOrEmpty(rh)) second = rh; } // [v0.15.1] ray arabası sapı
                { var hh = Fener.Gameplay.HandCart.LocalHint; if (!string.IsNullOrEmpty(hh)) second = hh; } // [v0.15.4] el arabası sapı
                { var sh = Fener.Gameplay.Sled.LocalHint; if (!string.IsNullOrEmpty(sh)) second = sh; } // [v0.15.4] kızak binicisi
                if (!carrying && !isGhost && lp.Inventory != null)
                {
                    int sel = lp.Inventory.SelectedSlot;
                    if (sel != m_LastSelected) { m_LastSelected = sel; m_ToolHintTimer = 3.5f; }
                    m_ToolHintTimer -= dt;
                    var tool = lp.Inventory.EquippedTool;
                    if (tool != null && m_ToolHintTimer > 0f && string.IsNullOrEmpty(main)) second = tool.UseHint + "   " + Loc.T("it.throwTool");
                    // [CEP] çantaya küçük eşya girince kısa ipucu: rakamla seç
                    int pocketTotal = 0; for (int pi = 0; pi < Fener.Player.PlayerInventory.SlotCount; pi++) pocketTotal += lp.Inventory.PocketCount(pi);
                    if (pocketTotal > m_LastPocketTotal) m_PocketHintTimer = 3.5f;
                    m_LastPocketTotal = pocketTotal; m_PocketHintTimer -= dt;
                    if (pocketTotal > 0 && m_PocketHintTimer > 0f && string.IsNullOrEmpty(main)) second = Loc.T("it.pocketHint");
                    charge = Mathf.Max(charge, lp.Inventory.ToolThrowCharge01); // [LEFTOVERS] G ile alet fırlatma şarjı
                }
            }
            prompt.MainText = main ?? ""; prompt.SecondaryText = second ?? ""; prompt.Hold01 = hold; prompt.Actionable = act;
            crosshair.Visible = lp != null && !blocked;
            crosshair.HasTarget = !string.IsNullOrEmpty(main) && act;
            crosshair.Charge01 = charge;
            // dayanıklılık
            stamina.Visible = lp != null && !isGhost && !blocked;
            if (lp != null) { stamina.Value01 = lp.Stamina01; stamina.Exhausted = lp.IsExhausted; }
            // aletler
            tools.Visible = lp != null && !isGhost && lp.Inventory != null;
            if (tools.Visible)
            {
                var inv = lp.Inventory;
                var s = skin != null ? skin : UISkin.Current;
                for (int i = 0; i < tools.Data.Length; i++)
                {
                    var t = inv.GetTool(i);
                    var d = new ToolSlotsView.SlotData { has = t != null };
                    if (t != null)
                    {
                        d.icon = (s != null ? s.ToolIcon(t) : null) ?? t.Icon;
                        d.name = t.DisplayName;
                        if (t is Lantern l) { d.isLantern = true; d.battery01 = l.Battery01; d.lanternOn = l.IsOn; }
                    }
                    else
                    {
                        // [CEP] küçük eşya yığını: ikon + adet
                        int cnt = inv.PocketCount(i);
                        var pg = cnt > 0 ? inv.PocketSample(i) : null;
                        if (pg != null)
                        {
                            d.has = true; d.count = cnt;
                            d.icon = s != null ? s.ItemIcon(pg) : null;
                            d.name = pg.LocalizedName + (cnt > 1 ? " x" + cnt : "");
                            d.initial = string.IsNullOrEmpty(pg.LocalizedName) ? "?" : pg.LocalizedName.Substring(0, 1).ToUpperInvariant();
                        }
                    }
                    tools.Data[i] = d;
                }
                tools.Selected = inv.SelectedSlot;
            }
            // hayalet
            ghost.Active = isGhost;
            if (isGhost && lp.Ghost != null)
            {
                ghost.Cooldown01[0] = lp.Ghost.PushCooldown01; ghost.CooldownSeconds[0] = lp.Ghost.PushCooldownRemaining;
                float pc = GameBalance.Current.pingCooldown;
                float pr = Mathf.Max(0f, m_PingReadyAt - Time.time);
                ghost.Cooldown01[1] = pc > 0f ? pr / pc : 0f; ghost.CooldownSeconds[1] = pr;
                ghost.Cooldown01[2] = lp.Ghost.BooCooldown01; ghost.CooldownSeconds[2] = lp.Ghost.BooCooldownRemaining;
            }
            // ses
            var vc = VoiceCapture.Local;
            UIUtil.SetActive(voice.root, lp != null);
            voice.HasMic = vc != null && vc.HasMicrophone;
            voice.Transmitting = vc != null && vc.IsTransmitting;
            voice.Level = vc != null ? vc.Level : 0f;
            voice.PushToTalk = GameSettings.PushToTalk;
            voice.Muted = VoiceCapture.SelfMuted;
            // uyarılar
            if (night && !nm.LampOn) warning.Show(UIStrings.F(UIStrings.LampOutBanner, Mathf.CeilToInt(Mathf.Max(0f, nm.OutFailSeconds - nm.OutTimer))), 0.35f);
            var wave = RogueWave.Instance;
            if (night && wave != null && wave.IsSpawned && wave.IsIncoming) warning.Show(UIStrings.F(UIStrings.WaveIncoming, Mathf.CeilToInt(wave.SecondsUntilImpact)), 0.35f);
            if (isGhost && hasNm && nm.FaintPending) warning.Show(Loc.F(nm.Phase == GamePhase.Night && !Playground.IsActive ? "faint.bannerNight" : "faint.banner", Mathf.CeilToInt(nm.FaintSecondsLeft)), 0.35f); // [v0.15.1] solo ölüm → kulübede otomatik diriliş
            // kulübe
            hub.Active = hubPhase;
            if (hubPhase)
            {
                bool isHost = nm.IsServer;
                hub.Title = UIStrings.F(UIStrings.HubTitle, nm.NightNumber);
                hub.ReadyCount = nm.ReadyCount; hub.PlayerCount = nm.PlayerCount;
                hub.Hint = isHost ? UIStrings.HubHintHost : (lp != null && nm.IsReady(lp.OwnerClientId) ? ObjectiveTracker.Primary : UIStrings.HubHintClient);
                var ms = ModifierSystem.Instance;
                if (ms != null && ms.IsSpawned && ms.HasOffer) { int li = ms.LeadingIndex; hub.Leading = li >= 0 ? UIStrings.F(UIStrings.HubLeading, ModifierCatalog.Name(ms.GetOffer(li)), ms.GetVotes(li)) : ""; }
                else hub.Leading = "";
                var cm = ConnectionManager.Instance;
                hub.JoinCode = cm != null ? cm.JoinCode : "";
            }
            // [EĞİTİM] kulübe eğitimi (kulübe evresi) — sürerken aynı fişi o kullanır; [POLISH] ilk gece rehberi (gece)
            m_CabinTut.Update(dt, tutorial, lp);
            if (hubPhase && m_CabinTut.Active && CabinTutorial.BlocksNight) hub.Hint = Loc.T("ctut.hubHint");
            if (!m_CabinTut.Active && !m_EclipseIntro.Update(dt, tutorial, hasNm ? nm : null, lp)) m_Guide.Update(dt, tutorial, pings, hasNm ? nm : null, lp); // [M5] Kör Gece girişi
            // [POLISH] hedef işareti
            {
                string dk = null; Transform droot = null; Vector3? tgt = null;
                if (!blocked) tgt = DestinationPicker.Pick(lp, hasNm ? nm : null, out dk, out droot);
                if (!blocked && !tgt.HasValue && m_CabinTut.Target.HasValue) { tgt = m_CabinTut.Target; dk = "ctut" + m_CabinTut.TargetKey; droot = null; } // [EĞİTİM]
                if (!blocked && !tgt.HasValue && m_Guide.Target.HasValue) { tgt = m_Guide.Target; dk = "guide" + m_Guide.Target.Value.GetHashCode(); droot = null; } // [LEFTOVERS] rehber hedefi de ok ile
                Vector2 halfW = worldLayer != null ? worldLayer.rect.size * 0.5f : new Vector2(960, 540);
                dest.Step(dt, dk, tgt, droot, Cam, Project, halfW);
                shipBearing.Step(dt, night && !blocked, Cam, Project, halfW); // [M1]
            }
            // isim etiketleri
            m_Plates.Clear();
            var cam = Cam;
            if (cam != null)
            {
                Vector3 cp = cam.transform.position;
                foreach (var p in PlayerController.All)
                {
                    if (p == null || p == lp || !p.IsSpawned) continue;
                    Vector3 w = p.transform.position + (p.IsGhost ? Vector3.up * 1.35f : Fener.Visual.PlayerModelInfo.NameplateOffset);
                    float dist = Vector3.Distance(cp, w);
                    bool occ = false;
                    if (m_Occlusion.TryGetValue(p.OwnerClientId, out var oc) && Time.time - oc.t < 0.25f) occ = oc.occ;
                    else { occ = dist > 2f && Physics.Linecast(cp, w, Layers.OcclusionMask, QueryTriggerInteraction.Ignore); m_Occlusion[p.OwnerClientId] = (Time.time, occ); }
                    m_Plates.Add(new PlateData { world = w, name = p.Nickname, color = PlayerCosmetics.GetColor(p.ColorIndex), talking = p.IsTalking, ghost = p.IsGhost, occluded = occ, distance = dist });
                }
            }
        }

        /// <summary>[M3 UI] Bakılan/kullanılan kuruluma göre göstergeyi doldurur; ilgisizse false.</summary>
        bool BindInstallGauge(PlayerController lp)
        {
            var g = installGauge;
            object cur = lp.Interactor != null ? lp.Interactor.CurrentInteractable : null;
            g.Threshold01 = -1f; g.ValueAlarm = false;
            // vinç: tamburun iki yarısı (zil hariç)
            var tc = TowerCrane.Instance;
            // [0.15.2] döndürme çarkı: bom açısı göstergesi
            if (cur is CraneControl sc && (sc.ControlRole == CraneControl.Role.SlewLand || sc.ControlRole == CraneControl.Role.SlewSea) && tc != null && tc.IsComplete)
            {
                float f = Mathf.Clamp01(Mathf.Abs(tc.ShownSlew) / Mathf.Max(1f, Mathf.Abs(TowerCrane.SlewLand)));
                string st = tc.SlewersLand + tc.SlewersSea > 0 ? Loc.T("g.crane.turning") : "";
                g.Label = Loc.T("g.crane.boom") + (st.Length > 0 ? ": " + st : "");
                g.Value = Mathf.RoundToInt(Mathf.Abs(tc.ShownSlew)) + "°";
                g.Fill01 = f; g.Low = Loc.T("g.crane.sea"); g.High = Loc.T("g.crane.land");
                g.Hint = tc.RopeState == TowerCrane.Fray.Snapped ? Loc.T("g.crane.snapped") : Loc.T("g.crane.slewHint");
                g.ValueAlarm = tc.RopeState == TowerCrane.Fray.Snapped;
                return true;
            }
            if (cur is CraneControl cc && cc.ControlRole != CraneControl.Role.Bell && tc != null && tc.IsComplete)
            {
                float span = Mathf.Max(0.01f, TowerCrane.RopeMax - TowerCrane.RopeMin);
                float h = TowerCrane.RopeMax - tc.ShownRope;
                string st = tc.Raisers > 0 ? Loc.T("g.crane.up") : tc.Lowerers > 0 ? Loc.T("g.crane.down") : tc.IsAtTop ? Loc.T("g.crane.hold") : tc.IsAtBottom ? "" : Loc.T("g.crane.slip");
                g.Label = Loc.T("g.crane") + (st.Length > 0 ? ": " + st : "");
                g.Value = Mathf.RoundToInt(Mathf.Max(0f, h)) + " m";
                g.Fill01 = h / span; g.Low = Loc.T("g.crane.lo"); g.High = Loc.T("g.crane.hi");
                var fray = tc.RopeState;
                g.ValueAlarm = fray != TowerCrane.Fray.Ok;
                g.Hint = fray == TowerCrane.Fray.Snapped ? Loc.T("g.crane.snapped") : fray == TowerCrane.Fray.Frayed ? Loc.T("g.crane.frayed") : Loc.T("g.crane.hint");
                return true;
            }
            // sapan: torbadaki biri (ya da çeken) için lastik gerginliği
            var zip = Zipline.Instance;
            if (zip != null && zip.IsComplete && zip.HasSlingRider)
            {
                bool rider = zip.SlingRiderId == lp.OwnerClientId;
                bool puller = cur is ZiplineControl zc && zc.ControlRole != ZiplineControl.Role.Board;
                if (rider || puller)
                {
                    g.Label = Loc.T("g.sling"); g.Value = InstallGaugeView.Pct(zip.Pull01); g.Fill01 = zip.Pull01; g.Threshold01 = 0.3f;
                    g.Low = Loc.T("g.sling.lo"); g.High = Loc.T("g.sling.hi"); g.Hint = Loc.T("g.sling.hint");
                    return true;
                }
            }
            // otomatik düdük: yay
            if (cur is AutoFogHorn ah && ah.CanInteract(lp))
            {
                g.Label = Loc.T("g.spring") + (ah.IsWinding ? ": " + Loc.T("g.spring.winding") : "");
                g.Value = InstallGaugeView.Pct(ah.Tension); g.Fill01 = ah.Tension; g.Threshold01 = 0.22f; g.ValueAlarm = ah.Tension < 0.22f;
                g.Low = Loc.T("g.spring.lo"); g.High = Loc.T("g.spring.hi"); g.Hint = Loc.T("g.spring.hint");
                return true;
            }
            // yağlayıcı: hazne
            var oi = Oiler.Instance;
            if (cur is OilerControl && oi != null && oi.IsComplete)
            {
                g.Label = Loc.T("g.oil"); g.Value = InstallGaugeView.Pct(oi.Oil01); g.Fill01 = oi.Oil01; g.Threshold01 = 0.25f; g.ValueAlarm = oi.IsLow;
                g.Low = Loc.T("g.oil.lo"); g.High = Loc.T("g.oil.hi"); g.Hint = Loc.T("g.oil.hint");
                return true;
            }
            return false;
        }

        /// <summary>[M3 UI] Açılan istasyon etiketi bildirim şeridinin üstüne binmesin: şerit etiketin taşan boyu kadar aşağı kayar.</summary>
        void PushToastsBelowTag()
        {
            var tr = toasts.root;
            if (tr == null || stationTag.root == null) return;
            if (float.IsNaN(m_ToastBaseY)) m_ToastBaseY = tr.anchoredPosition.y;
            float extra = stationTag.ExtraHeight;
            if (extra > 0f && tr.parent != null)
            {
                float ps = tr.parent.lossyScale.y;
                extra *= ps > 1e-5f ? stationTag.root.lossyScale.y / ps : 1f;
            }
            tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, m_ToastBaseY - extra);
        }

        // ------------------------------------------------------------------ demo (önizleme)
        /// <summary>Önizleme senaryoları: "night", "ghost", "hub".</summary>
        public void ApplyDemo(string scenario, Camera cam = null)
        {
            EnsureInit();
            demoMode = true;
            m_DemoCam = cam;
            var s = skin != null ? skin : UISkin.Current;
            bool g = scenario == "ghost", h = scenario == "hub";
            fuel.Visible = true; fuel.Target01 = g ? 0.18f : (h ? 1f : 0.62f); fuel.LampOn = true; fuel.Critical = g; fuel.OutSecondsLeft = -1f; fuel.Snap();
            watch.Visible = !h; watch.Hours = g ? 27.25f : 23.75f;
            slip.Visible = true; slip.Night = UIStrings.Upper(UIStrings.F(UIStrings.NightLabel, g ? 3 : 2)) + (h ? "" : " · " + ModifierCatalog.Name(g ? ModifierType.ThickFog : ModifierType.Moonlight));
            slip.Earnings = g ? 214 : 120; slip.Quota = g ? 210 : 210; slip.HubMode = h; slip.Money = 340; slip.Strikes = g ? 2 : 1; slip.MaxStrikes = 3; slip.QuotaDone = g;
            m_Lines.Clear();
            if (h)
            {
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("obj.bellWait", 2, 3), urgency = 0 });
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("obj.shop", 340), urgency = 0 });
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.T("obj.lantern"), urgency = 3 });
            }
            else if (g)
            {
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.T("obj.ghostSelf"), urgency = 1 });
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.T("obj.fuelLow"), urgency = 2 });
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("obj.quotaDone", 214, 210), urgency = 3 });
            }
            else
            {
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("obj.mail", "04:25"), urgency = 0 }); // [M1] gemi yayı
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("bd.objGear", Loc.T("loc.lampRoom")), urgency = 2 });
                shipBearing.Demo(new Vector2(-(worldLayer != null ? worldLayer.rect.width * 0.5f : 960f) + shipBearing.edgeMargin, (worldLayer != null ? worldLayer.rect.height * 0.5f : 540f) * ShipBearingView.BandY), "04:25", -1);
                m_Lines.Add(new ObjectiveNoteView.Line { text = Loc.F("obj.quota", 120, 210), urgency = 0 });
            }
            objectives.Visible = true; objectives.expandSeconds = 0f; objectives.Set(m_Lines); objectives.ForceExpanded = h;
            if (!h) objectives.PreviewHighlight(g ? 1 : 0, 1.2f); // [A-LİSTESİ] yeni hedef vurgusu önizlemesi
            // [M3 UI] istasyon etiketi: 7 kurulum (3 tamam). Gece kısa; "tag_flash" vinç parçası yeni takıldı (açık + vurgu);
            // kulübede açık; "tag_done" hepsi bitti ("İstasyon tamam!" anı).
            {
                bool allDone = scenario == "tag_done";
                string[] ids = { "pipeline", "catapult", "crane", "zipline", "autohorn", "gullhorn", "oiler" };
                int[] have = { 5, 3, 2, 0, 2, 1, 0 }, total = { 5, 3, 3, 3, 2, 2, 2 };
                stationTag.Visible = true; stationTag.Hub = h; stationTag.SetCount(ids.Length);
                for (int i = 0; i < ids.Length; i++) stationTag.SetItem(i, Loc.T("st.short." + ids[i]), allDone ? total[i] : have[i], total[i]);
                if (scenario == "tag_flash") stationTag.PreviewFlash(2, 0.9f);
                if (allDone) stationTag.PreviewDone(0.8f);
            }
            // [M2 UI] mancınık okuması: yalnız "catapult" önizlemesinde
            catapultGauge.Visible = scenario == "catapult"; catapultGauge.Aim = -5f; catapultGauge.AimLimit = 25f; catapultGauge.Power = 3;
            // [M3 UI] kurulum göstergeleri: "g_crane", "g_sling", "g_spring", "g_oil"
            {
                var ig = installGauge; ig.Visible = scenario.StartsWith("g_"); ig.ValueAlarm = false; ig.Threshold01 = -1f;
                switch (scenario)
                {
                    case "g_crane": ig.Label = Loc.T("g.crane") + ": " + Loc.T("g.crane.up"); ig.Value = "6 m"; ig.Fill01 = 0.56f; ig.Low = Loc.T("g.crane.lo"); ig.High = Loc.T("g.crane.hi"); ig.Hint = Loc.T("g.crane.hint"); break;
                    case "g_sling": ig.Label = Loc.T("g.sling"); ig.Value = InstallGaugeView.Pct(0.72f); ig.Fill01 = 0.72f; ig.Threshold01 = 0.3f; ig.Low = Loc.T("g.sling.lo"); ig.High = Loc.T("g.sling.hi"); ig.Hint = Loc.T("g.sling.hint"); break;
                    case "g_spring": ig.Label = Loc.T("g.spring") + ": " + Loc.T("g.spring.winding"); ig.Value = InstallGaugeView.Pct(0.18f); ig.Fill01 = 0.18f; ig.Threshold01 = 0.22f; ig.ValueAlarm = true; ig.Low = Loc.T("g.spring.lo"); ig.High = Loc.T("g.spring.hi"); ig.Hint = Loc.T("g.spring.hint"); break;
                    case "g_oil": ig.Label = Loc.T("g.oil"); ig.Value = InstallGaugeView.Pct(0.4f); ig.Fill01 = 0.4f; ig.Threshold01 = 0.25f; ig.Low = Loc.T("g.oil.lo"); ig.High = Loc.T("g.oil.hi"); ig.Hint = Loc.T("g.oil.hint"); break;
                }
            }
            prompt.MainText = g ? Loc.T("rev.ghost") : (h ? Loc.F("shop.prompt", 340) : Loc.T("p.holdE") + " " + Loc.T("bd.verbGear") + ": " + BreakdownCatalog.Name(BreakdownType.GearJam));
            prompt.Hold01 = g || h ? 0f : 0.64f; prompt.Actionable = true;
            prompt.SecondaryText = h ? "" : (g ? "" : Loc.T("it.throwDrop"));
            crosshair.Visible = true; crosshair.HasTarget = true; crosshair.Charge01 = g || h ? 0f : 0.55f;
            stamina.Visible = !g; stamina.Value01 = 0.58f; stamina.Exhausted = false;
            tools.Visible = !g;
            tools.Data[0] = new ToolSlotsView.SlotData { has = true, icon = s != null ? s.lantern : null, isLantern = true, battery01 = 0.7f, lanternOn = !h, name = Loc.T("item.lantern") };
            tools.Data[1] = new ToolSlotsView.SlotData { has = true, icon = s != null ? s.wrench : null, name = Loc.T("item.wrench") };
            tools.Data[2] = new ToolSlotsView.SlotData { has = !h, icon = s != null ? s.flare : null, name = Loc.T("item.flare") };
            tools.Data[3] = new ToolSlotsView.SlotData { has = true, icon = s != null ? s.canister : null, name = "Yakıt Bidonu", count = 1, initial = "Y" }; // [CEP]
            tools.Data[4] = new ToolSlotsView.SlotData { has = !g, icon = s != null ? s.branch : null, name = "Dal x3", count = 3, initial = "D" };
            tools.Selected = 0;
            ghost.Active = g; ghost.Cooldown01[0] = 0.55f; ghost.CooldownSeconds[0] = 4.4f; ghost.Cooldown01[1] = 0f; ghost.Cooldown01[2] = 0.2f; ghost.CooldownSeconds[2] = 3f;
            UIUtil.SetActive(voice.root, true);
            voice.HasMic = true; voice.Transmitting = !g; voice.Level = 0.06f; voice.PushToTalk = true; voice.Muted = false;
            hub.Active = h; hub.Title = UIStrings.F(UIStrings.HubTitle, 2); hub.ReadyCount = 2; hub.PlayerCount = 3; hub.Hint = UIStrings.HubHintHost; hub.Leading = UIStrings.F(UIStrings.HubLeading, ModifierCatalog.Name(ModifierType.ThickFog), 2); hub.JoinCode = "K7Q2MX";
            if (!h) toasts.Push(g ? Loc.F("toast.caughtWraith", "Ayşe") : Loc.F("toast.shipSalute", 40), g ? 3 : 1);
            toasts.Push(g ? Loc.T("toast.fuelLow") : Loc.F("bd.objGear", Loc.T("loc.lampRoom")), g ? 2 : 3);
            if (!g && !h) toasts.Push(Loc.F("toast.bought", "Mehmet", UpgradeCatalog.Name(UpgradeType.BigTank)), 0);
            if (!g && !h) dest.Demo(new Vector2(380f, 40f), 14f);
            // [POLISH] rehber fişi (yalnızca "night" önizlemesinde)
            tutorial.Visible = !g && !h;
            if (!g && !h)
            {
                // [DEMO CİLA] "guide_*" senaryoları yeni adımları gösterir
                string tk = scenario == "guide_pipe" ? "tut.pipeHold" : scenario == "guide_depot" ? "tut.depot" : scenario == "guide_mail" ? "tut.mail" : scenario == "guide_fire" ? "tut.fireThrow" : "tut.crate";
                int tn = tk == "tut.fireThrow" ? 5 : tk == "tut.crate" ? 6 : tk == "tut.pipeHold" ? 7 : tk == "tut.depot" ? 8 : 9;
                tutorial.Set(Loc.F("tut.step", tn, FirstNightGuide.StepCount), tk == "tut.mail" ? Loc.F(tk, "04:25") : Loc.T(tk), false);
                for (int k = 0; k < 40; k++) tutorial.Step(0.05f);
            }
            if (!h)
            {
                floating.ShowScreen(new Vector2(250f, 60f), "+45 akçe", MapFloatColor(Color.green), -1.1f);
                floating.ShowScreen(new Vector2(-330f, -30f), "-12 akçe", MapFloatColor(Color.red), -0.9f);
                pings.AddScreen(new Vector2(-520f, 150f), 34f, PlayerCosmetics.GetColor(0), 0.7f);
            }
            m_Plates.Clear();
            m_Plates.Add(new PlateData { fixedScreen = true, screen = new Vector2(430f, 210f), name = "Ayşe", color = PlayerCosmetics.GetColor(4), talking = true, ghost = g, distance = 8f });
            m_Plates.Add(new PlateData { fixedScreen = true, screen = new Vector2(-180f, 250f), name = "Mehmet", color = PlayerCosmetics.GetColor(2), talking = false, distance = 15f });
            if (g) warning.Show("", 0f);
            if (scenario == "catapult")
            {
                prompt.MainText = Loc.T("p.holdE") + " " + Loc.F("cat.aimLeft", "-5"); prompt.Hold01 = 0.35f; prompt.SecondaryText = "";
                tutorial.Visible = false;
            }
        }
    }
}
