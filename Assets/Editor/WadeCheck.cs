using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Whether one wades up the brook from its mouth to the fall without leaving the water, with the player's own body, and what stands between a rod on the bank and the middle of a pool.
/// Tools/unity.sh WadeCheck.Up "WADE OVER"
public static class WadeCheck
{
    const float Cell = 0.25f, Pace = 2.4f / 60; // Walker.Walk
    static CharacterController body;

    static Vector2 At(Vector3 p) => new(p.x, p.z);
    static Vector2 Across(in Brook.Node k) => new(k.along.y, -k.along.x);

    public static void Up()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        WaterLevel.Tell();
        body = GameObject.Find("Player").GetComponent<CharacterController>();
        foreach (var (rows, fords, name) in new[] { (false, false, "without rows"), (true, false, "rows"), (true, true, "rows with ways") })
        {
            (StreamBuilder.Rows, StreamBuilder.Fords) = (rows, fords);
            StreamBuilder.Again(ground);
            Physics.SyncTransforms();
            Lines(name);
            Wade(name);
        }
        Debug.Log("WADE OVER");
    }

    /// From one place to another as Walker goes. Null when something stops it, or the water is too deep for Walker.
    static Vector3? Go(Vector3 from, Vector2 to)
    {
        body.enabled = false;
        body.transform.position = from;
        body.enabled = true;
        for (int i = 0; i < 70; i++)
        {
            var p = body.transform.position;
            var left = to - At(p);
            if (left.magnitude < 0.12f) return p;
            var way = Vector2.ClampMagnitude(left, Pace);
            body.Move(new Vector3(way.x, -0.08f, way.y));
            var now = body.transform.position;
            if (Brook.Level(now) is var water && !float.IsNaN(water) && now.y < water - 0.9f && now.y < p.y) return null;
        }
        return null;
    }

    static void Wade(string name)
    {
        var run = Brook.Down;
        // Everywhere across the brook that the feet can be, metre by metre.
        var reached = new Dictionary<int, Vector3>();
        var stops = new List<string>();
        int least = 99, metres = 0;
        for (int i = run.Length - 20; i >= 6; i -= 2)
        {
            var k = run[i];
            int wide = Mathf.FloorToInt(k.half / Cell);
            var now = new Dictionary<int, Vector3>();
            foreach (var (from, p) in reached)
                for (int c = Mathf.Max(-wide, from - 3); c <= Mathf.Min(wide, from + 3); c++)
                    if (!now.ContainsKey(c) && Go(p, k.at + Across(k) * (c * Cell)) is { } there) now[c] = there;
            for (var open = new Queue<int>(now.Keys); open.Count > 0;)
            {
                int c = open.Dequeue();
                foreach (int aside in new[] { c - 1, c + 1 })
                    if (Mathf.Abs(aside) <= wide && !now.ContainsKey(aside) && Go(now[c], k.at + Across(k) * (aside * Cell)) is { } there) { now[aside] = there; open.Enqueue(aside); }
            }
            if (now.Count == 0)
            {
                if (metres > 0) stops.Add($"{k.s:0}{(k.drop > 0.2f && k.sills == 0 ? "c" : "")}");
                // Out by the bank and in again above.
                for (int c = -wide; c <= wide; c++)
                {
                    var p = k.at + Across(k) * (c * Cell);
                    if (!Physics.Raycast(new Vector3(p.x, k.level + 1.5f, p.y), Vector3.down, out var hit, 4, ~0, QueryTriggerInteraction.Ignore) || hit.point.y > k.level + 0.15f || hit.point.y < k.level - 0.9f) continue;
                    var feet = hit.point + Vector3.up * 0.1f;
                    if (!Physics.CheckCapsule(feet + Vector3.up * 0.75f, feet + Vector3.up * 1.3f, 0.45f, ~(1 << 4), QueryTriggerInteraction.Ignore) && Go(feet, p) is { } stands) now[c] = stands;
                }
            }
            else { metres++; least = Mathf.Min(least, now.Count); }
            reached = now;
        }
        Debug.Log($"WADE {name}: {metres} m waded, stopped {stops.Count} times (metres below the fall, c in a cascade): {string.Join(" ", stops)}");
    }

    /// From a rod tip on either bank, 4 to 10 m off, to the middle of every pool: whether the line hangs over a stone, and whether what is wound in just under the surface runs into one.
    static void Lines(string name)
    {
        var run = Brook.Down;
        int pools = 0, lines = 0, over = 0, into = 0, soon = 0;
        var worst = new List<string>();
        for (int i = 12, end; i < run.Length - 20; i = end + 1)
        {
            for (end = i; end < run.Length - 20 && run[end].deep > 0.5f && run[end].half > 1.5f; end++) ;
            if (end - i < 2) continue;
            var pool = run[(i + end) / 2];
            pools++;
            int bad = 0, all = 0;
            for (int j = Mathf.Max(0, (i + end) / 2 - 20); j <= Mathf.Min(run.Length - 1, (i + end) / 2 + 20); j += 4)
                foreach (int side in new[] { 1, -1 })
                {
                    var feet = run[j].at + Across(run[j]) * (side * (run[j].half + 1));
                    float far = (feet - pool.at).magnitude;
                    if (far is < 4 or > 10 || !Physics.Raycast(new Vector3(feet.x, run[j].level + 3, feet.y), Vector3.down, out var stood, 6, ~0, QueryTriggerInteraction.Ignore)) continue;
                    var way = (pool.at - feet).normalized;
                    Vector3 tip = new(feet.x + way.x * 1.6f, stood.point.y + 2.4f, feet.y + way.y * 1.6f), lure = new(pool.at.x, pool.level - 0.08f, pool.at.y);
                    bool Stone(RaycastHit hit) => hit.collider.name == "rock stones";
                    all++;
                    if (Physics.Linecast(tip, lure + Vector3.up * 0.1f, out var met, ~0, QueryTriggerInteraction.Ignore) && Stone(met)) over++;
                    // Wound in until a rod's length from the feet, as long as it swims in the pool's own water.
                    float swims = Mathf.Max(0, far - 2.2f);
                    if (Physics.SphereCast(lure, 0.06f, new Vector3(-way.x, 0, -way.y), out met, swims, ~0, QueryTriggerInteraction.Ignore) && Stone(met)) { into++; bad++; if (met.distance < 1.5f) soon++; }
                }
            lines += all;
            if (bad * 2 > all) worst.Add($"{pool.s:0} ({bad}/{all})");
        }
        Debug.Log($"WADE lines {name}: {pools} pools, {lines} lines, {over} lie on a stone, {into} lures run into one ({soon} within 1.5 m of the middle); more than half at {string.Join(" ", worst)}");
    }
}
