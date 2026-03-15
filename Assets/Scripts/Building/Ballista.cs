using UnityEngine;

public class Ballista : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] float attackRange = 10f;
    [SerializeField] float attackDamage = 20f;
    [SerializeField] float fireInterval = 1.5f;

    Damageable damageable;
    float fireTimer;
    Transform barrel;

    void Start()
    {
        damageable = GetComponent<Damageable>();
        if (damageable != null)
            damageable.OnDied += () => gameObject.SetActive(false);

        barrel = transform.Find("Barrel");
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState == GameState.GameOver) return;
        if (damageable != null && !damageable.IsAlive) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer > 0) return;

        EnemyBase target = FindClosestEnemy();
        if (target == null) return;

        if (barrel != null)
        {
            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0;
            if (dir.sqrMagnitude > 0.01f)
                barrel.rotation = Quaternion.LookRotation(dir);
        }

        target.TakeDamage(attackDamage);
        fireTimer = fireInterval;
    }

    public void ApplyDamageMultiplier(float mult)
    {
        attackDamage *= mult;
    }

    EnemyBase FindClosestEnemy()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, attackRange);
        float bestDist = float.MaxValue;
        EnemyBase best = null;

        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;
            float dist = Vector3.Distance(transform.position, hit.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = enemy;
            }
        }

        return best;
    }
}
