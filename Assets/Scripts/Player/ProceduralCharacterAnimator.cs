using UnityEngine;

public class ProceduralCharacterAnimator : MonoBehaviour
{
    [SerializeField] ProceduralAnimData data;

    [Header("Bones (cascading yaw — Y rotation only)")]
    [Tooltip("Chest / upper-spine bone — drags behind root facing.")]
    [SerializeField] Transform chest;
    [Tooltip("Head bone — follows chest, catches up fastest.")]
    [SerializeField] Transform head;

    float rootYaw;
    float chestYaw, headYaw;

    void Start()
    {
        if (data == null) { enabled = false; return; }
        rootYaw = transform.eulerAngles.y;
        chestYaw = rootYaw;
        headYaw = rootYaw;
    }

    void LateUpdate()
    {
        if (data == null) return;

        var pc = PlayerController.Instance;
        if (pc == null) return;

        Vector3 moveDir = pc.MoveDirection;
        bool isMoving = pc.CurrentSpeed > 0.1f;
        float dt = Time.deltaTime;

        UpdateRootYaw(moveDir, isMoving, dt);
        UpdateCascadingYaw(dt);
        ApplyRootYaw();
        ApplyBoneYawAdditive();
    }

    void UpdateRootYaw(Vector3 moveDir, bool isMoving, float dt)
    {
        if (!isMoving) return;
        float targetYaw = Mathf.Atan2(moveDir.x, moveDir.z) * Mathf.Rad2Deg;
        rootYaw = Mathf.MoveTowardsAngle(rootYaw, targetYaw, data.yawSpeed * 60f * dt);
    }

    void UpdateCascadingYaw(float dt)
    {
        headYaw = Mathf.MoveTowardsAngle(headYaw, rootYaw, data.headYawSpeed * 60f * dt);
        headYaw = ClampYawOffset(headYaw, rootYaw);

        chestYaw = Mathf.MoveTowardsAngle(chestYaw, rootYaw, data.chestYawSpeed * 60f * dt);
        chestYaw = ClampYawOffset(chestYaw, rootYaw);
    }

    float ClampYawOffset(float yaw, float parentYaw)
    {
        float delta = Mathf.DeltaAngle(parentYaw, yaw);
        delta = Mathf.Clamp(delta, -data.maxYawOffset, data.maxYawOffset);
        return parentYaw + delta;
    }

    void ApplyRootYaw()
    {
        transform.rotation = Quaternion.Euler(0, rootYaw, 0);
    }

    void ApplyBoneYawAdditive()
    {
        if (chest != null)
        {
            float delta = Mathf.DeltaAngle(rootYaw, chestYaw);
            chest.rotation = Quaternion.AngleAxis(delta, Vector3.up) * chest.rotation;
        }

        if (head != null)
        {
            float delta = Mathf.DeltaAngle(rootYaw, headYaw);
            head.rotation = Quaternion.AngleAxis(delta, Vector3.up) * head.rotation;
        }
    }
}
