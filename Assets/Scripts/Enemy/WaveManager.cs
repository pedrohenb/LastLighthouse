using UnityEngine;
using System.Collections.Generic;
using Microlight.MicroBar;

[System.Serializable]
public struct WaveEntry
{
    public EnemyType type;
    public int count;
    public float spawnDelay;
}

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("Spawn Setup")]
    [SerializeField] float spawnRadius = 22f;
    [SerializeField] int spawnLanes = 2;
    [SerializeField] float waterLevel = 0f;

    [Header("3D Models (optional)")]
    [SerializeField] ModelLibrary models;

    [Header("HP Bar")]
    [SerializeField] MicroBar hpBarPrefab;
    [SerializeField] float hpBarHeight = 2f;

    [Header("Enemy Profiles")]
    [SerializeField] EnemyStatProfile crawlerProfile;
    [SerializeField] EnemyStatProfile spitterProfile;
    [SerializeField] EnemyStatProfile bruteProfile;
    [SerializeField] EnemyStatProfile wraithProfile;

    readonly List<EnemyBase> activeEnemies = new();
    int waveIndex;
    float spawnTimer;
    int spawnedThisWave;
    int totalThisWave;
    List<WaveEntry> currentWave;
    int currentEntryIndex;
    int spawnedInEntry;

    public int ActiveEnemyCount => activeEnemies.Count;
    public int WaveNumber => waveIndex;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += OnGameStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnGameStateChanged;
    }

    void OnGameStateChanged(GameState prev, GameState next)
    {
        if (next == GameState.Night)
            StartWave();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.CurrentState != GameState.Night) return;
        if (currentWave == null || currentEntryIndex >= currentWave.Count) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnEnemy(currentWave[currentEntryIndex].type);
            spawnedInEntry++;

            if (spawnedInEntry >= currentWave[currentEntryIndex].count)
            {
                currentEntryIndex++;
                spawnedInEntry = 0;
                if (currentEntryIndex < currentWave.Count)
                    spawnTimer = currentWave[currentEntryIndex].spawnDelay;
            }
            else
            {
                spawnTimer = currentWave[currentEntryIndex].spawnDelay;
            }
        }
    }

    void StartWave()
    {
        waveIndex++;
        currentWave = GenerateWave(waveIndex);
        currentEntryIndex = 0;
        spawnedInEntry = 0;
        spawnedThisWave = 0;
        totalThisWave = 0;
        foreach (var e in currentWave) totalThisWave += e.count;
        spawnTimer = 2f;
    }

    List<WaveEntry> GenerateWave(int night)
    {
        var entries = new List<WaveEntry>();

        int crawlers = 2 + night * 2;
        entries.Add(new WaveEntry { type = EnemyType.Crawler, count = crawlers, spawnDelay = 1.2f });

        if (night >= 2)
        {
            int spitters = Mathf.Max(1, night - 1);
            entries.Add(new WaveEntry { type = EnemyType.Spitter, count = spitters, spawnDelay = 2f });
        }

        if (night >= 3)
        {
            int brutes = Mathf.Max(1, (night - 2));
            entries.Add(new WaveEntry { type = EnemyType.Brute, count = brutes, spawnDelay = 3f });
        }

        if (night >= 4)
        {
            entries.Add(new WaveEntry { type = EnemyType.FogWraith, count = 1, spawnDelay = 4f });
        }

        return entries;
    }

    public void SetModelLibrary(ModelLibrary lib) => models = lib;
    public void SetHPBarPrefab(MicroBar prefab) => hpBarPrefab = prefab;

    public void SetProfiles(EnemyStatProfile crawler, EnemyStatProfile spitter,
                            EnemyStatProfile brute, EnemyStatProfile wraith)
    {
        crawlerProfile = crawler;
        spitterProfile = spitter;
        bruteProfile = brute;
        wraithProfile = wraith;
    }

    EnemyStatProfile GetProfile(EnemyType type)
    {
        return type switch
        {
            EnemyType.Crawler => crawlerProfile,
            EnemyType.Spitter => spitterProfile,
            EnemyType.Brute => bruteProfile,
            EnemyType.FogWraith => wraithProfile,
            _ => null
        };
    }

    void SpawnEnemy(EnemyType type)
    {
        int lane = spawnedThisWave % spawnLanes;
        float baseAngle = lane == 0 ? 0f : 180f;
        float jitter = Random.Range(-30f, 30f);
        float angle = (baseAngle + jitter) * Mathf.Deg2Rad;

        Vector3 pos = new(Mathf.Sin(angle) * spawnRadius, 0f, Mathf.Cos(angle) * spawnRadius);
        pos.y = SampleGroundHeight(pos);

        EnemyStatProfile profile = GetProfile(type);

        float hp = profile != null ? profile.maxHP : 30f;
        float speed = profile != null ? profile.moveSpeed : 1.8f;
        float dmg = profile != null ? profile.attackDamage : 4f;
        float atkInt = profile != null ? profile.attackInterval : 1.2f;
        bool wallIgnore = profile != null ? profile.ignoresWalls : false;
        float spit = profile != null ? profile.spitRange : 8f;
        Color color = profile != null ? profile.color : Color.white;
        float scale = profile != null ? profile.scale : 0.5f;

        GameObject go;
        // Priority: profile prefab > ModelLibrary > primitive fallback
        GameObject modelPrefab = (profile != null && profile.prefab != null)
            ? profile.prefab
            : GetModelForType(type);

        if (modelPrefab != null)
        {
            go = Instantiate(modelPrefab);
            go.transform.position = pos;
            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = scale * 0.6f;
            capsule.height = 1.5f;
            capsule.center = new Vector3(0, 0.75f, 0);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.position = pos + Vector3.up * 0.5f;
            go.transform.localScale = new Vector3(scale, 0.8f, scale);
            go.GetComponent<Renderer>().material.color = color;
        }

        go.name = type.ToString();

        var enemy = go.AddComponent<EnemyBase>();
        enemy.Init(type, hp, speed, dmg, atkInt, wallIgnore, spit, waterLevel);

        if (hpBarPrefab != null)
            enemy.SetHPBarPrefab(hpBarPrefab, hpBarHeight);

        activeEnemies.Add(enemy);
        spawnedThisWave++;
    }

    float SampleGroundHeight(Vector3 pos)
    {
        Vector3 origin = new(pos.x, 20f, pos.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y;
        return waterLevel;
    }

    GameObject GetModelForType(EnemyType type)
    {
        if (models == null) return null;
        return type switch
        {
            EnemyType.Crawler => models.crawler,
            EnemyType.Spitter => models.spitter,
            EnemyType.Brute => models.brute,
            EnemyType.FogWraith => models.fogWraith,
            _ => null
        };
    }

    public void NotifyEnemyDied(EnemyBase enemy)
    {
        activeEnemies.Remove(enemy);

        bool doneSpawning = currentWave == null || currentEntryIndex >= currentWave.Count;
        if (doneSpawning && activeEnemies.Count == 0)
        {
            if (DayNightCycle.Instance != null)
                DayNightCycle.Instance.NotifyNightCleared();
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        DrawSpawnGizmos();
    }

    void OnDrawGizmosSelected()
    {
        DrawSpawnGizmos();

        var style = new GUIStyle();
        style.normal.textColor = new Color(1f, 0.3f, 0.3f);
        style.fontSize = 12;
        style.fontStyle = FontStyle.Bold;
        UnityEditor.Handles.Label(Vector3.up * 3f + Vector3.right * (spawnRadius + 1f),
            $"Spawn Radius: {spawnRadius}\nLanes: {spawnLanes}", style);
    }

    void DrawSpawnGizmos()
    {
        Vector3 center = Vector3.zero;

        UnityEditor.Handles.color = new Color(1f, 0.15f, 0.1f, 0.35f);
        UnityEditor.Handles.DrawWireDisc(center, Vector3.up, spawnRadius);
        UnityEditor.Handles.color = new Color(1f, 0.15f, 0.1f, 0.08f);
        UnityEditor.Handles.DrawSolidDisc(center, Vector3.up, spawnRadius);

        Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.8f);
        for (int lane = 0; lane < spawnLanes; lane++)
        {
            float baseAngle = lane == 0 ? 0f : 180f;
            float rad = baseAngle * Mathf.Deg2Rad;
            Vector3 pos = new(Mathf.Sin(rad) * spawnRadius, 0f, Mathf.Cos(rad) * spawnRadius);
            Gizmos.DrawWireSphere(pos, 0.8f);

            UnityEditor.Handles.color = new Color(1f, 0.4f, 0.2f, 0.2f);
            Vector3 dir = (pos - center).normalized;
            Vector3 arcStart = Quaternion.Euler(0, -30, 0) * dir;
            UnityEditor.Handles.DrawSolidArc(center, Vector3.up, arcStart, 60f, spawnRadius);

            Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.6f);
            Vector3 inward = (center - pos).normalized;
            Gizmos.DrawRay(pos, inward * 3f);
            Gizmos.DrawRay(pos + inward * 3f, Quaternion.Euler(0, 30, 0) * -inward * 0.8f);
            Gizmos.DrawRay(pos + inward * 3f, Quaternion.Euler(0, -30, 0) * -inward * 0.8f);

            var style = new GUIStyle();
            style.normal.textColor = new Color(1f, 0.5f, 0.3f);
            style.fontSize = 10;
            style.fontStyle = FontStyle.Bold;
            UnityEditor.Handles.Label(pos + Vector3.up * 1.5f, $"LANE {lane + 1}", style);
        }
    }
#endif
}
