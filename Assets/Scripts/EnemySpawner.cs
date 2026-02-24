using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn Setup")]
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private GameObject enemyPrefab;

    [Header("Wave - Enemies per wave")]
    [Tooltip("Base number of enemies in wave 1.")]
    [SerializeField] private int baseEnemiesPerWave = 3;
    [Tooltip("Extra enemies per wave (e.g. +2 each wave).")]
    [SerializeField] private int enemiesPerWaveIncrement = 2;
    [Tooltip("Cap so later waves don't become impossible.")]
    [SerializeField] private int maxEnemiesPerWave = 18;

    [Header("Wave - Spawn rate")]
    [Tooltip("Seconds between spawns in wave 1.")]
    [SerializeField] private float baseSpawnRate = 4f;
    [Tooltip("Spawn rate gets faster each wave by this amount (min applied).")]
    [SerializeField] private float spawnRateDecreasePerWave = 0.35f;
    [SerializeField] private float minSpawnRate = 1f;

    [Header("Wave UI")]
    [SerializeField] private TMP_Text waveText;
    [Tooltip("Banner shown when a wave starts. If null, created at runtime.")]
    [SerializeField] private TMP_Text waveBannerText;
    [Tooltip("Seconds the wave banner is visible.")]
    [SerializeField] private float waveBannerDuration = 1.5f;
    [Tooltip("If a wave isn't cleared in this time, advance anyway (safety).")]
    [SerializeField] private float waveTimeoutSeconds = 45f;

    [Header("PSG1 Optimization")]
    [SerializeField] private float minDistanceFromPlayerToSpawn = 3f;

    [Header("Archetypes")]
    [Tooltip("Optional. Mix of archetypes to spawn. If empty, uses prefab defaults. Wave 1–2 default only; wave 3+ mixes.")]
    [SerializeField] private EnemyArchetype[] spawnArchetypes;
    [Tooltip("Waves before archetype mix kicks in.")]
    [SerializeField] private int archetypeMixStartWave = 3;

    [Header("Target")]
    [SerializeField] private Transform _player;
    [SerializeField] private string playerTag = "Player";

    private readonly List<GameObject> _spawnedEnemies = new List<GameObject>();
    private TMP_Text _runtimeWaveBanner;
    private float _spawnTimer;
    private int _currentWave = 1;
    private float _waveTimer;
    private bool _waveClearedThisWave = true;
    private int _enemiesToSpawnThisWave;
    private int _enemiesSpawnedThisWave;
    private float _currentSpawnRate;

    private void Awake()
    {
        if (_player == null && !string.IsNullOrEmpty(playerTag))
        {
            var go = GameObject.FindWithTag(playerTag);
            if (go != null) _player = go.transform;
        }
    }

    private void Start()
    {
        BeginWave(_currentWave);
        UpdateWaveText();
    }

    private void Update()
    {
        if (Time.frameCount % 10 == 0)
            CleanupDestroyedEnemies();
        UpdateWaveText();

        if (_spawnedEnemies.Count == 0)
        {
            if (!_waveClearedThisWave)
            {
                _currentWave++;
                BeginWave(_currentWave);
                UpdateWaveText();
                _waveClearedThisWave = true;
            }
            _waveTimer = 0f;
        }
        else
        {
            _waveClearedThisWave = false;
            float dt = Mathf.Min(Time.deltaTime, 1f);
            _waveTimer += dt;
            if (_waveTimer >= waveTimeoutSeconds)
            {
                _currentWave++;
                BeginWave(_currentWave);
                UpdateWaveText();
                _waveTimer = 0f;
                _waveClearedThisWave = true;
            }
        }

        if (spawnPoints == null || spawnPoints.Length == 0 || enemyPrefab == null) return;
        if (_enemiesSpawnedThisWave >= _enemiesToSpawnThisWave) return;

        _spawnTimer += Mathf.Min(Time.deltaTime, 1f);
        if (_spawnTimer < _currentSpawnRate) return;

        _spawnTimer = 0f;

        Transform point = ChooseSpawnPointSafeFromPlayer();
        if (point == null) return;

        GameObject enemy;
        if (EnemyPoolManager.Instance != null)
            enemy = EnemyPoolManager.Instance.GetEnemy(enemyPrefab, point.position, point.rotation);
        else
            enemy = Instantiate(enemyPrefab, point.position, point.rotation);
        if (enemy != null)
        {
            if (spawnArchetypes != null && spawnArchetypes.Length > 0 && _currentWave >= archetypeMixStartWave)
            {
                var arch = spawnArchetypes[Random.Range(0, spawnArchetypes.Length)];
                var ai = enemy.GetComponent<PSG1_EnemyAI>();
                if (ai != null && arch != null)
                    ai.SetArchetype(arch);
            }
            _spawnedEnemies.Add(enemy);
            _enemiesSpawnedThisWave++;
        }
    }

    private void BeginWave(int wave)
    {
        _enemiesToSpawnThisWave = Mathf.Min(baseEnemiesPerWave + (wave - 1) * enemiesPerWaveIncrement, maxEnemiesPerWave);
        _enemiesSpawnedThisWave = 0;
        _currentSpawnRate = Mathf.Max(baseSpawnRate - (wave - 1) * spawnRateDecreasePerWave, minSpawnRate);
        ShowWaveBanner(wave);
    }

    private void ShowWaveBanner(int wave)
    {
        TMP_Text banner = waveBannerText;
        if (banner == null)
            banner = _runtimeWaveBanner ??= CreateWaveBannerAtRuntime();
        if (banner != null)
            StartCoroutine(ShowWaveBannerRoutine(banner, wave));
    }

    private TMP_Text CreateWaveBannerAtRuntime()
    {
        var canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return null;

        GameObject go = new GameObject("WaveBanner");
        go.transform.SetParent(canvas.transform, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(600f, 120f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font != null) tmp.font = font;
        tmp.fontSize = 72f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.9f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        go.SetActive(false);
        return tmp;
    }

    private IEnumerator ShowWaveBannerRoutine(TMP_Text banner, int wave)
    {
        banner.text = $"WAVE {wave}";
        banner.gameObject.SetActive(true);
        yield return new WaitForSeconds(waveBannerDuration);
        if (banner != null)
            banner.gameObject.SetActive(false);
    }

    private void UpdateWaveText()
    {
        if (waveText == null) return;
        // Left in whole wave = not yet spawned + still alive
        int remaining = (_enemiesToSpawnThisWave - _enemiesSpawnedThisWave) + _spawnedEnemies.Count;
        waveText.text = $"Wave {_currentWave}  |  Enemies: {remaining} / {_enemiesToSpawnThisWave}";
    }

    private void CleanupDestroyedEnemies()
    {
        _spawnedEnemies.RemoveAll(e => e == null || !e.activeInHierarchy);
    }

    /// <summary>
    /// PSG1 Safety: returns a spawn point that is at least minDistanceFromPlayerToSpawn from the player, or null to skip this cycle.
    /// </summary>
    private Transform ChooseSpawnPointSafeFromPlayer()
    {
        if (_player == null) return spawnPoints[Random.Range(0, spawnPoints.Length)];

        Vector3 playerPos = _player.position;
        float minDistSq = minDistanceFromPlayerToSpawn * minDistanceFromPlayerToSpawn;

        List<Transform> valid = new List<Transform>();
        foreach (Transform t in spawnPoints)
        {
            if (t == null) continue;
            float distSq = (t.position - playerPos).sqrMagnitude;
            if (distSq >= minDistSq)
                valid.Add(t);
        }

        if (valid.Count == 0) return null;
        return valid[Random.Range(0, valid.Count)];
    }
}
