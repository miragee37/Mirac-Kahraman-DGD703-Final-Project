// [UI/UX] Reusable DOTween open effect for a UIScreen: the panel scales in from ~0.85 (DOScale) while the screen fades in (DOFade).
// Lives on the screen root. Scale goes on the paper panel (PaperPanel never touches scale); the fade goes on a CanvasGroup on the
// screen root, because PaperPanel already drives the panel's own CanvasGroup alpha every frame. Unscaled time.
// UIScreen.Open() calls Play(), UIScreen.Close() calls Complete() so the screen is never left half-faded or half-scaled.
using DG.Tweening;
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class PanelPopIn : MonoBehaviour
    {
        [Tooltip("Transform to scale in (usually the PaperPanel sheet)")] public RectTransform target;
        [Tooltip("CanvasGroup to fade in (empty = one on this object, added on demand)")] public CanvasGroup fadeGroup;
        [Range(0.1f, 1f)] public float fromScale = 0.85f;
        [Min(0.01f)] public float scaleDuration = 0.32f;
        [Min(0.01f)] public float fadeDuration = 0.22f;
        public Ease scaleEase = Ease.OutBack;

        Vector3 m_BaseScale = Vector3.one;
        bool m_HasBase;

        CanvasGroup Group
        {
            get
            {
                if (fadeGroup == null && !TryGetComponent(out fadeGroup)) fadeGroup = gameObject.AddComponent<CanvasGroup>();
                return fadeGroup;
            }
        }

        void CacheBase()
        {
            if (m_HasBase || target == null) return;
            m_BaseScale = target.localScale;
            m_HasBase = true;
        }

        /// <summary>Plays the scale + fade in from the start.</summary>
        public void Play()
        {
            if (!Application.isPlaying) return;
            Kill();
            CacheBase();
            var g = Group;
            g.alpha = 0f;
            g.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            if (target != null)
            {
                target.localScale = m_BaseScale * fromScale;
                target.DOScale(m_BaseScale, scaleDuration).SetEase(scaleEase).SetUpdate(true).SetLink(gameObject);
            }
        }

        [Tooltip("Close effect: duration (faster than opening)")] [Min(0.01f)] public float closeDuration = 0.14f;

        /// <summary>[UI/UX] Close effect: quick shrink + fade out (faster than opening).</summary>
        public void PlayOut()
        {
            if (!Application.isPlaying) return;
            Kill();
            CacheBase();
            Group.DOFade(0f, closeDuration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
            if (target != null) target.DOScale(m_BaseScale * 0.9f, closeDuration).SetEase(Ease.InBack).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Stops the effect and snaps to the fully shown state (alpha 1, original scale).</summary>
        public void Complete()
        {
            Kill();
            if (fadeGroup != null) fadeGroup.alpha = 1f;
            if (m_HasBase && target != null) target.localScale = m_BaseScale;
        }

        void Kill()
        {
            if (fadeGroup != null) fadeGroup.DOKill();
            if (target != null) target.DOKill();
        }

        void OnDisable() { Complete(); }
        void OnDestroy() { Kill(); }
    }
}
