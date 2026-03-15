using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

public class HexTileBuilder : EditorWindow
{
    enum Mode { Paint, Expand }

    [SerializeField] GameObject tilePrefab;
    [SerializeField] Transform parentTransform;
    [SerializeField] HexMetrics metrics;
    [SerializeField] float yOffset;
    [SerializeField] Mode mode = Mode.Paint;
    [SerializeField] int expandCount = 1;
    [SerializeField] bool autoDetected;

    readonly Dictionary<Vector2Int, GameObject> grid = new();
    Vector2Int ghostHex;
    bool sceneToolActive;

    [MenuItem("Tools/Last Lighthouse/Hex Tile Builder")]
    static void Open()
    {
        var win = GetWindow<HexTileBuilder>("Hex Tile Builder");
        win.minSize = new Vector2(320, 340);
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        RebuildGrid();
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    void OnGUI()
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Hex Tile Builder", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUI.BeginChangeCheck();
        tilePrefab = (GameObject)EditorGUILayout.ObjectField("Tile Prefab", tilePrefab, typeof(GameObject), false);
        if (EditorGUI.EndChangeCheck() && tilePrefab != null)
        {
            metrics = HexGridHelper.MeasureTile(tilePrefab);
            autoDetected = true;
            RebuildGrid();
        }

        parentTransform = (Transform)EditorGUILayout.ObjectField("Parent Transform", parentTransform, typeof(Transform), true);

        EditorGUILayout.Space(2);
        string orientLabel = metrics.orientation == HexOrientation.PointyTop ? "Pointy-Top" : "Flat-Top";

        if (autoDetected)
        {
            EditorGUILayout.HelpBox(
                $"Detected: {orientLabel}  |  W={metrics.width:F3}  H={metrics.height:F3}",
                MessageType.Info);
            if (GUILayout.Button("Override (manual sizes)"))
                autoDetected = false;
        }
        else
        {
            metrics.orientation = (HexOrientation)EditorGUILayout.EnumPopup("Orientation", metrics.orientation);
            metrics.width = EditorGUILayout.FloatField("Tile Width (X)", metrics.width);
            metrics.height = EditorGUILayout.FloatField("Tile Height (Z)", metrics.height);
        }

        yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Mode", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Toggle(mode == Mode.Paint, "Paint", EditorStyles.miniButtonLeft))
                mode = Mode.Paint;
            if (GUILayout.Toggle(mode == Mode.Expand, "Expand", EditorStyles.miniButtonRight))
                mode = Mode.Expand;
        }

        EditorGUILayout.Space(4);

        if (mode == Mode.Paint)
            DrawPaintUI();
        else
            DrawExpandUI();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField($"Tracked tiles: {grid.Count}", EditorStyles.miniLabel);

        if (GUILayout.Button("Rebuild Grid Cache"))
            RebuildGrid();
    }

    void DrawPaintUI()
    {
        sceneToolActive = GUILayout.Toggle(sceneToolActive,
            sceneToolActive ? "Painting Active (click to stop)" : "Start Painting", "Button");

        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            "Left-click: place tile\n" +
            "Shift + drag: paint multiple\n" +
            "Right-click: remove tile",
            MessageType.Info);
    }

    void DrawExpandUI()
    {
        sceneToolActive = false;

        expandCount = EditorGUILayout.IntSlider("Rings to Expand", expandCount, 1, 10);

        EditorGUILayout.Space(4);

        int selectedCount = Selection.gameObjects.Count(IsTrackedTile);
        EditorGUILayout.LabelField($"Selected tiles: {selectedCount}");

        using (new EditorGUI.DisabledScope(selectedCount == 0 || tilePrefab == null))
        {
            if (GUILayout.Button($"Expand Selection (+{expandCount} ring{(expandCount > 1 ? "s" : "")})"))
                ExpandSelection(expandCount);
        }

        EditorGUILayout.Space(2);
        using (new EditorGUI.DisabledScope(grid.Count == 0 || tilePrefab == null))
        {
            if (GUILayout.Button($"Expand All (+{expandCount} ring{(expandCount > 1 ? "s" : "")})"))
                ExpandAll(expandCount);
        }
    }

    // ============================
    //  SCENE VIEW
    // ============================

    void OnSceneGUI(SceneView sv)
    {
        if (tilePrefab == null || metrics.width <= 0 || metrics.height <= 0) return;

        if (mode == Mode.Paint && sceneToolActive)
            HandlePaintSceneGUI(sv);

        DrawGridOverlay();
    }

    void HandlePaintSceneGUI(SceneView sv)
    {
        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        var plane = new Plane(Vector3.up, new Vector3(0, yOffset, 0));

        if (!plane.Raycast(ray, out float dist)) return;
        Vector3 hitPoint = ray.GetPoint(dist);

        ghostHex = HexGridHelper.WorldToHex(hitPoint, metrics);
        Vector3 ghostWorld = HexGridHelper.HexToWorld(ghostHex.x, ghostHex.y, metrics);
        ghostWorld.y = yOffset;

        DrawGhostHex(ghostWorld);
        sv.Repaint();

        if (e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(controlId);
            return;
        }

        bool isLeftDown = e.type == EventType.MouseDown && e.button == 0;
        bool isLeftDrag = e.type == EventType.MouseDrag && e.button == 0 && e.shift;
        bool isRightDown = e.type == EventType.MouseDown && e.button == 1;

        if (isLeftDown || isLeftDrag)
        {
            PlaceTile(ghostHex, ghostWorld);
            e.Use();
        }
        else if (isRightDown)
        {
            RemoveTile(ghostHex);
            e.Use();
        }
    }

    void DrawGhostHex(Vector3 center)
    {
        var corners = HexGridHelper.GetHexCorners(center, metrics, 0.95f);
        bool occupied = grid.ContainsKey(ghostHex);

        Handles.color = occupied
            ? new Color(1f, 0.3f, 0.3f, 0.3f)
            : new Color(0.3f, 1f, 0.5f, 0.3f);
        Handles.DrawAAConvexPolygon(corners);

        Handles.color = occupied
            ? new Color(1f, 0.3f, 0.3f, 0.8f)
            : new Color(0.3f, 1f, 0.5f, 0.8f);
        for (int i = 0; i < 6; i++)
            Handles.DrawLine(corners[i], corners[(i + 1) % 6]);
    }

    void DrawGridOverlay()
    {
        Handles.color = new Color(1f, 1f, 1f, 0.08f);
        foreach (var kvp in grid)
        {
            if (kvp.Value == null) continue;
            var center = HexGridHelper.HexToWorld(kvp.Key.x, kvp.Key.y, metrics);
            center.y = yOffset;
            var corners = HexGridHelper.GetHexCorners(center, metrics, 0.5f);
            for (int i = 0; i < 6; i++)
                Handles.DrawLine(corners[i], corners[(i + 1) % 6]);
        }
    }

    // ============================
    //  TILE OPERATIONS
    // ============================

    void PlaceTile(Vector2Int hex, Vector3 worldPos)
    {
        if (grid.ContainsKey(hex) && grid[hex] != null) return;

        var go = (GameObject)PrefabUtility.InstantiatePrefab(tilePrefab);
        go.transform.position = worldPos;
        go.name = $"Hex_{hex.x}_{hex.y}";

        if (parentTransform != null)
            go.transform.SetParent(parentTransform, true);

        Undo.RegisterCreatedObjectUndo(go, "Place Hex Tile");
        grid[hex] = go;
    }

    void RemoveTile(Vector2Int hex)
    {
        if (!grid.TryGetValue(hex, out var go) || go == null) return;
        Undo.DestroyObjectImmediate(go);
        grid.Remove(hex);
    }

    // ============================
    //  EXPAND
    // ============================

    void ExpandSelection(int rings)
    {
        var seeds = new HashSet<Vector2Int>();
        foreach (var go in Selection.gameObjects)
        {
            if (go == null) continue;
            var hex = HexGridHelper.WorldToHex(go.transform.position, metrics);
            seeds.Add(hex);
        }

        ExpandFromSeeds(seeds, rings);
    }

    void ExpandAll(int rings)
    {
        var seeds = new HashSet<Vector2Int>(grid.Keys);
        ExpandFromSeeds(seeds, rings);
    }

    void ExpandFromSeeds(HashSet<Vector2Int> seeds, int rings)
    {
        Undo.SetCurrentGroupName($"Expand Hex Grid (+{rings})");
        int undoGroup = Undo.GetCurrentGroup();

        var frontier = new HashSet<Vector2Int>(seeds);

        for (int ring = 0; ring < rings; ring++)
        {
            var nextFrontier = new HashSet<Vector2Int>();
            foreach (var hex in frontier)
            {
                var neighbors = HexGridHelper.GetNeighbors(hex.x, hex.y);
                foreach (var n in neighbors)
                {
                    if (grid.ContainsKey(n) && grid[n] != null) continue;
                    if (seeds.Contains(n)) continue;

                    var worldPos = HexGridHelper.HexToWorld(n.x, n.y, metrics);
                    worldPos.y = yOffset;
                    PlaceTile(n, worldPos);
                    nextFrontier.Add(n);
                    seeds.Add(n);
                }
            }
            frontier = nextFrontier;
        }

        Undo.CollapseUndoOperations(undoGroup);
        RebuildGrid();
    }

    // ============================
    //  GRID CACHE
    // ============================

    void RebuildGrid()
    {
        grid.Clear();
        if (metrics.width <= 0 || metrics.height <= 0) return;

        Transform root = parentTransform;
        if (root == null)
        {
            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in allTransforms)
            {
                if (t.parent != null) continue;
                ScanChildren(t);
            }
        }
        else
        {
            ScanChildren(root);
        }

        Repaint();
    }

    void ScanChildren(Transform root)
    {
        foreach (Transform child in root)
        {
            if (child.GetComponentInChildren<Renderer>() == null) continue;
            var hex = HexGridHelper.WorldToHex(child.position, metrics);
            if (!grid.ContainsKey(hex))
                grid[hex] = child.gameObject;
            ScanChildren(child);
        }
    }

    bool IsTrackedTile(GameObject go)
    {
        if (go == null) return false;
        var hex = HexGridHelper.WorldToHex(go.transform.position, metrics);
        return grid.TryGetValue(hex, out var tracked) && tracked == go;
    }
}
