// Onay kâğıdı: "Emin misin?" + Evet / Vazgeç pirinç butonları.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fener.UI
{
    public class ConfirmDialog : UIScreen
    {
        public Text question;
        public BrassButton yesButton;
        public BrassButton noButton;
        Action m_Yes;

        protected override void OnInit()
        {
            if (yesButton != null) yesButton.AddListener(() => { var a = m_Yes; m_Yes = null; Close(); a?.Invoke(); });
            if (noButton != null) noButton.AddListener(() => { m_Yes = null; Close(); });
        }

        public void Ask(string q, Action yes, string yesLabel = null)
        {
            EnsureInit();
            m_Yes = yes;
            if (question != null) question.text = q;
            if (yesButton != null) yesButton.SetLabel(yesLabel ?? UIStrings.Confirm);
            Open();
            transform.SetAsLastSibling();
        }
    }
}
