using UnityEngine;

public enum AttackType { Ranged, Melee }

[CreateAssetMenu(menuName = "Last Lighthouse/Data/Attack Data")]
public class AttackData : ScriptableObject
{
    public AttackType attackType;

    [Header("Core")]
    public float damage = 5f;
    public float range = 7f;
    public float cooldown = 1.2f;

    [Header("Melee")]
    [Tooltip("Half-angle of the melee cone in degrees.")]
    public float coneHalfAngle = 60f;
    [Tooltip("Slow factor applied to hit enemies (0 = full stop, 1 = no slow).")]
    public float slowFactor = 0.4f;
    public float slowDuration = 0.5f;

    [Header("Ranged")]
    public float projectileSpeed = 6f;
    public float arcHeight = 3f;
    public float beamBonusDamage = 3f;

    [Header("Visuals")]
    [Tooltip("Prefab instantiated on attack. Leave empty for default primitives.")]
    public GameObject vfxPrefab;
    [Tooltip("Rotation offset applied to the VFX prefab (Euler degrees).")]
    public Vector3 vfxRotationOffset;
    [Tooltip("Position offset applied to the VFX prefab (local to swing direction).")]
    public Vector3 vfxPositionOffset;
    [Tooltip("Projectile prefab for ranged attacks. Leave empty for default arrow.")]
    public GameObject projectilePrefab;

    [Header("Gizmo Colors")]
    public Color gizmoColor = new Color(1f, 0.4f, 0.2f, 0.25f);
    public Color gizmoSelectedColor = new Color(1f, 0.4f, 0.2f, 0.5f);
}
