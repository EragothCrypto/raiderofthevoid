using UnityEngine;
using UnityEditor;

public static class CreateDefaultShips
{
    [MenuItem("Raider of the Void/Create Default Ship Assets")]
    public static void Create()
    {
        const string folder = "Assets/ScriptableObjects";
        if (!AssetDatabase.IsValidFolder("Assets"))
            return;
        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");

        var bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Bullet.prefab");

        var defaultShip = ScriptableObject.CreateInstance<ShipData>();
        defaultShip.shipId = "default";
        defaultShip.displayName = "Default Scout";
        defaultShip.shipSprite = LoadSprite("Assets/Images/PlayerShip.png");
        defaultShip.unlockCost = 0;
        defaultShip.bulletPrefab = bulletPrefab;
        defaultShip.fireCooldown = 0.2f;
        defaultShip.bulletDamage = 10;
        defaultShip.moveSpeed = 5f;
        defaultShip.dashForce = 25f;
        defaultShip.dashDuration = 0.12f;
        defaultShip.dashCooldown = 0.5f;
        defaultShip.rotationSpeed = 10f;
        defaultShip.bankAmount = 15f;
        defaultShip.maxHealth = 100;
        defaultShip.pulseAmplitude = 0.3f;
        defaultShip.pulseFrequency = 5f;
        AssetDatabase.CreateAsset(defaultShip, $"{folder}/DefaultShip.asset");

        var corvette = ScriptableObject.CreateInstance<ShipData>();
        corvette.shipId = "corvette";
        corvette.displayName = "B01 Corvette";
        corvette.shipSprite = LoadSprite("Assets/Images/Ships/B01-Corvette.png");
        corvette.unlockCost = 5000;
        corvette.bulletPrefab = bulletPrefab;
        corvette.fireCooldown = 0.25f;
        corvette.bulletDamage = 15;
        corvette.moveSpeed = 4f;
        corvette.dashForce = 20f;
        corvette.dashDuration = 0.15f;
        corvette.dashCooldown = 0.6f;
        corvette.rotationSpeed = 8f;
        corvette.bankAmount = 8f;
        corvette.maxHealth = 120;
        corvette.pulseAmplitude = 0.2f;
        corvette.pulseFrequency = 4f;
        AssetDatabase.CreateAsset(corvette, $"{folder}/B01-Corvette.asset");

        var kingRaider = ScriptableObject.CreateInstance<ShipData>();
        kingRaider.shipId = "kingraider";
        kingRaider.displayName = "X01 King Raider";
        kingRaider.shipSprite = LoadSprite("Assets/Images/Ships/X01-KingRaider.png");
        kingRaider.unlockCost = 15000;
        kingRaider.bulletPrefab = bulletPrefab;
        kingRaider.fireCooldown = 0.15f;
        kingRaider.bulletDamage = 8;
        kingRaider.moveSpeed = 6f;
        kingRaider.dashForce = 30f;
        kingRaider.dashDuration = 0.1f;
        kingRaider.dashCooldown = 0.4f;
        kingRaider.rotationSpeed = 12f;
        kingRaider.bankAmount = 20f;
        kingRaider.maxHealth = 80;
        kingRaider.pulseAmplitude = 0.4f;
        kingRaider.pulseFrequency = 6f;
        AssetDatabase.CreateAsset(kingRaider, $"{folder}/X01-KingRaider.asset");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Created DefaultShip, B01-Corvette, X01-KingRaider in Assets/ScriptableObjects");
    }

    private static Sprite LoadSprite(string path)
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (var o in assets)
            if (o is Sprite s) return s;
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
