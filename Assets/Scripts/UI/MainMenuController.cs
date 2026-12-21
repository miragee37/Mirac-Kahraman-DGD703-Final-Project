// Ana menü: sol tarafta bekçi defteri sayfası (amblem + başlık + menü satırları), sağda açılan evrak (vardiya emri, katılım dilekçesi,
// bekçi dolabı, ayarlar). Bağlantı durumu telgraf şeridinde; ConsumeMenuMessage damgalı bildiri notu olarak gösterilir.
using Fener.Audio;
using Fener.Core;
using Fener.Network;
using Fener.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fener.UI
{
    public class MainMenuController : UIWidget
    {
        [Header("Defter")]
        public PaperPanel logbook;
        public InkMenuItem hostItem, joinItem, wardrobeItem, settingsItem, quitItem;
        public Text keeperLine;
        [Tooltip("[DEMO CİLA] sürüm satırı (demo: 'Defter No. Demo 0.12')")] public Text versionText;
        public Image keeperSwatch;
        [Header("Vardiya emri (host)")]
        public PaperPanel hostPanel;
        public BrassButton hostRelay, hostIP, hostSolo;
        public Text hostIPDesc;
        [Header("[v0.15.1] Sezon kaydı (vardiya emri formunun altı)")]
        public RectTransform seasonBlock;
        public Text seasonWhere, seasonDetail;
        [Tooltip("İşaretli = Sezona devam et (kayıt varken varsayılan). İşaret kaldırılırsa 'Yeni sezon' onayı sorulur.")]
        public InkToggle seasonContinue;
        public Text seasonContinueLabel;
        public Button seasonNewButton;
        public Text seasonNewLabel;
        [Tooltip("Onay kâğıdı (Yeni sezon → kaydı sil)")] public ConfirmDialog confirm;
        [Header("Katılım dilekçesi")]
        public PaperPanel joinPanel;
        public CodeEntry codeEntry;
        public BrassButton joinCodeButton;
        public InputField ipField;
        public BrassButton joinIPButton;
        [Header("Diğer")]
        public WardrobePanel wardrobe;
        public SettingsPanel settings;
        public TelegramStrip telegram;
        public PaperPanel menuNote;
        public Text menuNoteText;
        public Button menuNoteClose;
        public UISkin skin;
        [Tooltip("Önizleme/demo: bağlantı yöneticisine bağlanma")] public bool demoMode;

        enum Sub { None, Host, Join, Wardrobe, Settings }
        Sub m_Sub = Sub.None;
        bool m_Hooked;

        protected override void OnInit()
        {
            if (skin != null) UISkin.Current = skin;
            hostItem?.AddListener(() => Toggle(Sub.Host));
            joinItem?.AddListener(() => Toggle(Sub.Join));
            wardrobeItem?.AddListener(() => Toggle(Sub.Wardrobe));
            settingsItem?.AddListener(() => Toggle(Sub.Settings));
            quitItem?.AddListener(Quit);
            // [v0.15.1 SEZON KAYDI] her host başlatma yolu (Relay/IP/solo) önce seçimi işler: kayıt + "devam" işaretli → sunucu kaydı yükler
            hostRelay?.AddListener(() => { var cm = ConnectionManager.Instance; if (cm != null) { PrepareSeason(); _ = cm.StartHostRelay(); } else NoNet(); });
            hostIP?.AddListener(() => { var cm = ConnectionManager.Instance; if (cm != null) { PrepareSeason(); cm.StartHostIP(); } else NoNet(); });
            hostSolo?.AddListener(() => { var cm = ConnectionManager.Instance; if (cm != null) { PrepareSeason(); cm.StartSolo(); } else NoNet(); });
            if (seasonContinue != null) seasonContinue.OnChanged += on => { if (!on) AskNewSeason(); };
            if (seasonNewButton != null) seasonNewButton.onClick.AddListener(() => { UISound.Click(); AskNewSeason(); });
            if (confirm != null) confirm.OnClosed += () => { if (!demoMode) RefreshSeason(); };
            joinCodeButton?.AddListener(JoinCode);
            if (codeEntry != null) codeEntry.OnSubmit += _ => JoinCode();
            joinIPButton?.AddListener(JoinIP);
            if (ipField != null)
            {
                ipField.onValueChanged.AddListener(_ => UISound.Type());
                ipField.onEndEdit.AddListener(v => { if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) JoinIP(); });
                ipField.text = PlayerPrefs.GetString("fener.lastIP", "");
            }
            if (menuNoteClose != null) menuNoteClose.onClick.AddListener(() => { UISound.Click(); menuNote?.Hide(); });
            if (wardrobe != null) wardrobe.OnClosed += () => { if (m_Sub == Sub.Wardrobe) { m_Sub = Sub.None; MarkItems(); } };
            if (settings != null) settings.OnClosed += () => { if (m_Sub == Sub.Settings) { m_Sub = Sub.None; MarkItems(); } };
        }

        void Start()
        {
            if (demoMode || !Application.isPlaying) return;
            InputBlocker.Clear();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            AmbienceController.SetMood(AudioMood.Menu);
            if (logbook != null) logbook.Show();
            string msg = ConnectionManager.ConsumeMenuMessage();
            if (!string.IsNullOrEmpty(msg)) ShowNote(msg);
            RefreshKeeper();
            SeasonSave.InvalidatePeek(); RefreshSeason(); // [v0.15.1] oyundan dönüşte diskteki son kayıt
            if (Demo.IsDemo) ShowDemoBadge();
            else if (Playground.IsActive) { if (versionText != null) versionText.text = "Playground " + Playground.Version; AddDemoStamp("PLAYGROUND", 200f); } // [PLAYGROUND]
            LocalProfile.OnChanged += HandleProfile;
            Loc.OnChanged += RefreshKeeper; // [POLISH] dil değişince "Nöbetçi bekçi" satırı
            Loc.OnChanged += RefreshSeason;
        }

        // ------------------------------------------------------------------ [v0.15.1] sezon kaydı
        bool m_NewArmed; // onay kâğıdı yoksa (eski prefab) iki tıkla onay
        float m_NewArmedT;

        /// <summary>Formun altındaki sezon satırlarını diskteki kayda göre doldurur. Demo/Playground/test → gizli.</summary>
        public void RefreshSeason()
        {
            if (seasonBlock == null) return;
            if (demoMode) return;
            if (!SeasonSave.Enabled) { seasonBlock.gameObject.SetActive(false); return; }
            seasonBlock.gameObject.SetActive(true);
            FillSeason(SeasonSave.Peek());
        }

        void FillSeason(SeasonSaveData d)
        {
            bool has = d != null;
            m_NewArmed = false;
            if (seasonWhere != null)
                seasonWhere.text = !has ? Loc.T("season.fresh") : Loc.F(d.seasonComplete ? "season.whereEndless" : "season.where", d.NightNumber);
            if (seasonDetail != null)
            {
                seasonDetail.gameObject.SetActive(has);
                if (has)
                {
                    int built = 0;
                    if (d.installs != null) foreach (var i in d.installs) if (i != null && !string.IsNullOrEmpty(i.points) && i.points.IndexOf('0') < 0) built++;
                    seasonDetail.text = Loc.F("season.detail", d.teamMoney, d.strikes, GameBalance.Current.maxStrikes, built);
                }
            }
            if (seasonContinue != null) { seasonContinue.gameObject.SetActive(has); if (has) seasonContinue.SetOn(true); }
            if (seasonContinueLabel != null && has) seasonContinueLabel.text = Loc.F("season.continue", d.NightNumber);
            if (seasonNewButton != null) seasonNewButton.gameObject.SetActive(has);
            if (seasonNewLabel != null) seasonNewLabel.text = Loc.T("season.newSeason");
        }

        /// <summary>Host başlatılmadan hemen önce: kayıt var ve "devam" işaretliyse sunucu kaydı yükler.</summary>
        void PrepareSeason()
        {
            SeasonSave.ContinueRequested = SeasonSave.Enabled && SeasonSave.HasSave && (seasonContinue == null || seasonContinue.IsOn);
            if (SeasonSave.ContinueRequested) Debug.Log("[FENER] Ana menü: sezona devam (" + SeasonSave.Peek().NightNumber + ". gece)");
        }

        void AskNewSeason()
        {
            var d = SeasonSave.Peek();
            if (d == null) { RefreshSeason(); return; }
            if (confirm != null)
            {
                confirm.Ask(Loc.F("season.confirm", d.NightNumber), DeleteSeason, Loc.T("season.confirmYes"));
                return;
            }
            // yedek: onay kâğıdı yok → iki tık
            if (m_NewArmed && Time.unscaledTime - m_NewArmedT < 4f) { DeleteSeason(); return; }
            m_NewArmed = true; m_NewArmedT = Time.unscaledTime;
            if (seasonContinue != null) seasonContinue.SetOn(true);
            if (seasonNewLabel != null) seasonNewLabel.text = Loc.T("season.confirmAgain");
        }

        void DeleteSeason()
        {
            SeasonSave.Delete("ana menü: yeni sezon");
            SeasonSave.ContinueRequested = false;
            RefreshSeason();
            telegram?.Show(Loc.T("season.deleted"), false, 6f);
            UISound.Stamp();
        }

        /// <summary>[DEMO CİLA] Demo ibaresi: damga + sürüm satırı "Defter No. Demo 0.12" (önizleme de çağırır).</summary>
        public void ShowDemoBadge()
        {
            if (versionText != null) versionText.text = Loc.T("demo.menuVersion");
            if (m_DemoStamped) return;
            m_DemoStamped = true;
            AddDemoStamp(Loc.T("demo.badge"), 128f);
        }
        bool m_DemoStamped;

        /// <summary>[DEMO] Defter sayfasının sağ üstüne küçük, eğik kırmızı "DEMO" damgası ([PLAYGROUND] aynı damga "PLAYGROUND" yazısıyla).</summary>
        void AddDemoStamp(string label, float width)
        {
            var parent = logbook != null ? logbook.transform as RectTransform : transform as RectTransform;
            if (parent == null) return;
            var go = new GameObject("DemoStamp", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-22f, -208f); // [DEMO CİLA] başlığa/alt yazıya binmesin: mürettebat satırının sağına
            rt.sizeDelta = new Vector2(width, 48f);
            rt.localRotation = Quaternion.Euler(0f, 0f, 9f);
            Color red = UIColors.A(UIColors.StampRed, 0.88f);
            // çerçeve: dört ince kenar (damga mürekkebi)
            void Edge(Vector2 aMin, Vector2 aMax)
            {
                var e = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                var ert = (RectTransform)e.transform; ert.SetParent(rt, false);
                ert.anchorMin = aMin; ert.anchorMax = aMax; ert.offsetMin = ert.offsetMax = Vector2.zero;
                var img = e.GetComponent<Image>(); img.color = red; img.raycastTarget = false;
            }
            const float k = 0.075f;
            Edge(new Vector2(0f, 0f), new Vector2(1f, k)); Edge(new Vector2(0f, 1f - k), new Vector2(1f, 1f));
            Edge(new Vector2(0f, 0f), new Vector2(k * 0.36f, 1f)); Edge(new Vector2(1f - k * 0.36f, 0f), new Vector2(1f, 1f));
            var tgo = new GameObject("DemoStampLabel", typeof(RectTransform), typeof(Text));
            var trt = (RectTransform)tgo.transform; trt.SetParent(rt, false);
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            var txt = tgo.GetComponent<Text>();
            var src = keeperLine;
            txt.font = src != null ? src.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 30; txt.fontStyle = FontStyle.Bold; txt.alignment = TextAnchor.MiddleCenter;
            txt.color = red; txt.raycastTarget = false; txt.text = label;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow; txt.verticalOverflow = VerticalWrapMode.Overflow;
            Debug.Log("[FENER] Ana menü: DEMO damgası eklendi.");
        }

        void OnDestroy()
        {
            LocalProfile.OnChanged -= HandleProfile;
            Loc.OnChanged -= RefreshKeeper;
            Loc.OnChanged -= RefreshSeason;
            var cm = ConnectionManager.Instance;
            if (m_Hooked && cm != null) cm.OnStatus -= HandleStatus;
        }

        void HandleProfile(LocalProfile p) => RefreshKeeper();

        public void RefreshKeeper()
        {
            var p = LocalProfile.Current;
            if (keeperLine != null) keeperLine.text = UIStrings.F(UIStrings.MenuKeeperLine, p.EffectiveNickname);
            if (keeperSwatch != null) keeperSwatch.color = PlayerCosmetics.GetColor(p.colorIndex);
            // [PLAYGROUND] playground build'inde vardiya satırı "Playground" (aynı Relay/IP/solo akışı, oturum playground modda açılır)
            if (Playground.IsActive && !demoMode && hostItem != null && hostItem.label != null) hostItem.label.text = "Playground";
        }

        public void ShowNote(string msg)
        {
            if (menuNote == null) return;
            if (menuNoteText != null) menuNoteText.text = msg;
            menuNote.Show();
            UISound.Stamp();
        }

        void HandleStatus(string s)
        {
            if (telegram == null || string.IsNullOrEmpty(s)) return;
            var cm = ConnectionManager.Instance;
            telegram.Show(s, cm != null && cm.IsBusy, 8f);
        }

        void NoNet() { telegram?.Show(UIStrings.NoNetManager, false, 6f); }

        void JoinCode()
        {
            if (codeEntry == null) return;
            var cm = ConnectionManager.Instance;
            if (cm == null) { NoNet(); return; }
            if (!codeEntry.IsComplete) { telegram?.Show(UIStrings.CodeMustBe6, false, 5f); return; }
            _ = cm.JoinByCode(codeEntry.Code);
        }

        void JoinIP()
        {
            var cm = ConnectionManager.Instance;
            if (cm == null) { NoNet(); return; }
            string ip = ipField != null ? ipField.text.Trim() : "";
            if (ip.Length == 0) ip = "127.0.0.1";
            PlayerPrefs.SetString("fener.lastIP", ip);
            string host = ip; ushort port = 0;
            int colon = ip.LastIndexOf(':');
            if (colon > 0 && ushort.TryParse(ip.Substring(colon + 1).Trim(), out var pp)) { host = ip.Substring(0, colon).Trim(); port = pp; }
            cm.JoinByIP(host, port);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Toggle(Sub s) => Open(m_Sub == s ? Sub.None : s);

        void Open(Sub s)
        {
            if (s == m_Sub) return;
            // öncekini kapat
            switch (m_Sub)
            {
                case Sub.Host: hostPanel?.Hide(); break;
                case Sub.Join: joinPanel?.Hide(); break;
                case Sub.Wardrobe: if (wardrobe != null && wardrobe.IsOpen) { m_Sub = Sub.None; wardrobe.Close(); } break;
                case Sub.Settings: if (settings != null && settings.IsOpen) { m_Sub = Sub.None; settings.Close(); } break;
            }
            m_Sub = s;
            switch (s)
            {
                case Sub.Host:
                    hostPanel?.Show();
                    RefreshSeason(); // [v0.15.1]
                    if (hostIPDesc != null) hostIPDesc.text = UIStrings.F(UIStrings.HostIPDesc, ConnectionManager.GetLocalIPv4(), ConnectionManager.Instance != null ? ConnectionManager.Instance.DefaultPort : (ushort)7777);
                    break;
                case Sub.Join: joinPanel?.Show(); break;
                case Sub.Wardrobe: wardrobe?.Open(); break;
                case Sub.Settings: settings?.Open(); break;
            }
            MarkItems();
        }

        void MarkItems()
        {
            if (hostItem != null) hostItem.Active = m_Sub == Sub.Host;
            if (joinItem != null) joinItem.Active = m_Sub == Sub.Join;
            if (wardrobeItem != null) wardrobeItem.Active = m_Sub == Sub.Wardrobe;
            if (settingsItem != null) settingsItem.Active = m_Sub == Sub.Settings;
        }

        protected override void Step(float dt)
        {
            if (demoMode || !Application.isPlaying) return;
            var cm = ConnectionManager.Instance;
            if (!m_Hooked && cm != null) { m_Hooked = true; cm.OnStatus += HandleStatus; }
            bool busy = cm != null && (cm.IsBusy || cm.IsInGame);
            if (hostRelay != null) hostRelay.Interactable = !busy;
            if (hostIP != null) hostIP.Interactable = !busy;
            if (hostSolo != null) hostSolo.Interactable = !busy;
            if (joinCodeButton != null) joinCodeButton.Interactable = !busy && codeEntry != null && codeEntry.IsComplete;
            if (joinIPButton != null) joinIPButton.Interactable = !busy;
            if (telegram != null && cm != null && !cm.IsBusy && cm.State == ConnectionState.Offline) { /* kendiliğinden kaybolur */ }
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && m_Sub != Sub.None) { UISound.Click(); Open(Sub.None); }
        }

        // ------------------------------------------------------------------ demo
        /// <summary>Önizleme: "root", "host", "join", "wardrobe", "settings".</summary>
        public void ApplyDemo(string page)
        {
            EnsureInit();
            demoMode = true;
            if (logbook != null) logbook.SetShown(true);
            RefreshKeeper();
            hostPanel?.SetShown(page == "host");
            joinPanel?.SetShown(page == "join");
            if (page == "wardrobe" && wardrobe != null) wardrobe.OpenImmediate();
            if (page == "settings" && settings != null) settings.OpenImmediate();
            m_Sub = page == "host" ? Sub.Host : page == "join" ? Sub.Join : page == "wardrobe" ? Sub.Wardrobe : page == "settings" ? Sub.Settings : Sub.None;
            MarkItems();
            if (page == "host" && hostIPDesc != null) hostIPDesc.text = UIStrings.F(UIStrings.HostIPDesc, "192.168.1.20", 7777);
            if (page == "host" && seasonBlock != null) // [v0.15.1] önizleme: örnek kayıt (4. gece)
            {
                seasonBlock.gameObject.SetActive(true);
                var fake = new SeasonSaveData { nightIndex = 3, teamMoney = 340, strikes = 1 };
                fake.installs.Add(new SeasonInstallSave { id = "pipeline", points = "11111" });
                fake.installs.Add(new SeasonInstallSave { id = "catapult", points = "110" });
                FillSeason(fake);
            }
            if (page == "root" && hostItem != null) hostItem.ForceHover(true);
            if (page == "join") { codeEntry?.SetCode("K7Q2"); if (codeEntry != null) codeEntry.previewFocused = true; telegram?.ShowImmediate(Loc.T("net.connecting")); }
            if (page == "root") { if (menuNoteText != null) menuNoteText.text = Loc.T("demo.hostQuit"); menuNote?.SetShown(true); }
        }
    }
}
