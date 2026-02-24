using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PSG1_PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("Shoot")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private float fireCooldown = 0.2f;
    [SerializeField] private float bulletSpawnOffset = 0.6f;

    [Header("Dash")]
    [SerializeField] private float dashForce = 25f;
    [SerializeField] private float dashDuration = 0.12f;
    [SerializeField] private float dashCooldown = 0.5f;
    [Tooltip("Seconds of invincibility at dash start (e.g. 0.05-0.08).")]
    [SerializeField] private float dashInvincibilityDuration = 0.06f;
    [SerializeField] private TrailRenderer _dashTrail;

    [Header("Light Pulse")]
    [SerializeField] private float pulseAmplitude = 0.3f;
    [SerializeField] private float pulseFrequency = 5f;
    [Tooltip("Small Perlin noise on top of pulse for subtle flicker.")]
    [SerializeField] private float flickerAmplitude = 0.05f;
    [SerializeField] private float flickerSpeed = 3f;
    [Tooltip("Idle light = velocityMinFactor; full speed = 1. Engine thrust link.")]
    [SerializeField] private float velocityMinFactor = 0.85f;
    [Tooltip("Boost pulse when dashing (overcharge feel).")]
    [SerializeField] private float dashPulseAmplitudeMultiplier = 1.8f;
    [SerializeField] private float dashPulseFrequencyMultiplier = 1.5f;

    [Header("Rotation")]
    [SerializeField] private float _rotationSpeed = 10f;

    [Header("Visuals")]
    [Tooltip("Sprite on child (e.g. Player_Sprite). Resolved from children so parent cube is not used.")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [Tooltip("Optional. If null, uses _spriteRenderer.transform. Rotation is applied only to this child.")]
    [SerializeField] private Transform _spriteTransform;

    private Rigidbody _rb;
    [SerializeField] private Light _pointLight;
    private float _baseLightIntensity;

    private @PSG1_Input _input;

    private Vector2 _moveInput;
    private Vector2 _aimInput;
    private Vector3 _lastMoveDirection = Vector3.forward;
    private Vector3 _targetAimDirection = Vector3.forward;

    private float _dashCooldownRemaining;
    private float _dashWindowRemaining;
    private float _fireCooldownRemaining;
    private float _tempMoveSpeedMultiplier = 1f;
    private float _tempMoveSpeedUntil = -999f;
    private float _tempFireRateMultiplier = 1f;
    private float _tempFireRateUntil = -999f;
    private Color _originalSpriteColor;
    private float _bankAmount = 15f;
    private int _bulletDamage = 10;
    private float _flickerNoiseOffset;

    private const float AimDeadzone = 0.15f;
    private const float MoveThreshold = 0.01f;
    private const float WorldBound = 50f;

    public bool HasSpeedBoost => Time.time < _tempMoveSpeedUntil;
    public bool HasRapidFire => Time.time < _tempFireRateUntil;

    // Floor on XZ (Y up): moveInput.x -> World X, moveInput.y -> World Z.
    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _rb.useGravity = false;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        _rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;

        _pointLight = GetComponentInChildren<Light>();
        if (_pointLight != null)
            _baseLightIntensity = _pointLight.intensity;

        if (_spriteRenderer == null)
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (_spriteTransform == null && _spriteRenderer != null)
            _spriteTransform = _spriteRenderer.transform;
        if (_spriteRenderer != null)
            _originalSpriteColor = _spriteRenderer.color;

        _flickerNoiseOffset = Random.value * 100f;
        _input = new @PSG1_Input();
    }

    private void OnEnable()
    {
        if (_input == null) return;
        _input.Player.Enable();
        _input.Player.Dash.performed += OnDashPerformed;
        _input.Player.Shoot.performed += OnShootPerformed;
    }

    private void OnDisable()
    {
        if (_input == null) return;
        _input.Player.Dash.performed -= OnDashPerformed;
        _input.Player.Shoot.performed -= OnShootPerformed;
        _input.Player.Disable();
    }

    private void OnDestroy()
    {
        _input?.Dispose();
    }

    private void Update()
    {
        ReadInput();

        // Single light driver: sine pulse + subtle noise + velocity link + dash overcharge
        if (_pointLight != null)
        {
            float amp = pulseAmplitude;
            float freq = pulseFrequency;
            if (_dashWindowRemaining > 0f)
            {
                amp *= dashPulseAmplitudeMultiplier;
                freq *= dashPulseFrequencyMultiplier;
            }
            float t = (Mathf.Sin(Time.time * freq * Mathf.PI) + 1f) * 0.5f;
            float basePulse = _baseLightIntensity + t * amp;
            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, _flickerNoiseOffset);
            float flickerAdd = (noise - 0.5f) * 2f * flickerAmplitude;
            float intensity = Mathf.Max(0f, basePulse + flickerAdd);

            float refSpeed = moveSpeed * (Time.time < _tempMoveSpeedUntil ? _tempMoveSpeedMultiplier : 1f);
            float speedFactor = refSpeed > 0.001f ? Mathf.Clamp01(_rb.linearVelocity.magnitude / refSpeed) : 0f;
            float velocityMult = Mathf.Lerp(velocityMinFactor, 1f, speedFactor);
            _pointLight.intensity = intensity * velocityMult;
        }

        // Rapid Fire visual feedback: tint ship yellow while buff active
        if (_spriteRenderer != null)
        {
            if (Time.time < _tempFireRateUntil)
                _spriteRenderer.color = Color.Lerp(_originalSpriteColor, Color.yellow, 0.7f);
            else
                _spriteRenderer.color = _originalSpriteColor;
        }

        _dashCooldownRemaining -= Time.deltaTime;
        _fireCooldownRemaining -= Time.deltaTime;
    }

    private void FixedUpdate()
    {
        UpdateAimDirection();
        UpdateSpriteRotation();
        WrapPosition();

        // During dash window, physics handles velocity from AddForce; skip normal movement
        if (_dashWindowRemaining > 0f)
        {
            _dashWindowRemaining -= Time.fixedDeltaTime;
            if (_dashWindowRemaining <= 0f && _dashTrail != null)
                _dashTrail.enabled = false;
            return;
        }

        // Movement on XZ: moveInput.x -> World X, moveInput.y -> World Z. Normalize so diagonal speed = straight speed.
        Vector3 dir = new Vector3(_moveInput.x, 0f, _moveInput.y);
        Vector3 move;
        if (dir.sqrMagnitude > MoveThreshold * MoveThreshold)
        {
            dir.Normalize();
            _lastMoveDirection = dir;
            float speedMult = Time.time < _tempMoveSpeedUntil ? _tempMoveSpeedMultiplier : 1f;
            move = dir * (moveSpeed * speedMult) * Time.fixedDeltaTime;
        }
        else
        {
            move = Vector3.zero;
        }

        _rb.MovePosition(_rb.position + move);
    }

    private void UpdateAimDirection()
    {
        // Mouse: absolute aiming toward cursor world position on XZ plane
        if (Mouse.current != null && Camera.main != null)
        {
            Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
            Plane floor = new Plane(Vector3.up, new Vector3(0f, _rb.position.y, 0f));
            if (floor.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                Vector3 toCursor = hit - _rb.position;
                toCursor.y = 0f;
                if (toCursor.sqrMagnitude > 0.01f)
                {
                    _targetAimDirection = toCursor.normalized;
                    return;
                }
            }
        }

        // Gamepad/Keyboard: stick direction when outside deadzone
        if (_aimInput.sqrMagnitude > AimDeadzone * AimDeadzone)
        {
            Vector3 aimDir = new Vector3(_aimInput.x, 0f, _aimInput.y).normalized;
            _targetAimDirection = aimDir;
        }
    }

    private void UpdateSpriteRotation()
    {
        if (_spriteTransform == null) return;

        Vector3 dir = _targetAimDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
        else dir.Normalize();

        float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float currentYaw = _spriteTransform.localRotation.eulerAngles.y;
        float yawDiff = Mathf.DeltaAngle(currentYaw, targetYaw);
        float bank = Mathf.Clamp(yawDiff, -_bankAmount, _bankAmount);
        Quaternion targetRot = Quaternion.Euler(90f, targetYaw, bank);
        float t = Mathf.Clamp01(_rotationSpeed * Time.fixedDeltaTime);
        _spriteTransform.localRotation = Quaternion.Slerp(_spriteTransform.localRotation, targetRot, t);
    }

    public void ApplyShip(ShipData data)
    {
        if (data == null) return;
        moveSpeed = data.moveSpeed;
        bulletPrefab = data.bulletPrefab;
        fireCooldown = data.fireCooldown;
        dashForce = data.dashForce;
        dashDuration = data.dashDuration;
        dashCooldown = data.dashCooldown;
        pulseAmplitude = data.pulseAmplitude;
        pulseFrequency = data.pulseFrequency;
        _rotationSpeed = data.rotationSpeed;
        _bankAmount = data.bankAmount;
        _bulletDamage = data.bulletDamage;
        if (_pointLight != null)
            _baseLightIntensity = _pointLight.intensity;
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        _tempMoveSpeedMultiplier = multiplier;
        _tempMoveSpeedUntil = Time.time + duration;
    }

    public void ApplyRapidFire(float multiplier, float duration)
    {
        _tempFireRateMultiplier = multiplier;
        _tempFireRateUntil = Time.time + duration;
    }

    /// <summary>Called by PlayerShipLoader to apply trail from ShipData. Replaces any existing trail.</summary>
    public void SetDashTrail(TrailRenderer trail)
    {
        if (_dashTrail != null && _dashTrail != trail)
        {
            _dashTrail.enabled = false;
            Destroy(_dashTrail.gameObject);
        }
        _dashTrail = trail;
        if (_dashTrail != null)
            _dashTrail.enabled = false;
    }

    private Vector3 GetAimDirection()
    {
        Vector3 dir = _targetAimDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = _lastMoveDirection;
        return dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
    }

    private void WrapPosition()
    {
        Vector3 p = _rb.position;
        if (p.x > WorldBound) p.x -= 2f * WorldBound;
        if (p.x < -WorldBound) p.x += 2f * WorldBound;
        if (p.z > WorldBound) p.z -= 2f * WorldBound;
        if (p.z < -WorldBound) p.z += 2f * WorldBound;
        _rb.MovePosition(p);
    }

    private void ReadInput()
    {
        if (_input == null) return;
        _moveInput = _input.Player.Move.ReadValue<Vector2>();
        _aimInput = _input.Player.Aim.ReadValue<Vector2>();
    }

    private void OnDashPerformed(InputAction.CallbackContext context)
    {
        if (_dashCooldownRemaining > 0f) return;

        Vector3 direction = GetAimDirection();

        _rb.AddForce(direction * dashForce, ForceMode.VelocityChange);
        _dashWindowRemaining = dashDuration;
        _dashCooldownRemaining = dashCooldown;

        var health = GetComponent<PlayerHealth>();
        if (health != null && dashInvincibilityDuration > 0f)
            health.SetInvincibleFor(dashInvincibilityDuration);

        if (_dashTrail != null)
            _dashTrail.enabled = true;
    }

    private void OnShootPerformed(InputAction.CallbackContext context)
    {
        TryShoot();
    }

    /// <summary>
    /// Fired by @PSG1_Input Shoot action (e.g. right trigger). Also callable for Solana-driven shots.
    /// </summary>
    public void Shoot()
    {
        TryShoot();
    }

    private void TryShoot()
    {
        if (_fireCooldownRemaining > 0f || bulletPrefab == null) return;

        float fireMult = Time.time < _tempFireRateUntil ? _tempFireRateMultiplier : 1f;
        float effectiveCooldown = fireCooldown * fireMult;

        Vector3 forward = GetAimDirection();
        Vector3 spawnPos = _rb.position + forward * bulletSpawnOffset;
        Quaternion spawnRot = Quaternion.LookRotation(forward, Vector3.up);

        GameObject bullet;
        if (BulletPoolManager.Instance != null)
            bullet = BulletPoolManager.Instance.GetBullet(bulletPrefab, spawnPos, spawnRot);
        else
            bullet = Object.Instantiate(bulletPrefab, spawnPos, spawnRot);

        if (bullet != null)
        {
            var bulletScript = bullet.GetComponent<PSG1_Bullet>();
            if (bulletScript != null)
                bulletScript.SetDamage(_bulletDamage);
        }

        _fireCooldownRemaining = effectiveCooldown;
    }
}
