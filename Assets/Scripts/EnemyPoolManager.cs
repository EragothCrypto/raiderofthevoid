using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton that provides EnemyPools per prefab. Use GetEnemy() instead of Instantiate for pooled enemies.
/// Add to a persistent GameObject. Created by GameManager if missing.
/// </summary>
public class EnemyPoolManager : MonoBehaviour
{
    public static EnemyPoolManager Instance { get; private set; }

    [SerializeField] private int initialPoolSize = 8;
    [SerializeField] private int maxPoolSize = 30;

    private readonly Dictionary<int, EnemyPool> _poolsByPrefabId = new Dictionary<int, EnemyPool>();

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

    public GameObject GetEnemy(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        if (!_poolsByPrefabId.TryGetValue(prefab.GetInstanceID(), out EnemyPool pool))
        {
            var poolGo = new GameObject($"EnemyPool_{prefab.name}");
            poolGo.transform.SetParent(transform);
            pool = poolGo.AddComponent<EnemyPool>();
            pool.SetPrefab(prefab, initialPoolSize, maxPoolSize);
            _poolsByPrefabId[prefab.GetInstanceID()] = pool;
        }
        return pool.Get(position, rotation);
    }
}
