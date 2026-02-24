using UnityEngine;

/// <summary>
/// ScriptableObject defining enemy archetype: stats and visual distinction (color, scale).
/// Tank = large, dark. Scout = small, light. Player identifies threat at a glance.
/// </summary>
[CreateAssetMenu(fileName = "NewEnemyArchetype", menuName = "Raider of the Void/Enemy Archetype")]
public class EnemyArchetype : ScriptableObject
{
    [Header("Visual Distinction")]
    [Tooltip("Override sprite color. Tank = dark red, Scout = light gray.")]
    public Color spriteColorOverride = Color.white;
    [Tooltip("Scale override. Tank = 1.3, Scout = 0.8.")]
    [Range(0.5f, 2f)]
    public float scaleOverride = 1f;

    [Header("Stats")]
    public float huntSpeed = 4f;
    public int maxHealth = 30;
    public float shootCooldown = 1.5f;
    public float detectionRange = 12f;
    public float shootRange = 10f;
    public int bulletDamage = 8;

    [Header("Behavior")]
    public bool enableStrafing;
    public float strafeSpeed = 4f;
    public float strafeAmplitude = 1.5f;
    public float aimLeadFactor = 0.5f;
}
