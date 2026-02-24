using System;
using System.Threading.Tasks;
using UnityEngine;
using Solana.Unity.SDK;
using Solana.Unity.SDK.Metaplex;
using Solana.Unity.Programs;
using Solana.Unity.Wallet;
using Solana.Unity.Rpc.Models;

/// <summary>
/// Alpha Pilot NFT: mint via Candy Machine, ownership check, 20% score bonus.
/// Before mint: triggers SvalGuard biometric prompt ("Sign the Flight Authorization").
/// </summary>
public class AlphaPilotMintService : MonoBehaviour
{
    public static AlphaPilotMintService Instance { get; private set; }

    private const string AlphaPilotMintKey = "RaiderOfTheVoid_AlphaPilotMintAddress";

    [Header("Config")]
    [SerializeField] private AlphaPilotConfig config;
    [SerializeField] private float rpcTimeoutSeconds = 5f;

    public bool CachedHasAlphaPilot { get; private set; }
    public bool IsCheckComplete { get; private set; }
    public bool DidTimeout { get; private set; }
    public bool IsMinting { get; private set; }

    public event Action OnAlphaPilotCheckComplete;
    public event Action<bool, string> OnMintComplete;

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
        if (config == null)
            config = Resources.Load<AlphaPilotConfig>("AlphaPilotConfig");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Start ownership check. Fires OnAlphaPilotCheckComplete when done.</summary>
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
            CachedHasAlphaPilot = result;
        }
        catch (TimeoutException)
        {
            DidTimeout = true;
            CachedHasAlphaPilot = false;
            Debug.LogWarning("[AlphaPilotMintService] Ownership check timed out.");
        }
        catch (Exception ex)
        {
            CachedHasAlphaPilot = false;
            Debug.LogWarning($"[AlphaPilotMintService] Ownership check failed: {ex.Message}");
        }
        finally
        {
            _isChecking = false;
            IsCheckComplete = true;
            if (Application.isPlaying && this != null)
                OnAlphaPilotCheckComplete?.Invoke();
        }
    }

    private async Task<bool> CheckOwnershipCore()
    {
        string mintAddr = PlayerPrefs.GetString(AlphaPilotMintKey, null);
        if (string.IsNullOrEmpty(mintAddr)) return false;

        var wallet = Web3.Wallet;
        if (wallet == null || wallet.Account == null) return false;

        try
        {
            var accounts = await wallet.GetTokenAccounts(new PublicKey(mintAddr), TokenProgram.ProgramIdKey);
            bool has = HasBalanceAtLeastOne(accounts);
            return has;
        }
        catch
        {
            return false;
        }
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

    /// <summary>Mint Alpha Pilot NFT. Triggers biometric prompt before sending transaction.</summary>
    public async void MintAsync()
    {
        if (IsMinting || CachedHasAlphaPilot) return;
        if (config == null || string.IsNullOrEmpty(config.candyMachineAddress) || string.IsNullOrEmpty(config.collectionUpdateAuthority))
        {
            OnMintComplete?.Invoke(false, "Alpha Pilot config missing.");
            return;
        }

        var wallet = Web3.Wallet;
        if (wallet == null || wallet.Account == null)
        {
            OnMintComplete?.Invoke(false, "Wallet not connected.");
            return;
        }

        IsMinting = true;
        try
        {
            var biometricService = SvalGuardBiometricService.Instance ?? FindFirstObjectByType<SvalGuardBiometricService>();
            if (biometricService != null)
            {
                bool authorized = await biometricService.RequestBiometricAuthAsync("Sign the Flight Authorization");
                if (!authorized)
                {
                    OnMintComplete?.Invoke(false, "Authorization cancelled.");
                    return;
                }
            }

            var mint = new Solana.Unity.Wallet.Account();
            var candyMachineKey = new PublicKey(config.candyMachineAddress);
            var collectionAuth = new PublicKey(config.collectionUpdateAuthority);
            var rpc = Web3.Rpc;

            string txId;
            if (config.useCandyGuard && !string.IsNullOrEmpty(config.candyGuardAddress))
            {
                var candyGuardKey = new PublicKey(config.candyGuardAddress);
                var guardSettings = new CandyGuardMintSettings { GuardGroup = config.candyGuardGroup ?? "default" };
                txId = await CandyMachineCommands.MintOneTokenWithGuards(
                    wallet.Account,
                    wallet.Account.PublicKey,
                    mint,
                    collectionAuth,
                    candyMachineKey,
                    candyGuardKey,
                    guardSettings,
                    rpc,
                    false);
            }
            else
            {
                txId = await CandyMachineCommands.MintOneToken(
                    wallet.Account,
                    wallet.Account.PublicKey,
                    mint,
                    collectionAuth,
                    candyMachineKey,
                    rpc,
                    false);
            }

            if (!string.IsNullOrEmpty(txId))
            {
                PlayerPrefs.SetString(AlphaPilotMintKey, mint.PublicKey.ToString());
                PlayerPrefs.Save();
                CachedHasAlphaPilot = true;
                OnMintComplete?.Invoke(true, txId);
            }
            else
            {
                OnMintComplete?.Invoke(false, "Mint transaction failed.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AlphaPilotMintService] Mint failed: {ex.Message}");
            OnMintComplete?.Invoke(false, ex.Message);
        }
        finally
        {
            IsMinting = false;
        }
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
