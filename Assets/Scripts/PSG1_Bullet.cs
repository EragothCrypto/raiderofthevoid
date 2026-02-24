using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class PSG1_Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 20f;
    [SerializeField] private int damage = 10;
    [SerializeField] private float maxLifetime = 5f;
    [Tooltip("Radius for overlap check after move; catches tunneling through fast-moving targets.")]
    [SerializeField] private float overlapCheckRadius = 1f;
    [Tooltip("Optional Spark/Impact particle effect when bullet hits an Obstacle.")]
    [SerializeField] private GameObject impactEffectPrefab;
    [Tooltip("Sorting order so bullets render above floor/obstacles. Default 20.")]
    [SerializeField] private int sortingOrder = 20;

    private Rigidbody _rb;
    private float _spawnTime;
    private bool _isEnemyBullet;
    private BulletPool _pool;
    private static readonly Collider[] OverlapBuffer = new Collider[16];

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.isKinematic = true;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;

        EnsureSpriteVisibleTopDown();
    }

    /// <summary>Ensures bullet sprite lies flat (visible from top-down camera) and draws above obstacles.</summary>
    private void EnsureSpriteVisibleTopDown()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return;

        sr.sortingOrder = sortingOrder;

        Transform srTransform = sr.transform;
        if (srTransform == transform)
        {
            var go = new GameObject("Bullet_Sprite");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale = Vector3.one;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var childSr = go.AddComponent<SpriteRenderer>();
            childSr.sprite = sr.sprite;
            childSr.color = sr.color;
            childSr.sortingOrder = sr.sortingOrder;
            childSr.sharedMaterial = sr.sharedMaterial;
            childSr.flipX = sr.flipX;
            childSr.flipY = sr.flipY;

            Destroy(sr);
        }
        else
        {
            srTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }

    private void OnEnable()
    {
        _spawnTime = Time.time;
        _isEnemyBullet = false;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }
    }

    private void FixedUpdate()
    {
        if (Time.time - _spawnTime >= maxLifetime)
        {
            ReturnOrDestroy();
            return;
        }

        float moveDist = speed * Time.fixedDeltaTime;
        if (_rb.SweepTest(transform.forward, out RaycastHit hit, moveDist, QueryTriggerInteraction.Collide))
        {
            if (hit.collider.CompareTag("Obstacle"))
            {
                _rb.MovePosition(_rb.position + transform.forward * hit.distance);
                HitObstacle();
                return;
            }
            if (_isEnemyBullet && hit.collider.CompareTag("Player"))
            {
                _rb.MovePosition(_rb.position + transform.forward * hit.distance);
                HitPlayer(hit.collider);
                ReturnOrDestroy();
                return;
            }
            if (!_isEnemyBullet && hit.collider.CompareTag("Enemy"))
            {
                _rb.MovePosition(_rb.position + transform.forward * hit.distance);
                HitEnemy(hit.collider);
                ReturnOrDestroy();
                return;
            }
        }

        _rb.MovePosition(_rb.position + transform.forward * moveDist);

        // Overlap check to catch tunneling (bullet passed through enemy between frames)
        Vector3 checkPos = _rb.position;
        float radius = overlapCheckRadius;
        int hitCount = Physics.OverlapSphereNonAlloc(checkPos, radius, OverlapBuffer, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hitCount; i++)
        {
            var col = OverlapBuffer[i];
            if (col == null || col.attachedRigidbody == _rb) continue;
            if (_isEnemyBullet && col.CompareTag("Player"))
            {
                HitPlayer(col);
                ReturnOrDestroy();
                return;
            }
            if (!_isEnemyBullet && col.CompareTag("Enemy"))
            {
                HitEnemy(col);
                ReturnOrDestroy();
                return;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Obstacle"))
        {
            HitObstacle();
            return;
        }

        if (_isEnemyBullet && other.CompareTag("Player"))
        {
            HitPlayer(other);
            ReturnOrDestroy();
            return;
        }

        if (!_isEnemyBullet && other.CompareTag("Enemy"))
        {
            HitEnemy(other);
            ReturnOrDestroy();
        }
    }

    private void HitEnemy(Collider other)
    {
        var enemyHealth = other.GetComponentInParent<IEnemyHealth>();
        if (enemyHealth != null)
        {
            var enemy = enemyHealth as PSG1_EnemyAI;
            if (enemy != null)
                enemy.TakeDamage(damage, transform.forward);
            else
                enemyHealth.TakeDamage(damage);
        }
        else
            other.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
            HitObstacle();
    }

    private void HitObstacle()
    {
        if (impactEffectPrefab != null)
            Instantiate(impactEffectPrefab, transform.position, Quaternion.identity);
        ReturnOrDestroy();
    }

    public void SetDamage(int d)
    {
        damage = d;
    }

    /// <summary>Set by BulletPool when spawning. Enables ReturnToPool instead of Destroy.</summary>
    public void SetPool(BulletPool pool)
    {
        _pool = pool;
    }

    private void ReturnOrDestroy()
    {
        if (_pool != null)
            _pool.Return(gameObject);
        else
            Destroy(gameObject);
    }

    /// <summary>Call when spawning from enemy. Makes bullet hit Player instead of Enemy, and tints it red.</summary>
    public void SetEnemyBullet(bool value)
    {
        _isEnemyBullet = value;
        if (value)
        {
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
                sr.color = Color.red;
        }
    }

    private void HitPlayer(Collider other)
    {
        var health = other.GetComponent<IPlayerHealth>();
        if (health != null)
            health.TakeDamage(damage);
        else
            other.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        if (impactEffectPrefab != null)
            Instantiate(impactEffectPrefab, transform.position, Quaternion.identity);
    }
}
