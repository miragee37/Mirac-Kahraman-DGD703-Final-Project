// Ada arayüzünün yöneticisi: HUD + ekranlar (dükkân, sonuç, mektup, mola, oyuncular, ayarlar, onay).
// Esc: üstteki ekranı kapat / mola aç. Tab: bekçi listesi. Evre değişince sonuç / "Kovuldunuz!" ekranlarını açar. Oyun durmaz.
using Fener.Core;
using Fener.Gameplay;
using Fener.Network;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fener.UI
{
    [DefaultExecutionOrder(50)]
    public class IslandUIController : UIWidget
    {
        public HudController hud;
        public ShopScreen shop;
        public ResultsScreen results;
        public LetterScreen firedLetter;
        public LetterScreen seasonLetter;
        public PauseScreen pause;
        public PlayersPanel players;
        public SettingsPanel settings;
        public ConfirmDialog confirm;
        public UISkin skin;
        [Tooltip("Önizleme/demo: oyun olaylarına bağlanma")] public bool demoMode;

        bool m_SettingsFromPause;
        GamePhase m_LastPhase = (GamePhase)255;

        protected override void OnInit()
        {
            if (skin != null) UISkin.Current = skin;
            if (pause != null)
            {
                pause.OnResume += () => pause.Close();
                pause.OnSettings += () => { m_SettingsFromPause = true; pause.Close(); settings?.Open(); };
                pause.OnPlayers += () => { pause.Close(); players?.Open(); };
                pause.OnLeave += AskLeave;
            }
            if (seasonLetter != null) seasonLetter.OnMenuRequested += AskLeave; // [DEMO CİLA] Demo Sonu → "Ana menü"
            if (settings != null) settings.OnClosed += () => { if (m_SettingsFromPause) { m_SettingsFromPause = false; pause?.Open(); } };
        }

        void OnEnable()
        {
            if (demoMode) return;
            NightManager.OnNightResult += HandleResult;
            NightManager.OnPhaseChanged += HandlePhase;
            GameplayEvents.OnShopOpenRequested += HandleShop;
            NightManager.OnDemoEndRequested += ShowDemoEnd; // [DEMO]
        }

        void ShowDemoEnd() { CloseTransient(); seasonLetter?.ShowDemoEnd(); }

        void OnDisable()
        {
            NightManager.OnNightResult -= HandleResult;
            NightManager.OnPhaseChanged -= HandlePhase;
            GameplayEvents.OnShopOpenRequested -= HandleShop;
            NightManager.OnDemoEndRequested -= ShowDemoEnd;
        }

        void Start()
        {
            if (demoMode || !Application.isPlaying) return;
            // geç katılım: zaten sonuç evresindeysek ekranı aç
            var nm = NightManager.Instance;
            if (nm != null && nm.IsSpawned) ApplyPhase(nm.Phase);
        }

        void HandleShop(Shop s) { if (shop != null) { CloseTransient(); shop.OpenFor(s); } }

        void HandleResult(ResultData d)
        {
            if (d.fired) return; // GameOver evresi mektubu açar
            CloseTransient();
            if (results != null) results.Show(d);
        }

        void HandlePhase(GamePhase prev, GamePhase cur) => ApplyPhase(cur);

        void ApplyPhase(GamePhase cur)
        {
            if (cur == m_LastPhase) return;
            m_LastPhase = cur;
            switch (cur)
            {
                case GamePhase.Results:
                    if (results != null && !results.IsOpen && NightManager.HasLastResult) { CloseTransient(); results.Show(NightManager.LastResult); }
                    break;
                case GamePhase.GameOver:
                    CloseTransient();
                    results?.Close();
                    firedLetter?.ShowFired();
                    break;
                default:
                    results?.Close();
                    firedLetter?.Close();
                    // [DEMO] demo mektubu kulübeye dönüşte açık kalır; 3. geceden sonra kulübeye her dönüşte gösterilir
                    bool demoOpen = seasonLetter != null && seasonLetter.IsOpen && seasonLetter.CurrentMode == LetterScreen.Mode.Demo;
                    if (!demoOpen) seasonLetter?.Close();
                    var nmD = NightManager.Instance;
                    if (cur == GamePhase.Hub && Demo.IsDemo && nmD != null && nmD.NightIndex >= Demo.LastNight) ShowDemoEnd();
                    break;
            }
        }

        /// <summary>Geçici ekranları (mola, dükkân, liste) kapatır.</summary>
        void CloseTransient()
        {
            pause?.Close(); shop?.Close(); players?.Close();
            if (settings != null && settings.IsOpen) { m_SettingsFromPause = false; settings.Close(); }
        }

        void AskLeave()
        {
            var cm = ConnectionManager.Instance;
            bool host = cm != null && (cm.State == ConnectionState.Host);
            pause?.Close();
            if (confirm != null)
            {
                confirm.Ask(host ? UIStrings.LeaveConfirmHost : UIStrings.LeaveConfirmClient, () =>
                {
                    LoadingCurtain.Show(UIStrings.LoadToMenu);
                    if (ConnectionManager.Instance != null) ConnectionManager.Instance.LeaveToMenu();
                }, UIStrings.PauseLeave);
            }
        }

        bool AnyBlockingOpen => (shop != null && shop.IsOpen) || (pause != null && pause.IsOpen) || (players != null && players.IsOpen)
                                || (settings != null && settings.IsOpen) || (confirm != null && confirm.IsOpen)
                                || (results != null && results.IsOpen) || (firedLetter != null && firedLetter.IsOpen) || (seasonLetter != null && seasonLetter.IsOpen);

        protected override void Step(float dt)
        {
            if (hud != null)
            {
                bool covered = (results != null && results.IsOpen) || (firedLetter != null && firedLetter.IsOpen) || (shop != null && shop.IsOpen)
                               || (seasonLetter != null && seasonLetter.IsOpen);
                hud.Covered = covered;
            }
            if (demoMode || !Application.isPlaying) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f1Key.wasPressedThisFrame) UIPrefs.HideHud = !UIPrefs.HideHud;
            if (kb.escapeKey.wasPressedThisFrame && !PhotoMode.ConsumedEscapeThisFrame) HandleEscape(); // [LEFTOVERS] selfie Esc'i yutar
            else if (kb.tabKey.wasPressedThisFrame && !IsTyping()) TogglePlayers();
        }

        static bool IsTyping()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var f = es.currentSelectedGameObject.GetComponent<UnityEngine.UI.InputField>();
            return f != null && f.isFocused;
        }

        void HandleEscape()
        {
            if (confirm != null && confirm.IsOpen) { confirm.Close(); return; }
            if (settings != null && settings.IsOpen) { settings.Close(); return; }
            if (players != null && players.IsOpen) { players.Close(); return; }
            if (shop != null && shop.IsOpen) { shop.Close(); return; }
            if (seasonLetter != null && seasonLetter.IsOpen) { seasonLetter.Close(); return; }
            if (pause != null && pause.IsOpen) { pause.Close(); return; }
            if ((results != null && results.IsOpen) || (firedLetter != null && firedLetter.IsOpen)) { pause?.Open(); return; }
            pause?.Open();
        }

        void TogglePlayers()
        {
            if (players == null) return;
            if (players.IsOpen) players.Close();
            else { pause?.Close(); players.Open(); }
        }

        void OnDestroy() { InputBlocker.Remove(this); }
    }
}
