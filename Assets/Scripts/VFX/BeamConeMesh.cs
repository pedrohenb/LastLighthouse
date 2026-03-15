using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BeamConeMesh : MonoBehaviour
{
    [Header("Cone Shape")]
    [SerializeField] int segments = 24;
    [SerializeField] float length = 14f;
    [SerializeField] float angle = 35f;

    [Header("Visuals")]
    [SerializeField] Color baseColor = new(1f, 0.9f, 0.5f, 0.08f);
    [SerializeField] Color tipColor = new(1f, 0.85f, 0.3f, 0.0f);

    MeshFilter meshFilter;
    MeshRenderer meshRenderer;
    Mesh mesh;
    Material mat;

    public void Configure(float beamLength, float beamAngle, int segs = 24)
    {
        length = beamLength;
        angle = beamAngle;
        segments = segs;
    }

    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        mat = new Material(Shader.Find("Sprites/Default"));
        mat.SetFloat("_Mode", 1);
        mat.renderQueue = 3100;
        meshRenderer.material = mat;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        RebuildMesh();
    }

    void RebuildMesh()
    {
        if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();

        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "BeamCone";
        }
        mesh.Clear();

        float halfAngle = angle * 0.5f * Mathf.Deg2Rad;
        float endRadius = Mathf.Tan(halfAngle) * length;

        int vertCount = segments + 2;
        var verts = new Vector3[vertCount];
        var colors = new Color[vertCount];
        var tris = new int[segments * 3];

        // Apex at local origin
        verts[0] = Vector3.zero;
        colors[0] = baseColor;

        // Ring at the end of the cone
        for (int i = 0; i < segments; i++)
        {
            float t = (float)i / segments * Mathf.PI * 2f;
            float x = Mathf.Cos(t) * endRadius;
            float y = Mathf.Sin(t) * endRadius;
            verts[i + 1] = new Vector3(x, y, length);
            colors[i + 1] = tipColor;
        }
        verts[segments + 1] = verts[1];
        colors[segments + 1] = tipColor;

        for (int i = 0; i < segments; i++)
        {
            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 1;
            tris[i * 3 + 2] = i + 2;
        }
        tris[(segments - 1) * 3 + 2] = 1;

        mesh.vertices = verts;
        mesh.colors = colors;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshFilter.mesh = mesh;
    }

    void LateUpdate()
    {
        if (mat == null) return;

        float pulse = 0.85f + Mathf.Sin(Time.time * 2f) * 0.15f;
        Color c = baseColor;
        c.a *= pulse;
        mat.color = c;
    }
}
