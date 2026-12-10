// [UI/UX] Slow "breathing" title: endless DOScale Yoyo loop around the starting scale.
using DG.Tweening;
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class TitleBreathe : MonoBehaviour
    {
        [Tooltip("Peak scale relative to the starting scale")] public float scaleMultiplier = 1.045f;
        [Tooltip("Seconds for one inhale (half a cycle)")][Min(0.1f)] public float halfCycle = 2.2f;
        public Ease ease = Ease.InOutSine;
        [Tooltip("Start offset in seconds (desync several titles)")] public float delay;

        Vector3 m_BaseScale;
        bool m_HasBase;
        Tween m_Tween;

        void OnEnable()
        {
            if (!m_HasBase) { m_BaseScale = transform.localScale; m_HasBase = true; }
            transform.localScale = m_BaseScale;
            m_Tween = transform.DOScale(m_BaseScale * scaleMultiplier, halfCycle)
                .SetEase(ease).SetLoops(-1, LoopType.Yoyo).SetDelay(delay).SetUpdate(true).SetLink(gameObject);
        }

        void OnDisable()
        {
            m_Tween?.Kill();
            m_Tween = null;
            if (m_HasBase) transform.localScale = m_BaseScale;
        }
    }
}
