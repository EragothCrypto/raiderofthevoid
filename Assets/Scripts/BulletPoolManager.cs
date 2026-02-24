using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton that provides BulletPools per prefab. Use GetBullet() instead of Instantiate for pooled bullets.
/// Add to a persistent GameObject (e.g. GameManager or a "Pools" object in the game scene).
/// </summary>
public class BulletPoolManager : MonoBehaviour
{
    public static BulletPoolManager Instance { get; private set; }

    [Tooltip("Pre-warm count per pool.")]
    [SerializeField] private int initialPoolSize = 20;
    [Tooltip("Max bullets per pool.")]
    [SerializeField] private int maxPoolSize = 60;

    private readonly Dictionary<int, BulletPool> _poolsByPrefabId = new Dictionary<int, BulletPool>();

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

    /// <summary>Get a bullet from the pool for the given prefab. Returns null if prefab is null.</summary>
    public GameObject GetBullet(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        if (!_poolsByPrefabId.TryGetValue(prefab.GetInstanceID(), out BulletPool pool))
        {
            var poolGo = new GameObject($"BulletPool_{prefab.name}");
            poolGo.transform.SetParent(transform);
            pool = poolGo.AddComponent<BulletPool>();
            _poolsByPrefabId[prefab.GetInstanceID()] = pool;
            // Use reflection or a shared config - BulletPool uses SerializeField. We need to set prefab at runtime.
            pool.SetPrefab(prefab, initialPoolSize, maxPoolSize);
        }

        return pool.Get(position, rotation);
    }

    /// <summary>Optional: use a pre-configured BulletPool in the scene instead of creating one.</summary>
    public void RegisterPool(GameObject prefab, BulletPool pool)
    {
        if (prefab == null || pool == null) return;
        _poolsByPrefabId[prefab.GetInstanceID()] = pool;
    }
}
