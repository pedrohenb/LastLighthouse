using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Drop this on an empty GameObject in any scene, press Play,
/// and the full Last Lighthouse prototype is created at runtime.
///
/// Assign a ModelLibrary asset in the Inspector to use 3D models.
/// Leave it empty to use colored primitives (2D prototype mode).
/// </summary>
public class PrototypeSetup : MonoBehaviour
{
    [Header("3D Models (optional)")]
    [SerializeField] ModelLibrary models;

    [Header("Island")]
    [SerializeField] float islandRadius = 18f;
    [SerializeField] float waterSize = 60f;

    [Header("Walls")]
    [SerializeField] float wallRingRadius = 8f;
    [SerializeField] int wallSegments = 12;
    [SerializeField] float gapAngleDeg = 50f;
    [SerializeField] float wallHP = 100f;

    [Header("Resources")]
    [SerializeField] int woodNodes = 10;
    [SerializeField] int oilNodes = 5;

    [Header("Build Pads")]
    [SerializeField] int buildPadCount = 8;
    [SerializeField] float buildPadRingRadius = 10f;

    [Header("Decoration (3D only)")]
    [SerializeField] int treeCount = 12;
    [SerializeField] int rockCount = 8;

    bool Use3D => models != null;

    void Awake()
    {
        CreateWater();
        CreateIsland();
        CreateLighthouse();
        CreateWalls();
        CreateLaneMarkers();
        CreateResourceNodes();
        CreateBuildPads();
        if (Use3D) CreateDecoration();
        CreatePlayer();
        SetupCamera();
        CreateManagers();
        CreateUI();
        CreateLighting();
        CreateEventSystem();
    }

    // ============================
    //  ENVIRONMENT
    // ============================

    void CreateWater()
    {
        var water = GameObject.CreatePrimitive(PrimitiveType.Cube);
        water.name = "Water";
        water.transform.position = new Vector3(0, -0.6f, 0);
        water.transform.localScale = new Vector3(waterSize, 0.1f, waterSize);
        water.GetComponent<Renderer>().material = MakeMat(new Color(0.05f, 0.08f, 0.2f));
        water.GetComponent<Collider>().enabled = false;
    }

    void CreateIsland()
    {
        if (Use3D && models.hexTile != null)
        {
            CreateHexIsland();
            return;
        }

        var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        island.name = "Island";
        island.transform.position = new Vector3(0, -0.25f, 0);
        island.transform.localScale = new Vector3(islandRadius * 2, 0.5f, islandRadius * 2);
        island.GetComponent<Renderer>().material = MakeMat(new Color(0.25f, 0.3f, 0.2f));
        island.GetComponent<Collider>().enabled = false;
    }

    void CreateHexIsland()
    {
        var parent = new GameObject("Island_Hex");

        var bounds = GetModelBounds(models.hexTile);
        float tileWidth = Mathf.Max(bounds.size.x, bounds.size.z, 1.5f);
        float hexW = tileWidth;
        float hexH = tileWidth * 0.866f;

        int gridRadius = Mathf.CeilToInt(islandRadius / hexH) + 1;

        for (int q = -gridRadius; q <= gridRadius; q++)
        {
            for (int r = -gridRadius; r <= gridRadius; r++)
            {
                float x = hexW * (q + r * 0.5f);
                float z = hexH * r;
                if (new Vector2(x, z).magnitude > islandRadius) continue;

                var tile = Instantiate(models.hexTile, parent.transform);
                tile.transform.position = new Vector3(x, 0, z);
                DisableAllColliders(tile);
            }
        }
    }

    // ============================
    //  CORE STRUCTURES
    // ============================

    void CreateLighthouse()
    {
        var lh = new GameObject("Lighthouse");
        lh.transform.position = Vector3.zero;

        if (Use3D && models.lighthouse != null)
        {
            var visual = Instantiate(models.lighthouse, lh.transform);
            visual.transform.localPosition = Vector3.zero;
            DisableAllColliders(visual);
        }
        else
        {
            var tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "LighthouseTower";
            tower.transform.SetParent(lh.transform);
            tower.transform.localPosition = new Vector3(0, 1f, 0);
            tower.transform.localScale = new Vector3(1.5f, 2f, 1.5f);
            tower.GetComponent<Renderer>().material = MakeMat(new Color(0.9f, 0.85f, 0.7f));
            tower.GetComponent<Collider>().enabled = false;

            var lantern = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lantern.name = "Lantern";
            lantern.transform.SetParent(lh.transform);
            lantern.transform.localPosition = new Vector3(0, 3f, 0);
            lantern.transform.localScale = Vector3.one * 1.2f;
            var lanternMat = MakeMat(new Color(1f, 0.9f, 0.4f));
            lanternMat.EnableKeyword("_EMISSION");
            lanternMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.3f) * 2f);
            lantern.GetComponent<Renderer>().material = lanternMat;
            lantern.GetComponent<Collider>().enabled = false;
        }

        var pointLight = new GameObject("LighthouseGlow").AddComponent<Light>();
        pointLight.transform.SetParent(lh.transform);
        pointLight.transform.localPosition = new Vector3(0, 3.5f, 0);
        pointLight.type = LightType.Point;
        pointLight.color = new Color(1f, 0.9f, 0.5f);
        pointLight.intensity = 3f;
        pointLight.range = 8f;

        lh.AddComponent<Lighthouse>();
        lh.AddComponent<Damageable>();

        WorldLabel.Create(lh.transform, "LIGHTHOUSE", new Color(1f, 0.9f, 0.5f), Use3D ? 6f : 4.5f, 0.18f);

        var beamPivot = new GameObject("BeamPivot");
        beamPivot.transform.SetParent(lh.transform);
        beamPivot.transform.localPosition = new Vector3(0, 0.2f, 0);
        beamPivot.AddComponent<LighthouseBeam>();

        var col = lh.AddComponent<CapsuleCollider>();
        col.radius = 1f;
        col.height = 4f;
        col.center = new Vector3(0, 2f, 0);
    }

    void CreateWalls()
    {
        var wallParent = new GameObject("Walls");
        float gapHalf = gapAngleDeg * 0.5f;
        float northGapCenter = 0f;
        float southGapCenter = 180f;
        float segmentAngle = 360f / wallSegments;

        for (int i = 0; i < wallSegments; i++)
        {
            float angle = i * segmentAngle;
            float distToNorth = Mathf.Abs(Mathf.DeltaAngle(angle, northGapCenter));
            float distToSouth = Mathf.Abs(Mathf.DeltaAngle(angle, southGapCenter));
            if (distToNorth < gapHalf || distToSouth < gapHalf) continue;

            float rad = angle * Mathf.Deg2Rad;
            Vector3 pos = new(Mathf.Sin(rad) * wallRingRadius, 0f, Mathf.Cos(rad) * wallRingRadius);

            GameObject wall;
            if (Use3D && models.wallSegment != null)
            {
                wall = Instantiate(models.wallSegment, wallParent.transform);
                wall.transform.position = pos;
                wall.transform.rotation = Quaternion.Euler(0, angle, 0);
                DisableAllColliders(wall);
                var boxCol = wall.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(2f, 2f, 0.5f);
                boxCol.center = new Vector3(0, 1f, 0);
            }
            else
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(wallParent.transform);
                wall.transform.position = pos + Vector3.up * 0.5f;
                wall.transform.rotation = Quaternion.Euler(0, angle, 0);
                wall.transform.localScale = new Vector3(3.5f, 1f, 0.8f);
                wall.GetComponent<Renderer>().material = MakeMat(new Color(0.55f, 0.35f, 0.15f));
            }

            wall.name = $"Wall_{i}";
            wall.AddComponent<Wall>();
            var dmg = wall.AddComponent<Damageable>();
            dmg.Init(wallHP);
            WorldLabel.Create(wall.transform, "WALL", new Color(0.75f, 0.55f, 0.3f), Use3D ? 3f : 1.2f, 0.08f);
        }
    }

    void CreateLaneMarkers()
    {
        Color markerColor = new(0.9f, 0.3f, 0.3f, 0.7f);
        float offset = wallRingRadius + 2f;

        var northMarker = new GameObject("NorthLane");
        northMarker.transform.position = new Vector3(0, 0.1f, offset);
        WorldLabel.Create(northMarker.transform, "ENEMY\nLANE", markerColor, 0.5f, 0.12f);

        var southMarker = new GameObject("SouthLane");
        southMarker.transform.position = new Vector3(0, 0.1f, -offset);
        WorldLabel.Create(southMarker.transform, "ENEMY\nLANE", markerColor, 0.5f, 0.12f);
    }

    // ============================
    //  RESOURCES
    // ============================

    void CreateResourceNodes()
    {
        var parent = new GameObject("ResourceNodes");
        float innerRing = 5f;
        float outerRing = 14f;

        for (int i = 0; i < woodNodes; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(innerRing, outerRing);
            Vector3 pos = new(Mathf.Sin(angle) * dist, 0f, Mathf.Cos(angle) * dist);
            CreateNode(parent.transform, pos, ResourceType.Wood, 8);
        }

        for (int i = 0; i < oilNodes; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float dist = Random.Range(innerRing, outerRing);
            Vector3 pos = new(Mathf.Sin(angle) * dist, 0f, Mathf.Cos(angle) * dist);
            CreateNode(parent.transform, pos, ResourceType.Oil, 5);
        }
    }

    void CreateNode(Transform parent, Vector3 pos, ResourceType type, int amount)
    {
        GameObject node;
        bool has3D = Use3D && (type == ResourceType.Wood ? models.woodNode : models.oilNode) != null;

        if (has3D)
        {
            var prefab = type == ResourceType.Wood ? models.woodNode : models.oilNode;
            node = Instantiate(prefab, parent);
            node.transform.position = pos;
            DisableAllColliders(node);
            var triggerCol = node.AddComponent<SphereCollider>();
            triggerCol.isTrigger = true;
            triggerCol.radius = 1f;
        }
        else
        {
            Color color = type == ResourceType.Wood
                ? new Color(0.45f, 0.3f, 0.1f)
                : new Color(0.2f, 0.18f, 0.05f);
            Vector3 scale = type == ResourceType.Wood
                ? new Vector3(0.6f, 1.5f, 0.6f)
                : new Vector3(0.8f, 0.3f, 0.8f);

            node = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            node.transform.SetParent(parent);
            node.transform.position = pos + Vector3.up * (scale.y * 0.5f);
            node.transform.localScale = scale;
            node.GetComponent<Renderer>().material = MakeMat(color);
            node.GetComponent<Collider>().isTrigger = true;
        }

        node.name = $"{type}Node";
        var rn = node.AddComponent<ResourceNode>();
        rn.Init(type, amount);

        string label = type == ResourceType.Wood ? "WOOD" : "OIL";
        Color labelColor = type == ResourceType.Wood
            ? new Color(0.65f, 0.45f, 0.2f)
            : new Color(0.9f, 0.75f, 0.2f);
        WorldLabel.Create(node.transform, label, labelColor, Use3D ? 2.5f : 1.5f, 0.1f);
    }

    // ============================
    //  BUILD PADS
    // ============================

    void CreateBuildPads()
    {
        var parent = new GameObject("BuildPads");

        for (int i = 0; i < buildPadCount; i++)
        {
            float angle = (360f / buildPadCount) * i * Mathf.Deg2Rad;
            Vector3 pos = new(Mathf.Sin(angle) * buildPadRingRadius, 0.05f, Mathf.Cos(angle) * buildPadRingRadius);

            GameObject pad;
            if (Use3D && models.buildPadMarker != null)
            {
                pad = Instantiate(models.buildPadMarker, parent.transform);
                pad.transform.position = pos;
                DisableAllColliders(pad);
            }
            else
            {
                pad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                pad.transform.SetParent(parent.transform);
                pad.transform.position = pos;
                pad.transform.rotation = Quaternion.Euler(90, 0, 0);
                pad.transform.localScale = Vector3.one * 2.5f;
                var padMat = MakeMat(new Color(0.3f, 0.5f, 0.3f, 0.3f));
                SetTransparent(padMat);
                pad.GetComponent<Renderer>().material = padMat;
                Object.Destroy(pad.GetComponent<MeshCollider>());
            }

            pad.name = $"BuildPad_{i}";
            var padCol = pad.AddComponent<BoxCollider>();
            padCol.size = Use3D ? new Vector3(2f, 1f, 2f) : new Vector3(1, 1, 0.1f);
            padCol.isTrigger = true;
            pad.AddComponent<BuildPad>();

            WorldLabel.Create(pad.transform, "BUILD\nPAD", new Color(0.4f, 0.7f, 0.4f, 0.8f), Use3D ? 2f : 1.5f, 0.08f);
        }
    }

    // ============================
    //  DECORATION (3D only)
    // ============================

    void CreateDecoration()
    {
        var parent = new GameObject("Decoration");
        float innerRing = 9f;
        float outerRing = islandRadius - 1f;

        if (models.trees != null && models.trees.Length > 0)
        {
            for (int i = 0; i < treeCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(innerRing, outerRing);
                Vector3 pos = new(Mathf.Sin(angle) * dist, 0, Mathf.Cos(angle) * dist);
                var prefab = models.trees[Random.Range(0, models.trees.Length)];
                var tree = Instantiate(prefab, parent.transform);
                tree.transform.position = pos;
                tree.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                DisableAllColliders(tree);
            }
        }

        if (models.rocks != null && models.rocks.Length > 0)
        {
            for (int i = 0; i < rockCount; i++)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float dist = Random.Range(innerRing, outerRing);
                Vector3 pos = new(Mathf.Sin(angle) * dist, 0, Mathf.Cos(angle) * dist);
                var prefab = models.rocks[Random.Range(0, models.rocks.Length)];
                var rock = Instantiate(prefab, parent.transform);
                rock.transform.position = pos;
                rock.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                DisableAllColliders(rock);
            }
        }
    }

    // ============================
    //  PLAYER
    // ============================

    void CreatePlayer()
    {
        GameObject player;
        if (Use3D && models.player != null)
        {
            player = Instantiate(models.player);
            player.transform.position = new Vector3(2, 0f, 2);
            DisableAllColliders(player);
            var capsule = player.AddComponent<CapsuleCollider>();
            capsule.radius = 0.4f;
            capsule.height = 1.5f;
            capsule.center = new Vector3(0, 0.75f, 0);
        }
        else
        {
            player = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            player.transform.position = new Vector3(2, 0.5f, 2);
            player.transform.localScale = new Vector3(0.7f, 0.5f, 0.7f);
            player.GetComponent<Renderer>().material = MakeMat(new Color(1f, 0.9f, 0.3f));
        }

        player.name = "Player";
        player.tag = "Player";
        player.AddComponent<PlayerController>();
        WorldLabel.Create(player.transform, "YOU", new Color(1f, 1f, 0.5f), Use3D ? 3f : 1.5f, 0.14f);

        var rb = player.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
    }

    // ============================
    //  CAMERA
    // ============================

    void SetupCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGO = new GameObject("MainCamera");
            cam = camGO.AddComponent<Camera>();
            camGO.tag = "MainCamera";
        }

        cam.orthographic = true;
        cam.orthographicSize = Use3D ? islandRadius + 2f : islandRadius + 4f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.08f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        var isoFollow = cam.gameObject.GetComponent<IsoCameraFollow>();
        if (isoFollow == null)
            isoFollow = cam.gameObject.AddComponent<IsoCameraFollow>();

        if (Use3D)
        {
            var fader = cam.gameObject.GetComponent<CameraOcclusionFader>();
            if (fader == null)
                cam.gameObject.AddComponent<CameraOcclusionFader>();
        }
    }

    // ============================
    //  MANAGERS, UI, LIGHTING
    // ============================

    void CreateManagers()
    {
        var managers = new GameObject("Managers");
        managers.AddComponent<GameManager>();
        managers.AddComponent<DayNightCycle>();
        managers.AddComponent<ResourceManager>();
        var wm = managers.AddComponent<WaveManager>();
        if (models != null) wm.SetModelLibrary(models);
        var bp = managers.AddComponent<BuildingPlacer>();
        if (models != null) bp.SetModelLibrary(models);
    }

    void CreateUI()
    {
        var uiGO = new GameObject("HUD_Canvas");
        uiGO.AddComponent<HUDManager>();
    }

    void CreateLighting()
    {
        var existing = Object.FindFirstObjectByType<Light>();
        if (existing != null && existing.type == LightType.Directional) return;

        var lightGO = new GameObject("DirectionalLight");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = Use3D ? 1.2f : 0.6f;
        lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

    void CreateEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();
    }

    // ============================
    //  HELPERS
    // ============================

    Material MakeMat(Color color)
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        return mat;
    }

    void SetTransparent(Material mat)
    {
        mat.SetFloat("_Surface", 1);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = 3000;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    void DisableAllColliders(GameObject go)
    {
        foreach (var col in go.GetComponentsInChildren<Collider>())
            col.enabled = false;
    }

    Bounds GetModelBounds(GameObject prefab)
    {
        var temp = Instantiate(prefab);
        var renderers = temp.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { DestroyImmediate(temp); return new Bounds(Vector3.zero, Vector3.one); }
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        DestroyImmediate(temp);
        return bounds;
    }
}
