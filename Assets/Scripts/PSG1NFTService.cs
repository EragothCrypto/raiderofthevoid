using System;
using System.Threading.Tasks;
using UnityEngine;
using Solana.Unity.SDK;
using Solana.Unity.Programs;
using Solana.Unity.Wallet;
using Solana.Unity.Rpc.Models;

/// <summary>
/// Checks if the connected wallet owns Player 1 or Player 2 NFT. Uses GetTokenAccounts filtered by mint (fast).
/// Graceful fail: 5s timeout on PSG1; on failure defaults to false with Retry Check button.
/// </summary>
public class PSG1NFTService : MonoBehaviour
{
    public static PSG1NFTService Instance { get; private set; }

    [Header("Config")]
    [SerializeField] private PSG1NFTConfig config;
    [SerializeField] private float rpcTimeoutSeconds = 5f;

    public bool CachedHasAccess { get; private set; }
    public bool IsCheckComplete { get; private set; }
    public bool DidTimeout { get; private set; }

    public event Action OnNFTCheckComplete;

    private bool _isChecking;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Start ownership check; safe to call multiple times. Fires OnNFTCheckComplete when done.</summary>
    public void CheckOwnershipAsync()
    {
        if (_isChecking) return;
        _isChecking = true;
        IsCheckComplete = false;
        DidTimeout = false;
        _ = CheckOwnershipInternal();
    }

    private async Task CheckOwnershipInternal()
    {
        try
        {
            bool result = await RunWithTimeout(() => CheckOwnershipCore(), rpcTimeoutSeconds);
            CachedHasAccess = result;
        }
        catch (TimeoutException)
        {
            DidTimeout = true;
            CachedHasAccess = false;
            Debug.LogWarning("[PSG1NFTService] NFT check timed out.");
        }
        catch (Exception ex)
        {
            CachedHasAccess = false;
            Debug.LogWarning($"[PSG1NFTService] NFT check failed: {ex.Message}");
        }
        finally
        {
            _isChecking = false;
            IsCheckComplete = true;
            if (Application.isPlaying && this != null)
                OnNFTCheckComplete?.Invoke();
        }
    }

    private async Task<bool> CheckOwnershipCore()
    {
        if (config == null || (string.IsNullOrEmpty(config.player1MintAddress) && string.IsNullOrEmpty(config.player2MintAddress)))
            return false;

        var wallet = Web3.Wallet;
        if (wallet == null || wallet.Account == null)
            return false;

        float timeout = config != null && config.rpcTimeoutSeconds > 0 ? config.rpcTimeoutSeconds : rpcTimeoutSeconds;

        bool hasPlayer1 = false;
        if (!string.IsNullOrEmpty(config.player1MintAddress))
        {
            var accounts1 = await wallet.GetTokenAccounts(new PublicKey(config.player1MintAddress), TokenProgram.ProgramIdKey);
            hasPlayer1 = HasBalanceAtLeastOne(accounts1);
        }

        if (hasPlayer1) return true;

        bool hasPlayer2 = false;
        if (!string.IsNullOrEmpty(config.player2MintAddress))
        {
            var accounts2 = await wallet.GetTokenAccounts(new PublicKey(config.player2MintAddress), TokenProgram.ProgramIdKey);
            hasPlayer2 = HasBalanceAtLeastOne(accounts2);
        }

        return hasPlayer1 || hasPlayer2;
    }

    private static bool HasBalanceAtLeastOne(TokenAccount[] accounts)
    {
        if (accounts == null || accounts.Length == 0) return false;
        foreach (var acc in accounts)
        {
            var amount = acc?.Account?.Data?.Parsed?.Info?.TokenAmount?.AmountUlong ?? 0;
            if (amount >= 1) return true;
        }
        return false;
    }

    private static async Task<T> RunWithTimeout<T>(Func<Task<T>> operation, float seconds)
    {
        var task = operation();
        var delay = Task.Delay((int)(seconds * 1000));
        var completed = await Task.WhenAny(task, delay);
        if (completed == delay)
            throw new TimeoutException();
        return await task;
    }
}
