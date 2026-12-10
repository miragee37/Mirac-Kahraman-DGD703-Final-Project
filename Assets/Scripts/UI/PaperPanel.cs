// Kâğıt gibi gelen/giden panel: ekran dışından hafif dönerek kayar, yerine otururken azıcık sekip durur. Generic fade yok.
// Show()/Hide()/SetShown(anında). Tamamen gizlenince GameObject kapanır.
using System;
using UnityEngine;

namespace Fener.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class PaperPanel : UIWidget
    {
        [Tooltip("Gizliyken bulunduğu konum farkı (piksel, panelin yerine göre)")]
        public Vector2 hiddenOffset = new Vector2(0f, -1300f);
        [Tooltip("Gizliyken ek dönüş (derece)")]
        public float hiddenRotation = 9f;
        [Tooltip("Açılış süresi (sn)")]
        public float showDuration = 0.42f;
        [Tooltip("Kapanış süresi (sn)")]
        public float hideDuration = 0.26f;
        [Tooltip("Açılınca kâğıt hışırtısı çalsın")]
        public bool paperSound = true;
        [Tooltip("Başlangıçta gizli mi?")]
        public bool startHidden = true;

        RectTransform m_Rect;
        CanvasGroup m_Group;
        Vector2 m_ShownPos;
        float m_ShownRot;
        float m_T;          // 0 gizli .. 1 açık
        bool m_Target;
        bool m_Animating;

        public bool IsShown => m_Target;
        public bool IsFullyHidden => !m_Target && m_T <= 0f;
        public event Action OnHidden;
        public event Action OnShown;

        protected override void OnInit()
        {
            m_Rect = (RectTransform)transform;
            m_Group = GetComponent<CanvasGroup>();
            if (m_Group == null) m_Group = gameObject.AddComponent<CanvasGroup>();
            m_ShownPos = m_Rect.anchoredPosition;
            m_ShownRot = m_Rect.localEulerAngles.z;
            if (m_ShownRot > 180f) m_ShownRot -= 360f;
            if (startHidden) { m_Target = false; m_T = 0f; Apply(); if (Application.isPlaying) gameObject.SetActive(false); }
            else { m_Target = true; m_T = 1f; Apply(); }
        }

        /// <summary>Yerleşik (açık) konumu yeniden yakala (builder/düzen değişince).</summary>
        public void Recapture() { EnsureInit(); m_ShownPos = m_Rect.anchoredPosition; }

        public void Show()
        {
            EnsureInit();
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (m_Target && m_T >= 1f) return;
            m_Target = true; m_Animating = true;
            if (paperSound) UISound.Paper();
            m_Group.blocksRaycasts = true; m_Group.interactable = true;
        }

        public void Hide()
        {
            EnsureInit();
            if (!m_Target && m_T <= 0f) { if (gameObject.activeSelf && Application.isPlaying) gameObject.SetActive(false); return; }
            m_Target = false; m_Animating = true;
            m_Group.blocksRaycasts = false; m_Group.interactable = false;
        }

        public void Toggle() { if (m_Target) Hide(); else Show(); }

        public void SetShown(bool shown)
        {
            EnsureInit();
            m_Target = shown; m_T = shown ? 1f : 0f; m_Animating = false;
            if (shown && !gameObject.activeSelf) gameObject.SetActive(true);
            Apply();
            if (!shown && Application.isPlaying) gameObject.SetActive(false);
        }

        protected override void Step(float dt)
        {
            if (!m_Animating) return;
            float dur = m_Target ? showDuration : hideDuration;
            m_T = Mathf.MoveTowards(m_T, m_Target ? 1f : 0f, dt / Mathf.Max(0.01f, dur));
            Apply();
            if (m_Target && m_T >= 1f) { m_Animating = false; OnShown?.Invoke(); }
            if (!m_Target && m_T <= 0f)
            {
                m_Animating = false;
                OnHidden?.Invoke();
                if (Application.isPlaying) gameObject.SetActive(false);
            }
        }

        void Apply()
        {
            float e = m_Target ? UIUtil.EaseOutBack(m_T, 1.05f) : UIUtil.EaseOutCubic(m_T);
            m_Rect.anchoredPosition = Vector2.LerpUnclamped(m_ShownPos + hiddenOffset, m_ShownPos, e);
            m_Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(m_ShownRot + hiddenRotation, m_ShownRot, e));
            m_Group.alpha = Mathf.Clamp01(m_T * 6f);
            bool live = m_Target;
            m_Group.blocksRaycasts = live; m_Group.interactable = live;
        }
    }
}
