using UnityEngine;
using TMPro;

/// <summary>
/// Single row in the Controls panel: Action | Key. Assign actionText and keyText in Inspector.
/// </summary>
public class ControlsRowUI : MonoBehaviour
{
    [SerializeField] private TMP_Text actionText;
    [SerializeField] private TMP_Text keyText;

    public void SetRow(string action, string key)
    {
        if (actionText != null) actionText.text = action;
        if (keyText != null) keyText.text = key;
    }
}
