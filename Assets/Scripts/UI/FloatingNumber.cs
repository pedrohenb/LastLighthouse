using UnityEngine;

public class FloatingNumber : MonoBehaviour
{
    float lifetime = 1.2f;
    float timer;
    float riseSpeed = 1.5f;
    TextMesh textMesh;

    void Start()
    {
        timer = lifetime;
        textMesh = GetComponent<TextMesh>();

        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0) { Destroy(gameObject); return; }

        transform.position += Vector3.up * riseSpeed * Time.deltaTime;

        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;

        if (textMesh != null)
        {
            Color c = textMesh.color;
            c.a = Mathf.Clamp01(timer / (lifetime * 0.4f));
            textMesh.color = c;
        }
    }
}
