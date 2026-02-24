using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Main menu: Play, Settings, Leaderboard, Quit. Shows high score and version.
/// Wire up buttons and panels in the Inspector.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameSceneName = "SampleScene";
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [Tooltip("If settingsPanel is not assigned, Settings button loads this scene instead. Add to Build Settings.")]
    [SerializeField] private string settingsSceneName = "SettingsMenu";

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button leaderboardButton;
    [SerializeField] private Button shipsButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button alphaPilotMintButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button backToMenuButton;

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject leaderboardPanel;
    [SerializeField] private ShipSelectPanel shipSelectPanel;
    [SerializeField] private ControlsPanel controlsPanel;

    [Header("UI References")]
    [SerializeField] private TMP_Text highScoreText;
    [SerializeField] private TMP_Text totalScoreText;
    [SerializeField] private TMP_Text alphaPilotMintStatusText;
    [SerializeField] private TMP_Text versionText;

    [Header("Settings")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text controlsText;
    [SerializeField] private Button settingsBackButton;

    [Header("Leaderboard")]
    [SerializeField] private TMP_Text leaderboardText;
    [SerializeField] private Button leaderboardBackButton;

    private const string VolumeKey = "RaiderOfTheVoid_Volume";

    private void Awake()
    {
        if (playButton != null) playButton.onClick.AddListener(OnPlay);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnOpenSettings);
        if (leaderboardButton != null) leaderboardButton.onClick.AddListener(OnOpenLeaderboard);
        if (shipsButton != null) shipsButton.onClick.AddListener(OnOpenShipSelect);
        if (controlsButton != null) controlsButton.onClick.AddListener(OnOpenControls);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
        if (backToMenuButton != null) backToMenuButton.onClick.AddListener(OnBackToMainMenu);
        if (alphaPilotMintButton != null) alphaPilotMintButton.onClick.AddListener(OnAlphaPilotMint);
        if (settingsBackButton != null) settingsBackButton.onClick.AddListener(OnCloseSettings);
        if (leaderboardBackButton != null) leaderboardBackButton.onClick.AddListener(OnCloseLeaderboard);
    }

    private void Start()
    {
        RefreshHighScore();
        if (versionText != null)
            versionText.text = $"v{Application.version}";
        ShowMain();
        LoadVolume();
        var alphaService = AlphaPilotMintService.Instance;
        if (alphaService != null)
        {
            if (!alphaService.IsCheckComplete)
                alphaService.CheckOwnershipAsync();
            alphaService.OnAlphaPilotCheckComplete += RefreshAlphaPilotUI;
            alphaService.OnMintComplete += OnAlphaPilotMintComplete;
        }
        RefreshAlphaPilotUI();
    }

    private void OnDestroy()
    {
        if (AlphaPilotMintService.Instance != null)
        {
            AlphaPilotMintService.Instance.OnAlphaPilotCheckComplete -= RefreshAlphaPilotUI;
            AlphaPilotMintService.Instance.OnMintComplete -= OnAlphaPilotMintComplete;
        }
    }

    private void RefreshHighScore()
    {
        int totalScore = GameManager.GetTotalScore();
        int highScore = GameManager.GetHighScore();
        string combined = $"Total Score: {totalScore:N0} | Best Session: {highScore:N0}";
        if (highScoreText != null)
            highScoreText.text = combined;
        if (totalScoreText != null)
            totalScoreText.text = $"Total Score: {totalScore:N0}";
    }

    private void LoadVolume()
    {
        float vol = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = vol;
        if (volumeSlider != null)
        {
            volumeSlider.value = vol;
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }
    }

    private void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        PlayerPrefs.Save();
    }

    private void OnPlay()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    private void OnOpenSettings()
    {
        if (settingsPanel == null)
        {
            if (!string.IsNullOrEmpty(settingsSceneName))
                SceneManager.LoadScene(settingsSceneName);
            return;
        }
        settingsPanel.SetActive(true);
        if (mainPanel != null) mainPanel.SetActive(false);
        if (controlsText != null && string.IsNullOrEmpty(controlsText.text))
            controlsText.text = "MOVEMENT: Left Stick / D-Pad\nAIM: Right Stick\nSHOOT: Right Trigger\nDASH: Left Trigger";
    }

    private void OnCloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
        RefreshHighScore();
    }

    private void OnOpenLeaderboard()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(true);
        if (mainPanel != null) mainPanel.SetActive(false);
        RefreshLeaderboard();
    }

    private void OnCloseLeaderboard()
    {
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (mainPanel != null) mainPanel.SetActive(true);
        RefreshHighScore();
    }

    private void OnOpenShipSelect()
    {
        if (shipSelectPanel != null)
        {
            shipSelectPanel.Show();
            if (mainPanel != null) mainPanel.SetActive(false);
        }
    }

    private void OnOpenControls()
    {
        if (controlsPanel != null)
        {
            controlsPanel.Show();
            if (mainPanel != null) mainPanel.SetActive(false);
        }
    }

    private void RefreshAlphaPilotUI()
    {
        var service = AlphaPilotMintService.Instance;
        if (alphaPilotMintButton == null && alphaPilotMintStatusText == null) return;

        if (service != null && service.CachedHasAlphaPilot)
        {
            if (alphaPilotMintButton != null) { alphaPilotMintButton.gameObject.SetActive(true); alphaPilotMintButton.interactable = false; }
            if (alphaPilotMintStatusText != null) alphaPilotMintStatusText.text = "Alpha Pilot Owned";
        }
        else if (GameManager.IsAlphaPilotEligible())
        {
            if (alphaPilotMintButton != null) { alphaPilotMintButton.gameObject.SetActive(true); alphaPilotMintButton.interactable = !service.IsMinting; }
            if (alphaPilotMintStatusText != null) alphaPilotMintStatusText.text = service != null && service.IsMinting ? "Minting..." : "Mint Alpha Pilot";
        }
        else
        {
            int games = GameManager.GetGamesPlayed();
            int total = GameManager.GetTotalScore();
            if (alphaPilotMintButton != null) { alphaPilotMintButton.gameObject.SetActive(true); alphaPilotMintButton.interactable = false; }
            if (alphaPilotMintStatusText != null) alphaPilotMintStatusText.text = $"Play {Mathf.Max(0, 5 - games)} more games, {Mathf.Max(0, 5000 - total):N0} more pts to unlock";
        }
    }

    private void OnAlphaPilotMint()
    {
        if (AlphaPilotMintService.Instance != null && !AlphaPilotMintService.Instance.IsMinting)
            AlphaPilotMintService.Instance.MintAsync();
    }

    private void OnAlphaPilotMintComplete(bool success, string message)
    {
        RefreshAlphaPilotUI();
        RefreshHighScore();
    }

    private void RefreshLeaderboard()
    {
        if (leaderboardText == null) return;
        int[] board = GameManager.GetLeaderboard();
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < board.Length; i++)
            sb.AppendLine($"{i + 1}. {board[i]}");
        leaderboardText.text = sb.Length > 0 ? sb.ToString() : "No scores yet.";
    }

    private void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnBackToMainMenu()
    {
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void ShowMain()
    {
        if (mainPanel != null) mainPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (leaderboardPanel != null) leaderboardPanel.SetActive(false);
        if (shipSelectPanel != null) shipSelectPanel.Hide();
        if (controlsPanel != null) controlsPanel.Hide();
    }
}
