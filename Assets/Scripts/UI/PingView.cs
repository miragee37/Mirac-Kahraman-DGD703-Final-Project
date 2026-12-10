// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class PingView
    {
        public PingItem[] items;
        public float life = 6f;
        public float edgeMargin = 70f;
        int m_Next;
        // [POLISH] İlk gece rehberi: son iğne kalıcı hedef işareti olarak ayrılabilir (Pin/Unpin).
        bool m_Pinned;
        int Rotating => items == null ? 0 : (m_Pinned && items.Length > 1 ? items.Length - 1 : items.Length);

        public void Pin(Vector3 world, Color c)
        {
            if (items == null || items.Length < 2) return;
            var it = items[items.Length - 1];
            if (!m_Pinned || !it.live) { it.age = 0.6f; }
            m_Pinned = true;
            it.world = world; it.live = true; it.color = c; it.fixedScreen = false;
        }

        public void Unpin()
        {
            if (!m_Pinned || items == null || items.Length < 2) return;
            m_Pinned = false;
            var it = items[items.Length - 1];
            it.live = false; UIUtil.SetActive(it.root, false);
        }

        public void Add(Vector3 world, Color c)
        {
            if (items == null || items.Length == 0) return;
            var it = items[m_Next++ % Rotating];
            it.world = world; it.age = 0f; it.live = true; it.color = c; it.fixedScreen = false;
            if (it.root != null) it.root.gameObject.SetActive(true);
        }

        public void AddScreen(Vector2 local, float dist, Color c, float age)
        {
            if (items == null || items.Length == 0) return;
            var it = items[m_Next++ % Rotating];
            it.screen = local; it.fixedScreen = true; it.fixedDist = dist; it.age = age; it.live = true; it.color = c;
            if (it.root != null) it.root.gameObject.SetActive(true);
        }

        public void Step(float dt, ProjectFn project, Vector3 camPos, Vector2 halfSize)
        {
            if (items == null) return;
            for (int ii = 0; ii < items.Length; ii++)
            {
                var it = items[ii];
                if (it == null || it.root == null) continue;
                if (!it.live) { UIUtil.SetActive(it.root, false); continue; }
                it.age += dt;
                if (m_Pinned && ii == items.Length - 1 && it.age > life * 0.8f) it.age = life * 0.8f - 1.4f; // kalıcı: solmaz, nabız sürer
                if (it.age > life) { it.live = false; UIUtil.SetActive(it.root, false); continue; }
                Vector2 local; bool behind = false; float dist = it.fixedDist;
                if (it.fixedScreen) local = it.screen;
                else
                {
                    if (project == null || !project(it.world, out local, out behind)) { UIUtil.SetActive(it.root, false); continue; }
                    dist = Vector3.Distance(camPos, it.world);
                }
                if (behind && m_Pinned && ii == items.Length - 1) { UIUtil.SetActive(it.root, false); continue; } // [POLISH] rehber iğnesi arkadayken gizli
                UIUtil.SetActive(it.root, true);
                if (behind) local = -local;
                Vector2 lim = halfSize - new Vector2(edgeMargin, edgeMargin);
                bool off = behind || Mathf.Abs(local.x) > lim.x || Mathf.Abs(local.y) > lim.y;
                Vector2 clamped = new Vector2(Mathf.Clamp(local.x, -lim.x, lim.x), Mathf.Clamp(local.y, -lim.y, lim.y));
                if (behind && !off) clamped.y = -lim.y;
                it.root.anchoredPosition = clamped;
                if (it.arrow != null)
                {
                    UIUtil.SetActive(it.arrow, off);
                    if (off) { float ang = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg; it.arrow.localRotation = Quaternion.Euler(0, 0, ang); }
                }
                float t = it.age / life;
                float a = t > 0.85f ? Mathf.Lerp(1f, 0f, (t - 0.85f) / 0.15f) : 1f;
                float bob = Mathf.Sin(it.age * 4f) * 3f;
                if (it.fill != null) { it.fill.color = UIColors.A(it.color, a); it.fill.rectTransform.anchoredPosition = new Vector2(0, bob); }
                if (it.line != null) { it.line.color = UIColors.A(UIColors.Ink, a * 0.9f); it.line.rectTransform.anchoredPosition = new Vector2(0, bob); }
                if (it.pulse != null)
                {
                    float p = Mathf.Repeat(it.age, 1.4f) / 1.4f;
                    it.pulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.6f, p);
                    it.pulse.color = UIColors.A(it.color, (1f - p) * 0.8f * a);
                }
                if (it.distance != null) { it.distance.text = UIStrings.F(UIStrings.Meters, Mathf.RoundToInt(dist)); it.distance.color = UIColors.A(UIColors.Paper, a); }
            }
        }
    }
}
