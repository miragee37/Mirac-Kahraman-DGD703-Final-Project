// Defter sayfasındaki menü satırı: üstüne gelince altına mürekkep çizgisi çekilir, yazı hafif sağa kayar ve koyulaşır.
// [UI/UX] DOTween renk geçişi (Figma stil rehberiyle aynı): üstüne gelince arkada pirinç şerit belirir (DOColor/DOFade),
// basınca şerit kırmızıya döner ve yazı kağıt rengine geçer, bırakınca pirince geri döner.
using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Button))]
    public class InkMenuItem : UIWidget, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        [Tooltip("Satır yazısı")] public Text label;
        [Tooltip("Satır numarası (I., II. ...)")] public Text number;
        [Tooltip("Mürekkep alt çizgisi (Filled, Horizontal)")] public Image underline;
        [Tooltip("Normal mürekkep rengi")] public Color normalColor = new Color(0.165f, 0.149f, 0.125f, 0.86f);
        [Tooltip("Üstündeyken renk")] public Color hoverColor = new Color(0.10f, 0.09f, 0.08f, 1f);
        [Tooltip("Seçiliyken (alt panel açık) renk")] public Color activeColor = new Color(0.70f, 0.21f, 0.17f, 1f);
        [Tooltip("Üstündeyken sağa kayma (px)")] public float hoverShift = 8f;

        Button m_Button;
        bool m_Hover, m_Down, m_Active;
        float m_Fill, m_Shift;
        Vector2 m_LabelPos;

        [Header("DOTween colour states (UI/UX)")]
        [Tooltip("Üstündeyken arka şerit rengi (#B88A3E)")] public Color highlightColor = new Color(0.722f, 0.541f, 0.243f, 0.9f);
        [Tooltip("Basılıyken arka şerit rengi (#B3362C)")] public Color pressedColor = new Color(0.702f, 0.212f, 0.173f, 1f);
        [Tooltip("Basılıyken yazı rengi (#E9DFC7)")] public Color pressedTextColor = new Color(0.914f, 0.875f, 0.780f, 1f);
        [Min(0.01f)] public float colorDuration = 0.15f;

        Image m_Highlight;

        public Button Button { get { EnsureInit(); return m_Button; } }
        public bool Active { get => m_Active; set { if (m_Active == value) return; m_Active = value; UpdateHighlight(); } }

        void EnsureHighlight()
        {
            if (m_Highlight != null) return;
            var go = new GameObject("HoverHighlight", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(transform, false);
            rt.SetAsFirstSibling(); // yazının ve alt çizginin arkasında
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-12f, -3f); rt.offsetMax = new Vector2(12f, 3f);
            m_Highlight = go.GetComponent<Image>();
            m_Highlight.raycastTarget = false;
            m_Highlight.color = new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0f);
        }

        void UpdateHighlight()
        {
            if (m_Button == null) return;
            EnsureHighlight();
            bool on = m_Button.interactable && isActiveAndEnabled;
            Color target; float dur = colorDuration;
            if (on && m_Down) { target = pressedColor; dur = 0.06f; }
            else if (on && m_Hover) target = highlightColor;
            else if (on && m_Active) target = new Color(highlightColor.r, highlightColor.g, highlightColor.b, highlightColor.a * 0.4f);
            else target = new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0f);
            m_Highlight.DOKill();
            if (!isActiveAndEnabled) { m_Highlight.color = target; return; }
            m_Highlight.DOColor(target, dur).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        void OnDestroy() { if (m_Highlight != null) m_Highlight.DOKill(); }

        protected override void OnInit()
        {
            m_Button = GetComponent<Button>();
            m_Button.transition = Selectable.Transition.None;
            if (label != null) m_LabelPos = label.rectTransform.anchoredPosition;
            m_Button.onClick.AddListener(() => UISound.Click());
            if (underline != null) { underline.type = Image.Type.Filled; underline.fillMethod = Image.FillMethod.Horizontal; underline.fillAmount = 0f; }
        }

        public void AddListener(Action a) { Button.onClick.AddListener(() => a()); }

        public void OnPointerEnter(PointerEventData e) { EnsureInit(); m_Hover = true; if (m_Button.interactable) UISound.Hover(); UpdateHighlight(); }
        public void OnPointerExit(PointerEventData e) { m_Hover = false; m_Down = false; UpdateHighlight(); }
        public void OnPointerDown(PointerEventData e) { if (e.button != PointerEventData.InputButton.Left) return; EnsureInit(); m_Down = true; UpdateHighlight(); }
        public void OnPointerUp(PointerEventData e) { m_Down = false; UpdateHighlight(); }
        public void OnSelect(BaseEventData e) { EnsureInit(); m_Hover = true; UpdateHighlight(); }
        public void OnDeselect(BaseEventData e) { m_Hover = false; UpdateHighlight(); }
        void OnDisable()
        {
            m_Hover = false; m_Down = false;
            if (m_Highlight != null) { m_Highlight.DOKill(); m_Highlight.color = new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0f); }
        }

        /// <summary>Önizleme: üstündeymiş gibi göster.</summary>
        public void ForceHover(bool on) { EnsureInit(); m_Hover = on; UpdateHighlight(); }

        bool m_Sized;

        /// <summary>Alt çizgiyi yazı genişliğine göre boyutlandırır (font atandıktan sonra).</summary>
        public void SizeUnderline()
        {
            if (underline == null || label == null || label.font == null) return;
            m_Sized = true;
            var rt = underline.rectTransform;
            rt.sizeDelta = new Vector2(label.preferredWidth + 34f, rt.sizeDelta.y);
        }

        protected override void Step(float dt)
        {
            if (!m_Sized) SizeUnderline();
            bool on = m_Button.interactable;
            bool lit = (m_Hover || m_Active) && on;
            m_Fill = Mathf.MoveTowards(m_Fill, lit ? 1f : 0f, dt * (lit ? 5.5f : 8f));
            m_Shift = Mathf.MoveTowards(m_Shift, m_Hover && on ? hoverShift : 0f, dt * 90f);
            if (underline != null)
            {
                underline.fillAmount = UIUtil.EaseOutCubic(m_Fill);
                underline.color = m_Active ? activeColor : UIColors.A(UIColors.Ink, 0.85f);
            }
            if (label != null)
            {
                label.rectTransform.anchoredPosition = m_LabelPos + new Vector2(m_Shift, m_Down ? -2f : 0f);
                Color c = !on ? UIColors.A(normalColor, 0.35f) : (m_Down ? pressedTextColor : (m_Hover ? hoverColor : (m_Active ? activeColor : normalColor)));
                label.color = c;
            }
            if (number != null) number.color = m_Active ? activeColor : UIColors.A(UIColors.StampRed, on ? 0.75f : 0.3f);
        }
    }
}
