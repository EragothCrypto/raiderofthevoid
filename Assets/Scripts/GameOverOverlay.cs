using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Game Over overlay: shows title, score, kills. Animates timeScale down for dramatic effect. Button returns to Main Menu.
/// </summary>
public class GameOverOverlay : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text killsText;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameSceneName = "SampleScene";
    [SerializeField] private float timeScaleTransitionDuration = 1f;
    [SerializeField] private float targetTimeScale = 0.2f;
    [Tooltip("Seconds after overlay is shown before the game fully pauses (timeScale = 0).")]
    [SerializeField] private float pauseAfterSeconds = 2f;

    private static readonly Color NeonMagenta = new Color(1f, 0f, 1f);
    private static readonly Color NeonCyan = new Color(0f, 1f, 1f);

    private void Awake()
    {
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        if (retryButton != null)
            retryButton.onClick.AddListener(OnRetryClicked);
    }

    public void Show(int score, int kills, bool alphaPilotBonusApplied = false)
    {
        if (panel != null)
            panel.SetActive(true);

        if (titleText != null)
        {
            titleText.text = "GAME OVER";
            titleText.color = NeonMagenta;
        }
        if (scoreText != null)
        {
            scoreText.text = alphaPilotBonusApplied ? $"Score: {score:N0} (+20% Alpha Pilot Bonus)" : $"Score: {score:N0}";
            scoreText.color = NeonCyan;
        }
        if (killsText != null)
        {
            killsText.text = $"Enemies Killed: {kills}";
            killsText.color = NeonCyan;
        }

        StartCoroutine(TransitionTimeScale(1f, targetTimeScale, timeScaleTransitionDuration));
        StartCoroutine(PauseAfterDelay());
    }

    private IEnumerator PauseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(pauseAfterSeconds);
        Time.timeScale = 0f;
    }

    private void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnRetryClicked()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator TransitionTimeScale(float fromVal, float toVal, float duration)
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
}
