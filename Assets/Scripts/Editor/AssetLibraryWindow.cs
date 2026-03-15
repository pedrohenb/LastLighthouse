using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class AssetLibraryWindow : EditorWindow
{
    const string RootPath = "Assets/Art/Models";
    const float ThumbnailSize = 80f;
    const float PanelSplit = 200f;

    // Folder tree
    FolderNode rootNode;
    FolderNode selectedFolder;
    Vector2 folderScroll;

    // Asset grid
    List<AssetEntry> currentAssets = new();
    Vector2 assetScroll;
    int selectedAssetIndex = -1;

    // Placement
    float placementRotation;
    float placementYOffset = 0.5f;
    bool placementActive;
    bool parentToTile = true;
    Transform placementParent;

    [MenuItem("Tools/Last Lighthouse/Asset Library")]
    static void Open()
    {
        var win = GetWindow<AssetLibraryWindow>("Asset Library");
        win.minSize = new Vector2(560, 400);
    }

    void OnEnable()
    {
        BuildFolderTree();
        SceneView.duringSceneGui += OnSceneGUI;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    void OnGUI()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            DrawFolderPanel();
            DrawAssetPanel();
        }

        DrawPlacementBar();
    }

    // ============================
    //  FOLDER TREE (LEFT PANEL)
    // ============================

    void DrawFolderPanel()
    {
        using (new EditorGUILayout.VerticalScope(GUILayout.Width(PanelSplit)))
        {
            EditorGUILayout.LabelField("Folders", EditorStyles.boldLabel);

            if (GUILayout.Button("Refresh", EditorStyles.miniButton))
                BuildFolderTree();

            folderScroll = EditorGUILayout.BeginScrollView(folderScroll);
            if (rootNode != null)
            {
                foreach (var child in rootNode.children)
                    DrawFolderNode(child, 0);
            }
            EditorGUILayout.EndScrollView();
        }
    }

    void DrawFolderNode(FolderNode node, int indent)
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(indent * 16);

        bool isSelected = node == selectedFolder;
        var style = isSelected ? EditorStyles.boldLabel : EditorStyles.label;

        bool hasChildren = node.children.Count > 0;
        string arrow = hasChildren ? (node.expanded ? "v " : "> ") : "  ";
        string label = arrow + node.name + $" ({node.assetCount})";

        if (GUILayout.Button(label, style, GUILayout.ExpandWidth(true)))
        {
            if (hasChildren && node == selectedFolder)
                node.expanded = !node.expanded;
            else
                node.expanded = true;

            selectedFolder = node;
            LoadAssetsForFolder(node);
        }

        EditorGUILayout.EndHorizontal();

        if (node.expanded)
        {
            foreach (var child in node.children)
                DrawFolderNode(child, indent + 1);
        }
    }

    // ============================
    //  ASSET GRID (RIGHT PANEL)
    // ============================

    void DrawAssetPanel()
    {
        using (new EditorGUILayout.VerticalScope())
        {
            if (selectedFolder == null)
            {
                EditorGUILayout.HelpBox("Select a folder on the left to browse assets.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField($"{selectedFolder.path}  ({currentAssets.Count} assets)", EditorStyles.boldLabel);

            assetScroll = EditorGUILayout.BeginScrollView(assetScroll);

            float areaWidth = position.width - PanelSplit - 24;
            int columns = Mathf.Max(1, Mathf.FloorToInt(areaWidth / (ThumbnailSize + 8)));

            int col = 0;
            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < currentAssets.Count; i++)
            {
                if (col >= columns)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                    col = 0;
                }

                DrawAssetThumbnail(i);
                col++;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndScrollView();
        }
    }

    void DrawAssetThumbnail(int index)
    {
        var entry = currentAssets[index];
        bool isSelected = index == selectedAssetIndex;

        var boxStyle = new GUIStyle(GUI.skin.box);
        if (isSelected)
        {
            boxStyle.normal.background = MakeTex(2, 2, new Color(0.2f, 0.5f, 0.9f, 0.4f));
        }

        using (new EditorGUILayout.VerticalScope(boxStyle, GUILayout.Width(ThumbnailSize + 4), GUILayout.Height(ThumbnailSize + 22)))
        {
            if (entry.preview == null || entry.preview.width <= 1)
                entry.preview = AssetPreview.GetAssetPreview(entry.asset);

            var previewTex = entry.preview != null ? entry.preview : AssetPreview.GetMiniThumbnail(entry.asset);

            var rect = GUILayoutUtility.GetRect(ThumbnailSize, ThumbnailSize, GUILayout.Width(ThumbnailSize));
            if (previewTex != null)
                GUI.DrawTexture(rect, previewTex, ScaleMode.ScaleToFit);

            var nameStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip
            };
            EditorGUILayout.LabelField(entry.name, nameStyle, GUILayout.Width(ThumbnailSize));

            if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
            {
                selectedAssetIndex = index;
                placementActive = true;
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
        var barRect = EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        string assetName = selectedAssetIndex >= 0 && selectedAssetIndex < currentAssets.Count
            ? currentAssets[selectedAssetIndex].name
            : "None";
        EditorGUILayout.LabelField($"Selected: {assetName}", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Rotation:", GUILayout.Width(60));
            for (int deg = 0; deg < 360; deg += 60)
            {
                bool on = Mathf.Approximately(placementRotation, deg);
                if (GUILayout.Toggle(on, $"{deg}", EditorStyles.miniButton, GUILayout.Width(36)))
                    placementRotation = deg;
            }
        }

        placementRotation = EditorGUILayout.Slider("Free Rotation", placementRotation, 0f, 360f);
        placementYOffset = EditorGUILayout.FloatField("Y Offset", placementYOffset);

        using (new EditorGUILayout.HorizontalScope())
        {
            parentToTile = EditorGUILayout.Toggle("Parent to tile", parentToTile);
            placementParent = (Transform)EditorGUILayout.ObjectField("Or parent to:", placementParent, typeof(Transform), true);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            placementActive = GUILayout.Toggle(placementActive,
                placementActive ? "Scene Placement ON (click tiles)" : "Enable Scene Placement",
                "Button");

            using (new EditorGUI.DisabledScope(selectedAssetIndex < 0 || Selection.activeGameObject == null))
            {
                if (GUILayout.Button("Place on Selection"))
                    PlaceOnSelected();
            }
        }

        EditorGUILayout.EndVertical();
    }

    // ============================
    //  SCENE INTERACTION
    // ============================

    void OnSceneGUI(SceneView sv)
    {
        if (!placementActive) return;
        if (selectedAssetIndex < 0 || selectedAssetIndex >= currentAssets.Count) return;

        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        Event e = Event.current;

        if (e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(controlId);
            return;
        }

        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (!Physics.Raycast(ray, out var hit, 500f))
        {
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float dist)) return;
            Vector3 hitPoint = ray.GetPoint(dist);

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                PlaceAssetAt(hitPoint);
                e.Use();
            }
            return;
        }

        Vector3 tilePos = hit.collider.transform.position;

        Handles.color = new Color(0.2f, 0.6f, 1f, 0.5f);
        Handles.DrawWireCube(tilePos + Vector3.up * placementYOffset, Vector3.one * 0.8f);

        if (e.type == EventType.MouseDown && e.button == 0)
        {
            PlaceAssetAt(tilePos, hit.collider.transform);
            e.Use();
        }

        sv.Repaint();
    }

    void PlaceAssetAt(Vector3 position, Transform tile = null)
    {
        if (selectedAssetIndex < 0 || selectedAssetIndex >= currentAssets.Count) return;
        var entry = currentAssets[selectedAssetIndex];
        if (entry.asset == null) return;

        var go = (GameObject)PrefabUtility.InstantiatePrefab(entry.asset);
        go.transform.position = position + Vector3.up * placementYOffset;
        go.transform.rotation = Quaternion.Euler(0, placementRotation, 0);

        if (parentToTile && tile != null)
            go.transform.SetParent(tile, true);
        else if (placementParent != null)
            go.transform.SetParent(placementParent, true);

        Undo.RegisterCreatedObjectUndo(go, $"Place {entry.name}");
        Selection.activeGameObject = go;
    }

    void PlaceOnSelected()
    {
        if (Selection.activeGameObject == null) return;
        PlaceAssetAt(Selection.activeGameObject.transform.position, Selection.activeGameObject.transform);
    }

    // ============================
    //  DATA STRUCTURES
    // ============================

    class FolderNode
    {
        public string name;
        public string path;
        public bool expanded;
        public int assetCount;
        public List<FolderNode> children = new();
    }

    class AssetEntry
    {
        public string name;
        public string path;
        public GameObject asset;
        public Texture2D preview;
    }

    // ============================
    //  FOLDER TREE BUILDER
    // ============================

    void BuildFolderTree()
    {
        rootNode = new FolderNode { name = "Models", path = RootPath, expanded = true };
        BuildFolderRecursive(rootNode, RootPath);
        selectedFolder = null;
        currentAssets.Clear();
        selectedAssetIndex = -1;
    }

    void BuildFolderRecursive(FolderNode node, string path)
    {
        if (!AssetDatabase.IsValidFolder(path)) return;

        var subFolders = AssetDatabase.GetSubFolders(path);
        foreach (var sub in subFolders.OrderBy(s => s))
        {
            var child = new FolderNode
            {
                name = Path.GetFileName(sub),
                path = sub,
                assetCount = CountFbxInFolder(sub)
            };
            BuildFolderRecursive(child, sub);
            node.children.Add(child);
        }
    }

    int CountFbxInFolder(string folderPath)
    {
        var guids = AssetDatabase.FindAssets("t:Model", new[] { folderPath });
        int count = 0;
        foreach (var guid in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(p).Replace('\\', '/') == folderPath.Replace('\\', '/'))
                count++;
        }
        return count;
    }

    void LoadAssetsForFolder(FolderNode node)
    {
        currentAssets.Clear();
        selectedAssetIndex = -1;

        var guids = AssetDatabase.FindAssets("t:Model", new[] { node.path });
        foreach (var guid in guids)
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var dir = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (dir != node.path.Replace('\\', '/')) continue;

            var obj = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (obj == null) continue;

            currentAssets.Add(new AssetEntry
            {
                name = Path.GetFileNameWithoutExtension(assetPath),
                path = assetPath,
                asset = obj,
                preview = AssetPreview.GetAssetPreview(obj)
            });
        }

        currentAssets.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        Repaint();
    }

    // ============================
    //  HELPERS
    // ============================

    static Texture2D MakeTex(int width, int height, Color color)
    {
        var pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        var tex = new Texture2D(width, height);
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }
}
