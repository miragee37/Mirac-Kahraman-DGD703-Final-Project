using Fener.Core;
// "VARDİYA RAPORU": daktiloyla satır satır yazılır (her harf grubunda ui_type), övgüler, sonra büyük kırmızı damga TAK diye vurulur
// (ui_stamp + ölçek vuruşu + hafif dönüş + kâğıt sarsıntısı). Kaptan "Kulübeye Dön"; diğerleri "Kaptan bekleniyor". Başarılıysa oylama panosu.
// [UI/UX course] İHTAR (başarısız gece) → kaptan düğmesi "Yeniden Başla" (aynı gece tekrar). Herkese "Ana Menü" (ayrılma onayı).
// Düğmeler damgadan sonra DOTween ile sırayla belirir (EndButtonsIntro).
using System.Collections.Generic;
using System.Text;
using Fener.Gameplay;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class ResultsScreen : UIScreen
    {
        [Header("Rapor")]
        public RectTransform sheet;
        public Text header;
        public Text body;
        public Text awardsHeader;
        public Text awards;
        public Text office;
        [Header("Damga")]
        public RectTransform stamp;
        public Image stampBox;
        public Text stampText;
        public Image stampInkSplat;
        [Header("Alt")]
        public BrassButton continueButton;
        [Tooltip("[UI/UX] Main Menu (everyone) → IslandUIController leave confirm")] public BrassButton menuButton;
        [Tooltip("[UI/UX] DOTween staggered pop-in of the button row after the stamp")] public EndButtonsIntro buttonsIntro;
        public Text waitText;
        public Text autoText;
        public VoteBoard voteBoard;
        public LetterScreen seasonLetter;
        [Tooltip("Harf/sn")] public float typeSpeed = 70f;
        [Tooltip("En fazla övgü satırı")] public int maxAwards = 4;

        enum St { Idle, Typing, Awards, StampDelay, Stamping, Done }
        St m_State = St.Idle;
        ResultData m_Data;
        readonly List<string> m_Lines = new List<string>();
        readonly List<string> m_AwardLines = new List<string>();
        readonly StringBuilder m_Typed = new StringBuilder();
        int m_Line, m_Char;
        float m_Acc, m_Timer, m_StampT, m_Shake;
        bool m_Impacted, m_SeasonShown, m_ButtonsShown;
        /// <summary>[UI/UX] "Main Menu" pressed (IslandUIController opens the leave confirm; the report stays open behind it).</summary>
        public event System.Action OnMenuRequested;
        Vector2 m_SheetPos; bool m_SheetPosSet;
        Vector3 m_SplatScale = Vector3.one; bool m_SplatScaleSet; // [v0.15.2 JUICE]
        public bool demo;
        public bool demoIsHost = true;

        protected override void OnInit()
        {
            if (continueButton != null) continueButton.AddListener(() =>
            {
                if (demo) return;
                var nm = NightManager.Instance; if (nm != null) nm.RequestContinue();
            });
            if (menuButton != null) menuButton.AddListener(() => { if (demo) return; OnMenuRequested?.Invoke(); });
        }

        public void Show(ResultData data)
        {
            EnsureInit();
            m_Data = data;
            m_Lines.Clear(); m_AwardLines.Clear();
            m_Lines.AddRange(data.ReportLines());
            foreach (var a in data.GetAwards()) { if (m_AwardLines.Count >= maxAwards) break; m_AwardLines.Add($"{a.title}: {a.playerName} — {a.valueText}"); }
            if (header != null) header.text = data.Header;
            LayoutBody();
            if (body != null) body.text = "";
            if (awards != null) awards.text = "";
            if (awardsHeader != null) { awardsHeader.text = UIStrings.ResultsAwards; UIUtil.SetActive(awardsHeader, false); }
            if (stampText != null) stampText.text = data.StampText;
            Color sc = data.success ? UIColors.StampRed : UIColors.StampRedDark;
            if (stampBox != null) stampBox.color = UIColors.A(sc, 0f);
            if (stampText != null) stampText.color = UIColors.A(sc, 0f);
            if (stampInkSplat != null) stampInkSplat.color = UIColors.A(sc, 0f);
            UIUtil.SetActive(stamp, false);
            UIUtil.SetActive(continueButton, false);
            UIUtil.SetActive(menuButton, false);
            UIUtil.SetActive(waitText, false);
            m_ButtonsShown = false;
            // [UI/UX course] STRIKE = this night is lost → "Restart" replays it; PASSED → "Back to the Cabin" (next night)
            if (continueButton != null) continueButton.SetLabel(data.success ? UIStrings.ResultsContinueHost : UIStrings.Restart);
            if (menuButton != null) menuButton.SetLabel(UIStrings.MainMenu);
            m_Line = 0; m_Char = 0; m_Acc = 0f; m_Timer = 0.5f; m_StampT = 0f; m_Impacted = false; m_SeasonShown = false;
            m_Typed.Length = 0;
            m_State = St.Typing;
            if (voteBoard != null && voteBoard.panel != null) voteBoard.panel.SetShown(false);
            Open();
        }

        float m_BaseSpacing, m_AwardsHeaderY, m_AwardsY; bool m_LayoutBase;

        /// <summary>[M2 UI] Rapor uzayınca (kurulumlar, mancınık satırı) övgüler gövdenin altına kayar; çok satırda aralık biraz sıkışır.</summary>
        void LayoutBody()
        {
            if (body == null) return;
            if (!m_LayoutBase)
            {
                m_LayoutBase = true; m_BaseSpacing = body.lineSpacing;
                m_AwardsHeaderY = awardsHeader != null ? awardsHeader.rectTransform.anchoredPosition.y : 0f;
                m_AwardsY = awards != null ? awards.rectTransform.anchoredPosition.y : 0f;
            }
            body.lineSpacing = m_Lines.Count > 10 ? m_BaseSpacing * 0.88f : m_BaseSpacing;
            var rt = body.rectTransform;
            var gs = body.GetGenerationSettings(new Vector2(rt.rect.width, 0f));
            float h = body.cachedTextGeneratorForLayout.GetPreferredHeight(string.Join("\n", m_Lines), gs) / Mathf.Max(0.01f, body.pixelsPerUnit);
            float bottom = rt.anchoredPosition.y - h;
            float ahY = Mathf.Min(m_AwardsHeaderY, bottom - 4f);
            float d = ahY - m_AwardsHeaderY;
            if (awardsHeader != null) { var a = awardsHeader.rectTransform; a.anchoredPosition = new Vector2(a.anchoredPosition.x, ahY); }
            if (awards != null) { var a = awards.rectTransform; a.anchoredPosition = new Vector2(a.anchoredPosition.x, m_AwardsY + d); }
            // uzun raporda övgüler damganın altına girmesin: en fazla 3 satır
            if (d < -20f || m_Lines.Count >= 11) while (m_AwardLines.Count > 3) m_AwardLines.RemoveAt(m_AwardLines.Count - 1);
        }

        /// <summary>Önizleme/atlama: her şeyi anında bitmiş göster.</summary>
        public void SkipToEnd()
        {
            m_Typed.Length = 0;
            foreach (var l in m_Lines) m_Typed.AppendLine(l);
            if (body != null) body.text = m_Typed.ToString().TrimEnd();
            if (awards != null) awards.text = string.Join("\n", m_AwardLines);
            UIUtil.SetActive(awardsHeader, m_AwardLines.Count > 0);
            m_State = St.Stamping; m_StampT = 1f; m_Impacted = true;
            UIUtil.SetActive(stamp, true);
            ApplyStamp(1f);
            Finish();
        }

        protected override void Step(float dt)
        {
            if (m_State == St.Idle) return;
            switch (m_State)
            {
                case St.Typing: TypeStep(dt, m_Lines, body, St.Awards); break;
                case St.Awards:
                    if (m_AwardLines.Count == 0) { m_State = St.StampDelay; m_Timer = 0.45f; break; }
                    if (awardsHeader != null && !awardsHeader.gameObject.activeSelf) { UIUtil.SetActive(awardsHeader, true); m_Line = 0; m_Char = 0; m_Typed.Length = 0; m_Timer = 0.35f; }
                    TypeStep(dt, m_AwardLines, awards, St.StampDelay);
                    break;
                case St.StampDelay:
                    m_Timer -= dt;
                    if (m_Timer <= 0f) { m_State = St.Stamping; m_StampT = 0f; UIUtil.SetActive(stamp, true); }
                    break;
                case St.Stamping:
                    m_StampT += dt / 0.42f;
                    ApplyStamp(m_StampT);
                    if (!m_Impacted && m_StampT >= 0.55f) { m_Impacted = true; m_Shake = 1f; UISound.Stamp(); }
                    if (m_StampT >= 1f) Finish();
                    break;
                case St.Done:
                    m_Timer += dt;
                    if (m_Data.seasonCompleted && !m_SeasonShown && m_Timer > 1.4f && seasonLetter != null && !demo)
                    { m_SeasonShown = true; seasonLetter.ShowSeason(m_Data.SeasonStatsText); } // [M6] final metni + sezon istatistiği
                    // [DEMO] 3. gecenin raporundan sonra "Demo sonu" mektubu
                    // [A-LİSTESİ] başarısız 3. gece demo bitirmez: aynı gece tekrar oynanır
                    if (!m_Data.fired && m_Data.success && Demo.EndsAfter(m_Data.NightNumber) && !m_SeasonShown && m_Timer > 1.4f && seasonLetter != null && !demo)
                    { m_SeasonShown = true; seasonLetter.ShowDemoEnd(); }
                    break;
            }
            // kâğıt sarsıntısı
            // [QA FIX] sheet = PaperPanel'in kendisi: konumu ilk karede (panel henüz ekran dışındayken) yakalayıp her kare yazmak
            // raporu ekran dışında kilitliyordu (sonuç ekranı görünmüyordu). Artık sadece sarsıntı sırasında, o anki konum etrafında.
            m_Shake = Mathf.MoveTowards(m_Shake, 0f, dt * 4f);
            if (sheet != null)
            {
                if (m_Shake > 0.001f)
                {
                    if (!m_SheetPosSet) { m_SheetPos = sheet.anchoredPosition; m_SheetPosSet = true; }
                    sheet.anchoredPosition = m_SheetPos + new Vector2(Mathf.Sin(Time.unscaledTime * 70f), Mathf.Cos(Time.unscaledTime * 63f)) * 5f * m_Shake;
                }
                else if (m_SheetPosSet) { sheet.anchoredPosition = m_SheetPos; m_SheetPosSet = false; }
            }
            // alt bilgi
            var nm = NightManager.Instance;
            bool isHost = demo ? demoIsHost : (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer);
            if (m_State == St.Done)
            {
                UIUtil.SetActive(continueButton, isHost);
                UIUtil.SetActive(menuButton, true);
                UIUtil.SetActive(waitText, !isHost);
                if (waitText != null) waitText.text = m_Data.success ? UIStrings.ResultsWaitHost : UIStrings.WaitHostRestart;
                if (!m_ButtonsShown) { m_ButtonsShown = true; if (buttonsIntro != null) buttonsIntro.Play(); } // [UI/UX] DOTween pop-in
            }
            if (autoText != null)
            {
                float secs = demo ? 18f : (nm != null ? nm.PhaseSecondsRemaining : 0f);
                autoText.text = secs > 0.5f ? UIStrings.F(UIStrings.ResultsAuto, Mathf.CeilToInt(secs)) : "";
            }
        }

        void TypeStep(float dt, List<string> lines, Text target, St next)
        {
            if (m_Timer > 0f) { m_Timer -= dt; return; }
            if (m_Line >= lines.Count) { m_State = next; m_Line = 0; m_Char = 0; m_Typed.Length = 0; m_Timer = 0.25f; return; }
            m_Acc += dt * typeSpeed;
            string line = lines[m_Line];
            while (m_Acc >= 1f && m_Char < line.Length)
            {
                m_Acc -= 1f;
                m_Typed.Append(line[m_Char]);
                if (line[m_Char] != ' ') UISound.Type();
                m_Char++;
            }
            if (target != null) target.text = m_Typed.ToString() + (Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.35f ? "_" : "");
            if (m_Char >= line.Length)
            {
                m_Typed.Append('\n');
                m_Line++; m_Char = 0; m_Acc = 0f; m_Timer = 0.16f;
                if (target != null) target.text = m_Typed.ToString().TrimEnd();
            }
        }

        void ApplyStamp(float t)
        {
            if (stamp == null) return;
            t = Mathf.Clamp01(t);
            float fall = Mathf.Clamp01(t / 0.55f);
            float scale = t < 0.55f ? Mathf.Lerp(2.6f, 0.92f, UIUtil.EaseInCubic(fall)) : Mathf.Lerp(0.92f, 1f, UIUtil.EaseOutBack((t - 0.55f) / 0.45f, 3f));
            // [v0.15.2 JUICE] vuruş anında damga yayvanlaşıp (squash) geri toplanır; mürekkep lekesi dışa doğru fışkırır
            float sq = t >= 0.55f ? Mathf.Exp(-10f * (t - 0.55f) / 0.45f) : 0f;
            if (t >= 1f) sq = 0f;
            stamp.localScale = new Vector3(scale * (1f + 0.16f * sq), scale * (1f - 0.14f * sq), 1f);
            if (stampInkSplat != null)
            {
                if (!m_SplatScaleSet) { m_SplatScaleSet = true; m_SplatScale = stampInkSplat.rectTransform.localScale; }
                float burst = t >= 0.55f && t < 1f ? Mathf.LerpUnclamped(0.55f, 1f, UIUtil.EaseOutBack((t - 0.55f) / 0.45f, 2.2f)) : 1f;
                stampInkSplat.rectTransform.localScale = m_SplatScale * burst;
            }
            stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-24f, -11f, UIUtil.EaseOutCubic(fall)));
            float ink = t < 0.55f ? Mathf.Lerp(0f, 0.35f, fall) : 0.92f;
            Color sc = m_Data.success ? UIColors.StampRed : UIColors.StampRedDark;
            if (stampBox != null) stampBox.color = UIColors.A(sc, ink);
            if (stampText != null) stampText.color = UIColors.A(sc, ink);
            if (stampInkSplat != null) stampInkSplat.color = UIColors.A(sc, t >= 0.55f ? 0.18f : 0f);
        }

        void Finish()
        {
            m_State = St.Done; m_Timer = 0f;
            if (body != null) body.text = body.text.TrimEnd('_').TrimEnd();
            if (awards != null) awards.text = awards.text.TrimEnd('_').TrimEnd();
            if (voteBoard != null && voteBoard.HasOffer && m_Data.success && !m_Data.fired && voteBoard.panel != null)
            {
                if (demo) voteBoard.panel.SetShown(true); else voteBoard.panel.Show();
            }
        }

        protected override void OnClosedInternal()
        {
            m_State = St.Idle;
            if (voteBoard != null && voteBoard.panel != null) voteBoard.panel.Hide();
        }
    }
}
