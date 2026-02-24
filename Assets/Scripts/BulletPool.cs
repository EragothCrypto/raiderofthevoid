using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Object pool for bullet GameObjects. Reuses bullets instead of Instantiate/Destroy to reduce GC.
/// Can be configured in Inspector (bulletPrefab) or at runtime via SetPrefab (used by BulletPoolManager).
/// </summary>
public class BulletPool : MonoBehaviour
{
    [SerializeField] private GameObject bulletPrefab;
    [Tooltip("Pre-warm this many bullets at Start.")]
    [SerializeField] private int initialSize = 20;
    [Tooltip("Max pooled bullets; extras are destroyed when returned.")]
    [SerializeField] private int maxPoolSize = 60;

    private readonly Queue<GameObject> _pool = new Queue<GameObject>();
    private Transform _poolParent;
    private GameObject _prefab;
    private bool _initialized;

    /// <summary>Configure pool at runtime (used by BulletPoolManager).</summary>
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

    private void Awake()
    {
        if (_initialized) return;
        _prefab = bulletPrefab;
        _poolParent = transform;
        if (_prefab == null) return;
        for (int i = 0; i < initialSize; i++)
        {
            var go = CreateNew();
            go.SetActive(false);
            _pool.Enqueue(go);
        }
    }

    private GameObject CreateNew()
    {
        var go = Instantiate(_prefab, _poolParent);
        return go;
    }

    /// <summary>Get a bullet from the pool (or create new). Caller must set position/rotation and configure PSG1_Bullet.</summary>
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
        go.SetActive(true);

        var bullet = go.GetComponent<PSG1_Bullet>();
        if (bullet != null)
            bullet.SetPool(this);

        return go;
    }

    /// <summary>Return a bullet to the pool. Call from PSG1_Bullet when it hits or expires.</summary>
    public void Return(GameObject bullet)
    {
        if (bullet == null) return;
        bullet.SetActive(false);
        bullet.transform.SetParent(_poolParent);
        if (_pool.Count < maxPoolSize)
            _pool.Enqueue(bullet);
        else
            Destroy(bullet);
    }
}
