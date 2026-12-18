// [UI/UX course] DOTween entrance for the end-screen button row (Results / Fired / Season letters): after the stamp lands, each
// active button pops in one after another (staggered DOFade on its CanvasGroup + DOScale from fromScale with OutBack).
// Unscaled time (SetUpdate(true)) so it also plays while Time.timeScale = 0; SetLink(gameObject) kills it with the screen.
// Hover/press juice stays with BrassButton + ButtonPunch (BrassButton leaves the scale alone while a DOTween runs on it).
using DG.Tweening;
using UnityEngine;

namespace Fener.UI
{
    [DisallowMultipleComponent]
    public class EndButtonsIntro : MonoBehaviour
    {
        [Tooltip("Buttons in reveal order (inactive ones are skipped)")] public RectTransform[] items;
        [Min(0f)] public float startDelay = 0.12f;
        [Min(0f)] public float stagger = 0.11f;
        [Min(0.01f)] public float duration = 0.38f;
        [Range(0.1f, 1f)] public float fromScale = 0.55f;
        public Ease scaleEase = Ease.OutBack;

        static CanvasGroup Group(RectTransform t)
        {
            if (!t.TryGetComponent(out CanvasGroup g)) g = t.gameObject.AddComponent<CanvasGroup>();
            return g;
        }

        /// <summary>Plays the staggered pop-in for every active item.</summary>
        public void Play()
        {
            if (!Application.isPlaying || items == null) { Complete(); return; }
            int n = 0;
            foreach (var t in items)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                float delay = startDelay + stagger * n++;
                var g = Group(t);
                g.DOKill(); t.DOKill();
                g.alpha = 0f;
                g.DOFade(1f, duration * 0.7f).SetDelay(delay).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
                t.localScale = Vector3.one * fromScale;
                t.DOScale(Vector3.one, duration).SetDelay(delay).SetEase(scaleEase).SetUpdate(true).SetLink(gameObject);
            }
        }

        /// <summary>Snaps every item to the shown state (preview / skip).</summary>
        public void Complete()
        {
            if (items == null) return;
            foreach (var t in items)
            {
                if (t == null) continue;
                t.DOKill();
                if (t.TryGetComponent(out CanvasGroup g)) { g.DOKill(); g.alpha = 1f; }
                t.localScale = Vector3.one;
            }
        }

        void OnDisable() { Complete(); }
    }
}
