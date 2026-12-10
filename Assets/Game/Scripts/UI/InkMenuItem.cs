// Defter sayfasındaki menü satırı: üstüne gelince altına mürekkep çizgisi çekilir, yazı hafif sağa kayar ve koyulaşır.
using System;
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

        public Button Button { get { EnsureInit(); return m_Button; } }
        public bool Active { get => m_Active; set { m_Active = value; } }

        protected override void OnInit()
        {
            m_Button = GetComponent<Button>();
            m_Button.transition = Selectable.Transition.None;
            if (label != null) m_LabelPos = label.rectTransform.anchoredPosition;
            m_Button.onClick.AddListener(() => UISound.Click());
            if (underline != null) { underline.type = Image.Type.Filled; underline.fillMethod = Image.FillMethod.Horizontal; underline.fillAmount = 0f; }
        }

        public void AddListener(Action a) { Button.onClick.AddListener(() => a()); }

        public void OnPointerEnter(PointerEventData e) { EnsureInit(); m_Hover = true; if (m_Button.interactable) UISound.Hover(); }
        public void OnPointerExit(PointerEventData e) { m_Hover = false; m_Down = false; }
        public void OnPointerDown(PointerEventData e) { m_Down = true; }
        public void OnPointerUp(PointerEventData e) { m_Down = false; }
        public void OnSelect(BaseEventData e) { m_Hover = true; }
        public void OnDeselect(BaseEventData e) { m_Hover = false; }
        void OnDisable() { m_Hover = false; m_Down = false; }

        /// <summary>Önizleme: üstündeymiş gibi göster.</summary>
        public void ForceHover(bool on) { EnsureInit(); m_Hover = on; }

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
                Color c = !on ? UIColors.A(normalColor, 0.35f) : (m_Active ? activeColor : (m_Hover ? hoverColor : normalColor));
                label.color = c;
            }
            if (number != null) number.color = m_Active ? activeColor : UIColors.A(UIColors.StampRed, on ? 0.75f : 0.3f);
        }
    }
}
