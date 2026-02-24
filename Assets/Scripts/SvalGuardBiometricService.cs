using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// Abstraction for PSG1 SvalGuard hardware security. Triggers biometric prompt before sensitive operations.
/// When PlaySolana SvalGuard APIs are available, replace the stub with the real API call.
/// </summary>
public class SvalGuardBiometricService : MonoBehaviour
{
    public static SvalGuardBiometricService Instance { get; private set; }

    [Tooltip("Editor/fallback: simulate delay (seconds) before returning true")]
    [SerializeField] private float stubDelaySeconds = 0.5f;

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

    /// <summary>
    /// Request biometric authorization. On PSG1 with SvalGuard: shows fingerprint prompt.
    /// Stub: Editor/fallback returns true after short delay for demo.
    /// </summary>
    /// <param name="promptMessage">e.g. "Sign the Flight Authorization"</param>
    /// <returns>True if authorized, false if cancelled or failed</returns>
    public async Task<bool> RequestBiometricAuthAsync(string promptMessage)
    {
#if UNITY_EDITOR
        Debug.Log($"[SvalGuard] Stub: Would show biometric prompt: \"{promptMessage}\"");
        await Task.Delay((int)(stubDelaySeconds * 1000));
        return true;
#else
        // TODO: When PlaySolana SvalGuard APIs are available, call the real biometric API here.
        // Example: return await PlaySolana.SvalGuard.RequestFingerprintAuthAsync(promptMessage);
        Debug.Log($"[SvalGuard] Stub: Would show biometric prompt: \"{promptMessage}\"");
        await Task.Delay((int)(stubDelaySeconds * 1000));
        return true;
#endif
    }
}
