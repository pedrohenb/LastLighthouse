using UnityEngine;
using System.Collections.Generic;

public class OceanWaveAnimator : MonoBehaviour
{
    [Header("Tile Detection")]
    [Tooltip("Parent transform containing the hex grid tiles. Scans children recursively.")]
    [SerializeField] Transform gridParent;
    [Tooltip("Keywords in tile names that count as water")]
    [SerializeField] string[] waterKeywords = { "water" };
    [Tooltip("Keywords in tile names that count as coast (wave dampening zone)")]
    [SerializeField] string[] coastKeywords = { "coast" };

    [Header("Wave Shape")]
    [SerializeField] float amplitude = 0.3f;
    [SerializeField] float wavelength = 8f;
    [SerializeField] float speed = 1.5f;
    [SerializeField] Vector2 waveDirection = new(1f, 0f);

    [Header("Coast Dampening")]
    [Tooltip("Tiles closer than this to coast have reduced amplitude")]
    [SerializeField] float dampenDistance = 12f;
    [Tooltip("Minimum amplitude multiplier at the coast edge (0 = fully flat)")]
    [SerializeField, Range(0f, 1f)] float coastMinAmplitude = 0.05f;

    [Header("Detail")]
    [Tooltip("Secondary wave for more organic feel")]
    [SerializeField] float secondaryAmplitude = 0.1f;
    [SerializeField] float secondaryWavelength = 4f;
    [SerializeField] float secondarySpeed = 2.2f;
    [SerializeField] Vector2 secondaryDirection = new(0.3f, 1f);

    [Header("Tilt")]
    [Tooltip("Slight rotation to sell the wave surface")]
    [SerializeField] float tiltAngle = 2f;

    [Header("Per-Tile Randomness")]
    [SerializeField] float phaseRandomness = 1f;

    struct WaveTile
    {
        public Transform transform;
        public Vector3 basePosition;
        public Quaternion baseRotation;
        public float coastFactor; // 0 = at coast, 1 = open water
        public float phaseOffset;
    }

    List<WaveTile> waveTiles = new();
    List<Vector3> coastPositions = new();
    bool initialized;

    void Start()
    {
        Initialize();
    }

    void Initialize()
    {
        waveTiles.Clear();
        coastPositions.Clear();

        Transform root = gridParent != null ? gridParent : transform;
        var allTiles = new List<Transform>();
        CollectChildren(root, allTiles);

        var waterTransforms = new List<Transform>();

        foreach (var t in allTiles)
        {
            string lower = t.name.ToLower();

            bool isWater = false;
            foreach (var kw in waterKeywords)
            {
                if (lower.Contains(kw.ToLower()))
                {
                    isWater = true;
                    break;
                }
            }

            // Coast tiles that also contain "water" are treated as coast, not open water
            bool isCoast = false;
            foreach (var kw in coastKeywords)
            {
                if (lower.Contains(kw.ToLower()))
                {
                    isCoast = true;
                    break;
                }
            }

            if (isCoast)
            {
                coastPositions.Add(t.position);
                // Coast tiles also get a subtle wave
                waterTransforms.Add(t);
            }
            else if (isWater)
            {
                waterTransforms.Add(t);
            }
        }

        foreach (var t in waterTransforms)
        {
            float coastDist = GetMinCoastDistance(t.position);
            string lower = t.name.ToLower();
            bool isCoastTile = false;
            foreach (var kw in coastKeywords)
            {
                if (lower.Contains(kw.ToLower())) { isCoastTile = true; break; }
            }

            float coastFactor;
            if (isCoastTile)
                coastFactor = coastMinAmplitude;
            else if (coastPositions.Count == 0)
                coastFactor = 1f;
            else
                coastFactor = Mathf.Lerp(coastMinAmplitude, 1f,
                    Mathf.Clamp01(coastDist / dampenDistance));

            waveTiles.Add(new WaveTile
            {
                transform = t,
                basePosition = t.position,
                baseRotation = t.rotation,
                coastFactor = coastFactor,
                phaseOffset = Random.Range(0f, phaseRandomness * Mathf.PI * 2f)
            });
        }

        initialized = true;
    }

    void Update()
    {
        if (!initialized) return;

        float time = Time.time;
        Vector2 dir1 = waveDirection.normalized;
        Vector2 dir2 = secondaryDirection.normalized;
        float k1 = 2f * Mathf.PI / Mathf.Max(wavelength, 0.1f);
        float k2 = 2f * Mathf.PI / Mathf.Max(secondaryWavelength, 0.1f);

        for (int i = 0; i < waveTiles.Count; i++)
        {
            var tile = waveTiles[i];
            if (tile.transform == null) continue;

            Vector3 basePos = tile.basePosition;
            float projectedDist1 = basePos.x * dir1.x + basePos.z * dir1.y;
            float projectedDist2 = basePos.x * dir2.x + basePos.z * dir2.y;

            float wave1 = Mathf.Sin(projectedDist1 * k1 - time * speed + tile.phaseOffset) * amplitude;
            float wave2 = Mathf.Sin(projectedDist2 * k2 - time * secondarySpeed + tile.phaseOffset * 0.7f) * secondaryAmplitude;

            float totalWave = (wave1 + wave2) * tile.coastFactor;

            tile.transform.position = new Vector3(basePos.x, basePos.y + totalWave, basePos.z);

            if (tiltAngle > 0f)
            {
                float dx = Mathf.Cos(projectedDist1 * k1 - time * speed + tile.phaseOffset) * k1 * amplitude;
                float tilt = dx * tiltAngle * tile.coastFactor;
                Vector3 tiltAxis = new(-dir1.y, 0f, dir1.x);
                tile.transform.rotation = tile.baseRotation * Quaternion.AngleAxis(tilt, tiltAxis);
            }
        }
    }

    float GetMinCoastDistance(Vector3 pos)
    {
        float minDist = float.MaxValue;
        foreach (var cp in coastPositions)
        {
            float dx = pos.x - cp.x;
            float dz = pos.z - cp.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < minDist) minDist = dist;
        }
        return minDist;
    }

    static void CollectChildren(Transform root, List<Transform> result)
    {
        foreach (Transform child in root)
        {
            if (child.GetComponent<Renderer>() != null || child.GetComponentInChildren<Renderer>() != null)
                result.Add(child);

            if (child.childCount > 0 && child.GetComponent<Renderer>() == null)
                CollectChildren(child, result);
        }
    }

    public void Reinitialize()
    {
        foreach (var tile in waveTiles)
        {
            if (tile.transform != null)
            {
                tile.transform.position = tile.basePosition;
                tile.transform.rotation = tile.baseRotation;
            }
        }
        Initialize();
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || !initialized) return;

        var style = new GUIStyle { fontSize = 10, fontStyle = FontStyle.Bold };
        style.normal.textColor = new Color(0.3f, 0.6f, 1f);

        foreach (var tile in waveTiles)
        {
            if (tile.transform == null) continue;

            float size = Mathf.Lerp(0.05f, 0.3f, tile.coastFactor);
            Gizmos.color = Color.Lerp(
                new Color(0.2f, 0.5f, 0.8f, 0.3f),
                new Color(0.1f, 0.3f, 1f, 0.6f),
                tile.coastFactor);
            Gizmos.DrawWireSphere(tile.transform.position, size);
        }

        Gizmos.color = new Color(0.9f, 0.7f, 0.3f, 0.5f);
        foreach (var cp in coastPositions)
            Gizmos.DrawWireSphere(cp, 0.4f);

        Vector3 center = transform.position + Vector3.up * 5f;
        Vector3 windDir = new Vector3(waveDirection.x, 0, waveDirection.y).normalized;
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.7f);
        Gizmos.DrawRay(center, windDir * 6f);

        UnityEditor.Handles.Label(center + Vector3.up,
            $"WAVES  A:{amplitude}  L:{wavelength}  S:{speed}\nTiles: {waveTiles.Count}  Coast refs: {coastPositions.Count}",
            style);
    }
#endif
}
