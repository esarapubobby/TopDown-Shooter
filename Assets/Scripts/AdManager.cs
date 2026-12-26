using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AdManager : MonoBehaviour
{
    public static AdManager Instance;

    private static int RetryCount = 0;

    private Action onAdSuccess;
    private Action onAdFail;
    private bool waitingForAd = false;   // we requested an ad
    private bool adWasShown = false;     // SDK actually paused for it

    private bool isPaused = false;
    private float prevTimeScale = 1f;
    private bool panelOpenedBySdk = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void OnEnable()
    {
        GameMonetize.OnPauseGame += PauseGame;
        GameMonetize.OnResumeGame += ResumeGame;
    }

    void OnDisable()
    {
        GameMonetize.OnPauseGame -= PauseGame;
        GameMonetize.OnResumeGame -= ResumeGame;
    }

    // SDK fires this when an ad starts (or from the Verify popup button)
    void PauseGame()
    {
        if (waitingForAd) adWasShown = true;

        if (!isPaused)
        {
            isPaused = true;
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        // Open the settings panel only for pauses we did NOT request
        // (so it doesn't appear on top of our own Continue/Retry ad)
        if (!waitingForAd)
        {
            UiManager ui = FindAnyObjectByType<UiManager>();
            if (ui != null && !ui.settingsPanel.activeSelf)
            {
                ui.settingsPanel.SetActive(true);
                panelOpenedBySdk = true;
            }
        }
    }

    // SDK fires this after a finished ad AND after a failed ad
    void ResumeGame()
    {
        if (isPaused)
        {
            isPaused = false;
            Time.timeScale = prevTimeScale;
            AudioListener.pause = false;
        }

        if (panelOpenedBySdk)
        {
            panelOpenedBySdk = false;
            UiManager ui = FindAnyObjectByType<UiManager>();
            if (ui != null) ui.settingsPanel.SetActive(false);
        }

        if (waitingForAd)
        {
            waitingForAd = false;

            Action success = onAdSuccess;
            Action fail = onAdFail;
            bool shown = adWasShown;

            onAdSuccess = null;
            onAdFail = null;
            adWasShown = false;

            if (shown) success?.Invoke();
            else fail?.Invoke();
        }
    }

    // ---- Same function names as your old script ----

    // Banners are not used on the web version
    public void LoadBanner() { }
    public void ShowBanner() { }
    public void HideBanner() { }

    // Ad every 4th retry. If the ad fails, still reload the scene.
    public void ShowRetryAd()
    {
        RetryCount++;

        if (RetryCount % 4 == 0)
        {
            RequestAd(
                () => SceneManager.LoadScene(0),
                () => SceneManager.LoadScene(0));
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    // Continue button: reward ONLY if the ad really played
    public void ShowRewardedAd(Action onReward)
    {
        RequestAd(
            onReward,
            () =>
            {
                UiManager ui = FindAnyObjectByType<UiManager>();
                if (ui != null) ui.ShowNoInternetMessage();   // already in your UiManager
            });
    }

    void RequestAd(Action success, Action fail)
    {
#if UNITY_EDITOR
        success?.Invoke();   // ads don't run in the editor
#else
        onAdSuccess = success;
        onAdFail = fail;
        adWasShown = false;
        waitingForAd = true;
        GameMonetize.Instance.ShowAd();
#endif
    }
}