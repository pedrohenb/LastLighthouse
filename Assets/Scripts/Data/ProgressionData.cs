using UnityEngine;

[System.Serializable]
public struct ProgressionTier
{
    [Tooltip("Survive this many nights to unlock")]
    public int nightRequired;
    public BuildingType[] unlockedBuildings;
    public string[] unlockedAbilities;
    [TextArea] public string notificationText;
}

[CreateAssetMenu(fileName = "ProgressionData", menuName = "LastLighthouse/ProgressionData")]
public class ProgressionData : ScriptableObject
{
    [Tooltip("Tiers should be ordered by nightRequired ascending")]
    public ProgressionTier[] tiers = new ProgressionTier[]
    {
        new()
        {
            nightRequired = 0,
            unlockedBuildings = new[] { BuildingType.Wall, BuildingType.WoodCamp, BuildingType.OilStill },
            unlockedAbilities = new[] { "FireArrow" },
            notificationText = "Basic defenses available"
        },
        new()
        {
            nightRequired = 1,
            unlockedBuildings = new[] { BuildingType.Ballista },
            unlockedAbilities = System.Array.Empty<string>(),
            notificationText = "Ballista unlocked!"
        },
        new()
        {
            nightRequired = 2,
            unlockedBuildings = new[] { BuildingType.SpikeTrap },
            unlockedAbilities = System.Array.Empty<string>(),
            notificationText = "Spike Traps unlocked!"
        },
        new()
        {
            nightRequired = 3,
            unlockedBuildings = new[] { BuildingType.BeaconTower },
            unlockedAbilities = System.Array.Empty<string>(),
            notificationText = "Beacon Tower unlocked!"
        },
        new()
        {
            nightRequired = 4,
            unlockedBuildings = new[] { BuildingType.Storage },
            unlockedAbilities = new[] { "Upgrade" },
            notificationText = "Storage & Upgrades unlocked!"
        }
    };
}
