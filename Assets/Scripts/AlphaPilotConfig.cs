using UnityEngine;

[CreateAssetMenu(fileName = "AlphaPilotConfig", menuName = "Raider of the Void/Alpha Pilot Config")]
public class AlphaPilotConfig : ScriptableObject
{
    [Tooltip("Solana Candy Machine address (base58) for Alpha Pilot NFT")]
    public string candyMachineAddress;

    [Tooltip("Collection update authority (base58) from Candy Machine deployment")]
    public string collectionUpdateAuthority;

    [Tooltip("If true, use Candy Guard with candyGuardAddress")]
    public bool useCandyGuard;

    [Tooltip("Candy Guard address when useCandyGuard is true")]
    public string candyGuardAddress;

    [Tooltip("Guard group label (e.g. 'default') when useCandyGuard is true")]
    public string candyGuardGroup = "default";

    [Tooltip("User-provided Arweave/IPFS URI for Alpha Pilot NFT image (Candy Machine metadata)")]
    public string imageUri;
}
