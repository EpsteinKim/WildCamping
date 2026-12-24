using System.Collections.Generic;
using UnityEngine;

/// Ways up the practice cliff over the holds the game finds there, for the scripted climber (ClimbCheck) and the chalk that earlier climbers left (ChalkBuilder).
static class ClimbRoute
{
    /// The holds the game itself finds on a part of the wall, and the cheapest way up over them: pairs of left and right hand, one moving at a time.
    public static List<(int hand, Hold hold)> Find(Transform cliff, Vector3 left, Vector3 right, float low, float high)
    {
        // Right and height as seen by the climber, depth towards him.
        Vector3 At(float right, float up, float near) => cliff.TransformPoint(new Vector3(-right, up, near));
        var holds = new List<Hold>();
        for (float y = low; y < high + 0.5f; y += 0.13f)
            for (float x = -2.2f; x < 2.4f; x += 0.13f)
            {
                if (!Physics.Raycast(At(x, y, low > 4 ? -1.2f : 8), -cliff.forward, out var wall, 20)) continue;
                var h = Holds.Best(wall.point, cliff.forward, HoldUse.Hand, 0.14f);
                if (h.Quality > 0.18f && !holds.Exists(o => Vector3.Distance(o.Point, h.Point) < 0.07f)) holds.Add(h);
            }
        int n = holds.Count;
        var cost = new Dictionary<int, float>();
        var from = new Dictionary<int, int>();
        var open = new SortedSet<(float cost, int pair)>();
        Vector3 P(int i) => i == n ? left : i == n + 1 ? right : holds[i].Point;
        int m = n + 2, start = n * m + n + 1, end = -1;
        float highest = 0;
        cost[start] = 0;
        open.Add((0, start));
        while (open.Count > 0)
        {
            var (c, pair) = open.Min;
            open.Remove((c, pair));
            int l = pair / m, r = pair % m;
            highest = Mathf.Max(highest, Mathf.Min(P(l).y, P(r).y) - cliff.position.y);
            if (highest > high) { end = pair; break; }
            for (int hand = 0; hand < 2; hand++)
                for (int i = 0; i < n; i++)
                {
                    var stays = P(hand == 0 ? r : l);
                    var to = holds[i].Point - stays;
                    float apart = Vector3.Dot(to, -cliff.right) * (hand == 0 ? -1 : 1);
                    if (to.magnitude > 0.82f || to.y > 0.7f || apart < 0.02f || apart > 0.7f) continue;
                    int next = hand == 0 ? i * m + r : l * m + i;
                    float sum = c + 1 + 1.5f / holds[i].Quality + Vector3.Distance(holds[i].Point, P(hand == 0 ? l : r));
                    if (cost.TryGetValue(next, out var old) && old <= sum) continue;
                    if (cost.ContainsKey(next)) open.Remove((old, next));
                    cost[next] = sum;
                    from[next] = pair;
                    open.Add((sum, next));
                }
        }
        Debug.Log($"CLIMB {n} holds, route {(end < 0 ? "NOT FOUND" : "found")}, up to {highest:0.0} from {left.y - cliff.position.y:0.0} {right.y - cliff.position.y:0.0}");
        var way = new List<(int, Hold)>();
        for (int at = end; at >= 0 && at != start; at = from[at]) way.Add(at / m != from[at] / m ? (0, holds[at / m]) : (1, holds[at % m]));
        way.Reverse();
        return way;
    }

    /// Where a climber who has walked up to the rock stands `right` of its middle, at the foot or on the ledge, and the two holds taken first; false where there is no way up from there.
    public static bool Start(Transform cliff, float right, float up, out Hold[] first)
    {
        first = null;
        for (float near = 6; near > -6; near -= 0.05f)
        {
            var chest = cliff.TransformPoint(new Vector3(-right, up + 1.5f, near));
            if (!Physics.Raycast(chest, -cliff.forward, out var wall, 0.75f)) continue;
            if (!Physics.Raycast(chest, Vector3.down, out var floor, 3)) return false;
            var eye = floor.point + Vector3.up * 1.65f;
            var sim = new ClimbSim();
            if (!sim.Begin(floor.point + Vector3.up * ClimbSim.Stand, eye, wall.point + Vector3.up * 0.15f - eye)) return false;
            first = new[] { sim.Limbs[0].Hold, sim.Limbs[1].Hold };
            return first[0].Found && first[1].Found;
        }
        return false;
    }
}
