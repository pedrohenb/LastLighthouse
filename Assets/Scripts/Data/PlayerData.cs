using UnityEngine;

[CreateAssetMenu(fileName = "PlayerData", menuName = "Last Lighthouse/Data/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float sprintMultiplier = 1.6f;
    public float islandRadius = 18f;

    [Header("Sprint")]
    [Tooltip("How long the keeper can sprint during the day (seconds).")]
    public float sprintDuration = 5f;
    [Tooltip("Cooldown after sprint runs out (seconds).")]
    public float sprintCooldown = 5f;

    [Header("Night Vision")]
    [Tooltip("At night, the captain can only see enemies illuminated by the beam. Enemies within this close range can still be targeted as self-defense.")]
    public float blindSelfDefenseRange = 3f;

    [Header("Auto-Attack (legacy fallback)")]
    [Tooltip("Used by FindTarget if no attacks are assigned. Prefer using AttackData on PlayerAttack components.")]
    public float attackRange = 7f;

    [Header("Repair")]
    public float repairRange = 3f;
    public float repairPerSecond = 20f;
    public int repairWoodCost = 1;
    public float repairCostInterval = 3f;
}
