using UnityEngine;

public enum PowerUpType { Health, Shield, Speed, RapidFire, SonarEnhancer }

[RequireComponent(typeof(Collider))]
public class PowerUp : MonoBehaviour
{
    [SerializeField] private PowerUpType type;
    [SerializeField] private int healthAmount = 25;
    [SerializeField] private float shieldDuration = 3f;
    [SerializeField] private float speedMultiplier = 1.5f;
    [SerializeField] private float speedDuration = 5f;
    [SerializeField] private float fireRateMultiplier = 0.5f;
    [SerializeField] private float fireRateDuration = 5f;
    [SerializeField] private float sonarEnhanceDuration = 20f;
    [SerializeField] private float lifetime = 10f;

    private float _spawnTime;

    private void Start()
    {
        _spawnTime = Time.time;
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
            col.isTrigger = true;
    }

    private void Update()
    {
        if (Time.time - _spawnTime >= lifetime)
            Destroy(gameObject);
    }

    /// <summary>Configure power-up at spawn. Use from PowerUpSpawner when using a generic prefab.</summary>
    public void SetType(PowerUpType powerUpType, int health = 25, float shield = 3f,
        float speedMult = 1.5f, float speedDur = 5f, float fireMult = 0.5f, float fireDur = 5f, float sonarDur = 20f)
    {
        type = powerUpType;
        healthAmount = health;
        shieldDuration = shield;
        speedMultiplier = speedMult;
        speedDuration = speedDur;
        fireRateMultiplier = fireMult;
        fireRateDuration = fireDur;
        sonarEnhanceDuration = sonarDur;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var health = other.GetComponent<PlayerHealth>();
        var controller = other.GetComponent<PSG1_PlayerController>();

        switch (type)
        {
            case PowerUpType.Health:
                if (health != null) health.Heal(healthAmount);
                break;
            case PowerUpType.Shield:
                if (health != null) health.SetInvincibleFor(shieldDuration);
                break;
            case PowerUpType.Speed:
                if (controller != null) controller.ApplySpeedBoost(speedMultiplier, speedDuration);
                break;
            case PowerUpType.RapidFire:
                if (controller != null) controller.ApplyRapidFire(fireRateMultiplier, fireRateDuration);
                break;
            case PowerUpType.SonarEnhancer:
                if (TacticalMinimap.Instance != null)
                    TacticalMinimap.Instance.RevealAllEnemiesFor(sonarEnhanceDuration);
                break;
        }

        Destroy(gameObject);
    }
}
