// Elle çizilmiş kutucuk + mürekkep tik. Tıklanınca tik soldan sağa "çizilir".
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Button))]
    public class InkToggle : UIWidget, IPointerEnterHandler, IPointerExitHandler
    {
        public Image box;
        [Tooltip("Tik (Filled Horizontal)")] public Image tick;
        public Text label;
        [Tooltip("Durum yazısı (Açık/Kapalı), isteğe bağlı")] public Text stateText;

        Button m_Button;
        bool m_On;
        float m_Draw;
        public bool IsOn => m_On;
        public event Action<bool> OnChanged;

        protected override void OnInit()
        {
            m_Button = GetComponent<Button>();
            m_Button.transition = Selectable.Transition.None;
            m_Button.onClick.AddListener(() => { SetOn(!m_On, true); UISound.Click(); });
            if (tick != null) { tick.type = Image.Type.Filled; tick.fillMethod = Image.FillMethod.Horizontal; tick.fillOrigin = 0; }
        }

        public void SetOn(bool on, bool notify = false)
        {
            EnsureInit();
            if (m_On == on && !notify) { Snap(); return; }
            m_On = on;
            if (stateText != null) stateText.text = on ? UIStrings.On : UIStrings.Off;
            if (notify) OnChanged?.Invoke(on);
            if (!Application.isPlaying) Snap();
        }

        void Snap() { m_Draw = m_On ? 1f : 0f; if (tick != null) tick.fillAmount = m_Draw; if (stateText != null) stateText.text = m_On ? UIStrings.On : UIStrings.Off; }

        public void OnPointerEnter(PointerEventData e) { if (box != null) box.color = UIColors.Ink; UISound.Hover(); }
        public void OnPointerExit(PointerEventData e) { if (box != null) box.color = UIColors.A(UIColors.Ink, 0.8f); }

        protected override void Step(float dt)
        {
            m_Draw = Mathf.MoveTowards(m_Draw, m_On ? 1f : 0f, dt * (m_On ? 4.5f : 10f));
            if (tick != null) tick.fillAmount = m_Draw;
        }
    }
}
