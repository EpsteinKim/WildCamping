using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The trodden paths as one net, and the ways over it: along the path where one leads to a place, else straight, but not through what bars the way: water over the ankles, steep slopes.
/// The mark over a goal 270 m off stood across the bay, and whoever walked towards it waded for 60 m with the path 33 m away.
public class Trails
{
    /// A metre beside the path counts as two on it. What lies in the water is cast to from so many metres. A path's end belongs to another path no farther from it.
    const float Rough = 2, Cast = 30, Joins = 14;
    /// Metres before the walker where the mark stands: so far while the ground is seen, no nearer than this behind a hump.
    const float Most = 45, Least = 12;

    readonly List<Vector2> at = new();
    readonly List<List<int>> beside = new();
    readonly Func<Vector2, bool> barred, seen;

    /// To one place, from every point of the paths: what it costs, how many metres it is, and the next point, -1 where it leaves the path.
    public class Way { public Vector2 goal; internal float[] cost, metres; internal int[] next; }

    public Trails(IEnumerable<Vector2[]> paths, Func<Vector2, bool> barred, Func<Vector2, bool> seen)
    {
        (this.barred, this.seen) = (barred, seen);
        var ends = new List<(int end, int from, int to)>();
        foreach (var path in paths)
        {
            int from = at.Count;
            foreach (var p in path)
            {
                at.Add(p);
                beside.Add(new());
                if (at.Count - 1 > from) Join(at.Count - 2, at.Count - 1);
            }
            if (at.Count > from) ends.AddRange(new[] { (from, from, at.Count), (at.Count - 1, from, at.Count) });
        }
        foreach (var (end, from, to) in ends)
        {
            int best = -1;
            for (int i = 0; i < at.Count; i++) if ((i < from || i >= to) && (best < 0 || (at[i] - at[end]).sqrMagnitude < (at[best] - at[end]).sqrMagnitude)) best = i;
            if (best >= 0 && (at[best] - at[end]).magnitude < Joins) Join(best, end);
        }
        void Join(int a, int b) { beside[a].Add(b); beside[b].Add(a); }
    }

    /// Nothing in between bars the way, but for the first and the last metres.
    bool Clear(Vector2 from, Vector2 to, float first, float last)
    {
        float far = (to - from).magnitude;
        for (float d = last; d < far - first; d += 1.5f) if (barred(Vector2.Lerp(to, from, d / far))) return false;
        return true;
    }

    /// Reckoned once for a place, not in every frame.
    public Way To(Vector2 goal)
    {
        int n = at.Count;
        var way = new Way { goal = goal, cost = new float[n], metres = new float[n], next = new int[n] };
        Array.Fill(way.cost, float.PositiveInfinity);
        Array.Fill(way.next, -1);
        var open = new Queue<int>();
        float enough = float.PositiveInfinity;
        foreach (int i in Enumerable.Range(0, n).Where(i => i % 4 == 0 || beside[i].Count != 2).OrderBy(i => (at[i] - goal).sqrMagnitude))
        {
            float far = (at[i] - goal).magnitude;
            if (far > enough) break;
            if (!Clear(at[i], goal, 0, Cast)) continue;
            enough = Mathf.Min(enough, far + 120); // one that leaves the path sooner than this is no better
            (way.cost[i], way.metres[i]) = (far * Rough, far);
            open.Enqueue(i);
        }
        while (open.TryDequeue(out int i))
            foreach (int j in beside[i])
            {
                float step = (at[i] - at[j]).magnitude;
                if (way.cost[i] + step > way.cost[j] - 0.01f) continue;
                (way.cost[j], way.metres[j], way.next[j]) = (way.cost[i] + step, way.metres[i] + step, i);
                open.Enqueue(j);
            }
        return way;
    }

    /// The point of the paths where the way from here begins, -1 when one goes straight, null when none is known (over the lake).
    public int? From(Way way, Vector2 here)
    {
        float stuck = barred(here) ? Cast : 0, straight = Clear(here, way.goal, stuck, Cast) ? (way.goal - here).magnitude * Rough : float.PositiveInfinity, tried = 0;
        for (int again = 0; again < 8; again++)
        {
            int best = -1;
            float least = straight;
            for (int i = 0; i < at.Count; i++) if (way.cost[i] < least && way.cost[i] + (at[i] - here).magnitude * Rough is var c && c < least && c > tried) (best, least) = (i, c);
            if (best < 0) break;
            if (Clear(at[best], here, 0, stuck)) return best;
            tried = least + 10; // its neighbours lie behind the same
        }
        return straight < float.PositiveInfinity ? -1 : null;
    }

    public float Metres(Way way, int from, Vector2 here) => (at[from] - here).magnitude + way.metres[from];

    /// Where the mark stands for one who goes that way: some way ahead, as far as the ground is seen and nothing bars the way: round a bay it stood on the far shore.
    public Vector2 Ahead(Way way, int from, Vector2 here)
    {
        Vector2 lead = here, last = here;
        float gone = 0, stuck = barred(here) ? Cast : 0;
        for (int i = from; ; i = way.next[i])
        {
            var to = i < 0 ? way.goal : at[i];
            float step = (to - last).magnitude;
            for (float d = 0; d < step;)
            {
                d = Mathf.Min(d + 5, step);
                var p = Vector2.Lerp(last, to, d / step);
                if (gone + d > Least && (gone + d > Most || !seen(p) || !Clear(here, p, stuck, 0))) return lead;
                lead = p;
            }
            if (i < 0) return lead;
            (gone, last) = (gone + step, to);
        }
    }

    /// All of the way, for the map.
    public IEnumerable<Vector2> Points(Way way, int from)
    {
        for (int i = from; i >= 0; i = way.next[i]) yield return at[i];
        yield return way.goal;
    }
}
