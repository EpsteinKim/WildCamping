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
        StreamBuilder.Again(ground);
        All(ground);
        Debug.Log("WADE OVER");
    }

    /// Also for the line `wade` of RockScan's views, on the brook as it was laid for them.
    internal static void All(Terrain ground)
    {
        body = GameObject.Find("Player").GetComponent<CharacterController>();
        if (Object.FindAnyObjectByType<Stream>() is { } stream) (Brook.Rocks, Brook.Pools) = (stream.rocks, stream.pools); // as its Awake does in the game: without them every seam is another
        Physics.SyncTransforms();
        Spots(ground);
        Bites(ground);
        Lines();
        Wade();
        Behind();
    }

    /// Every place by itself, to lay beside the list from before a change (Logs/wade-spots.txt): where fish hold (as Holding.Begin has it), where a float and a fly get a bite and how strong the seam is, and where a hook near the bottom or just under the surface touches a stone.
    static void Spots(Terrain ground)
    {
        var list = new List<string>();
        var lies = new List<Brook.Node>();
        Vector3 On(in Brook.Node k) => new(k.at.x, k.level, k.at.y);
        foreach (var n in Brook.Down)
            if (n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f && (lies.Count == 0 || n.s - lies[^1].s > 6)) { lies.Add(n); list.Add($"hold {n.s:0.0} {n.at.x:0.000} {n.at.y:0.000} level {Brook.Level(On(n)):0.000} deep {n.deep:0.000}"); }
        foreach (var k in Brook.Down)
            for (int a = -4; a <= 4; a++)
            {
                var p = On(k) + new Vector3(k.along.y, 0, -k.along.x) * (a * 0.22f * k.half);
                if (Brook.InPool(p) || Brook.Level(p) is var water && float.IsNaN(water)) continue;
                float bottom = ground.SampleHeight(p) + ground.transform.position.y, depth = water - bottom + Brook.Dip(p);
                bool Touches(float y) => Physics.OverlapSphere(new Vector3(p.x, y, p.z), 0.09f, ~0, QueryTriggerInteraction.Ignore).Any(c => c.name == "rock stones");
                list.Add($"spot {k.s:0.0} {a} deep {depth:0.000} float {(Species.Bites(new Spot { waters = Waters.Stream, depth = depth, hour = 7, clock = 7 }) ? 1 : 0)} fly {(depth >= 0.3f ? 1 : 0)} seam {Lies.Seam(q => Brook.Drift(q) is var d && d == Vector3.zero ? float.NaN : d.magnitude, new Vector3(p.x, water, p.z)):0.00} low {(Touches(water - depth + 0.1f) ? 1 : 0)} high {(Touches(water - 0.1f) ? 1 : 0)}");
            }
        System.IO.File.WriteAllLines("Logs/wade-spots.txt", list);
        Debug.Log($"WADE spots {list.Count}, holding places {lies.Count}");
    }

    /// Where fish bite in the brook goes by the depth on its own slope: the pools that hold the drawn water higher or lower must not change one place.
    static void Bites(Terrain ground)
    {
        var pools = Object.FindAnyObjectByType<Stream>().pools;
        string Count()
        {
            int all = 0, bites = 0, fly = 0;
            double sum = 0;
            foreach (var k in Brook.Down)
                for (float t = -0.9f; t < 1; t += 0.2f)
                {
                    var p = new Vector3(k.at.x, k.level, k.at.y) + new Vector3(k.along.y, 0, -k.along.x) * (t * k.half);
                    if (Brook.InPool(p) || Brook.Level(p) is var water && float.IsNaN(water)) continue;
                    float depth = water - ground.SampleHeight(p) - ground.transform.position.y + Brook.Dip(p);
                    (all, sum) = (all + 1, sum + depth);
                    if (Species.Bites(new Spot { waters = Waters.Stream, depth = depth, hour = 7, clock = 7 })) bites++;
                    if (depth >= 0.3f) fly++;
                }
            return $"{all} places, {bites} where a float gets a bite, {fly} deep enough for a fly, depths summed {sum:0.000} m";
        }
        Brook.Pools = null;
        string before = Count();
        Brook.Pools = pools;
        Debug.Log($"WADE bites without the pools: {before}; with them: {Count()}");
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

    /// The way behind the falling water, right and out from the wall (WAY in Tools/make_fall_wall.py), the same on both sides: in to the middle and out again, as one walks who may step a metre aside.
    /// The wall's rock once lay across it, and no list of places in the brook could show that.
    internal static readonly Vector2[] Path = { new(17, 11), new(14, 5.8f), new(11, 3.6f), new(8, 0.6f), new(4, -1), new(0, -1.2f) };

    static void Behind()
    {
        var closed = new List<string>();
        foreach (int side in new[] { 1, -1 })
            foreach (bool back in new[] { false, true })
            {
                string at = Walked(side, back, out int least);
                Debug.Log($"WADE behind the fall, {(side > 0 ? "right" : "left")}, {(back ? "out" : "in")}: {(at == null ? "open" : "CLOSED at " + at)}, narrowest {least * Cell:0.00} m to choose from");
                if (at != null) closed.Add(at);
            }
        // A check that cannot fail is none: with a block across the way it must say so.
        var block = new GameObject("block").AddComponent<BoxCollider>();
        var mid = Brook.Place(11, 3.6f);
        (block.transform.position, block.size) = (new Vector3(mid.x, Brook.Ledge(11) + 1, mid.y), new Vector3(3, 3, 3));
        Physics.SyncTransforms();
        bool sees = Walked(1, false, out _) != null;
        Object.DestroyImmediate(block.gameObject);
        Physics.SyncTransforms();
        if (closed.Count > 0 || !sees) Debug.LogError($"WADE FAILED: the way behind the fall is closed at {string.Join(", ", closed)}{(sees ? "" : "; the check did not see a block put there")}");
        else Debug.Log("WADE BEHIND OPEN on both sides, in and out");
    }

    /// Null when one gets through, or else how far right of the fall it ends.
    static string Walked(int side, bool back, out int least)
    {
        const int aside = 4;
        var line = new List<(Vector2 at, Vector2 across)>();
        for (int i = 1; i < Path.Length; i++)
        {
            Vector2 a = Path[i - 1] * new Vector2(side, 1), b = Path[i] * new Vector2(side, 1), way = (b - a).normalized;
            for (float d = 0; d < (b - a).magnitude; d += 0.5f) line.Add((a + way * d, new Vector2(way.y, -way.x)));
        }
        if (back) line.Reverse();
        Vector2 On(int i, int c) { var l = line[i].at + line[i].across * (c * Cell); return Brook.Place(l.x, l.y); }
        least = 2 * aside + 1;
        var now = new Dictionary<int, Vector3>();
        for (int c = -aside; c <= aside; c++) // where one can stand at the beginning; under the overhang, so not from above it
            if (On(0, c) is var p && Physics.Raycast(new Vector3(p.x, Brook.Ledge(line[0].at.x) + 1.6f, p.y), Vector3.down, out var hit, 3, ~(1 << 4), QueryTriggerInteraction.Ignore)
                && !Physics.CheckCapsule(hit.point + Vector3.up * 0.85f, hit.point + Vector3.up * 1.3f, 0.45f, ~(1 << 4), QueryTriggerInteraction.Ignore)) now[c] = hit.point + Vector3.up * 0.1f;
        for (int i = 0; i < line.Count; i++)
        {
            var next = new Dictionary<int, Vector3>();
            foreach (var (from, p) in now)
                for (int c = Mathf.Max(-aside, from - 2); c <= Mathf.Min(aside, from + 2); c++)
                    if (!next.ContainsKey(c) && Go(p, On(i, c)) is { } there && there.y > Brook.Ledge(line[i].at.x) - 0.8f) next[c] = there; // not down into the pool
            least = Mathf.Min(least, next.Count);
            if (next.Count == 0) return $"{line[i].at.x:0.0}";
            now = next;
        }
        return null;
    }

    static void Wade()
    {
        var run = Brook.Down;
        // Everywhere across the brook that the feet can be, metre by metre.
        var reached = new Dictionary<int, Vector3>();
        var stops = new List<string>();
        var narrow = new List<string>();
        int metres = 0;
        for (int i = run.Length - 20; i >= 6; i -= 2)
        {
            var k = run[i];
            // Beside a cascade the way goes over the gravel at the water's edge (StreamBuilder.Ways).
            int wide = Mathf.FloorToInt(k.half / Cell) + (run.Skip(i - 6).Take(13).Any(n => n.drop > 0.2f && n.sills == 0) ? 3 : 0);
            var now = new Dictionary<int, Vector3>();
            foreach (var (from, p) in reached)
                for (int c = Mathf.Max(-wide, from - 3); c <= Mathf.Min(wide, from + 3); c++)
                    if (!now.ContainsKey(c) && Go(p, k.at + Across(k) * (c * Cell)) is { } there) now[c] = there;
            if (now.Count is 1 or 2) narrow.Add($"{k.s:0}");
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
            else metres++;
            reached = now;
        }
        Debug.Log($"WADE {metres} m waded, stopped {stops.Count} times (metres below the fall, c in a cascade): {string.Join(" ", stops)}; a way no more than half a metre wide {narrow.Count} times: {string.Join(" ", narrow)}");
    }

    /// From a rod tip on either bank, 4 to 10 m off, to the middle of every pool: whether the line hangs over a stone, and whether what is wound in just under the surface runs into one.
    static void Lines()
    {
        var run = Brook.Down;
        int pools = 0;
        var tally = new int[3, 4]; // from below the pool, from beside it, from above: lines, on a stone, lures into one, those within 1.5 m of the middle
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
                    Vector3 tip = new(feet.x + way.x * 1.6f, stood.point.y + 2.4f, feet.y + way.y * 1.6f), lure = new(pool.at.x, Brook.Level(new Vector3(pool.at.x, pool.level, pool.at.y)) - 0.08f, pool.at.y);
                    bool Stone(RaycastHit hit) => hit.collider.name == "rock stones";
                    all++;
                    int from = Vector2.Dot(feet - pool.at, pool.along) is var below && below > 3 ? 0 : below < -3 ? 2 : 1;
                    tally[from, 0]++;
                    if (Physics.Linecast(tip, lure + Vector3.up * 0.1f, out var met, ~0, QueryTriggerInteraction.Ignore) && Stone(met)) tally[from, 1]++;
                    // Wound in until a rod's length from the feet, as long as it swims in the pool's own water.
                    float swims = Mathf.Max(0, far - 2.2f);
                    if (Physics.SphereCast(lure, 0.06f, new Vector3(-way.x, 0, -way.y), out met, swims, ~0, QueryTriggerInteraction.Ignore) && Stone(met)) { tally[from, 2]++; bad++; if (met.distance < 1.5f) tally[from, 3]++; }
                }
            if (bad * 2 > all) worst.Add($"{pool.s:0} ({bad}/{all})");
        }
        string From(int f) => $"{tally[f, 0]} lines, {tally[f, 1]} on a stone, {tally[f, 2]} lures into one, {tally[f, 3]} of them within 1.5 m of the middle";
        Debug.Log($"WADE lines, {pools} pools. From below: {From(0)}. From beside: {From(1)}. From above: {From(2)}. More than half at {string.Join(" ", worst)}");
    }
}
