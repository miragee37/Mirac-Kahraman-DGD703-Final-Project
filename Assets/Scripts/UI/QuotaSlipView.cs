// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== kota fişi
    [Serializable]
    public class QuotaSlipView
    {
        public RectTransform root;
        public Text nightLine;
        public Text mainLine;
        public Image progress;
        public Text strikesLabel;
        public Image[] strikeMarks;
        public RectTransform doneStamp;
        public Text doneStampText;
        [Tooltip("[UI/UX] DOTween punch on a wrapper above mainLine (mainLine's own scale is driven below)")]
        public TextPunchOnChange valuePunch;

        int m_LastEarn = -1; float m_Punch; float m_StampT = -1f;
        // [v0.15.2 JUICE] sayarak artan kazanç/kasa, "+80" pop'u, yaylı kota çubuğu + dolunca sekme/parıltı, İHTAR kutusu "pat"
        float m_ShownVal = -1f; int m_ShownInt = int.MinValue; bool m_ShownHub; int m_TargetPrev = int.MinValue;
        Text m_Delta; float m_DeltaT = -1f; Vector2 m_DeltaBase;
        Spring m_Fill; bool m_FillInit; float m_FullT = -1f; bool m_WasDone; Vector3 m_ProgScale = Vector3.one; bool m_ProgScaleSet;
        int m_SeenStrikes = -1; float[] m_StrikeT; Vector3[] m_StrikeScale; Quaternion[] m_StrikeRot;
        float m_StartT = -1f; bool m_TextHub;
        int m_LastMoney = -1, m_QuotaShown = -1; int m_LangText = -1;

        /// <summary>[v0.15.2 JUICE] "+80" / "-120" yazısı: değerin üstünde belirip yukarı süzülür ve solar.</summary>
        void ShowDelta(int d)
        {
            if (!Application.isPlaying || mainLine == null || !Visible) return;
            if (m_Delta == null)
            {
                m_Delta = UnityEngine.Object.Instantiate(mainLine, mainLine.transform.parent);
                m_Delta.name = "DeltaPop";
                m_Delta.raycastTarget = false;
                m_Delta.fontSize = Mathf.RoundToInt(mainLine.fontSize * 0.9f);
                m_Delta.fontStyle = FontStyle.Bold;
                m_Delta.horizontalOverflow = HorizontalWrapMode.Overflow;
                m_DeltaBase = mainLine.rectTransform.anchoredPosition + new Vector2(0f, mainLine.rectTransform.rect.height * 0.75f + 6f);
            }
            m_Delta.text = d > 0 ? "+" + d : d.ToString();
            m_Delta.color = d > 0 ? UIColors.GoodInk : UIColors.StampRed;
            m_DeltaT = 0f;
            UIUtil.SetActive(m_Delta, true);
        }

        void StepDelta(float dt)
        {
            if (m_Delta == null) return;
            if (m_DeltaT < 0f) { UIUtil.SetActive(m_Delta, false); return; }
            m_DeltaT += dt;
            const float life = 1.25f;
            float u = Mathf.Clamp01(m_DeltaT / life);
            var rt = m_Delta.rectTransform;
            rt.anchoredPosition = m_DeltaBase + new Vector2(0f, UIUtil.EaseOutCubic(u) * 26f);
            float pop = m_DeltaT < 0.25f ? Mathf.LerpUnclamped(0.4f, 1f, UIUtil.EaseOutBack(m_DeltaT / 0.25f, 3f)) : 1f;
            rt.localScale = new Vector3(pop, pop, 1f);
            UIUtil.SetAlpha(m_Delta, u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f);
            if (u >= 1f) { m_DeltaT = -1f; UIUtil.SetActive(m_Delta, false); }
        }
        public string Night { get; set; } = "";
        public int Earnings { get; set; }
        public int Quota { get; set; } = 1;
        public bool HubMode { get; set; }
        public int Money { get; set; }
        public int Strikes { get; set; }
        public int MaxStrikes { get; set; } = 3;
        public bool QuotaDone { get; set; }
        public bool Visible { get; set; } = true;

        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Visible);
            if (nightLine != null) nightLine.text = Night;
            if (mainLine != null)
            {
                // [v0.15.2 JUICE] değer sayarak gelir (fark büyükse hızlı), metin yalnız gösterilen sayı değişince yazılır (kare başı GC yok)
                int target = HubMode ? Money : Earnings;
                if (m_StartT < 0f) m_StartT = Time.unscaledTime;
                bool settle = Time.unscaledTime - m_StartT < 2f; // ilk ağ eşitlemesi (0 → kasa) sayılmasın
                if (m_ShownVal < 0f || HubMode != m_ShownHub || !Application.isPlaying || settle) { m_ShownVal = target; m_ShownHub = HubMode; m_TargetPrev = target; }
                if (target != m_TargetPrev)
                {
                    int d = target - m_TargetPrev;
                    m_TargetPrev = target;
                    if (d > 0 || HubMode) ShowDelta(d);
                    else m_ShownVal = target; // gece sıfırlaması vb.: geri sayma yok
                }
                // [UI/UX] DOTween pop when the delivered amount (night) / money (hub) goes up; first network sync only sets the baseline
                if (valuePunch != null && Application.isPlaying)
                {
                    if (settle) valuePunch.ResetBaseline(target, HubMode ? 1 : 0);
                    else valuePunch.Report(target, HubMode ? 1 : 0);
                }
                float diff = target - m_ShownVal;
                m_ShownVal = Mathf.MoveTowards(m_ShownVal, target, Mathf.Max(Mathf.Abs(diff) * 5f, 30f) * dt);
                int shown = Mathf.RoundToInt(m_ShownVal);
                if (shown != m_ShownInt || m_LangText != (int)Fener.Core.Loc.Language || m_TextHub != HubMode || !Application.isPlaying)
                {
                    m_ShownInt = shown; m_LangText = (int)Fener.Core.Loc.Language; m_TextHub = HubMode;
                    mainLine.text = HubMode ? UIStrings.F(UIStrings.MoneyLine, shown) : UIStrings.F(UIStrings.QuotaLine, shown, Quota);
                    m_QuotaShown = Quota;
                }
                else if (!HubMode && Quota != m_QuotaShown) { m_QuotaShown = Quota; mainLine.text = UIStrings.F(UIStrings.QuotaLine, shown, Quota); }
                if (m_LastEarn >= 0 && Earnings > m_LastEarn) m_Punch = 1f;
                if (HubMode && m_LastMoney >= 0 && Money != m_LastMoney) m_Punch = 1f;
                m_LastEarn = Earnings; m_LastMoney = Money;
                m_Punch = Mathf.MoveTowards(m_Punch, 0f, dt * 3f);
                float s = 1f + UIUtil.EaseOutCubic(m_Punch) * 0.12f + (Mathf.Abs(target - m_ShownVal) > 0.5f ? Mathf.Abs(Mathf.Sin(Time.unscaledTime * 30f)) * 0.025f : 0f);
                mainLine.rectTransform.localScale = new Vector3(s, s, 1f);
                StepDelta(dt);
            }
            if (progress != null)
            {
                UIUtil.SetActive(progress, !HubMode);
                float t = Quota > 0 ? Mathf.Clamp01(Earnings / (float)Quota) : 0f;
                if (!m_FillInit || !Application.isPlaying) { m_FillInit = true; m_Fill = new Spring(t); }
                // yaylı dolum: hızlı ama yumuşak, hafif taşar; dolunca sekip parlar
                float f = m_Fill.Step(t, 1.6f, 0.55f, dt);
                progress.fillAmount = Mathf.Clamp01(f);
                if (!m_ProgScaleSet) { m_ProgScaleSet = true; m_ProgScale = progress.rectTransform.localScale; }
                if (QuotaDone && !m_WasDone && Application.isPlaying && !HubMode) m_FullT = 0f;
                m_WasDone = QuotaDone;
                Color baseC = QuotaDone ? UIColors.A(UIColors.GoodInk, 0.85f) : UIColors.A(UIColors.Ink, 0.75f);
                if (m_FullT >= 0f)
                {
                    m_FullT += dt;
                    float k = Mathf.Clamp01(m_FullT / 0.9f);
                    float bounce = 1f + 0.22f * Mathf.Exp(-6f * m_FullT) * Mathf.Sin(m_FullT * 26f);
                    progress.rectTransform.localScale = new Vector3(m_ProgScale.x * (1f + (bounce - 1f) * 0.3f), m_ProgScale.y * bounce, m_ProgScale.z);
                    float shine = Mathf.Sin(k * Mathf.PI); // sıcak parıltı → yeşil mürekkep
                    baseC = Color.Lerp(baseC, UIColors.A(UIColors.Warm, 1f), shine * 0.85f);
                    if (m_FullT > 0.9f) { m_FullT = -1f; progress.rectTransform.localScale = m_ProgScale; }
                }
                progress.color = baseC;
            }
            if (strikeMarks != null)
            {
                // [v0.15.2 JUICE] yeni İHTAR kutusu damga gibi "pat" diye vurulur (büyükten düşer, eğik, sekip oturur)
                if (m_StrikeT == null || m_StrikeT.Length != strikeMarks.Length)
                {
                    m_StrikeT = new float[strikeMarks.Length]; m_StrikeScale = new Vector3[strikeMarks.Length]; m_StrikeRot = new Quaternion[strikeMarks.Length];
                    for (int i = 0; i < strikeMarks.Length; i++)
                    {
                        m_StrikeT[i] = -1f;
                        m_StrikeScale[i] = strikeMarks[i] != null ? strikeMarks[i].rectTransform.localScale : Vector3.one;
                        m_StrikeRot[i] = strikeMarks[i] != null ? strikeMarks[i].rectTransform.localRotation : Quaternion.identity;
                    }
                }
                bool anim = Application.isPlaying && Visible;
                if (m_SeenStrikes < 0 || !anim) m_SeenStrikes = Strikes;
                if (Strikes > m_SeenStrikes)
                {
                    for (int i = Mathf.Max(0, m_SeenStrikes); i < Strikes && i < m_StrikeT.Length; i++) m_StrikeT[i] = -0.15f * (i - m_SeenStrikes);
                    UISound.Stamp();
                }
                m_SeenStrikes = Strikes;
                for (int i = 0; i < strikeMarks.Length; i++)
                {
                    var sm = strikeMarks[i];
                    if (sm == null) continue;
                    sm.enabled = i < Strikes && !(m_StrikeT[i] < 0f && m_StrikeT[i] > -0.9f);
                    if (m_StrikeT[i] > -0.9f)
                    {
                        m_StrikeT[i] += dt;
                        float u = Mathf.Clamp01(m_StrikeT[i] / 0.38f);
                        if (m_StrikeT[i] >= 0f)
                        {
                            float fall = Mathf.Clamp01(u / 0.45f);
                            float sc = u < 0.45f ? Mathf.Lerp(2.6f, 0.85f, UIUtil.EaseInCubic(fall)) : Mathf.LerpUnclamped(0.85f, 1f, UIUtil.EaseOutBack((u - 0.45f) / 0.55f, 3f));
                            sm.rectTransform.localScale = m_StrikeScale[i] * sc;
                            sm.rectTransform.localRotation = m_StrikeRot[i] * Quaternion.Euler(0f, 0f, Mathf.Lerp(-22f, 0f, UIUtil.EaseOutCubic(fall)));
                        }
                        if (u >= 1f) { m_StrikeT[i] = -1f; sm.rectTransform.localScale = m_StrikeScale[i]; sm.rectTransform.localRotation = m_StrikeRot[i]; }
                    }
                }
            }
            if (doneStamp != null)
            {
                bool show = QuotaDone && !HubMode;
                if (show && m_StampT < 0f) { m_StampT = 0f; if (Application.isPlaying) UISound.Stamp(); }
                if (!show) m_StampT = -1f;
                UIUtil.SetActive(doneStamp, show);
                if (show)
                {
                    m_StampT = Mathf.Min(1f, m_StampT + dt * 4f);
                    float k = 1.8f - 0.8f * UIUtil.EaseOutBack(m_StampT, 2f);
                    doneStamp.localScale = new Vector3(k, k, 1f);
                }
            }
        }
    }
}
