using UnityEngine;

/// <summary>
/// Attach to Player. Loads selected ship from ShipSelectionManager and applies to controller, health, and visuals.
/// Default value safety: if selection fails, falls back to defaultShip.
/// </summary>
public class PlayerShipLoader : MonoBehaviour
{
    [SerializeField] private ShipData[] allShips;
    [Tooltip("Fallback when selection fails (PlayerPrefs, invalid ID, or locked ship).")]
    [SerializeField] private ShipData defaultShip;

    private void Start()
    {
        ShipData data = ShipSelectionManager.GetSelectedShipData(allShips, defaultShip);
        if (data == null)
            data = defaultShip;
        if (data == null)
        {
            Debug.LogWarning("PlayerShipLoader: No ship data available. Assign defaultShip in Inspector.");
            return;
        }

        var controller = GetComponent<PSG1_PlayerController>();
        if (controller != null)
            controller.ApplyShip(data);

        var health = GetComponent<PlayerHealth>();
        if (health != null)
            health.ApplyShip(data);

        var spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null && data.shipSprite != null)
            spriteRenderer.sprite = data.shipSprite;

        if (controller != null)
            ApplyTrail(controller, data);
    }

    private void ApplyTrail(PSG1_PlayerController controller, ShipData data)
    {
        Transform attachTo = GetComponentInChildren<SpriteRenderer>()?.transform ?? transform;
        if (data.trailPrefab != null)
        {
            TrailRenderer trail = Instantiate(data.trailPrefab, attachTo);
            trail.transform.localPosition = Vector3.zero;
            trail.transform.localRotation = Quaternion.identity;
            trail.transform.localScale = Vector3.one;
            controller.SetDashTrail(trail);
        }
        else
        {
            controller.SetDashTrail(null);
        }
    }
}
