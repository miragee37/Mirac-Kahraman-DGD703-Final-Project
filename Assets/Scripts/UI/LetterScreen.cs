// Fener İdaresi mektubu: "Kovuldunuz!" görevden uzaklaştırma yazısı, 5. gece sonunda "Sezon Tamamlandı" takdirnamesi
// veya [DEMO] 3. gece sonunda "Deneme Süresi Bitti" (teşekkür + tam sürüm + Steam istek listesi, ana menüye dön).
// [UI/UX course] Damga inince düğmeler DOTween ile sırayla belirir: Kovuldunuz → "Yeniden Başla" (kaptan; koşu sıfırlanır) +
// "Ana Menü" (herkes, ayrılma onayı); istemci "Kaptan yeniden başlatacak..." görür. Sezon → "Tamam" + "Ana Menü".
using Fener.Core;
using Fener.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class LetterScreen : UIScreen
    {
        public Text letterHead;
        public Text title;
        public Text subject;
        public Text body;
        public Text signature;
        public RectTransform stamp;
        public Text stampText;
        public Image stampBox;
        public Image waxSeal;
        public Text footer;
        public BrassButton button;
        [Tooltip("[DEMO CİLA] Demo Sonu: Steam istek listesi düğmesi (Demo.StoreUrl)")] public BrassButton wishlistButton;
        [Tooltip("[DEMO CİLA] Demo Sonu: ana menü bağlantısı")] public Button menuLink;
        public Text menuLinkText;
        [Header("[UI/UX course] end-screen buttons")]
        [Tooltip("Main Menu brass button (Fired + Season; Demo keeps its own menu link)")] public BrassButton menuButton;
        [Tooltip("Fired, clients: 'waiting for the captain to restart' (shown in place of Restart)")] public Text waitText;
        [Tooltip("DOTween staggered pop-in of the buttons after the stamp lands")] public EndButtonsIntro buttonsIntro;
        bool m_ButtonsShown;

        public enum Mode { Fired, Season, Demo }
        Mode m_Mode;
        float m_T;
        bool m_Stamped;
        public bool demo;
        /// <summary>Preview only: show the client (non-host) variant.</summary>
        [System.NonSerialized] public bool demoClient;

        /// <summary>[DEMO CİLA] Demo Sonu mektubunda "Ana menü" (IslandUIController ayrılma onayını açar).</summary>
        public event System.Action OnMenuRequested;

        public Mode CurrentMode => m_Mode;

        protected override void OnInit()
        {
            if (wishlistButton != null) wishlistButton.AddListener(() =>
            {
                if (demo) return;
                Debug.Log("[FENER] Demo Sonu: mağaza sayfası açılıyor " + Demo.StoreUrl);
                Application.OpenURL(Demo.StoreUrl);
            });
            if (menuLink != null) menuLink.onClick.AddListener(() =>
            {
                UISound.Click();
                if (demo) return;
                Close();
                OnMenuRequested?.Invoke();
            });
            // [UI/UX course] Main Menu: the letter stays open behind the leave confirm (cancel = back to the letter)
            if (menuButton != null) menuButton.AddListener(() => { if (demo) return; OnMenuRequested?.Invoke(); });
            if (button != null) button.AddListener(() =>
            {
                if (m_Mode == Mode.Demo)
                {
                    // [M1] "Bir gece daha": mektup kapanır, ekip kulübede kalır ve aynı geceyi tekrar oynayabilir (ana menü: mola menüsü)
                    Close();
                    return;
                }
                if (m_Mode == Mode.Season) { Close(); return; }
                if (demo) return;
                var nm = NightManager.Instance; if (nm != null) nm.RequestContinue();
            });
        }

        public void ShowFired() { Setup(Mode.Fired); Open(); transform.SetAsLastSibling(); }
        public void ShowSeason() => ShowSeason(null);
        /// <summary>[M6] Sezon sonu mektubu + istatistik paragrafı (Büyük Final raporundan).</summary>
        public void ShowSeason(string stats) { m_SeasonStats = stats; Setup(Mode.Season); Open(); transform.SetAsLastSibling(); }
        string m_SeasonStats;
        /// <summary>[DEMO] 3. gecenin sonunda: teşekkür + tam sürümde neler var + istek listesi + ana menüye dön.</summary>
        public void ShowDemoEnd()
        {
            if (IsOpen && m_Mode == Mode.Demo) return;
            Setup(Mode.Demo); Open(); transform.SetAsLastSibling();
            Debug.Log("[FENER] DEMO SONU mektubu gösterildi.");
        }

        void Setup(Mode m)
        {
            EnsureInit();
            m_Mode = m; m_T = 0f; m_Stamped = false;
            if (letterHead != null) letterHead.text = UIStrings.FiredLetterHead;
            if (title != null) title.text = m == Mode.Fired ? UIStrings.FiredTitle : m == Mode.Demo ? Loc.T("demo.title") : UIStrings.SeasonTitle;
            if (subject != null) subject.text = m == Mode.Fired ? UIStrings.FiredSubject : m == Mode.Demo ? Loc.T("demo.subject") : UIStrings.SeasonSubject;
            if (body != null)
            {
                body.supportRichText = true;
                body.text = m == Mode.Demo
                    ? string.Join("\n\n", Loc.Lines("demo.body"))
                    : string.Join("\n\n", m == Mode.Fired ? UIStrings.FiredBody : UIStrings.SeasonBody)
                      + (m == Mode.Season && !string.IsNullOrEmpty(m_SeasonStats) ? "\n\n<i>" + m_SeasonStats + "</i>" : ""); // [M6]
            }
            if (signature != null) signature.text = UIStrings.FiredSign;
            if (stampText != null) stampText.text = m == Mode.Fired ? UIStrings.FiredStamp : m == Mode.Demo ? Loc.T("demo.stamp") : UIStrings.SeasonStamp;
            UIUtil.SetActive(waxSeal, m == Mode.Season);
            UIUtil.SetActive(stamp, false);
            // [UI/UX course] Fired = game over → "Restart" (host: NightManager continue = run reset to night 1)
            if (button != null) button.SetLabel(m == Mode.Fired ? UIStrings.Restart : m == Mode.Demo ? Loc.T("demo.again") : UIStrings.Ok);
            if (menuButton != null) menuButton.SetLabel(UIStrings.MainMenu);
            UIUtil.SetActive(button, false); UIUtil.SetActive(menuButton, false); UIUtil.SetActive(waitText, false);
            if (waitText != null) waitText.text = UIStrings.WaitHostRestart;
            m_ButtonsShown = false;
            if (wishlistButton != null) { UIUtil.SetActive(wishlistButton, m == Mode.Demo); wishlistButton.SetLabel(Loc.T("demo.wishlist")); }
            if (menuLink != null) UIUtil.SetActive(menuLink, m == Mode.Demo);
            if (menuLinkText != null) menuLinkText.text = Loc.T("demo.toMenu");
        }

        public void SkipToEnd() { m_T = 2f; m_Stamped = true; UIUtil.SetActive(stamp, true); ApplyStamp(1f); }

        protected override void Step(float dt)
        {
            if (!IsOpen) return;
            m_T += dt;
            float st = (m_T - 0.9f) / 0.4f;
            if (st > 0f && !m_Stamped) { UIUtil.SetActive(stamp, true); }
            if (st > 0f) ApplyStamp(st);
            if (!m_Stamped && st >= 0.55f) { m_Stamped = true; UISound.Stamp(); }
            bool isHost = (demo && !demoClient) || (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer);
            // [UI/UX course] buttons appear once the stamp has landed (DOTween staggered pop-in); clients get "waiting" instead of Restart
            if (m_Stamped)
            {
                UIUtil.SetActive(button, m_Mode != Mode.Fired || isHost);
                UIUtil.SetActive(menuButton, m_Mode != Mode.Demo);
                UIUtil.SetActive(waitText, m_Mode == Mode.Fired && !isHost);
                if (!m_ButtonsShown) { m_ButtonsShown = true; if (buttonsIntro != null) buttonsIntro.Play(); }
            }
            if (footer != null)
            {
                if (m_Mode == Mode.Fired)
                {
                    var nm = NightManager.Instance;
                    float secs = demo ? 12f : (nm != null ? nm.PhaseSecondsRemaining : 0f);
                    footer.text = secs > 0.5f ? UIStrings.F(UIStrings.FiredRestart, Mathf.CeilToInt(secs)) : "";
                }
                else footer.text = m_Mode == Mode.Demo ? Loc.T("demo.footer") : UIStrings.ResultsOffice;
            }
        }

        void ApplyStamp(float t)
        {
            if (stamp == null) return;
            t = Mathf.Clamp01(t);
            float fall = Mathf.Clamp01(t / 0.55f);
            float s = t < 0.55f ? Mathf.Lerp(2.4f, 0.93f, UIUtil.EaseInCubic(fall)) : Mathf.Lerp(0.93f, 1f, UIUtil.EaseOutBack((t - 0.55f) / 0.45f, 3f));
            stamp.localScale = new Vector3(s, s, 1f);
            stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(18f, 8f, UIUtil.EaseOutCubic(fall)));
            float a = t < 0.55f ? 0.3f * fall : 0.9f;
            Color c = m_Mode == Mode.Season ? UIColors.InkBlue : UIColors.StampRed;
            if (stampText != null) stampText.color = UIColors.A(c, a);
            if (stampBox != null) stampBox.color = UIColors.A(c, a);
        }
    }
}
