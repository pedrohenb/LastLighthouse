using UnityEngine;

[RequireComponent(typeof(Damageable))]
public class Wall : MonoBehaviour
{
    [Header("Stats")]
    [SerializeField] float maxHP = 100f;

    Damageable damageable;
    Renderer rend;
    Color baseColor;

    void Start()
    {
        damageable = GetComponent<Damageable>();
        damageable.Init(maxHP);

        rend = GetComponentInChildren<Renderer>();
        if (rend != null)
            baseColor = rend.material.color;

        damageable.OnDamaged += _ => UpdateVisual();
        damageable.OnHealed += _ => UpdateVisual();
        damageable.OnDied += OnDestroyed;
    }

    void UpdateVisual()
    {
        if (rend == null || damageable == null) return;
        float ratio = damageable.HPRatio;
        rend.material.color = Color.Lerp(Color.red, baseColor, ratio);
    }

    void OnDestroyed()
    {
        gameObject.SetActive(false);
    }

    public void Rebuild(float hp)
    {
        gameObject.SetActive(true);
        if (damageable != null) damageable.Init(hp);
        if (rend != null) rend.material.color = baseColor;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 0.6f, 0.9f, 0.4f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(1f, 1f, 1f));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.6f, 0.9f, 0.6f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(1.1f, 1.1f, 1.1f));

        var style = new GUIStyle();
        style.normal.textColor = new Color(0.5f, 0.7f, 1f);
        style.fontSize = 10;
        style.fontStyle = FontStyle.Bold;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.8f, $"WALL  HP:{maxHP}", style);
    }
#endif
}
