// [UI/UX] Reusable DOTween open effect for a UIScreen: the screen slides in slightly from an offset (DOAnchorPos) while fading in (DOFade).
// Lives on the screen root. It moves the root (not the PaperPanel sheet, whose anchoredPosition PaperPanel writes every frame)
// and fades a CanvasGroup on the root (PaperPanel owns the sheet's own CanvasGroup alpha). Unscaled time.
// UIScreen.Open() calls Play(), UIScreen.Close() calls Complete() so the screen never stays offset or half-faded.
using DG.Tweening;
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class PanelSlideIn : MonoBehaviour
    {
        [Tooltip("RectTransform to slide (empty = this object)")] public RectTransform target;
        [Tooltip("CanvasGroup to fade in (empty = one on this object, added on demand)")] public CanvasGroup fadeGroup;
        [Tooltip("Start offset in pixels, relative to the resting position")] public Vector2 offset = new Vector2(70f, 0f);
        [Min(0.01f)] public float slideDuration = 0.3f;
        [Min(0.01f)] public float fadeDuration = 0.22f;
        public Ease slideEase = Ease.OutCubic;

        Vector2 m_BasePos;
        bool m_HasBase;

        RectTransform Target => target != null ? target : (RectTransform)transform;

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
            if (m_HasBase) return;
            m_BasePos = Target.anchoredPosition;
            m_HasBase = true;
        }

        /// <summary>Plays the slide + fade in from the start.</summary>
        public void Play()
        {
            if (!Application.isPlaying) return;
            Kill();
            CacheBase();
            var g = Group;
            g.alpha = 0f;
            g.DOFade(1f, fadeDuration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            var t = Target;
            t.anchoredPosition = m_BasePos + offset;
            t.DOAnchorPos(m_BasePos, slideDuration).SetEase(slideEase).SetUpdate(true).SetLink(gameObject);
        }

        [Tooltip("Close effect: duration (faster than opening)")] [Min(0.01f)] public float closeDuration = 0.14f;

        /// <summary>[UI/UX] Close effect: quick fade out while sliding back toward the offset (faster than opening).</summary>
        public void PlayOut()
        {
            if (!Application.isPlaying) return;
            Kill();
            CacheBase();
            Group.DOFade(0f, closeDuration).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
            Target.DOAnchorPos(m_BasePos + offset * 0.5f, closeDuration).SetEase(Ease.InCubic).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Stops the effect and snaps to the resting state (alpha 1, original position).</summary>
        public void Complete()
        {
            Kill();
            if (fadeGroup != null) fadeGroup.alpha = 1f;
            if (m_HasBase) Target.anchoredPosition = m_BasePos;
        }

        void Kill()
        {
            if (fadeGroup != null) fadeGroup.DOKill();
            Target.DOKill();
        }

        void OnDisable() { Complete(); }
        void OnDestroy() { Kill(); }
    }
}
