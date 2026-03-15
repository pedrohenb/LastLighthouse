using UnityEngine;

public class BurnZone : MonoBehaviour
{
    float damagePerSecond;
    float duration;
    float radius;
    float elapsed;

    Transform innerDisc;
    Transform outerRing;
    Transform[] flamePillars;
    Light fireLight;
    Renderer innerRend;
    Renderer outerRend;

    const int FlameCount = 6;

    public void Init(float dps, float dur, float rad)
    {
        damagePerSecond = dps;
        duration = dur;
        radius = rad;
        CreateVisual();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }

        float life = elapsed / duration;
        float fade = 1f - life;
        float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.08f;

        if (innerDisc != null)
        {
            float scale = radius * 2f * pulse;
            innerDisc.localScale = new Vector3(scale, 0.04f, scale);
            if (innerRend != null)
            {
                Color c = Color.Lerp(new Color(1f, 0.45f, 0.05f, 0.55f),
                                     new Color(0.8f, 0.15f, 0f, 0.2f), life);
                innerRend.material.color = c;
            }
        }

        if (outerRing != null)
        {
            float ringPulse = 1f + Mathf.Sin(Time.time * 10f) * 0.05f;
            float ringScale = radius * 2.2f * ringPulse;
            outerRing.localScale = new Vector3(ringScale, 0.06f, ringScale);
            if (outerRend != null)
            {
                float ringAlpha = fade * (0.6f + Mathf.Sin(Time.time * 12f) * 0.2f);
                outerRend.material.color = new Color(1f, 0.3f, 0f, ringAlpha);
            }
        }

        if (flamePillars != null)
        {
            for (int i = 0; i < flamePillars.Length; i++)
            {
                if (flamePillars[i] == null) continue;
                float angle = (360f / FlameCount) * i + Time.time * 40f;
                float dist = radius * 0.6f;
                float fx = Mathf.Cos(angle * Mathf.Deg2Rad) * dist;
                float fz = Mathf.Sin(angle * Mathf.Deg2Rad) * dist;
                float flameH = (0.3f + Mathf.Sin(Time.time * 8f + i * 1.3f) * 0.15f) * fade;
                flamePillars[i].localPosition = new Vector3(fx, flameH * 0.5f, fz);
                flamePillars[i].localScale = new Vector3(0.12f, flameH, 0.12f);

                var fr = flamePillars[i].GetComponent<Renderer>();
                if (fr != null)
                {
                    float brightness = 0.7f + Mathf.Sin(Time.time * 12f + i * 2f) * 0.3f;
                    fr.material.color = new Color(1f, 0.5f * brightness, 0f, fade * 0.8f);
                }
            }
        }

        if (fireLight != null)
        {
            fireLight.intensity = (3f + Mathf.Sin(Time.time * 9f) * 1.5f) * fade;
            fireLight.range = radius * 3f;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, radius);
        float dmgThisFrame = damagePerSecond * Time.deltaTime;
        foreach (var hit in hits)
        {
            var enemy = hit.GetComponent<EnemyBase>();
            if (enemy != null && enemy.IsAlive)
                enemy.TakeDamage(dmgThisFrame);
        }
    }

    void CreateVisual()
    {
        var mat = new Material(Shader.Find("Sprites/Default"));

        // Inner fire disc
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "BurnDisc";
        disc.transform.SetParent(transform, false);
        disc.transform.localPosition = Vector3.up * 0.03f;
        disc.transform.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
        Destroy(disc.GetComponent<Collider>());
        innerRend = disc.GetComponent<Renderer>();
        innerRend.material = new Material(mat);
        innerRend.material.color = new Color(1f, 0.45f, 0.05f, 0.55f);
        innerRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        innerDisc = disc.transform;

        // Outer glowing ring border
        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "BurnRing";
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = Vector3.up * 0.05f;
        ring.transform.localScale = new Vector3(radius * 2.2f, 0.06f, radius * 2.2f);
        Destroy(ring.GetComponent<Collider>());
        outerRend = ring.GetComponent<Renderer>();
        outerRend.material = new Material(mat);
        outerRend.material.color = new Color(1f, 0.3f, 0f, 0.7f);
        outerRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outerRing = ring.transform;

        // Small flame pillars orbiting inside the zone
        flamePillars = new Transform[FlameCount];
        for (int i = 0; i < FlameCount; i++)
        {
            var flame = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            flame.name = $"Flame_{i}";
            flame.transform.SetParent(transform, false);
            flame.transform.localScale = new Vector3(0.12f, 0.3f, 0.12f);
            Destroy(flame.GetComponent<Collider>());
            var fr = flame.GetComponent<Renderer>();
            fr.material = new Material(mat);
            fr.material.color = new Color(1f, 0.5f, 0f, 0.8f);
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flamePillars[i] = flame.transform;
        }

        // Central bright light
        var lightObj = new GameObject("BurnLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = Vector3.up * 0.8f;
        fireLight = lightObj.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.5f, 0.1f);
        fireLight.intensity = 4f;
        fireLight.range = radius * 3f;
        fireLight.shadows = LightShadows.None;

        // Inner bright core
        var core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = "BurnCore";
        core.transform.SetParent(transform, false);
        core.transform.localPosition = Vector3.up * 0.02f;
        core.transform.localScale = new Vector3(radius * 0.8f, 0.03f, radius * 0.8f);
        Destroy(core.GetComponent<Collider>());
        var coreRend = core.GetComponent<Renderer>();
        coreRend.material = new Material(mat);
        coreRend.material.color = new Color(1f, 0.85f, 0.3f, 0.4f);
        coreRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
