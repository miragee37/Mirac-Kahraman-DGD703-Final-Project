// Split from HudViews.cs (one type per file).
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
}
