using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tactical minimap: shows red blips for revealed enemies. Assign minimap Panel (or leave null to create one at runtime).
/// Blip position = scaled relative position of enemy to player. Blips fade out after 1.5s.
/// </summary>
public class TacticalMinimap : MonoBehaviour
{
    public static TacticalMinimap Instance { get; private set; }

    [Header("Minimap UI")]
    [SerializeField] private RectTransform minimapPanel;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float panelSize = 200f;
    [SerializeField] private bool createPanelIfMissing = true;

    [Header("Mapping")]
    [Tooltip("World distance (XZ) that maps to the minimap edges (e.g. ±50).")]
    [SerializeField] private float worldRadius = 50f;

    [Header("Blips")]
    [SerializeField] private float blipDuration = 1.5f;
    [SerializeField] private float blipSize = 6f;
    [SerializeField] private Color blipColor = Color.red;

    [Header("Player Marker")]
    [SerializeField] private float playerMarkerSize = 8f;
    [SerializeField] private Color playerMarkerColor = new Color(0.2f, 0.6f, 1f);

    private Canvas _canvas;
    private RectTransform _panelRect;
    private RectTransform _playerMarker;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (playerTransform == null)
        {
            var go = GameObject.FindWithTag("Player");
            if (go != null) playerTransform = go.transform;
        }

        if (minimapPanel == null && createPanelIfMissing)
            CreateMinimapPanel();
        _panelRect = minimapPanel != null ? minimapPanel : GetComponent<RectTransform>();
        CreatePlayerMarker();
    }

    private void CreatePlayerMarker()
    {
        if (_panelRect == null) return;

        GameObject go = new GameObject("PlayerMarker");
        go.transform.SetParent(_panelRect, false);
        Image img = go.AddComponent<Image>();
        img.color = playerMarkerColor;
        _playerMarker = go.GetComponent<RectTransform>();
        _playerMarker.anchorMin = new Vector2(0.5f, 0.5f);
        _playerMarker.anchorMax = new Vector2(0.5f, 0.5f);
        _playerMarker.pivot = new Vector2(0.5f, 0.5f);
        _playerMarker.anchoredPosition = Vector2.zero;
        _playerMarker.sizeDelta = new Vector2(playerMarkerSize, playerMarkerSize);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void CreateMinimapPanel()
    {
        var existing = FindFirstObjectByType<Canvas>();
        if (existing != null)
            _canvas = existing;
        else
        {
            GameObject go = new GameObject("MinimapCanvas");
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            go.AddComponent<GraphicRaycaster>();
        }

        GameObject panelGo = new GameObject("MinimapPanel");
        panelGo.transform.SetParent(_canvas.transform, false);
        Image img = panelGo.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.5f);
        RectTransform rt = panelGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-10f, -10f);
        rt.sizeDelta = new Vector2(panelSize, panelSize);
        minimapPanel = rt;
        _panelRect = rt;
    }

    /// <summary>
    /// Reveal all enemy ships on the minimap for the given duration (e.g. SonarEnhancer power-up).
    /// Refreshes blip positions every 0.3s so they track enemy movement.
    /// </summary>
    public void RevealAllEnemiesFor(float duration)
    {
        _sonarEnhanceUntil = Time.time + duration;
        StartCoroutine(RevealAllEnemiesRoutine(duration));
    }

    private IEnumerator RevealAllEnemiesRoutine(float duration)
    {
        float elapsed = 0f;
        const float refreshInterval = 0.3f;
        float nextRefresh = 0f;
        while (elapsed < duration)
        {
            if (elapsed >= nextRefresh)
            {
                nextRefresh = elapsed + refreshInterval;
                var enemies = FindObjectsByType<PSG1_EnemyAI>(FindObjectsSortMode.None);
                foreach (var enemy in enemies)
                {
                    if (enemy != null && enemy.gameObject.activeInHierarchy)
                        AddBlip(enemy.transform, refreshInterval + 0.2f);
                }
            }
            elapsed += Time.deltaTime;
            yield return null;
        }
        _sonarEnhanceUntil = -999f;
    }

    private float _sonarEnhanceUntil = -999f;
    public bool IsSonarEnhanced => Time.time < _sonarEnhanceUntil;

    [Header("Power-up Blips")]
    [SerializeField] private Color powerUpBlipColor = Color.green;

    /// <summary>
    /// Add a blip for a world target; it fades out after duration (default: blipDuration).
    /// </summary>
    public void AddBlip(Transform worldTarget, float duration = -1f)
    {
        AddBlip(worldTarget, duration < 0f ? blipDuration : duration, blipColor);
    }

    /// <summary>
    /// Add a blip with a custom color (e.g. green for power-ups).
    /// </summary>
    public void AddBlip(Transform worldTarget, float duration, Color color)
    {
        if (_panelRect == null || playerTransform == null) return;
        if (duration < 0f) duration = blipDuration;

        Vector2 minimapPos = WorldToMinimap(worldTarget.position);
        GameObject blipGo = new GameObject("Blip");
        blipGo.transform.SetParent(_panelRect, false);
        Image blipImage = blipGo.AddComponent<Image>();
        blipImage.color = color;
        RectTransform blipRect = blipGo.GetComponent<RectTransform>();
        blipRect.anchorMin = new Vector2(0.5f, 0.5f);
        blipRect.anchorMax = new Vector2(0.5f, 0.5f);
        blipRect.pivot = new Vector2(0.5f, 0.5f);
        blipRect.anchoredPosition = minimapPos;
        blipRect.sizeDelta = new Vector2(blipSize, blipSize);

        StartCoroutine(FadeAndDestroyBlip(blipImage, blipRect, duration));
    }

    private Vector2 WorldToMinimap(Vector3 worldPos)
    {
        Vector3 rel = worldPos - playerTransform.position;
        rel.y = 0f;
        float half = (_panelRect != null ? _panelRect.rect.width : panelSize) * 0.5f;
        float x = Mathf.Clamp((rel.x / worldRadius) * half, -half, half);
        float y = Mathf.Clamp((rel.z / worldRadius) * half, -half, half);
        return new Vector2(x, y);
    }

    private IEnumerator FadeAndDestroyBlip(Image blipImage, RectTransform blipRect, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            Color c = blipImage.color;
            c.a = 1f - t;
            blipImage.color = c;
            yield return null;
        }
        if (blipRect != null)
            Destroy(blipRect.gameObject);
    }
}
