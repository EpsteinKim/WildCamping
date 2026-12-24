using UnityEngine;

/// A place on the rock that a hand, a foot or a piton can use.
public struct Hold
{
    public Vector3 Point, Normal; // Normal is that of the patch the pads rest on
    public Vector3 Out;           // level direction away from the wall
    public float Quality;         // 0 is bare wall, 1 is a deep edge
    public bool Found => Quality > 0;
}

public enum HoldUse { Hand, Foot, Piton }

/// Reads holds from the collision shape of whatever rock is there; nothing is placed by hand.
public static class Holds
{
    const int Most = 27;
    static readonly Vector3[,] points = new Vector3[Most, Most], normals = new Vector3[Most, Most];
    static readonly float[,] heights = new float[Most, Most];
    static readonly bool[,] hits = new bool[Most, Most];

    /// The best hold within `radius` of a point on the wall, preferring near ones.
    public static Hold Best(Vector3 centre, Vector3 outward, HoldUse use, float radius)
    {
        outward = Flat(outward, Vector3.back);
        int n = use == HoldUse.Foot ? 25 : 27, mid = n / 2;
        float cell = radius / (mid - 4);
        // Looking down at the wall at an angle shows both treads and faces. Cracks are looked at straight on.
        var view = use == HoldUse.Piton ? outward : (outward + Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, outward), up = Vector3.Cross(view, right);
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                var from = centre + right * ((i - mid) * cell) + up * ((j - mid) * cell) + view * 0.3f;
                if (!(hits[i, j] = Physics.Raycast(from, -view, out var hit, 0.7f, ~0, QueryTriggerInteraction.Ignore))) continue;
                points[i, j] = hit.point;
                normals[i, j] = hit.normal;
                heights[i, j] = 0.3f - hit.distance;
            }

        Hold best = default;
        float top = float.MinValue;
        for (int j = 4; j < n - 4; j++)
            for (int i = 4; i < n - 4; i++)
            {
                if (!hits[i, j]) continue;
                float near = use == HoldUse.Hand ? 0.22f : 0.4f;
                float far = Vector3.Distance(points[i, j], centre) / radius;
                if (far > 1.4f) continue;
                float quality = use == HoldUse.Piton ? Crack(i, j, cell) : Edge(i, j, cell, outward, use == HoldUse.Hand, out _);
                if (quality < (use == HoldUse.Hand ? 0.1f : 0.05f)) continue;
                // Fingers go just behind the lip, not far in on a shelf.
                bool inside = use == HoldUse.Hand && hits[i, j - 3] && normals[i, j - 3].y > 0.6f && Mathf.Abs(heights[i, j - 3] - heights[i, j]) < 0.05f;
                float score = quality - far * near - (inside ? 0.25f : 0);
                if (score <= top) continue;
                // It must be open towards the climber.
                if (Physics.Raycast(points[i, j] + (outward + Vector3.up * 0.4f) * 0.02f, outward + Vector3.up * 0.4f, 0.16f, ~0, QueryTriggerInteraction.Ignore)) continue;
                // The forearm hangs down and out from the hand. Where a knob stands in its way another edge close by is better: the sleeve went in on one side of it and came out on the other.
                if (use == HoldUse.Hand && Physics.Linecast(points[i, j] + outward * 0.28f + Vector3.down * 0.3f, points[i, j] + outward * 0.07f + Vector3.down * 0.05f, ~0, QueryTriggerInteraction.Ignore) && (score -= 0.3f) <= top) continue;
                top = score;
                var normal = normals[i, j];
                if (use != HoldUse.Piton) Edge(i, j, cell, outward, use == HoldUse.Hand, out normal);
                best = new Hold { Point = points[i, j], Normal = normal, Out = outward, Quality = quality };
            }
        return best;
    }

    /// How well the patch around a cell carries a load: which way it faces, how deep it is and how even.
    static float Edge(int x, int y, float cell, Vector3 outward, bool hand, out Vector3 normal)
    {
        // A hand is pulled down and off the wall, a foot pushes down and into it.
        var push = (Vector3.up + outward * (hand ? -0.3f : 0.35f)).normalized;
        normal = Vector3.zero;
        int count = 0;
        for (int j = 0; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (hits[x + i, y + j] && Mathf.Abs(heights[x + i, y + j] - heights[x, y]) < 0.04f) { normal += normals[x + i, y + j]; count++; }
        if (count < 3) return 0;
        float even = normal.magnitude / count;
        normal.Normalize();
        float facing = Mathf.InverseLerp(hand ? 0.3f : 0.25f, hand ? 0.9f : 0.85f, Vector3.Dot(normal, push));
        if (facing <= 0) return 0;
        int deep = 1;
        for (int way = -1; way <= 1; way += 2)
            for (int k = 1; k <= 4 && hits[x, y + k * way] && Vector3.Dot(normals[x, y + k * way], push) > 0.5f
                && Mathf.Abs(heights[x, y + k * way] - heights[x, y + (k - 1) * way]) < 0.05f; k++) deep++;
        float depth = deep * cell * 1.3f; // the view is slanted
        // Rock close on both sides lets fingers or a toe jam.
        bool jam = hits[x - 3, y] && hits[x + 3, y] && Mathf.Min(heights[x - 3, y], heights[x + 3, y]) > heights[x, y] + 0.025f;
        return Mathf.Clamp01(facing * even * Mathf.Lerp(0.35f, 1, depth / (hand ? 0.06f : 0.05f)) + (jam ? 0.15f : 0));
    }

    /// Deep, narrow places hold a piton; on a plain face it barely bites.
    static float Crack(int x, int y, float cell)
    {
        float best = 0;
        for (int wide = 2; wide <= 4; wide++)
            for (int axis = 0; axis < 2; axis++)
            {
                int dx = axis == 0 ? wide : 0, dy = wide - dx;
                if (!hits[x - dx, y - dy] || !hits[x + dx, y + dy]) continue;
                best = Mathf.Max(best, Mathf.Min(heights[x - dx, y - dy], heights[x + dx, y + dy]) - heights[x, y]);
            }
        return Mathf.Clamp01(0.12f + best / 0.03f);
    }

    public static Vector3 Flat(Vector3 v, Vector3 otherwise)
    {
        v.y = 0;
        return v.sqrMagnitude > 1e-4f ? v.normalized : otherwise;
    }
}
