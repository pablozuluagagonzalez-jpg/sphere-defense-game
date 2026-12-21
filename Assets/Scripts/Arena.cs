using UnityEngine;

/// <summary>
/// Diamond (rhombus) shaped arena centred on the world origin, long axis along Z.
///   North tip (+Z): where enemies spawn.
///   South tip (-Z): the narrow end where the hole sits.
/// Corners: (0, 0, ±HalfLength) and (±HalfWidth, 0, 0).
/// </summary>
public class Arena
{
    public float HalfWidth { get; }
    public float HalfLength { get; }
    public float HoleRadius { get; }
    public Vector3 HoleCenter { get; }
    public Vector3 NorthTip => new Vector3(0f, 0f, HalfLength);
    public Vector3 SouthTip => new Vector3(0f, 0f, -HalfLength);

    readonly float edgeScale; // converts "normalised" diamond units into world distance

    /// <param name="holeEdgeClearance">Distance from the hole centre to the side walls.
    /// The hole is pushed as far into the south tip as this allows.</param>
    public Arena(float halfWidth, float halfLength, float holeRadius, float holeEdgeClearance)
    {
        HalfWidth = halfWidth;
        HalfLength = halfLength;
        HoleRadius = holeRadius;
        edgeScale = Mathf.Sqrt(1f / (halfWidth * halfWidth) + 1f / (halfLength * halfLength));

        float n = Mathf.Clamp01(1f - holeEdgeClearance * edgeScale);
        HoleCenter = new Vector3(0f, 0f, -n * halfLength);
    }

    /// <summary>0 at the centre, 1 on the edge, above 1 outside.</summary>
    public float Norm(Vector3 p) => Mathf.Abs(p.x) / HalfWidth + Mathf.Abs(p.z) / HalfLength;

    /// <summary>World distance from p to the nearest wall. Positive inside, negative outside.</summary>
    public float DistanceToEdge(Vector3 p) => (1f - Norm(p)) / edgeScale;

    public bool IsInside(Vector3 p, float extra = 0f) => DistanceToEdge(p) > -extra;

    /// <summary>Pushes p back inside so it stays at least `margin` away from every wall.</summary>
    public Vector3 ClampInside(Vector3 p, float margin)
    {
        // A few passes handle the sharp tips, where two walls meet.
        for (int i = 0; i < 3; i++)
        {
            float excess = margin - DistanceToEdge(p);
            if (excess <= 0f) break;
            Vector3 inward = new Vector3(-Mathf.Sign(p.x) / HalfWidth, 0f, -Mathf.Sign(p.z) / HalfLength).normalized;
            p += inward * excess;
        }
        return p;
    }

    /// <summary>
    /// Random point along one of the two far (north) walls, the ones opposite the hole.
    /// Each wall runs from the north tip (0) to the side corner at the middle of the stage (1).
    /// </summary>
    public Vector3 RandomFarEdgePoint(float rangeStart, float rangeEnd, float margin)
    {
        float t = Random.Range(rangeStart, rangeEnd);
        Vector3 corner = new Vector3(Random.value < 0.5f ? -HalfWidth : HalfWidth, 0f, 0f);
        Vector3 onWall = Vector3.Lerp(NorthTip, corner, t);
        return ClampInside(onWall, margin + 0.1f);
    }
}
