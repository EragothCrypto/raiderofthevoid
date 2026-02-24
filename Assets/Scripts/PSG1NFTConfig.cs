using UnityEngine;

[CreateAssetMenu(fileName = "PSG1NFTConfig", menuName = "Raider of the Void/PSG1 NFT Config")]
public class PSG1NFTConfig : ScriptableObject
{
    [Tooltip("Solana mint address (base58) for Player 1 NFT")]
    public string player1MintAddress;

    [Tooltip("Solana mint address (base58) for Player 2 NFT")]
    public string player2MintAddress;

    [Tooltip("RPC timeout in seconds. PSG1: avoid hanging on spotty WiFi.")]
    public float rpcTimeoutSeconds = 5f;

    [Tooltip("When PlaySolana adds SvalGuard APIs, prefer them when available")]
    public bool usePlaySolanaSDKWhenAvailable;
}
