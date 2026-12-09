using UnityEngine;

public class RectangleFillBar : MonoBehaviour
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private float targetWidth = 400f;
    [SerializeField] private float duration = 1.0f;

    private float elapsed;
    private float fixedHeight;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();

        if (rectTransform != null)
        {
            fixedHeight = rectTransform.sizeDelta.y;
            rectTransform.sizeDelta = new Vector2(0f, fixedHeight);
        }
    }

    private void Update()
    {
        if (rectTransform == null || duration <= 0f)
            return;

        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / duration);
        rectTransform.sizeDelta = new Vector2(targetWidth * progress, fixedHeight);
    }
}