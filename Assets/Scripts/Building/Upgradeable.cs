using UnityEngine;

public class Upgradeable : MonoBehaviour
{
    [SerializeField] int maxLevel = 3;
    [SerializeField] int baseWoodCost = 5;
    [SerializeField] float costMultiplier = 1.5f;
    [SerializeField] float statMultiplier = 0.5f;

    int currentLevel;

    public int CurrentLevel => currentLevel;
    public int MaxLevel => maxLevel;
    public bool CanUpgrade => currentLevel < maxLevel;

    public int GetUpgradeCost()
    {
        return Mathf.RoundToInt(baseWoodCost * Mathf.Pow(costMultiplier, currentLevel));
    }

    public bool TryUpgrade()
    {
        if (!CanUpgrade) return false;

        var pm = ProgressionManager.Instance;
        if (pm != null && !pm.IsUpgradeUnlocked()) return false;

        int cost = GetUpgradeCost();
        var rm = ResourceManager.Instance;
        if (rm == null || !rm.CanAfford(cost, 0)) return false;

        rm.Spend(cost, 0);
        currentLevel++;
        ApplyUpgrade();
        return true;
    }

    void ApplyUpgrade()
    {
        float bonus = 1f + currentLevel * statMultiplier;

        var dmg = GetComponent<Damageable>();
        if (dmg != null)
        {
            float newMax = dmg.MaxHP * (1f + statMultiplier);
            dmg.Init(newMax);
        }

        var ballista = GetComponent<Ballista>();
        if (ballista != null)
            ballista.ApplyDamageMultiplier(bonus);

        var gen = GetComponent<ResourceGenerator>();
        if (gen != null)
            gen.ApplyRateMultiplier(bonus);

        SpawnUpgradeFX();
    }

    void SpawnUpgradeFX()
    {
        var fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "UpgradeFX";
        fx.transform.position = transform.position + Vector3.up * 1f;
        fx.transform.localScale = Vector3.one * 0.2f;
        fx.GetComponent<Collider>().enabled = false;
        var rend = fx.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        rend.material.color = new Color(0.3f, 1f, 0.5f, 0.8f);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fx.AddComponent<ExpandAndFade>();
    }
}
