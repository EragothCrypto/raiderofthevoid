using System.Collections;
using UnityEngine;

/// <summary>
/// Global hit stop for a subtle 'crunchy' feel when destroying enemies. Add to any persistent GameObject (e.g. EnemySpawner).
/// </summary>
public class HitStop : MonoBehaviour
{
    [SerializeField] private float stopScale = 0.05f;
    [SerializeField] private float stopDuration = 0.05f;
    [SerializeField] private float restoreDuration = 0.03f;

    private static HitStop _instance;
    private Coroutine _routine;

    private void Awake()
    {
        if (_instance == null)
            _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
        Time.timeScale = 1f;
    }

    /// <summary>
    /// Request a short hit stop (timeScale drop then lerp back). Call when an enemy dies, etc.
    /// </summary>
    public static void RequestHitStop()
    {
        if (_instance == null)
            _instance = FindFirstObjectByType<HitStop>();
        if (_instance != null)
            _instance.DoRequest();
    }

    private void DoRequest()
    {
        if (_routine != null)
            StopCoroutine(_routine);
        _routine = StartCoroutine(HitStopRoutine());
    }

    private IEnumerator HitStopRoutine()
    {
        Time.timeScale = stopScale;
        yield return new WaitForSecondsRealtime(stopDuration);

        float elapsed = 0f;
        while (elapsed < restoreDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            Time.timeScale = Mathf.Lerp(stopScale, 1f, elapsed / restoreDuration);
            yield return null;
        }
        Time.timeScale = 1f;
        _routine = null;
    }
}
