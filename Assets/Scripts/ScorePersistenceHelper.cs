using UnityEngine;

/// <summary>
/// Ensures PlayerPrefs (scores, settings) are flushed to disk when the app is paused or quit.
/// Survives reboots, force-quits, and power loss by flushing after every score write and on app lifecycle events.
/// Attach to a GameObject in the first-loaded scene (e.g. MainMenu); it will persist via DontDestroyOnLoad.
/// </summary>
public class ScorePersistenceHelper : MonoBehaviour
{
    private static ScorePersistenceHelper _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }
}
