using UnityEngine;

public class LighthouseBeam : MonoBehaviour
{
    [SerializeField] BeamData data;

    Light spotlight;
    Light glowLight;
    Transform spotlightChild;
    BeamConeMesh coneMesh;
    bool hasFuel = true;
    float fuelAccumulator;
    float targetLockTimer;
    Quaternion currentRotation;
    EnemyBase currentTarget;
    int beamIgnoreLayer = -1;

    public float BeamRange => data != null ? data.beamRange : 14f;
    public float BeamAngle => data != null ? data.beamAngle : 35f;
    public bool HasFuel => hasFuel;
    public BeamData Data => data;
    public EnemyBase CurrentTarget => currentTarget;

    public void SetData(BeamData d) => data = d;

    public void SetBeamIgnoreLayer(int layer)
    {
        beamIgnoreLayer = layer;
        if (spotlight != null)
            spotlight.cullingMask = ~(1 << layer);
    }

    void Start()
    {
        currentRotation = transform.rotation;
        SetupSpotlight();
        SetupConeMesh();
        SetupInteriorGlow();
    }

    void SetupSpotlight()
    {
        if (data == null || !data.useSpotlight) return;

        spotlightChild = new GameObject("BeamSpotlight").transform;
        spotlightChild.SetParent(transform, false);
        spotlightChild.localPosition = Vector3.zero;
        spotlightChild.localRotation = Quaternion.identity;

        spotlight = spotlightChild.gameObject.AddComponent<Light>();
        spotlight.type = LightType.Spot;
        spotlight.color = data.spotlightColor;
        spotlight.intensity = data.spotlightIntensity;
        spotlight.range = data.spotlightRange;
        spotlight.spotAngle = data.beamAngle;
        spotlight.innerSpotAngle = data.beamAngle * 0.6f;
        spotlight.shadows = LightShadows.Soft;
        spotlight.shadowStrength = 0.85f;
        spotlight.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;
        spotlight.enabled = false;

        if (beamIgnoreLayer >= 0)
            spotlight.cullingMask = ~(1 << beamIgnoreLayer);
    }

    void SetupConeMesh()
    {
        if (data == null || !data.useVolumetricCone) return;

        var coneGO = new GameObject("BeamVolume");
        coneGO.transform.SetParent(transform, false);
        coneGO.transform.localPosition = Vector3.zero;
        coneGO.transform.localRotation = Quaternion.identity;

        coneGO.AddComponent<MeshFilter>();
        coneGO.AddComponent<MeshRenderer>();
        coneMesh = coneGO.AddComponent<BeamConeMesh>();
        coneMesh.Configure(data.beamRange, data.beamAngle, data.coneSegments);
        coneGO.SetActive(false);
    }

    void SetupInteriorGlow()
    {
        if (data == null || !data.useInteriorGlow) return;

        var glowGO = new GameObject("InteriorGlow");
        glowGO.transform.SetParent(transform, false);
        glowGO.transform.localPosition = Vector3.zero;

        glowLight = glowGO.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.color = data.glowColor;
        glowLight.intensity = data.glowIntensity;
        glowLight.range = data.glowRange;
        glowLight.shadows = LightShadows.None;
        glowLight.enabled = false;
    }

    void Update()
    {
        if (data == null) return;

        var gm = GameManager.Instance;
        if (gm != null && gm.CurrentState == GameState.GameOver)
        {
            if (spotlight != null) spotlight.enabled = false;
            if (glowLight != null) glowLight.enabled = false;
            SetConeVisible(false);
            return;
        }

        bool isNight = gm != null && (gm.CurrentState == GameState.Night || gm.CurrentState == GameState.Dusk);

        if (isNight)
        {
            ConsumeFuel();
            if (hasFuel)
            {
                UpdateTargeting();
                AimAtTarget();
                AffectEnemies();
            }
        }
        else
        {
            hasFuel = true;
            fuelAccumulator = 0f;
            currentTarget = null;
            targetLockTimer = 0f;
        }

        if (spotlight != null)
        {
            spotlight.enabled = isNight && hasFuel;
            spotlight.intensity = data.spotlightIntensity;
            spotlight.range = data.spotlightRange;
            spotlight.spotAngle = data.beamAngle;
            spotlight.innerSpotAngle = data.beamAngle * 0.6f;
            spotlight.color = data.spotlightColor;
        }

        if (glowLight != null)
        {
            glowLight.enabled = isNight && hasFuel;
            glowLight.range = data.glowRange;
            glowLight.color = data.glowColor;
            if (glowLight.enabled)
            {
                float pulse = 1f - data.glowPulseAmount + Mathf.Sin(Time.time * 3f) * data.glowPulseAmount;
                glowLight.intensity = data.glowIntensity * pulse;
            }
        }

        SetConeVisible(isNight && hasFuel);
    }

    void SetConeVisible(bool visible)
    {
        if (coneMesh != null && coneMesh.gameObject.activeSelf != visible)
            coneMesh.gameObject.SetActive(visible);
    }

    // ============================
    //  TARGETING (priority-based)
    // ============================

    void UpdateTargeting()
    {
        targetLockTimer -= Time.deltaTime;

        bool targetDead = currentTarget == null || !currentTarget.IsAlive;
        bool targetOutOfRange = !targetDead &&
            Vector3.Distance(transform.position, currentTarget.transform.position) > data.beamRange;

        if (targetDead || targetOutOfRange || targetLockTimer <= 0f)
        {
            var newTarget = FindBestTarget();
            if (newTarget != null)
            {
                currentTarget = newTarget;
                targetLockTimer = data.targetLockDuration;
            }
            else if (targetDead)
            {
                currentTarget = null;
            }
        }
    }

    EnemyBase FindBestTarget()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, data.beamRange);
        float bestScore = float.MinValue;
        EnemyBase best = null;

        Vector3 captainPos = Vector3.zero;
        bool hasCaptain = PlayerController.Instance != null;
        if (hasCaptain) captainPos = PlayerController.Instance.transform.position;

        Vector3 currentForward = transform.forward;

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;

            Vector3 enemyPos = enemy.transform.position;
            float distToBeam = Vector3.Distance(transform.position, enemyPos);
            if (distToBeam > data.beamRange || distToBeam < 0.5f) continue;

            float score = 0f;

            score += data.lighthouseProximityWeight * (1f - distToBeam / data.beamRange);

            if (hasCaptain)
            {
                float distToCaptain = Vector3.Distance(captainPos, enemyPos);
                score += data.captainProximityWeight / Mathf.Max(distToCaptain, 1f);
            }

            score += enemy.Type switch
            {
                EnemyType.Crawler => data.crawlerPriority,
                EnemyType.Spitter => data.spitterPriority,
                EnemyType.Brute => data.brutePriority,
                EnemyType.FogWraith => data.wraithPriority,
                _ => 1f
            };

            // Momentum bonus: prefer enemies near current aim direction to avoid wild swings
            Vector3 toEnemy = (enemyPos - transform.position).normalized;
            float aimAlignment = Vector3.Dot(currentForward, toEnemy);
            score += data.momentumWeight * Mathf.Max(0f, aimAlignment);

            if (score > bestScore)
            {
                bestScore = score;
                best = enemy;
            }
        }

        return best;
    }

    // ============================
    //  AIM (full 3D rotation)
    // ============================

    void AimAtTarget()
    {
        Vector3 targetPoint;

        if (currentTarget != null && currentTarget.IsAlive)
        {
            targetPoint = currentTarget.transform.position;
        }
        else
        {
            float idleAngle = Time.time * 15f;
            targetPoint = transform.position + new Vector3(
                Mathf.Sin(idleAngle * Mathf.Deg2Rad), -0.5f,
                Mathf.Cos(idleAngle * Mathf.Deg2Rad)) * data.beamRange * 0.5f;
        }

        Vector3 dir = targetPoint - transform.position;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion desiredRotation = Quaternion.LookRotation(dir);
        currentRotation = Quaternion.RotateTowards(currentRotation, desiredRotation, data.rotationSpeed * Time.deltaTime);
        transform.rotation = currentRotation;

        if (spotlightChild != null)
            spotlightChild.localRotation = Quaternion.identity;
    }

    // ============================
    //  AFFECT ENEMIES IN CONE
    // ============================

    void AffectEnemies()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, data.beamRange);
        float halfAngle = data.beamAngle * 0.5f;
        Vector3 forward = transform.forward;

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;

            Vector3 toEnemy = hit.transform.position - transform.position;
            float dist = toEnemy.magnitude;
            if (dist > data.beamRange || dist < 0.5f) continue;

            float angle = Vector3.Angle(forward, toEnemy);
            if (angle > halfAngle) continue;

            enemy.ApplyBeamEffect(data.slowFactor, data.burnDPS * Time.deltaTime);
        }
    }

    // ============================
    //  FUEL
    // ============================

    void ConsumeFuel()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) { hasFuel = true; return; }

        fuelAccumulator += data.fuelPerSecond * Time.deltaTime;
        if (fuelAccumulator >= 1f)
        {
            int toSpend = Mathf.FloorToInt(fuelAccumulator);
            if (rm.Oil >= toSpend)
            {
                rm.Spend(ResourceType.Oil, toSpend);
                fuelAccumulator -= toSpend;
                hasFuel = true;
            }
            else
            {
                hasFuel = rm.Oil > 0;
                if (hasFuel) { rm.Spend(ResourceType.Oil, rm.Oil); fuelAccumulator = 0f; }
            }
        }
        else
        {
            hasFuel = rm.Oil > 0;
        }
    }

    // ============================
    //  QUERY
    // ============================

    public bool IsInsideBeam(Vector3 worldPos)
    {
        if (data == null || !hasFuel) return false;

        var gm = GameManager.Instance;
        if (gm == null || (gm.CurrentState != GameState.Night && gm.CurrentState != GameState.Dusk))
            return false;

        Vector3 toPos = worldPos - transform.position;
        float dist = toPos.magnitude;
        if (dist > data.beamRange || dist < 0.5f) return false;

        float angle = Vector3.Angle(transform.forward, toPos);
        return angle <= data.beamAngle * 0.5f;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        float range = BeamRange;
        float angle = BeamAngle;
        Vector3 origin = transform.position;
        Vector3 fwd = Application.isPlaying ? transform.forward : Vector3.forward;

        UnityEditor.Handles.color = new Color(1f, 0.85f, 0.2f, 0.4f);
        Vector3 dirL = Quaternion.AngleAxis(-angle * 0.5f, transform.up) * fwd;
        Vector3 dirR = Quaternion.AngleAxis(angle * 0.5f, transform.up) * fwd;
        UnityEditor.Handles.DrawLine(origin, origin + dirL * range);
        UnityEditor.Handles.DrawLine(origin, origin + dirR * range);
        UnityEditor.Handles.DrawWireArc(origin, transform.up, dirL, angle, range);

        UnityEditor.Handles.color = new Color(1f, 0.9f, 0.3f, 0.04f);
        UnityEditor.Handles.DrawSolidArc(origin, transform.up, dirL, angle, range);

        UnityEditor.Handles.color = new Color(1f, 0.9f, 0.3f, 0.08f);
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, range);

        if (Application.isPlaying && currentTarget != null && currentTarget.IsAlive)
        {
            Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.6f);
            Gizmos.DrawLine(origin, currentTarget.transform.position);
            Gizmos.DrawWireSphere(currentTarget.transform.position, 0.5f);
        }

        Gizmos.color = new Color(1f, 0.9f, 0.3f, 0.5f);
        Gizmos.DrawLine(origin, origin + fwd * range * 0.15f);
    }

    void OnDrawGizmosSelected()
    {
        float range = BeamRange;
        Vector3 origin = transform.position;

        UnityEditor.Handles.color = new Color(1f, 0.85f, 0.2f, 0.5f);
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, range);

        var style = new GUIStyle();
        style.normal.textColor = new Color(1f, 0.9f, 0.3f);
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;
        string targetName = (Application.isPlaying && currentTarget != null) ? currentTarget.name : "none";
        UnityEditor.Handles.Label(origin + Vector3.up * 1.5f,
            $"Beam  R:{range}  Angle:{BeamAngle}°  Target:{targetName}", style);
    }
#endif
}
