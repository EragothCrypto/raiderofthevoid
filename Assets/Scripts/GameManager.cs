using UnityEngine;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private const string HighScoreKey = "RaiderOfTheVoid_HighScore";
    private const string TotalScoreKey = "RaiderOfTheVoid_TotalScore";
    private const string LeaderboardKey = "RaiderOfTheVoid_Leaderboard";
    private const string GamesPlayedKey = "RaiderOfTheVoid_GamesPlayed";
    private const int LeaderboardSize = 5;

    public int Score { get; private set; }
    public int HighScore { get; private set; }
    public int Kills { get; private set; }

    [Header("Score UI")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private GameOverOverlay gameOverOverlay;

    [Header("Combo")]
    [SerializeField] private float comboWindowSeconds = 2f;
    [SerializeField] private int killBasePoints = 100;
    [Tooltip("Max combo multiplier (e.g. 5 = up to 5x points).")]
    [SerializeField] private int maxComboMultiplier = 5;

    [Header("Combo UI")]
    [SerializeField] private TMP_Text comboText;

    private float _lastKillTime = -999f;
    private int _comboCount;
    private bool _sessionCounted;
    private bool _isGameOver;

    public bool IsGameOver => _isGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);

        if (BulletPoolManager.Instance == null)
        {
            var go = new GameObject("BulletPoolManager");
            go.AddComponent<BulletPoolManager>();
        }
        if (EnemyPoolManager.Instance == null)
        {
            var go = new GameObject("EnemyPoolManager");
            go.AddComponent<EnemyPoolManager>();
        }
        if (AlphaPilotMintService.Instance == null)
        {
            var go = new GameObject("AlphaPilotMintService");
            go.AddComponent<AlphaPilotMintService>();
            AlphaPilotMintService.Instance.CheckOwnershipAsync();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        RefreshScoreUI();
        RefreshComboUI();
    }

    /// <summary>
    /// Call when an enemy is killed. Applies combo: 1 kill = 1x, 2 = 2x, 3 = 3x, etc., capped at maxComboMultiplier.
    /// </summary>
    public void AddKillScore()
    {
        Kills++;
        bool inWindow = (Time.time - _lastKillTime) <= comboWindowSeconds;
        _comboCount = inWindow ? _comboCount + 1 : 1;
        int mult = Mathf.Min(_comboCount, maxComboMultiplier);
        int points = killBasePoints * mult;
        _lastKillTime = Time.time;
        AddScore(points);
        RefreshComboUI();
    }

    public void AddScore(int amount)
    {
        Score += amount;
        if (Score > HighScore)
        {
            HighScore = Score;
            PlayerPrefs.SetInt(HighScoreKey, HighScore);
            PlayerPrefs.Save();
        }
        RefreshScoreUI();
    }

    /// <summary>Call when the player dies to ensure final score is saved as high score if applicable.</summary>
    public void OnGameOver()
    {
        _isGameOver = true;
        int finalScore = (AlphaPilotMintService.Instance != null && AlphaPilotMintService.Instance.CachedHasAlphaPilot)
            ? Mathf.RoundToInt(Score * 1.2f)
            : Score;
        if (!_sessionCounted && Score > 0)
        {
            int total = PlayerPrefs.GetInt(TotalScoreKey, 0) + finalScore;
            PlayerPrefs.SetInt(TotalScoreKey, total);
            int games = PlayerPrefs.GetInt(GamesPlayedKey, 0) + 1;
            PlayerPrefs.SetInt(GamesPlayedKey, games);
            PlayerPrefs.Save(); // Flush immediately so TotalScore survives reboot/crash
            _sessionCounted = true;
        }
        SaveScoreToLeaderboard(finalScore);
        gameOverOverlay?.Show(finalScore, Kills, finalScore > Score);
    }

    public static int GetTotalScore() => PlayerPrefs.GetInt(TotalScoreKey, 0);
    public static int GetHighScore() => PlayerPrefs.GetInt(HighScoreKey, 0);
    public static int GetGamesPlayed() => PlayerPrefs.GetInt(GamesPlayedKey, 0);
    public static bool IsAlphaPilotEligible() => GetGamesPlayed() >= 5 && GetTotalScore() >= 5000;

    public static void SaveScoreToLeaderboard(int score)
    {
        int high = PlayerPrefs.GetInt(HighScoreKey, 0);
        if (score > high)
            PlayerPrefs.SetInt(HighScoreKey, score);
        int[] board = GetLeaderboard();
        for (int i = 0; i < LeaderboardSize; i++)
        {
            if (score > board[i])
            {
                for (int j = LeaderboardSize - 1; j > i; j--)
                    board[j] = board[j - 1];
                board[i] = score;
                break;
            }
        }
        PlayerPrefs.SetString(LeaderboardKey, string.Join(",", board));
        PlayerPrefs.Save();
    }

    public static int[] GetLeaderboard()
    {
        string s = PlayerPrefs.GetString(LeaderboardKey, "0,0,0,0,0");
        string[] parts = s.Split(',');
        int[] arr = new int[LeaderboardSize];
        for (int i = 0; i < LeaderboardSize && i < parts.Length; i++)
            int.TryParse(parts[i], out arr[i]);
        return arr;
    }

    private void RefreshScoreUI()
    {
        if (scoreText != null)
            scoreText.text = Score.ToString();
    }

    private void RefreshComboUI()
    {
        if (comboText == null) return;
        if (_comboCount <= 1)
        {
            comboText.gameObject.SetActive(false);
            return;
        }
        comboText.gameObject.SetActive(true);
        int mult = Mathf.Min(_comboCount, maxComboMultiplier);
        comboText.text = $"{mult}x";
    }

    private void Update()
    {
        if (_comboCount > 1 && (Time.time - _lastKillTime) > comboWindowSeconds)
        {
            _comboCount = 0;
            RefreshComboUI();
        }
    }
}
