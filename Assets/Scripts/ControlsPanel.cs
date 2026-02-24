using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Controls overlay panel. Shows How to Play, Action | Key rows. Hides mainPanel when shown.
/// </summary>
public class ControlsPanel : MonoBehaviour
{
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private RectTransform rowContainer;
    [SerializeField] private GameObject rowPrefab;
    [Tooltip("Alternative to rowPrefab: assign a row template from the scene (e.g. inactive child).")]
    [SerializeField] private GameObject rowTemplate;
    [Tooltip("Optional. How to Play text block above the control bindings.")]
    [SerializeField] private TMP_Text howToPlayText;

    private const string HowToPlayContent = @"<b>HOW TO PLAY</b>

Survive waves of enemy ships and score points by destroying them. Chain kills for combo bonuses. Unlock new ships with high scores or NFT ownership.

<b>SONAR</b>
Automatically pings every few seconds. Reveals hidden enemies and marks them as red blips on the minimap for 1.5 seconds. Use it to scout threats before they spot you.";

    private static readonly (string action, string key)[] ControlEntries =
    {
        ("Move", "Left Stick / WASD"),
        ("Aim", "Right Stick / Mouse"),
        ("Shoot", "Right Trigger / Left Mouse"),
        ("Dash", "A / X / Space"),
        ("Pause", "Escape / Start"),
    };

    private readonly List<GameObject> _spawnedRows = new List<GameObject>();

    private void Awake()
    {
        if (backButton != null)
            backButton.onClick.AddListener(OnBack);
    }

    public void Show()
    {
        if (mainPanel != null)
            mainPanel.SetActive(false);
        gameObject.SetActive(true);
        RefreshHowToPlay();
        PopulateRows();
    }

    private void RefreshHowToPlay()
    {
        if (howToPlayText != null)
            howToPlayText.text = HowToPlayContent;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void PopulateRows()
    {
        ClearRows();
        GameObject source = rowPrefab != null ? rowPrefab : rowTemplate;
        if (rowContainer == null || source == null) return;

        foreach (var (action, key) in ControlEntries)
        {
            GameObject row = Instantiate(source, rowContainer);
            row.SetActive(true);
            var rowUI = row.GetComponent<ControlsRowUI>();
            if (rowUI != null)
                rowUI.SetRow(action, key);
            _spawnedRows.Add(row);
        }
    }

    private void ClearRows()
    {
        foreach (var row in _spawnedRows)
        {
            if (row != null)
                Destroy(row);
        }
        _spawnedRows.Clear();
    }

    private void OnBack()
    {
        Hide();
        if (mainPanel != null)
            mainPanel.SetActive(true);
    }
}
