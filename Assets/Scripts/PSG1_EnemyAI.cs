using System.Collections;
using UnityEngine;

/// <summary>
/// Implement on the player (or any damageable) to receive damage from enemies.
/// </summary>
public interface IPlayerHealth
{
    void TakeDamage(int amount);
}

/// <summary>
/// Implement on enemies so bullets (and other sources) can apply damage.
/// </summary>
public interface IEnemyHealth
{
    void TakeDamage(int amount);
}

[RequireComponent(typeof(Rigidbody))]
public class PSG1_EnemyAI : MonoBehaviour, IEnemyHealth
{
    /// <summary>Seek and Destroy: Idle -> Aggro (hunt) -> Shoot (ranged) or Attack (melee fallback).</summary>
    public enum State
    {
        Idle,   // Wander between random nearby points
        Aggro,  // Move toward player at huntSpeed; stop at stopDistanceFromPlayer
        Shoot,  // Ranged: fire at player with telegraph
        Attack, // Melee range fallback when no bulletPrefab
        Retreat // Low health: move away from player
    }

    [Header("Target")]
    [SerializeField] private Transform _player;
    [SerializeField] private string playerTag = "Player";

    [Header("Detection")]
    [SerializeField] private float detectionRange = 12f;
    [Tooltip("Exit aggro only when player exceeds this (hysteresis to prevent jitter).")]
    [SerializeField] private float aggroExitRange = 14f;
    [SerializeField] private float attackRange = 2f;
    [Tooltip("PSG1: Stop moving toward player when within this distance so enemies don't stack on the player.")]
    [SerializeField] private float stopDistanceFromPlayer = 1.5f;

    [Header("Retreat")]
    [SerializeField] private float retreatHealthPercent = 0.25f;
    [SerializeField] private float retreatDuration = 2f;

    [Header("Movement")]
    [SerializeField] private float huntSpeed = 4f;
    [SerializeField] private float wanderSpeed = 1.5f;
    [SerializeField] private float wanderRadius = 5f;
    [SerializeField] private float wanderReachThreshold = 0.5f;
    [Tooltip("Center of wander area. If null, uses current position at Start.")]
    [SerializeField] private Transform _wanderCenter;

    [Header("Health")]
    [SerializeField] private int maxHealth = 30;
    [Tooltip("e.g. Glitch_Explosion particle prefab. Play on Awake + DestroyAfterSeconds(1) recommended.")]
    [SerializeField] private GameObject deathEffectPrefab;
    [Tooltip("Optional. Plays at death position when enemy is destroyed.")]
    [SerializeField] private AudioClip explosionSound;

    [Header("Visuals")]
    [Tooltip("Child sprite (e.g. Enemy_Sprite). Used for death effect position, rotation, and bobbing.")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [Tooltip("Optional. If null, uses _spriteRenderer.transform. Rotation applied so ship faces movement direction.")]
    [SerializeField] private Transform _spriteTransform;
    [Tooltip("How quickly the sprite rotates to face movement direction.")]
    [SerializeField] private float rotationSpeed = 12f;
    [Tooltip("Floating data feel: vertical bobbing amplitude while moving.")]
    [SerializeField] private float bobbingAmount = 0.08f;
    [SerializeField] private float bobbingSpeed = 6f;

    [Header("Hit")]
    [SerializeField] private float knockbackForce = 3f;

    [Header("Attack")]
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private int attackDamage = 10;
    [SerializeField] private Animator _animator;
    [SerializeField] private string strikeTriggerName = "Strike";

    [Header("Shoot")]
    [SerializeField] private GameObject bulletPrefab;
    [Tooltip("Lead factor for predictive aim (0 = no lead, 0.8 = strong lead).")]
    [SerializeField] private float aimLeadFactor = 0.5f;
    [Tooltip("Estimated bullet speed for lead calculation.")]
    [SerializeField] private float enemyBulletSpeed = 20f;
    [SerializeField] private float shootRange = 10f;
    [SerializeField] private float shootCooldown = 1.5f;
    [SerializeField] private Transform _muzzlePoint;
    [SerializeField] private float bulletSpawnOffset = 0.8f;
    [SerializeField] private int bulletDamage = 8;
    [SerializeField] private float fireTelegraphSeconds = 0.35f;
    [SerializeField] private Light _pointLight;

    [Header("Strafing")]
    [SerializeField] private bool enableStrafing;
    [SerializeField] private float strafeSpeed = 4f;
    [SerializeField] private float strafeAmplitude = 1.5f;

    [Header("Update Throttle")]
    [Tooltip("Enemies farther than this run Update every N frames (critical for 60 FPS on handheld).")]
    [SerializeField] private float throttleDistance = 20f;
    [SerializeField] private int throttleSkipFrames = 2;

    [Header("Archetype")]
    [Tooltip("Optional. Overrides stats and visuals (color, scale) when assigned.")]
    [SerializeField] private EnemyArchetype archetype;

    private Rigidbody _rb;
    private State _state = State.Idle;
    private Vector3 _wanderHome;
    private Vector3 _wanderTarget;
    private float _attackCooldownRemaining;
    private float _shootCooldownRemaining;
    private float _telegraphRemaining;
    private float _baseLightIntensity;
    private int _strikeTriggerId;
    private int _currentHealth;
    private Vector3 _spriteBaseLocalPos;
    private Color _originalSpriteColor;
    private Vector3 _lastMoveDirection = Vector3.forward;
    private Coroutine _flashCoroutine;
    private Coroutine _revealCoroutine;
    private float _retreatUntil = -999f;
    private Vector3 _lockedInAimDirection;
    private int _lastUpdateFrame = -1;
    private EnemyPool _pool;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (_player == null && !string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindWithTag(playerTag);
            if (go != null) _player = go.transform;
        }

        if (_animator != null && !string.IsNullOrEmpty(strikeTriggerName))
            _strikeTriggerId = Animator.StringToHash(strikeTriggerName);

        if (_spriteRenderer == null)
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (_spriteTransform == null && _spriteRenderer != null)
            _spriteTransform = _spriteRenderer.transform;
        if (_spriteRenderer != null)
        {
            _spriteBaseLocalPos = _spriteRenderer.transform.localPosition;
            _originalSpriteColor = _spriteRenderer.color;
        }

        if (_pointLight == null)
            _pointLight = GetComponentInChildren<Light>();
        if (_pointLight != null)
            _baseLightIntensity = _pointLight.intensity;

        _wanderHome = _wanderCenter != null ? _wanderCenter.position : transform.position;
        _currentHealth = maxHealth;
        ApplyArchetype();

        if (bulletPrefab == null)
            Debug.LogWarning($"[PSG1_EnemyAI] {gameObject.name}: bulletPrefab is not assigned. Assign ShortRedBullet (or another bullet prefab) in the Inspector to enable shooting.", this);
    }

    private void ApplyArchetype()
    {
        if (archetype == null) return;
        huntSpeed = archetype.huntSpeed;
        maxHealth = archetype.maxHealth;
        _currentHealth = maxHealth;
        shootCooldown = archetype.shootCooldown;
        detectionRange = archetype.detectionRange;
        shootRange = archetype.shootRange;
        bulletDamage = archetype.bulletDamage;
        enableStrafing = archetype.enableStrafing;
        strafeSpeed = archetype.strafeSpeed;
        strafeAmplitude = archetype.strafeAmplitude;
        aimLeadFactor = archetype.aimLeadFactor;
        if (_spriteRenderer != null)
        {
            _originalSpriteColor = archetype.spriteColorOverride;
            _spriteRenderer.color = _originalSpriteColor;
        }
        transform.localScale = Vector3.one * archetype.scaleOverride;
    }

    public void SetArchetype(EnemyArchetype newArchetype)
    {
        archetype = newArchetype;
        ApplyArchetype();
    }

    /// <summary>Called by bullets or other damage sources. Uses "Enemy" tag for collision detection.</summary>
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, Vector3.zero);
    }

    /// <summary>Called by bullets with knockback direction (e.g. bullet's forward).</summary>
    public void TakeDamage(int amount, Vector3 knockbackDirection)
    {
        if (knockbackDirection.sqrMagnitude > 0.01f && _rb != null)
        {
            knockbackDirection.y = 0f;
            knockbackDirection.Normalize();
            _rb.AddForce(knockbackDirection * knockbackForce, ForceMode.Impulse);
        }

        if (_spriteRenderer != null)
        {
            if (_flashCoroutine != null)
                StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine());
        }

        _currentHealth -= amount;
        if (_currentHealth <= 0)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.AddKillScore();
            Vector3 spawnPos = _spriteRenderer != null ? _spriteRenderer.transform.position : transform.position;
            if (PowerUpSpawner.Instance != null)
                PowerUpSpawner.Instance.TrySpawn(spawnPos);
            HitStop.RequestHitStop();
            if (deathEffectPrefab != null)
                Instantiate(deathEffectPrefab, spawnPos, Quaternion.identity);
            if (explosionSound != null)
                AudioSource.PlayClipAtPoint(explosionSound, spawnPos);
            if (_pool != null)
                _pool.Return(gameObject);
            else
                Destroy(gameObject);
        }
    }

    public void SetPool(EnemyPool pool) { _pool = pool; }
    public void ResetForPool()
    {
        _state = State.Idle;
        _currentHealth = maxHealth;
        _attackCooldownRemaining = 0f;
        _shootCooldownRemaining = 0f;
        _telegraphRemaining = 0f;
        _retreatUntil = -999f;
        _lockedInAimDirection = Vector3.zero;
        _lastUpdateFrame = -1;
        if (_flashCoroutine != null) { StopCoroutine(_flashCoroutine); _flashCoroutine = null; }
        if (_revealCoroutine != null) { StopCoroutine(_revealCoroutine); _revealCoroutine = null; }
        if (_spriteRenderer != null) _spriteRenderer.color = _originalSpriteColor;
        if (_pointLight != null) _pointLight.intensity = _baseLightIntensity;
        transform.localScale = Vector3.one;
        _wanderHome = transform.position;
        PickNewWanderTarget();
    }

    private IEnumerator FlashRoutine()
    {
        if (_spriteRenderer == null) yield break;
        _spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(0.1f);
        if (_spriteRenderer != null)
            _spriteRenderer.color = _originalSpriteColor;
        _flashCoroutine = null;
    }

    /// <summary>Called by sonar ping when the ping trigger touches this enemy. Shows sprite for 1.5s then fades out.</summary>
    public void Reveal()
    {
        if (_spriteRenderer == null) return;
        if (_revealCoroutine != null)
            StopCoroutine(_revealCoroutine);
        _revealCoroutine = StartCoroutine(RevealRoutine());
    }

    private IEnumerator RevealRoutine()
    {
        if (_spriteRenderer == null) { _revealCoroutine = null; yield break; }
        Color full = _originalSpriteColor;
        full.a = 1f;
        _spriteRenderer.color = full;
        _spriteRenderer.enabled = true;
        yield return new WaitForSeconds(1.5f);
        float fadeDuration = 0.4f;
        float elapsed = 0f;
        while (elapsed < fadeDuration && _spriteRenderer != null)
        {
            elapsed += Time.deltaTime;
            float a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            Color c = _spriteRenderer.color;
            c.a = a;
            _spriteRenderer.color = c;
            yield return null;
        }
        if (_spriteRenderer != null)
        {
            _spriteRenderer.enabled = false;
            _spriteRenderer.color = _originalSpriteColor;
        }
        _revealCoroutine = null;
    }

    private void Update()
    {
        if (_player == null) return;

        float distToPlayer = DistanceToPlayerXZ();
        bool shouldThrottle = _state == State.Idle && distToPlayer > throttleDistance;
        if (shouldThrottle && Time.frameCount - _lastUpdateFrame < throttleSkipFrames)
            return;
        _lastUpdateFrame = Time.frameCount;

        _attackCooldownRemaining -= Time.deltaTime;
        _shootCooldownRemaining -= Time.deltaTime;

        if (_state == State.Shoot || _state == State.Attack)
        {
            Vector3 toPlayer = _player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
                _lastMoveDirection = toPlayer.normalized;
        }

        UpdateSpriteRotation();
        if (_state == State.Retreat && _retreatUntil > Time.time)
        {
            UpdateSpriteBob(distToPlayer);
            return;
        }

        switch (_state)
        {
            case State.Idle:
                if (distToPlayer <= detectionRange)
                    _state = State.Aggro;
                break;
            case State.Aggro:
                if (distToPlayer > aggroExitRange)
                    _state = State.Idle;
                else if ((float)_currentHealth / maxHealth <= retreatHealthPercent && retreatHealthPercent > 0f)
                {
                    _state = State.Retreat;
                    _retreatUntil = Time.time + retreatDuration;
                }
                else if (bulletPrefab != null && distToPlayer <= shootRange)
                    _state = State.Shoot;
                else if (distToPlayer <= attackRange)
                    _state = State.Attack;
                break;
            case State.Shoot:
                if (distToPlayer > shootRange)
                    _state = State.Aggro;
                else if (distToPlayer > aggroExitRange)
                    _state = State.Idle;
                break;
            case State.Attack:
                if (distToPlayer > attackRange)
                    _state = bulletPrefab != null && distToPlayer <= shootRange ? State.Shoot : State.Aggro;
                else if (distToPlayer > aggroExitRange)
                    _state = State.Idle;
                break;
            case State.Retreat:
                if (_retreatUntil <= Time.time)
                    _state = State.Aggro;
                break;
        }

        if (_state == State.Shoot)
            UpdateShootTelegraph(distToPlayer);

        UpdateSpriteBob(distToPlayer);
    }

    private void UpdateSpriteRotation()
    {
        if (_spriteTransform == null) return;

        Vector3 dir = _lastMoveDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        else dir.Normalize();

        float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float currentYaw = _spriteTransform.localRotation.eulerAngles.y;
        float t = Mathf.Clamp01(rotationSpeed * Time.deltaTime);
        float newYaw = Mathf.LerpAngle(currentYaw, targetYaw, t);
        _spriteTransform.localRotation = Quaternion.Euler(90f, newYaw, 0f);
    }

    private void UpdateSpriteBob(float distToPlayer)
    {
        if (_spriteRenderer == null) return;

        bool moving = _state == State.Idle || (_state == State.Aggro && distToPlayer > stopDistanceFromPlayer) || _state == State.Shoot || _state == State.Retreat;
        float bob = moving ? Mathf.Sin(Time.time * bobbingSpeed) * bobbingAmount : 0f;
        _spriteRenderer.transform.localPosition = _spriteBaseLocalPos + Vector3.up * bob;
    }

    private void UpdateShootTelegraph(float distToPlayer)
    {
        if (bulletPrefab == null) return;

        if (_telegraphRemaining > 0f)
        {
            _telegraphRemaining -= Time.deltaTime;
            float t = 1f - (_telegraphRemaining / fireTelegraphSeconds);
            if (_spriteRenderer != null)
            {
                Color c = Color.Lerp(_originalSpriteColor, Color.white, Mathf.PingPong(t * 4f, 2f) * 0.5f);
                _spriteRenderer.color = c;
            }
            if (_pointLight != null)
                _pointLight.intensity = _baseLightIntensity + Mathf.PingPong(t * 4f, 2f) * 2f;
            if (_telegraphRemaining <= 0f)
                PerformShoot();
            return;
        }

        if (_spriteRenderer != null)
            _spriteRenderer.color = _originalSpriteColor;
        if (_pointLight != null)
            _pointLight.intensity = _baseLightIntensity;

        if (_shootCooldownRemaining <= 0f)
        {
            _telegraphRemaining = fireTelegraphSeconds;
            _shootCooldownRemaining = shootCooldown;
            _lockedInAimDirection = ComputePredictiveAimDirection();
        }
    }

    private Vector3 ComputePredictiveAimDirection()
    {
        if (_player == null) return Vector3.forward;
        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) return Vector3.forward;

        Vector3 playerPos = _player.position;
        Vector3 playerVel = Vector3.zero;
        var playerRb = _player.GetComponent<Rigidbody>();
        if (playerRb != null)
            playerVel = playerRb.linearVelocity;
        playerVel.y = 0f;

        float dist = toPlayer.magnitude;
        float leadTime = dist / Mathf.Max(0.1f, enemyBulletSpeed) * aimLeadFactor;
        Vector3 predictedPos = playerPos + playerVel * leadTime;
        Vector3 aimDir = predictedPos - transform.position;
        aimDir.y = 0f;
        return aimDir.sqrMagnitude > 0.01f ? aimDir.normalized : toPlayer.normalized;
    }

    private void PerformShoot()
    {
        if (_player == null || bulletPrefab == null) return;

        Vector3 aimDir = _lockedInAimDirection.sqrMagnitude > 0.01f ? _lockedInAimDirection : (_player.position - transform.position).normalized;
        aimDir.y = 0f;
        if (aimDir.sqrMagnitude < 0.01f) aimDir = Vector3.forward;
        else aimDir.Normalize();

        Vector3 spawnPos;
        Quaternion spawnRot = Quaternion.LookRotation(aimDir, Vector3.up);
        if (_muzzlePoint != null)
            spawnPos = _muzzlePoint.position;
        else
            spawnPos = transform.position + aimDir * bulletSpawnOffset;

        GameObject bullet;
        if (BulletPoolManager.Instance != null)
            bullet = BulletPoolManager.Instance.GetBullet(bulletPrefab, spawnPos, spawnRot);
        else
            bullet = Instantiate(bulletPrefab, spawnPos, spawnRot);

        if (bullet != null)
        {
            var bulletScript = bullet.GetComponent<PSG1_Bullet>();
            if (bulletScript != null)
            {
                bulletScript.SetEnemyBullet(true);
                bulletScript.SetDamage(bulletDamage);
            }
        }
    }

    private void FixedUpdate()
    {
        if (_player == null) return;

        if (_state == State.Retreat)
        {
            UpdateRetreat();
            return;
        }

        switch (_state)
        {
            case State.Idle:
                UpdateWander();
                break;
            case State.Aggro:
                UpdateChase();
                break;
            case State.Shoot:
                if (enableStrafing)
                    UpdateStrafing();
                break;
            case State.Attack:
                UpdateAttack();
                break;
        }
    }

    private void UpdateRetreat()
    {
        Vector3 away = transform.position - _player.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = -_lastMoveDirection;
        else away.Normalize();
        _lastMoveDirection = away;
        Vector3 move = away * huntSpeed * Time.fixedDeltaTime;
        _rb.MovePosition(_rb.position + move);
    }

    private void UpdateStrafing()
    {
        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) return;
        Vector3 right = Vector3.Cross(Vector3.up, toPlayer.normalized);
        float strafe = Mathf.Sin(Time.time * strafeSpeed) * strafeAmplitude * Time.fixedDeltaTime;
        Vector3 move = right * strafe;
        _rb.MovePosition(_rb.position + move);
    }

    private void UpdateWander()
    {
        Vector3 pos = transform.position;
        float distToTarget = Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(_wanderTarget.x, 0f, _wanderTarget.z));

        if (distToTarget < wanderReachThreshold)
            PickNewWanderTarget();

        Vector3 dir = (_wanderTarget - pos);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            dir.Normalize();
            _lastMoveDirection = dir;
            Vector3 move = dir * wanderSpeed * Time.fixedDeltaTime;
            _rb.MovePosition(_rb.position + move);
        }
    }

    private void UpdateChase()
    {
        float distToPlayer = DistanceToPlayerXZ();
        if (distToPlayer <= stopDistanceFromPlayer) return;

        Vector3 toPlayer = _player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) return;

        toPlayer.Normalize();
        _lastMoveDirection = toPlayer;
        Vector3 move = toPlayer * huntSpeed * Time.fixedDeltaTime;
        _rb.MovePosition(_rb.position + move);
    }

    private void UpdateAttack()
    {
        if (_attackCooldownRemaining <= 0f)
        {
            _attackCooldownRemaining = attackCooldown;
            PerformStrike();
        }
    }

    private void PickNewWanderTarget()
    {
        Vector3 origin = _wanderHome;
        Vector2 circle = Random.insideUnitCircle * wanderRadius;
        _wanderTarget = new Vector3(origin.x + circle.x, origin.y, origin.z + circle.y);
    }

    private void PerformStrike()
    {
        if (_animator != null && _strikeTriggerId != 0)
            _animator.SetTrigger(_strikeTriggerId);

        DealDamageToPlayer();
    }

    /// <summary>Called when enemy is in Attack state (player within attackRange). Calls TakeDamage on the player.</summary>
    private void DealDamageToPlayer()
    {
        if (_player == null) return;

        var health = _player.GetComponent<IPlayerHealth>();
        if (health != null)
            health.TakeDamage(attackDamage);
        else
            _player.SendMessage("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
    }

    private float DistanceToPlayerXZ()
    {
        Vector3 a = transform.position;
        Vector3 b = _player.position;
        return Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
    }

    private void OnEnable()
    {
        PickNewWanderTarget();
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
#endif
}
