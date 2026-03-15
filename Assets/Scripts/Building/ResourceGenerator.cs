using UnityEngine;

public class ResourceGenerator : MonoBehaviour
{
    ResourceType resourceType;
    float ratePerSecond;
    float accumulator;
    Renderer rend;
    Color baseColor;
    float flashTimer;
    WorldLabel genLabel;

    public void Init(ResourceType type, float rate)
    {
        resourceType = type;
        ratePerSecond = rate;
    }

    public void ApplyRateMultiplier(float mult)
    {
        ratePerSecond *= mult;
    }

    void Start()
    {
        rend = GetComponent<Renderer>();
        if (rend != null) baseColor = rend.material.color;
    }

    void Update()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        accumulator += ratePerSecond * Time.deltaTime;
        if (accumulator >= 1f)
        {
            int whole = Mathf.FloorToInt(accumulator);
            rm.Add(resourceType, whole);
            accumulator -= whole;

            flashTimer = 0.25f;
            SpawnFloatingText($"+{whole} {resourceType}");
        }

        if (rend != null)
        {
            flashTimer -= Time.deltaTime;
            rend.material.color = flashTimer > 0
                ? Color.Lerp(baseColor, Color.white, flashTimer / 0.25f)
                : baseColor;
        }
    }

    void SpawnFloatingText(string text)
    {
        Color col = resourceType == ResourceType.Wood
            ? new Color(0.65f, 0.45f, 0.2f)
            : new Color(0.9f, 0.75f, 0.2f);

        var go = new GameObject("GenText");
        go.transform.position = transform.position + Vector3.up * 2.5f;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.color = col;
        tm.fontSize = 48;
        tm.characterSize = 0.1f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        var mr = go.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        go.AddComponent<FloatingNumber>();
    }
}
