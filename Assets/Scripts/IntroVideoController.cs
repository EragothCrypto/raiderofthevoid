using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

/// <summary>
/// Plays an intro video and loads Main Menu when it finishes.
/// Uses RawImage + RenderTexture for reliable fullscreen playback (avoids black screen issues).
/// Add this script to any GameObject in RotV_Intro. Optionally add a VideoPlayer and assign the clip;
/// otherwise assign the clip on this component. Creates VideoPlayer at runtime if missing.
/// </summary>
public class IntroVideoController : MonoBehaviour
{
    [SerializeField] private VideoClip videoClip;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private VideoPlayer _videoPlayer;
    private RenderTexture _renderTexture;

    private void Awake()
    {
        _videoPlayer = GetComponent<VideoPlayer>();
        if (_videoPlayer == null)
            _videoPlayer = gameObject.AddComponent<VideoPlayer>();

        if (videoClip == null)
        {
            videoClip = _videoPlayer.clip;
        }
        if (videoClip == null)
        {
            Debug.LogWarning("[IntroVideoController] No video clip assigned. Assign in IntroVideoController or VideoPlayer. Loading Main Menu.", this);
            LoadMainMenu();
            return;
        }

        SetupVideoPlayer();
    }

    private void SetupVideoPlayer()
    {
        // Use RenderTexture + RawImage for reliable display (avoids Camera render mode black screen)
        var canvas = FindFirstObjectByType<Canvas>();
        UnityEngine.UI.RawImage rawImage = null;
        if (canvas != null)
        {
            var rt = canvas.transform as RectTransform;
            if (rt != null && rt.localScale == Vector3.zero)
                rt.localScale = Vector3.one;
            rawImage = canvas.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
            if (rawImage == null)
                rawImage = CreateFullscreenRawImage(canvas.transform);
        }
        else
        {
            var go = new GameObject("VideoCanvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<UnityEngine.UI.CanvasScaler>();
            go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            rawImage = CreateFullscreenRawImage(go.transform);
        }

        int width = Screen.width;
        int height = Screen.height;
        _renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
        _renderTexture.Create();

        _videoPlayer.source = VideoSource.VideoClip;
        _videoPlayer.clip = videoClip;
        _videoPlayer.renderMode = VideoRenderMode.RenderTexture;
        _videoPlayer.targetTexture = _renderTexture;
        _videoPlayer.isLooping = false;
        _videoPlayer.playOnAwake = true;
        _videoPlayer.Prepare();

        rawImage.texture = _renderTexture;
        rawImage.color = Color.white;

        _videoPlayer.prepareCompleted += OnPrepareCompleted;
        _videoPlayer.loopPointReached += OnLoopPointReached;
    }

    private UnityEngine.UI.RawImage CreateFullscreenRawImage(Transform parent)
    {
        var go = new GameObject("VideoDisplay");
        go.transform.SetParent(parent, false);

        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var rawImage = go.AddComponent<UnityEngine.UI.RawImage>();
        rawImage.color = Color.white;
        return rawImage;
    }

    private void OnPrepareCompleted(VideoPlayer vp)
    {
        vp.Play();
    }

    private void OnLoopPointReached(VideoPlayer vp)
    {
        LoadMainMenu();
    }

    private void LoadMainMenu()
    {
        if (_videoPlayer != null)
        {
            _videoPlayer.prepareCompleted -= OnPrepareCompleted;
            _videoPlayer.loopPointReached -= OnLoopPointReached;
            _videoPlayer.Stop();
        }
        if (_renderTexture != null)
        {
            _renderTexture.Release();
            Destroy(_renderTexture);
        }
        SceneManager.LoadScene(mainMenuSceneName);
    }

    private void OnDestroy()
    {
        if (_renderTexture != null)
        {
            _renderTexture.Release();
        }
    }
}
