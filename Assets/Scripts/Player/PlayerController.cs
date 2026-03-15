using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [SerializeField] PlayerData data;

    [Header("Visual Model")]
    [Tooltip("Child transform that holds the 3D model. Rotates to face move direction.")]
    [SerializeField] Transform modelPivot;
    [SerializeField] float rotationSmoothSpeed = 10f;

    [Header("Attacks")]
    [Tooltip("First entry is treated as the auto-attack. Others are activated by their key binding.")]
    [SerializeField] PlayerAttack[] attacks;

    [Header("Health")]
    [SerializeField] float maxHP = 100f;

    Rigidbody rb;
    Collider playerCol;
    EnemyBase currentTarget;
    Vector3 lastMoveDir;
    Vector3 desiredVelocity;
    Transform camTransform;
    Damageable damageable;

    float sprintStamina;
    float sprintCooldownTimer;
    bool isRunning;

    Transform hpBarFill;
    Renderer hpBarFillRend;
    GameObject hpBarRoot;

    public EnemyBase CurrentTarget => currentTarget;
    public PlayerData Data => data;
    public Vector3 MoveDirection => lastMoveDir;
    public float CurrentSpeed => desiredVelocity.magnitude;
    public Damageable Health => damageable;
    public PlayerAttack[] Attacks => attacks;
    public bool IsRunning => isRunning;
    public float SprintRatio => data != null && data.sprintDuration > 0f ? sprintStamina / data.sprintDuration : 0f;

    public PlayerAttack GetAttack(int index)
    {
        if (attacks == null || index < 0 || index >= attacks.Length) return null;
        return attacks[index];
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        playerCol = GetComponent<Collider>();
        if (playerCol != null)
        {
            var mat = new PhysicsMaterial("PlayerPhysics");
            mat.dynamicFriction = 0.2f;
            mat.staticFriction = 0.2f;
            mat.bounciness = 0f;
            mat.frictionCombine = PhysicsMaterialCombine.Minimum;
            mat.bounceCombine = PhysicsMaterialCombine.Minimum;
            playerCol.material = mat;
        }

        lastMoveDir = transform.forward;
        sprintStamina = data.sprintDuration;

        damageable = GetComponent<Damageable>();
        if (damageable == null)
        {
            damageable = gameObject.AddComponent<Damageable>();
            damageable.Init(maxHP);
        }
        damageable.OnDied += OnPlayerDied;

        EnsureAttacks();

        CreateHPBar();
        SnapToGround();

        if (Camera.main != null)
            camTransform = Camera.main.transform;
    }

    void OnPlayerDied()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }

    void SnapToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 5f;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 15f, ~0, QueryTriggerInteraction.Ignore))
            transform.position = new Vector3(transform.position.x, hit.point.y + 0.05f, transform.position.z);
    }

    void Update()
    {
        if (data == null) return;
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.GameOver)
            return;

        ReadMovementInput();
        RotateModel();
        FindTarget();
        TickAttacks();
        HandleRepair();
        UpdateHPBar();
    }

    void EnsureAttacks()
    {
        if (GetComponent<RangedAttack>() == null)
            gameObject.AddComponent<RangedAttack>();
        if (GetComponent<MeleeAttack>() == null)
            gameObject.AddComponent<MeleeAttack>();

        attacks = GetComponents<PlayerAttack>();

        foreach (var atk in attacks)
        {
            if (atk is RangedAttack)
                atk.SetAutoAttack(true);
        }
    }

    void TickAttacks()
    {
        if (attacks == null) return;
        foreach (var atk in attacks)
        {
            if (atk != null)
                atk.Tick(this, currentTarget);
        }
    }

    void FixedUpdate()
    {
        if (data == null) return;

        Vector3 pos = rb.position;
        Vector3 flat = new Vector3(pos.x, 0, pos.z);

        if (flat.magnitude >= data.islandRadius)
        {
            Vector3 outward = flat.normalized;
            float outComponent = Vector3.Dot(
                new Vector3(desiredVelocity.x, 0, desiredVelocity.z), outward);
            if (outComponent > 0)
            {
                desiredVelocity.x -= outward.x * outComponent;
                desiredVelocity.z -= outward.z * outComponent;
            }
        }

        float currentYVel = rb.linearVelocity.y;
        Vector3 targetVel = new Vector3(desiredVelocity.x, 0, desiredVelocity.z);
        Vector3 currentHoriz = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);

        Vector3 newHoriz;
        if (targetVel.sqrMagnitude > 0.001f)
            newHoriz = Vector3.Lerp(currentHoriz, targetVel, 0.8f);
        else
            newHoriz = Vector3.Lerp(currentHoriz, Vector3.zero, 0.9f);

        rb.linearVelocity = new Vector3(newHoriz.x, currentYVel, newHoriz.z);
    }

    void ReadMovementInput()
    {
        Vector2 raw = Vector2.zero;

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) raw.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) raw.y -= 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) raw.x -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) raw.x += 1;
        }

        var gp = Gamepad.current;
        if (gp != null)
        {
            Vector2 stick = gp.leftStick.ReadValue();
            if (stick.sqrMagnitude > raw.sqrMagnitude)
                raw = stick;
        }

        if (raw.sqrMagnitude > 1f) raw.Normalize();

        Vector3 worldDir = Vector3.zero;
        if (raw.sqrMagnitude > 0.01f && camTransform != null)
        {
            Vector3 camFwd = camTransform.forward;
            Vector3 camRight = camTransform.right;
            camFwd.y = 0; camFwd.Normalize();
            camRight.y = 0; camRight.Normalize();
            worldDir = (camFwd * raw.y + camRight * raw.x);
            float inputMag = worldDir.magnitude;
            if (inputMag > 0.01f) worldDir /= inputMag;
            else worldDir = Vector3.zero;
        }

        bool nightTime = GameManager.Instance != null &&
            (GameManager.Instance.CurrentState == GameState.Night ||
             GameManager.Instance.CurrentState == GameState.Dusk);

        UpdateSprint(nightTime);

        float speed = data.moveSpeed;
        if (isRunning) speed *= data.sprintMultiplier;

        desiredVelocity = worldDir * speed;

        if (worldDir.sqrMagnitude > 0.01f)
            lastMoveDir = worldDir;
    }

    void UpdateSprint(bool nightTime)
    {
        if (nightTime)
        {
            isRunning = true;
            sprintStamina = data.sprintDuration;
            sprintCooldownTimer = 0f;
            return;
        }

        bool wantsSprint = false;
        if (Keyboard.current != null)
            wantsSprint = Keyboard.current.leftShiftKey.isPressed;
        if (!wantsSprint && Gamepad.current != null)
            wantsSprint = Gamepad.current.leftTrigger.isPressed || Gamepad.current.buttonWest.isPressed;

        if (sprintCooldownTimer > 0f)
        {
            sprintCooldownTimer -= Time.deltaTime;
            isRunning = false;
            return;
        }

        if (wantsSprint && sprintStamina > 0f)
        {
            isRunning = true;
            sprintStamina -= Time.deltaTime;
            if (sprintStamina <= 0f)
            {
                sprintStamina = 0f;
                sprintCooldownTimer = data.sprintCooldown;
                isRunning = false;
            }
        }
        else
        {
            isRunning = false;
            sprintStamina = Mathf.MoveTowards(sprintStamina, data.sprintDuration, Time.deltaTime);
        }
    }

    void RotateModel()
    {
        if (modelPivot == null) return;
        if (modelPivot.GetComponentInChildren<ProceduralCharacterAnimator>() != null) return;
        Quaternion targetRot = Quaternion.LookRotation(lastMoveDir, Vector3.up);
        modelPivot.rotation = Quaternion.Slerp(modelPivot.rotation, targetRot, rotationSmoothSpeed * Time.deltaTime);
    }

    void FindTarget()
    {
        float maxRange = GetMaxAttackRange();
        bool isNight = GameManager.Instance != null &&
            (GameManager.Instance.CurrentState == GameState.Night || GameManager.Instance.CurrentState == GameState.Dusk);

        if (currentTarget != null && currentTarget.IsAlive)
        {
            float dist = Vector3.Distance(transform.position, currentTarget.transform.position);
            bool canSee = !isNight || currentTarget.IsIlluminated || dist <= data.blindSelfDefenseRange;
            if (canSee && dist <= maxRange * 1.2f) return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, maxRange);
        float bestScore = float.MaxValue;
        EnemyBase best = null;

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;

            float dist = Vector3.Distance(transform.position, hit.transform.position);

            if (isNight)
            {
                bool illuminated = enemy.IsIlluminated;
                bool inSelfDefense = dist <= data.blindSelfDefenseRange;
                if (!illuminated && !inSelfDefense) continue;
            }

            float score = dist;
            if (enemy.IsIlluminated) score *= 0.5f;

            if (score < bestScore)
            {
                bestScore = score;
                best = enemy;
            }
        }

        currentTarget = best;
    }

    float GetMaxAttackRange()
    {
        float max = data != null ? data.attackRange : 7f;
        if (attacks != null)
        {
            foreach (var atk in attacks)
            {
                if (atk != null && atk.Data != null && atk.IsAutoAttack)
                    max = Mathf.Max(max, atk.Data.range);
            }
        }
        return max;
    }

    void HandleRepair()
    {
        bool pressed = false;
        if (Keyboard.current != null) pressed = Keyboard.current.eKey.wasPressedThisFrame;
        if (!pressed && Gamepad.current != null) pressed = Gamepad.current.buttonNorth.wasPressedThisFrame;
        if (!pressed) return;

        Collider[] nearby = Physics.OverlapSphere(transform.position, data.repairRange);

        foreach (var col in nearby)
        {
            var wall = col.GetComponent<Wall>();
            if (wall == null) continue;
            var dmg = wall.GetComponent<Damageable>();
            if (dmg == null || !dmg.IsAlive || dmg.HPRatio >= 1f) continue;

            var rm = ResourceManager.Instance;
            if (rm != null && !rm.Spend(ResourceType.Wood, data.repairWoodCost))
                return;

            dmg.Heal(data.repairPerSecond);
            return;
        }

        foreach (var col in nearby)
        {
            var upg = col.GetComponent<Upgradeable>();
            if (upg != null && upg.CanUpgrade && upg.TryUpgrade())
                return;
        }
    }

    void CreateHPBar()
    {
        hpBarRoot = new GameObject("PlayerHPBar");
        hpBarRoot.transform.SetParent(transform, false);
        hpBarRoot.transform.localPosition = new Vector3(0f, -0.15f, 0f);

        float barWidth = 1.2f;
        float barHeight = 0.12f;

        var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bg.name = "HPBarBG";
        DestroyImmediate(bg.GetComponent<Collider>());
        bg.transform.SetParent(hpBarRoot.transform, false);
        bg.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        var bgRend = bg.GetComponent<Renderer>();
        bgRend.material = new Material(Shader.Find("Sprites/Default"));
        bgRend.material.color = new Color(0.15f, 0.15f, 0.15f, 0.7f);
        bgRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var fill = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fill.name = "HPBarFill";
        DestroyImmediate(fill.GetComponent<Collider>());
        fill.transform.SetParent(hpBarRoot.transform, false);
        fill.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
        hpBarFillRend = fill.GetComponent<Renderer>();
        hpBarFillRend.material = new Material(Shader.Find("Sprites/Default"));
        hpBarFillRend.material.color = new Color(0.2f, 0.85f, 0.2f, 0.9f);
        hpBarFillRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hpBarFill = fill.transform;
    }

    void UpdateHPBar()
    {
        if (hpBarRoot == null || damageable == null) return;

        if (camTransform != null)
            hpBarRoot.transform.rotation = Quaternion.LookRotation(
                hpBarRoot.transform.position - camTransform.position);

        float ratio = damageable.HPRatio;
        float barWidth = 1.2f;
        hpBarFill.localScale = new Vector3(barWidth * ratio, 0.12f, 1f);
        hpBarFill.localPosition = new Vector3(-barWidth * 0.5f * (1f - ratio), 0f, -0.01f);

        Color c = ratio > 0.5f
            ? Color.Lerp(new Color(1f, 0.8f, 0f), new Color(0.2f, 0.85f, 0.2f), (ratio - 0.5f) * 2f)
            : Color.Lerp(new Color(0.9f, 0.1f, 0.1f), new Color(1f, 0.8f, 0f), ratio * 2f);
        c.a = 0.9f;
        hpBarFillRend.material.color = c;

        hpBarRoot.SetActive(ratio < 1f);
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        float islandR = data != null ? data.islandRadius : 18f;
        UnityEditor.Handles.color = new Color(0.5f, 0.7f, 1f, 0.15f);
        UnityEditor.Handles.DrawWireDisc(Vector3.zero, Vector3.up, islandR);

        if (attacks != null)
        {
            foreach (var atk in attacks)
            {
                if (atk != null)
                    atk.DrawGizmos(transform.position, lastMoveDir, false);
            }
        }

        if (Application.isPlaying && currentTarget != null && currentTarget.IsAlive)
        {
            Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.6f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f,
                currentTarget.transform.position + Vector3.up * 0.5f);
        }
    }

    void OnDrawGizmosSelected()
    {
        float islandR = data != null ? data.islandRadius : 18f;
        UnityEditor.Handles.color = new Color(0.5f, 0.7f, 1f, 0.4f);
        UnityEditor.Handles.DrawWireDisc(Vector3.zero, Vector3.up, islandR);

        float repairR = data != null ? data.repairRange : 3f;
        UnityEditor.Handles.color = new Color(0.3f, 1f, 0.4f, 0.2f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, repairR);

        if (attacks != null)
        {
            foreach (var atk in attacks)
            {
                if (atk != null)
                    atk.DrawGizmos(transform.position, lastMoveDir, true);
            }
        }

        var style = new GUIStyle();
        style.normal.textColor = new Color(0.4f, 0.9f, 1f);
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;

        string label = "CAPTAIN";
        if (attacks != null)
        {
            foreach (var atk in attacks)
            {
                if (atk != null && atk.Data != null)
                    label += $"  {atk.Data.attackType}:{atk.Data.range}";
            }
        }
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2f, label, style);
    }
#endif
}
