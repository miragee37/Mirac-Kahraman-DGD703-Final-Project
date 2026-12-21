// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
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
        [Tooltip("Satır arkasındaki fosforlu kalem darbesi (UI_Decor_Underline, yatay doldurma)")] public Image[] highlights;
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
                        // İlk yazı satırının arkası (sarılmış satırda ilk satır işaretlenir); UI_Decor_Underline darbesi dokunun ~%35'i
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
}
