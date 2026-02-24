using UnityEngine;

/// <summary>
/// Destroys this GameObject after a delay. Intended for one-shot effects (e.g. Glitch_Explosion prefab).
/// Do not attach to Player or Player_Sprite. Safeguard: never destroys if this object or any parent is tagged "Player".
/// </summary>
public class DestroyAfterSeconds : MonoBehaviour
{
    [SerializeField] private float delay = 1f;

    private void Start()
    {
        if (IsInPlayerHierarchy())
        {
            Debug.LogWarning("DestroyAfterSeconds is on the Player hierarchy — refusing to destroy. Remove this component from Player/Player_Sprite; use only on effect prefabs.", this);
            return;
        }
        Destroy(gameObject, delay);
    }

    private bool IsInPlayerHierarchy()
    {
        Transform t = transform;
        while (t != null)
        {
            if (t.CompareTag("Player")) return true;
            if (t.name.IndexOf("Player", System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            t = t.parent;
        }
        return false;
    }
}
