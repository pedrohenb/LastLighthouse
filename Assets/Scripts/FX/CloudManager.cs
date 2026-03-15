using UnityEngine;
using System.Collections.Generic;

public class CloudManager : MonoBehaviour
{
    [Header("Cloud Prefabs")]
    [Tooltip("Assign your cloud model prefabs here")]
    [SerializeField] GameObject[] cloudPrefabs;

    [Header("Spawn Area")]
    [SerializeField] float spawnRadius = 60f;
    [SerializeField] float minHeight = 15f;
    [SerializeField] float maxHeight = 30f;

    [Header("Movement")]
    [SerializeField] float minSpeed = 0.5f;
    [SerializeField] float maxSpeed = 2f;
    [SerializeField] Vector3 windDirection = new(1f, 0f, 0.3f);

    [Header("Appearance")]
    [SerializeField] int maxClouds = 12;
    [SerializeField] float minScale = 1.5f;
    [SerializeField] float maxScale = 4f;
    [SerializeField, Range(0f, 1f)] float cloudOpacity = 0.85f;

    readonly List<CloudInstance> activeClouds = new();

    struct CloudInstance
    {
        public GameObject go;
        public float speed;
        public Vector3 direction;
    }

    void Start()
    {
        if (cloudPrefabs == null || cloudPrefabs.Length == 0) return;

        for (int i = 0; i < maxClouds; i++)
            SpawnCloud(randomizePosition: true);
    }

    void Update()
    {
        for (int i = activeClouds.Count - 1; i >= 0; i--)
        {
            var c = activeClouds[i];
            if (c.go == null)
            {
                activeClouds.RemoveAt(i);
                continue;
            }

            c.go.transform.position += c.direction * c.speed * Time.deltaTime;

            float dist = Vector3.Distance(
                new Vector3(c.go.transform.position.x, 0, c.go.transform.position.z),
                new Vector3(transform.position.x, 0, transform.position.z));

            if (dist > spawnRadius * 1.5f)
            {
                Destroy(c.go);
                activeClouds.RemoveAt(i);
                SpawnCloud(randomizePosition: false);
            }
        }

        while (activeClouds.Count < maxClouds)
            SpawnCloud(randomizePosition: false);
    }

    void SpawnCloud(bool randomizePosition)
    {
        if (cloudPrefabs == null || cloudPrefabs.Length == 0) return;

        var prefab = cloudPrefabs[Random.Range(0, cloudPrefabs.Length)];
        if (prefab == null) return;

        var go = Instantiate(prefab, transform);
        go.name = "Cloud";

        Vector3 wind = windDirection.normalized;
        float speed = Random.Range(minSpeed, maxSpeed);
        float height = Random.Range(minHeight, maxHeight);
        float scale = Random.Range(minScale, maxScale);

        if (randomizePosition)
        {
            Vector2 circle = Random.insideUnitCircle * spawnRadius;
            go.transform.position = new Vector3(
                transform.position.x + circle.x,
                height,
                transform.position.z + circle.y);
        }
        else
        {
            Vector3 perpendicular = Vector3.Cross(wind, Vector3.up).normalized;
            float lateralOffset = Random.Range(-spawnRadius * 0.8f, spawnRadius * 0.8f);
            Vector3 spawnPos = transform.position - wind * spawnRadius + perpendicular * lateralOffset;
            spawnPos.y = height;
            go.transform.position = spawnPos;
        }

        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);

        SetCloudOpacity(go);

        foreach (var col in go.GetComponentsInChildren<Collider>())
            col.enabled = false;

        activeClouds.Add(new CloudInstance
        {
            go = go,
            speed = speed,
            direction = wind
        });
    }

    void SetCloudOpacity(GameObject cloud)
    {
        foreach (var rend in cloud.GetComponentsInChildren<Renderer>())
        {
            foreach (var mat in rend.materials)
            {
                Color c = Color.white;
                if (mat.HasProperty("_BaseColor"))
                    c = mat.GetColor("_BaseColor");
                else if (mat.HasProperty("_Color"))
                    c = mat.GetColor("_Color");

                c.a = cloudOpacity;

                if (mat.HasProperty("_BaseColor"))
                    mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Color"))
                    mat.SetColor("_Color", c);

                SetMaterialTransparent(mat);
            }
        }
    }

    static void SetMaterialTransparent(Material mat)
    {
        if (mat.HasProperty("_Surface"))
        {
            mat.SetFloat("_Surface", 1f); // 1 = Transparent in URP
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_SURFACE_TYPE_OPAQUE");
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = new Color(0.8f, 0.9f, 1f, 0.15f);
        UnityEditor.Handles.DrawWireDisc(transform.position + Vector3.up * minHeight, Vector3.up, spawnRadius);
        UnityEditor.Handles.DrawWireDisc(transform.position + Vector3.up * maxHeight, Vector3.up, spawnRadius);

        Gizmos.color = new Color(0.8f, 0.9f, 1f, 0.1f);
        Gizmos.DrawLine(
            transform.position + Vector3.up * minHeight + Vector3.right * spawnRadius,
            transform.position + Vector3.up * maxHeight + Vector3.right * spawnRadius);
        Gizmos.DrawLine(
            transform.position + Vector3.up * minHeight - Vector3.right * spawnRadius,
            transform.position + Vector3.up * maxHeight - Vector3.right * spawnRadius);

        Gizmos.color = new Color(0.6f, 0.8f, 1f, 0.5f);
        Vector3 windDir = windDirection.normalized;
        Vector3 center = transform.position + Vector3.up * ((minHeight + maxHeight) / 2f);
        Gizmos.DrawRay(center, windDir * 8f);
        Gizmos.DrawRay(center + windDir * 8f, Quaternion.Euler(0, 150, 0) * windDir * 2f);
        Gizmos.DrawRay(center + windDir * 8f, Quaternion.Euler(0, -150, 0) * windDir * 2f);

        var style = new GUIStyle { fontSize = 11, fontStyle = FontStyle.Bold };
        style.normal.textColor = new Color(0.7f, 0.85f, 1f);
        UnityEditor.Handles.Label(center + Vector3.up * 2f,
            $"CLOUDS  max:{maxClouds}  H:{minHeight}-{maxHeight}  Wind:{windDirection}", style);
    }
#endif
}
