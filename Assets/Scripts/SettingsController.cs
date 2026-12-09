using UnityEngine;
using DG.Tweening;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SettingsController : MonoBehaviour
{
    [Header("Paneller & Başlıklar")]
    public GameObject settingsMenu;
    public GameObject mainScreen;    // MainMenuGroup veya ana menü kapsayıcısı
    public GameObject gameTitle;     // CANDY PARKOUR başlık/logo objesi
    public GameObject settingsTitle; // SETTINGS başlık görseli objesi

    [Header("Başlık Animasyon Ayarı")]
    [SerializeField] private float titleAnimDuration = 0.22f;

    private Vector3 gameTitleBaseScale;
    private Vector3 settingsTitleBaseScale;
    private bool isSettingsOpen;

    private void Awake()
    {
        if (gameTitle != null)
        {
            gameTitleBaseScale = gameTitle.transform.localScale.sqrMagnitude < 0.0001f
                ? Vector3.one
                : gameTitle.transform.localScale;
        }

        if (settingsTitle != null)
        {
            settingsTitleBaseScale = settingsTitle.transform.localScale.sqrMagnitude < 0.0001f
                ? Vector3.one
                : settingsTitle.transform.localScale;
        }

        if (settingsMenu != null)
        {
            isSettingsOpen = settingsMenu.activeSelf;
        }

        Debug.Log($"[SettingsController] Awake on '{gameObject.name}' (activeInHierarchy={gameObject.activeInHierarchy}) | settingsMenu={(settingsMenu != null ? settingsMenu.name : "NULL")} | isSettingsOpen={isSettingsOpen}");
    }

    private void Update()
    {
        bool legacyEsc = false;
#if ENABLE_LEGACY_INPUT_MANAGER
        legacyEsc = Input.GetKeyDown(KeyCode.Escape);
#endif

        bool newInputEsc = false;
#if ENABLE_INPUT_SYSTEM
        newInputEsc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#endif

        if (legacyEsc || newInputEsc)
        {
            bool menuActive = settingsMenu != null ? settingsMenu.activeSelf : isSettingsOpen;
            Debug.Log($"[SettingsController] ESC basıldı! (legacy={legacyEsc}, newInput={newInputEsc}) | isSettingsOpen={isSettingsOpen} | settingsMenu.activeSelf={settingsMenu?.activeSelf} | menuActive={menuActive}");

            if (menuActive)
            {
                CloseSettings();
            }
            else
            {
                Debug.LogWarning("[SettingsController] ESC yakalandı ama menuActive FALSE olduğu için CloseSettings() çağrılmadı!");
            }
        }
    }

    public void OpenSettings()
    {
        Debug.Log($"[SettingsController] OpenSettings() çağrıldı. Önceki isSettingsOpen={isSettingsOpen}, settingsMenu.activeSelf={settingsMenu?.activeSelf}");

        if (isSettingsOpen && settingsMenu != null && settingsMenu.activeSelf)
        {
            Debug.LogWarning("[SettingsController] OpenSettings() erken çıktı çünkü ayarlar zaten açık görünüyor.");
            return;
        }

        isSettingsOpen = true;

        if (settingsMenu != null)
            settingsMenu.SetActive(true);
        else
            Debug.LogError("[SettingsController] settingsMenu NULL! Inspector'da bağlanmamış.");

        if (mainScreen != null)
            mainScreen.SetActive(false);

        HideTitle(gameTitle, restartBreathingOnShow: false);
        ShowTitle(settingsTitle, settingsTitleBaseScale, restartBreathing: false);

        Debug.Log($"[SettingsController] OpenSettings() bitti -> isSettingsOpen={isSettingsOpen}, settingsMenu.activeSelf={settingsMenu?.activeSelf}");
    }

    public void CloseSettings()
    {
        Debug.Log($"[SettingsController] CloseSettings() çağrıldı. isSettingsOpen={isSettingsOpen}, settingsMenu.activeSelf={settingsMenu?.activeSelf}");

        if (!isSettingsOpen && (settingsMenu == null || !settingsMenu.activeSelf))
        {
            Debug.LogWarning("[SettingsController] CloseSettings() erken çıktı çünkü ayarlar kapalı görünüyor.");
            return;
        }

        isSettingsOpen = false;

        if (settingsMenu != null)
            settingsMenu.SetActive(false);

        if (mainScreen != null)
            mainScreen.SetActive(true);

        HideTitle(settingsTitle, restartBreathingOnShow: false);
        ShowTitle(gameTitle, gameTitleBaseScale, restartBreathing: true);

        Debug.Log("[SettingsController] CloseSettings() bitti, ana menüye dönüldü.");
    }

    private void HideTitle(GameObject target, bool restartBreathingOnShow)
    {
        if (target == null) return;

        Transform t = target.transform;
        t.DOKill(complete: false);

        if (!target.activeSelf)
        {
            t.localScale = Vector3.zero;
            return;
        }

        GameObject expectedTarget = target;
        t.DOScale(Vector3.zero, titleAnimDuration)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (expectedTarget != null && expectedTarget.transform.localScale.sqrMagnitude < 0.0001f)
                {
                    expectedTarget.SetActive(false);
                }
            });
    }

    private void ShowTitle(GameObject target, Vector3 baseScale, bool restartBreathing)
    {
        if (target == null) return;

        Transform t = target.transform;
        t.DOKill(complete: false);
        target.SetActive(true);
        t.localScale = Vector3.zero;

        t.DOScale(baseScale, titleAnimDuration)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (!restartBreathing || target == null || !target.activeSelf) return;

                TitleBreathing breathing = target.GetComponent<TitleBreathing>();
                if (breathing != null)
                {
                    breathing.enabled = false;
                    breathing.enabled = true;
                }
            });
    }
}