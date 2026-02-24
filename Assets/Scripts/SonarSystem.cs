using UnityEngine;

/// <summary>
/// Sonar ping from the player: expands a circular trigger; enemies touched call Reveal().
/// Add to the Player. Assign a child GameObject with a SphereCollider (Is Trigger) and SonarPingTrigger.
/// Pings automatically on a cooldown (no manual trigger).
/// </summary>
public class SonarSystem : MonoBehaviour
{
    [Header("Ping")]
    [SerializeField] private Transform pingTransform;
    [SerializeField] private float maxPingRadius = 15f;
    [SerializeField] private float pingExpandDuration = 0.5f;

    [Header("Radar Wave")]
    [Tooltip("Child sprite (e.g. Radar_Wave_Sprite) that expands and fades in sync with the ping.")]
    [SerializeField] private Transform radarWaveTransform;
    [SerializeField] private float radarWaveMaxScale = 20f;

    [Header("Automated Ping")]
    [Tooltip("Ping triggers automatically every this many seconds (tactical minimap).")]
    [SerializeField] private float cooldownDuration = 3f;

    private float _cooldownRemaining;
    private float _pingExpandTimer;
    private bool _pinging;
    private const float SphereColliderDefaultRadius = 0.5f;
    private static readonly Collider[] OverlapBuffer = new Collider[32];
    private SpriteRenderer _radarWaveSprite;
    private Color _radarWaveOriginalColor;

    private void Awake()
    {
        if (pingTransform == null)
            pingTransform = transform.Find("SonarPing");
        if (pingTransform != null)
            pingTransform.gameObject.SetActive(false);

        if (radarWaveTransform == null)
            radarWaveTransform = transform.Find("Radar_Wave_Sprite");
        if (radarWaveTransform != null)
        {
            _radarWaveSprite = radarWaveTransform.GetComponent<SpriteRenderer>();
            if (_radarWaveSprite != null)
                _radarWaveOriginalColor = _radarWaveSprite.color;
            radarWaveTransform.localScale = Vector3.zero;
            radarWaveTransform.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        _cooldownRemaining -= Time.deltaTime;

        if (_pinging)
        {
            _pingExpandTimer += Time.deltaTime;
            float t = Mathf.Clamp01(_pingExpandTimer / pingExpandDuration);
            float radius = maxPingRadius * t;
            float scale = radius / SphereColliderDefaultRadius;
            pingTransform.localScale = new Vector3(scale, scale, scale);
            RevealEnemiesInRadius(radius);

            if (radarWaveTransform != null)
            {
                radarWaveTransform.localScale = Vector3.one * (radarWaveMaxScale * t);
                if (_radarWaveSprite != null)
                {
                    Color c = _radarWaveOriginalColor;
                    c.a = _radarWaveOriginalColor.a * (1f - t);
                    _radarWaveSprite.color = c;
                }
            }

            if (t >= 1f)
            {
                _pinging = false;
                if (pingTransform != null)
                    pingTransform.gameObject.SetActive(false);
                pingTransform.localScale = Vector3.zero;
                if (radarWaveTransform != null)
                {
                    radarWaveTransform.localScale = Vector3.zero;
                    radarWaveTransform.gameObject.SetActive(false);
                    if (_radarWaveSprite != null)
                        _radarWaveSprite.color = _radarWaveOriginalColor;
                }
            }
            return;
        }

        if (_cooldownRemaining > 0f) return;
        if (pingTransform == null) return;

        _cooldownRemaining = cooldownDuration;
        _pinging = true;
        _pingExpandTimer = 0f;
        pingTransform.localPosition = Vector3.zero;
        pingTransform.localScale = Vector3.zero;
        pingTransform.gameObject.SetActive(true);

        if (radarWaveTransform != null)
        {
            radarWaveTransform.localScale = Vector3.zero;
            if (_radarWaveSprite != null)
            {
                Color c = _radarWaveOriginalColor;
                c.a = _radarWaveOriginalColor.a;
                _radarWaveSprite.color = c;
            }
            radarWaveTransform.gameObject.SetActive(true);
        }
    }

    private void RevealEnemiesInRadius(float radius)
    {
        Vector3 center = transform.position;
        int count = Physics.OverlapSphereNonAlloc(center, radius, OverlapBuffer, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < count; i++)
        {
            Collider c = OverlapBuffer[i];
            if (c == null) continue;

            var enemy = c.GetComponent<PSG1_EnemyAI>();
            if (enemy != null && c.CompareTag("Enemy"))
            {
                enemy.Reveal();
                if (TacticalMinimap.Instance != null)
                    TacticalMinimap.Instance.AddBlip(c.transform);
                continue;
            }

            var powerUp = c.GetComponent<PowerUp>();
            if (powerUp != null && TacticalMinimap.Instance != null)
                TacticalMinimap.Instance.AddBlip(c.transform, -1f, Color.green);
        }
    }
}
