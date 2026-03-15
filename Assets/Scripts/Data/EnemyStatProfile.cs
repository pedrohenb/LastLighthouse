using UnityEngine;

[CreateAssetMenu(fileName = "EnemyProfile", menuName = "Last Lighthouse/Data/Enemy Stat Profile")]
public class EnemyStatProfile : ScriptableObject
{
    public EnemyType enemyType;

    [Header("Stats")]
    public float maxHP = 30f;
    public float moveSpeed = 1.8f;
    public float attackDamage = 4f;
    public float attackInterval = 1.2f;
    public float attackRange = 1.5f;
    public bool ignoresWalls;

    [Header("Spitter Only")]
    public float spitRange = 8f;

    [Header("3D Model")]
    [Tooltip("Drag enemy prefab/FBX here. Overrides ModelLibrary for this type.")]
    public GameObject prefab;

    [Header("Visuals (primitive fallback)")]
    public Color color = new(0.3f, 0.7f, 0.2f);
    public float scale = 0.5f;
}
