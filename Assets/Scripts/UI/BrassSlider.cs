// Pirinç cetvel üzerinde kayan kol (Slider): sürüklerken her %5'te hafif tık sesi. Değer Bahnschrift ile yazılır.
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [RequireComponent(typeof(Slider))]
    public class BrassSlider : UIWidget, IPointerEnterHandler
    {
        public Text valueText;
        public Text label;
        [Tooltip("Değer yazısı biçimi: P = yüzde, F1 = ondalık, 0 = tam sayı")]
        public string format = "P";
        [Tooltip("Yazıda gösterilecek çarpan (ör. FOV için 1)")] public float displayScale = 1f;
        public string suffix = "";

        Slider m_Slider;
        int m_LastNotch = -1;
        public Slider Slider { get { EnsureInit(); return m_Slider; } }
        public float Value { get => Slider.value; set { Slider.SetValueWithoutNotify(value); RefreshText(); } }
        public event Action<float> OnChanged;
        public Func<float, string> Formatter;

        protected override void OnInit()
        {
            m_Slider = GetComponent<Slider>();
            m_Slider.transition = Selectable.Transition.None;
            m_Slider.onValueChanged.AddListener(v =>
            {
                RefreshText();
                float n01 = Mathf.InverseLerp(m_Slider.minValue, m_Slider.maxValue, v);
                int notch = Mathf.RoundToInt(n01 * 20f);
                if (notch != m_LastNotch) { m_LastNotch = notch; UISound.Tick(); }
                OnChanged?.Invoke(v);
            });
            RefreshText();
        }

        public void RefreshText()
        {
            if (valueText == null || m_Slider == null) return;
            float v = m_Slider.value;
            if (Formatter != null) { valueText.text = Formatter(v); return; }
            switch (format)
            {
                case "P": valueText.text = "%" + Mathf.RoundToInt(Mathf.InverseLerp(m_Slider.minValue, m_Slider.maxValue, v) * 100f); break;
                default: valueText.text = (v * displayScale).ToString(format, UIStrings.TR) + suffix; break;
            }
        }

        public void OnPointerEnter(PointerEventData e) { UISound.Hover(); }
    }
}
