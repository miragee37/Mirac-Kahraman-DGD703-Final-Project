// [UI/UX] Studio splash ("MIRAGE STUDIO"): logo fades/scales in, loading bar fills (DOFillAmount) while MainMenu loads
// asynchronously, bar punches (DOPunchScale), then everything fades out and the menu scene is activated.
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Fener.UI
{
    public class SplashScreen : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Fades the whole splash out at the end")] public CanvasGroup screenGroup;
        public RectTransform logoGroup;
        public CanvasGroup logoCanvasGroup;
        public TMP_Text presentsText;
        public CanvasGroup loadingGroup;
        public RectTransform loadingBar;
        [Tooltip("Image Type = Filled, Horizontal")] public Image loadingFill;

        [Header("Flow")]
        public string nextScene = "MainMenu";
        [Min(0f)] public float startDelay = 0.3f;
        [Min(0.05f)] public float logoInDuration = 1.1f;
        [Min(0.05f)] public float fillDuration = 1.6f;
        [Min(0.05f)] public float punchDuration = 0.45f;
        [Min(0.05f)] public float holdAfterPunch = 0.35f;
        [Min(0.05f)] public float fadeOutDuration = 0.6f;

        IEnumerator Start()
        {
            DOTween.Init();
            Cursor.visible = false;
            if (screenGroup != null) screenGroup.alpha = 1f;
            if (logoCanvasGroup != null) logoCanvasGroup.alpha = 0f;
            if (logoGroup != null) logoGroup.localScale = Vector3.one * 0.82f;
            if (presentsText != null) presentsText.alpha = 0f;
            if (loadingGroup != null) loadingGroup.alpha = 0f;
            if (loadingFill != null) loadingFill.fillAmount = 0f;

            AsyncOperation op = null;
            if (Application.CanStreamedLevelBeLoaded(nextScene))
            {
                op = SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
                op.allowSceneActivation = false;
            }
            else Debug.LogError($"[SPLASH] '{nextScene}' is not in Build Settings.");

            // 1) logo in: fade + gentle scale (OutBack), then the small "presents" line and the bar
            var intro = DOTween.Sequence().SetLink(gameObject);
            intro.AppendInterval(startDelay);
            if (logoCanvasGroup != null) intro.Append(logoCanvasGroup.DOFade(1f, logoInDuration).SetEase(Ease.OutQuad));
            if (logoGroup != null) intro.Join(logoGroup.DOScale(1f, logoInDuration * 1.15f).SetEase(Ease.OutBack));
            if (presentsText != null) intro.Append(DOTween.To(() => presentsText.alpha, a => presentsText.alpha = a, 1f, 0.5f));
            if (loadingGroup != null) intro.Join(loadingGroup.DOFade(1f, 0.4f));
            yield return intro.WaitForCompletion();

            // 2) bar fills; it holds at 90% until the menu scene has finished loading in the background
            if (loadingFill != null)
            {
                yield return loadingFill.DOFillAmount(0.9f, fillDuration).SetEase(Ease.InOutCubic).SetLink(gameObject).WaitForCompletion();
                while (op != null && op.progress < 0.9f) yield return null;
                yield return loadingFill.DOFillAmount(1f, 0.25f).SetEase(Ease.OutQuad).SetLink(gameObject).WaitForCompletion();
            }
            else while (op != null && op.progress < 0.9f) yield return null;

            // 3) punch: the bar "pops" when full
            if (loadingBar != null)
                yield return loadingBar.DOPunchScale(new Vector3(0.12f, 0.35f, 0f), punchDuration, 8, 0.6f).SetLink(gameObject).WaitForCompletion();
            yield return new WaitForSeconds(holdAfterPunch);

            // 4) fade out, then activate MainMenu
            if (screenGroup != null)
            {
                var outro = DOTween.Sequence().SetLink(gameObject);
                outro.Append(screenGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad));
                if (logoGroup != null) outro.Join(logoGroup.DOScale(1.06f, fadeOutDuration).SetEase(Ease.InQuad));
                yield return outro.WaitForCompletion();
            }
            Cursor.visible = true;
            if (op != null) op.allowSceneActivation = true;
        }

        void OnDestroy()
        {
            DOTween.Kill(gameObject);
        }
    }
}
