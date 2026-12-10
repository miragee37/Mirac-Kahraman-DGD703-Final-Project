// HUD parçalarının görünüm sınıfları (MonoBehaviour değil; HudController içinde Inspector'dan düzenlenir).
// Her görünüm "aptal"dır: değerleri HudController (canlı oyun) veya önizleme (demo) verir; animasyonu kendi Step'i yapar.
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    // ====================================================================== yakıt göstergesi
    [Serializable]
    public class FuelGaugeView
    {
        public RectTransform root;
        public RectTransform needle;
        public Image dial;
        public Image lampIcon;
        public Image lampGlow;
        public Image dangerTint;
        public Text plateText;
        public Text percentText;
        [Tooltip("İbre açısı: boş (derece)")] public float emptyAngle = 120f;
        [Tooltip("İbre açısı: dolu (derece)")] public float fullAngle = -120f;

        Spring m_Needle = new Spring(1f);
        float m_Shake, m_Blink, m_LampGlow, m_Time;
        Vector2 m_RootPos; bool m_Init;
        public float Target01 { get; set; } = 1f;
        public bool LampOn { get; set; } = true;
        public bool Critical { get; set; }
        public float OutSecondsLeft { get; set; } = -1f;
        public bool Visible { get; set; } = true;

        public void Snap() { m_Needle.value = Target01; m_Needle.velocity = 0f; }
        /// <summary>Ölçek değişince temel konum (titreme bunun etrafında).</summary>
        public void SetBasePosition(Vector2 p) { m_RootPos = p; m_Init = true; }

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_Init) { m_Init = true; m_RootPos = root.anchoredPosition; m_Needle.value = Target01; }
            m_Time += dt;
            UIUtil.SetActive(root, Visible);
            float v = m_Needle.Step(Target01, 2.2f, 0.42f, dt);
            float tremble = Critical || !LampOn ? Mathf.Sin(m_Time * 47f) * 1.6f + Mathf.Sin(m_Time * 23f) * 0.9f : 0f;
            if (needle != null) needle.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(emptyAngle, fullAngle, v) + tremble);
            // kritik: gösterge titrer + kırmızı yanıp söner (renk körlüğü için ibre konumu + titreme + ses)
            m_Shake = Mathf.MoveTowards(m_Shake, Critical || !LampOn ? 1f : 0f, dt * 3f);
            root.anchoredPosition = m_RootPos + (m_Shake > 0.01f ? new Vector2(Mathf.Sin(m_Time * 61f), Mathf.Cos(m_Time * 53f)) * 1.4f * m_Shake : Vector2.zero);
            m_Blink += dt * (LampOn ? 2.2f : 4f);
            float pulse = (Mathf.Sin(m_Blink * Mathf.PI * 2f) * 0.5f + 0.5f);
            if (dangerTint != null) dangerTint.color = UIColors.A(UIColors.StampRed, m_Shake * (0.12f + pulse * 0.28f));
            m_LampGlow = Mathf.MoveTowards(m_LampGlow, LampOn ? 1f : 0f, dt * 4f);
            if (lampIcon != null) lampIcon.color = Color.Lerp(UIColors.A(UIColors.Ink, 0.55f), UIColors.Warm, m_LampGlow);
            if (lampGlow != null) lampGlow.color = UIColors.A(UIColors.Warm, m_LampGlow * (0.45f + Mathf.Sin(m_Time * 3.1f) * 0.08f));
            if (plateText != null)
            {
                if (!LampOn && OutSecondsLeft >= 0f) { plateText.text = UIStrings.LampOutShort + " " + Mathf.CeilToInt(OutSecondsLeft); plateText.color = Color.Lerp(UIColors.StampRedDark, UIColors.StampRed, pulse); }
                else { plateText.text = UIStrings.Fuel + "  " + (Fener.Core.Loc.IsTurkish ? "%" + Mathf.RoundToInt(Target01 * 100f) : Mathf.RoundToInt(Target01 * 100f) + "%"); plateText.color = UIColors.BrassInk; }
            }
            if (percentText != null) UIUtil.SetActive(percentText, false);
        }
    }

    // ====================================================================== cep saati
    [Serializable]
    public class WatchView
    {
        public RectTransform root;
        public RectTransform hourHand;
        public RectTransform minuteHand;
        public Text nightText;
        float m_Shown = -1f;
        public float Hours { get; set; } = 22f;
        public bool Visible { get; set; } = true;

        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Visible);
            if (m_Shown < 0f || Mathf.Abs(Hours - m_Shown) > 2f) m_Shown = Hours;
            m_Shown = Mathf.MoveTowards(m_Shown, Hours, dt * 0.6f);
            float h = m_Shown % 12f;
            float m = (m_Shown - Mathf.Floor(m_Shown)) * 60f;
            if (hourHand != null) hourHand.localRotation = Quaternion.Euler(0, 0, -h * 30f);
            if (minuteHand != null) minuteHand.localRotation = Quaternion.Euler(0, 0, -m * 6f);
        }
    }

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

    // ====================================================================== yapılacaklar notu
    [Serializable]
    public class ObjectiveNoteView
    {
        public RectTransform root;
        public RectTransform paper;
        public Text title;
        public Text[] lines;
        public Image[] bullets;
        public Sprite bulletDanger, bulletInfo, bulletDone;
        public float lineSpacing = 6f;
        public float topPad = 62f, bottomPad = 26f;

        string m_Key = "";
        float m_Wobble, m_Time;
        float m_Rot;
        bool m_Init;

        public struct Line { public string text; public int urgency; public bool hasCountdown; public float secondsLeft; }   // 0 bilgi, 1 uyarı, 2 tehlike, 3 bitti
        [Tooltip("[v0.8] Geri sayımın kırmızıya dönüp ritmik büyüdüğü son saniyeler")] public float countdownAlertSeconds = 10f;
        [Tooltip("[v0.8] Son saniyelerde her saniye büyüme oranı")] public float countdownPunch = 1.25f;

        /// <summary>Anahtar: rakamlar hariç (geri sayım her saniye değişince kâğıt sesi/sallanma tetiklenmesin).</summary>
        static string KeyOf(string s)
        {
            var sb = new System.Text.StringBuilder(12);
            for (int i = 0; i < s.Length && sb.Length < 10; i++) if (!char.IsDigit(s[i]) && s[i] != ':') sb.Append(s[i]);
            return sb.ToString();
        }
        readonly List<Line> m_Lines = new List<Line>();
        public bool Visible { get; set; } = true;

        [Tooltip("Daralmış hâlde (tek satır) üst boşluk")] public float compactTopPad = 16f;
        [Tooltip("Daralmış satır en fazla karakter")] public int compactMaxChars = 52;
        [Tooltip("Yeni hedef gelince tam listenin açık kalma süresi (sn)")] public float expandSeconds = 4f;
        public Graphic titleLine;
        [Header("[A-LİSTESİ] Yeni hedef vurgusu")]
        [Tooltip("Satır arkasındaki fosforlu kalem darbesi (G_Underline, yatay doldurma)")] public Image[] highlights;
        [Tooltip("Vurgunun tam görünür kaldığı süre (sn)")] public float highlightHold = 2.6f;
        [Tooltip("Vurgu sönme süresi (sn)")] public float highlightFade = 1.4f;
        [Tooltip("Vurgu rengi (fosforlu sarı-okra)")] public Color highlightColor = new Color(1f, 0.76f, 0.16f, 0.8f);
        float m_ExpandTimer;
        readonly Dictionary<string, float> m_HlStart = new Dictionary<string, float>();
        readonly HashSet<string> m_PrevLineKeys = new HashSet<string>();
        readonly HashSet<string> m_TmpKeys = new HashSet<string>();
        /// <summary>Tab basılıyken tam liste.</summary>
        public bool ForceExpanded { get; set; }
        /// <summary>Başka bir fiş (ör. ilk gece rehberi) notun altındaysa otomatik açılma kapalı (üst üste binmesin).</summary>
        public bool SuppressAutoExpand { get; set; }
        public bool Expanded => ForceExpanded || (m_ExpandTimer > 0f && !SuppressAutoExpand);

        public void Set(IList<Line> items)
        {
            m_Lines.Clear();
            if (items != null) for (int i = 0; i < items.Count && i < (lines != null ? lines.Length : 0); i++) m_Lines.Add(items[i]);
            string key = "";
            foreach (var l in m_Lines) key += l.urgency + "|" + KeyOf(l.text) + ";";
            if (key != m_Key)
            {
                bool hadAny = m_Key.Length > 0;
                m_Key = key;
                m_Wobble = 1f;
                if (m_Lines.Count > 1) m_ExpandTimer = expandSeconds;
                if (hadAny && Application.isPlaying) UISound.Paper();
                // Yeni (önceden listede olmayan, bitmemiş) satırları fosforlu kalemle işaretle (anahtar bazlı: sıra değişse de doğru satır)
                m_TmpKeys.Clear();
                bool anyNew = false;
                for (int i = 0; i < m_Lines.Count; i++)
                {
                    string k = KeyOf(m_Lines[i].text);
                    m_TmpKeys.Add(k);
                    if (!m_PrevLineKeys.Contains(k) && m_Lines[i].urgency != 3) { m_HlStart[k] = m_Time; anyNew = true; }
                }
                m_PrevLineKeys.Clear(); foreach (var k in m_TmpKeys) m_PrevLineKeys.Add(k);
                if (anyNew) m_Wobble = 1.25f; // yeni hedefte kâğıt biraz daha belirgin sallanır
            }
        }

        /// <summary>Önizleme: i. satırı t sn önce gelmiş gibi vurgula.</summary>
        public void PreviewHighlight(int i, float t)
        {
            if (i < 0 || i >= m_Lines.Count) return;
            m_HlStart[KeyOf(m_Lines[i].text)] = m_Time - t;
        }

        float HighlightAlpha(string key)
        {
            if (!m_HlStart.TryGetValue(key, out float start)) return 0f;
            float age = m_Time - start;
            if (age < 0f) return 0f;
            if (age <= highlightHold) return 1f;
            float a = 1f - (age - highlightHold) / Mathf.Max(0.01f, highlightFade);
            if (a <= 0f) { m_HlStart.Remove(key); return 0f; }
            return a;
        }

        float HighlightSweep(string key)
        {
            if (!m_HlStart.TryGetValue(key, out float start)) return 0f;
            return UIUtil.EaseOutCubic(Mathf.Clamp01((m_Time - start) / 0.35f));
        }

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_Init) { m_Init = true; m_Rot = root.localEulerAngles.z > 180f ? root.localEulerAngles.z - 360f : root.localEulerAngles.z; }
            bool show = Visible && m_Lines.Count > 0;
            UIUtil.SetActive(root, show);
            if (!show) return;
            m_Time += dt;
            m_ExpandTimer -= dt;
            bool full = Expanded;
            if (title != null) UIUtil.SetActive(title, full);
            if (titleLine != null) UIUtil.SetActive(titleLine, full);
            int count = full ? m_Lines.Count : 1;
            float y = -(full ? topPad : compactTopPad);
            for (int i = 0; i < lines.Length; i++)
            {
                var t = lines[i];
                if (t == null) continue;
                bool on = i < count;
                UIUtil.SetActive(t, on);
                if (bullets != null && i < bullets.Length && bullets[i] != null) UIUtil.SetActive(bullets[i], on);
                Image hl = highlights != null && i < highlights.Length ? highlights[i] : null;
                if (!on) { if (hl != null) UIUtil.SetActive(hl, false); continue; }
                var l = m_Lines[i];
                string s = l.text;
                // [QA FIX] Daralmış hâlde de kaydır (en fazla ~2 satır); önemli kısım "..." ile kesilmesin.
                if (!full && s.Length > compactMaxChars * 2) s = s.Substring(0, compactMaxChars * 2 - 1).TrimEnd() + "…";
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.text = s;
                // [A-LİSTESİ] okunurluk: bilgi satırları da tam koyu mürekkep; tehlike koyu kırmızı (açık kırmızıya hafif nabız)
                Color c = l.urgency == 2 ? UIColors.StampRedDark : (l.urgency == 3 ? UIColors.GoodInk : UIColors.Ink);
                if (l.urgency == 2) c = Color.Lerp(UIColors.StampRedDark, UIColors.StampRed, (Mathf.Sin(m_Time * 6f) * 0.5f + 0.5f) * 0.6f);
                var rt = t.rectTransform;
                // [v0.8] geri sayımın son saniyeleri: kırmızı + her saniye bir kez büyüyüp geri dönen vuruş (ses yok)
                float punch = 1f;
                if (l.hasCountdown && l.secondsLeft > 0f && l.secondsLeft <= countdownAlertSeconds)
                {
                    c = UIColors.StampRed;
                    float ph = 1f - (l.secondsLeft - Mathf.Floor(l.secondsLeft)); // saniye değişiminden beri geçen (0..1)
                    float env = ph < 0.12f ? ph / 0.12f : Mathf.Clamp01(1f - (ph - 0.12f) / 0.4f);
                    punch = 1f + (countdownPunch - 1f) * UIUtil.EaseOutCubic(env);
                }
                rt.localScale = new Vector3(punch, punch, 1f);
                t.color = c;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
                float h = Mathf.Max(28f, t.preferredHeight);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
                if (hl != null)
                {
                    string hk = KeyOf(l.text);
                    float ha = HighlightAlpha(hk);
                    UIUtil.SetActive(hl, ha > 0.001f);
                    if (ha > 0.001f)
                    {
                        // Fosforlu kalem: satırın arkasına soldan sağa çekilir, bekler, söner
                        float lineW = Mathf.Min(rt.sizeDelta.x, t.preferredWidth) + 22f;
                        var hrt = hl.rectTransform;
                        // İlk yazı satırının arkası (sarılmış satırda ilk satır işaretlenir); G_Underline darbesi dokunun ~%35'i
                        float lineH = Mathf.Min(h, 34f);
                        hrt.anchoredPosition = new Vector2(rt.anchoredPosition.x - 12f, y - lineH * 0.5f - 2f);
                        hrt.sizeDelta = new Vector2(lineW, lineH * 2.3f);
                        hl.fillAmount = HighlightSweep(hk);
                        hl.color = UIColors.A(highlightColor, highlightColor.a * ha);
                    }
                }
                if (bullets != null && i < bullets.Length && bullets[i] != null)
                {
                    var b = bullets[i];
                    b.sprite = l.urgency == 2 ? bulletDanger : (l.urgency == 3 ? bulletDone : bulletInfo);
                    b.color = l.urgency == 2 ? UIColors.StampRedDark : (l.urgency == 3 ? UIColors.GoodInk : UIColors.A(UIColors.Ink, 0.92f));
                    b.rectTransform.anchoredPosition = new Vector2(b.rectTransform.anchoredPosition.x, y - 16f);
                }
                y -= h + lineSpacing;
            }
            float height = -y + (full ? bottomPad : 12f) - lineSpacing;
            if (paper != null) paper.sizeDelta = new Vector2(paper.sizeDelta.x, Mathf.Lerp(paper.sizeDelta.y, height, Application.isPlaying ? 1f - Mathf.Exp(-14f * dt) : 1f));
            m_Wobble = Mathf.MoveTowards(m_Wobble, 0f, dt * 2.5f);
            root.localRotation = Quaternion.Euler(0, 0, m_Rot + Mathf.Sin(m_Wobble * 14f) * m_Wobble * 2.2f);
        }
    }
    // ====================================================================== etkileşim ipucu
    [Serializable]
    public class PromptSegment
    {
        public RectTransform root;
        public Image keycap;
        public Text keyText;
        public Image mouse;
        public Text holdTag;
        public Text label;
        public Image holdRing;
        [NonSerialized] public bool ringColorSet; // [v0.15.2 JUICE] halkanın asıl rengi (parıltıdan sonra geri döner)
        [NonSerialized] public Color ringColor;
    }

    [Serializable]
    public class PromptRow
    {
        public RectTransform root;
        public Image background;
        public PromptSegment[] segments;
        public float gap = 22f;
        [Tooltip("Yazı rengi (zeminsiz satırda açık renk)")] public Color textColor = new Color(0.165f, 0.149f, 0.125f, 1f);
        [Tooltip("Basılı tut etiketi yazının yanında (tek satır)")] public bool inlineHold = true;
        public float padX = 18f;
        string m_Text = "";
        float m_Pop;

        static readonly Regex s_Seg = new Regex(@"\[([^\]]+)\]\s*([^\[]*)");

        public void Set(string text, float hold01, bool actionable, Sprite mouseL, Sprite mouseR)
        {
            if (root == null) return;
            bool show = !string.IsNullOrEmpty(text);
            UIUtil.SetActive(root, show);
            if (!show) { m_Text = ""; return; }
            if (text != m_Text) { m_Text = text; m_Pop = 1f; Layout(text, mouseL, mouseR); }
            // [v0.14] bilgi ipucu (etkileşimsiz) da parlak zeminde (ateş, fener) okunmalı: kâğıt hep tam opak,
            // mürekkep yalnız hafifçe açılır (eskiden zemin %57 + yazı %55 → ateş önünde silikti).
            float a = 1f; // etkileşimli/etkileşimsiz ayrımını nişangâh (HasTarget) gösterir
            m_Actionable = actionable;
            // [v0.15.2 JUICE] basılı tutma bitti (dolu halka birden boşaldı) → halka + tuş "pat"
            if (m_HoldPrev > 0.9f && hold01 < m_HoldPrev - 0.3f) m_Done = 1f;
            m_HoldPrev = hold01; m_Hold = hold01;
            if (background != null) UIUtil.SetAlpha(background, 1f);
            foreach (var s in segments)
            {
                if (s == null || s.root == null || !s.root.gameObject.activeSelf) continue;
                if (s.holdRing != null)
                {
                    bool flash = m_Done > 0.01f && hold01 <= 0.001f;
                    s.holdRing.fillAmount = flash ? 1f : hold01;
                    UIUtil.SetActive(s.holdRing, hold01 > 0.001f || flash);
                }
                if (s.label != null) s.label.color = UIColors.A(textColor, a * textColor.a);
            }
        }

        // [v0.15.2 JUICE] görünürken: ipucu yaylanarak açılır, [E] tuşu hafif nabız atar, basılı tutarken tuş içeri basılır + halka titrer,
        // bitince halka büyüyüp parlar. Kare başı ayırma yok.
        float m_Time, m_Hold, m_HoldPrev, m_Done; bool m_Actionable = true;

        public void Step(float dt)
        {
            if (root == null || !root.gameObject.activeSelf) return;
            m_Time += dt;
            m_Pop = Mathf.MoveTowards(m_Pop, 0f, dt * 4f);
            float s = Mathf.LerpUnclamped(0.86f, 1f, UIUtil.EaseOutBack(1f - m_Pop, 2.6f));
            root.localScale = new Vector3(s, s, 1f);
            m_Done = Mathf.MoveTowards(m_Done, 0f, dt * 3f);
            float done = UIUtil.EaseOutCubic(m_Done);
            foreach (var seg in segments)
            {
                if (seg == null || seg.root == null || !seg.root.gameObject.activeSelf) continue;
                if (seg.keycap != null && seg.keycap.gameObject.activeSelf)
                {
                    float pulse = m_Hold <= 0.001f && m_Actionable ? 1f + (Mathf.Sin(m_Time * 5.2f) * 0.5f + 0.5f) * 0.06f : 1f;
                    float press = 1f - 0.12f * Mathf.Clamp01(m_Hold * 4f);
                    float k = pulse * press * (1f + done * 0.22f);
                    seg.keycap.rectTransform.localScale = new Vector3(k, k, 1f);
                }
                if (seg.holdRing != null && seg.holdRing.gameObject.activeSelf)
                {
                    float r = 1f + Mathf.Sin(m_Time * 18f) * 0.03f * m_Hold + done * 0.4f;
                    seg.holdRing.rectTransform.localScale = new Vector3(r, r, 1f);
                    if (!seg.ringColorSet) { seg.ringColorSet = true; seg.ringColor = seg.holdRing.color; }
                    var rc = Color.Lerp(seg.ringColor, UIColors.Warm, done);
                    rc.a = seg.ringColor.a * (m_Hold > 0.001f ? 1f : m_Done);
                    seg.holdRing.color = rc;
                }
            }
        }

        void Layout(string text, Sprite mouseL, Sprite mouseR)
        {
            var parts = new List<(string key, string hold, string label)>();
            var ms = s_Seg.Matches(text);
            if (ms.Count == 0) parts.Add((null, null, text.Trim()));
            else
            {
                int first = ms[0].Index;
                if (first > 0) parts.Add((null, null, text.Substring(0, first).Trim()));
                foreach (Match m in ms)
                {
                    string inside = m.Groups[1].Value.Trim();
                    string key = inside, hold = null;
                    int sp = inside.IndexOf(' ');
                    if (sp > 0) { key = inside.Substring(0, sp); hold = inside.Substring(sp + 1).Trim(); }
                    parts.Add((key, hold, m.Groups[2].Value.Trim()));
                }
            }
            float x = padX;
            int n = 0;
            bool anyHold = false; foreach (var pp in parts) if (!string.IsNullOrEmpty(pp.hold)) anyHold = true;
            float ky = anyHold && !inlineHold ? 8f : 0f;
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (seg == null || seg.root == null) continue;
                bool on = i < parts.Count;
                UIUtil.SetActive(seg.root, on);
                if (!on) continue;
                n++;
                var p = parts[i];
                float w = 0f;
                bool isMouse = p.key == "LMB" || p.key == "RMB";
                bool hasKey = !string.IsNullOrEmpty(p.key);
                if (seg.keycap != null) UIUtil.SetActive(seg.keycap, hasKey && !isMouse);
                if (seg.mouse != null)
                {
                    UIUtil.SetActive(seg.mouse, isMouse);
                    if (isMouse) seg.mouse.sprite = p.key == "LMB" ? mouseL : mouseR;
                }
                float keyW = 0f;
                if (hasKey && !isMouse && seg.keycap != null)
                {
                    seg.keyText.text = p.key;
                    keyW = Mathf.Max(44f, seg.keyText.preferredWidth + 22f);
                    seg.keycap.rectTransform.sizeDelta = new Vector2(keyW, 44f);
                    seg.keycap.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, ky);
                    if (seg.holdRing != null) seg.holdRing.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, ky);
                }
                else if (isMouse) { keyW = 36f; seg.mouse.rectTransform.anchoredPosition = new Vector2(18f, ky); if (seg.holdRing != null) seg.holdRing.rectTransform.anchoredPosition = new Vector2(18f, ky); }
                w += keyW;
                if (seg.holdTag != null)
                {
                    bool h = !string.IsNullOrEmpty(p.hold) && !inlineHold;
                    UIUtil.SetActive(seg.holdTag, h);
                    if (h) { seg.holdTag.text = p.hold; seg.holdTag.rectTransform.anchoredPosition = new Vector2(keyW * 0.5f, -24f); }
                }
                if (seg.label != null)
                {
                    seg.label.text = inlineHold && !string.IsNullOrEmpty(p.hold) ? p.label + "  ·  " + p.hold : p.label;
                    float lw = seg.label.preferredWidth;
                    float lx = keyW > 0 ? keyW + 12f : 0f;
                    seg.label.rectTransform.anchoredPosition = new Vector2(lx, ky * 0.5f);
                    seg.label.rectTransform.sizeDelta = new Vector2(lw + 4f, 40f);
                    w = lx + lw;
                }
                seg.root.anchoredPosition = new Vector2(x, 0f);
                seg.root.sizeDelta = new Vector2(w, 48f);
                x += w + gap;
            }
            float total = x - gap + padX;
            if (background != null) background.rectTransform.sizeDelta = new Vector2(total + 2f, background.rectTransform.sizeDelta.y); // [POLISH] daha sıkı kutu
            // satırı ortala
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (seg == null || seg.root == null || !seg.root.gameObject.activeSelf) continue;
                seg.root.anchoredPosition -= new Vector2(total * 0.5f, 0f);
            }
        }
    }

    [Serializable]
    public class PromptView
    {
        public PromptRow main;
        public PromptRow secondary;
        public string MainText { get; set; } = "";
        public string SecondaryText { get; set; } = "";
        public float Hold01 { get; set; }
        public bool Actionable { get; set; } = true;
        public void Step(float dt, Sprite mouseL, Sprite mouseR)
        {
            main?.Set(MainText, Hold01, Actionable, mouseL, mouseR);
            secondary?.Set(SecondaryText, 0f, false, mouseL, mouseR); // [v0.15.2] ikincil satırda tuş nabzı yok (actionable yalnız nabzı etkiler)
            main?.Step(dt); secondary?.Step(dt);
        }
    }

    // ====================================================================== nişangâh + fırlatma yayı
    [Serializable]
    public class CrosshairView
    {
        public RectTransform dot;
        public Image chargeArc;
        public Image chargeBack;
        float m_Size = 12f;
        public bool HasTarget { get; set; }
        public float Charge01 { get; set; }
        public bool Visible { get; set; } = true;
        public void Step(float dt)
        {
            if (dot == null) return;
            UIUtil.SetActive(dot, Visible);
            m_Size = Mathf.MoveTowards(m_Size, HasTarget ? 17f : 12f, dt * 60f);
            dot.sizeDelta = new Vector2(m_Size, m_Size);
            bool charging = Charge01 > 0.001f && Visible;
            if (chargeArc != null) { UIUtil.SetActive(chargeArc, charging); chargeArc.fillAmount = Charge01 * 0.5f; chargeArc.color = Color.Lerp(UIColors.BrassLight, UIColors.Orange, Charge01); }
            if (chargeBack != null) UIUtil.SetActive(chargeBack, charging);
        }
    }

    // ====================================================================== dayanıklılık çizgisi
    [Serializable]
    public class StaminaView
    {
        public RectTransform bar;
        public Image fill;
        public Image back;
        public float width = 320f;
        float m_Alpha, m_Idle;
        public float Value01 { get; set; } = 1f;
        public bool Exhausted { get; set; }
        public bool Visible { get; set; } = true;
        public void Step(float dt)
        {
            if (bar == null) return;
            if (Value01 < 0.995f) m_Idle = 0f; else m_Idle += dt;
            float target = Visible && m_Idle < 0.8f ? 1f : 0f;
            m_Alpha = Mathf.MoveTowards(m_Alpha, target, dt * (target > 0 ? 6f : 2f));
            UIUtil.SetActive(bar, m_Alpha > 0.01f);
            if (fill != null)
            {
                fill.rectTransform.sizeDelta = new Vector2(width * Mathf.Clamp01(Value01), fill.rectTransform.sizeDelta.y);
                fill.color = UIColors.A(Exhausted ? UIColors.StampRed : UIColors.PaperWarm, m_Alpha * 0.95f);
            }
            if (back != null) back.color = UIColors.A(UIColors.Night, m_Alpha * 0.55f);
        }
    }

    // ====================================================================== alet yuvaları
    [Serializable]
    public class SlotView
    {
        public RectTransform root;
        public Image frame;
        public Image icon;
        public Text number;
        public RectTransform battery;
        public Image batteryFill;
        public Image lampOn;
        [Tooltip("[CEP] küçük eşya yığın adedi (x3)")] public Text count;
        [NonSerialized] public float lift;
        [NonSerialized] public float prevBattery = -1f, batteryFlash;
    }

    [Serializable]
    public class ToolSlotsView
    {
        public RectTransform root;
        public SlotView[] slots;
        public Sprite frameNormal, frameSelected;
        public Text toolName;
        float m_NameTimer; int m_LastSel = -2;
        public struct SlotData { public Sprite icon; public bool has; public bool isLantern; public float battery01; public bool lanternOn; public string name; public int count; public string initial; }
        public SlotData[] Data = new SlotData[5];
        public int Selected { get; set; } = -1;
        public bool Visible { get; set; } = true;

        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Visible);
            if (!Visible) return;
            if (Selected != m_LastSel)
            {
                if (m_LastSel != -2 && Selected >= 0) m_NameTimer = 1.8f;
                m_LastSel = Selected;
            }
            for (int i = 0; i < slots.Length && i < Data.Length; i++)
            {
                var s = slots[i]; var d = Data[i];
                if (s == null || s.root == null) continue;
                bool sel = i == Selected && d.has;
                s.lift = Mathf.MoveTowards(s.lift, sel ? 10f : 0f, dt * 90f);
                s.root.anchoredPosition = new Vector2(s.root.anchoredPosition.x, s.lift);
                if (s.frame != null) { s.frame.sprite = sel ? frameSelected : frameNormal; s.frame.color = d.has ? Color.white : new Color(1, 1, 1, 0.6f); }
                if (s.icon != null) { s.icon.enabled = d.has && d.icon != null; s.icon.sprite = d.icon; s.icon.color = sel ? Color.white : new Color(0.86f, 0.84f, 0.8f, 0.92f); }
                if (s.number != null) s.number.color = sel ? UIColors.Ink : UIColors.InkSoft;
                if (s.battery != null) UIUtil.SetActive(s.battery, d.has && d.isLantern);
                if (s.batteryFill != null && d.isLantern)
                {
                    // [LEFTOVERS] pil daha görünür: her %10 düşüşte kısa büyüme, %20 altında yanıp söner + bir kez uyarı sesi
                    float b = d.battery01;
                    if (s.prevBattery >= 0f && Mathf.FloorToInt(s.prevBattery * 10f) != Mathf.FloorToInt(b * 10f)) s.batteryFlash = 1f;
                    if (s.prevBattery >= 0.2f && b < 0.2f && b > 0f) { s.batteryFlash = 1f; Fener.Core.Sfx.PlayUI("fuel_low_warning"); }
                    s.prevBattery = b;
                    s.batteryFlash = Mathf.MoveTowards(s.batteryFlash, 0f, dt * 0.9f);
                    bool low = b < 0.2f;
                    float blink = low ? (Mathf.Sin(Time.unscaledTime * 9f) > 0f ? 1f : 0.3f) : 1f;
                    s.batteryFill.fillAmount = b;
                    s.batteryFill.color = UIColors.A(low ? UIColors.StampRed : UIColors.Warm, blink);
                    if (s.battery != null) s.battery.localScale = Vector3.one * (1f + 0.45f * Mathf.SmoothStep(0f, 1f, s.batteryFlash) + (low ? 0.15f : 0f));
                }
                if (s.lampOn != null) { UIUtil.SetActive(s.lampOn, d.has && d.isLantern && d.lanternOn); }
                if (s.count != null)
                {
                    // [CEP] yığın adedi; ikonu olmayan eşyada adın baş harfi
                    bool showCount = d.has && d.count > 1, showInitial = d.has && d.icon == null && !string.IsNullOrEmpty(d.initial);
                    UIUtil.SetActive(s.count, showCount || showInitial);
                    if (showCount) s.count.text = "x" + d.count;
                    else if (showInitial) s.count.text = d.initial;
                }
            }
            if (toolName != null)
            {
                m_NameTimer -= dt;
                bool on = m_NameTimer > 0f && Selected >= 0 && Selected < Data.Length && Data[Selected].has;
                UIUtil.SetActive(toolName, on);
                if (on) { toolName.text = Data[Selected].name; UIUtil.SetAlpha(toolName, Mathf.Clamp01(m_NameTimer * 2f)); }
            }
        }
    }

    // ====================================================================== hayalet güçleri
    [Serializable]
    public class GhostSlotView
    {
        public RectTransform root;
        public Image cooldown;
        public Text seconds;
        public Text label;
    }

    [Serializable]
    public class GhostHudView
    {
        public RectTransform root;
        public GhostSlotView[] powers;
        public RectTransform banner;
        public Image vignette;
        float m_V, m_Time;
        public float[] Cooldown01 = new float[3];
        public float[] CooldownSeconds = new float[3];
        public bool Active { get; set; }

        public void Step(float dt)
        {
            m_Time += dt;
            m_V = Mathf.MoveTowards(m_V, Active ? 1f : 0f, dt * 1.6f);
            if (vignette != null)
            {
                UIUtil.SetActive(vignette, m_V > 0.01f);
                vignette.color = UIColors.A(UIColors.Ghost, m_V * (0.42f + Mathf.Sin(m_Time * 1.3f) * 0.05f));
            }
            if (root != null) UIUtil.SetActive(root, Active);
            if (banner != null) UIUtil.SetActive(banner, Active);
            if (!Active || powers == null) return;
            for (int i = 0; i < powers.Length; i++)
            {
                var p = powers[i]; if (p == null) continue;
                float c = i < Cooldown01.Length ? Cooldown01[i] : 0f;
                if (p.cooldown != null) p.cooldown.fillAmount = c;
                if (p.seconds != null) { bool on = c > 0.001f; UIUtil.SetActive(p.seconds, on); if (on) p.seconds.text = Mathf.CeilToInt(CooldownSeconds[i]).ToString(); }
                if (p.label != null) p.label.color = c > 0.001f ? UIColors.A(UIColors.Paper, 0.55f) : UIColors.Paper;
            }
        }
    }

    // ====================================================================== kendi mikrofonum
    [Serializable]
    public class VoiceView
    {
        public RectTransform root;
        public Image mic;
        public Image slash;
        public Image[] levels;
        public RectTransform pttKey;
        public Text status;
        public bool HasMic { get; set; } = true;
        public bool Transmitting { get; set; }
        public bool PushToTalk { get; set; } = true;
        public bool Muted { get; set; }
        public float Level { get; set; }
        float m_Level;
        public void Step(float dt)
        {
            if (root == null) return;
            m_Level = Mathf.MoveTowards(m_Level, Transmitting ? Mathf.Clamp01(Level * 9f) : 0f, dt * 6f);
            bool bad = !HasMic || Muted;
            if (mic != null) mic.color = Transmitting ? UIColors.Warm : UIColors.A(UIColors.Paper, bad ? 0.45f : 0.75f);
            if (slash != null) UIUtil.SetActive(slash, bad);
            if (levels != null)
                for (int i = 0; i < levels.Length; i++)
                    if (levels[i] != null) levels[i].color = (m_Level * levels.Length > i + 0.2f) ? UIColors.Warm : UIColors.A(UIColors.Paper, 0.22f);
            if (pttKey != null) UIUtil.SetActive(pttKey, PushToTalk && HasMic && !Muted && !Transmitting);
            if (status != null)
            {
                string s = !HasMic ? UIStrings.MicNone : (Muted ? UIStrings.MicMuted : (PushToTalk && !Transmitting ? UIStrings.MicPtt : ""));
                status.text = s;
            }
        }
    }

    // ====================================================================== uyarı şeridi
    [Serializable]
    public class BannerView
    {
        public RectTransform root;
        public Text text;
        public Image background;
        float m_T, m_Time, m_Hold;
        string m_Current = "";
        public float Scale { get; set; } = 1f;
        public void Show(string s, float holdSeconds)
        {
            if (string.IsNullOrEmpty(s)) return;
            if (s != m_Current) { if (m_Hold <= 0f) m_T = 0f; m_Current = s; }
            m_Hold = Mathf.Max(m_Hold, holdSeconds);
        }
        public void Step(float dt)
        {
            if (root == null) return;
            m_Time += dt;
            m_Hold -= dt;
            bool on = m_Hold > 0f && !string.IsNullOrEmpty(m_Current);
            m_T = Mathf.MoveTowards(m_T, on ? 1f : 0f, dt * (on ? 5f : 3f));
            UIUtil.SetActive(root, m_T > 0.01f);
            if (m_T <= 0.01f) { if (!on) m_Current = ""; return; }
            if (text != null) text.text = m_Current;
            float s = Mathf.LerpUnclamped(1.25f, 1f, UIUtil.EaseOutBack(m_T, 2.2f)) * Scale;
            root.localScale = new Vector3(s, s, 1f);
            root.localRotation = Quaternion.Euler(0, 0, -1.5f + Mathf.Sin(m_Time * 30f) * (1f - m_T) * 3f);
            var cg = root.GetComponent<CanvasGroup>(); if (cg != null) cg.alpha = m_T;
        }
    }

    // ====================================================================== kulübe şeridi
    [Serializable]
    public class HubView
    {
        public RectTransform root;
        public Text title;
        public Text ready;
        public Text hint;
        public Text leading;
        public Image[] readyTicks;
        public Image[] readyPeople;
        public RectTransform codeSlip;
        public Text codeText;
        public bool Active { get; set; }
        public string Title { get; set; } = "";
        public int ReadyCount { get; set; }
        public int PlayerCount { get; set; } = 1;
        public string Hint { get; set; } = "";
        public string Leading { get; set; } = "";
        public string JoinCode { get; set; } = "";
        public void Step(float dt)
        {
            if (root == null) return;
            UIUtil.SetActive(root, Active);
            if (codeSlip != null) UIUtil.SetActive(codeSlip, Active && !string.IsNullOrEmpty(JoinCode));
            if (!Active) return;
            if (title != null) title.text = Title;
            if (ready != null) ready.text = UIStrings.F(UIStrings.HubReady, ReadyCount, PlayerCount);
            if (hint != null) hint.text = Hint;
            if (leading != null) { leading.text = Leading; UIUtil.SetActive(leading, !string.IsNullOrEmpty(Leading)); }
            if (readyPeople != null)
                for (int i = 0; i < readyPeople.Length; i++)
                {
                    bool exists = i < PlayerCount;
                    if (readyPeople[i] != null) { UIUtil.SetActive(readyPeople[i], exists); readyPeople[i].color = i < ReadyCount ? UIColors.Ink : UIColors.A(UIColors.Ink, 0.3f); }
                    if (readyTicks != null && i < readyTicks.Length && readyTicks[i] != null) UIUtil.SetActive(readyTicks[i], exists && i < ReadyCount);
                }
            if (codeText != null) codeText.text = JoinCode;
        }
    }

    // ====================================================================== [M3 UI] istasyon etiketi (kota fişinin altında)
    // Gece: tek satır "İstasyon 3/7" + kurulum başına minik kutu (boş / kısmen = nokta / tamam = tik).
    // Parça takılınca ya da kurulum bitince ~5 sn açılıp tam listeyi (2 sütun) gösterir; kulübede hep açık.
    // Hepsi kurulunca "İstasyon tamam!" gösterir, sonra söner ve bir daha görünmez (yeni sezonda kurulumlar sıfırlanırsa döner).
    [Serializable]
    public class StationTagView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text title;
        [Tooltip("Açık liste: kurulum başına kutu, tik, ad, fosforlu kalem")] public Image[] boxes;
        public Image[] ticks;
        public Text[] labels;
        public Image[] highlights;
        [Tooltip("Kısa hâl: kurulum başına minik kutu + işaret (nokta/tik)")] public Image[] miniBoxes;
        public Image[] miniMarks;
        public Sprite markPartial, markDone;
        public Color highlightColor = new Color(1f, 0.76f, 0.16f, 0.8f);
        public float highlightHold = 2.6f, highlightFade = 1.4f;
        [Tooltip("Takılınca açık kalma süresi (sn)")] public float expandSeconds = 5f;
        [Tooltip("Hepsi bitince 'İstasyon tamam!' süresi (sn)")] public float doneHold = 4.5f;
        public float compactHeight = 46f, topHeight = 40f, rowHeight = 26f, baseHeight = 82f;

        public struct Item { public string name; public int installed, total; }
        Item[] m_Items = new Item[12];
        float[] m_Hl;
        int m_Count;
        float m_Time, m_Pulse, m_Rot, m_H = -1f, m_ExpandUntil = -99f, m_DoneAt = -1f;
        bool m_Init, m_SeenIncomplete;
        public bool Visible { get; set; }
        [Tooltip("Kulübe: liste hep açık")] public bool Hub { get; set; }
        /// <summary>Etiketin temel boyun (82) altına taşan kısmı, kendi yerel biriminde (bildirim şeridini aşağı itmek için).</summary>
        public float ExtraHeight => root != null && root.gameObject.activeSelf ? Mathf.Max(0f, m_H - baseHeight) : 0f;

        int Slots => labels != null ? Mathf.Min(m_Items.Length, labels.Length) : 0;
        public void SetCount(int n) { m_Count = Mathf.Clamp(n, 0, Slots); }
        public void SetItem(int i, string name, int installed, int total) { if (i >= 0 && i < m_Items.Length) m_Items[i] = new Item { name = name, installed = installed, total = total }; }

        void EnsureHl() { if (m_Hl == null || m_Hl.Length != m_Items.Length) { m_Hl = new float[m_Items.Length]; for (int i = 0; i < m_Hl.Length; i++) m_Hl[i] = -99f; } }

        /// <summary>Nokta takıldı (küçük) / kurulum tamamlandı (büyük): liste açılır, satıra fosforlu kalem, etiket zıplar.</summary>
        public void Flash(int i, bool big)
        {
            EnsureHl();
            if (i >= 0 && i < m_Hl.Length) m_Hl[i] = m_Time;
            m_ExpandUntil = m_Time + expandSeconds + (big ? 1f : 0f);
            m_Pulse = big ? 1.5f : 1f;
            if (Application.isPlaying) UISound.Paper();
        }

        /// <summary>Önizleme: i. satır t sn önce vurgulanmış (liste açık).</summary>
        public void PreviewFlash(int i, float t) { EnsureHl(); if (i >= 0 && i < m_Hl.Length) m_Hl[i] = m_Time - t; m_ExpandUntil = m_Time + expandSeconds; }
        /// <summary>Önizleme: hepsi az önce bitti ("İstasyon tamam!" anı).</summary>
        public void PreviewDone(float t) { m_SeenIncomplete = true; m_DoneAt = m_Time - t; m_Pulse = 0.6f; }

        bool Done(int i) => m_Items[i].total > 0 && m_Items[i].installed >= m_Items[i].total;

        public void Step(float dt)
        {
            if (root == null) return;
            if (!m_Init) { m_Init = true; m_Rot = root.localEulerAngles.z > 180f ? root.localEulerAngles.z - 360f : root.localEulerAngles.z; BaseScale = root.localScale.x; }
            m_Time += dt;
            EnsureHl();
            int doneN = 0; for (int i = 0; i < m_Count; i++) if (Done(i)) doneN++;
            bool allDone = m_Count > 0 && doneN >= m_Count;
            if (m_Count > 0 && !allDone) { m_SeenIncomplete = true; m_DoneAt = -1f; }
            else if (allDone && m_DoneAt < 0f) m_DoneAt = m_SeenIncomplete ? m_Time : -999f;
            float sinceDone = allDone ? m_Time - m_DoneAt : -1f;
            float alpha = allDone ? Mathf.Clamp01(1f - (sinceDone - doneHold) / 0.8f) : 1f;
            bool show = Visible && m_Count > 0 && alpha > 0.001f;
            UIUtil.SetActive(root, show);
            if (!show) { m_H = -1f; return; }
            if (group != null) group.alpha = alpha;
            bool flourish = allDone && sinceDone < doneHold + 0.8f;
            bool expanded = flourish || Hub || m_Time < m_ExpandUntil;
            int rows = (m_Count + 1) / 2;
            float target = expanded ? topHeight + rows * rowHeight + 18f : compactHeight;
            m_H = m_H < 0f ? target : Mathf.Lerp(m_H, target, Application.isPlaying ? 1f - Mathf.Exp(-10f * dt) : 1f);
            root.sizeDelta = new Vector2(root.sizeDelta.x, m_H);
            if (title != null)
            {
                title.text = flourish ? Fener.Core.Loc.T("st.hudDone") : expanded ? Fener.Core.Loc.F("st.hud", doneN, m_Count) : Fener.Core.Loc.F("st.hudShort", doneN, m_Count);
                title.color = flourish ? UIColors.GoodInk : UIColors.InkSoft;
            }
            bool mini = !expanded && m_H < compactHeight + 8f;
            for (int i = 0; i < (miniBoxes != null ? miniBoxes.Length : 0); i++)
            {
                bool on = mini && i < m_Count;
                Image b = miniBoxes[i], mk = miniMarks != null && i < miniMarks.Length ? miniMarks[i] : null;
                if (b != null) UIUtil.SetActive(b, on);
                if (mk == null) continue;
                var it = m_Items[i];
                bool part = it.installed > 0 && !Done(i);
                UIUtil.SetActive(mk, on && (part || Done(i)));
                if (on && (part || Done(i)))
                {
                    mk.sprite = Done(i) ? markDone : markPartial;
                    mk.color = Done(i) ? UIColors.GoodInk : UIColors.A(UIColors.Ink, 0.85f);
                    float k = Done(i) ? 1.15f : Mathf.Lerp(0.32f, 0.6f, it.total > 0 ? (float)it.installed / it.total : 0f);
                    mk.rectTransform.localScale = new Vector3(k, k, 1f);
                    var bp = b != null ? b.rectTransform.anchoredPosition : mk.rectTransform.anchoredPosition;
                    mk.rectTransform.anchoredPosition = Done(i) ? bp + new Vector2(2f, 3f) : bp; // tik kutudan taşar (elle atılmış gibi), nokta ortada
                }
                if (b != null) b.color = Done(i) ? UIColors.A(UIColors.GoodInk, 0.9f) : UIColors.A(UIColors.Ink, 0.75f);
            }
            for (int i = 0; i < Slots; i++)
            {
                int r = i / 2;
                bool on = expanded && i < m_Count && m_H >= topHeight + (r + 1) * rowHeight - 4f;
                var l = labels[i];
                Image b = boxes != null && i < boxes.Length ? boxes[i] : null, t = ticks != null && i < ticks.Length ? ticks[i] : null, h = highlights != null && i < highlights.Length ? highlights[i] : null;
                if (l != null) UIUtil.SetActive(l, on);
                if (b != null) UIUtil.SetActive(b, on);
                if (!on) { if (t != null) UIUtil.SetActive(t, false); if (h != null) UIUtil.SetActive(h, false); continue; }
                var it = m_Items[i];
                bool done = Done(i);
                if (l != null) { l.text = done ? it.name : it.name + " " + it.installed + "/" + it.total; l.color = done ? UIColors.GoodInk : UIColors.Ink; }
                if (t != null) UIUtil.SetActive(t, done);
                if (b != null) b.color = done ? UIColors.A(UIColors.GoodInk, 0.9f) : UIColors.A(UIColors.Ink, 0.8f);
                if (h != null)
                {
                    float age = m_Time - m_Hl[i];
                    float a = age < 0f ? 0f : (age <= highlightHold ? 1f : Mathf.Clamp01(1f - (age - highlightHold) / Mathf.Max(0.01f, highlightFade)));
                    UIUtil.SetActive(h, a > 0.001f);
                    if (a > 0.001f && l != null)
                    {
                        h.fillAmount = UIUtil.EaseOutCubic(Mathf.Clamp01(age / 0.35f));
                        h.color = UIColors.A(highlightColor, highlightColor.a * a);
                        var hr = h.rectTransform; var lr = l.rectTransform;
                        hr.sizeDelta = new Vector2(Mathf.Min(lr.sizeDelta.x, l.preferredWidth) + 18f, hr.sizeDelta.y);
                    }
                }
            }
            if (flourish && sinceDone < 0.05f) m_Pulse = 1.6f;
            m_Pulse = Mathf.MoveTowards(m_Pulse, 0f, dt * 2.2f);
            float kk = 1f + Mathf.Sin(m_Pulse * 9f) * m_Pulse * 0.05f;
            root.localScale = new Vector3(kk, kk, 1f) * BaseScale;
            root.localRotation = Quaternion.Euler(0, 0, m_Rot + Mathf.Sin(m_Pulse * 12f) * m_Pulse * 1.6f);
        }

        /// <summary>Kurulumda verilen ölçek (ilk karede okunur).</summary>
        public float BaseScale { get; private set; } = 1f;
    }

    // ====================================================================== [M3 UI] kurulum göstergesi (vinç, sapan, yay, yağ)
    // Mancınık fişiyle aynı kâğıt: üstte "Sepet: sarılıyor" + sağda değer, ortada mürekkep çubuk (iki uçta küçük ad,
    // isteğe bağlı kırmızı eşik çentiği), altta tek satır ipucu. Yalnız ilgili kurulumla etkileşirken/bakarken.
    [Serializable]
    public class InstallGaugeView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text label, value, lowEnd, highEnd, hint;
        public Image fill;
        public RectTransform threshold;
        public float barWidth = 380f;
        float m_A, m_Shown = -1f, m_ThX; bool m_ThSet;
        public bool Visible { get; set; }
        public string Label { get; set; } = "";
        public string Value { get; set; } = "";
        public bool ValueAlarm { get; set; }
        public string Low { get; set; } = "";
        public string High { get; set; } = "";
        public string Hint { get; set; } = "";
        public float Fill01 { get; set; }
        [Tooltip("<0 = çentik yok")] public float Threshold01 { get; set; } = -1f;

        public void Step(float dt)
        {
            if (root == null) return;
            m_A = Mathf.MoveTowards(m_A, Visible ? 1f : 0f, dt * 6f);
            UIUtil.SetActive(root, m_A > 0.001f);
            if (m_A <= 0.001f) { m_Shown = -1f; return; }
            if (group != null) group.alpha = m_A;
            if (!Visible) return; // sönerken son değerler kalsın
            float f = Mathf.Clamp01(Fill01);
            m_Shown = m_Shown < 0f ? f : Mathf.Lerp(m_Shown, f, Application.isPlaying ? 1f - Mathf.Exp(-10f * dt) : 1f);
            if (label != null) label.text = Label;
            if (value != null) { value.text = Value; value.color = ValueAlarm ? UIColors.StampRed : UIColors.Ink; }
            if (lowEnd != null) lowEnd.text = Low;
            if (highEnd != null) highEnd.text = High;
            if (hint != null) hint.text = Hint;
            if (fill != null) { fill.fillAmount = m_Shown; fill.color = ValueAlarm ? UIColors.A(UIColors.StampRed, 0.85f) : UIColors.A(UIColors.Ink, 0.75f); }
            if (threshold != null)
            {
                if (!m_ThSet) { m_ThSet = true; m_ThX = threshold.anchoredPosition.x; }
                bool th = Threshold01 >= 0f;
                UIUtil.SetActive(threshold, th);
                if (th) threshold.anchoredPosition = new Vector2(m_ThX + Threshold01 * barWidth, threshold.anchoredPosition.y);
            }
        }

        public static string Pct(float v01) { int p = Mathf.RoundToInt(Mathf.Clamp01(v01) * 100f); return Fener.Core.Loc.IsTurkish ? "%" + p : p + "%"; }
    }

    // ====================================================================== [M2 UI] mancınık nişan / gerginlik okuması
    [Serializable]
    public class CatapultGaugeView
    {
        public RectTransform root;
        public CanvasGroup group;
        public Text aimText;
        public Text powerText;
        public RectTransform aimMarker;
        public float aimHalfWidth = 64f;
        public Image[] pips;
        public Sprite pipFull, pipEmpty;
        float m_A, m_Shown, m_BaseX; bool m_BaseSet;
        public bool Visible { get; set; }
        public float Aim { get; set; }
        public float AimLimit { get; set; } = 25f;
        public int Power { get; set; } = 3;

        public void Step(float dt)
        {
            if (root == null) return;
            m_A = Mathf.MoveTowards(m_A, Visible ? 1f : 0f, dt * 6f);
            UIUtil.SetActive(root, m_A > 0.001f);
            if (m_A <= 0.001f) return;
            if (group != null) group.alpha = m_A;
            m_Shown = Mathf.Lerp(m_Shown, Aim, Application.isPlaying ? 1f - Mathf.Exp(-12f * dt) : 1f);
            int deg = Mathf.RoundToInt(Mathf.Abs(Aim));
            string dir = deg == 0 ? Fener.Core.Loc.T("cat.center") : deg + "° " + Fener.Core.Loc.T(Aim > 0f ? "cat.right" : "cat.left");
            if (aimText != null) aimText.text = Fener.Core.Loc.T("cat.gaugeAim") + ": " + dir;
            if (powerText != null) powerText.text = Fener.Core.Loc.T("cat.gaugeTension") + ": " + Power + "/" + (pips != null ? pips.Length : 5);
            if (aimMarker != null)
            {
                if (!m_BaseSet) { m_BaseSet = true; m_BaseX = aimMarker.anchoredPosition.x; }
                aimMarker.anchoredPosition = new Vector2(m_BaseX + Mathf.Clamp(m_Shown / Mathf.Max(1f, AimLimit), -1f, 1f) * aimHalfWidth, aimMarker.anchoredPosition.y);
            }
            if (pips != null)
                for (int i = 0; i < pips.Length; i++)
                {
                    if (pips[i] == null) continue;
                    bool full = i < Power;
                    pips[i].sprite = full ? pipFull : pipEmpty;
                    pips[i].color = full ? UIColors.A(UIColors.Ink, 0.9f) : UIColors.A(UIColors.Ink, 0.75f);
                    pips[i].rectTransform.localScale = full ? new Vector3(0.78f, 0.78f, 1f) : Vector3.one;
                }
        }
    }
}
