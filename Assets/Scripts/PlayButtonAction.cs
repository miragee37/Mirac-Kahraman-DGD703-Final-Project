using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

[RequireComponent(typeof(Button))]
public class PlayButtonAction : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "Lobby";
    [SerializeField] private float punchStrength = 0.16f;
    [SerializeField] private float punchDuration = 0.22f;

    private Button button;
    private RectTransform rectTransform;
    private Vector3 initialScale;
    private bool isClicked;

    private void Awake()
    {
        button = GetComponent<Button>();
        rectTransform = transform as RectTransform;
        initialScale = rectTransform.localScale.sqrMagnitude < 0.0001f ? Vector3.one : rectTransform.localScale;
        button.onClick.AddListener(OnPlayClicked);
    }

    private void OnPlayClicked()
    {
        if (isClicked) return;
        isClicked = true;
        button.interactable = false;

        rectTransform.DOKill();
        rectTransform.localScale = initialScale;

        rectTransform
            .DOPunchScale(Vector3.one * punchStrength, punchDuration, vibrato: 8, elasticity: 0.8f)
            .SetUpdate(true)
            .OnComplete(() => SceneManager.LoadScene(gameSceneName));
    }

    private void OnDestroy()
    {
        rectTransform.DOKill();
    }
}