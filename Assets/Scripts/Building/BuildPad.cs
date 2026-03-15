using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class BuildPad : MonoBehaviour
{
    [Header("Marker Visuals")]
    [SerializeField] Color availableColor = new(0.2f, 0.9f, 0.4f, 0.4f);
    [SerializeField] Color occupiedColor = new(0.5f, 0.5f, 0.5f, 0.15f);
    [SerializeField] Color highlightColor = new(1f, 0.9f, 0.3f, 0.6f);
    [SerializeField] float markerSize = 1.2f;

    public bool IsOccupied { get; private set; }
    GameObject occupant;
    GameObject markerRoot;
    Renderer markerRend;
    Renderer borderRend;
    Transform iconTransform;
    Light markerLight;

    void Awake()
    {
        var col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        CreateMarker();
    }

    void Start()
    {
        if (BuildingPlacer.Instance != null)
            BuildingPlacer.Instance.RegisterPad(this);
    }

    void OnDestroy()
    {
        if (BuildingPlacer.Instance != null)
            BuildingPlacer.Instance.UnregisterPad(this);
    }

    void Update()
    {
        UpdateMarkerVisual();
    }

    public void SetOccupied(GameObject building)
    {
        IsOccupied = true;
        occupant = building;
        building.transform.SetParent(transform);
    }

    public void Clear()
    {
        IsOccupied = false;
        occupant = null;
    }

    void CreateMarker()
    {
        markerRoot = new GameObject("BuildMarker");
        markerRoot.transform.SetParent(transform, false);
        markerRoot.transform.localPosition = Vector3.up * 0.05f;

        // Hex-shaped ground marker using a cylinder (6 sides looks hex-like)
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "MarkerDisc";
        disc.transform.SetParent(markerRoot.transform, false);
        disc.transform.localScale = new Vector3(markerSize, 0.02f, markerSize);
        Destroy(disc.GetComponent<Collider>());
        markerRend = disc.GetComponent<Renderer>();
        markerRend.material = new Material(Shader.Find("Sprites/Default"));
        markerRend.material.color = availableColor;
        markerRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Border ring
        var border = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        border.name = "MarkerBorder";
        border.transform.SetParent(markerRoot.transform, false);
        border.transform.localPosition = Vector3.up * 0.01f;
        border.transform.localScale = new Vector3(markerSize * 1.15f, 0.015f, markerSize * 1.15f);
        Destroy(border.GetComponent<Collider>());
        borderRend = border.GetComponent<Renderer>();
        borderRend.material = new Material(Shader.Find("Sprites/Default"));
        borderRend.material.color = availableColor;
        borderRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Small "+" icon in the center
        var hBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hBar.name = "PlusH";
        hBar.transform.SetParent(markerRoot.transform, false);
        hBar.transform.localPosition = Vector3.up * 0.04f;
        hBar.transform.localScale = new Vector3(0.4f, 0.03f, 0.08f);
        Destroy(hBar.GetComponent<Collider>());
        var hRend = hBar.GetComponent<Renderer>();
        hRend.material = new Material(Shader.Find("Sprites/Default"));
        hRend.material.color = new Color(1f, 1f, 1f, 0.7f);
        hRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var vBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        vBar.name = "PlusV";
        vBar.transform.SetParent(markerRoot.transform, false);
        vBar.transform.localPosition = Vector3.up * 0.04f;
        vBar.transform.localScale = new Vector3(0.08f, 0.03f, 0.4f);
        Destroy(vBar.GetComponent<Collider>());
        var vRend = vBar.GetComponent<Renderer>();
        vRend.material = new Material(Shader.Find("Sprites/Default"));
        vRend.material.color = new Color(1f, 1f, 1f, 0.7f);
        vRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        iconTransform = hBar.transform.parent;

        // Subtle point light so they're visible at night
        var lightObj = new GameObject("MarkerLight");
        lightObj.transform.SetParent(markerRoot.transform, false);
        lightObj.transform.localPosition = Vector3.up * 0.5f;
        markerLight = lightObj.AddComponent<Light>();
        markerLight.type = LightType.Point;
        markerLight.color = new Color(0.3f, 1f, 0.5f);
        markerLight.intensity = 0.5f;
        markerLight.range = 2f;
    }

    void UpdateMarkerVisual()
    {
        if (markerRoot == null) return;

        bool isDay = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Day;
        bool isHighlighted = !IsOccupied && IsPlayerNearby();

        markerRoot.SetActive(!IsOccupied);

        if (IsOccupied) return;

        Color targetColor = isHighlighted ? highlightColor : availableColor;

        if (isHighlighted)
        {
            float pulse = 0.8f + Mathf.Sin(Time.time * 4f) * 0.2f;
            targetColor.a *= pulse;
        }

        if (!isDay)
            targetColor.a *= 0.3f;

        if (markerRend != null)
            markerRend.material.color = targetColor;

        Color borderColor = targetColor;
        borderColor.a = Mathf.Min(borderColor.a + 0.15f, 1f);
        if (borderRend != null)
            borderRend.material.color = borderColor;

        if (markerLight != null)
        {
            markerLight.enabled = !IsOccupied;
            markerLight.intensity = isHighlighted ? 1.2f : 0.4f;
            markerLight.color = isHighlighted ? new Color(1f, 0.9f, 0.3f) : new Color(0.3f, 1f, 0.5f);
        }
    }

    bool IsPlayerNearby()
    {
        var pc = PlayerController.Instance;
        if (pc == null) return false;
        return Vector3.Distance(pc.transform.position, transform.position) < 4f;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Color c = IsOccupied ? new Color(0.5f, 0.5f, 0.5f, 0.3f) : new Color(0.2f, 0.9f, 0.4f, 0.4f);
        Gizmos.color = c;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.1f, new Vector3(markerSize, 0.05f, markerSize));

        if (!IsOccupied)
        {
            UnityEditor.Handles.color = c;
            UnityEditor.Handles.DrawWireDisc(transform.position + Vector3.up * 0.05f, Vector3.up, markerSize * 0.55f);

            var style = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(0.3f, 1f, 0.5f);
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f, "BUILD PAD", style);
        }
    }
#endif
}
