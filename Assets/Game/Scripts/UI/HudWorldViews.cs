// Dünyaya bağlı HUD katmanları: telgraf bildirimleri, uçan para yazıları, işaret (ping) iğneleri, oyuncu isim etiketleri.
// Ekran konumunu HudController hesaplar (Project); görünümler havuzdan öğe kullanır.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public delegate bool ProjectFn(Vector3 world, out Vector2 local, out bool behind);

    // ====================================================================== telgraf bildirimleri
    [Serializable]
    public class ToastItem
    {
        public RectTransform root;
        public Text text;
        public Text tag;
        public Image tagBox;
        public CanvasGroup group;
        [NonSerialized] public float age, life, x, y, targetY; [NonSerialized] public bool live, leaving;
    }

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

    // ====================================================================== uçan yazılar
    [Serializable]
    public class FloatItem
    {
        public Text text;
        [NonSerialized] public Vector3 world; [NonSerialized] public float age; [NonSerialized] public bool live; [NonSerialized] public Color color;
        [NonSerialized] public bool fixedScreen; [NonSerialized] public Vector2 screen;
    }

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

    // ====================================================================== işaret iğneleri
    [Serializable]
    public class PingItem
    {
        public RectTransform root;
        public Image fill;
        public Image line;
        public Image pulse;
        public Text distance;
        public RectTransform arrow;
        [NonSerialized] public Vector3 world; [NonSerialized] public float age; [NonSerialized] public bool live; [NonSerialized] public Color color;
        [NonSerialized] public bool fixedScreen; [NonSerialized] public Vector2 screen; [NonSerialized] public float fixedDist;
    }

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

    // ====================================================================== isim etiketleri
    [Serializable]
    public class PlateItem
    {
        public RectTransform root;
        public Image background;
        public Text name;
        public Image dot;
        public Image speaker;
        public Image ghost;
        [NonSerialized] public float alpha;
    }

    public struct PlateData
    {
        public Vector3 world; public string name; public Color color; public bool talking, ghost, occluded; public float distance;
        public bool fixedScreen; public Vector2 screen;
    }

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
