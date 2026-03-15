using UnityEngine;

public class SpikeTrap : MonoBehaviour
{
    [SerializeField] float damagePerHit = 15f;
    [SerializeField] float slowMultiplier = 0.4f;
    [SerializeField] float slowDuration = 1.5f;
    [SerializeField] float hitCooldown = 0.8f;
    [SerializeField] int maxUses = 8;

    int usesRemaining;
    float hitTimer;
    float detectRadius = 1.2f;

    public void Init(float damage, float slow, int uses)
    {
        damagePerHit = damage;
        slowMultiplier = slow;
        maxUses = uses;
        usesRemaining = uses;
    }

    void Start()
    {
        if (usesRemaining <= 0)
            usesRemaining = maxUses;
    }

    void Update()
    {
        if (usesRemaining <= 0) return;

        hitTimer -= Time.deltaTime;
        if (hitTimer > 0f) return;

        Collider[] hits = Physics.OverlapSphere(transform.position, detectRadius);
        foreach (var col in hits)
        {
            var enemy = col.GetComponent<EnemyBase>();
            if (enemy == null || !enemy.IsAlive) continue;

            enemy.TakeDamage(damagePerHit);
            enemy.ApplySlow(slowMultiplier, slowDuration);
            hitTimer = hitCooldown;
            usesRemaining--;

            if (usesRemaining <= 0)
            {
                OnBroken();
                return;
            }
            break;
        }
    }

    void OnBroken()
    {
        var fx = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fx.name = "TrapBreakFX";
        fx.transform.position = transform.position;
        fx.transform.localScale = new Vector3(0.3f, 0.05f, 0.3f);
        fx.GetComponent<Collider>().enabled = false;
        var rend = fx.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        rend.material.color = new Color(0.6f, 0.4f, 0.2f);
        fx.AddComponent<ExpandAndFade>();

        Destroy(gameObject);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = new Color(1f, 0.6f, 0.1f, 0.3f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, detectRadius);
        var style = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold };
        style.normal.textColor = new Color(1f, 0.6f, 0.2f);
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.5f,
            $"SPIKE TRAP  Uses:{usesRemaining}/{maxUses}", style);
    }
#endif
}
