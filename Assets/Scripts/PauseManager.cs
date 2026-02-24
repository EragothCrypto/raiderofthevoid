using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Listens for Pause input and toggles PauseOverlay. Does not pause when game is over.
/// </summary>
public class PauseManager : MonoBehaviour
{
    [SerializeField] private PauseOverlay pauseOverlay;

    private @PSG1_Input _input;

    private void Awake()
    {
        if (_input == null)
            _input = new @PSG1_Input();
    }

    private void OnEnable()
    {
        _input.Player.Pause.performed += OnPausePerformed;
        _input.Player.Enable();
    }

    private void OnDisable()
    {
        _input.Player.Pause.performed -= OnPausePerformed;
        _input.Player.Disable();
    }

    private void OnDestroy()
    {
        _input?.Dispose();
    }

    private void OnPausePerformed(InputAction.CallbackContext _)
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            return;
        if (pauseOverlay == null)
            return;

        if (PauseOverlay.IsVisible)
            pauseOverlay.Hide();
        else
            pauseOverlay.Show();
    }
}
