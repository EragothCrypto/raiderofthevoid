using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Follow")]
    [SerializeField] private float followLerpSpeed = 5f;

    private Vector3 _initialOffset;
    private float _initialY;
    private float _shakeIntensity;
    private float _shakeDuration;
    private Vector3 _shakeOffset;

    private void Start()
    {
        _initialY = transform.position.y;
        if (target != null)
            _initialOffset = transform.position - target.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + _initialOffset;
        desired.y = _initialY;

        Vector3 smoothed = Vector3.Lerp(transform.position, desired, followLerpSpeed * Time.deltaTime);

        if (_shakeDuration > 0f)
        {
            float t = _shakeDuration;
            _shakeOffset.x = (Random.value - 0.5f) * 2f * _shakeIntensity * t;
            _shakeOffset.y = (Random.value - 0.5f) * 2f * _shakeIntensity * t;
            _shakeOffset.z = 0f;
            smoothed += _shakeOffset;
            _shakeDuration -= Time.deltaTime;
        }

        smoothed.y = _initialY;
        transform.position = smoothed;
    }

    /// <summary>
    /// Trigger screen shake. Only XY offset is applied; Z stays locked.
    /// </summary>
    public void Shake(float intensity, float duration)
    {
        _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
        _shakeDuration = Mathf.Max(_shakeDuration, duration);
    }
}
