using UnityEngine;

public static class ShipSelectionManager
{
    private const string SelectedShipKey = "RaiderOfTheVoid_SelectedShip";
    private const string HighScoreKey = "RaiderOfTheVoid_HighScore";

    public static int GetSelectedShipIndex()
    {
        return PlayerPrefs.GetInt(SelectedShipKey, 0);
    }

    public static void SetSelectedShip(int index)
    {
        PlayerPrefs.SetInt(SelectedShipKey, index);
        PlayerPrefs.Save();
    }

    public static void SetSelectedShip(string shipId)
    {
        // Caller must pass allShips to resolve; use SetSelectedShip(int) after finding index
        PlayerPrefs.SetString(SelectedShipKey + "_Id", shipId);
        PlayerPrefs.Save();
    }

    public static bool IsShipUnlocked(ShipData ship)
    {
        if (ship == null) return false;
        if (ship.unlockType == ShipData.ShipUnlockType.NFT && ship.requiresPlayer1Or2NFT)
            return PSG1NFTService.Instance != null && PSG1NFTService.Instance.CachedHasAccess;
        int highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        return highScore >= ship.unlockCost;
    }

    public static ShipData GetSelectedShipData(ShipData[] allShips, ShipData defaultShip)
    {
        if (allShips == null || allShips.Length == 0)
            return defaultShip;

        int index = GetSelectedShipIndex();
        if (index < 0 || index >= allShips.Length)
            return defaultShip;

        ShipData selected = allShips[index];
        if (selected == null || !IsShipUnlocked(selected))
            return defaultShip;

        return selected;
    }
}
