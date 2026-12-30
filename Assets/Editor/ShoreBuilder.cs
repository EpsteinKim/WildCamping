using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// What water leaves along its edge at the places where one fishes: cobbles that break the waterline, a line of straw, twigs and leaves where the last waves reached, driftwood,
/// leaves sunk in the slack behind the brook's stones and sticks caught before them. Nothing here says "fish" where none holds: in the water only the brook's own Blocks are dressed.
/// Call it after TackleBuilder.Add. A second call replaces the first.
public static class ShoreBuilder
{
    const string Art = "Assets/Art/Shore/";
    const float Piece = 16; // metres of a mesh that is drawn or left out on its own

    /// A step along a waterline: where, which way the water lies, how high it stands.
    struct Step { public Vector2 at, water; public float level; }
    /// One corner-list for each level of detail of a piece.
    class Heap { public readonly StreamBuilder.Shape[] stones = { new(), new() }; public readonly StreamBuilder.Shape litter = new(), sticks = new(); }

    static Terrain ground;
    static System.Random rng;
    static readonly Dictionary<Vector3Int, Heap> heaps = new();
    static (Mesh mesh, Quaternion turn, Vector3 scale)[][] cobbles;
    static (Mesh mesh, Matrix4x4 own)[] branches;
    static HashSet<Vector2Int> feet; // half metres within 1.5 m of a way: a trunk lay across the path to the brook

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Bell(float spread) => (R(-1, 1) + R(-1, 1) + R(-1, 1)) / 3 * spread;
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static Vector2 Fall(Vector2 p) { const float d = 2; return new Vector2(Y(p - Vector2.right * d) - Y(p + Vector2.right * d), Y(p - Vector2.up * d) - Y(p + Vector2.up * d)).normalized; }

    static readonly Dictionary<Mesh, (int[] faces, Color[] colours)> gravel = new();

    /// Gravel thins out where its colour's green nears 1: the shader cuts it away there, but its collider goes on above the ground.
    static bool Seen(RaycastHit hit)
    {
        var mesh = ((MeshCollider)hit.collider).sharedMesh;
        if (!gravel.TryGetValue(mesh, out var g)) gravel[mesh] = g = (mesh.triangles, mesh.colors);
        return Enumerable.Range(0, 3).All(i => g.colours[g.faces[hit.triangleIndex * 3 + i]].g < 0.4f);
    }

    /// The ground one stands on there: the land, gravel or, unless it must be `bare`, a rock; false under anything else and where people walk.
    static bool Top(Vector2 p, out float y, bool bare = false, float level = 0)
    {
        y = 0;
        if (feet.Contains(Vector2Int.FloorToInt(p * 2))) return false;
        if (!Physics.Raycast(new Vector3(p.x, Y(p) + 1.5f, p.y), Vector3.down, out var hit, 4, ~0, QueryTriggerInteraction.Ignore)) return false;
        y = hit.point.y;
        if (hit.normal.y < level) return false;
        return hit.collider is TerrainCollider || (bare ? hit.collider.name is "rock pool" or "rock bed" && Seen(hit) : hit.collider.name.StartsWith("rock"));
    }

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(61);
        heaps.Clear();
        gravel.Clear();
        feet = Object.FindAnyObjectByType<GroundCover>().trodden.SelectMany(c => Enumerable.Range(0, 49).Select(i => new Vector2Int(i % 7 - 3, i / 7 - 3)).Where(o => o.sqrMagnitude <= 9).Select(o => c + o)).ToHashSet();
        if (GameObject.Find("Shore") is { } old) Object.DestroyImmediate(old);
        Physics.SyncTransforms();
        CampBuilder.Trodden();
        var root = new GameObject("Shore").transform;
        cobbles = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}cobble_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name)
            .Select(f => (f.sharedMesh, f.transform.rotation, f.transform.lossyScale)).ToArray()).ToArray();

        branches = Enumerable.Range(0, 2).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Cover/branch_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ElementAt(1))
            .Select(f => (f.sharedMesh, f.transform.localToWorldMatrix)).ToArray();

        var camp = new Vector2(player.transform.position.x, player.transform.position.z);
        var boat = Object.FindAnyObjectByType<Boat>().home.position;
        var landing = new Vector2(boat.x, boat.z);
        var tarnCamp = TarnBuilder.Camp;
        var lake = Along(camp, 0, 110);
        var tarn = Land.Small ? new() : Along(tarnCamp + (Tarn.Centre - tarnCamp).normalized * 4, Tarn.Level, 130);

        // Walls and snow come down to the tarn elsewhere; things wash up where the shore is flat.
        bool Flat(Step s) => Mathf.Abs(Y(s.at - s.water * 2.5f) - s.level) < 1.1f;
        foreach (var line in new[] { lake, tarn })
        {
            bool high = line == tarn;
            foreach (var s in line)
            {
                if (!Flat(s) || (s.at - landing).magnitude < 3) continue;
                Wrack(s, high ? 0.35f : 1, 0.46f);
            }
        }
        laid = 0;
        Groups(lake.Where(s => Flat(s) && (s.at - landing).magnitude >= 4).ToList());
        Debug.Log($"SHORE stones {laid}, corners {heaps.Values.Sum(h => h.stones[0].points.Count)}");
        // The tarn lies on shelves so nearly level that its waterline runs in long straight cuts, and round spits: strewn by area there, thickest at the line.
        var rill = GameObject.Find("Rill") is { } r ? new Vector2(r.transform.position.x, r.transform.position.z) : Vector2.one * 1e6f;
        if (!Land.Small) Strew(Tarn.Centre, 90, Tarn.Level, 0.9f, p => Mathf.Abs(Tarn.Out(p)) < 12 && (p - rill).magnitude > 4);
        int wood = 0;
        for (int i = 6; i < lake.Count - 6; i += rng.Next(9, 19))
            if (Flat(lake[i]) && (lake[i].at - landing).magnitude > 6 && (lake[i].at - camp).magnitude > 7 && Drift(root, lake[i], new[] { 0, 1, 1, 2, 2, 3 }[rng.Next(6)], 0.5f)) wood++;

        // The brook below the wood, either side, and the round pool under the fall.
        foreach (int side in new[] { -1, 1 })
            for (int i = Land.Small ? 70 : 300; i < Brook.Down.Length - 12; i += 2)
            {
                var k = Brook.Down[i];
                var out_ = new Vector2(k.along.y, -k.along.x) * side;
                Wrack(new Step { at = k.at + out_ * k.half, water = -out_, level = k.level }, 0.55f, 0.24f, true);
            }
        for (float a = 0; a < 360; a += 5)
        {
            var local = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad) * Brook.PoolWide, Brook.PoolOut + Mathf.Sin(a * Mathf.Deg2Rad) * Brook.PoolLong);
            if (local.y < Brook.WallAt(local.x) + 4) continue;
            Vector2 at = Brook.Place(local.x, local.y), middle = Brook.Place(0, Brook.PoolOut);
            var s = new Step { at = at, water = (middle - at).normalized, level = Brook.Floor };
            Wrack(s, 0.8f, 0.3f, true);
            if (a is 60 or 135 && Drift(root, s, a == 60 ? 1 : 0, 0.35f)) wood++;
        }
        Strew(Brook.Place(0, Brook.PoolOut), 18, Brook.Floor, 1.3f, _ => true);
        foreach (var b in StreamBuilder.Blocks) Slack(root, b);

        var stone = Stone("shore_cobble", Color.white);
        var grey = Stone("shore_cobble_grey", new Color(0.72f, 0.8f, 0.88f)); // the tarn lies in grey rock
        var litter = Litter();
        var floor = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/floor.mat");
        floor = TarnBuilder.Of(floor, "brook_", floor.GetColor("_BaseColor"));
        floor.EnableKeyword("_STILL"); // or Wind.hlsl sinks them as litter far from the eye: many in one mesh, they all have their root at the world's middle
        int n = 0, faces = 0;
        foreach (var (key, heap) in heaps)
        {
            var skin = key.y == Mathf.FloorToInt(Tarn.Level / 40) ? grey : stone;
            var part = new GameObject("Edge " + n).transform;
            part.SetParent(root, false);
            var near = new List<Renderer>();
            var far = new List<Renderer>();
            if (heap.stones[0].points.Count > 0)
            {
                near.Add(StreamBuilder.Put(part, "cobbles", heap.stones[0].Save($"shore_{n}_0"), skin, false));
                far.Add(StreamBuilder.Put(part, "far cobbles", heap.stones[1].Save($"shore_{n}_1"), skin, false));
            }
            if (heap.litter.points.Count > 0) near.Add(StreamBuilder.Put(part, "wrack", heap.litter.Save($"shore_{n}_litter"), litter, false));
            if (heap.sticks.points.Count > 0) near.Add(StreamBuilder.Put(part, "sticks", heap.sticks.Save($"shore_{n}_sticks"), floor, false));
            faces += (heap.stones[0].faces.Count + heap.litter.faces.Count + heap.sticks.faces.Count) / 3;
            // By the size of a piece, some 16 m: litter to about 30 m, stones to 90.
            var group = far.Count > 0 ? StreamBuilder.Levels(part, (0.42f, near.ToArray()), (0.14f, far.ToArray())) : StreamBuilder.Levels(part, (0.42f, near.ToArray()));
            group.size = Piece; group.localReferencePoint = part.InverseTransformPoint(near[0].bounds.center); // small ones would go too early
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"SHORE ADDED {n} pieces, {faces} faces near, {wood} pieces of driftwood, {lake.Count} m of lake, {tarn.Count} m of tarn, {StreamBuilder.Blocks.Count} stones in the brook");
    }

    /// The waterline at `level` through the place nearest to `from`, a metre a step, so many metres either way.
    static List<Step> Along(Vector2 from, float level, int reach)
    {
        Vector2 Edge(Vector2 p)
        {
            for (int i = 0; i < 80 && Mathf.Abs(Y(p) - level) > 0.01f; i++)
            {
                const float d = 0.5f;
                var climb = new Vector2(Y(p + Vector2.right * d) - Y(p - Vector2.right * d), Y(p + Vector2.up * d) - Y(p - Vector2.up * d)) / (2 * d);
                p -= Vector2.ClampMagnitude(climb * ((Y(p) - level) / Mathf.Max(climb.sqrMagnitude, 1e-3f)), 0.4f);
            }
            return p;
        }
        var start = Edge(from);
        var line = new List<Step>();
        foreach (int way in new[] { 1, -1 })
        {
            var p = start;
            for (int i = 0; i < reach; i++)
            {
                var out_ = Fall(p);
                if (line.Count > 40 && i > 20 && way == -1 && line.Take(reach).Any(s => (s.at - p).sqrMagnitude < 0.5f)) break; // round the tarn the two meet
                if (Mathf.Abs(Y(p) - level) < 0.05f) line.Add(new Step { at = p, water = out_, level = level });
                p = Edge(p + new Vector2(out_.y, -out_.x) * way);
            }
        }
        return line;
    }

    static Heap At(Vector2 p, float level)
    {
        var key = new Vector3Int(Mathf.FloorToInt(p.x / Piece), Mathf.FloorToInt(level / 40), Mathf.FloorToInt(p.y / Piece));
        if (!heaps.TryGetValue(key, out var heap)) heaps[key] = heap = new Heap();
        return heap;
    }

    // ---------------------------------------------------------------- stones

    /// By area where the ground lies near the water's level, whatever way its edge runs: patches of large ones, and at the line itself small ones all along, so that no straight cut shows.
    static void Strew(Vector2 middle, float half, float level, float large, System.Func<Vector2, bool> here)
    {
        for (float x = -half; x < half; x += 0.4f)
            for (float z = -half; z < half; z += 0.4f)
            {
                var p = middle + new Vector2(x, z);
                if (!here(p) || !Top(p, out float y, true)) continue;
                float off = Mathf.Abs(y - level);
                var s = new Step { at = p, water = Vector2.right, level = level };
                if (off < 0.35f) Cobbles(s, 0.22f * (1 - off / 0.35f) * Ease(0.35f, 0.65f, Mathf.PerlinNoise(p.x / 3, p.y / 3)), large, 0.3f);
                if (off < 0.07f) Cobbles(s, 2.2f * (1 - off / 0.07f), 0.65f, 0.3f);
            }
    }

    /// Where groups with more than one large stone lie, for the pictures.
    internal static readonly List<Vector3> Grouped = new();

    /// As waves leave them on the lake's shore: a few large ones that stay, middling ones caught by them and small ones in their lee, then bare gravel. Close together on the points, where waves have washed the rest away; few and small in the bays.
    static void Groups(List<Step> line)
    {
        Grouped.Clear();
        float bare = 0;
        foreach (var s in line)
        {
            if (bare-- > 0) continue;
            var side = new Vector2(s.water.y, -s.water.x);
            // Water on both sides: a point; land on both sides: a bay.
            float point = Ease(-0.35f, 0.35f, s.level - (Y(s.at + side * 7) + Y(s.at - side * 7)) / 2);
            bare = Mathf.Lerp(6, 2.5f, point) * R(0.5f, 1.7f);
            var middle = s.at + s.water * R(-1.6f, 1.8f);
            var along = (side + s.water * Bell(0.9f)).normalized;
            int large = rng.NextDouble() < 0.4f + 0.5f * point ? rng.Next(1, 4) : 0;
            float reach = R(0.5f, 0.9f) + 0.35f * large;
            var lain = new List<(Vector2 at, float size)>();
            void Lay(Vector2 p, float size)
            {
                if (lain.Any(o => (o.at - p).magnitude < (o.size + size) * 0.42f)) return;
                if (Cobble(new Step { at = p, water = s.water, level = s.level }, size, 0.12f)) lain.Add((p, size));
            }
            for (int i = 0; i < large; i++) Lay(middle + along * R(-reach, reach) * 0.7f + s.water * Bell(0.7f), R(0.38f, 0.62f) * Mathf.Lerp(0.8f, 1.1f, point));
            int big = lain.Count;
            if (big > 1) Grouped.Add(new Vector3(middle.x, s.level, middle.y));
            for (int i = rng.Next(2, 5) + large; i > 0; i--) Lay(middle + along * Bell(reach * 1.5f) + s.water * Bell(0.9f), R(0.19f, 0.32f));
            for (int i = rng.Next(3, 7) + large * 2; i > 0; i--)
            {
                var p = middle + along * Bell(reach * 2.2f) + s.water * Bell(1.3f);
                if (big > 0 && i % 3 > 0) { var by = lain[rng.Next(big)]; p = by.at + (along * Bell(1.6f) - s.water * R(-0.2f, 1)).normalized * (by.size * 0.5f + R(0.05f, 0.25f)); }
                Lay(p, R(0.09f, 0.17f));
            }
        }
    }

    static void Cobbles(Step s, float number, float large, float spread = 1.5f)
    {
        var side = new Vector2(s.water.y, -s.water.x);
        for (float left = number; left > 0; left--)
        {
            if (R(0, 1) > left) break;
            var p = s.at + side * R(-0.5f, 0.5f) + s.water * Bell(spread);
            float roll = R(0, 1);
            Cobble(new Step { at = p, water = s.water, level = s.level }, Mathf.Lerp(0.15f, 0.5f, roll * roll) * large, 0);
        }
    }

    static int laid;

    /// One stone, let into the ground by `sunk` of its size.
    static bool Cobble(Step s, float size, float sunk)
    {
        var (p, side) = (s.at, new Vector2(s.water.y, -s.water.x));
        if (!Top(p, out float y, true) || y > s.level + 0.9f || y < s.level - 1) return false;
        if (Mathf.Abs(Y(p + s.water * 0.5f) - Y(p - s.water * 0.5f)) > 0.45f || Mathf.Abs(Y(p + side * 0.5f) - Y(p - side * 0.5f)) > 0.45f) return false; // would have rolled on
        float tone = R(0.24f, 0.5f);
        var turn = Quaternion.Euler(R(-12, 12), R(0, 360), R(-12, 12));
        var kind = cobbles[rng.Next(cobbles.Length)];
        var heap = At(p, s.level);
        for (int level = 0; level < 2; level++)
        {
            var (mesh, own, scale) = kind[size < 0.2f ? 1 : level]; // small ones need no finer model
            var m = Matrix4x4.TRS(new Vector3(p.x, y + size * (0.07f - sunk), p.y), turn, Vector3.one * size) * Matrix4x4.TRS(Vector3.zero, own, scale);
            var shape = heap.stones[level];
            int first = shape.points.Count;
            var normals = mesh.normals;
            var points = mesh.vertices;
            for (int v = 0; v < points.Length; v++)
            {
                var at = m.MultiplyPoint3x4(points[v]);
                shape.points.Add(at);
                shape.normals.Add(m.inverse.transpose.MultiplyVector(normals[v]).normalized);
                shape.colours.Add(new Color(tone, 0, StreamBuilder.Damp(s.level - at.y, 0.42f), 0));
            }
            shape.uvs.AddRange(mesh.uv);
            shape.faces.AddRange(mesh.triangles.Select(t => first + t));
        }
        laid++;
        return true;
    }

    internal static Material Stone(string name, Color tint, string picture = "Assets/Art/Ground/rock")
    {
        StreamBuilder.finish.Clear();
        var m = StreamBuilder.StoneSkin(name, picture);
        m.SetColor("_BaseColor", tint);
        foreach (var f in StreamBuilder.finish) f();
        StreamBuilder.finish.Clear();
        return m;
    }

    // ---------------------------------------------------------------- litter

    /// What the water left when it stood `high` above today's: heaps with bare stretches between. `near`: where one bends over it with a lure in the hand; flat strips looked like paper there, so round sticks lie in their place.
    static void Wrack(Step s, float much, float high, bool near = false)
    {
        float thick = Ease(0.42f, 0.68f, Mathf.PerlinNoise(s.at.x / 6 + 31, s.at.y / 6 + 77)) * much;
        if (thick < 0.05f) return;
        high *= 0.8f + 0.4f * Mathf.PerlinNoise(s.at.x / 11 + 5, s.at.y / 11 + 9);
        var p = s.at;
        float y = 0;
        for (float up = 0; ; up += 0.12f)
        {
            if (up > 5) return;
            p = s.at - s.water * up;
            if (!Top(p, out y)) return;
            if (y > s.level + high) break;
        }
        var side = new Vector2(s.water.y, -s.water.x);
        if (near && R(0, 1) < thick * 2) Stick(At(p, s.level).sticks, p + side * R(-0.5f, 0.5f) + s.water * Bell(0.3f), Mathf.Atan2(side.x, side.y) * Mathf.Rad2Deg + Bell(70));
        for (int i = Mathf.RoundToInt(thick * (near ? 45 : 110)); i > 0; i--)
        {
            float across = Bell(0.45f);
            Bit(At(p, s.level).litter, p + side * R(-0.55f, 0.55f) + s.water * across, s.level, Mathf.Atan2(side.x, side.y) * Mathf.Rad2Deg + Bell(120), Ease(0.45f, 0, Mathf.Abs(across)) * 0.035f, near);
        }
    }

    /// In the slack behind a stone in the brook leaves have sunk onto the silt, and now and then a stick is caught in front of it: there the current parts, and there the trout lie.
    static void Slack(Transform root, Vector2 stone)
    {
        var k = Brook.Down.OrderBy(d => (d.at - stone).sqrMagnitude).First();
        var side = new Vector2(k.along.y, -k.along.x);
        // Drawn together in two or three drifts, most of them close behind the stone.
        for (int drift = 0; drift < 3; drift++)
        {
            var middle = stone + k.along * (0.8f + Mathf.Abs(Bell(2.6f))) + side * Bell(0.7f);
            for (int i = 0; i < 16; i++)
            {
                var p = middle + k.along * Bell(0.7f) + side * Bell(0.35f);
                if (Top(p, out float y) && y < k.level - 0.12f) Bit(At(p, k.level).litter, p, k.level, R(0, 360), 0.01f, rng.Next(6) > 0);
            }
        }
        if (rng.NextDouble() < 0.6) return;
        var at = stone - k.along * 0.95f;
        var go = Wood(root, 2);
        go.transform.SetPositionAndRotation(new Vector3(at.x, k.level - 0.03f, at.y), Quaternion.LookRotation(new Vector3(k.along.x, 0, k.along.y)) * Quaternion.Euler(R(-6, 6), R(-14, 14), R(-8, 8)));
    }

    /// One of the wood floor's scanned branches, broken small, lying on what is under its two ends.
    static void Stick(StreamBuilder.Shape shape, Vector2 p, float yaw)
    {
        var (mesh, own) = branches[rng.Next(2)];
        float size = R(0.25f, 0.55f), half = size * 0.5f;
        var way = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        if (!Top(p - way * half, out float back, level: 0.8f) || !Top(p + way * half, out float front, level: 0.8f) || !Top(p, out float y, level: 0.8f) || Mathf.Abs(front - back) > half) return;
        var middle = mesh.bounds.center;
        var m = Matrix4x4.TRS(new Vector3(p.x, Mathf.Max(y, (front + back) / 2) + 0.01f, p.y), Quaternion.LookRotation(new Vector3(way.x * 2 * half, front - back, way.y * 2 * half)) * Quaternion.Euler(0, 0, R(-10, 10)), Vector3.one * size) * own * Matrix4x4.Translate(-middle);
        int first = shape.points.Count;
        shape.points.AddRange(mesh.vertices.Select(v => m.MultiplyPoint3x4(v)));
        shape.normals.AddRange(mesh.normals.Select(n => m.inverse.transpose.MultiplyVector(n).normalized));
        shape.uvs.AddRange(mesh.uv);
        shape.colours.AddRange(mesh.colors.Length > 0 ? mesh.colors : Enumerable.Repeat(Color.white, mesh.vertexCount));
        shape.faces.AddRange(mesh.triangles.Select(t => first + t));
    }

    static Vector4 Cell(int x, int y, int w, int h) => new Vector4(x + 2, y + 2, x + w - 2, y + h - 2) / 2048; // of Assets/Art/Shallows/shallows_d.png, see Tools/make_shallows.py

    static void Bit(StreamBuilder.Shape shape, Vector2 p, float level, float yaw, float lift, bool leaf = false)
    {
        float roll = leaf ? 0 : R(0, 1), tone = R(0.3f, 0.62f);
        // Leaves, straw of reeds, twigs, and a plume here and there.
        var (cell, half, wide) = roll < 0.4f ? (Cell(830 + rng.Next(3) * 216, 8, 200, 448), R(0.025f, 0.065f), R(0.011f, 0.028f)) : roll < 0.7f ? (Cell(1500, 8, 32, 1024), R(0.08f, 0.24f), 0.006f)
            : roll < 0.95f ? (Cell(1536, 8, 16, 1024), R(0.05f, 0.2f), 0.006f) : (Cell(470 + rng.Next(2) * 176, 8, 160, 512), 0.11f, 0.03f);
        if (roll >= 0.7f && roll < 0.95f) tone *= 1.3f; // the picture of a stalk is nearly black
        var way = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        var side = new Vector2(way.y, -way.x) * wide;
        int first = shape.points.Count, rows = roll < 0.4f ? 2 : 3;
        float rest = R(0.004f, 0.012f) + lift * R(0, 1), bent = Bell(0.25f) * half, last = 0;
        for (int i = 0; i < rows; i++)
        {
            float t = i / (rows - 1f);
            var q = p + way * (half * (t * 2 - 1)) + side / wide * (bent * Mathf.Sin(t * Mathf.PI));
            // One end on a rock and the other beside it would draw it out into an upright blade; and on what is steeper than 35 degrees nothing stays lying.
            if (!Top(q, out float y, level: 0.82f) || i > 0 && Mathf.Abs(y - last) > 2 * half / (rows - 1)) { shape.points.RemoveRange(first, shape.points.Count - first); shape.normals.RemoveRange(first, shape.normals.Count - first); shape.uvs.RemoveRange(first, shape.uvs.Count - first); shape.colours.RemoveRange(first, shape.colours.Count - first); return; }
            last = y;
            foreach (int e in new[] { -1, 1 })
            {
                var c = q + side * e;
                shape.points.Add(new Vector3(c.x, y + rest + (e > 0 ? 1 : 0.4f) * wide * 0.35f, c.y));
                shape.normals.Add(Vector3.up);
                shape.uvs.Add(new Vector2(e < 0 ? cell.x : cell.z, Mathf.Lerp(cell.y, cell.w, t)));
                shape.colours.Add(new Color(tone, 0, StreamBuilder.Damp(level - y, 0.15f), 0));
            }
        }
        shape.Weave(first, rows, 2);
    }

    static Material Litter()
    {
        StreamBuilder.finish.Clear();
        var m = StreamBuilder.Make("shore_litter", "WildCamping/WetBed");
        m.SetTexture("_BaseColorMap", StreamBuilder.Picture("Assets/Art/Shallows/shallows_d.png"));
        m.SetColor("_BaseColor", new Color(0.95f, 0.7f, 0.42f)); // green leaves and reeds, long dead
        m.SetFloat("_Smoothness", 0.2f);
        m.SetFloat("_AlphaCutoffEnable", 1);
        m.SetFloat("_AlphaCutoff", 0.4f);
        m.SetFloat("_DoubleSidedEnable", 1);
        foreach (var f in StreamBuilder.finish) f();
        StreamBuilder.finish.Clear();
        m.SetTexture("_StreamNoise", StreamBuilder.Ripples());
        return m;
    }

    // ---------------------------------------------------------------- driftwood

    static GameObject Wood(Transform root, int kind)
    {
        var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}drift_{kind}.fbx"), root);
        go.name = "Driftwood";
        if (go.TryGetComponent<LODGroup>(out var auto)) Object.DestroyImmediate(auto);
        const string path = "Assets/World/shore_drift.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        var bumps = (TextureImporter)AssetImporter.GetAtPath(Art + "drift_n.jpg");
        if (bumps.textureType != TextureImporterType.NormalMap) { bumps.textureType = TextureImporterType.NormalMap; bumps.SaveAndReimport(); }
        m.SetTexture("_BaseColorMap", StreamBuilder.Picture(Art + "drift_d.jpg"));
        m.SetTexture("_NormalMap", StreamBuilder.Picture(Art + "drift_n.jpg"));
        m.SetColor("_BaseColor", new Color(0.78f, 0.8f, 0.82f));
        m.SetFloat("_NormalScale", 0.5f);
        m.SetFloat("_Smoothness", 0.15f);
        m.enableInstancing = true;
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Wet"); // soaks in the rain
        EditorUtility.SetDirty(m);
        var parts = go.GetComponentsInChildren<MeshRenderer>().OrderBy(r => r.name).ToArray();
        foreach (var r in parts) r.sharedMaterial = m;
        LiesBuilder.Shaded(go, parts, new[] { 0.16f, 0.05f, 0.008f });
        return go;
    }

    /// A trunk the last high water left, `high` above today's: along the shore more than across it, resting on the ground at both ends.
    static bool Drift(Transform root, Step s, int kind, float high)
    {
        float half = new[] { 1.1f, 0.75f, 0.45f, 1.45f }[kind], thick = new[] { 0.19f, 0.12f, 0.07f, 0.27f }[kind];
        var p = s.at;
        for (float up = 0; up < 5 && (!Top(p, out float y) || y < s.level + high); up += 0.1f) p = s.at - s.water * up;
        var way = (Vector2)(Quaternion.Euler(0, 0, Bell(45)) * new Vector2(s.water.y, -s.water.x)) * (rng.Next(2) * 2 - 1);
        if (!Top(p - way * half, out float a, true) || !Top(p + way * half, out float b, true) || !Top(p, out float mid, true) || Mathf.Abs(a - b) > half) return false;
        var lie = new Vector3(way.x * 2 * half, b - a, way.y * 2 * half).normalized;
        var go = Wood(root, kind);
        float rise = Mathf.Max(0, mid - (a + b) / 2);
        // The model lies along x with its foot at z 0 (Blender), so y 0 here.
        go.transform.SetPositionAndRotation(new Vector3(p.x, (a + b) / 2 + rise * 0.7f - thick * 0.15f, p.y), Quaternion.LookRotation(Vector3.Cross(lie, Vector3.up), Vector3.Cross(Vector3.Cross(lie, Vector3.up), lie)));
        var trunk = go.AddComponent<CapsuleCollider>();
        (trunk.direction, trunk.radius, trunk.height, trunk.center) = (0, thick * 0.42f, half * 2.1f, Vector3.up * thick * 0.6f);
        return true;
    }
}
