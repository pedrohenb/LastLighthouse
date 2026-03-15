using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    [Header("Phase Durations (seconds)")]
    [SerializeField] float duskDuration = 5f;
    [SerializeField] float dawnDuration = 3f;

    [Header("Ambient Light")]
    [SerializeField] Color dayAmbient = new(0.85f, 0.80f, 0.65f);
    [SerializeField] Color duskAmbient = new(0.3f, 0.12f, 0.06f);
    [SerializeField] Color nightAmbient = new(0.02f, 0.03f, 0.08f);

    [Header("Directional Light (Sun)")]
    [Tooltip("Drag your sun light here. If empty, finds one automatically.")]
    [SerializeField] Light sunLight;
    [SerializeField] Color dayLightColor = new(1f, 0.95f, 0.85f);
    [SerializeField] Color duskLightColor = new(0.9f, 0.5f, 0.25f);
    [SerializeField] Color nightLightColor = new(0.06f, 0.08f, 0.18f);
    [SerializeField] float dayLightIntensity = 1.4f;
    [SerializeField] float nightLightIntensity = 0.05f;
    [SerializeField] Vector3 dayLightRotation = new(50f, -30f, 0f);
    [SerializeField] Vector3 nightLightRotation = new(15f, -60f, 0f);

    [Header("Moon Light (Night)")]
    [SerializeField] Color moonColor = new(0.3f, 0.35f, 0.6f);
    [SerializeField] float moonIntensity = 0.2f;
    [SerializeField] Vector3 moonRotation = new(65f, 140f, 0f);

    float phaseTimer;
    bool nightCleared;
    Light directionalLight;
    Light moonLight;

    public float PhaseTimer => phaseTimer;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    Material savedSkybox;

    void Start()
    {
        FindDirectionalLight();
        CreateMoonLight();
        savedSkybox = RenderSettings.skybox;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        ApplyLighting(1f, true);
    }

    void FindDirectionalLight()
    {
        if (sunLight != null)
        {
            directionalLight = sunLight;
            return;
        }

        var all = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in all)
        {
            if (l.type == LightType.Directional)
            {
                directionalLight = l;
                return;
            }
        }
    }

    void CreateMoonLight()
    {
        var go = new GameObject("MoonLight");
        go.transform.SetParent(transform);
        go.transform.rotation = Quaternion.Euler(moonRotation);
        moonLight = go.AddComponent<Light>();
        moonLight.type = LightType.Directional;
        moonLight.color = moonColor;
        moonLight.intensity = 0f;
        moonLight.shadows = LightShadows.Soft;
        moonLight.shadowStrength = 0.4f;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState == GameState.GameOver) return;

        phaseTimer += Time.deltaTime;

        switch (gm.CurrentState)
        {
            case GameState.Day:
                ApplyLighting(1f, true);
                break;

            case GameState.Dusk:
            {
                float t = Mathf.Clamp01(phaseTimer / duskDuration);
                ApplyLighting(1f - t, false);
                if (phaseTimer >= duskDuration)
                {
                    phaseTimer = 0f;
                    nightCleared = false;
                    gm.SetState(GameState.Night);
                }
                break;
            }

            case GameState.Night:
                ApplyLighting(0f, false);
                if (nightCleared)
                {
                    phaseTimer = 0f;
                    gm.SetState(GameState.Dawn);
                }
                break;

            case GameState.Dawn:
            {
                float t = Mathf.Clamp01(phaseTimer / dawnDuration);
                ApplyLighting(t, false);
                if (phaseTimer >= dawnDuration)
                {
                    phaseTimer = 0f;
                    gm.SetState(GameState.Day);
                }
                break;
            }
        }
    }

    /// <param name="dayAmount">0 = full night, 1 = full day</param>
    void ApplyLighting(float dayAmount, bool isDay)
    {
        Color ambient;
        if (isDay)
        {
            ambient = dayAmbient;
        }
        else if (dayAmount > 0.5f)
        {
            ambient = Color.Lerp(duskAmbient, dayAmbient, (dayAmount - 0.5f) * 2f);
        }
        else
        {
            ambient = Color.Lerp(nightAmbient, duskAmbient, dayAmount * 2f);
        }

        float intensity = Mathf.Lerp(0.15f, 1f, dayAmount);

        // Set all ambient modes so URP picks it up regardless of configuration
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient * intensity;
        RenderSettings.ambientIntensity = intensity;
        RenderSettings.ambientSkyColor = ambient * intensity;
        RenderSettings.ambientEquatorColor = ambient * intensity * 0.7f;
        RenderSettings.ambientGroundColor = ambient * intensity * 0.4f;
        RenderSettings.subtractiveShadowColor = ambient;

        if (directionalLight != null)
        {
            directionalLight.color = Color.Lerp(nightLightColor, dayLightColor, dayAmount);
            directionalLight.intensity = Mathf.Lerp(nightLightIntensity, dayLightIntensity, dayAmount);

            Vector3 rot = Vector3.Lerp(nightLightRotation, dayLightRotation, dayAmount);
            directionalLight.transform.rotation = Quaternion.Euler(rot);
        }

        if (moonLight != null)
        {
            float moonAmount = 1f - dayAmount;
            moonLight.intensity = moonIntensity * moonAmount;
            moonLight.color = moonColor;
        }

        // Kill the skybox contribution at night so it can't brighten the scene
        if (dayAmount < 0.3f)
            RenderSettings.skybox = null;
        else if (savedSkybox != null)
            RenderSettings.skybox = savedSkybox;

        RenderSettings.reflectionIntensity = Mathf.Lerp(0f, 1f, dayAmount);
    }

    public void StartNight()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState != GameState.Day) return;
        phaseTimer = 0f;
        gm.SetState(GameState.Dusk);
    }

    public void NotifyNightCleared()
    {
        nightCleared = true;
    }
}
