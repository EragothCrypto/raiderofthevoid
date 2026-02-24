using UnityEngine;

/// <summary>
/// Keeps the sprite facing the camera while staying upright (rotation locked to Y-axis only).
/// Attach to the sprite child (e.g. Player_Sprite). Only modifies rotation; position and scale are never touched.
/// Off by default so the sprite stays visible; enable Apply Billboard when you want face-camera behaviour.
/// </summary>
public class Billboard : MonoBehaviour
{
    [Tooltip("Enable to rotate sprite to face the camera. Leave OFF if the sprite vanishes (culling).")]
    [SerializeField] private bool applyBillboard;

    [Tooltip("If the 2D sprite vanishes when Apply Billboard is on, enable this so its front faces the camera.")]
    [SerializeField] private bool invertFace;

    private void LateUpdate()
    {
        if (!applyBillboard || Camera.main == null) return;

        Vector3 toCamera = Camera.main.transform.position - transform.position;
        toCamera.y = 0f;

        if (toCamera.sqrMagnitude < 0.0001f) return;

        toCamera.Normalize();
        if (invertFace)
            toCamera = -toCamera;

        transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
    }
}
