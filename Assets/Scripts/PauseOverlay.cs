using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>
/// Pause overlay: shows Resume and Main Menu. Lerps Time.timeScale for cinematic feel.
/// Set EventSystem to use Input System UI Input Module for D-pad/joystick when paused.
/// </summary>
public class PauseOverlay : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private float timeScaleLerpDuration = 0.2f;
    [SerializeField] private float resumeLerpDuration = 0.15f;

    public static bool IsVisible { get; private set; }

    private void Awake()
    {
        if (resumeButton != null)
            resumeButton.onClick.AddListener(OnResumeClicked);
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        if (panel != null)
            panel.SetActive(false);
        IsVisible = false;
    }

    public void Show()
    {
        if (panel != null)
            panel.SetActive(true);
        IsVisible = true;

        if (EventSystem.current != null && resumeButton != null)
            EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);

        StopAllCoroutines();
        StartCoroutine(LerpTimeScale(Time.timeScale, 0f, timeScaleLerpDuration));
    }

    public void Hide()
    {
        StopAllCoroutines();
        StartCoroutine(LerpTimeScaleAndHide(Time.timeScale, 1f, resumeLerpDuration));
    }

    private IEnumerator LerpTimeScale(float fromVal, float toVal, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(fromVal, toVal, elapsed / duration);
            yield return null;
        }
        Time.timeScale = toVal;
    }

    private IEnumerator LerpTimeScaleAndHide(float fromVal, float toVal, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(fromVal, toVal, elapsed / duration);
            yield return null;
        }
        Time.timeScale = toVal;
        if (panel != null)
            panel.SetActive(false);
        IsVisible = false;
    }

    private void OnResumeClicked()
    {
        Hide();
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        IsVisible = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
