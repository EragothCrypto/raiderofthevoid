using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Self-contained ship selection UI. Assign allShips and entry UIs. Locked ships are tinted gray.
/// Uses 3x3 grid layout for clear visibility of all ships.
/// </summary>
public class ShipSelectPanel : MonoBehaviour
{
    [SerializeField] private ShipData[] allShips;
    [SerializeField] private ShipSelectionEntryUI[] entries;
    [Tooltip("Container for ship entries. If null, uses parent of first entry. Will be configured with GridLayoutGroup (3 columns).")]
    [SerializeField] private RectTransform entriesContainer;
    [SerializeField] private Button backButton;
    [SerializeField] private Button retryCheckButton;
    [SerializeField] private GameObject mainPanel;

    [Header("Grid Layout")]
    [SerializeField] private int gridColumns = 3;
    [SerializeField] private Vector2 cellSize = new Vector2(350f, 260f);
    [SerializeField] private Vector2 spacing = new Vector2(24f, 24f);
    [SerializeField] private RectOffset gridPadding;

    private void Awake()
    {
        SetupGridLayout();
        if (backButton != null)
            backButton.onClick.AddListener(OnBack);
        if (retryCheckButton != null)
            retryCheckButton.onClick.AddListener(OnRetryCheck);
    }

    private void SetupGridLayout()
    {
        RectTransform container = entriesContainer;
        if (container == null && entries != null && entries.Length > 0 && entries[0] != null)
            container = entries[0].transform.parent as RectTransform;
        if (container == null) return;

        var vlg = container.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) DestroyImmediate(vlg);

        var grid = container.GetComponent<GridLayoutGroup>();
        if (grid == null) grid = container.gameObject.AddComponent<GridLayoutGroup>();

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = gridColumns;
        grid.cellSize = cellSize;
        grid.spacing = spacing;
        grid.padding = gridPadding != null ? gridPadding : new RectOffset(250, 20, 20, 20);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;

        if (entries != null)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null)
                    entries[i].transform.SetSiblingIndex(i);
            }
        }
    }

    private void OnEnable()
    {
        if (PSG1NFTService.Instance != null)
            PSG1NFTService.Instance.OnNFTCheckComplete += RefreshEntries;
    }

    private void OnDisable()
    {
        if (PSG1NFTService.Instance != null)
            PSG1NFTService.Instance.OnNFTCheckComplete -= RefreshEntries;
    }

    public void Show()
    {
        if (mainPanel != null)
            mainPanel.SetActive(false);
        gameObject.SetActive(true);
        RefreshEntries();
        RefreshRetryButton();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void RefreshEntries()
    {
        if (allShips == null || entries == null) return;

        int selectedIndex = ShipSelectionManager.GetSelectedShipIndex();

        for (int i = 0; i < entries.Length; i++)
        {
            bool hasShip = i < allShips.Length && allShips[i] != null;
            if (hasShip)
            {
                ShipData ship = allShips[i];
                bool unlocked = ShipSelectionManager.IsShipUnlocked(ship);
                entries[i].SetShip(ship, i, unlocked, selectedIndex == i, RefreshEntries);
            }
            else
            {
                entries[i].SetEmpty();
            }
        }
        RefreshRetryButton();
    }

    private void RefreshRetryButton()
    {
        if (retryCheckButton == null) return;
        bool hasNFTShip = HasAnyNFTGatedShip();
        bool showRetry = hasNFTShip && PSG1NFTService.Instance != null &&
            (PSG1NFTService.Instance.DidTimeout || !PSG1NFTService.Instance.IsCheckComplete);
        retryCheckButton.gameObject.SetActive(showRetry);
    }

    private bool HasAnyNFTGatedShip()
    {
        if (allShips == null) return false;
        foreach (var ship in allShips)
        {
            if (ship != null && ship.unlockType == ShipData.ShipUnlockType.NFT && ship.requiresPlayer1Or2NFT)
                return true;
        }
        return false;
    }

    private void OnRetryCheck()
    {
        if (PSG1NFTService.Instance != null)
        {
            PSG1NFTService.Instance.CheckOwnershipAsync();
        }
    }

    private void OnBack()
    {
        Hide();
        if (mainPanel != null)
            mainPanel.SetActive(true);
    }
}
