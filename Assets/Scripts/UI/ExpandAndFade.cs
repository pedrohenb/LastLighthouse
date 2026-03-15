using UnityEngine;

public class ExpandAndFade : MonoBehaviour
{
    [SerializeField] float lifetime = 0.35f;
    [SerializeField] float expandMultiplier = 2.5f;

    float timer;
    Renderer rend;
    Color startColor;
    Vector3 startScale;

    void Start()
    {
        rend = GetComponent<Renderer>();
        if (rend != null) startColor = rend.material.color;
        startScale = transform.localScale;
        timer = lifetime;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            Destroy(gameObject);
            return;
        }

        float t = 1f - (timer / lifetime);
        float scale = 1f + t * expandMultiplier;
        transform.localScale = startScale * scale;

        if (rend != null)
        {
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, t);
            rend.material.color = c;
        }
    }
}
