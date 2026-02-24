using UnityEngine;

/// <summary>
/// Generates a top-down arena grid of obstacles. PSG1: use simple prefabs with BoxColliders;
/// enable Static on the prefab for static batching in the Editor.
/// </summary>
public class LevelGenerator : MonoBehaviour
{
    [Header("Obstacles")]
    [SerializeField] private GameObject obstaclePrefab;
    [SerializeField] private float cellSize = 1f;

    [Header("Grid")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(50, 50);
    [SerializeField] [Range(0f, 1f)] private float obstacleDensity = 0.1f;

    [Header("Safety Zone")]
    [Tooltip("No obstacles spawn within this radius of the player start (PlayerCube).")]
    [SerializeField] private float safetyRadius = 5f;
    [SerializeField] private Transform playerStart;
    [SerializeField] private Vector3 safetyCenterFallback = Vector3.zero;

    [Header("PSG1")]
    [Tooltip("Mark spawned obstacles static for batching; prefab should use simple BoxColliders.")]
    [SerializeField] private bool markObstaclesStatic = true;
    [SerializeField] private Transform obstaclesParent;
    [Tooltip("Sorting order for obstacle sprites so they draw above the floor. Player is often 10; use 10–20 so obstacles are visible.")]
    [SerializeField] private int obstacleSpriteSortingOrder = 15;
    [Tooltip("Spawn obstacles this far above the ground plane (Y) so they render in front of the floor. Use 0.05–0.2 if they're hidden behind the plane.")]
    [SerializeField] private float obstacleHeightAboveGround = 0.05f;

    public void Generate()
    {
        if (obstaclePrefab == null)
        {
            Debug.LogWarning("LevelGenerator: obstaclePrefab is not assigned. Assign the Asteroid (or other obstacle) prefab in the Inspector so obstacles can spawn.");
            return;
        }

        Vector3 safeCenter = playerStart != null ? playerStart.position : safetyCenterFallback;
        int halfX = gridSize.x / 2;
        int halfZ = gridSize.y / 2;
        // Prevent safety radius from excluding the entire grid (ensure at least ~20% of grid can spawn)
        float gridHalfDiagonal = Mathf.Sqrt((halfX * cellSize) * (halfX * cellSize) + (halfZ * cellSize) * (halfZ * cellSize));
        float effectiveSafetyRadius = Mathf.Min(safetyRadius, gridHalfDiagonal * 0.8f);
        float safeRadiusSq = effectiveSafetyRadius * effectiveSafetyRadius;

        int spawned = 0;
        for (int x = 0; x < gridSize.x; x++)
        {
            for (int z = 0; z < gridSize.y; z++)
            {
                Vector3 worldPos = new Vector3(
                    (x - halfX) * cellSize,
                    obstacleHeightAboveGround,
                    (z - halfZ) * cellSize
                );

                Vector3 flat = new Vector3(worldPos.x - safeCenter.x, 0f, worldPos.z - safeCenter.z);
                if (flat.sqrMagnitude < safeRadiusSq)
                    continue;

                if (Random.value >= obstacleDensity)
                    continue;

                GameObject obs = Instantiate(obstaclePrefab, worldPos, Quaternion.identity);
                if (obstaclesParent != null)
                    obs.transform.SetParent(obstaclesParent);
                else
                    obs.transform.SetParent(transform);

                // Make obstacles kinematic so they act as solid walls (player won't fly through). Bullets still hit via SweepTest/OnTriggerEnter/OnCollisionEnter.
                var obsRb = obs.GetComponent<Rigidbody>();
                if (obsRb != null)
                {
                    obsRb.isKinematic = true;
                    obsRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                }
                // Put collider in the player's plane (Y=0) so we don't "fly under" the obstacle. Sprite stays at obstacleHeightAboveGround for visibility.
                var col = obs.GetComponent<Collider>();
                if (col != null && obstacleHeightAboveGround > 0f)
                {
                    if (col is SphereCollider sphere)
                        sphere.center = sphere.center + Vector3.down * obstacleHeightAboveGround;
                    else if (col is BoxCollider box)
                        box.center = box.center + Vector3.down * obstacleHeightAboveGround;
                    else if (col is CapsuleCollider capsule)
                        capsule.center = capsule.center + Vector3.down * obstacleHeightAboveGround;
                }
                // Only mark static if no Rigidbody (e.g. simple blocks). Obstacles with Rigidbody are made kinematic above instead.
                if (markObstaclesStatic && obsRb == null)
                    obs.isStatic = true;
                // Ensure obstacle sprites are visible: activate child, lie flat for top-down camera (like Player_Sprite), set order, ensure renderer valid.
                foreach (SpriteRenderer sr in obs.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.gameObject.SetActive(true);
                    sr.enabled = true;
                    sr.sortingOrder = obstacleSpriteSortingOrder;
                    if (sr.color.a < 0.01f)
                        sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f);
                    if (sr.sprite == null)
                        Debug.LogWarning($"LevelGenerator: Obstacle '{obs.name}' has a SpriteRenderer with no sprite assigned. Assign a sprite in the Asteroid prefab.", obs);
                    // Top-down camera: rotate sprite to lie flat in XZ (90° X) so we see the face, not the edge. Same as Player_Sprite.
                    sr.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Vector3 p = sr.transform.localPosition;
                    if (p.y <= 0f)
                        sr.transform.localPosition = new Vector3(p.x, 0.01f, p.z);
                }
                spawned++;
            }
        }

        Debug.Log($"[LevelGenerator] Generate() finished. Spawned {spawned} obstacles (grid {gridSize.x}x{gridSize.y}, density {obstacleDensity}, safetyRadius {safetyRadius}).");
        if (spawned == 0)
            Debug.LogWarning("LevelGenerator: No obstacles were placed. Check obstacleDensity (e.g. 0.05–0.2), gridSize, and that the prefab is the Asteroid.");
    }

    private void Start()
    {
        Generate();
    }
}
