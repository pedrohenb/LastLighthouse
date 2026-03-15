using UnityEngine;

[CreateAssetMenu(fileName = "ProceduralAnimData", menuName = "Last Lighthouse/Data/Procedural Anim Data")]
public class ProceduralAnimData : ScriptableObject
{
    [Header("Root Yaw (Facing Direction)")]
    [Tooltip("How fast the root rotates to face movement direction (deg/s at 60fps). Higher = snappier turns.")]
    public float yawSpeed = 10f;

    [Header("Cascading Yaw (upper-body twist during turns)")]
    [Tooltip("How fast chest catches up to root yaw. LOWER = more drag (chest lags behind most).")]
    public float chestYawSpeed = 4f;
    [Tooltip("How fast head catches up to root yaw. HIGHER = head leads the turn.")]
    public float headYawSpeed = 10f;
    [Tooltip("Max degrees each bone can lag behind its parent. Higher = more dramatic twist.")]
    public float maxYawOffset = 20f;
}
