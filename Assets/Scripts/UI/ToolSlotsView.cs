// Split from HudViews.cs (one type per file).
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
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
}
