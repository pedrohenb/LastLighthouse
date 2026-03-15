using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public enum BuildingType { Wall, Ballista, OilStill, WoodCamp, SpikeTrap, BeaconTower, Storage }

public class BuildingPlacer : MonoBehaviour
{
    public static BuildingPlacer Instance { get; private set; }

    [Header("Build Costs (wood, oil, scrap)")]
    [SerializeField] int wallWoodCost = 5;
    [SerializeField] int ballistaWoodCost = 10;
    [SerializeField] int ballistaScrapCost = 5;
    [SerializeField] int oilStillWoodCost = 10;
    [SerializeField] int woodCampWoodCost = 8;
    [SerializeField] int spikeTrapWoodCost = 3;
    [SerializeField] int spikeTrapScrapCost = 2;
    [SerializeField] int beaconWoodCost = 6;
    [SerializeField] int beaconOilCost = 3;
    [SerializeField] int storageWoodCost = 12;

    [Header("Building Stats")]
    [SerializeField] float wallHP = 100f;
    [SerializeField] float ballistaHP = 60f;
    [SerializeField] float oilGenRate = 0.25f;
    [SerializeField] float woodGenRate = 0.5f;
    [SerializeField] float spikeTrapDamage = 15f;
    [SerializeField] float spikeTrapSlow = 0.4f;
    [SerializeField] int spikeTrapUses = 8;

    [Header("Placement")]
    [SerializeField] float padDetectRange = 4f;
    [SerializeField] float highlightSize = 1.4f;

    [Header("3D Models (optional)")]
    [SerializeField] ModelLibrary models;

    readonly List<BuildPad> pads = new();

    public void SetModelLibrary(ModelLibrary lib) => models = lib;
    bool buildMenuOpen;
    BuildPad activePad;

    GameObject highlightRoot;
    Renderer highlightRend;
    Renderer highlightBorderRend;
    Light highlightLight;

    public bool IsBuildMenuOpen => buildMenuOpen;
    public BuildPad ActivePad => activePad;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        CreateHighlight();
    }

    public void RegisterPad(BuildPad pad) { if (!pads.Contains(pad)) pads.Add(pad); }
    public void UnregisterPad(BuildPad pad) => pads.Remove(pad);

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState != GameState.Day) { CloseBuildMenu(); UpdateHighlight(false, Vector3.zero); return; }

        var kb = Keyboard.current;
        if (kb == null) return;

        BuildPad nearestPad = FindNearestAvailablePad();
        bool canBuild = nearestPad != null;
        UpdateHighlight(canBuild && !buildMenuOpen, canBuild ? nearestPad.transform.position : Vector3.zero);

        if (buildMenuOpen)
        {
            if (kb.escapeKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                CloseBuildMenu();
            else
                HandleBuildSelection();
            return;
        }

        if (kb.bKey.wasPressedThisFrame && canBuild)
        {
            activePad = nearestPad;
            buildMenuOpen = true;
        }
    }

    BuildPad FindNearestAvailablePad()
    {
        var player = PlayerController.Instance;
        if (player == null) return null;

        float bestDist = padDetectRange;
        BuildPad best = null;

        foreach (var pad in pads)
        {
            if (pad == null || pad.IsOccupied) continue;
            float dist = Vector3.Distance(player.transform.position, pad.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = pad;
            }
        }

        return best;
    }

    void CreateHighlight()
    {
        highlightRoot = new GameObject("BuildHighlight");
        highlightRoot.transform.SetParent(transform, false);

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "HighlightDisc";
        disc.transform.SetParent(highlightRoot.transform, false);
        disc.transform.localScale = new Vector3(highlightSize, 0.02f, highlightSize);
        Destroy(disc.GetComponent<Collider>());
        highlightRend = disc.GetComponent<Renderer>();
        highlightRend.material = new Material(Shader.Find("Sprites/Default"));
        highlightRend.material.color = new Color(0.2f, 0.9f, 0.4f, 0.35f);
        highlightRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var border = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        border.name = "HighlightBorder";
        border.transform.SetParent(highlightRoot.transform, false);
        border.transform.localPosition = Vector3.up * 0.01f;
        border.transform.localScale = new Vector3(highlightSize * 1.15f, 0.015f, highlightSize * 1.15f);
        Destroy(border.GetComponent<Collider>());
        highlightBorderRend = border.GetComponent<Renderer>();
        highlightBorderRend.material = new Material(Shader.Find("Sprites/Default"));
        highlightBorderRend.material.color = new Color(0.3f, 1f, 0.5f, 0.5f);
        highlightBorderRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var lightObj = new GameObject("HighlightLight");
        lightObj.transform.SetParent(highlightRoot.transform, false);
        lightObj.transform.localPosition = Vector3.up * 0.6f;
        highlightLight = lightObj.AddComponent<Light>();
        highlightLight.type = LightType.Point;
        highlightLight.color = new Color(0.3f, 1f, 0.5f);
        highlightLight.intensity = 0.8f;
        highlightLight.range = 2.5f;
        highlightLight.shadows = LightShadows.None;

        highlightRoot.SetActive(false);
    }

    void UpdateHighlight(bool show, Vector3 pos)
    {
        if (highlightRoot == null) return;
        highlightRoot.SetActive(show);
        if (!show) return;

        highlightRoot.transform.position = pos + Vector3.up * 0.06f;

        float pulse = 0.75f + Mathf.Sin(Time.time * 3.5f) * 0.25f;
        Color c = new(0.2f, 0.9f, 0.4f, 0.35f * pulse);
        if (highlightRend != null) highlightRend.material.color = c;

        Color bc = new(0.3f, 1f, 0.5f, 0.5f * pulse);
        if (highlightBorderRend != null) highlightBorderRend.material.color = bc;

        if (highlightLight != null)
            highlightLight.intensity = 0.5f + pulse * 0.5f;
    }

    void HandleBuildSelection()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.digit1Key.wasPressedThisFrame) TryBuild(BuildingType.Wall);
        else if (kb.digit2Key.wasPressedThisFrame) TryBuild(BuildingType.Ballista);
        else if (kb.digit3Key.wasPressedThisFrame) TryBuild(BuildingType.OilStill);
        else if (kb.digit4Key.wasPressedThisFrame) TryBuild(BuildingType.WoodCamp);
        else if (kb.digit5Key.wasPressedThisFrame) TryBuild(BuildingType.SpikeTrap);
        else if (kb.digit6Key.wasPressedThisFrame) TryBuild(BuildingType.BeaconTower);
        else if (kb.digit7Key.wasPressedThisFrame) TryBuild(BuildingType.Storage);
    }

    void TryBuild(BuildingType type)
    {
        if (activePad == null || activePad.IsOccupied) return;
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        var pm = ProgressionManager.Instance;
        if (pm != null && !pm.IsBuildingUnlocked(type)) return;

        bool affordable = type switch
        {
            BuildingType.Wall => rm.CanAfford(wallWoodCost, 0),
            BuildingType.Ballista => rm.CanAfford(ballistaWoodCost, 0, ballistaScrapCost),
            BuildingType.OilStill => rm.CanAfford(oilStillWoodCost, 0),
            BuildingType.WoodCamp => rm.CanAfford(woodCampWoodCost, 0),
            BuildingType.SpikeTrap => rm.CanAfford(spikeTrapWoodCost, 0, spikeTrapScrapCost),
            BuildingType.BeaconTower => rm.CanAfford(beaconWoodCost, beaconOilCost),
            BuildingType.Storage => rm.CanAfford(storageWoodCost, 0),
            _ => false
        };

        if (!affordable) return;

        switch (type)
        {
            case BuildingType.Wall: rm.Spend(wallWoodCost, 0); break;
            case BuildingType.Ballista: rm.Spend(ballistaWoodCost, 0, ballistaScrapCost); break;
            case BuildingType.OilStill: rm.Spend(oilStillWoodCost, 0); break;
            case BuildingType.WoodCamp: rm.Spend(woodCampWoodCost, 0); break;
            case BuildingType.SpikeTrap: rm.Spend(spikeTrapWoodCost, 0, spikeTrapScrapCost); break;
            case BuildingType.BeaconTower: rm.Spend(beaconWoodCost, beaconOilCost); break;
            case BuildingType.Storage: rm.Spend(storageWoodCost, 0); break;
        }

        float hp = type switch
        {
            BuildingType.Wall => wallHP,
            BuildingType.Ballista => ballistaHP,
            _ => 0f
        };

        SpawnBuilding(activePad, type, hp);
        CloseBuildMenu();
    }

    void SpawnBuilding(BuildPad pad, BuildingType type, float hp)
    {
        Vector3 pos = pad.transform.position;
        GameObject modelPrefab = GetModelForType(type);
        GameObject go;

        if (modelPrefab != null)
        {
            go = Instantiate(modelPrefab);
            go.transform.position = pos;
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.position = pos;
            Color color = type switch
            {
                BuildingType.Wall => new Color(0.55f, 0.35f, 0.15f),
                BuildingType.Ballista => new Color(0.4f, 0.4f, 0.5f),
                BuildingType.OilStill => new Color(0.2f, 0.2f, 0.15f),
                BuildingType.WoodCamp => new Color(0.45f, 0.3f, 0.1f),
                BuildingType.SpikeTrap => new Color(0.5f, 0.5f, 0.55f),
                BuildingType.BeaconTower => new Color(0.9f, 0.8f, 0.4f),
                BuildingType.Storage => new Color(0.4f, 0.3f, 0.2f),
                _ => Color.gray
            };
            go.GetComponent<Renderer>().material.color = color;
        }

        go.name = type.ToString();

        bool isPrimitive = modelPrefab == null;
        switch (type)
        {
            case BuildingType.Wall:
                if (isPrimitive) go.transform.localScale = new Vector3(2.5f, 1f, 0.8f);
                go.AddComponent<Wall>();
                var wallDmg = go.AddComponent<Damageable>();
                wallDmg.Init(hp);
                var wallCol = go.GetComponent<Collider>();
                if (wallCol == null) wallCol = go.AddComponent<BoxCollider>();
                wallCol.isTrigger = false;
                break;
            case BuildingType.Ballista:
                if (isPrimitive) go.transform.localScale = new Vector3(1.2f, 1.5f, 1.2f);
                go.AddComponent<Ballista>();
                var balDmg = go.AddComponent<Damageable>();
                balDmg.Init(hp);
                break;
            case BuildingType.OilStill:
                if (isPrimitive) go.transform.localScale = new Vector3(1.5f, 0.8f, 1.5f);
                var oilGen = go.AddComponent<ResourceGenerator>();
                oilGen.Init(ResourceType.Oil, oilGenRate);
                break;
            case BuildingType.WoodCamp:
                if (isPrimitive) go.transform.localScale = new Vector3(1.8f, 0.6f, 1.8f);
                var woodGen = go.AddComponent<ResourceGenerator>();
                woodGen.Init(ResourceType.Wood, woodGenRate);
                break;
            case BuildingType.SpikeTrap:
                if (isPrimitive) go.transform.localScale = new Vector3(1.5f, 0.15f, 1.5f);
                var trap = go.AddComponent<SpikeTrap>();
                trap.Init(spikeTrapDamage, spikeTrapSlow, spikeTrapUses);
                break;
            case BuildingType.BeaconTower:
                if (isPrimitive) go.transform.localScale = new Vector3(0.6f, 2f, 0.6f);
                go.AddComponent<BeaconTower>();
                var beaconDmg = go.AddComponent<Damageable>();
                beaconDmg.Init(40f);
                break;
            case BuildingType.Storage:
                if (isPrimitive) go.transform.localScale = new Vector3(1.8f, 1.2f, 1.8f);
                if (ResourceManager.Instance != null)
                    ResourceManager.Instance.AddStorageBonus(20, 10, 5);
                break;
        }

        if (type != BuildingType.SpikeTrap && type != BuildingType.Storage)
            go.AddComponent<Upgradeable>();

        string label = type switch
        {
            BuildingType.Wall => "WALL",
            BuildingType.Ballista => "BALLISTA",
            BuildingType.OilStill => "OIL STILL",
            BuildingType.WoodCamp => "WOOD CAMP",
            BuildingType.SpikeTrap => "SPIKE TRAP",
            BuildingType.BeaconTower => "BEACON",
            BuildingType.Storage => "STORAGE",
            _ => "BUILDING"
        };
        WorldLabel.Create(go.transform, label, Color.white, 1.8f, 0.08f);

        pad.SetOccupied(go);
        SpawnBuildVFX(pos);
    }

    void SpawnBuildVFX(Vector3 pos)
    {
        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "BuildFlash";
        flash.transform.position = pos + Vector3.up * 0.5f;
        flash.transform.localScale = Vector3.one * 0.3f;
        Destroy(flash.GetComponent<Collider>());
        var rend = flash.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        rend.material.color = new Color(0.3f, 1f, 0.5f, 0.8f);
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.AddComponent<ExpandAndFade>();
    }

    GameObject GetModelForType(BuildingType type)
    {
        if (models == null) return null;
        return type switch
        {
            BuildingType.Wall => models.builtWall,
            BuildingType.Ballista => models.ballista,
            BuildingType.OilStill => models.oilStill,
            BuildingType.WoodCamp => models.woodCamp,
            _ => null
        };
    }

    void CloseBuildMenu()
    {
        buildMenuOpen = false;
        activePad = null;
    }
}
