using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class MainMenuEntrance : MonoBehaviour
{
    [Header("Sırayla Gelecek Butonlar (Play, Settings, Exit)")]
    [SerializeField] private List<Button> buttonsInOrder = new List<Button>();

    [Header("Giriş Zamanlaması")]
    [SerializeField] private float startDelay = 0.25f;
    [SerializeField] private float itemDuration = 0.35f;
    [SerializeField] private float staggerDelay = 0.14f;
    [SerializeField] private float slideOffsetY = -40f;

    private readonly List<Vector3> targetScales = new List<Vector3>();
    private readonly List<Vector2> targetPositions = new List<Vector2>();
    private readonly List<CanvasGroup> buttonGroups = new List<CanvasGroup>();
    private Sequence entranceSequence;

    private void Awake()
    {
        foreach (Button btn in buttonsInOrder)
        {
            if (btn == null)
            {
                targetScales.Add(Vector3.one);
                targetPositions.Add(Vector2.zero);
                buttonGroups.Add(null);
                continue;
            }

            RectTransform rt = btn.GetComponent<RectTransform>();
            targetScales.Add(rt.localScale == Vector3.zero ? Vector3.one : rt.localScale);
            targetPositions.Add(rt.anchoredPosition);

            CanvasGroup cg = btn.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = btn.gameObject.AddComponent<CanvasGroup>();
            }
            buttonGroups.Add(cg);
        }
    }

    private void OnEnable()
    {
        PrepareButtonsHidden();
        PlayEntranceSequence();
    }

    private void OnDisable()
    {
        entranceSequence?.Kill();
    }

    private void OnDestroy()
    {
        entranceSequence?.Kill();
    }

    private void PrepareButtonsHidden()
    {
        for (int i = 0; i < buttonsInOrder.Count; i++)
        {
            Button btn = buttonsInOrder[i];
            if (btn == null) continue;

            btn.interactable = false;
            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.localScale = targetScales[i] * 0.6f;
            rt.anchoredPosition = targetPositions[i] + new Vector2(0f, slideOffsetY);

            if (buttonGroups[i] != null)
            {
                buttonGroups[i].alpha = 0f;
            }
        }
    }

    private void PlayEntranceSequence()
    {
        entranceSequence?.Kill();
        entranceSequence = DOTween.Sequence().SetUpdate(true);

        if (startDelay > 0f)
        {
            entranceSequence.AppendInterval(startDelay);
        }

        for (int i = 0; i < buttonsInOrder.Count; i++)
        {
            Button btn = buttonsInOrder[i];
            if (btn == null) continue;

            RectTransform rt = btn.GetComponent<RectTransform>();
            Vector3 finalScale = targetScales[i];
            Vector2 finalPos = targetPositions[i];
            CanvasGroup cg = buttonGroups[i];
            float insertTime = startDelay + (i * staggerDelay);

            if (cg != null)
            {
                entranceSequence.Insert(insertTime, cg.DOFade(1f, itemDuration * 0.75f).SetEase(Ease.OutQuad));
            }

            entranceSequence.Insert(insertTime, rt.DOScale(finalScale, itemDuration).SetEase(Ease.OutBack));
            entranceSequence.Insert(insertTime, rt.DOAnchorPos(finalPos, itemDuration).SetEase(Ease.OutCubic));
            entranceSequence.InsertCallback(insertTime + (itemDuration * 0.5f), () =>
            {
                if (btn != null) btn.interactable = true;
            });
        }
    }
}