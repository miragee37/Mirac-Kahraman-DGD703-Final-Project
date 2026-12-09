using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class StayInflatedOnHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Header("Üstünde Durma (Şişik Kalma)")]
    [SerializeField] private float hoverScaleMultiplier = 1.12f;
    [SerializeField] private float hoverDuration = 0.15f;

    [Header("Tıklama Saydamlığı (Full Saydam Olmadan)")]
    [SerializeField][Range(0.2f, 1f)] private float clickedAlpha = 0.55f;
    [SerializeField] private float fadeBackDelay = 0.25f;
    [SerializeField] private float fadeDuration = 0.2f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector3 baseScale;
    private Tween scaleTween;
    private Tween alphaTween;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();
        baseScale = rectTransform.localScale;
        canvasGroup.alpha = 1f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        scaleTween?.Kill();
        scaleTween = rectTransform
            .DOScale(baseScale * hoverScaleMultiplier, hoverDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        scaleTween?.Kill();
        scaleTween = rectTransform
            .DOScale(baseScale, hoverDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        alphaTween?.Kill();
        canvasGroup.alpha = clickedAlpha;
        alphaTween = canvasGroup
            .DOFade(1f, fadeDuration)
            .SetDelay(fadeBackDelay)
            .SetUpdate(true);
    }

    private void OnDestroy()
    {
        scaleTween?.Kill();
        alphaTween?.Kill();
    }
}