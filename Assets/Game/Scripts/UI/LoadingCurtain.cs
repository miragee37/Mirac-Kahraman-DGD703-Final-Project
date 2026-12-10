// Sahne geçiş perdesi: lacivert zemin üstüne kâğıt sefer fişi kayar ("Feribot adaya yanaşıyor..."). Sahneler arası yaşar (tek kopya).
// Bağlantı durumuna ve sahne yüklenmesine kendisi bakar; asla takılı kalmaz (zaman aşımı).
using Fener.Network;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Fener.UI
{
    [DefaultExecutionOrder(-100)]
    public class LoadingCurtain : UIWidget
    {
        public static LoadingCurtain Instance { get; private set; }

        public Canvas canvas;
        public Image backdrop;
        public RectTransform slip;
        public Text message;
        public Text dots;
        public Text footer;
        public RectTransform emblem;
        [Tooltip("Perde en az bu kadar görünsün (sn)")] public float minVisible = 0.9f;
        [Tooltip("Güvenlik: en fazla bu kadar açık kalsın (sn)")] public float maxVisible = 25f;

        float m_T, m_Shown, m_Time;
        bool m_Want, m_WaitScene;
        string m_Msg = "";
        ConnectionState m_LastState = ConnectionState.Offline;
        bool m_Hooked;

        protected override void Awake()
        {
            if (Application.isPlaying)
            {
                if (Instance != null && Instance != this) { Destroy(gameObject); return; }
                Instance = this;
                // [LEFTOVERS] KÖK NEDEN (gökyüzünde dev "Fe…/Fr…" yazısı): bu Canvas prefab'da iç içe (alt) canvas olarak
                // m_RenderMode=WorldSpace ile kayıtlıydı; alt canvas'ta yok sayılır ama kökten ayrılınca dünya uzayında 1 piksel = 1 m
                // çiziliyordu (soluk kâğıt fiş + yazı ağaçların arkasında). Ayrılmadan önce kök ölçekleyiciyi kopyala, Overlay'e zorla.
                var parentScaler = GetComponentInParent<CanvasScaler>();
                transform.SetParent(null, false);
                DontDestroyOnLoad(gameObject);
                if (canvas == null) canvas = GetComponent<Canvas>();
                if (canvas != null) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 30000; }
                if (GetComponent<CanvasScaler>() == null)
                {
                    var sc = gameObject.AddComponent<CanvasScaler>();
                    if (parentScaler != null && parentScaler != sc)
                    {
                        sc.uiScaleMode = parentScaler.uiScaleMode; sc.referenceResolution = parentScaler.referenceResolution;
                        sc.screenMatchMode = parentScaler.screenMatchMode; sc.matchWidthOrHeight = parentScaler.matchWidthOrHeight;
                    }
                    else { sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920f, 1080f); sc.matchWidthOrHeight = 0.5f; }
                }
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }
            base.Awake();
            Apply();
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; SceneManager.sceneLoaded -= HandleSceneLoaded; }
            var cm = ConnectionManager.Instance;
            if (m_Hooked && cm != null) cm.OnStateChanged -= HandleState;
        }

        public static void Show(string msg)
        {
            var c = Instance; if (c == null) return;
            c.m_Msg = msg; c.m_Want = true; c.m_Shown = 0f; c.m_WaitScene = true;
            if (c.message != null) c.message.text = msg;
        }

        public static void Hide() { var c = Instance; if (c != null) { c.m_Want = false; } }

        /// <summary>Önizleme: perdeyi tam açık göster.</summary>
        public void ShowImmediate(string msg) { EnsureInit(); m_Msg = msg; m_Want = true; m_T = 1f; if (message != null) message.text = msg; Apply(); }

        void HandleState(ConnectionState s)
        {
            if (s == m_LastState) return;
            var prev = m_LastState; m_LastState = s;
            var cm = ConnectionManager.Instance;
            switch (s)
            {
                case ConnectionState.Host:
                case ConnectionState.Solo:
                    Show(UIStrings.LoadToIsland); break;
                case ConnectionState.Client:
                    Show(UIStrings.LoadJoin); break;
                case ConnectionState.Disconnecting:
                    Show(UIStrings.LoadToMenu); break;
                case ConnectionState.Offline:
                    // başarısız bağlantı denemesi: menüde kal, perdeyi kaldır
                    if (prev == ConnectionState.Connecting) Hide();
                    else m_WaitScene = false;
                    break;
            }
        }

        void HandleSceneLoaded(Scene s, LoadSceneMode m) { m_WaitScene = false; }

        protected override void Step(float dt)
        {
            m_Time += dt;
            if (Application.isPlaying && !m_Hooked && ConnectionManager.Instance != null)
            {
                m_Hooked = true; ConnectionManager.Instance.OnStateChanged += HandleState; m_LastState = ConnectionManager.Instance.State;
            }
            if (m_Want)
            {
                m_Shown += dt;
                // [LEFTOVERS] istemcide "Client" durumu sahne yüklendikten SONRA gelebiliyor (m_WaitScene 25 sn takılı kalıyordu):
                // yerel oyuncu doğduysa sahne hazırdır.
                bool sceneReady = !m_WaitScene || (Fener.Player.PlayerController.Local != null && Fener.Player.PlayerController.Local.IsSpawned);
                if ((sceneReady && m_Shown > minVisible + 0.4f) || m_Shown > maxVisible) m_Want = false;
            }
            m_T = Mathf.MoveTowards(m_T, m_Want ? 1f : 0f, dt * (m_Want ? 3.2f : 1.8f));
            Apply();
        }

        void Apply()
        {
            bool on = m_T > 0.001f;
            if (canvas != null) canvas.enabled = on;
            if (!on) return;
            if (backdrop != null) backdrop.color = UIColors.A(UIColors.Night, Mathf.Clamp01(m_T * 1.6f));
            if (slip != null)
            {
                float e = m_Want ? UIUtil.EaseOutBack(m_T, 1.1f) : UIUtil.EaseOutCubic(m_T);
                slip.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-1400f, 0f, e), 0f);
                slip.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(10f, -2f, e));
            }
            int nd = 1 + (int)(m_Time * 2.5f) % 3;
            if (dots != null) dots.text = new string('.', nd);
            else if (message != null) message.text = m_Msg + new string('.', nd) + new string(' ', 3 - nd);
            if (emblem != null) emblem.localRotation = Quaternion.Euler(0, 0, 9f + Mathf.Sin(m_Time * 0.7f) * 1.5f);
        }
    }
}
