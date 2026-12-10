// Split from HudWorldViews.cs (one type per file).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    [Serializable]
    public class FloatingTextView
    {
        public FloatItem[] items;
        public float life = 1.6f;
        public float Scale { get; set; } = 1f;
        int m_Next;

        public void Show(Vector3 world, string s, Color c)
        {
            if (items == null || items.Length == 0) return;
            var it = items[m_Next++ % items.Length];
            it.world = world; it.age = 0f; it.live = true; it.color = c; it.fixedScreen = false;
            if (it.text != null) { it.text.text = s; it.text.gameObject.SetActive(true); }
        }

        public void ShowScreen(Vector2 local, string s, Color c, float age)
        {
            if (items == null || items.Length == 0) return;
            var it = items[m_Next++ % items.Length];
            it.screen = local; it.fixedScreen = true; it.age = age; it.live = true; it.color = c;
            if (it.text != null) { it.text.text = s; it.text.gameObject.SetActive(true); }
        }

        public void Step(float dt, ProjectFn project)
        {
            if (items == null) return;
            foreach (var it in items)
            {
                if (it == null || it.text == null) continue;
                if (!it.live) { UIUtil.SetActive(it.text, false); continue; }
                it.age += dt;
                float t = it.age / life;
                if (t >= 1f) { it.live = false; UIUtil.SetActive(it.text, false); continue; }
                Vector2 local; bool behind = false;
                if (it.fixedScreen) local = it.screen;
                else if (project == null || !project(it.world + Vector3.up * (0.4f + t * 1.1f), out local, out behind) || behind) { it.text.enabled = false; continue; }
                it.text.enabled = true;
                local.y += UIUtil.EaseOutCubic(t) * 36f;
                it.text.rectTransform.anchoredPosition = local;
                float pop = t < 0.12f ? Mathf.Lerp(1.5f, 1f, t / 0.12f) : 1f;
                it.text.rectTransform.localScale = new Vector3(pop, pop, 1f) * Scale;
                var c = it.color; c.a = t > 0.7f ? Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f) : 1f;
                it.text.color = c;
            }
        }
    }
}
