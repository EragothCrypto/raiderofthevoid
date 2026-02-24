using UnityEngine;

[CreateAssetMenu(fileName = "ShipData", menuName = "Raider of the Void/Ship Data")]
public class ShipData : ScriptableObject
{
    public enum ShipUnlockType { Score, NFT }

    public string shipId;
    public string displayName;
    public Sprite shipSprite;
    public ShipUnlockType unlockType = ShipUnlockType.Score;
    [Tooltip("When unlockType=Score, pts required. When NFT, ignored.")]
    public int unlockCost;

    [Header("NFT Gating")]
    [Tooltip("When unlockType=NFT, ship requires owning Player 1 OR Player 2 NFT.")]
    public bool requiresPlayer1Or2NFT;

    [Header("Combat")]
    public GameObject bulletPrefab;
    public float fireCooldown;
    public int bulletDamage = 10;

    [Header("Movement")]
    public float moveSpeed = 5f;
    public float dashForce = 25f;
    public float dashDuration = 0.12f;
    public float dashCooldown = 0.5f;
    public float rotationSpeed = 10f;
    [Tooltip("Ship leans into turns (degrees). Heavy ships use less; light raiders use more.")]
    public float bankAmount = 15f;

    [Header("Survival")]
    public int maxHealth = 100;

    [Header("Visuals")]
    public TrailRenderer trailPrefab;
    public float pulseAmplitude = 0.3f;
    public float pulseFrequency = 5f;
}
