using System;
using System.Collections.Generic;
using UnityEngine;

/// Small round things made in code: hooks, spoons, insects and worms.
public static class Tube
{
    /// Round along a path, `radius` metres at 0..1 of the way, closed at both ends.
    public static Mesh Along(IReadOnlyList<Vector3> path, Func<float, float> radius, int sides = 8, float flat = 1)
    {
        int n = path.Count;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        var turn = Quaternion.LookRotation(path[1] - path[0], Mathf.Abs((path[1] - path[0]).normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
        for (int i = 0; i < n; i++)
        {
            var way = path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)];
            turn = Quaternion.FromToRotation(turn * Vector3.forward, way) * turn;
            float r = radius(i / (n - 1f));
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2 / sides;
                verts.Add(path[i] + turn * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * flat));
                if (i == n - 1) continue;
                int p = i * sides + s, q = i * sides + (s + 1) % sides;
                tris.AddRange(new[] { p, q, p + sides, q, q + sides, p + sides });
            }
        }
        for (int end = 0; end < 2; end++)
        {
            int ring = end * (n - 1) * sides, first = verts.Count;
            for (int s = 0; s < sides; s++) verts.Add(verts[ring + s]); // its own corners, for a sharp edge
            verts.Add(path[end * (n - 1)]);
            for (int s = 0; s < sides; s++)
            {
                int p = first + s, q = first + (s + 1) % sides;
                tris.AddRange(end == 1 ? new[] { p, q, first + sides } : new[] { q, p, first + sides });
            }
        }
        var mesh = new Mesh { name = "Tube", vertices = verts.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// Radius of the carved minnow along its 68 mm, nose first.
    public static float Carved(float t) => 0.0062f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(t), 0.75f))), 0.6f);

    /// A bent hook, eye at the origin, shank along -z, point up. `size` is the length of the shank.
    public static Mesh Hook(float size)
    {
        var path = new List<Vector3>();
        for (int i = 0; i <= 4; i++) path.Add(new Vector3(0, 0, -size * i / 4));
        for (int i = 1; i <= 8; i++) { float a = i / 8f * Mathf.PI; path.Add(new Vector3(0, size * 0.28f * (1 - Mathf.Cos(a)), -size - size * 0.28f * Mathf.Sin(a))); }
        path.Add(new Vector3(0, size * 0.56f, -size * 0.72f));
        return Along(path, t => size * (t > 0.93f ? 0.008f : 0.035f), 6);
    }

    /// The bowl of a spoon lure: a leaf of metal along z, hollow on one side.
    public static Mesh Spoon(float length)
    {
        const int along = 14, across = 8;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int side = 0; side < 2; side++)
            for (int i = 0; i <= along; i++)
                for (int k = 0; k <= across; k++)
                {
                    float t = i / (float)along, x = k / (float)across * 2 - 1;
                    float wide = 0.17f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 1.35f) * 0.97f + 0.03f), 0.7f) + 0.012f;
                    float bowl = (x * x - 1) * 0.07f * Mathf.Sin(Mathf.PI * t) + 0.05f * Mathf.Sin(t * Mathf.PI * 2);
                    verts.Add(new Vector3(x * wide, bowl + side * 0.012f, 0.5f - t) * length);
                    if (i == along || k == across) continue;
                    int p = side * (along + 1) * (across + 1) + i * (across + 1) + k, q = p + across + 1;
                    tris.AddRange(side == 1 ? new[] { p, p + 1, q, p + 1, q + 1, q } : new[] { p, q, p + 1, p + 1, q, q + 1 });
                }
        var mesh = new Mesh { name = "Spoon", vertices = verts.ToArray(), triangles = tris.ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
