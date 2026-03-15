using UnityEngine;

public class WraithMaterialController : MonoBehaviour
{
    [Header("Material")]
    [SerializeField] Material wraithMaterial;

    [Header("Spawn")]
    [SerializeField] float spawnFadeDuration = 1.5f;

    [Header("Damage Flash")]
    [SerializeField] Color flashColor = new(1f, 0.3f, 0.3f, 1f);
    [SerializeField] float flashDuration = 0.15f;

    [Header("Death Dissolve")]
    [SerializeField] float deathDissolveDuration = 1.2f;
    [SerializeField] float deathDissolveTarget = 0.95f;

    [Header("Night Cloak")]
    [SerializeField] float nightAlpha = 0.06f;
    [SerializeField] float illuminatedAlpha = 1f;
    [SerializeField] float cloakTransitionSpeed = 3f;
    [SerializeField] Color illuminatedRimColor = new(1f, 0.85f, 0.3f, 1f);
    [SerializeField] float illuminatedRimIntensity = 3f;

    [Header("Forward Lean")]
    [SerializeField] float leanAngle = 18f;
    [SerializeField] float leanSmooth = 6f;
    [SerializeField] float idleSway = 3f;
    [SerializeField] float idleSwaySpeed = 1.2f;

    const float MIN_ALPHA = 0.02f;

    Material matInstance;
    Renderer[] renderers;
    EnemyBase enemy;

    float spawnTimer;
    float flashTimer;
    bool dying;
    float deathTimer;

    Color originalRimColor;
    float originalDissolveCutoff;
    float originalOverallAlpha;
    float originalRimIntensity;

    float currentLean;
    Vector3 lastPos;
    float targetAlphaMultiplier = 1f;

    static readonly int OverallAlphaID = Shader.PropertyToID("_OverallAlpha");
    static readonly int DissolveCutoffID = Shader.PropertyToID("_DissolveCutoff");
    static readonly int RimColorID = Shader.PropertyToID("_RimColor");
    static readonly int RimIntensityID = Shader.PropertyToID("_RimIntensity");

    void Awake()
    {
        renderers = GetComponentsInChildren<MeshRenderer>();
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
    }

    void Start()
    {
        enemy = GetComponent<EnemyBase>();
        if (enemy == null) enemy = GetComponentInParent<EnemyBase>();

        if (renderers == null || renderers.Length == 0) return;

        Renderer source = renderers[0];
        if (wraithMaterial != null)
            matInstance = new Material(wraithMaterial);
        else
            matInstance = new Material(source.material);

        foreach (var r in renderers)
            r.sharedMaterial = matInstance;

        originalRimColor = matInstance.GetColor(RimColorID);
        originalDissolveCutoff = matInstance.GetFloat(DissolveCutoffID);
        originalOverallAlpha = matInstance.GetFloat(OverallAlphaID);
        originalRimIntensity = matInstance.GetFloat(RimIntensityID);

        spawnTimer = spawnFadeDuration;
        matInstance.SetFloat(OverallAlphaID, MIN_ALPHA);

        lastPos = transform.position;
    }

    void Update()
    {
        if (matInstance == null) return;

        if (dying)
        {
            UpdateDeathDissolve();
            return;
        }

        UpdateSpawnFade();
        UpdateFlash();
        UpdateNightCloak();
        UpdateLean();
    }

    void UpdateSpawnFade()
    {
        if (spawnTimer <= 0f) return;

        spawnTimer -= Time.deltaTime;
        float t = 1f - Mathf.Clamp01(spawnTimer / spawnFadeDuration);
        float eased = t * t * (3f - 2f * t);
        float targetAlpha = originalOverallAlpha * targetAlphaMultiplier;
        matInstance.SetFloat(OverallAlphaID, Mathf.Lerp(MIN_ALPHA, targetAlpha, eased));
    }

    void UpdateFlash()
    {
        if (flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(flashTimer / flashDuration);
        matInstance.SetColor(RimColorID, Color.Lerp(originalRimColor, flashColor, t));
        matInstance.SetFloat(RimIntensityID, Mathf.Lerp(originalRimIntensity, 4f, t));
    }

    void UpdateNightCloak()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        bool isNight = gm.CurrentState == GameState.Night || gm.CurrentState == GameState.Dusk;
        bool illuminated = enemy != null && enemy.IsIlluminated;

        float desiredMul;
        Color desiredRim;
        float desiredRimInt;

        if (!isNight || illuminated)
        {
            desiredMul = 1f;
            desiredRim = illuminated ? illuminatedRimColor : originalRimColor;
            desiredRimInt = illuminated ? illuminatedRimIntensity : originalRimIntensity;
        }
        else
        {
            desiredMul = nightAlpha / Mathf.Max(originalOverallAlpha, 0.01f);
            desiredRim = originalRimColor;
            desiredRimInt = originalRimIntensity * 0.3f;
        }

        targetAlphaMultiplier = Mathf.MoveTowards(targetAlphaMultiplier, desiredMul, cloakTransitionSpeed * Time.deltaTime);

        if (spawnTimer <= 0f)
            matInstance.SetFloat(OverallAlphaID, originalOverallAlpha * targetAlphaMultiplier);

        if (flashTimer <= 0f)
        {
            Color curRim = matInstance.GetColor(RimColorID);
            matInstance.SetColor(RimColorID, Color.Lerp(curRim, desiredRim, cloakTransitionSpeed * Time.deltaTime));
            float curInt = matInstance.GetFloat(RimIntensityID);
            matInstance.SetFloat(RimIntensityID, Mathf.Lerp(curInt, desiredRimInt, cloakTransitionSpeed * Time.deltaTime));
        }
    }

    void UpdateLean()
    {
        Vector3 pos = transform.position;
        Vector3 velocity = (pos - lastPos) / Mathf.Max(Time.deltaTime, 0.001f);
        lastPos = pos;

        float horizSpeed = new Vector2(velocity.x, velocity.z).magnitude;
        bool isMoving = horizSpeed > 0.15f;

        float targetLean;
        if (isMoving)
        {
            targetLean = leanAngle;
        }
        else
        {
            targetLean = Mathf.Sin(Time.time * idleSwaySpeed) * idleSway;
        }

        currentLean = Mathf.Lerp(currentLean, targetLean, leanSmooth * Time.deltaTime);

        Vector3 euler = transform.localEulerAngles;
        euler.x = currentLean;
        transform.localEulerAngles = euler;
    }

    public void Flash()
    {
        flashTimer = flashDuration;
    }

    public void StartDeathDissolve()
    {
        dying = true;
        deathTimer = 0f;
    }

    void UpdateDeathDissolve()
    {
        deathTimer += Time.deltaTime;
        float t = Mathf.Clamp01(deathTimer / deathDissolveDuration);
        float eased = t * t;

        matInstance.SetFloat(DissolveCutoffID, Mathf.Lerp(originalDissolveCutoff, deathDissolveTarget, eased));
        matInstance.SetFloat(OverallAlphaID, Mathf.Lerp(originalOverallAlpha, MIN_ALPHA, eased));

        Color rimFade = originalRimColor;
        rimFade.a *= (1f - eased);
        matInstance.SetColor(RimColorID, rimFade);

        if (t >= 1f)
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (matInstance != null)
        {
            if (renderers != null)
                foreach (var r in renderers)
                    if (r != null) r.sharedMaterial = null;
            Destroy(matInstance);
        }
    }
}
