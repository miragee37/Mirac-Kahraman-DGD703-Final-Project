// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class ToastFeedView
    {
        public RectTransform root;
        public ToastItem[] items;
        public float spacing = 40f;
        public float offscreenX = 480f;
        [Tooltip("Aynı anda en fazla görünen bildirim")] public int maxVisible = 2;
        [Tooltip("Görünme süresi (sn)")] public float lifeSeconds = 4f;
        [Tooltip("Tek satıra sığsın diye en fazla karakter")] public int maxChars = 58;

        public void Push(string msg, int kind)
        {
            if (items == null || items.Length == 0 || string.IsNullOrEmpty(msg)) return;
            // en eskiyi geri dönüştür
            ToastItem slot = null;
            foreach (var it in items) if (it != null && !it.live) { slot = it; break; }
            if (slot == null) { float oldest = -1f; foreach (var it in items) if (it.age > oldest) { oldest = it.age; slot = it; } }
            foreach (var it in items) if (it != null && it.live && it != slot) it.targetY -= spacing;
            slot.live = true; slot.leaving = false; slot.age = 0f; slot.life = kind == 3 ? lifeSeconds + 1.5f : lifeSeconds;
            slot.x = offscreenX; slot.y = 0f; slot.targetY = 0f;
            string up = UIStrings.Upper(msg.Trim());
            if (up.Length > maxChars) up = up.Substring(0, maxChars - 1).TrimEnd() + "…";
            else if (!up.EndsWith(UIStrings.TelegramStop) && up.Length + 6 <= maxChars) up += "  " + UIStrings.TelegramStop;
            if (slot.text != null) slot.text.text = up;
            if (slot.tag != null) slot.tag.text = kind == 3 ? UIStrings.ToastDanger : kind == 2 ? UIStrings.ToastWarning : kind == 1 ? UIStrings.ToastGood : UIStrings.ToastInfo;
            Color c = kind == 3 ? UIColors.StampRed : kind == 2 ? UIColors.StampRedDark : kind == 1 ? UIColors.GoodInk : UIColors.InkBlue;
            if (slot.tag != null) slot.tag.color = c;
            if (slot.tagBox != null) slot.tagBox.color = UIColors.A(c, 0.9f);
            if (slot.root != null) { slot.root.gameObject.SetActive(true); slot.root.SetAsLastSibling(); }
            CompactTargets();
        }

        void CompactTargets()
        {
            var live = new List<ToastItem>();
            foreach (var it in items) if (it != null && it.live && !it.leaving) live.Add(it);
            live.Sort((a, b) => a.age.CompareTo(b.age));
            for (int i = maxVisible; i < live.Count; i++) live[i].leaving = true;
            if (live.Count > maxVisible) live.RemoveRange(maxVisible, live.Count - maxVisible);
            for (int i = 0; i < live.Count; i++) live[i].targetY = -i * spacing;
        }

        public void Step(float dt)
        {
            if (items == null) return;
            bool changed = false;
            foreach (var it in items)
            {
                if (it == null || it.root == null) continue;
                if (!it.live) { if (it.root.gameObject.activeSelf) it.root.gameObject.SetActive(false); continue; }
                it.age += dt;
                if (!it.leaving && it.age > it.life) { it.leaving = true; changed = true; }
                float tx = it.leaving ? offscreenX : 0f; // [QA FIX] eskiden 0.5×: çıkan şerit yarı yolda %17 opaklıkla takılı kalıyordu (boş gri şeritler)
                it.x = Mathf.Lerp(it.x, tx, 1f - Mathf.Exp(-(it.leaving ? 7f : 11f) * dt));
                it.y = Mathf.Lerp(it.y, it.targetY, 1f - Mathf.Exp(-10f * dt));
                it.root.anchoredPosition = new Vector2(it.x, it.y);
                if (it.group != null) it.group.alpha = it.leaving ? Mathf.Clamp01(1f - it.x / (offscreenX * 0.6f)) : Mathf.Clamp01(Mathf.Min(1f, (it.life - it.age) / 0.6f) * 1.2f);
                it.root.localRotation = Quaternion.Euler(0, 0, UIUtil.Rand(it.text != null ? it.text.text.Length : 3, -1.2f, 1.2f));
                bool empty = it.text == null || string.IsNullOrEmpty(it.text.text);
                if (empty || (it.leaving && (it.x > offscreenX * 0.6f || (it.group != null && it.group.alpha <= 0.02f)))) { it.live = false; it.leaving = false; it.root.gameObject.SetActive(false); }
            }
            if (changed) CompactTargets();
        }
    }
}
