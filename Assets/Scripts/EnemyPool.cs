using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Object pool for enemy GameObjects. Reuses enemies instead of Instantiate/Destroy to reduce GC.
/// Used by EnemyPoolManager.
/// </summary>
public class EnemyPool : MonoBehaviour
{
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private int initialSize = 8;
    [SerializeField] private int maxPoolSize = 30;

    private readonly Queue<GameObject> _pool = new Queue<GameObject>();
    private Transform _poolParent;
    private GameObject _prefab;
    private bool _initialized;

    public void SetPrefab(GameObject prefab, int initial, int max)
    {
        _prefab = prefab;
        initialSize = initial;
        maxPoolSize = max;
        _poolParent = transform;
        for (int i = 0; i < initialSize; i++)
        {
            var go = CreateNew();
            go.SetActive(false);
            _pool.Enqueue(go);
        }
        _initialized = true;
    }

    private GameObject CreateNew()
    {
        var go = Instantiate(_prefab, _poolParent);
        var ai = go.GetComponent<PSG1_EnemyAI>();
        if (ai != null)
            ai.SetPool(this);
        return go;
    }

    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        if (_prefab == null) return null;

        GameObject go;
        if (_pool.Count > 0)
        {
            go = _pool.Dequeue();
        }
        else
        {
            go = CreateNew();
        }

        go.transform.SetParent(null);
        go.transform.SetPositionAndRotation(position, rotation);
        var ai = go.GetComponent<PSG1_EnemyAI>();
        if (ai != null)
            ai.ResetForPool();
        go.SetActive(true);
        return go;
    }

    public void Return(GameObject enemy)
    {
        if (enemy == null) return;
        enemy.SetActive(false);
        enemy.transform.SetParent(_poolParent);
        if (_pool.Count < maxPoolSize)
            _pool.Enqueue(enemy);
        else
            Destroy(enemy);
    }
}
