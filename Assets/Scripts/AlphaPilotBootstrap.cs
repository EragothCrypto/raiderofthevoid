using UnityEngine;

/// <summary>
/// Ensures AlphaPilotMintService and SvalGuardBiometricService exist on Main Menu load.
/// Triggers ownership check so CachedHasAlphaPilot is ready before game starts.
/// </summary>
public class AlphaPilotBootstrap : MonoBehaviour
{
    [SerializeField] private AlphaPilotMintService alphaPilotService;
    [SerializeField] private SvalGuardBiometricService biometricService;

    private void Awake()
    {
        if (SvalGuardBiometricService.Instance == null && biometricService == null)
        {
            var go = new GameObject("SvalGuardBiometricService");
            go.AddComponent<SvalGuardBiometricService>();
        }

        var mintService = alphaPilotService != null ? alphaPilotService : FindFirstObjectByType<AlphaPilotMintService>();
        if (mintService == null)
        {
            var go = new GameObject("AlphaPilotMintService");
            mintService = go.AddComponent<AlphaPilotMintService>();
        }
        mintService.CheckOwnershipAsync();
    }
}
