using UnityEngine;
using UnityEngine.InputSystem;

public class MeleeAttack : PlayerAttack
{
    [SerializeField] float comboWindow = 0.3f;

    enum SwingState { Idle, Swing1, ComboWindow, Swing2 }

    SwingState state;
    float stateTimer;
    float swing1Duration = 0.5f;
    float swing2Duration = 0.5f;
    KeeperAnimationDriver animDriver;
    bool comboQueued;

    void Awake()
    {
        if (activationKey == Key.None)
            activationKey = Key.Q;

        if (data == null)
        {
            data = ScriptableObject.CreateInstance<AttackData>();
            data.attackType = AttackType.Melee;
            data.damage = 16f;
            data.range = 2.5f;
            data.cooldown = 3f;
            data.coneHalfAngle = 60f;
            data.slowFactor = 0.4f;
            data.slowDuration = 0.5f;
        }
    }

    void Start()
    {
        var clips = new[] { "keeper_melee_swing_01", "keeper_melee_swing_02" };
        var anim = GetComponentInChildren<Animator>();
        if (anim == null)
        {
            var pc = PlayerController.Instance;
            if (pc != null) anim = pc.GetComponentInChildren<Animator>();
        }

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (var clip in anim.runtimeAnimatorController.animationClips)
            {
                if (clip.name.Contains("swing_01") || clip.name.Contains("Swing1"))
                    swing1Duration = clip.length;
                else if (clip.name.Contains("swing_02") || clip.name.Contains("Swing2"))
                    swing2Duration = clip.length;
            }
        }
    }

    KeeperAnimationDriver GetAnimDriver()
    {
        if (animDriver != null) return animDriver;
        animDriver = GetComponentInChildren<KeeperAnimationDriver>();
        if (animDriver == null)
        {
            var pc = PlayerController.Instance;
            if (pc != null) animDriver = pc.GetComponentInChildren<KeeperAnimationDriver>();
        }
        return animDriver;
    }

    protected override void Execute(PlayerController pc, EnemyBase target)
    {
        if (state != SwingState.Idle && state != SwingState.ComboWindow) return;

        if (state == SwingState.ComboWindow)
        {
            comboQueued = true;
            return;
        }

        state = SwingState.Swing1;
        stateTimer = swing1Duration;
        comboQueued = false;

        var driver = GetAnimDriver();
        if (driver != null) driver.TriggerMeleeSwing();

        DoSwingDamage(pc);
        SpawnVFX(pc.transform, GetSwingForward(pc));
    }

    public void UpdateCombo(float dt)
    {
        if (state == SwingState.Idle) return;

        stateTimer -= dt;

        switch (state)
        {
            case SwingState.Swing1:
                if (stateTimer <= 0f)
                {
                    state = SwingState.ComboWindow;
                    stateTimer = comboWindow;
                }
                break;

            case SwingState.ComboWindow:
                if (comboQueued)
                {
                    state = SwingState.Swing2;
                    stateTimer = swing2Duration;
                    comboQueued = false;

                    var driver = GetAnimDriver();
                    if (driver != null) driver.TriggerMeleeCombo();

                    var pc = PlayerController.Instance;
                    if (pc != null)
                    {
                        DoSwingDamage(pc);
                        SpawnVFX(pc.transform, GetSwingForward(pc));
                    }
                }
                else if (stateTimer <= 0f)
                {
                    state = SwingState.Idle;
                }
                break;

            case SwingState.Swing2:
                if (stateTimer <= 0f)
                {
                    state = SwingState.Idle;
                }
                break;
        }
    }

    public bool IsSwinging => state != SwingState.Idle;

    Vector3 GetSwingForward(PlayerController pc)
    {
        Vector3 forward = pc.MoveDirection;
        if (forward.sqrMagnitude < 0.001f) forward = pc.transform.forward;
        forward.y = 0f;
        forward.Normalize();
        return forward;
    }

    void DoSwingDamage(PlayerController pc)
    {
        Vector3 origin = pc.transform.position;
        Vector3 forward = GetSwingForward(pc);

        Collider[] hits = Physics.OverlapSphere(origin, data.range);

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;

            Vector3 toEnemy = (hit.transform.position - origin);
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude < 0.001f) continue;

            float angle = Vector3.Angle(forward, toEnemy.normalized);
            if (angle > data.coneHalfAngle) continue;

            enemy.TakeDamage(data.damage);
            if (data.slowFactor < 1f)
                enemy.ApplySlow(data.slowFactor, data.slowDuration);
        }
    }

    void SpawnVFX(Transform parent, Vector3 forward)
    {
        Vector3 origin = parent.position;

        if (data.vfxPrefab != null)
        {
            Quaternion baseRot = Quaternion.LookRotation(forward, Vector3.up);
            Quaternion finalRot = baseRot * Quaternion.Euler(data.vfxRotationOffset);

            Vector3 localOffset = baseRot * data.vfxPositionOffset;
            Vector3 pos = origin + forward * data.range * 0.5f + Vector3.up * 0.5f + localOffset;

            var fx = Instantiate(data.vfxPrefab, parent);
            fx.transform.position = pos;
            fx.transform.rotation = finalRot;
            Destroy(fx, 2f);
            return;
        }

        var mat = new Material(Shader.Find("Sprites/Default"));

        var arc = GameObject.CreatePrimitive(PrimitiveType.Cube);
        arc.name = "SwingArc";
        arc.transform.SetParent(parent, true);
        arc.transform.position = origin + forward * 1.2f + Vector3.up * 0.6f;
        arc.transform.localScale = new Vector3(data.range * 1.8f, 0.06f, 0.35f);
        arc.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        arc.GetComponent<Collider>().enabled = false;
        var arcRend = arc.GetComponent<Renderer>();
        arcRend.material = new Material(mat);
        arcRend.material.color = new Color(0.9f, 0.95f, 1f, 0.85f);
        arcRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arc.AddComponent<ExpandAndFade>();

        var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "SwingFlash";
        flash.transform.SetParent(parent, true);
        flash.transform.position = origin + forward * data.range * 0.5f + Vector3.up * 0.5f;
        flash.transform.localScale = Vector3.one * 0.25f;
        flash.GetComponent<Collider>().enabled = false;
        var flashRend = flash.GetComponent<Renderer>();
        flashRend.material = new Material(mat);
        flashRend.material.color = new Color(1f, 1f, 1f, 0.9f);
        flashRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        flash.AddComponent<ExpandAndFade>();
    }
}
