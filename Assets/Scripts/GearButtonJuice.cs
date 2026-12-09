using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

[RequireComponent(typeof(Button))]
[RequireComponent(typeof(CanvasGroup))]
public class GearButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Hover Şişme")]
    [SerializeField] private float hoverScaleMultiplier = 1.14f;
    [SerializeField] private float hoverDuration = 0.15f;

    [Header("Tıklama: Önce Saydamlaş, Ardından 45° Dön")]
    [SerializeField][Range(0.1f, 1f)] private float clickFadeAlpha = 0.65f;
    [SerializeField] private float fadeDuration = 0.1f;
    [SerializeField] private float clickSpinAngle = 45f;
    [SerializeField] private float spinDuration = 0.25f;
    [SerializeField] private bool clockwise = true;
    [SerializeField] private Ease spinEase = Ease.OutBack;

    private Button button;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector3 baseScale;
    private bool isHovered;

    private Tween scaleTween;
    private Sequence clickSequence;

    private void Awake()
    {
        button = GetComponent<Button>();
        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();

        baseScale = rectTransform.localScale;
        if (baseScale == Vector3.zero)
        {
            baseScale = Vector3.one;
        }

        button.onClick.AddListener(OnButtonClicked);
    }

    private void OnEnable()
    {
        isHovered = false;
        ResetVisualState();
    }

    private void OnDisable()
    {
        KillAllTweens();
        isHovered = false;
        ResetVisualState();
    }

    private void OnDestroy()
    {
        KillAllTweens();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        scaleTween?.Kill();

        scaleTween = rectTransform
            .DOScale(baseScale * hoverScaleMultiplier, hoverDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        scaleTween?.Kill();

        scaleTween = rectTransform
            .DOScale(baseScale, hoverDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true);
    }

    private void OnButtonClicked()
    {
        if (rectTransform == null || canvasGroup == null)
        {
            return;
        }

        clickSequence?.Kill();

        float targetScaleMultiplier = isHovered ? hoverScaleMultiplier : 1f;
        rectTransform.localScale = baseScale * targetScaleMultiplier;
        canvasGroup.alpha = 1f;

        float deltaZ = clockwise ? -Mathf.Abs(clickSpinAngle) : Mathf.Abs(clickSpinAngle);

        clickSequence = DOTween.Sequence().SetUpdate(true);

        // 1. Adım: Ufak saydamlaşma
        clickSequence.Append(
            canvasGroup.DOFade(clickFadeAlpha, fadeDuration).SetEase(Ease.OutQuad)
        );

        // 2. Adım: Ardından 45 derece dönüş + saydamlığın geri gelmesi
        clickSequence.Append(
            rectTransform.DOLocalRotate(new Vector3(0f, 0f, deltaZ), spinDuration, RotateMode.LocalAxisAdd)
                .SetEase(spinEase)
        );
        clickSequence.Join(
            canvasGroup.DOFade(1f, spinDuration).SetEase(Ease.OutQuad)
        );
    }

    private void ResetVisualState()
    {
        if (rectTransform != null)
        {
            rectTransform.localScale = baseScale;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }
    }

    private void KillAllTweens()
    {
        scaleTween?.Kill();
        clickSequence?.Kill();
    }
}