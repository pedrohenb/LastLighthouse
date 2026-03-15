using UnityEngine;
using UnityEngine.InputSystem;

public abstract class PlayerAttack : MonoBehaviour
{
    [SerializeField] protected AttackData data;
    [SerializeField] protected Key activationKey = Key.None;

    float cooldownTimer;
    bool isAutoAttack;

    public AttackData Data => data;
    public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);
    public float CooldownRatio => data != null && data.cooldown > 0f
        ? Mathf.Clamp01(cooldownTimer / data.cooldown) : 0f;
    public bool IsReady => cooldownTimer <= 0f;
    public bool IsAutoAttack => isAutoAttack;

    public void SetAutoAttack(bool auto) => isAutoAttack = auto;

    public void Tick(PlayerController pc, EnemyBase target)
    {
        if (data == null) return;
        cooldownTimer -= Time.deltaTime;

        var melee = this as MeleeAttack;
        if (melee != null)
        {
            melee.UpdateCombo(Time.deltaTime);
            if (melee.IsSwinging)
                cooldownTimer = data.cooldown;
        }

        if (isAutoAttack)
        {
            TryAutoAttack(pc, target);
            return;
        }

        if (activationKey != Key.None)
        {
            var kb = Keyboard.current;
            if (kb != null && kb[activationKey].wasPressedThisFrame)
                TryActivate(pc);

            var gp = Gamepad.current;
            if (gp != null && gp.buttonWest.wasPressedThisFrame)
                TryActivate(pc);
        }
    }

    void TryAutoAttack(PlayerController pc, EnemyBase target)
    {
        if (target == null || !target.IsAlive) return;
        if (!IsReady) return;

        float dist = Vector3.Distance(pc.transform.position, target.transform.position);
        if (dist > data.range) return;

        cooldownTimer = data.cooldown;
        Execute(pc, target);
    }

    void TryActivate(PlayerController pc)
    {
        if (!IsReady && !(this is MeleeAttack m && m.IsSwinging)) return;
        if (!(this is MeleeAttack)) cooldownTimer = data.cooldown;
        Execute(pc, pc.CurrentTarget);
    }

    protected abstract void Execute(PlayerController pc, EnemyBase target);

#if UNITY_EDITOR
    public void DrawGizmos(Vector3 origin, Vector3 forward, bool selected)
    {
        if (data == null) return;

        Color col = selected ? data.gizmoSelectedColor : data.gizmoColor;

        if (data.attackType == AttackType.Melee)
            DrawConeGizmo(origin, forward, data.range, data.coneHalfAngle, col);
        else
            DrawRangeGizmo(origin, data.range, col);
    }

    static void DrawConeGizmo(Vector3 origin, Vector3 forward, float range, float halfAngle, Color color)
    {
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.y = 0f;
        forward.Normalize();

        UnityEditor.Handles.color = color;
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, range);

        Vector3 leftDir = Quaternion.Euler(0, -halfAngle, 0) * forward;
        Vector3 rightDir = Quaternion.Euler(0, halfAngle, 0) * forward;

        UnityEditor.Handles.DrawLine(origin, origin + leftDir * range);
        UnityEditor.Handles.DrawLine(origin, origin + rightDir * range);

        Color fillColor = color;
        fillColor.a *= 0.3f;
        UnityEditor.Handles.color = fillColor;
        UnityEditor.Handles.DrawSolidArc(origin, Vector3.up, leftDir, halfAngle * 2f, range);
    }

    static void DrawRangeGizmo(Vector3 origin, float range, Color color)
    {
        UnityEditor.Handles.color = color;
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.up, range);
    }
#endif
}
