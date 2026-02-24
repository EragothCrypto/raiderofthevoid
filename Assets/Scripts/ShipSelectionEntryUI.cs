using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One ship entry in the selection panel. Assign Image, nameText, statusText, selectButton in Inspector.
/// Locked ships are tinted gray/transparent.
/// </summary>
public class ShipSelectionEntryUI : MonoBehaviour
{
    [SerializeField] private Image shipImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button selectButton;
    [SerializeField] private Image padlockIcon;
    [Tooltip("Optional. Shown when this ship is selected (e.g. border/frame image).")]
    [SerializeField] private GameObject selectionHighlight;

    private static readonly Color LockedColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
    private static readonly string[] BorderChildNames = { "Border", "SelectionBorder", "SelectionHighlight", "Frame", "Highlight" };
    private RectTransform _rectTransform;

    public void SetShip(ShipData ship, int index, bool unlocked, bool isSelected, Action onSelectionChanged = null)
    {
        if (ship == null) { SetEmpty(); return; }

        gameObject.SetActive(true);

        if (shipImage != null)
        {
            shipImage.sprite = ship.shipSprite;
            shipImage.color = unlocked ? Color.white : LockedColor;
        }

        if (nameText != null)
        {
            nameText.textWrappingMode = TextWrappingModes.Normal;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            nameText.text = ship.displayName;
        }

        bool isNFTGated = ship.unlockType == ShipData.ShipUnlockType.NFT && ship.requiresPlayer1Or2NFT;
        if (statusText != null)
        {
            statusText.textWrappingMode = TextWrappingModes.Normal;
            statusText.overflowMode = TextOverflowModes.Ellipsis;
            if (unlocked)
                statusText.text = isSelected ? "Selected" : "";
            else
                statusText.text = isNFTGated ? "NFT Holder Only" : $"Locked - {ship.unlockCost} pts";
        }

        if (padlockIcon != null)
            padlockIcon.gameObject.SetActive(isNFTGated && !unlocked);

        GameObject highlight = selectionHighlight ?? ResolveBorderChild();
        if (highlight != null)
            highlight.SetActive(isSelected);
        else if (shipImage != null)
            SetOutlineHighlight(shipImage.gameObject, isSelected);

        if (selectButton != null)
        {
            selectButton.interactable = unlocked;
            selectButton.onClick.RemoveAllListeners();
            int idx = index;
            Action callback = onSelectionChanged;
            selectButton.onClick.AddListener(() => OnSelect(idx, callback));
        }
    }

    public void SetEmpty()
    {
        gameObject.SetActive(false);
    }

    private GameObject ResolveBorderChild()
    {
        foreach (string name in BorderChildNames)
        {
            Transform t = transform.Find(name);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    private void OnSelect(int index, Action onSelectionChanged)
    {
        ShipSelectionManager.SetSelectedShip(index);
        onSelectionChanged?.Invoke();
        StartCoroutine(PlaySelectFeedback());
    }

    private static void SetOutlineHighlight(GameObject target, bool on)
    {
        var outline = target.GetComponent<Outline>();
        if (on)
        {
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 1f, 1f, 0.8f);
            outline.effectDistance = new Vector2(3, 3);
        }
        else if (outline != null)
        {
            Destroy(outline);
        }
    }

    private IEnumerator PlaySelectFeedback()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();
        if (_rectTransform == null) yield break;

        Vector3 orig = _rectTransform.localScale;
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime * 12f;
            float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.08f;
            _rectTransform.localScale = orig * s;
            yield return null;
        }
        _rectTransform.localScale = orig;
    }
}
