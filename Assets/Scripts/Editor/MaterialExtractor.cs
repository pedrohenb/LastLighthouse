using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class MaterialExtractor : EditorWindow
{
    const string OutputFolder = "Assets/Art/Materials";

    Vector2 scroll;
    List<MatEntry> entries = new();
    bool scanned;
    string filterText = "";
    bool showOnlyEmbedded = true;
    int sortMode; // 0=name, 1=shader, 2=object

    struct MatEntry
    {
        public Material material;
        public string sourcePath;
        public string objectName;
        public bool isEmbedded;
        public bool selected;
        public Color tweakedColor;
        public bool colorEdited;
        public Material extractedAsset;
    }

    [MenuItem("Tools/Last Lighthouse/Material Extractor")]
    static void ShowWindow()
    {
        var win = GetWindow<MaterialExtractor>("Material Extractor");
        win.minSize = new Vector2(480, 400);
        win.Show();
    }

    void OnGUI()
    {
        EditorGUILayout.Space(4);
        DrawToolbar();
        EditorGUILayout.Space(4);

        if (!scanned)
        {
            EditorGUILayout.HelpBox(
                "Click 'Scan Scene' to find all materials used by renderers in the active scene.\n" +
                "Embedded materials (inside FBX/OBJ) will be marked for extraction.",
                MessageType.Info);
            return;
        }

        DrawFilterBar();
        DrawMaterialList();
        EditorGUILayout.Space(4);
        DrawActions();
    }

    void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        if (GUILayout.Button("Scan Scene", EditorStyles.toolbarButton, GUILayout.Width(100)))
            ScanScene();

        if (scanned)
        {
            int total = entries.Count;
            int embedded = entries.Count(e => e.isEmbedded);
            int selected = entries.Count(e => e.selected);
            GUILayout.Label($"  {total} materials  |  {embedded} embedded  |  {selected} selected", EditorStyles.miniLabel);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Select All", EditorStyles.toolbarButton, GUILayout.Width(70)))
                SetSelectionAll(true);
            if (GUILayout.Button("Select None", EditorStyles.toolbarButton, GUILayout.Width(80)))
                SetSelectionAll(false);
            if (GUILayout.Button("Select Embedded", EditorStyles.toolbarButton, GUILayout.Width(100)))
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    e.selected = e.isEmbedded;
                    entries[i] = e;
                }
            }
        }

        EditorGUILayout.EndHorizontal();
    }

    void DrawFilterBar()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Filter:", GUILayout.Width(40));
        filterText = EditorGUILayout.TextField(filterText);
        showOnlyEmbedded = GUILayout.Toggle(showOnlyEmbedded, "Embedded Only", GUILayout.Width(110));
        EditorGUILayout.EndHorizontal();
    }

    void DrawMaterialList()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.material == null) continue;
            if (showOnlyEmbedded && !e.isEmbedded) continue;

            string matName = e.material.name;
            if (!string.IsNullOrEmpty(filterText) &&
                !matName.ToLower().Contains(filterText.ToLower()) &&
                !e.objectName.ToLower().Contains(filterText.ToLower()))
                continue;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            e.selected = EditorGUILayout.Toggle(e.selected, GUILayout.Width(20));

            var preview = AssetPreview.GetAssetPreview(e.material);
            if (preview != null)
                GUILayout.Label(preview, GUILayout.Width(40), GUILayout.Height(40));
            else
                GUILayout.Label("", GUILayout.Width(40), GUILayout.Height(40));

            EditorGUILayout.BeginVertical();

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(matName, EditorStyles.boldLabel, GUILayout.Width(200));
            if (e.isEmbedded)
            {
                GUILayout.Label("[EMBEDDED]", EditorStyles.miniLabel);
            }
            else if (e.extractedAsset != null)
            {
                GUILayout.Label("[EXTRACTED]", EditorStyles.miniLabel);
            }
            else
            {
                GUILayout.Label("[Asset]", EditorStyles.miniLabel);
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField($"Object: {e.objectName}  |  Shader: {e.material.shader.name}",
                EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Color:", GUILayout.Width(40));
            Color baseColor = GetBaseColor(e.material);
            Color displayColor = e.colorEdited ? e.tweakedColor : baseColor;
            Color newColor = EditorGUILayout.ColorField(displayColor, GUILayout.Width(120));
            if (newColor != displayColor)
            {
                e.tweakedColor = newColor;
                e.colorEdited = true;
            }
            if (e.colorEdited && GUILayout.Button("Apply", GUILayout.Width(50)))
            {
                ApplyColor(e.material, e.tweakedColor);
                e.colorEdited = false;
                SceneView.RepaintAll();
            }
            if (e.colorEdited && GUILayout.Button("Reset", GUILayout.Width(50)))
            {
                e.tweakedColor = baseColor;
                e.colorEdited = false;
            }
            if (GUILayout.Button("Ping", GUILayout.Width(40)))
            {
                EditorGUIUtility.PingObject(e.material);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            entries[i] = e;
        }

        EditorGUILayout.EndScrollView();
    }

    void DrawActions()
    {
        int selectedCount = entries.Count(e => e.selected);
        EditorGUILayout.BeginHorizontal();

        GUI.enabled = selectedCount > 0;
        if (GUILayout.Button($"Extract Selected ({selectedCount})", GUILayout.Height(30)))
            ExtractSelected();

        if (GUILayout.Button("Extract & Reassign All Embedded", GUILayout.Height(30)))
            ExtractAndReassignAllEmbedded();

        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
    }

    void ScanScene()
    {
        entries.Clear();
        var seen = new HashSet<Material>();
        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);

        foreach (var rend in renderers)
        {
            foreach (var mat in rend.sharedMaterials)
            {
                if (mat == null || seen.Contains(mat)) continue;
                seen.Add(mat);

                string assetPath = AssetDatabase.GetAssetPath(mat);
                bool embedded = !string.IsNullOrEmpty(assetPath) &&
                                !assetPath.EndsWith(".mat") &&
                                AssetDatabase.IsSubAsset(mat);

                entries.Add(new MatEntry
                {
                    material = mat,
                    sourcePath = assetPath,
                    objectName = rend.gameObject.name,
                    isEmbedded = embedded,
                    selected = embedded,
                    tweakedColor = GetBaseColor(mat),
                    colorEdited = false,
                    extractedAsset = null
                });
            }
        }

        entries.Sort((a, b) => string.Compare(a.material.name, b.material.name));
        scanned = true;
        Repaint();
    }

    void ExtractSelected()
    {
        EnsureOutputFolder();
        int extracted = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!e.selected) continue;

            var newMat = ExtractMaterial(e.material, e.objectName);
            if (newMat != null)
            {
                if (e.colorEdited)
                    ApplyColor(newMat, e.tweakedColor);

                e.extractedAsset = newMat;
                e.isEmbedded = false;
                e.selected = false;
                entries[i] = e;
                extracted++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[MaterialExtractor] Extracted {extracted} materials to {OutputFolder}");
    }

    void ExtractAndReassignAllEmbedded()
    {
        EnsureOutputFolder();
        var materialMap = new Dictionary<Material, Material>();
        int extracted = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (!e.isEmbedded) continue;

            var newMat = ExtractMaterial(e.material, e.objectName);
            if (newMat != null)
            {
                if (e.colorEdited)
                    ApplyColor(newMat, e.tweakedColor);

                materialMap[e.material] = newMat;
                e.extractedAsset = newMat;
                e.material = newMat;
                e.isEmbedded = false;
                e.selected = false;
                entries[i] = e;
                extracted++;
            }
        }

        if (materialMap.Count > 0)
        {
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            int reassigned = 0;
            foreach (var rend in renderers)
            {
                var mats = rend.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && materialMap.TryGetValue(mats[m], out var replacement))
                    {
                        mats[m] = replacement;
                        changed = true;
                    }
                }
                if (changed)
                {
                    Undo.RecordObject(rend, "Reassign Materials");
                    rend.sharedMaterials = mats;
                    EditorUtility.SetDirty(rend);
                    reassigned++;
                }
            }

            Debug.Log($"[MaterialExtractor] Extracted {extracted} materials, reassigned on {reassigned} renderers");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        SceneView.RepaintAll();
    }

    Material ExtractMaterial(Material source, string contextName)
    {
        string safeName = SanitizeFileName(source.name);
        if (string.IsNullOrEmpty(safeName) || safeName == "Default-Material")
            safeName = SanitizeFileName(contextName) + "_mat";

        string path = AssetDatabase.GenerateUniqueAssetPath($"{OutputFolder}/{safeName}.mat");

        var newMat = new Material(source);
        newMat.name = Path.GetFileNameWithoutExtension(path);

        AssetDatabase.CreateAsset(newMat, path);
        return AssetDatabase.LoadAssetAtPath<Material>(path);
    }

    static Color GetBaseColor(Material mat)
    {
        if (mat.HasProperty("_BaseColor"))
            return mat.GetColor("_BaseColor");
        if (mat.HasProperty("_Color"))
            return mat.GetColor("_Color");
        return Color.white;
    }

    static void ApplyColor(Material mat, Color color)
    {
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
    }

    void SetSelectionAll(bool state)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            e.selected = state;
            entries[i] = e;
        }
    }

    static void EnsureOutputFolder()
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
        {
            string parent = Path.GetDirectoryName(OutputFolder).Replace('\\', '/');
            string folder = Path.GetFileName(OutputFolder);
            if (!AssetDatabase.IsValidFolder(parent))
                AssetDatabase.CreateFolder("Assets/Art", "Materials");
            else
                AssetDatabase.CreateFolder(parent, folder);
        }
    }

    static string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "material";
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new System.Text.StringBuilder();
        foreach (char c in name)
        {
            if (System.Array.IndexOf(invalid, c) < 0 && c != ' ')
                clean.Append(c);
            else if (c == ' ')
                clean.Append('_');
        }
        return clean.Length > 0 ? clean.ToString() : "material";
    }
}
