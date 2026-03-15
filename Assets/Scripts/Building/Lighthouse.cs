using UnityEngine;

[RequireComponent(typeof(Damageable))]
public class Lighthouse : MonoBehaviour
{
    public static Lighthouse Instance { get; private set; }

    [Header("Stats")]
    [SerializeField] float maxHP = 200f;

    [Header("Beam")]
    [SerializeField] BeamData beamData;

    [Header("Beam Layer")]
    [Tooltip("Layer index used for lighthouse meshes so the beam light ignores them. Default 31 (unused).")]
    [SerializeField] int beamIgnoreLayer = 31;

    Damageable damageable;

    public Damageable Health => damageable;
    public int BeamIgnoreLayer => beamIgnoreLayer;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        damageable = GetComponent<Damageable>();
        damageable.Init(maxHP);
        damageable.OnDied += OnLighthouseDestroyed;

        AssignLighthouseMeshesToLayer();

        LighthouseBeam beam;
        if (GetComponentInChildren<LighthouseBeam>() == null)
        {
            float pivotY = beamData != null ? beamData.beamPivotY : 3.5f;
            var beamPivot = new GameObject("BeamPivot");
            beamPivot.transform.SetParent(transform);
            beamPivot.transform.localPosition = new Vector3(0, pivotY, 0);
            beam = beamPivot.AddComponent<LighthouseBeam>();
            if (beamData != null) beam.SetData(beamData);
        }
        else
        {
            beam = GetComponentInChildren<LighthouseBeam>();
            if (beamData != null && beam != null) beam.SetData(beamData);
        }

        if (beam != null) beam.SetBeamIgnoreLayer(beamIgnoreLayer);
    }

    void AssignLighthouseMeshesToLayer()
    {
        foreach (var rend in GetComponentsInChildren<Renderer>())
        {
            if (rend.GetComponent<LighthouseBeam>() != null) continue;
            if (rend.GetComponentInParent<LighthouseBeam>() != null) continue;
            rend.gameObject.layer = beamIgnoreLayer;
        }
    }

    void OnDestroy()
    {
        if (damageable != null) damageable.OnDied -= OnLighthouseDestroyed;
    }

    void OnLighthouseDestroyed()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.TriggerGameOver();
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        UnityEditor.Handles.color = new Color(1f, 0.85f, 0.3f, 0.3f);
        UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.up, 0.6f);
        UnityEditor.Handles.color = new Color(1f, 0.85f, 0.3f, 0.6f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, 0.6f);

        float pivotY = beamData != null ? beamData.beamPivotY : 3.5f;
        Gizmos.color = new Color(1f, 0.9f, 0.4f, 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * pivotY);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * pivotY, 0.3f);
    }

    void OnDrawGizmosSelected()
    {
        float pivotY = beamData != null ? beamData.beamPivotY : 3.5f;
        var style = new GUIStyle();
        style.normal.textColor = new Color(1f, 0.9f, 0.4f);
        style.fontSize = 12;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        UnityEditor.Handles.Label(transform.position + Vector3.up * (pivotY + 1.5f),
            $"LIGHTHOUSE  HP:{maxHP}  BeamY:{pivotY}", style);

        var beam = GetComponentInChildren<LighthouseBeam>();
        if (beam != null)
        {
            UnityEditor.Handles.color = new Color(1f, 0.9f, 0.3f, 0.15f);
            UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, beam.BeamRange);
        }
    }
#endif
}
