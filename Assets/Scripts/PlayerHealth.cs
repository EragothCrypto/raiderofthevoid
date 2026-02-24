using UnityEngine;

public class PlayerHealth : MonoBehaviour, IPlayerHealth
{
    [SerializeField] private int maxHealth = 100;
    [Tooltip("Seconds of invincibility after taking damage. Prevents instant death from rapid hits.")]
    [SerializeField] private float invincibilityDuration = 1f;

    private int _currentHealth;
    private float _invincibleUntil = -999f;

    private void Awake()
    {
        _currentHealth = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (Time.time < _invincibleUntil)
            return;

        _invincibleUntil = Time.time + invincibilityDuration;
        _currentHealth -= amount;
        _currentHealth = Mathf.Max(0, _currentHealth);

        var cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null)
            cam.Shake(0.4f, 0.25f);

        if (_currentHealth <= 0)
        {
            GameManager.Instance?.OnGameOver();
            enabled = false;
        }
    }

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsInvincible => Time.time < _invincibleUntil;

    public void Heal(int amount)
    {
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
    }

    /// <summary>Extends invincibility for the given duration (e.g. during dash).</summary>
    public void SetInvincibleFor(float duration)
    {
        float newUntil = Time.time + duration;
        if (newUntil > _invincibleUntil)
            _invincibleUntil = newUntil;
    }

    public void ApplyShip(ShipData data)
    {
        if (data == null) return;
        maxHealth = data.maxHealth;
        _currentHealth = maxHealth;
        _invincibleUntil = -999f;
    }
}
