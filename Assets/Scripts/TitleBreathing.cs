using UnityEngine;
using DG.Tweening;

public class TitleBreathing : MonoBehaviour
{
    [Header("Nefes Alma Ayarları")]
    [SerializeField] private float targetScaleMultiplier = 1.06f;
    [SerializeField] private float duration = 1.2f;
    [SerializeField] private Ease easeType = Ease.InOutSine;

    private RectTransform rectTransform;
    private Vector3 initialScale;
    private Tween breathingTween;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        initialScale = rectTransform != null ? rectTransform.localScale : transform.localScale;
    }

    private void OnEnable()
    {
        StartBreathing();
    }

    private void OnDisable()
    {
        StopBreathing();
    }

    private void OnDestroy()
    {
        StopBreathing();
    }

    public void StartBreathing()
    {
        StopBreathing();

        Vector3 targetScale = initialScale * targetScaleMultiplier;

        if (rectTransform != null)
        {
            breathingTween = rectTransform
                .DOScale(targetScale, duration)
                .SetEase(easeType)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }
        else
        {
            breathingTween = transform
                .DOScale(targetScale, duration)
                .SetEase(easeType)
                .SetLoops(-1, LoopType.Yoyo)
                .SetUpdate(true);
        }
    }

    private void StopBreathing()
    {
        if (breathingTween != null && breathingTween.IsActive())
        {
            breathingTween.Kill();
            breathingTween = null;
        }

        if (rectTransform != null)
        {
            rectTransform.localScale = initialScale;
        }
        else
        {
            transform.localScale = initialScale;
        }
    }
}