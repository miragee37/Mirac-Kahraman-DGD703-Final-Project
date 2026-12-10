// [UI/UX] Reusable DOTween button juice: punch scale on click (DOPunchScale) + optional hover scale.
// Works on any UI element; if a Button is present the punch also fires on keyboard/gamepad Submit.
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class ButtonPunch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [Tooltip("Transform to animate (empty = this object)")] public Transform target;
        [Header("Click punch")]
        public Vector3 punch = new Vector3(0.16f, 0.16f, 0f);
        [Min(0.01f)] public float punchDuration = 0.32f;
        public int vibrato = 8;
        [Range(0f, 1f)] public float elasticity = 0.7f;
        [Header("Hover")]
        public bool hoverScale = true;
        public float hoverMultiplier = 1.05f;
        [Min(0.01f)] public float hoverDuration = 0.14f;

        Button m_Button;
        Vector3 m_BaseScale = Vector3.one;
        bool m_HasBase, m_Hover;

        Transform Target => target != null ? target : transform;

        void Awake()
        {
            CacheBase();
            m_Button = GetComponent<Button>();
            if (m_Button != null) m_Button.onClick.AddListener(Punch);
        }

        void OnDestroy()
        {
            if (m_Button != null) m_Button.onClick.RemoveListener(Punch);
            Target.DOKill();
        }

        void OnDisable()
        {
            m_Hover = false;
            Target.DOKill();
            if (m_HasBase) Target.localScale = m_BaseScale;
        }

        void CacheBase()
        {
            if (m_HasBase) return;
            m_BaseScale = Target.localScale;
            m_HasBase = true;
        }

        bool Interactable => m_Button == null || m_Button.IsInteractable();

        Vector3 RestScale => m_Hover && hoverScale ? m_BaseScale * hoverMultiplier : m_BaseScale;

        /// <summary>Punches the target scale (also callable from code / UnityEvents).</summary>
        public void Punch()
        {
            CacheBase();
            var t = Target;
            t.DOKill();
            t.localScale = RestScale;
            t.DOPunchScale(punch, punchDuration, vibrato, elasticity).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerClick(PointerEventData e)
        {
            // With a Button the punch comes from onClick (handles Submit too); without one, react to the click itself.
            if (m_Button == null && e.button == PointerEventData.InputButton.Left) Punch();
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!hoverScale || !Interactable) return;
            CacheBase();
            m_Hover = true;
            if (DOTween.IsTweening(Target)) Target.DOKill();
            Target.DOScale(m_BaseScale * hoverMultiplier, hoverDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!hoverScale) return;
            CacheBase();
            m_Hover = false;
            Target.DOKill();
            Target.DOScale(m_BaseScale, hoverDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }
    }
}
