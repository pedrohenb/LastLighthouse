using UnityEngine;
using Microlight.MicroBar;

public enum EnemyType { Crawler, Spitter, Brute, FogWraith }

public class EnemyBase : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] EnemyType enemyType;
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float maxHP = 50f;
    [SerializeField] float attackDamage = 10f;
    [SerializeField] float attackInterval = 1f;
    [SerializeField] float attackRange = 1.5f;
    [SerializeField] bool ignoresWalls;

    [Header("Spitter")]
    [SerializeField] float spitRange = 8f;

    [Header("Pathing")]
    [SerializeField] float waterLevel = 0f;
    [SerializeField] float collisionRadius = 0.4f;
    [SerializeField] float captainAggroRange = 5f;

    float currentHP;
    float attackTimer;
    float beamSlowTimer;
    float currentSlow = 1f;
    float damageFlashTimer;
    float illuminatedTimer;
    float aggroTimer;
    Transform currentTarget;
    Renderer rend;
    Color baseColor;
    Material normalMat;
    Material cloakMat;
    bool isCloaked;
    bool hasWraithController;
    Collider ownCollider;

    GameObject hpBarRoot;
    MicroBar hpBar;

    static Material sharedCloakMat;

    public bool IsAlive => currentHP > 0;
    public bool IsIlluminated => illuminatedTimer > 0f;
    public EnemyType Type => enemyType;

    void Start()
    {
        currentHP = maxHP;
        ownCollider = GetComponent<Collider>();
        hasWraithController = GetComponent<WraithMaterialController>() != null
                           || GetComponentInChildren<WraithMaterialController>() != null;

        if (!hasWraithController)
        {
            rend = GetComponent<Renderer>();
            if (rend == null) rend = GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                normalMat = rend.material;
                baseColor = normalMat.color;
            }
            InitCloakMaterial();
        }

        FindTarget();
    }

    void Update()
    {
        if (!IsAlive) return;

        beamSlowTimer -= Time.deltaTime;
        if (beamSlowTimer <= 0) currentSlow = 1f;

        illuminatedTimer -= Time.deltaTime;
        damageFlashTimer -= Time.deltaTime;
        aggroTimer -= Time.deltaTime;
        UpdateVisual();
        UpdateHPBarFacing();

        FindTarget();

        if (currentTarget == null) return;

        float dist = Vector3.Distance(transform.position, currentTarget.position);
        float effectiveRange = enemyType == EnemyType.Spitter ? spitRange : attackRange;

        if (dist > effectiveRange)
            MoveToward(currentTarget.position);
        else
            Attack();
    }

    void InitCloakMaterial()
    {
        if (sharedCloakMat == null)
        {
            var cloakShader = Shader.Find("LastLighthouse/EnemyCloak");
            if (cloakShader != null)
                sharedCloakMat = new Material(cloakShader);
        }

        if (sharedCloakMat != null)
            cloakMat = new Material(sharedCloakMat);
    }

    void UpdateVisual()
    {
        var gm = GameManager.Instance;
        bool isNight = gm != null && (gm.CurrentState == GameState.Night || gm.CurrentState == GameState.Dusk);

        if (hasWraithController)
        {
            if (hpBarRoot != null)
                hpBarRoot.SetActive(!isNight || IsIlluminated);
            return;
        }

        if (rend == null) return;

        if (isNight && !IsIlluminated && cloakMat != null)
        {
            if (!isCloaked)
            {
                rend.material = cloakMat;
                isCloaked = true;
            }
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            return;
        }

        if (isCloaked)
        {
            rend.material = normalMat;
            isCloaked = false;
        }
        if (hpBarRoot != null) hpBarRoot.SetActive(true);

        if (damageFlashTimer > 0)
        {
            normalMat.color = Color.white;
            return;
        }

        if (IsIlluminated)
        {
            float pulse = 0.7f + Mathf.Sin(Time.time * 12f) * 0.3f;
            normalMat.color = Color.Lerp(baseColor, new Color(1f, 0.9f, 0.4f), pulse);
            return;
        }

        normalMat.color = baseColor;
    }

    void MoveToward(Vector3 target)
    {
        Vector3 dir = (target - transform.position);
        dir.y = 0;
        dir.Normalize();
        float speed = moveSpeed * currentSlow;
        float step = speed * Time.deltaTime;

        if (!ignoresWalls && step > 0f)
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, collisionRadius, dir,
                step + collisionRadius, ~0, QueryTriggerInteraction.Ignore);

            foreach (var h in hits)
            {
                if (h.collider.GetComponent<EnemyBase>()) continue;
                if (!IsBlockingObstacle(h.collider)) continue;

                float maxDist = Mathf.Max(0f, h.distance - 0.05f);
                step = Mathf.Min(step, maxDist);
                break;
            }
        }

        Vector3 newPos = transform.position + dir * step;
        newPos.y = GetGroundHeight(newPos);
        transform.position = newPos;

        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir, Vector3.up), 8f * Time.deltaTime);
    }

    static bool IsBlockingObstacle(Collider col)
    {
        if (col.GetComponent<Wall>()) return true;
        if (col.GetComponent<Damageable>()) return true;
        if (col.GetComponent<Lighthouse>()) return true;
        if (col.GetComponent<Ballista>()) return true;
        if (col.GetComponent<BeaconTower>()) return true;
        if (col.GetComponent<SpikeTrap>()) return false;
        return false;
    }

    float GetGroundHeight(Vector3 pos)
    {
        bool wasEnabled = false;
        if (ownCollider != null)
        {
            wasEnabled = ownCollider.enabled;
            ownCollider.enabled = false;
        }

        float result = waterLevel;
        Vector3 rayOrigin = new(pos.x, 30f, pos.z);
        var hits = Physics.RaycastAll(rayOrigin, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore);

        float closestDist = float.MaxValue;
        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<EnemyBase>()) continue;
            if (hit.distance < closestDist)
            {
                closestDist = hit.distance;
                result = hit.point.y;
            }
        }

        if (ownCollider != null)
            ownCollider.enabled = wasEnabled;

        return result;
    }

    void Attack()
    {
        attackTimer -= Time.deltaTime;
        if (attackTimer > 0) return;
        attackTimer = attackInterval;

        if (currentTarget == null) return;
        var dmg = currentTarget.GetComponent<Damageable>();
        if (dmg != null && dmg.IsAlive)
            dmg.TakeDamage(attackDamage);
    }

    void FindTarget()
    {
        // If aggro'd on captain (from damage), stick with captain
        if (aggroTimer > 0f && PlayerController.Instance != null)
        {
            currentTarget = PlayerController.Instance.transform;
            return;
        }

        // Check if captain is in close range -> aggro
        var pc = PlayerController.Instance;
        if (pc != null)
        {
            float distToCaptain = Vector3.Distance(transform.position, pc.transform.position);
            if (distToCaptain <= captainAggroRange)
            {
                currentTarget = pc.transform;
                return;
            }
        }

        // Spitters and wall-ignorers go straight for the lighthouse
        if (ignoresWalls || enemyType == EnemyType.Spitter)
        {
            if (Lighthouse.Instance != null)
                currentTarget = Lighthouse.Instance.transform;
            return;
        }

        // Look for walls to destroy
        float bestDist = float.MaxValue;
        Transform best = null;

        var walls = Object.FindObjectsByType<Wall>(FindObjectsSortMode.None);
        foreach (var wall in walls)
        {
            if (!wall.gameObject.activeInHierarchy) continue;
            var d = wall.GetComponent<Damageable>();
            if (d != null && !d.IsAlive) continue;

            float dist = Vector3.Distance(transform.position, wall.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = wall.transform;
            }
        }

        if (best != null && bestDist < 20f)
        {
            currentTarget = best;
            return;
        }

        // Default: lighthouse
        if (Lighthouse.Instance != null)
            currentTarget = Lighthouse.Instance.transform;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive) return;
        currentHP -= amount;
        damageFlashTimer = 0.12f;
        aggroTimer = 4f;

        if (hpBar != null)
            hpBar.UpdateBar(currentHP, UpdateAnim.Damage);

        if (currentHP <= 0) Die();
    }

    public void ApplyBeamEffect(float slowMult, float damage)
    {
        currentSlow = slowMult;
        beamSlowTimer = 0.3f;
        illuminatedTimer = 0.3f;
        TakeDamage(damage);
    }

    public void ApplySlow(float slowMult, float duration)
    {
        currentSlow = slowMult;
        beamSlowTimer = duration;
    }

    void Die()
    {
        currentHP = 0;

        var rm = ResourceManager.Instance;
        if (rm != null)
            rm.Add(ResourceType.Scrap, 1);

        SpawnDeathEffect();

        if (WaveManager.Instance != null)
            WaveManager.Instance.NotifyEnemyDied(this);

        Destroy(gameObject);
    }

    void SpawnDeathEffect()
    {
        var fx = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fx.name = "DeathFX";
        fx.transform.position = transform.position;
        fx.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
        fx.GetComponent<Collider>().enabled = false;
        var fxRend = fx.GetComponent<Renderer>();
        fxRend.material = new Material(Shader.Find("Sprites/Default"));
        fxRend.material.color = baseColor;
        fx.AddComponent<ExpandAndFade>();
    }

    // --- MicroBar HP Bar ---

    public void SetHPBarPrefab(MicroBar prefab, float heightOffset = 2f)
    {
        if (prefab == null) return;

        hpBarRoot = new GameObject("HPBar");
        hpBarRoot.transform.SetParent(transform);
        hpBarRoot.transform.localPosition = new Vector3(0, heightOffset, 0);

        hpBar = Instantiate(prefab, hpBarRoot.transform);
        hpBar.transform.localPosition = Vector3.zero;
        hpBar.Initialize(maxHP);
    }

    void UpdateHPBarFacing()
    {
        if (hpBarRoot == null) return;
        if (Camera.main != null)
            hpBarRoot.transform.rotation = Camera.main.transform.rotation;
    }

    public void Init(EnemyType type, float hp, float speed, float dmg, float atkInterval, bool wallIgnore, float spit = 8f, float water = 0f, float aggroRange = 5f)
    {
        enemyType = type;
        maxHP = hp;
        currentHP = hp;
        moveSpeed = speed;
        attackDamage = dmg;
        attackInterval = atkInterval;
        ignoresWalls = wallIgnore;
        spitRange = spit;
        waterLevel = water;
        captainAggroRange = aggroRange;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        float range = enemyType == EnemyType.Spitter ? spitRange : attackRange;
        UnityEditor.Handles.color = new Color(1f, 0.2f, 0.1f, 0.3f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, range);

        if (currentTarget != null)
        {
            Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
            Gizmos.DrawLine(transform.position, currentTarget.position);
        }

        var style = new GUIStyle();
        style.normal.textColor = new Color(1f, 0.4f, 0.3f);
        style.fontSize = 10;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2.5f,
            $"{enemyType}  HP:{currentHP:F0}/{maxHP}  ATK:{attackRange}", style);
    }
#endif
}
