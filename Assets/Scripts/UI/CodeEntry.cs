// 6 haneli davet kodu girişi: görünmez InputField + 6 ayrı kâğıt kutucuk (daktilo harfleri). Sadece A-Z ve 0-9, otomatik büyük harf.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class CodeEntry : UIWidget
    {
        [Tooltip("Asıl giriş alanı (yazısı görünmez)")] public InputField input;
        [Tooltip("Kutu harfleri (soldan sağa)")] public Text[] boxes;
        [Tooltip("Kutu altı çizgileri (sıradaki kutu vurgulanır)")] public Image[] marks;
        public int length = 6;

        float m_Blink;
        public string Code => input != null ? (input.text ?? "") : "";
        public bool IsComplete => Code.Length >= length;
        public event Action<string> OnSubmit;
        public event Action<string> OnChanged;

        protected override void OnInit()
        {
            if (input == null) return;
            input.characterLimit = length;
            input.contentType = InputField.ContentType.Custom;
            input.lineType = InputField.LineType.SingleLine;
            input.characterValidation = InputField.CharacterValidation.None;
            input.onValidateInput = (text, index, c) =>
            {
                c = char.ToUpperInvariant(c);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) { UISound.Type(); return c; }
                return '\0';
            };
            input.onValueChanged.AddListener(v => { Refresh(); OnChanged?.Invoke(v); });
            input.onEndEdit.AddListener(v => { if (IsComplete && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame) OnSubmit?.Invoke(v); });
            Refresh();
        }

        public void SetCode(string s) { EnsureInit(); if (input != null) input.SetTextWithoutNotify((s ?? "").ToUpperInvariant()); Refresh(); }

        /// <summary>Önizleme: kutucuklar seçiliymiş gibi görünsün.</summary>
        public bool previewFocused;

        void Refresh()
        {
            string s = Code;
            if (boxes == null) return;
            for (int i = 0; i < boxes.Length; i++) if (boxes[i] != null) boxes[i].text = i < s.Length ? s[i].ToString() : "";
        }

        protected override void Step(float dt)
        {
            if (marks == null) return;
            m_Blink += dt;
            bool focused = (input != null && input.isFocused) || previewFocused;
            int cur = Mathf.Min(Code.Length, length - 1);
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i] == null) continue;
                bool isCur = focused && i == cur && Code.Length < length;
                float a = isCur ? (Mathf.Repeat(m_Blink, 1f) < 0.6f ? 1f : 0.35f) : (i < Code.Length ? 0.85f : 0.4f);
                marks[i].color = UIColors.A(isCur ? UIColors.StampRed : UIColors.Ink, a);
            }
        }
    }
}
