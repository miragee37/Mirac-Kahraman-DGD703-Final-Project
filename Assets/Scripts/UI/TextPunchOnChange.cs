// [UI/UX] Reusable DOTween pop for a HUD number: DOPunchScale when the reported value goes UP.
// Put it on a wrapper above the text when the text's own localScale is already driven by code every frame
// (QuotaSlipView's count-up wobble writes mainLine.localScale), so the two scale animations multiply instead of overwriting.
// Feed it with Report(value, channel); a new channel (e.g. night quota -> hub money) only resets the baseline. Unscaled time.
using DG.Tweening;
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class TextPunchOnChange : MonoBehaviour
    {
        [Tooltip("Transform to punch (empty = this object)")] public Transform target;
        public Vector3 punch = new Vector3(0.22f, 0.22f, 0f);
        [Min(0.01f)] public float duration = 0.35f;
        public int vibrato = 7;
        [Range(0f, 1f)] public float elasticity = 0.6f;

        int m_Last, m_Channel;
        bool m_HasValue;
        Vector3 m_BaseScale = Vector3.one;
        bool m_HasBase;

        Transform Target => target != null ? target : transform;

        /// <summary>Reports the current value; punches when it is higher than the last reported value on the same channel.</summary>
        public void Report(int value, int channel = 0)
        {
            bool up = m_HasValue && channel == m_Channel && value > m_Last;
            m_Last = value; m_Channel = channel; m_HasValue = true;
            if (up) Punch();
        }

        /// <summary>Sets the baseline without punching (e.g. initial network sync).</summary>
        public void ResetBaseline(int value, int channel = 0)
        {
            m_Last = value; m_Channel = channel; m_HasValue = true;
        }

        public void Punch()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            var t = Target;
            if (!m_HasBase) { m_BaseScale = t.localScale; m_HasBase = true; }
            t.DOKill();
            t.localScale = m_BaseScale;
            t.DOPunchScale(punch, duration, vibrato, elasticity).SetUpdate(true).SetLink(gameObject);
        }

        void OnDisable()
        {
            Target.DOKill();
            if (m_HasBase) Target.localScale = m_BaseScale;
        }

        void OnDestroy() { Target.DOKill(); }
    }
}
