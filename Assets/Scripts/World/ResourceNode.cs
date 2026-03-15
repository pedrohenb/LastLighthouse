using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    [SerializeField] ResourceType resourceType = ResourceType.Wood;
    [SerializeField] int amount = 5;
    [SerializeField] float collectRadius = 2f;

    bool depleted;

    void Awake()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Update()
    {
        if (depleted) return;

        var player = PlayerController.Instance;
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        if (dist > collectRadius) return;

        Collect();
    }

    void Collect()
    {
        var rm = ResourceManager.Instance;
        if (rm == null) return;

        rm.Add(resourceType, amount);
        depleted = true;
        gameObject.SetActive(false);
    }

    public void Init(ResourceType type, int amt)
    {
        resourceType = type;
        amount = amt;
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Color c = resourceType == ResourceType.Wood
            ? new Color(0.6f, 0.4f, 0.1f, 0.4f)
            : resourceType == ResourceType.Oil
                ? new Color(0.2f, 0.2f, 0.2f, 0.5f)
                : new Color(0.8f, 0.7f, 0.1f, 0.4f);

        Gizmos.color = c;
        Gizmos.DrawWireSphere(transform.position, 0.4f);

        string icon = resourceType switch
        {
            ResourceType.Wood => "W",
            ResourceType.Oil => "O",
            _ => "R"
        };
        var style = new GUIStyle();
        style.normal.textColor = c;
        style.fontSize = 10;
        style.fontStyle = FontStyle.Bold;
        style.alignment = TextAnchor.MiddleCenter;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 0.8f,
            $"{icon} x{amount}", style);
    }

    void OnDrawGizmosSelected()
    {
        Color c = resourceType == ResourceType.Wood
            ? new Color(0.6f, 0.4f, 0.1f, 0.3f)
            : resourceType == ResourceType.Oil
                ? new Color(0.2f, 0.2f, 0.2f, 0.4f)
                : new Color(0.8f, 0.7f, 0.1f, 0.3f);

        UnityEditor.Handles.color = c;
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, collectRadius);

        var style = new GUIStyle();
        style.normal.textColor = c;
        style.fontSize = 11;
        style.fontStyle = FontStyle.Bold;
        UnityEditor.Handles.Label(transform.position + Vector3.up * 1.3f,
            $"{resourceType}  x{amount}  R:{collectRadius}", style);
    }
#endif
}
