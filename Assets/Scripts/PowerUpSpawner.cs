using UnityEngine;

public class PowerUpSpawner : MonoBehaviour
{
    public static PowerUpSpawner Instance { get; private set; }

    [Tooltip("Multiple power-up prefabs; a random one is spawned. Each prefab has type/values baked in.")]
    [SerializeField] private GameObject[] powerUpPrefabs;
    [Tooltip("Legacy: single prefab. Used if powerUpPrefabs is empty.")]
    [SerializeField] private GameObject powerUpPrefab;
    [SerializeField] private float dropChance = 0.15f;

    private static readonly PowerUpType[] FallbackTypes = { PowerUpType.Health, PowerUpType.Shield, PowerUpType.Speed, PowerUpType.RapidFire, PowerUpType.SonarEnhancer };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void TrySpawn(Vector3 position)
    {
        if (Random.value >= dropChance) return;

        GameObject prefab = null;
        if (powerUpPrefabs != null && powerUpPrefabs.Length > 0)
        {
            prefab = powerUpPrefabs[Random.Range(0, powerUpPrefabs.Length)];
        }
        if (prefab == null)
            prefab = powerUpPrefab;
        if (prefab == null) return;

        var go = Instantiate(prefab, position, Quaternion.identity);
        var powerUp = go.GetComponent<PowerUp>();
        bool useLegacySinglePrefab = powerUpPrefabs == null || powerUpPrefabs.Length == 0;
        if (powerUp != null && useLegacySinglePrefab)
        {
            var type = FallbackTypes[Random.Range(0, FallbackTypes.Length)];
            powerUp.SetType(type);
        }
    }
}
