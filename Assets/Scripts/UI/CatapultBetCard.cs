// [İDDİA] Mancınık iddia fişi (yerel). Talimat fişinin (HUD "Tutorial", UI_Panel_PaperTorn + ataç + daktilo başlık) çalışma anı kopyası,
// ekranın sağ ortasında: prefab/UIBuilder değişmez. BarrelCatapult iddia olaylarını dinler (kurallar: Gameplay/BarrelCatapultBets.cs).
//   Açık (5 sn): [1] Ağa ×2  [2] Karaya ×1,5  [3] Denize ×2,5 — aynı tuşa tekrar → 25 → 50 → 100 akçe. Açıkken 1/2/3 alet yuvasına gitmez.
//   Onay → "YAZILDI" damgası; kapanınca kayar gider. Sonuç (yalnız iddiaya giren): fiş 3 sn geri gelir, "KAZANDI"/"KAYBETTİ" damgası.
using Fener.Core;
using Fener.Gameplay;
using Fener.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fener.UI
{
    public class CatapultBetCard : MonoBehaviour
    {
        enum Mode { Hidden, Open, Closing, Result }

        static CatapultBetCard s_Inst;
        Mode m_Mode;
        int m_Round = -1, m_Choice = -1, m_Amount;
        bool m_Broke;
        float m_Deadline, m_HideAt, m_T, m_StampT, m_Pop;
        ulong m_Rider = ulong.MaxValue;
        string m_RiderName = "";
        // klon fiş
        HudController m_Hud;
        RectTransform m_Root, m_Stamp;
        CanvasGroup m_Group;
        Text m_Title, m_Step, m_Body, m_Skip, m_StampText;
        Vector2 m_Base;
        bool m_Warned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (s_Inst != null) return;
            var go = new GameObject("CatapultBetCard");
            DontDestroyOnLoad(go);
            s_Inst = go.AddComponent<CatapultBetCard>();
        }

        void OnEnable()
        {
            BarrelCatapult.OnBetOpened += HandleOpened;
            BarrelCatapult.OnBetAck += HandleAck;
            BarrelCatapult.OnBetClosed += HandleClosed;
            BarrelCatapult.OnBetResult += HandleResult;
        }

        void OnDisable()
        {
            BarrelCatapult.OnBetOpened -= HandleOpened;
            BarrelCatapult.OnBetAck -= HandleAck;
            BarrelCatapult.OnBetClosed -= HandleClosed;
            BarrelCatapult.OnBetResult -= HandleResult;
            GameInput.SlotKeysTaken = false;
        }

        // ---------------------------------------------------------------- olaylar
        void HandleOpened(int round, ulong rider, float window)
        {
            m_Round = round; m_Rider = rider; m_Choice = -1; m_Amount = 0; m_Broke = false;
            var rp = PlayerController.Get(rider);
            m_RiderName = rp != null ? rp.Nickname : Loc.T("toast.someone");
            m_Deadline = Time.time + window;
            m_Mode = Mode.Open; m_StampT = 0f; m_Pop = 1f;
            UISound.Paper();
        }

        void HandleAck(int round, byte choice, int amount)
        {
            if (round != m_Round || m_Mode != Mode.Open) return;
            if (amount <= 0) { m_Broke = true; UISound.Click(); return; }
            m_Broke = false;
            m_Choice = choice; m_Amount = amount; m_StampT = 0f; m_Pop = 1f;
            UISound.Stamp();
        }

        void HandleClosed(int round)
        {
            if (round != m_Round || m_Mode != Mode.Open) return;
            m_Mode = Mode.Closing; m_HideAt = Time.time + (m_Choice >= 0 ? 1.6f : 0.8f);
        }

        void HandleResult(ulong bettor, int net, byte outcome)
        {
            var me = PlayerController.Local;
            if (me == null || bettor != me.OwnerClientId) return;
            m_Mode = Mode.Result; m_HideAt = Time.time + 3.2f; m_StampT = 0f; m_Pop = 1f;
            m_Amount = net; m_Choice = outcome;
            if (net > 0) UISound.Stamp(); else UISound.Paper();
            if (me.Look != null && net > 0) me.Look.AddShake(0.12f);
        }

        // ---------------------------------------------------------------- her kare
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (m_Mode == Mode.Open)
            {
                var cat = BarrelCatapult.Instance;
                if (cat == null || PlayerController.Local == null) m_Mode = Mode.Hidden;
                else
                {
                    int k = ReadKey();
                    if (k >= 0) { cat.RequestBet(m_Round, k); UISound.Click(); }
                    if (Time.time > m_Deadline + 0.6f) { m_Mode = Mode.Closing; m_HideAt = Time.time + 0.8f; }
                }
            }
            else if ((m_Mode == Mode.Closing || m_Mode == Mode.Result) && Time.time > m_HideAt) m_Mode = Mode.Hidden;
            GameInput.SlotKeysTaken = m_Mode == Mode.Open;
            Draw(dt);
        }

        static int ReadKey()
        {
            var kb = Keyboard.current;
            if (kb == null || InputBlocker.IsBlocked) return -1;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 0;
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 1;
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 2;
            return -1;
        }

        // ---------------------------------------------------------------- çizim (talimat fişi kopyası)
        bool EnsureSlip()
        {
            if (m_Root != null) return true;
            if (m_Hud == null) m_Hud = FindFirstObjectByType<HudController>(FindObjectsInactive.Include);
            var src = m_Hud != null && m_Hud.tutorial != null ? m_Hud.tutorial.root : null;
            if (src == null)
            {
                if (!m_Warned) { m_Warned = true; Debug.LogWarning("[FENER] İddia fişi: HUD talimat fişi bulunamadı"); }
                return false;
            }
            var go = Instantiate(src.gameObject, src.parent, false);
            go.name = "CatapultBetSlip";
            m_Root = (RectTransform)go.transform;
            m_Root.anchorMin = m_Root.anchorMax = new Vector2(1f, 0.5f);
            m_Root.pivot = new Vector2(1f, 0.5f);
            m_Root.sizeDelta = new Vector2(560f, 150f);
            m_Root.localRotation = Quaternion.Euler(0f, 0f, 1.1f);
            m_Base = new Vector2(-28f, 70f);
            m_Root.anchoredPosition = m_Base;
            m_Group = go.GetComponent<CanvasGroup>();
            m_Title = Find("Title"); m_Step = Find("Step"); m_Body = Find("Body"); m_Skip = Find("Skip");
            if (m_Body != null) m_Body.rectTransform.sizeDelta = new Vector2(500f, 74f);
            if (m_Skip != null) m_Skip.rectTransform.sizeDelta = new Vector2(500f, 18f);
            var st = m_Root.Find("DoneStamp");
            m_Stamp = st as RectTransform;
            if (m_Stamp != null) m_StampText = m_Stamp.GetComponentInChildren<Text>(true);
            go.SetActive(false);
            return true;
        }

        Text Find(string n)
        {
            var t = m_Root.Find(n);
            return t != null ? t.GetComponent<Text>() : null;
        }

        void Draw(float dt)
        {
            bool visible = m_Mode != Mode.Hidden;
            if (!visible && m_T <= 0f) return;
            if (!EnsureSlip()) return;
            m_T = Mathf.MoveTowards(m_T, visible ? 1f : 0f, dt * (visible ? 3f : 3.5f));
            bool show = m_T > 0.001f;
            if (m_Root.gameObject.activeSelf != show) m_Root.gameObject.SetActive(show);
            if (!show) return;
            float e = visible ? UIUtil.EaseOutBack(m_T, 1.2f) : UIUtil.EaseOutCubic(m_T);
            m_Root.anchoredPosition = m_Base + new Vector2(Mathf.Lerp(620f, 0f, e), 0f);
            if (m_Group != null) m_Group.alpha = Mathf.Clamp01(m_T * 1.4f);
            m_Pop = Mathf.MoveTowards(m_Pop, 0f, dt * 3f);
            if (m_Body != null) m_Body.rectTransform.localScale = Vector3.one * (1f + UIUtil.EaseInCubic(m_Pop) * 0.05f);
            if (!visible) return; // kayarken son metin kalsın

            string title = Loc.T("cat.bet.title"), step = "", body, skip, stamp = null;
            if (m_Mode == Mode.Result)
            {
                bool won = m_Amount > 0;
                step = Loc.T(BarrelCatapult.BetChoiceKey(m_Choice));
                body = won ? Loc.F("cat.bet.cardWon", m_Amount) : m_Amount < 0 ? Loc.F("cat.bet.cardLost", -m_Amount) : Loc.T("cat.bet.cardCapped");
                skip = Loc.T("cat.bet.cardFoot");
                stamp = Loc.T(won ? "cat.bet.stampWon" : "cat.bet.stampLost");
            }
            else
            {
                float left = Mathf.Max(0f, m_Deadline - Time.time);
                step = m_Mode == Mode.Open ? Loc.F("cat.bet.secs", Mathf.CeilToInt(left)) : Loc.T("cat.bet.closed");
                body = Loc.F("cat.bet.cardBody", m_RiderName);
                if (m_Choice >= 0)
                {
                    skip = Loc.F("cat.bet.logged", m_Amount, m_RiderName, Loc.T(BarrelCatapult.BetChoiceKey(m_Choice)));
                    stamp = Loc.T("cat.bet.stampLogged");
                }
                else skip = m_Broke ? Loc.T("cat.bet.broke") : (Playground.IsActive ? Loc.T("cat.bet.hintFree") : Loc.T("cat.bet.hint"));
            }
            if (m_Title != null) m_Title.text = title;
            if (m_Step != null) m_Step.text = step;
            if (m_Body != null && m_Body.text != body) m_Body.text = body;
            if (m_Skip != null) { m_Skip.text = skip; if (!m_Skip.gameObject.activeSelf) m_Skip.gameObject.SetActive(true); }
            if (m_Stamp != null)
            {
                bool on = stamp != null;
                if (m_Stamp.gameObject.activeSelf != on) m_Stamp.gameObject.SetActive(on);
                if (on)
                {
                    if (m_StampText != null) m_StampText.text = stamp;
                    m_StampT = Mathf.MoveTowards(m_StampT, 1f, dt * 3f);
                    m_Stamp.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, UIUtil.EaseOutBack(m_StampT, 2.2f)) * 0.6f;
                }
            }
        }

        void OnDestroy() { if (s_Inst == this) s_Inst = null; if (m_Root != null) Destroy(m_Root.gameObject); }
    }
}
