using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class HexTilePlacer : EditorWindow
{
    // ============================
    //  CONFIGURATION
    // ============================

    [SerializeField] string tileRootPath = "Assets/Art/Models/tiles";
    [SerializeField] Transform gridParent;
    [SerializeField] HexMetrics metrics;
    [SerializeField] float yOffset;
    [SerializeField] bool metricsDetected;

    // Gallery state
    List<TileCategory> categories = new();
    int selectedCategoryIndex;
    int selectedTileIndex = -1;
    Vector2 categoryScroll;
    Vector2 galleryScroll;
    string searchFilter = "";

    // Placement state
    float placementRotation;
    Vector3 placementScale = Vector3.one;
    bool uniformScale = true;
    bool toolActive;
    Vector2Int ghostHex;
    bool ghostValid;

    // Alignment
    [SerializeField] bool preserveY = true;

    // Paint mode
    [SerializeField] bool paintMode;
    [SerializeField] bool autoColliders = true;
    Vector2Int lastPaintedHex = new(int.MinValue, int.MinValue);

    // Grid cache
    readonly Dictionary<Vector2Int, GameObject> grid = new();

    // Selected tile in scene
    GameObject selectedSceneTile;
    Vector2Int selectedSceneHex;

    // Thumbnail size
    const float ThumbSize = 72f;
    const float CategoryWidth = 140f;

    [MenuItem("Tools/Last Lighthouse/Hex Tile Placer")]
    static void Open()
    {
        var win = GetWindow<HexTilePlacer>("Hex Tile Placer");
        win.minSize = new Vector2(600, 450);
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        ScanTileLibrary();
        RebuildGridCache();
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    // ============================
    //  MAIN GUI
    // ============================

    void OnGUI()
    {
        DrawToolbar();

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawCategoryPanel();
            DrawGalleryPanel();
        }

        DrawPlacementBar();
    }

    void DrawToolbar()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            EditorGUI.BeginChangeCheck();
            tileRootPath = EditorGUILayout.TextField("Tile Folder", tileRootPath, GUILayout.MinWidth(200));
            if (EditorGUI.EndChangeCheck())
                ScanTileLibrary();

            if (GUILayout.Button("Rescan", EditorStyles.toolbarButton, GUILayout.Width(55)))
                ScanTileLibrary();

            GUILayout.FlexibleSpace();

            gridParent = (Transform)EditorGUILayout.ObjectField(gridParent, typeof(Transform), true, GUILayout.Width(180));

            if (GUILayout.Button("Detect Metrics", EditorStyles.toolbarButton, GUILayout.Width(95)))
                DetectMetricsFromScene();

            if (GUILayout.Button("Rebuild Grid", EditorStyles.toolbarButton, GUILayout.Width(85)))
                RebuildGridCache();
        }

        if (metricsDetected)
        {
            string orient = metrics.orientation == HexOrientation.PointyTop ? "Pointy" : "Flat";
            EditorGUILayout.HelpBox(
                $"{orient}-Top  |  W={metrics.width:F3}  H={metrics.height:F3}  |  Grid: {grid.Count} tiles  |  Y={yOffset:F2}",
                MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox("Set a Tile Folder and click Detect Metrics, or place a reference tile first.", MessageType.Warning);
        }
    }

    // ============================
    //  CATEGORY PANEL (LEFT)
    // ============================

    void DrawCategoryPanel()
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(CategoryWidth)))
        {
            EditorGUILayout.LabelField("Categories", EditorStyles.boldLabel);

            categoryScroll = EditorGUILayout.BeginScrollView(categoryScroll);

            for (int i = 0; i < categories.Count; i++)
            {
                var cat = categories[i];
                bool isSel = i == selectedCategoryIndex;
                var style = isSel ? EditorStyles.boldLabel : EditorStyles.label;

                if (GUILayout.Button($"{cat.name} ({cat.tiles.Count})", style))
                {
                    selectedCategoryIndex = i;
                    selectedTileIndex = -1;
                    galleryScroll = Vector2.zero;
                }
            }

            EditorGUILayout.EndScrollView();
        }
    }

    // ============================
    //  GALLERY PANEL (RIGHT)
    // ============================

    void DrawGalleryPanel()
    {
        using (new EditorGUILayout.VerticalScope())
        {
            if (categories.Count == 0)
            {
                EditorGUILayout.HelpBox("No tiles found. Check the Tile Folder path.", MessageType.Warning);
                return;
            }

            if (selectedCategoryIndex < 0 || selectedCategoryIndex >= categories.Count)
                selectedCategoryIndex = 0;

            var cat = categories[selectedCategoryIndex];

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"{cat.name}", EditorStyles.boldLabel, GUILayout.Width(120));
                searchFilter = EditorGUILayout.TextField(searchFilter, EditorStyles.toolbarSearchField);
            }

            galleryScroll = EditorGUILayout.BeginScrollView(galleryScroll);

            float areaWidth = position.width - CategoryWidth - 30;
            int columns = Mathf.Max(1, Mathf.FloorToInt(areaWidth / (ThumbSize + 10)));

            var filtered = string.IsNullOrEmpty(searchFilter)
                ? cat.tiles
                : cat.tiles.Where(t => t.name.ToLower().Contains(searchFilter.ToLower())).ToList();

            int col = 0;
            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < filtered.Count; i++)
            {
                if (col >= columns)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                    col = 0;
                }

                DrawTileThumbnail(filtered[i], cat.tiles.IndexOf(filtered[i]));
                col++;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }
    }

    void DrawTileThumbnail(TileEntry tile, int index)
    {
        bool isSel = index == selectedTileIndex && selectedCategoryIndex == categories.IndexOf(
            categories.FirstOrDefault(c => c.tiles.Contains(tile)));

        var cat = categories[selectedCategoryIndex];
        isSel = index == selectedTileIndex;

        var boxStyle = new GUIStyle(GUI.skin.box);
        if (isSel)
            boxStyle.normal.background = MakeTex(2, 2, new Color(0.2f, 0.6f, 1f, 0.5f));

        using (new EditorGUILayout.VerticalScope(boxStyle,
            GUILayout.Width(ThumbSize + 6), GUILayout.Height(ThumbSize + 24)))
        {
            if (tile.preview == null || tile.preview.width <= 1)
                tile.preview = AssetPreview.GetAssetPreview(tile.asset);

            var tex = tile.preview ?? AssetPreview.GetMiniThumbnail(tile.asset);
            var rect = GUILayoutUtility.GetRect(ThumbSize, ThumbSize, GUILayout.Width(ThumbSize));

            if (tex != null)
                GUI.DrawTexture(rect, tex, ScaleMode.ScaleToFit);

            var nameStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            EditorGUILayout.LabelField(tile.name, nameStyle, GUILayout.Width(ThumbSize));

            if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
            {
                selectedTileIndex = index;
                toolActive = true;
                Event.current.Use();
                Repaint();
            }
        }
    }

    // ============================
    //  PLACEMENT BAR (BOTTOM)
    // ============================

    void DrawPlacementBar()
    {
        EditorGUILayout.Space(2);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            string tileName = GetSelectedTileName();
            string sceneName = selectedSceneTile != null ? selectedSceneTile.name : "None";

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Brush: {tileName}", EditorStyles.boldLabel, GUILayout.Width(250));
                EditorGUILayout.LabelField($"Scene Selection: {sceneName}", GUILayout.Width(250));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Rotation:", GUILayout.Width(60));
                for (int deg = 0; deg < 360; deg += 60)
                {
                    bool on = Mathf.RoundToInt(placementRotation) == deg;
                    if (GUILayout.Toggle(on, $"{deg}°", EditorStyles.miniButton, GUILayout.Width(40)))
                        placementRotation = deg;
                }

                GUILayout.Space(10);
                if (GUILayout.Button("Q ←", GUILayout.Width(40)))
                    RotateBy(-60);
                if (GUILayout.Button("E →", GUILayout.Width(40)))
                    RotateBy(60);
            }

            yOffset = EditorGUILayout.FloatField("Y Offset", yOffset);

            using (new EditorGUILayout.HorizontalScope())
            {
                uniformScale = EditorGUILayout.ToggleLeft("Uniform", uniformScale, GUILayout.Width(70));
                if (uniformScale)
                {
                    float s = EditorGUILayout.FloatField("Scale", placementScale.x);
                    placementScale = Vector3.one * s;
                }
                else
                {
                    placementScale = EditorGUILayout.Vector3Field("Scale", placementScale);
                }

                if (GUILayout.Button("Reset", GUILayout.Width(50)))
                    placementScale = Vector3.one;

                int selCount = Selection.gameObjects != null ? Selection.gameObjects.Length : 0;
                if (GUILayout.Button($"Apply ({selCount})", GUILayout.Width(70)))
                    ApplyScaleToSelected();
                if (GUILayout.Button($"Apply All ({grid.Count})", GUILayout.Width(100)))
                    ApplyScaleToAll();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                var prevColor = GUI.backgroundColor;
                if (toolActive) GUI.backgroundColor = new Color(0.3f, 0.8f, 0.4f);

                toolActive = GUILayout.Toggle(toolActive,
                    toolActive ? "● Placement Active" : "Start Placement",
                    "Button", GUILayout.Height(26));

                GUI.backgroundColor = prevColor;

                var paintColor = GUI.backgroundColor;
                if (paintMode) GUI.backgroundColor = new Color(1f, 0.6f, 0.2f);
                paintMode = GUILayout.Toggle(paintMode,
                    paintMode ? "● Paint Mode" : "Paint Mode",
                    "Button", GUILayout.Width(100), GUILayout.Height(26));
                GUI.backgroundColor = paintColor;

                if (paintMode) toolActive = true;

                if (GUILayout.Button("Replace Sel.", GUILayout.Width(90)))
                    ReplaceSelectedSceneTile();

                if (GUILayout.Button("Delete Sel.", GUILayout.Width(80)))
                    DeleteSelectedSceneTile();
            }

            // ---- Alignment section ----
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Snap to Grid", EditorStyles.boldLabel, GUILayout.Width(90));
                preserveY = EditorGUILayout.ToggleLeft("Preserve Y", preserveY, GUILayout.Width(90));

                int selCount = Selection.gameObjects != null ? Selection.gameObjects.Length : 0;

                using (new EditorGUI.DisabledScope(!metricsDetected || selCount == 0))
                {
                    if (GUILayout.Button($"Align Selected ({selCount})", GUILayout.Width(140)))
                        AlignObjects(Selection.gameObjects);
                }

                using (new EditorGUI.DisabledScope(!metricsDetected || grid.Count == 0))
                {
                    if (GUILayout.Button($"Align All ({grid.Count})", GUILayout.Width(120)))
                        AlignAllInGrid();
                }
            }

            // ---- Collider section ----
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Colliders", EditorStyles.boldLabel, GUILayout.Width(65));
                autoColliders = EditorGUILayout.ToggleLeft("Auto-add on place", autoColliders, GUILayout.Width(130));

                int selCount = Selection.gameObjects != null ? Selection.gameObjects.Length : 0;

                if (GUILayout.Button($"Add to Selected ({selCount})", GUILayout.Width(140)))
                    AddCollidersToObjects(Selection.gameObjects);

                if (GUILayout.Button($"Add to All ({grid.Count})", GUILayout.Width(120)))
                    AddCollidersToAll();
            }
            EditorGUILayout.LabelField(
                "Flat tiles → BoxCollider (cheap). Sloped tiles → MeshCollider (accurate).",
                EditorStyles.miniLabel);

            // ---- Hierarchy organizer ----
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Hierarchy", EditorStyles.boldLabel, GUILayout.Width(70));

                using (new EditorGUI.DisabledScope(grid.Count == 0))
                {
                    if (GUILayout.Button("Organize by Type"))
                        OrganizeHierarchy();

                    if (GUILayout.Button("Flatten to Parent", GUILayout.Width(120)))
                        FlattenHierarchy();
                }
            }

            EditorGUILayout.Space(2);
            string paintHint = paintMode ? "PAINT: hold left-click and drag" : "Left-click: place/select  |  Shift+drag: paint";
            EditorGUILayout.LabelField(
                $"{paintHint}  |  Right-click: remove  |  Q/E: rotate 60°  |  Ctrl+click: pick",
                EditorStyles.miniLabel);
        }
    }

    // ============================
    //  SCENE GUI
    // ============================

    void OnSceneGUI(SceneView sv)
    {
        if (metrics.width <= 0 || metrics.height <= 0) return;

        DrawGridOverlay();

        if (!toolActive) return;

        HandleSceneInput(sv);
        DrawGhostPreview();

        if (selectedSceneTile != null)
            DrawSelectedHighlight();
    }

    void HandleSceneInput(SceneView sv)
    {
        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;

        // Keyboard shortcuts (always active when tool is on)
        if (e.type == EventType.KeyDown)
        {
            if (e.keyCode == KeyCode.Q) { RotateBy(-60); e.Use(); return; }
            if (e.keyCode == KeyCode.E) { RotateBy(60); e.Use(); return; }
            if (e.keyCode == KeyCode.Delete && selectedSceneTile != null)
            {
                DeleteSelectedSceneTile();
                e.Use();
                return;
            }
        }

        // Raycast to hex plane
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        var plane = new Plane(Vector3.up, new Vector3(0, yOffset, 0));
        if (!plane.Raycast(ray, out float dist)) return;

        Vector3 hitPoint = ray.GetPoint(dist);
        ghostHex = HexGridHelper.WorldToHex(hitPoint, metrics);
        ghostValid = true;

        if (e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(controlId);
            return;
        }

        bool isLeftDown = e.type == EventType.MouseDown && e.button == 0;
        bool isLeftDrag = e.type == EventType.MouseDrag && e.button == 0 && (e.shift || paintMode);
        bool isLeftUp = e.type == EventType.MouseUp && e.button == 0;
        bool isRightDown = e.type == EventType.MouseDown && e.button == 1;
        bool isCtrlClick = isLeftDown && e.control;

        if (isLeftUp)
        {
            lastPaintedHex = new Vector2Int(int.MinValue, int.MinValue);
        }

        if (isCtrlClick)
        {
            PickTileFromScene(ghostHex);
            e.Use();
        }
        else if (isLeftDown || isLeftDrag)
        {
            if (selectedTileIndex >= 0 && HasSelectedTile())
            {
                bool isNewHex = ghostHex != lastPaintedHex;
                if (isLeftDown || (isLeftDrag && isNewHex))
                {
                    PlaceOrReplace(ghostHex);
                    lastPaintedHex = ghostHex;
                }
            }
            else
            {
                SelectSceneTile(ghostHex);
            }
            e.Use();
        }
        else if (isRightDown)
        {
            RemoveTile(ghostHex);
            e.Use();
        }

        sv.Repaint();
    }

    void DrawGhostPreview()
    {
        if (!ghostValid) return;

        Vector3 center = HexGridHelper.HexToWorld(ghostHex.x, ghostHex.y, metrics);
        center.y = yOffset;

        var corners = HexGridHelper.GetHexCorners(center, metrics, 0.95f);
        bool occupied = grid.ContainsKey(ghostHex) && grid[ghostHex] != null;
        bool hasBrush = HasSelectedTile();

        Color fillColor, lineColor;
        if (!hasBrush)
        {
            fillColor = occupied
                ? new Color(0.3f, 0.6f, 1f, 0.15f)
                : new Color(0.5f, 0.5f, 0.5f, 0.1f);
            lineColor = occupied
                ? new Color(0.3f, 0.6f, 1f, 0.6f)
                : new Color(0.5f, 0.5f, 0.5f, 0.4f);
        }
        else
        {
            fillColor = occupied
                ? new Color(1f, 0.7f, 0.2f, 0.2f)
                : new Color(0.3f, 1f, 0.5f, 0.2f);
            lineColor = occupied
                ? new Color(1f, 0.7f, 0.2f, 0.8f)
                : new Color(0.3f, 1f, 0.5f, 0.8f);
        }

        Handles.color = fillColor;
        Handles.DrawAAConvexPolygon(corners);

        Handles.color = lineColor;
        for (int i = 0; i < 6; i++)
            Handles.DrawLine(corners[i], corners[(i + 1) % 6]);

        // Rotation indicator
        if (hasBrush)
        {
            float rad = placementRotation * Mathf.Deg2Rad;
            Vector3 arrow = center + new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad)) * metrics.width * 0.35f;
            Handles.color = new Color(1f, 1f, 0f, 0.7f);
            Handles.DrawLine(center, arrow);
            Handles.DrawSolidDisc(arrow, Vector3.up, 0.06f);
        }

        // Label
        var style = new GUIStyle(EditorStyles.boldLabel) { fontSize = 10 };
        style.normal.textColor = lineColor;
        Handles.Label(center + Vector3.up * 0.3f, $"({ghostHex.x},{ghostHex.y})", style);
    }

    void DrawSelectedHighlight()
    {
        if (selectedSceneTile == null) return;

        Vector3 center = HexGridHelper.HexToWorld(selectedSceneHex.x, selectedSceneHex.y, metrics);
        center.y = yOffset;

        var corners = HexGridHelper.GetHexCorners(center, metrics, 1.02f);
        Handles.color = new Color(0f, 0.8f, 1f, 0.9f);
        for (int i = 0; i < 6; i++)
            Handles.DrawLine(corners[i], corners[(i + 1) % 6], 3f);
    }

    void DrawGridOverlay()
    {
        Handles.color = new Color(1f, 1f, 1f, 0.04f);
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

    void PlaceOrReplace(Vector2Int hex)
    {
        var tile = GetSelectedTile();
        if (tile == null) return;

        Vector3 worldPos = HexGridHelper.HexToWorld(hex.x, hex.y, metrics);
        worldPos.y = yOffset;

        if (grid.TryGetValue(hex, out var existing) && existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
            grid.Remove(hex);
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab(tile);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.Euler(0, placementRotation, 0);
        go.transform.localScale = placementScale;
        go.name = $"Hex_{hex.x}_{hex.y}_{tile.name}";

        if (gridParent != null)
            go.transform.SetParent(gridParent, true);

        Undo.RegisterCreatedObjectUndo(go, "Place Hex Tile");

        if (autoColliders)
            EnsureCollider(go);

        grid[hex] = go;

        selectedSceneTile = go;
        selectedSceneHex = hex;
    }

    void RemoveTile(Vector2Int hex)
    {
        if (!grid.TryGetValue(hex, out var go) || go == null) return;

        Undo.DestroyObjectImmediate(go);
        grid.Remove(hex);

        if (selectedSceneTile == go)
            selectedSceneTile = null;
    }

    void SelectSceneTile(Vector2Int hex)
    {
        if (grid.TryGetValue(hex, out var go) && go != null)
        {
            selectedSceneTile = go;
            selectedSceneHex = hex;
            Selection.activeGameObject = go;
            placementRotation = Mathf.Round(go.transform.eulerAngles.y / 60f) * 60f;
            placementScale = go.transform.localScale;
        }
        else
        {
            selectedSceneTile = null;
        }
    }

    void PickTileFromScene(Vector2Int hex)
    {
        if (!grid.TryGetValue(hex, out var go) || go == null) return;

        selectedSceneTile = go;
        selectedSceneHex = hex;
        placementRotation = Mathf.Round(go.transform.eulerAngles.y / 60f) * 60f;
        placementScale = go.transform.localScale;

        var prefabSource = PrefabUtility.GetCorrespondingObjectFromSource(go);
        if (prefabSource == null) return;

        string prefabPath = AssetDatabase.GetAssetPath(prefabSource);
        if (string.IsNullOrEmpty(prefabPath))
        {
            prefabSource = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
            if (prefabSource != null)
                prefabPath = AssetDatabase.GetAssetPath(prefabSource);
        }

        if (string.IsNullOrEmpty(prefabPath)) return;

        for (int ci = 0; ci < categories.Count; ci++)
        {
            for (int ti = 0; ti < categories[ci].tiles.Count; ti++)
            {
                if (AssetDatabase.GetAssetPath(categories[ci].tiles[ti].asset) == prefabPath)
                {
                    selectedCategoryIndex = ci;
                    selectedTileIndex = ti;
                    Repaint();
                    return;
                }
            }
        }
    }

    void ReplaceSelectedSceneTile()
    {
        if (selectedSceneTile == null || !HasSelectedTile()) return;
        PlaceOrReplace(selectedSceneHex);
    }

    void DeleteSelectedSceneTile()
    {
        if (selectedSceneTile == null) return;
        RemoveTile(selectedSceneHex);
        selectedSceneTile = null;
    }

    void RotateBy(float degrees)
    {
        placementRotation = (placementRotation + degrees + 360f) % 360f;

        if (selectedSceneTile != null)
        {
            Undo.RecordObject(selectedSceneTile.transform, "Rotate Hex Tile");
            selectedSceneTile.transform.rotation = Quaternion.Euler(0, placementRotation, 0);
        }

        Repaint();
    }

    // ============================
    //  BATCH SCALE
    // ============================

    void ApplyScaleToSelected()
    {
        var objects = Selection.gameObjects;
        if (objects == null || objects.Length == 0) return;

        var filtered = objects.Where(IsGridTile).ToArray();
        if (filtered.Length == 0)
        {
            Debug.LogWarning("[HexTilePlacer] None of the selected objects are grid tiles.");
            return;
        }
        BatchScaleAndReposition(filtered);
    }

    void ApplyScaleToAll()
    {
        var allObjects = grid.Values.Where(go => go != null && IsGridTile(go)).ToArray();
        if (allObjects.Length == 0) return;
        BatchScaleAndReposition(allObjects);
    }

    void BatchScaleAndReposition(GameObject[] objects)
    {
        if (metrics.width <= 0 || metrics.height <= 0) return;

        float scaleFactor = uniformScale ? placementScale.x : placementScale.x;

        HexMetrics scaledMetrics = new HexMetrics
        {
            orientation = metrics.orientation,
            width = metrics.width * scaleFactor,
            height = metrics.height * scaleFactor
        };

        Undo.SetCurrentGroupName("Batch Scale Hex Tiles");
        int undoGroup = Undo.GetCurrentGroup();

        int changed = 0;
        foreach (var go in objects)
        {
            if (go == null) continue;

            Undo.RecordObject(go.transform, "Scale Hex Tile");

            Vector2Int hex = HexGridHelper.WorldToHex(go.transform.position, metrics);
            Vector3 newPos = HexGridHelper.HexToWorld(hex.x, hex.y, scaledMetrics);
            newPos.y = preserveY ? go.transform.position.y : yOffset;

            go.transform.localScale = placementScale;
            go.transform.position = newPos;
            changed++;
        }

        metrics = scaledMetrics;
        metricsDetected = true;

        Undo.CollapseUndoOperations(undoGroup);
        RebuildGridCache();

        Debug.Log($"[HexTilePlacer] Scaled & repositioned {changed} tiles. New metrics: W={metrics.width:F3} H={metrics.height:F3}");
    }

    bool IsGridTile(GameObject go)
    {
        if (go == null) return false;

        if (gridParent != null && !go.transform.IsChildOf(gridParent))
            return false;

        string lower = go.name.ToLower();
        if (lower.Contains("hex") || lower.Contains("tile"))
            return true;

        var prefabSource = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
        if (prefabSource != null)
        {
            string path = AssetDatabase.GetAssetPath(prefabSource);
            if (!string.IsNullOrEmpty(path) && path.Replace('\\', '/').Contains(tileRootPath.Replace('\\', '/')))
                return true;
        }

        return false;
    }

    // ============================
    //  ALIGNMENT
    // ============================

    void AlignObjects(GameObject[] objects)
    {
        if (objects == null || objects.Length == 0) return;

        Undo.SetCurrentGroupName("Align Hex Tiles");
        int undoGroup = Undo.GetCurrentGroup();

        int moved = 0;
        foreach (var go in objects)
        {
            if (go == null) continue;

            Undo.RecordObject(go.transform, "Align Hex Tile");

            Vector3 pos = go.transform.position;
            Vector2Int hex = HexGridHelper.WorldToHex(pos, metrics);
            Vector3 snapped = HexGridHelper.HexToWorld(hex.x, hex.y, metrics);

            snapped.y = preserveY ? pos.y : yOffset;

            if (Vector3.Distance(pos, snapped) > 0.001f)
            {
                go.transform.position = snapped;
                moved++;
            }
        }

        Undo.CollapseUndoOperations(undoGroup);
        RebuildGridCache();

        Debug.Log($"[HexTilePlacer] Aligned {moved}/{objects.Length} tiles" +
            (preserveY ? " (Y preserved)" : $" (Y set to {yOffset})"));
    }

    void AlignAllInGrid()
    {
        var allObjects = grid.Values.Where(go => go != null).ToArray();
        AlignObjects(allObjects);
    }

    // ============================
    //  COLLIDERS
    // ============================

    void AddCollidersToObjects(GameObject[] objects)
    {
        if (objects == null || objects.Length == 0) return;

        Undo.SetCurrentGroupName("Add Hex Colliders");
        int undoGroup = Undo.GetCurrentGroup();

        int added = 0;
        foreach (var go in objects)
        {
            if (go == null) continue;
            if (EnsureCollider(go))
                added++;
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log($"[HexTilePlacer] Added colliders to {added}/{objects.Length} tiles");
    }

    void AddCollidersToAll()
    {
        var allObjects = grid.Values.Where(go => go != null).ToArray();
        AddCollidersToObjects(allObjects);
    }

    bool EnsureCollider(GameObject go)
    {
        if (go.GetComponent<Collider>() != null) return false;

        bool isSloped = go.name.ToLower().Contains("sloped") ||
                        go.name.ToLower().Contains("slope");

        if (isSloped)
        {
            var meshFilter = go.GetComponentInChildren<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                var mc = Undo.AddComponent<MeshCollider>(meshFilter.gameObject);
                mc.sharedMesh = meshFilter.sharedMesh;
                mc.convex = false;
                return true;
            }
        }

        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        var box = Undo.AddComponent<BoxCollider>(go);
        box.center = go.transform.InverseTransformPoint(bounds.center);
        box.size = go.transform.InverseTransformVector(bounds.size);
        box.size = new Vector3(
            Mathf.Abs(box.size.x),
            Mathf.Abs(box.size.y),
            Mathf.Abs(box.size.z));

        return true;
    }

    // ============================
    //  HIERARCHY ORGANIZER
    // ============================

    static readonly string[] TypeKeywords = { "coast", "river", "road", "water", "grass", "transition" };

    void OrganizeHierarchy()
    {
        var tiles = CollectAllTiles();
        if (tiles.Count == 0)
        {
            Debug.LogWarning("[HexTilePlacer] No tiles found. Set Grid Parent and click Rebuild Grid first.");
            return;
        }

        Transform root = gridParent;
        if (root == null)
        {
            var go = new GameObject("HexGrid");
            Undo.RegisterCreatedObjectUndo(go, "Create HexGrid Root");
            root = go.transform;
            gridParent = root;
        }

        Undo.SetCurrentGroupName("Organize Hex Hierarchy");
        int undoGroup = Undo.GetCurrentGroup();

        var groups = new Dictionary<string, Transform>();

        // Index existing direct-child groups under root (case-insensitive)
        for (int i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (child.GetComponent<Renderer>() != null) continue;
            if (PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) != null) continue;

            string key = child.name;
            if (!groups.ContainsKey(key))
                groups[key] = child;
        }

        int organized = 0;
        foreach (var tile in tiles)
        {
            if (tile == null) continue;

            string groupName = ClassifyTile(tile.name);

            if (!groups.TryGetValue(groupName, out var groupTf))
            {
                var groupGo = new GameObject(groupName);
                Undo.RegisterCreatedObjectUndo(groupGo, "Create Group");
                groupGo.transform.SetParent(root, false);
                groupTf = groupGo.transform;
                groups[groupName] = groupTf;
            }

            if (tile.transform.parent != groupTf)
            {
                Undo.SetTransformParent(tile.transform, groupTf, "Reparent Tile");
                organized++;
            }
        }

        // Remove empty groups
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var child = root.GetChild(i);
            if (child.childCount == 0 && child.GetComponent<Renderer>() == null)
                Undo.DestroyObjectImmediate(child.gameObject);
        }

        // Sort remaining groups alphabetically
        var sortedNames = new List<string>();
        for (int i = 0; i < root.childCount; i++)
            sortedNames.Add(root.GetChild(i).name);
        sortedNames.Sort();
        for (int i = 0; i < sortedNames.Count; i++)
        {
            var tf = root.Find(sortedNames[i]);
            if (tf != null) tf.SetSiblingIndex(i);
        }

        Undo.CollapseUndoOperations(undoGroup);
        RebuildGridCache();

        Debug.Log($"[HexTilePlacer] Organized {organized} tiles into {groups.Count} groups under '{root.name}'");
    }

    void FlattenHierarchy()
    {
        Transform root = gridParent;
        if (root == null)
        {
            Debug.LogWarning("[HexTilePlacer] Set a Grid Parent first.");
            return;
        }

        var tiles = CollectAllTiles();
        if (tiles.Count == 0) return;

        Undo.SetCurrentGroupName("Flatten Hex Hierarchy");
        int undoGroup = Undo.GetCurrentGroup();

        int moved = 0;
        foreach (var tile in tiles)
        {
            if (tile == null) continue;
            if (tile.transform.parent != root)
            {
                Undo.SetTransformParent(tile.transform, root, "Flatten Tile");
                moved++;
            }
        }

        // Recursively remove all empty groups
        CleanEmptyChildren(root);

        Undo.CollapseUndoOperations(undoGroup);
        RebuildGridCache();

        Debug.Log($"[HexTilePlacer] Flattened {moved} tiles under '{root.name}'");
    }

    void CleanEmptyChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            var child = parent.GetChild(i);
            CleanEmptyChildren(child);

            if (child.childCount == 0 &&
                child.GetComponent<Renderer>() == null &&
                child.GetComponent<MeshFilter>() == null &&
                PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject) == null)
            {
                Undo.DestroyObjectImmediate(child.gameObject);
            }
        }
    }

    List<GameObject> CollectAllTiles()
    {
        var tiles = new List<GameObject>();

        if (grid.Count > 0)
        {
            foreach (var kvp in grid)
            {
                if (kvp.Value != null)
                    tiles.Add(kvp.Value);
            }
        }

        if (tiles.Count == 0 && gridParent != null)
        {
            CollectTilesRecursive(gridParent, tiles);
        }

        return tiles;
    }

    void CollectTilesRecursive(Transform parent, List<GameObject> result)
    {
        foreach (Transform child in parent)
        {
            if (IsTileObject(child))
            {
                result.Add(child.gameObject);
            }
            else
            {
                CollectTilesRecursive(child, result);
            }
        }
    }

    string ClassifyTile(string tileName)
    {
        string lower = tileName.ToLower();

        bool isWaterless = lower.Contains("waterless");
        bool isSloped = lower.Contains("sloped") || lower.Contains("slope");

        foreach (var keyword in TypeKeywords)
        {
            if (lower.Contains(keyword))
            {
                string group = char.ToUpper(keyword[0]) + keyword.Substring(1);

                if (isWaterless)
                    return group + "_Waterless";
                if (isSloped)
                    return group + "_Sloped";

                return group;
            }
        }

        return "_Other";
    }

    // ============================
    //  TILE LIBRARY SCANNING
    // ============================

    void ScanTileLibrary()
    {
        categories.Clear();
        selectedTileIndex = -1;
        selectedCategoryIndex = 0;

        if (!AssetDatabase.IsValidFolder(tileRootPath)) return;

        var allCat = new TileCategory { name = "All" };

        var subFolders = AssetDatabase.GetSubFolders(tileRootPath);
        foreach (var folder in subFolders.OrderBy(f => f))
        {
            var cat = ScanFolder(folder);
            if (cat.tiles.Count > 0)
            {
                categories.Add(cat);
                allCat.tiles.AddRange(cat.tiles);
            }
        }

        var rootTiles = ScanFolderDirect(tileRootPath);
        if (rootTiles.Count > 0)
        {
            allCat.tiles.AddRange(rootTiles);
            categories.Insert(0, new TileCategory { name = "root", tiles = rootTiles });
        }

        if (allCat.tiles.Count > 0)
            categories.Insert(0, allCat);

        Repaint();
    }

    TileCategory ScanFolder(string folderPath)
    {
        string folderName = Path.GetFileName(folderPath);
        var cat = new TileCategory { name = folderName };

        cat.tiles.AddRange(ScanFolderDirect(folderPath));

        var subFolders = AssetDatabase.GetSubFolders(folderPath);
        foreach (var sub in subFolders.OrderBy(s => s))
        {
            var subTiles = ScanFolderDirect(sub);
            foreach (var t in subTiles)
                t.name = Path.GetFileName(sub) + "/" + t.name;
            cat.tiles.AddRange(subTiles);
        }

        return cat;
    }

    List<TileEntry> ScanFolderDirect(string folderPath)
    {
        var result = new List<TileEntry>();

        var guids = AssetDatabase.FindAssets("t:Model t:Prefab", new[] { folderPath });
        foreach (var guid in guids)
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (dir != folderPath.Replace('\\', '/')) continue;

            var ext = Path.GetExtension(assetPath).ToLower();
            if (ext == ".png" || ext == ".jpg" || ext == ".tga" || ext == ".psd" || ext == ".mat") continue;

            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (obj == null) continue;

            result.Add(new TileEntry
            {
                name = Path.GetFileNameWithoutExtension(assetPath),
                path = assetPath,
                asset = obj
            });
        }

        result.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return result;
    }

    // ============================
    //  METRICS DETECTION
    // ============================

    void DetectMetricsFromScene()
    {
        if (categories.Count == 0 || categories[0].tiles.Count == 0)
        {
            var go = Selection.activeGameObject;
            if (go != null)
            {
                metrics = HexGridHelper.MeasureTile(go);
                metricsDetected = true;
                RebuildGridCache();
                return;
            }
            Debug.LogWarning("[HexTilePlacer] No tiles found to detect metrics from. Select a tile in the scene or scan a folder first.");
            return;
        }

        GameObject refTile = null;
        foreach (var cat in categories)
        {
            foreach (var t in cat.tiles)
            {
                if (t.name.Contains("grass") && !t.name.Contains("sloped"))
                {
                    refTile = t.asset;
                    break;
                }
            }
            if (refTile != null) break;
        }

        if (refTile == null)
            refTile = categories[0].tiles.Count > 0 ? categories[0].tiles[0].asset : null;

        if (refTile == null) return;

        metrics = HexGridHelper.MeasureTile(refTile);
        metricsDetected = true;
        RebuildGridCache();
        Repaint();

        Debug.Log($"[HexTilePlacer] Detected metrics from '{refTile.name}': " +
            $"{(metrics.orientation == HexOrientation.PointyTop ? "Pointy" : "Flat")}-Top, " +
            $"W={metrics.width:F3}, H={metrics.height:F3}");
    }

    // ============================
    //  GRID CACHE
    // ============================

    void RebuildGridCache()
    {
        grid.Clear();
        if (metrics.width <= 0 || metrics.height <= 0) return;

        if (gridParent != null)
        {
            ScanChildren(gridParent);
        }
        else
        {
            var roots = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var t in roots)
            {
                if (t.parent != null) continue;
                ScanChildren(t);
            }
        }

        Repaint();
    }

    void ScanChildren(Transform root)
    {
        foreach (Transform child in root)
        {
            if (IsTileObject(child))
            {
                var hex = HexGridHelper.WorldToHex(child.position, metrics);
                if (!grid.ContainsKey(hex))
                    grid[hex] = child.gameObject;
            }
            else
            {
                ScanChildren(child);
            }
        }
    }

    bool IsTileObject(Transform t)
    {
        if (PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) != null)
            return true;

        if (t.GetComponent<Renderer>() != null || t.GetComponent<MeshFilter>() != null)
            return true;

        if (t.GetComponentInChildren<Renderer>() == null)
            return false;

        string lower = t.name.ToLower();
        return lower.Contains("hex") || lower.Contains("tile");
    }

    // ============================
    //  HELPERS
    // ============================

    bool HasSelectedTile()
    {
        if (selectedCategoryIndex < 0 || selectedCategoryIndex >= categories.Count) return false;
        var cat = categories[selectedCategoryIndex];
        return selectedTileIndex >= 0 && selectedTileIndex < cat.tiles.Count;
    }

    GameObject GetSelectedTile()
    {
        if (!HasSelectedTile()) return null;
        return categories[selectedCategoryIndex].tiles[selectedTileIndex].asset;
    }

    string GetSelectedTileName()
    {
        if (!HasSelectedTile()) return "None (click gallery to select)";
        return categories[selectedCategoryIndex].tiles[selectedTileIndex].name;
    }

    static Texture2D MakeTex(int w, int h, Color col)
    {
        var pix = new Color[w * h];
        for (int i = 0; i < pix.Length; i++) pix[i] = col;
        var tex = new Texture2D(w, h);
        tex.SetPixels(pix);
        tex.Apply();
        return tex;
    }

    // ============================
    //  DATA
    // ============================

    class TileCategory
    {
        public string name;
        public List<TileEntry> tiles = new();
    }

    class TileEntry
    {
        public string name;
        public string path;
        public GameObject asset;
        public Texture2D preview;
    }
}
