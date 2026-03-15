using UnityEngine;
using UnityEditor;

public class NightPreviewWindow : EditorWindow
{
    bool isNight;
    float beamYaw;
    float previewSlider;

    Color savedAmbient;
    Color savedSkyColor;
    Color savedEquatorColor;
    Color savedGroundColor;
    float savedAmbientIntensity;
    Color savedSunColor;
    float savedSunIntensity;
    Quaternion savedSunRotation;
    float savedReflectionIntensity;

    Light previewSpotlight;
    Light previewGlow;
    Light previewMoon;
    GameObject spotlightGO;
    GameObject glowGO;
    GameObject moonGO;

    BeamData beamData;

    [Header("Night Tuning")]
    Color nightAmbientColor = new(0.02f, 0.03f, 0.08f);
    float nightAmbientIntensity = 0.15f;
    Color nightSunColor = new(0.06f, 0.08f, 0.18f);
    float nightSunIntensity = 0.05f;

    Color moonColor = new(0.3f, 0.35f, 0.6f);
    float moonIntensity = 0.2f;
    Vector3 moonRotation = new(65f, 140f, 0f);

    Vector2 scrollPos;

    [MenuItem("Tools/Last Lighthouse/Night Preview")]
    static void Open()
    {
        var win = GetWindow<NightPreviewWindow>("Night Preview");
        win.minSize = new Vector2(320, 500);
    }

    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        LoadFromDayNightCycle();
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        if (isNight) RestoreDay();
        Cleanup();
    }

    void LoadFromDayNightCycle()
    {
        var dnc = Object.FindFirstObjectByType<DayNightCycle>();
        if (dnc == null) return;

        var so = new SerializedObject(dnc);
        var prop = so.FindProperty("nightAmbient");
        if (prop != null) nightAmbientColor = prop.colorValue;
        prop = so.FindProperty("nightLightColor");
        if (prop != null) nightSunColor = prop.colorValue;
        prop = so.FindProperty("nightLightIntensity");
        if (prop != null) nightSunIntensity = prop.floatValue;
        prop = so.FindProperty("moonColor");
        if (prop != null) moonColor = prop.colorValue;
        prop = so.FindProperty("moonIntensity");
        if (prop != null) moonIntensity = prop.floatValue;
        prop = so.FindProperty("moonRotation");
        if (prop != null) moonRotation = prop.vector3Value;
    }

    void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Night Lighting Preview", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Tune night lighting without entering Play mode.\n" +
            "Use 'Apply to DayNightCycle' to save your changes back to the component.",
            MessageType.Info);

        EditorGUILayout.Space(6);
        beamData = (BeamData)EditorGUILayout.ObjectField("Beam Data", beamData, typeof(BeamData), false);

        EditorGUILayout.Space(4);
        previewSlider = EditorGUILayout.Slider("Day / Night", previewSlider, 0f, 1f);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Day", GUILayout.Height(24))) previewSlider = 0f;
        if (GUILayout.Button("Dusk", GUILayout.Height(24))) previewSlider = 0.5f;
        if (GUILayout.Button("Night", GUILayout.Height(24))) previewSlider = 1f;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Night Ambient", EditorStyles.boldLabel);
        nightAmbientColor = EditorGUILayout.ColorField("Ambient Color", nightAmbientColor);
        nightAmbientIntensity = EditorGUILayout.Slider("Ambient Intensity", nightAmbientIntensity, 0f, 1f);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Sun (at Night)", EditorStyles.boldLabel);
        nightSunColor = EditorGUILayout.ColorField("Sun Color", nightSunColor);
        nightSunIntensity = EditorGUILayout.Slider("Sun Intensity", nightSunIntensity, 0f, 1f);

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("Moon", EditorStyles.boldLabel);
        moonColor = EditorGUILayout.ColorField("Moon Color", moonColor);
        moonIntensity = EditorGUILayout.Slider("Moon Intensity", moonIntensity, 0f, 2f);
        moonRotation = EditorGUILayout.Vector3Field("Moon Rotation", moonRotation);

        if (beamData != null)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Beacon Light", EditorStyles.boldLabel);
            beamYaw = EditorGUILayout.Slider("Beam Yaw", beamYaw, 0f, 360f);

            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("Quick Beam Tuning", EditorStyles.miniLabel);
            beamData.spotlightIntensity = EditorGUILayout.Slider("Spot Intensity", beamData.spotlightIntensity, 0f, 200f);
            beamData.spotlightRange = EditorGUILayout.Slider("Spot Range", beamData.spotlightRange, 1f, 80f);
            beamData.spotlightColor = EditorGUILayout.ColorField("Spot Color", beamData.spotlightColor);
            beamData.beamAngle = EditorGUILayout.Slider("Beam Angle", beamData.beamAngle, 5f, 120f);

            if (beamData.useInteriorGlow)
            {
                EditorGUILayout.Space(2);
                beamData.glowIntensity = EditorGUILayout.Slider("Glow Intensity", beamData.glowIntensity, 0f, 50f);
                beamData.glowRange = EditorGUILayout.Slider("Glow Range", beamData.glowRange, 0.5f, 20f);
                beamData.glowColor = EditorGUILayout.ColorField("Glow Color", beamData.glowColor);
            }

            if (GUI.changed)
                EditorUtility.SetDirty(beamData);
        }

        EditorGUILayout.Space(10);

        if (GUILayout.Button("Apply to DayNightCycle", GUILayout.Height(28)))
            ApplyToDayNightCycle();

        if (GUILayout.Button("Reset to Day", GUILayout.Height(28)))
        {
            previewSlider = 0f;
            if (isNight) { RestoreDay(); Cleanup(); isNight = false; }
        }

        EditorGUILayout.EndScrollView();

        bool shouldBeNight = previewSlider > 0.01f;
        if (shouldBeNight && !isNight) { SaveDayState(); isNight = true; }
        else if (!shouldBeNight && isNight) { RestoreDay(); Cleanup(); isNight = false; }

        if (isNight)
            ApplyNightPreview(previewSlider);
    }

    void ApplyToDayNightCycle()
    {
        var dnc = Object.FindFirstObjectByType<DayNightCycle>();
        if (dnc == null) { Debug.LogWarning("No DayNightCycle found in scene."); return; }

        Undo.RecordObject(dnc, "Apply Night Settings");
        var so = new SerializedObject(dnc);

        SetProp(so, "nightAmbient", nightAmbientColor);
        SetProp(so, "nightLightColor", nightSunColor);
        SetFloatProp(so, "nightLightIntensity", nightSunIntensity);
        SetProp(so, "moonColor", moonColor);
        SetFloatProp(so, "moonIntensity", moonIntensity);
        SetVectorProp(so, "moonRotation", moonRotation);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(dnc);
        Debug.Log("[NightPreview] Applied settings to DayNightCycle.");
    }

    static void SetProp(SerializedObject so, string name, Color val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.colorValue = val;
    }

    static void SetFloatProp(SerializedObject so, string name, float val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.floatValue = val;
    }

    static void SetVectorProp(SerializedObject so, string name, Vector3 val)
    {
        var p = so.FindProperty(name);
        if (p != null) p.vector3Value = val;
    }

    void SaveDayState()
    {
        savedAmbient = RenderSettings.ambientLight;
        savedSkyColor = RenderSettings.ambientSkyColor;
        savedEquatorColor = RenderSettings.ambientEquatorColor;
        savedGroundColor = RenderSettings.ambientGroundColor;
        savedAmbientIntensity = RenderSettings.ambientIntensity;
        savedReflectionIntensity = RenderSettings.reflectionIntensity;

        var sun = FindSun();
        if (sun != null)
        {
            savedSunColor = sun.color;
            savedSunIntensity = sun.intensity;
            savedSunRotation = sun.transform.rotation;
        }
    }

    void RestoreDay()
    {
        RenderSettings.ambientLight = savedAmbient;
        RenderSettings.ambientSkyColor = savedSkyColor;
        RenderSettings.ambientEquatorColor = savedEquatorColor;
        RenderSettings.ambientGroundColor = savedGroundColor;
        RenderSettings.ambientIntensity = savedAmbientIntensity;
        RenderSettings.reflectionIntensity = savedReflectionIntensity;

        var sun = FindSun();
        if (sun != null)
        {
            sun.color = savedSunColor;
            sun.intensity = savedSunIntensity;
            sun.transform.rotation = savedSunRotation;
        }

        SceneView.RepaintAll();
    }

    void ApplyNightPreview(float t)
    {
        Color dayAmb = new(0.85f, 0.80f, 0.65f);
        Color amb = Color.Lerp(dayAmb, nightAmbientColor, t);
        float ambInt = Mathf.Lerp(1f, nightAmbientIntensity, t);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = amb * ambInt;
        RenderSettings.ambientSkyColor = amb * ambInt;
        RenderSettings.ambientEquatorColor = amb * ambInt * 0.7f;
        RenderSettings.ambientGroundColor = amb * ambInt * 0.4f;
        RenderSettings.ambientIntensity = ambInt;
        RenderSettings.reflectionIntensity = Mathf.Lerp(1f, 0f, t);

        var sun = FindSun();
        if (sun != null)
        {
            sun.color = Color.Lerp(new Color(1f, 0.95f, 0.85f), nightSunColor, t);
            sun.intensity = Mathf.Lerp(1.4f, nightSunIntensity, t);
            Vector3 dayRot = new(50f, -30f, 0f);
            Vector3 nightRot = new(15f, -60f, 0f);
            sun.transform.rotation = Quaternion.Euler(Vector3.Lerp(dayRot, nightRot, t));
        }

        EnsureMoon();
        if (previewMoon != null)
        {
            previewMoon.intensity = moonIntensity * t;
            previewMoon.color = moonColor;
            moonGO.transform.rotation = Quaternion.Euler(moonRotation);
        }

        if (beamData != null && beamData.useSpotlight)
        {
            var beamPivot = FindBeamPivot();
            EnsureSpotlight(beamPivot);
            if (previewSpotlight != null)
            {
                previewSpotlight.enabled = t > 0.3f;
                previewSpotlight.intensity = beamData.spotlightIntensity * Mathf.Clamp01((t - 0.3f) / 0.3f);
                previewSpotlight.color = beamData.spotlightColor;
                previewSpotlight.range = beamData.spotlightRange;
                previewSpotlight.spotAngle = beamData.beamAngle;
                previewSpotlight.innerSpotAngle = beamData.beamAngle * 0.6f;

                Vector3 pos = GetBeamPosition(beamPivot);
                spotlightGO.transform.position = pos;
                float tilt = beamData.beamPivotY > 0
                    ? Mathf.Atan2(beamData.beamPivotY, beamData.beamRange * 0.5f) * Mathf.Rad2Deg
                    : 20f;
                spotlightGO.transform.rotation = Quaternion.Euler(tilt, beamYaw, 0);
            }

            if (beamData.useInteriorGlow)
            {
                EnsureGlow(beamPivot);
                if (previewGlow != null)
                {
                    previewGlow.enabled = t > 0.3f;
                    previewGlow.intensity = beamData.glowIntensity * Mathf.Clamp01((t - 0.3f) / 0.3f);
                    previewGlow.color = beamData.glowColor;
                    previewGlow.range = beamData.glowRange;
                    glowGO.transform.position = GetBeamPosition(beamPivot);
                }
            }
        }

        SceneView.RepaintAll();
    }

    Vector3 GetBeamPosition(Transform pivot)
    {
        if (pivot != null) return pivot.position;
        var lighthouse = Object.FindFirstObjectByType<Lighthouse>();
        if (lighthouse != null)
            return lighthouse.transform.position + Vector3.up * (beamData != null ? beamData.beamPivotY : 3.5f);
        return Vector3.up * 3.5f;
    }

    void EnsureMoon()
    {
        if (previewMoon != null) return;
        moonGO = new GameObject("_NightPreview_Moon") { hideFlags = HideFlags.HideAndDontSave };
        moonGO.transform.rotation = Quaternion.Euler(moonRotation);
        previewMoon = moonGO.AddComponent<Light>();
        previewMoon.type = LightType.Directional;
        previewMoon.shadows = LightShadows.Soft;
        previewMoon.shadowStrength = 0.4f;
    }

    void EnsureSpotlight(Transform pivot)
    {
        if (previewSpotlight != null) return;
        spotlightGO = new GameObject("_NightPreview_Beam") { hideFlags = HideFlags.HideAndDontSave };
        spotlightGO.transform.position = GetBeamPosition(pivot);
        previewSpotlight = spotlightGO.AddComponent<Light>();
        previewSpotlight.type = LightType.Spot;
        previewSpotlight.shadows = LightShadows.Soft;
        previewSpotlight.shadowStrength = 0.7f;
        previewSpotlight.shadowResolution = UnityEngine.Rendering.LightShadowResolution.High;
    }

    void EnsureGlow(Transform pivot)
    {
        if (previewGlow != null) return;
        glowGO = new GameObject("_NightPreview_Glow") { hideFlags = HideFlags.HideAndDontSave };
        glowGO.transform.position = GetBeamPosition(pivot);
        previewGlow = glowGO.AddComponent<Light>();
        previewGlow.type = LightType.Point;
        previewGlow.shadows = LightShadows.None;
    }

    void Cleanup()
    {
        if (spotlightGO != null) DestroyImmediate(spotlightGO);
        if (moonGO != null) DestroyImmediate(moonGO);
        if (glowGO != null) DestroyImmediate(glowGO);
        previewSpotlight = null;
        previewMoon = null;
        previewGlow = null;
        spotlightGO = null;
        moonGO = null;
        glowGO = null;
    }

    Transform FindBeamPivot()
    {
        var beam = Object.FindFirstObjectByType<LighthouseBeam>();
        return beam != null ? beam.transform : null;
    }

    Light FindSun()
    {
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l.type == LightType.Directional && l != previewMoon)
                return l;
        }
        return null;
    }

    void OnSceneGUI(SceneView sv)
    {
        if (!isNight || beamData == null || spotlightGO == null) return;

        Handles.color = new Color(1f, 0.9f, 0.3f, 0.3f);
        Vector3 origin = spotlightGO.transform.position;
        Vector3 fwd = spotlightGO.transform.forward;
        float angle = beamData.beamAngle;
        float range = beamData.beamRange;

        Vector3 dirL = Quaternion.Euler(0, -angle * 0.5f, 0) * fwd;
        Vector3 dirR = Quaternion.Euler(0, angle * 0.5f, 0) * fwd;
        Handles.DrawLine(origin, origin + dirL * range);
        Handles.DrawLine(origin, origin + dirR * range);
        Handles.DrawWireArc(origin, Vector3.up, dirL, angle, range);
    }
}
