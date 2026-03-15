using UnityEngine;
using UnityEditor;

public enum HexOrientation { PointyTop, FlatTop }

public struct HexMetrics
{
    public float width;
    public float height;
    public HexOrientation orientation;
}

/// <summary>
/// Shared hex math using axial coordinates (q, r).
/// Supports both flat-top and pointy-top orientations.
/// Auto-detects orientation from tile model bounds.
/// </summary>
public static class HexGridHelper
{
    static readonly Vector2Int[] Neighbors =
    {
        new(1, 0), new(-1, 0),
        new(0, 1), new(0, -1),
        new(1, -1), new(-1, 1)
    };

    /// <summary>
    /// Measure the tile and auto-detect orientation from renderer bounds.
    /// </summary>
    public static HexMetrics MeasureTile(GameObject prefab)
    {
        if (prefab == null)
            return new HexMetrics { width = 1f, height = 1f, orientation = HexOrientation.PointyTop };

        var temp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        temp.transform.position = Vector3.zero;
        temp.transform.rotation = Quaternion.identity;
        var renderers = temp.GetComponentsInChildren<Renderer>();
        float w = 1f, h = 1f;
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            w = bounds.size.x;
            h = bounds.size.z;
        }
        Object.DestroyImmediate(temp);

        // Pointy-top: width < height (flat sides left/right, vertices top/bottom)
        // Flat-top:   width > height (flat sides top/bottom, vertices left/right)
        var orient = w >= h ? HexOrientation.FlatTop : HexOrientation.PointyTop;

        return new HexMetrics { width = w, height = h, orientation = orient };
    }

    /// <summary>
    /// Convert axial hex coordinates to world XZ position.
    /// </summary>
    public static Vector3 HexToWorld(int q, int r, HexMetrics m)
    {
        if (m.orientation == HexOrientation.PointyTop)
        {
            // Pointy-top: columns spaced by width, rows by 3/4 height
            float x = m.width * (q + r * 0.5f);
            float z = m.height * 0.75f * r;
            return new Vector3(x, 0f, z);
        }
        else
        {
            // Flat-top: columns spaced by 3/4 width, rows by height
            float x = m.width * 0.75f * q;
            float z = m.height * (r + q * 0.5f);
            return new Vector3(x, 0f, z);
        }
    }

    /// <summary>
    /// Convert world XZ position to the nearest axial hex coordinates.
    /// </summary>
    public static Vector2Int WorldToHex(Vector3 worldPos, HexMetrics m)
    {
        float fq, fr;

        if (m.orientation == HexOrientation.PointyTop)
        {
            fr = worldPos.z / (m.height * 0.75f);
            fq = worldPos.x / m.width - fr * 0.5f;
        }
        else
        {
            fq = worldPos.x / (m.width * 0.75f);
            fr = worldPos.z / m.height - fq * 0.5f;
        }

        return AxialRound(fq, fr);
    }

    /// <summary>
    /// Snap an arbitrary world position to the nearest hex grid center.
    /// </summary>
    public static Vector3 SnapToGrid(Vector3 worldPos, HexMetrics m)
    {
        var hex = WorldToHex(worldPos, m);
        return HexToWorld(hex.x, hex.y, m);
    }

    /// <summary>
    /// Return the 6 neighbor hex coordinates for a given cell.
    /// </summary>
    public static Vector2Int[] GetNeighbors(int q, int r)
    {
        var result = new Vector2Int[6];
        for (int i = 0; i < 6; i++)
            result[i] = new Vector2Int(q + Neighbors[i].x, r + Neighbors[i].y);
        return result;
    }

    /// <summary>
    /// Return the 6 vertices of a hex in world XZ for drawing.
    /// Pointy-top starts at 30 degrees, flat-top at 0.
    /// </summary>
    public static Vector3[] GetHexCorners(Vector3 center, HexMetrics m, float scale = 1f)
    {
        float halfW = m.width * 0.5f * scale;
        float halfH = m.height * 0.5f * scale;
        float startAngle = m.orientation == HexOrientation.PointyTop ? 30f : 0f;

        var corners = new Vector3[6];
        for (int i = 0; i < 6; i++)
        {
            float angleDeg = startAngle + 60f * i;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            // Elliptical scaling to match actual tile proportions
            corners[i] = center + new Vector3(
                Mathf.Cos(angleRad) * halfW,
                0f,
                Mathf.Sin(angleRad) * halfH);
        }
        return corners;
    }

    static Vector2Int AxialRound(float q, float r)
    {
        float s = -q - r;
        int rq = Mathf.RoundToInt(q);
        int rr = Mathf.RoundToInt(r);
        int rs = Mathf.RoundToInt(s);

        float dq = Mathf.Abs(rq - q);
        float dr = Mathf.Abs(rr - r);
        float ds = Mathf.Abs(rs - s);

        if (dq > dr && dq > ds)
            rq = -rr - rs;
        else if (dr > ds)
            rr = -rq - rs;

        return new Vector2Int(rq, rr);
    }
}
