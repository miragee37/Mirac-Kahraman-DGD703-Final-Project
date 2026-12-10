// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class NameplateView
    {
        public PlateItem[] items;
        public float maxDistance = 45f;
        public float Scale { get; set; } = 1f;
        float m_Time;

        public void Step(float dt, IList<PlateData> data, ProjectFn project)
        {
            if (items == null) return;
            m_Time += dt;
            int n = data != null ? data.Count : 0;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                if (it == null || it.root == null) continue;
                if (i >= n) { it.alpha = 0f; UIUtil.SetActive(it.root, false); continue; }
                var d = data[i];
                Vector2 local = d.screen; bool behind = false; bool ok = true;
                if (!d.fixedScreen) ok = project != null && project(d.world, out local, out behind);
                bool visible = ok && !behind && d.distance < maxDistance;
                float targetA = visible ? (d.occluded ? 0.0f : 1f) * Mathf.Clamp01((maxDistance - d.distance) / 8f) : 0f;
                if (d.ghost) targetA *= 0.75f;
                it.alpha = Mathf.MoveTowards(it.alpha, targetA, dt * 5f);
                UIUtil.SetActive(it.root, it.alpha > 0.01f);
                if (it.alpha <= 0.01f) continue;
                it.root.anchoredPosition = local;
                float s = Mathf.Lerp(1f, 0.62f, Mathf.InverseLerp(4f, 32f, d.distance)) * Scale;
                it.root.localScale = new Vector3(s, s, 1f);
                if (it.name != null) { it.name.text = d.name; it.name.color = UIColors.A(d.ghost ? UIColors.InkBlue : UIColors.Ink, it.alpha); }
                if (it.background != null) it.background.color = UIColors.A(d.ghost ? new Color(0.78f, 0.95f, 0.95f) : Color.white, it.alpha * 0.95f);
                if (it.dot != null) { UIUtil.SetActive(it.dot, !d.ghost); it.dot.color = UIColors.A(d.color, it.alpha); }
                if (it.ghost != null) { UIUtil.SetActive(it.ghost, d.ghost); it.ghost.color = UIColors.A(UIColors.InkBlue, it.alpha); }
                if (it.speaker != null)
                {
                    UIUtil.SetActive(it.speaker, d.talking);
                    float p = 1f + Mathf.Abs(Mathf.Sin(m_Time * 9f + i)) * 0.18f;
                    it.speaker.rectTransform.localScale = new Vector3(p, p, 1f);
                    it.speaker.color = UIColors.A(UIColors.Warm, it.alpha);
                }
                // arka plan genişliği isme göre
                if (it.background != null && it.name != null)
                {
                    float w = it.name.preferredWidth + 64f;
                    it.background.rectTransform.sizeDelta = new Vector2(Mathf.Max(110f, w), it.background.rectTransform.sizeDelta.y);
                    if (it.dot != null) it.dot.rectTransform.anchoredPosition = new Vector2(-w * 0.5f + 22f, 0f);
                    if (it.ghost != null) it.ghost.rectTransform.anchoredPosition = new Vector2(-w * 0.5f + 22f, 0f);
                    if (it.speaker != null) it.speaker.rectTransform.anchoredPosition = new Vector2(w * 0.5f + 18f, 0f);
                    it.name.rectTransform.anchoredPosition = new Vector2(10f, 0f);
                }
            }
        }
    }
}
