using UnityEngine;

public class BeaconTower : MonoBehaviour
{
    [SerializeField] float lightRadius = 6f;
    [SerializeField] float oilPerSecond = 0.05f;
    [SerializeField] float illuminateInterval = 0.25f;
    [SerializeField] Color beaconColor = new(1f, 0.85f, 0.5f);

    Light beaconLight;
    float illuminateTimer;
    bool active;

    void Start()
    {
        CreateLight();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        bool isNight = gm != null && (gm.CurrentState == GameState.Night || gm.CurrentState == GameState.Dusk);

        if (isNight)
        {
            var rm = ResourceManager.Instance;
            if (rm != null && rm.Oil > 0)
            {
                rm.Spend(0, 0);
                float oilNeeded = oilPerSecond * Time.deltaTime;
                if (rm.Get(ResourceType.Oil) >= 1)
                {
                    if (!active) active = true;
                    ConsumeOilFractional(oilNeeded);
                    IlluminateNearbyEnemies();
                }
                else
                {
                    active = false;
                }
            }
            else
            {
                active = false;
            }
        }
        else
        {
            active = false;
        }

        if (beaconLight != null)
            beaconLight.enabled = active;
    }

    float oilAccumulator;

    void ConsumeOilFractional(float amount)
    {
        oilAccumulator += amount;
        if (oilAccumulator >= 1f)
        {
            int whole = Mathf.FloorToInt(oilAccumulator);
            oilAccumulator -= whole;
            var rm = ResourceManager.Instance;
            if (rm != null) rm.Spend(0, whole);
        }
    }

    void IlluminateNearbyEnemies()
    {
        illuminateTimer -= Time.deltaTime;
        if (illuminateTimer > 0f) return;
        illuminateTimer = illuminateInterval;

        Collider[] hits = Physics.OverlapSphere(transform.position, lightRadius);
        foreach (var col in hits)
        {
            var enemy = col.GetComponent<EnemyBase>();
            if (enemy != null && enemy.IsAlive)
                enemy.ApplyBeamEffect(1f, 0f);
        }
    }

    void CreateLight()
    {
        var lightObj = new GameObject("BeaconLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = Vector3.up * 2f;
        beaconLight = lightObj.AddComponent<Light>();
        beaconLight.type = LightType.Point;
        beaconLight.color = beaconColor;
        beaconLight.intensity = 3f;
        beaconLight.range = lightRadius * 1.5f;
        beaconLight.shadows = LightShadows.Soft;
        beaconLight.enabled = false;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.color = new Color(1f, 0.85f, 0.3f, 0.2f);
        UnityEditor.Handles.DrawWireDisc(transform.position, Vector3.up, lightRadius);
        UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.up, 0.3f);

        var style = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold };
        style.normal.textColor = new Color(1f, 0.9f, 0.4f);
        UnityEditor.Handles.Label(transform.position + Vector3.up * 2.5f,
            $"BEACON  R:{lightRadius}  Oil/s:{oilPerSecond}", style);
    }
#endif
}
