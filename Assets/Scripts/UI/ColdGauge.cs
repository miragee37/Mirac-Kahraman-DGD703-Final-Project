// [M4] Soğuk barı HUD'u: küçük kâğıt kart üstünde mürekkep çerçeveli termometre (yalnız soğuk > 0 iken görünür).
// [M4 UI] Artık UIBuilder.BuildColdGauge ile HUD prefab'ında kurulur (Main/ColdGauge; kâğıt, raptiye, gölge — diğer HUD fişleriyle aynı dil).
// Prefab'da yoksa (eski HUD) eski yol: çalışma anında HUD tuvaline elle kurulur.
using Fener.Core;
using Fener.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class ColdGauge : MonoBehaviour
    {
        static ColdGauge s_Instance;
        static float s_Search;

        [Tooltip("Sallanan kök (titreme)")] public RectTransform root;
        public CanvasGroup group;
        [Tooltip("Tüp dolgusu (yüksekliği soğukla büyür, alttan)")] public Image fill;
        public Image bulb;
        public Text label;
        [Tooltip("Dolgu tam yüksekliği (px)")] public float fillMaxHeight = 112f;

        float m_Alpha, m_Shown, m_T;
        string m_LabelLang;
        Vector2 m_BasePos;
        bool m_Ready;

        /// <summary>HUD varsa göstergeyi bir kez bulur/kurar (StormManager.Update çağırır; ucuz).</summary>
        public static void Ensure()
        {
            if (s_Instance != null) return;
            s_Search -= Time.unscaledDeltaTime;
            if (s_Search > 0f) return;
            s_Search = 2f;
            var existing = FindFirstObjectByType<ColdGauge>(FindObjectsInactive.Include);
            if (existing != null) { s_Instance = existing; existing.Init(); return; }
            var hud = FindFirstObjectByType<HudController>();
            if (hud == null) return;
            var go = new GameObject("ColdGauge", typeof(RectTransform));
            go.transform.SetParent(hud.transform, false);
            s_Instance = go.AddComponent<ColdGauge>();
            s_Instance.BuildRuntime();
            s_Instance.Init();
        }

        void Awake() { if (s_Instance == null) s_Instance = this; Init(); }

        void Init()
        {
            if (m_Ready || root == null) return;
            m_Ready = true;
            m_BasePos = root.anchoredPosition;
            if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false; }
            if (fill != null) fill.rectTransform.sizeDelta = new Vector2(fill.rectTransform.sizeDelta.x, 0f);
        }

        // ---------------------------------------------------------------- eski yol: prefab'da yoksa elle kur
        static Image RImg(Transform parent, string name, Color c, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            var im = go.GetComponent<Image>(); im.color = c; im.raycastTarget = false;
            return im;
        }

        void BuildRuntime()
        {
            root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = new Vector2(1f, 0.5f);
            root.pivot = new Vector2(1f, 0.5f);
            root.sizeDelta = new Vector2(58f, 178f);
            root.anchoredPosition = new Vector2(-28f, -30f);
            group = gameObject.AddComponent<CanvasGroup>();
            var card = RImg(root, "Card", UIColors.Paper, new Vector2(58f, 178f), Vector2.zero);
            var ol = card.gameObject.AddComponent<Outline>(); ol.effectColor = UIColors.A(UIColors.Ink, 0.85f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            card.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
            RImg(root, "TubeInk", UIColors.Ink, new Vector2(16f, 118f), new Vector2(0f, 40f));
            RImg(root, "TubeIn", UIColors.PaperShade, new Vector2(10f, 112f), new Vector2(0f, 43f));
            fill = RImg(root, "Fill", UIColors.InkBlue, new Vector2(10f, 0f), new Vector2(0f, 43f));
            RImg(root, "BulbInk", UIColors.Ink, new Vector2(26f, 26f), new Vector2(0f, 24f));
            bulb = RImg(root, "Bulb", UIColors.InkBlue, new Vector2(20f, 20f), new Vector2(0f, 27f));
            for (int i = 1; i < 5; i++) RImg(root, "Tick" + i, UIColors.A(UIColors.Ink, 0.8f), new Vector2(7f, 2f), new Vector2(13f, 43f + i * 22f));
            var lgo = new GameObject("ColdGaugeLabel", typeof(RectTransform), typeof(Text));
            lgo.transform.SetParent(root, false);
            var lrt = (RectTransform)lgo.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0f); lrt.pivot = new Vector2(0.5f, 0f);
            lrt.sizeDelta = new Vector2(70f, 22f); lrt.anchoredPosition = new Vector2(0f, 2f);
            label = lgo.GetComponent<Text>();
            label.font = FontProvider.Get(FontRole.Hand);
            label.fontSize = 16; label.alignment = TextAnchor.MiddleCenter; label.color = UIColors.Ink; label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            fillMaxHeight = 112f;
        }

        void Update()
        {
            if (!m_Ready) { Init(); if (!m_Ready) return; }
            float dt = Time.unscaledDeltaTime;
            m_T += dt;
            float c = PlayerCold.Local01;
            m_Shown = Mathf.MoveTowards(m_Shown, c, dt * 0.8f);
            bool show = c > 0.01f || m_Shown > 0.01f;
            m_Alpha = Mathf.MoveTowards(m_Alpha, show ? 1f : 0f, dt * 2.5f);
            if (group != null) group.alpha = m_Alpha;
            if (m_Alpha <= 0.001f) return;

            if (label != null) { string lbl = Loc.T("cold.hud"); if (lbl != m_LabelLang) { label.text = lbl; m_LabelLang = lbl; } }
            if (fill != null) fill.rectTransform.sizeDelta = new Vector2(fill.rectTransform.sizeDelta.x, fillMaxHeight * Mathf.Clamp01(m_Shown));
            // renk: soluk mürekkep mavisi → koyu mavi; tehlikede kırmızı damga nabzı
            Color col = Color.Lerp(UIColors.Ruled, UIColors.InkBlue, Mathf.InverseLerp(0f, 0.6f, m_Shown));
            if (m_Shown >= PlayerCold.WarnAt)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(m_T * (m_Shown >= PlayerCold.DangerAt ? 10f : 5f));
                col = Color.Lerp(col, UIColors.StampRed, pulse * 0.6f);
            }
            if (fill != null) fill.color = col;
            if (bulb != null) bulb.color = col;
            // titreme
            float s = PlayerCold.Shivering ? Mathf.InverseLerp(PlayerCold.ShiverAt, 1f, m_Shown) : 0f;
            root.anchoredPosition = m_BasePos + (s > 0f ? new Vector2(Mathf.Sin(m_T * 47f), Mathf.Cos(m_T * 53f)) * 1.6f * s : Vector2.zero);
        }

        void OnDestroy() { if (s_Instance == this) s_Instance = null; }
    }
}
