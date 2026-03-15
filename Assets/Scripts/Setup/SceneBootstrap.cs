using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class SceneBootstrap : MonoBehaviour
{
    [Header("3D Models (for runtime-spawned objects)")]
    [SerializeField] ModelLibrary models;

    [Header("Data")]
    [SerializeField] BeamData beamData;
    [SerializeField] ProgressionData progressionData;
    [SerializeField] EnemyStatProfile crawlerProfile;
    [SerializeField] EnemyStatProfile spitterProfile;
    [SerializeField] EnemyStatProfile bruteProfile;
    [SerializeField] EnemyStatProfile wraithProfile;

    [Header("HP Bar")]
    [SerializeField] Microlight.MicroBar.MicroBar hpBarPrefab;

    [Header("Lighting")]
    [Tooltip("Drag your scene's directional light here. If set, skips creating one.")]
    [SerializeField] Light directionalLight;

    [Header("Camera")]
    [Tooltip("Leave empty to use Camera.main")]
    [SerializeField] Camera cam;

    void Awake()
    {
        SetRenderQuality();
        CreateManagers();
        SetupCamera();
        CreateUI();
        EnsureLighting();
        EnsureEventSystem();
        TagPlayerIfNeeded();
        InjectBeamData();
    }

    void SetRenderQuality()
    {
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, true);
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = 60f;
        QualitySettings.shadowCascades = 4;
        QualitySettings.antiAliasing = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        QualitySettings.softParticles = true;
        QualitySettings.realtimeReflectionProbes = true;
        Application.targetFrameRate = -1;
        QualitySettings.vSyncCount = 1;
    }

    void CreateManagers()
    {
        var managers = new GameObject("_Managers");

        managers.AddComponent<GameManager>();
        managers.AddComponent<DayNightCycle>();
        managers.AddComponent<ResourceManager>();

        var wm = managers.AddComponent<WaveManager>();
        if (models != null) wm.SetModelLibrary(models);
        wm.SetProfiles(crawlerProfile, spitterProfile, bruteProfile, wraithProfile);
        if (hpBarPrefab != null) wm.SetHPBarPrefab(hpBarPrefab);

        var bp = managers.AddComponent<BuildingPlacer>();
        if (models != null) bp.SetModelLibrary(models);

        var pm = managers.AddComponent<ProgressionManager>();
        pm.SetData(progressionData);
    }

    void SetupCamera()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("MainCamera");
            cam = go.AddComponent<Camera>();
            go.tag = "MainCamera";
        }

        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        cam.backgroundColor = new Color(0.03f, 0.03f, 0.08f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.allowHDR = true;
        cam.allowMSAA = true;

        if (cam.GetComponent<IsoCameraFollow>() == null)
            cam.gameObject.AddComponent<IsoCameraFollow>();

        if (cam.GetComponent<CameraOcclusionFader>() == null)
            cam.gameObject.AddComponent<CameraOcclusionFader>();
    }

    void CreateUI()
    {
        var uiGO = new GameObject("HUD_Canvas");
        uiGO.AddComponent<HUDManager>();
    }

    void EnsureLighting()
    {
        if (directionalLight != null) return;

        var go = new GameObject("DirectionalLight");
        var light = go.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(1f, 0.95f, 0.85f);
        light.intensity = 1.2f;
        go.transform.rotation = Quaternion.Euler(50, -30, 0);
    }

    void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>();
    }

    void TagPlayerIfNeeded()
    {
        var pc = Object.FindFirstObjectByType<PlayerController>();
        if (pc != null && !pc.CompareTag("Player"))
        {
            try { pc.gameObject.tag = "Player"; }
            catch { }
        }
    }

    void InjectBeamData()
    {
        if (beamData == null) return;
        var beam = Object.FindFirstObjectByType<LighthouseBeam>();
        if (beam != null && beam.Data == null)
            beam.SetData(beamData);
    }

#if UNITY_EDITOR
    [Header("Editor Gizmos")]
    [SerializeField] float gizmoSpawnRadius = 22f;
    [SerializeField] int gizmoSpawnLanes = 2;

    void OnDrawGizmos()
    {
        UnityEditor.Handles.color = new Color(1f, 0.15f, 0.1f, 0.2f);
        UnityEditor.Handles.DrawWireDisc(Vector3.zero, Vector3.up, gizmoSpawnRadius);

        for (int lane = 0; lane < gizmoSpawnLanes; lane++)
        {
            float baseAngle = lane == 0 ? 0f : 180f;
            float rad = baseAngle * Mathf.Deg2Rad;
            Vector3 pos = new(Mathf.Sin(rad) * gizmoSpawnRadius, 0f, Mathf.Cos(rad) * gizmoSpawnRadius);

            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(pos, 0.6f);

            Vector3 inward = -pos.normalized;
            Gizmos.DrawRay(pos, inward * 2.5f);

            var style = new GUIStyle();
            style.normal.textColor = new Color(1f, 0.4f, 0.3f);
            style.fontSize = 9;
            UnityEditor.Handles.Label(pos + Vector3.up, $"SPAWN {lane + 1}", style);
        }
    }

    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = new Color(1f, 0.15f, 0.1f, 0.4f);
        UnityEditor.Handles.DrawWireDisc(Vector3.zero, Vector3.up, gizmoSpawnRadius);

        for (int lane = 0; lane < gizmoSpawnLanes; lane++)
        {
            float baseAngle = lane == 0 ? 0f : 180f;
            float rad = baseAngle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
            Vector3 arcStart = Quaternion.Euler(0, -30, 0) * dir;

            UnityEditor.Handles.color = new Color(1f, 0.3f, 0.15f, 0.1f);
            UnityEditor.Handles.DrawSolidArc(Vector3.zero, Vector3.up, arcStart, 60f, gizmoSpawnRadius);
        }

        var style = new GUIStyle();
        style.normal.textColor = Color.white;
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;
        UnityEditor.Handles.Label(Vector3.up * 2f,
            $"SceneBootstrap\nSpawn Radius: {gizmoSpawnRadius}\nLanes: {gizmoSpawnLanes}", style);
    }
#endif
}
