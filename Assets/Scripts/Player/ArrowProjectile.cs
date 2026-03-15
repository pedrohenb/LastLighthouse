using UnityEngine;

public class ArrowProjectile : MonoBehaviour
{
    float speed;
    float damage;
    float arcHeight;
    Transform target;
    Vector3 startPos;
    Vector3 lastTargetPos;
    float totalDistance;
    float traveled;
    bool hit;

    public void Init(Transform target, float speed, float damage, float arcHeight)
    {
        this.target = target;
        this.speed = speed;
        this.damage = damage;
        this.arcHeight = arcHeight;
        startPos = transform.position;
        lastTargetPos = target != null ? target.position : startPos + transform.forward * 5f;
        totalDistance = FlatDistance(startPos, lastTargetPos);
        SetupTrail();
    }

    void SetupTrail()
    {
        var trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.3f;
        trail.startWidth = 0.06f;
        trail.endWidth = 0.0f;
        trail.numCornerVertices = 2;
        trail.numCapVertices = 2;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        trail.startColor = new Color(1f, 0.85f, 0.3f, 0.7f);
        trail.endColor = new Color(1f, 0.6f, 0.1f, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
    }

    void Update()
    {
        if (hit) return;

        if (target != null && target.gameObject.activeInHierarchy)
        {
            lastTargetPos = target.position;
            totalDistance = FlatDistance(startPos, lastTargetPos);
        }

        traveled += speed * Time.deltaTime;
        float safeTotal = Mathf.Max(totalDistance, 0.1f);
        float t = Mathf.Clamp01(traveled / safeTotal);

        Vector3 flatPos = Vector3.Lerp(startPos, lastTargetPos, t);
        float arc = 4f * arcHeight * t * (1f - t);
        float baseY = Mathf.Lerp(startPos.y, lastTargetPos.y, t);
        transform.position = new Vector3(flatPos.x, baseY + arc, flatPos.z);

        // Tangent direction for rotation
        float nextT = Mathf.Clamp01((traveled + speed * 0.02f) / safeTotal);
        Vector3 nextFlat = Vector3.Lerp(startPos, lastTargetPos, nextT);
        float nextArc = 4f * arcHeight * nextT * (1f - nextT);
        float nextBaseY = Mathf.Lerp(startPos.y, lastTargetPos.y, nextT);
        Vector3 nextPos = new(nextFlat.x, nextBaseY + nextArc, nextFlat.z);

        Vector3 dir = nextPos - transform.position;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

        if (t >= 1f)
            OnHit();
    }

    void OnHit()
    {
        hit = true;

        if (target != null)
        {
            var enemy = target.GetComponent<EnemyBase>();
            if (enemy != null && enemy.IsAlive)
                enemy.TakeDamage(damage);
        }

        SpawnImpactFX();
        Destroy(gameObject);
    }

    void SpawnImpactFX()
    {
        var fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "ArrowImpactFX";
        fx.transform.position = transform.position;
        fx.transform.localScale = Vector3.one * 0.15f;
        fx.GetComponent<Collider>().enabled = false;
        var rend = fx.GetComponent<Renderer>();
        rend.material = new Material(Shader.Find("Sprites/Default"));
        rend.material.color = new Color(1f, 0.9f, 0.4f, 0.8f);
        fx.AddComponent<ExpandAndFade>();
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = b.x - a.x;
        float dz = b.z - a.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
