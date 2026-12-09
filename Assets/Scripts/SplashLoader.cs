using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SplashLoader : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "MainMenu";
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private float minimumSplashDuration = 1.0f;

    private void Start()
    {
        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = 0f;
        }

        UpdateProgressUI(0f);
        StartCoroutine(LoadTargetSceneAsync());
    }

    private IEnumerator LoadTargetSceneAsync()
    {
        float elapsed = 0f;
        AsyncOperation operation = SceneManager.LoadSceneAsync(targetSceneName);
        operation.allowSceneActivation = false;

        while (!operation.isDone)
        {
            elapsed += Time.deltaTime;
            float realProgress = Mathf.Clamp01(operation.progress / 0.9f);
            float timeProgress = minimumSplashDuration > 0f
                ? Mathf.Clamp01(elapsed / minimumSplashDuration)
                : 1f;

            float displayProgress = Mathf.Min(realProgress, timeProgress);
            UpdateProgressUI(displayProgress);

            if (realProgress >= 1f && timeProgress >= 1f)
            {
                UpdateProgressUI(1f);
                yield return new WaitForSeconds(0.15f);
                operation.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void UpdateProgressUI(float value)
    {
        if (progressSlider != null)
            progressSlider.value = value;

        if (progressText != null)
            progressText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}