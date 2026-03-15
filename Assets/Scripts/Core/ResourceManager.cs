using UnityEngine;
using System;

public enum ResourceType { Wood, Oil, Scrap }

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Starting Resources")]
    [SerializeField] int startWood = 20;
    [SerializeField] int startOil = 25;
    [SerializeField] int startScrap = 0;

    [Header("Storage Caps")]
    [SerializeField] int maxWood = 60;
    [SerializeField] int maxOil = 50;
    [SerializeField] int maxScrap = 20;

    [Header("Daily Income (each new day)")]
    [SerializeField] int dailyWood = 5;
    [SerializeField] int dailyOil = 3;

    readonly int[] resources = new int[3];
    readonly int[] caps = new int[3];

    public event Action<ResourceType, int> OnResourceChanged;

    public int Wood => resources[0];
    public int Oil => resources[1];
    public int Scrap => resources[2];

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        caps[0] = maxWood; caps[1] = maxOil; caps[2] = maxScrap;
        resources[0] = startWood; resources[1] = startOil; resources[2] = startScrap;
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnStateChanged;
    }

    void OnStateChanged(GameState prev, GameState next)
    {
        if (next == GameState.Day && prev == GameState.Dawn)
        {
            Add(ResourceType.Wood, dailyWood);
            Add(ResourceType.Oil, dailyOil);
        }
    }

    public int Get(ResourceType type) => resources[(int)type];

    public bool CanAfford(ResourceType type, int amount) => resources[(int)type] >= amount;

    public bool CanAfford(int wood, int oil, int scrap = 0)
        => resources[0] >= wood && resources[1] >= oil && resources[2] >= scrap;

    public void Add(ResourceType type, int amount)
    {
        int i = (int)type;
        resources[i] = Mathf.Min(resources[i] + amount, caps[i]);
        OnResourceChanged?.Invoke(type, resources[i]);
    }

    public bool Spend(ResourceType type, int amount)
    {
        int i = (int)type;
        if (resources[i] < amount) return false;
        resources[i] -= amount;
        OnResourceChanged?.Invoke(type, resources[i]);
        return true;
    }

    public bool Spend(int wood, int oil, int scrap = 0)
    {
        if (!CanAfford(wood, oil, scrap)) return false;
        resources[0] -= wood;
        resources[1] -= oil;
        resources[2] -= scrap;
        OnResourceChanged?.Invoke(ResourceType.Wood, resources[0]);
        OnResourceChanged?.Invoke(ResourceType.Oil, resources[1]);
        OnResourceChanged?.Invoke(ResourceType.Scrap, resources[2]);
        return true;
    }

    public void AddStorageBonus(int woodBonus, int oilBonus, int scrapBonus)
    {
        caps[0] += woodBonus; caps[1] += oilBonus; caps[2] += scrapBonus;
    }
}
