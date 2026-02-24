using UnityEngine;

/// <summary>
/// Triggers NFT ownership check on Main Menu load. Attach to Main Menu root or MainMenuController's GameObject.
/// Ensure PSG1NFTService exists in the scene (same GameObject or child).
/// </summary>
public class NFTGateBootstrap : MonoBehaviour
{
    [SerializeField] private PSG1NFTService nftService;

    private void Start()
    {
        var service = nftService != null ? nftService : FindFirstObjectByType<PSG1NFTService>();
        if (service != null)
            service.CheckOwnershipAsync();
    }
}
