using UnityEngine;
using System;
using System.Collections.Generic;

public class ProgressionManager : MonoBehaviour
{
    public static ProgressionManager Instance { get; private set; }

    [SerializeField] ProgressionData data;

    readonly HashSet<BuildingType> unlockedBuildings = new();
    readonly HashSet<string> unlockedAbilities = new();

    public event Action<string> OnUnlockNotification;

    void Awake()
    {
        Instance = this;
    }

    public void SetData(ProgressionData progressionData)
    {
        data = progressionData;
    }

    void Start()
    {
        if (data != null)
            ApplyTiersUpToNight(0);
        else
            UnlockEverything();

        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnGameStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnGameStateChanged;
    }

    void OnGameStateChanged(GameState prev, GameState next)
    {
        if (next == GameState.Dawn || next == GameState.Day)
        {
            int night = GameManager.Instance != null ? GameManager.Instance.CurrentNight : 0;
            ApplyTiersUpToNight(night);
        }
    }

    void ApplyTiersUpToNight(int night)
    {
        if (data == null) return;

        foreach (var tier in data.tiers)
        {
            if (tier.nightRequired > night) continue;

            bool newUnlock = false;

            if (tier.unlockedBuildings != null)
            {
                foreach (var b in tier.unlockedBuildings)
                {
                    if (unlockedBuildings.Add(b))
                        newUnlock = true;
                }
            }

            if (tier.unlockedAbilities != null)
            {
                foreach (var a in tier.unlockedAbilities)
                {
                    if (unlockedAbilities.Add(a))
                        newUnlock = true;
                }
            }

            if (newUnlock && !string.IsNullOrEmpty(tier.notificationText))
                OnUnlockNotification?.Invoke(tier.notificationText);
        }
    }

    public bool IsBuildingUnlocked(BuildingType type)
    {
        return unlockedBuildings.Contains(type);
    }

    public bool IsAbilityUnlocked(string abilityId)
    {
        return unlockedAbilities.Contains(abilityId);
    }

    public bool IsUpgradeUnlocked()
    {
        return unlockedAbilities.Contains("Upgrade");
    }

    public IReadOnlyCollection<BuildingType> UnlockedBuildings => unlockedBuildings;
    public IReadOnlyCollection<string> UnlockedAbilities => unlockedAbilities;

    void UnlockEverything()
    {
        foreach (BuildingType bt in System.Enum.GetValues(typeof(BuildingType)))
            unlockedBuildings.Add(bt);
        unlockedAbilities.Add("FireArrow");
        unlockedAbilities.Add("Upgrade");
    }
}
