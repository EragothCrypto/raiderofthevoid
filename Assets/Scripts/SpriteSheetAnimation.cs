using UnityEngine;

/// <summary>
/// Plays through an array of sprites at a fixed frame rate. Use for sprite-sheet or frame-by-frame effects (e.g. death explosion).
/// Destroys the GameObject when the animation finishes (if not looping).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteSheetAnimation : MonoBehaviour
{
    [Tooltip("Frames in order. Assign sprites from a sliced sprite sheet or individual images.")]
    [SerializeField] private Sprite[] frames;

    [Tooltip("Frames per second. Higher = faster animation.")]
    [SerializeField] private float framesPerSecond = 12f;

    [Tooltip("If true, loops forever. If false, destroys when done (e.g. one-shot death effect).")]
    [SerializeField] private bool loop;

    [Tooltip("Rotation for top-down camera: sprite lies flat in XZ. Set false if using a different setup.")]
    [SerializeField] private bool flatForTopDown = true;

    [Tooltip("Sorting order so effect renders above floor/characters.")]
    [SerializeField] private int sortingOrder = 25;

    private SpriteRenderer _sr;
    private float _frameTimer;
    private int _currentIndex;

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (flatForTopDown)
            transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        if (_sr != null)
            _sr.sortingOrder = sortingOrder;
    }

    private void OnEnable()
    {
        _frameTimer = 0f;
        _currentIndex = 0;
        UpdateSprite();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;

        _frameTimer += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(0.001f, framesPerSecond);

        while (_frameTimer >= frameDuration)
        {
            _frameTimer -= frameDuration;
            _currentIndex++;
            if (_currentIndex >= frames.Length)
            {
                if (loop)
                    _currentIndex = 0;
                else
                {
                    Destroy(gameObject);
                    return;
                }
            }
            UpdateSprite();
        }
    }

    private void UpdateSprite()
    {
        if (_sr == null || frames == null || frames.Length == 0) return;
        int idx = Mathf.Clamp(_currentIndex, 0, frames.Length - 1);
        if (frames[idx] != null)
            _sr.sprite = frames[idx];
    }
}
