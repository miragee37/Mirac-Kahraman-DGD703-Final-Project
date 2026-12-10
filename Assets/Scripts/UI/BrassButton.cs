// Pirinç plaka buton: üstüne gelince parlar, basınca içeri çöker (yazı 3 px aşağı), kazınmış yazı. Unity renk geçişi kullanılmaz.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Button))]
    public class BrassButton : UIWidget, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Tooltip("Plaka görseli")] public Image plate;
        [Tooltip("Basınca aşağı inen içerik (yazı/ikon)")] public RectTransform content;
        [Tooltip("Buton yazısı")] public Text label;
        public Sprite normalSprite, hoverSprite, pressedSprite;
        [Tooltip("Basınca içeriğin ineceği mesafe (px)")] public float pressDepth = 3f;

        Button m_Button;
        bool m_Hover, m_Down;
        Vector2 m_ContentPos;
        float m_Scale = 1f;

        public Button Button { get { EnsureInit(); return m_Button; } }
        public bool Interactable { get => Button.interactable; set { Button.interactable = value; Refresh(); } }

        protected override void OnInit()
        {
            m_Button = GetComponent<Button>();
            m_Button.transition = Selectable.Transition.None;
            if (content != null) m_ContentPos = content.anchoredPosition;
            m_Button.onClick.AddListener(() => UISound.Click());
            Refresh();
        }

        public void SetLabel(string s) { if (label != null) label.text = s; }

        public void AddListener(Action a) { Button.onClick.AddListener(() => a()); }

        public void OnPointerEnter(PointerEventData e) { EnsureInit(); m_Hover = true; if (m_Button.interactable) UISound.Hover(); Refresh(); }
        public void OnPointerExit(PointerEventData e) { m_Hover = false; m_Down = false; Refresh(); }
        public void OnPointerDown(PointerEventData e) { if (e.button != PointerEventData.InputButton.Left) return; m_Down = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { m_Down = false; Refresh(); }

        void OnDisable() { m_Hover = false; m_Down = false; if (m_Button != null) Refresh(); }

        void Refresh()
        {
            if (m_Button == null) return;
            bool on = m_Button.interactable;
            if (plate != null)
            {
                Sprite s = !on ? normalSprite : (m_Down ? pressedSprite : (m_Hover ? hoverSprite : normalSprite));
                if (s != null) plate.sprite = s;
                plate.color = on ? Color.white : new Color(0.62f, 0.58f, 0.52f, 0.85f);
            }
            if (content != null) content.anchoredPosition = m_ContentPos + (m_Down && on ? new Vector2(0f, -pressDepth) : Vector2.zero);
            if (label != null) label.color = on ? UIColors.BrassInk : UIColors.A(UIColors.BrassInk, 0.45f);
        }

        protected override void Step(float dt)
        {
            float target = m_Down ? 0.975f : (m_Hover && m_Button.interactable ? 1.02f : 1f);
            m_Scale = Mathf.MoveTowards(m_Scale, target, dt * 0.6f);
            if (DG.Tweening.DOTween.IsTweening(transform)) return; // [UI/UX] ButtonPunch (DOPunchScale) çalışırken ölçeği ezme
            transform.localScale = new Vector3(m_Scale, m_Scale, 1f);
        }
    }
}
