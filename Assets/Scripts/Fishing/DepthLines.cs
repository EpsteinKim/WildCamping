using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Depth lines as one draws them by hand between sounded places: neighbouring places joined into triangles (Delaunay), and along each side the depth taken to change evenly. Knows nothing of the real bed, only what it is given.
public static class DepthLines
{
    /// The triangles between the places. None between places further apart than `most`, for what lies there has not been sounded, nor between points of the shore alone.
    public static List<(Vector2 at, float deep)[]> Sounded(List<(Vector2 at, float deep)> points, float most) => Triangles(points.Select(p => p.at).ToList())
        .Select(f => new[] { points[f.Item1], points[f.Item2], points[f.Item3] })
        .Where(t => t.Any(p => p.deep > 0) && Enumerable.Range(0, 3).All(n => (t[n].at - t[(n + 1) % 3].at).magnitude <= most)).ToList();

    public static bool Holds(List<(Vector2 at, float deep)[]> sounded, Vector2 p) => sounded.Exists(t =>
    {
        float Side(int n) { var (a, b) = (t[n].at, t[(n + 1) % 3].at); return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x); }
        float u = Side(0), v = Side(1), w = Side(2);
        return u >= 0 && v >= 0 && w >= 0 || u <= 0 && v <= 0 && w <= 0;
    });

    /// Lines at `first` metres and every `step` below it.
    public static List<(Vector2 a, Vector2 b, float deep)> Between(List<(Vector2 at, float deep)[]> sounded, float first, float step)
    {
        var lines = new List<(Vector2, Vector2, float)>();
        foreach (var t in sounded)
        {
            for (float level = first; level < t.Max(p => p.deep); level += step)
            {
                var cut = new List<Vector2>();
                for (int n = 0; n < 3; n++)
                {
                    var (p, q) = (t[n], t[(n + 1) % 3]);
                    if (p.deep > level != q.deep > level) cut.Add(Vector2.Lerp(p.at, q.at, (level - p.deep) / (q.deep - p.deep)));
                }
                if (cut.Count == 2) lines.Add((cut[0], cut[1], level));
            }
        }
        return lines;
    }

    /// Bowyer and Watson: each point in turn takes out the triangles whose circle it lies in and is joined to the rim of the hole.
    static List<(int, int, int)> Triangles(List<Vector2> at)
    {
        int n = at.Count;
        if (n < 3) return new();
        Vector2 mid = at.Aggregate(Vector2.zero, (s, p) => s + p) / n;
        float far = at.Max(p => (p - mid).magnitude) * 50 + 1000;
        // A hair's breadth aside, each its own: four on one circle have no one answer.
        var p = at.Select((q, i) => (x: (double)(q.x - mid.x) + 1e-3 * Math.Sin(i * 12.9), y: (double)(q.y - mid.y) + 1e-3 * Math.Cos(i * 78.2))).ToList();
        p.Add((-far, -far)); p.Add((far, -far)); p.Add((0, far));
        bool Within((int a, int b, int c) t, int i)
        {
            double ax = p[t.a].x - p[i].x, ay = p[t.a].y - p[i].y, bx = p[t.b].x - p[i].x, by = p[t.b].y - p[i].y, cx = p[t.c].x - p[i].x, cy = p[t.c].y - p[i].y;
            return (ax * ax + ay * ay) * (bx * cy - cx * by) - (bx * bx + by * by) * (ax * cy - cx * ay) + (cx * cx + cy * cy) * (ax * by - bx * ay) > 0;
        }
        var all = new List<(int a, int b, int c)> { (n, n + 1, n + 2) }; // all turn the same way
        for (int i = 0; i < n; i++)
        {
            var hit = all.Where(t => Within(t, i)).ToList();
            var rim = new HashSet<(int, int)>();
            foreach (var (a, b, c) in hit) foreach (var (u, v) in new[] { (a, b), (b, c), (c, a) }) if (!rim.Remove((v, u))) rim.Add((u, v));
            all.RemoveAll(hit.Contains);
            foreach (var (u, v) in rim) all.Add((u, v, i));
        }
        all.RemoveAll(t => t.a >= n || t.b >= n || t.c >= n);
        return all;
    }
}
