using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// The stream from its spring over the fall down to the lake: its bed, stones and water, the rock around the fall and the path behind it.
/// Call after GroundBuilder.Refine: it cuts the bed into the finer height grid. Sites.Shape has cut it roughly before.
public static class StreamBuilder
{
    const string World = "Assets/World/stream_", Cover = "Assets/Art/Cover/", Audio = "Assets/Audio/Stream/";
    const int Grass = 0, Litter = 1, Rock = 2, Pebble = 3, Cliff = 5;

    static Terrain ground;
    static Transform root;
    static System.Random rng;
    static Material bedSkin, waterSkin, wallSkin;
    static readonly List<(Vector2 at, float size, float high)> stones = new(); // high: metres its top stands out of the water
    internal static readonly List<Vector2> Blocks = new(); // those that stand in the meadow water

    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(Vector2 p) => ground.SampleHeight(new Vector3(p.x, 0, p.y)) + ground.transform.position.y;
    /// Where the root of a tree lies: `sunk` below the ground at its middle, on a slope as deep as the side towards the valley needs. By its middle alone an alder on the hill hung a quarter of a metre in the air there. Its foot is 0.6 m wide and 0.15 deep (alder_a to c; the firs go deeper).
    static Vector3 Rooted(Vector2 p, float size, float sunk) =>
        new(p.x, Mathf.Min(Y(p) - sunk, Enumerable.Range(0, 8).Min(i => Y(p + (Vector2)(Quaternion.Euler(0, 0, 45 * i) * Vector2.right) * (0.6f * size))) + 0.15f * size - 0.05f), p.y);
    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static float Noise(float x, float y) => Mathf.PerlinNoise(x + 213.7f, y + 91.3f);

    public static void Add(GameObject player, Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(29);
        stones.Clear();
        root = new GameObject("Stream").transform;
        Dig();
        Clear(new Vector2(player.transform.position.x, player.transform.position.z));
        Paint();
        PlacesBuilder.Settle(ground);
        Skins();
        Wall();
        Firs();
        Alders();
        Copse();
        Boulders();
        var rocks = stones.Where(s => s.size > 0.15f).Select(s => new Vector3(s.at.x, s.size, s.at.y)).ToArray();
        Brook.Rocks = rocks;
        Reach("Lower", Brook.Down);
        Agree();
        Reach("Upper", Brook.Up);
        Pool();
        Ferns();
        Left(player);

        var stream = root.gameObject.AddComponent<Stream>();
        stream.rocks = rocks;
        stream.pools = pools;
        stream.sheets = Sheets("sheets", 17, 70);
        stream.farSheets = Sheets("sheets_far", 5, 24);
        stream.sheet = Air("sheet", true);
        stream.air = Air("air", false);
        stream.roar = Clip("roar"); stream.rumble = Clip("rumble"); stream.cave = Clip("cave"); stream.trickle = Clip("trickle"); stream.rush = Clip("rush");
        AssetDatabase.SaveAssets();
        Debug.Log($"STREAM ADDED {Brook.Down[^1].s:0} m below the fall, {stones.Count} stones");
    }

    /// Ground, rock, stones and water once more into a scene that has them, to look at them without building the world. The stones come to lie elsewhere than in the world.
    internal static void Again(Terrain terrain)
    {
        ground = terrain;
        rng = new System.Random(29);
        stones.Clear();
        root = GameObject.Find("Stream").transform;
        foreach (Transform part in root.Cast<Transform>().ToArray()) if (part.name.StartsWith("Stones") || part.name.StartsWith("Lower") || part.name.StartsWith("Upper") || part.name is "Plunge pool" or "Fall's rock" or "Young fir" or "Bank alder" or "Fern") Object.DestroyImmediate(part.gameObject);
        Dig();
        Paint();
        Skins();
        Wall();
        Firs();
        Copse();
        Boulders();
        Brook.Rocks = stones.Where(s => s.size > 0.15f).Select(s => new Vector3(s.at.x, s.size, s.at.y)).ToArray();
        Reach("Lower", Brook.Down);
        Agree();
        Reach("Upper", Brook.Up);
        Pool();
        Ferns();
        var stream = root.GetComponent<Stream>();
        (stream.rocks, stream.pools) = (stones.Where(s => s.size > 0.15f).Select(s => new Vector3(s.at.x, s.size, s.at.y)).ToArray(), pools);
        (stream.sheets, stream.farSheets) = (Sheets("sheets", 17, 70), Sheets("sheets_far", 5, 24));
    }

    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + ".wav");

    // ---------------------------------------------------------------- the ground

    /// The corner of the 390 x 520 metres the stream lies in.
    static readonly float West = 690 + Land.Stream.x, South = -900 + Land.Stream.y;

    static void Dig()
    {
        var data = ground.terrainData;
        float cell = data.size.x / (data.heightmapResolution - 1), half = Landscape.Size / 2;
        int x0 = Mathf.RoundToInt((West + half) / cell), x1 = Mathf.RoundToInt((West + 390 + half) / cell), z0 = Mathf.RoundToInt((South + half) / cell), z1 = Mathf.RoundToInt((South + 520 + half) / cell);
        var h = data.GetHeights(x0, z0, x1 - x0, z1 - z0);
        Brook.Shape(h, new Vector2(x0 * cell - half, z0 * cell - half), cell);
        // On the inside of a steep bend the nearest piece of the brook is another one from point to point, two metres higher or lower: its banks met there in a row of pyramids.
        var beside = new HashSet<(int x, int z)>();
        int around = Mathf.CeilToInt(13 / cell);
        for (int i = 16; i < Brook.Down.Length - 40; i += 2)
        {
            var at = Brook.Down[i].at;
            int x = Mathf.RoundToInt((at.x + half) / cell) - x0, z = Mathf.RoundToInt((at.y + half) / cell) - z0;
            for (int a = -around; a <= around; a++) for (int b = -around; b <= around; b++) if (a * a + b * b < around * around) beside.Add((x + a, z + b));
        }
        beside.RemoveWhere(c => c.x < 1 || c.z < 1 || c.x >= h.GetLength(1) - 1 || c.z >= h.GetLength(0) - 1 || FromWater(new Vector2((x0 + c.x) * cell - half, (z0 + c.z) * cell - half)) < 1.2f);
        for (int pass = 0; pass < 8; pass++)
            foreach (var (x, z) in beside)
            {
                float even = (h[z - 1, x] + h[z + 1, x] + h[z, x - 1] + h[z, x + 1]) / 4;
                if (Mathf.Abs(h[z, x] - even) * Landscape.Height > 0.1f) h[z, x] = Mathf.Lerp(h[z, x], even, 0.7f);
            }
        Debug.Log($"STREAM {beside.Count} points of the ground beside it, {cell:0.00} m apart, {beside.Count(c => Mathf.Abs(h[c.z, c.x] - (h[c.z - 1, c.x] + h[c.z + 1, c.x] + h[c.z, c.x - 1] + h[c.z, c.x + 1]) / 4) * Landscape.Height > 0.3f)} still stand out");
        // Under the pools of the steep part the ground gives way as far as they are cut in.
        Lay();
        int lowered = 0, raised = 0;
        for (int z = 0; z < h.GetLength(0); z++)
            for (int x = 0; x < h.GetLength(1); x++)
            {
                var p = new Vector2((x0 + x) * cell - half, (z0 + z) * cell - half);
                int near = -1;
                foreach (int i in level) if ((Brook.Down[i].at - p).sqrMagnitude is < 72 and var d && (near < 0 || d < (Brook.Down[near].at - p).sqrMagnitude)) near = i;
                if (near < 0) continue;
                var k = Brook.Down[near];
                float off = Vector2.Dot(p - k.at, Across(k)), at = near + Vector2.Dot(p - k.at, k.along) * 2;
                float beyond = Mathf.Abs(off) - k.half;
                if (beyond > 1.1f)
                {
                    // The land carries the bank and runs down from it evenly: the gravel alone stood there as a dam.
                    float bank = Gravel(Brook.Down, Mathf.Clamp(at, 0, Brook.Down.Length - 1.001f), Mathf.Sign(off) * (k.half + 0.7f), k.at + Across(k) * (Mathf.Sign(off) * (k.half + 0.7f)) + k.along * ((at - near) / 2)) - 0.06f;
                    float now = h[z, x] * data.size.y + ground.transform.position.y, held = Mathf.Lerp(bank, now, Ease(1.3f, 6.5f, beyond));
                    if (held > now) (h[z, x], raised) = ((held - ground.transform.position.y) / data.size.y, raised + 1);
                    continue;
                }
                // Its points are a metre apart: the last one above a lip lies as low as the pool below, or the ground came out in front of the fall.
                float bed = Enumerable.Range(-1, Mathf.Abs(off) < k.half + 0.5f ? 4 : 3).Min(n => Gravel(Brook.Down, Mathf.Clamp(at + n * 1.5f, 0, Brook.Down.Length - 1.001f), off, p)) - 0.15f, ends = (bed - ground.transform.position.y) / data.size.y;
                if (h[z, x] > ends) (h[z, x], lowered) = (ends, lowered + 1);
            }
        Debug.Log($"STREAM {lowered} points of the ground lowered under the pools of the steep part, {raised} raised beside them");
        data.SetHeights(x0, z0, h);
    }

    /// How far a place is from the water's edge, negative in the water.
    static float FromWater(Vector2 p)
    {
        float least = float.MaxValue;
        foreach (var run in new[] { Brook.Down, Brook.Up })
            for (int i = 0; i < run.Length; i += 2) least = Mathf.Min(least, (run[i].at - p).magnitude - run[i].half);
        var local = Brook.Local(p);
        return Mathf.Min(least, (new Vector2(local.x / Brook.PoolWide, (local.y - Brook.PoolOut) / Brook.PoolLong).magnitude - 1) * Brook.PoolLong);
    }

    static Vector2 At(TreeInstance t) => new(t.position.x * Landscape.Size - Landscape.Size / 2, t.position.z * Landscape.Size - Landscape.Size / 2);

    /// Nothing grows or lies in the bed and in the hollow. From the camp's shore the fall shows between the trees.
    static void Clear(Vector2 camp)
    {
        var data = ground.terrainData;
        var foot = new Vector3(Brook.Foot.x, Brook.Floor + 6, Brook.Foot.y);
        var eye = new Vector3(camp.x, 2.6f, camp.y);
        var way = new Vector2(foot.x - eye.x, foot.z - eye.z);
        float far = way.magnitude;
        way /= far;
        var before = data.treeInstances;
        int Firs() => data.treeInstances.Count(t => t.prototypeIndex < 3);
        int firs = Firs();
        data.SetTreeInstances(Array.FindAll(before, t =>
        {
            var p = At(t);
            bool fir = t.prototypeIndex < 3;
            if (p.x > West - 10 && p.x < West + 410 && p.y > South - 10 && p.y < South + 530)
            {
                // Over its last two hundred metres it runs through a lane in the wood, and its fan is bare: this is what the camp sees of it.
                if (FromWater(p) < (fir ? Land.Small ? Mathf.Lerp(4, 22, Ease(15, 45, Brook.Local(p).y)) : Mathf.Lerp(2.6f, 38, Ease(-230, -70, p.y - Brook.Mouth.y)) : 1.4f)) return false;
                var local = Brook.Local(p);
                if (Mathf.Abs(local.x) < 27 && local.y > -9 && local.y < 30) return false;
            }
            if (!fir) return true;
            var from = p - camp;
            float along = Vector2.Dot(from, way), aside = Mathf.Abs(from.x * way.y - from.y * way.x);
            if (along < 5 || along > far || aside > 5 + along * 0.006f) return true;
            float top = t.position.y * data.size.y + ground.transform.position.y + 17 * t.heightScale;
            return top < Mathf.Lerp(eye.y, foot.y, along / far);
        }), true);
        FloorBuilder.Regrow(data, before);
        Debug.Log($"STREAM cleared {firs - Firs()} firs of {firs}, {before.Length - data.treeInstances.Length} trees and rocks");
    }

    /// Young firs hold on along the edge beside the fall. They are no trees of the terrain's: those stand on its ground, which lies deep below this rock.
    static void Firs()
    {
        Physics.SyncTransforms();
        int i = 0;
        foreach (var (right, back, size) in new[] { (4.1f, 1.2f, 0.22f), (5.2f, 0.4f, 0.17f), (6.6f, 2, 0.27f), (9.4f, 1.5f, 0.2f), (-4.7f, 0.3f, 0.14f), (-5.8f, 2, 0.28f), (-8.3f, 1, 0.16f), (-12.4f, 3, 0.3f),
            // Grown ones along the shoulders: from the camp the rock's outline was a clean trapezoid against the mountain.
            (13.6f, 3.5f, 0.42f), (16.2f, 5, 0.62f), (18.4f, 3.2f, 0.5f), (21.5f, 5.5f, 0.75f), (25, 4, 0.58f), (-14.8f, 5.5f, 0.55f), (-17.3f, 3.6f, 0.44f), (-19.8f, 5.8f, 0.7f), (-23.4f, 4.2f, 0.6f), (-27, 6, 0.8f) })
        {
            var p = Brook.Place(right, Brook.WallAt(right) - back);
            if (!Physics.Raycast(new Vector3(p.x, Brook.Lip + 46, p.y), Vector3.down, out var rock, 70) || rock.normal.y < 0.5f) continue;
            var fir = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/fir_{"abc"[i++ % 3]}_look.prefab"), root);
            fir.name = "Young fir";
            fir.transform.SetPositionAndRotation(rock.point + Vector3.down * 0.15f, Quaternion.Euler(0, right * 57, 0));
            fir.transform.localScale = new Vector3(size * 1.15f, size, size * 1.15f);
        }
        Debug.Log($"STREAM firs {i}");
    }

    /// Alders follow the water up from the lake, light green before the dark wood: from the camp they are the mark of the brook. On the fan they stand behind it, further up on both sides.
    /// Their crowns begin at a man's knee: none reaches over the path, and the bank one casts into a pool from stays open.
    static void Alders()
    {
        var kinds = "abc".Select(c => Forest.Tree("alder_" + c)).ToArray();
        // How far each reaches out, its whole crown and what of it hangs lower than a man can walk under.
        var reach = kinds.Select(k => Reaches(k, 1)).ToArray();
        Debug.Log("STREAM alders reach " + string.Join(", ", reach.Select(r => $"{r.crown:0.0} low {r.low:0.0}")));
        var own = new System.Random(41);
        float Any(float a, float b) => a + (b - a) * (float)own.NextDouble();
        var grown = new List<(Vector2 at, float crown, int bush)>();
        var path = Object.FindAnyObjectByType<GroundCover>().trodden.Select(c => ((Vector2)c + Vector2.one / 2) / 2).ToArray();
        var pools = Brook.Down.Where(k => k.deep > 0.5f && k.half > 1.5f && k.speed < 1.2f).ToArray(); // as in Holding
        float end = Brook.Down[^1].s;
        int bush = 0, alone = 0;
        bool Grow(Vector2 p, float size, bool behind)
        {
            int kind = own.Next(3);
            float crown = reach[kind].crown * size, turn = Any(0, 360);
            bool stony = Brook.Gravel(p) > 0.6f; // floods let no bush grow old there, only a few young ones by themselves
            if (stony && (size > 0.6f || alone >= 6)) return false;
            if (FromWater(p) < 1.6f || grown.Exists(g => (g.at - p).magnitude < (g.crown + crown) * (g.bush == bush && !stony ? 0.25f : 0.6f))) return false;
            if (Shuts(p, crown)) return false;
            if (path.Any(q => (q - p).magnitude < reach[kind].low * size + 0.4f)) return false;
            if (pools.Any(q => (q.at - p).magnitude < q.half + (behind ? crown * 0.7f : 9))) return false;
            if (stony) alone++;
            grown.Add((p, crown, bush));
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(kinds[kind], root);
            tree.name = "Alder";
            tree.transform.SetPositionAndRotation(Rooted(p, size, 0.05f), Quaternion.Euler(0, turn, 0));
            tree.transform.localScale = Vector3.one * size;
            var stem = tree.GetComponent<CapsuleCollider>();
            if (size < 0.6f) Object.DestroyImmediate(stem); // one pushes through
            else (stem.height, stem.center) = (4, Vector3.up * 2); // the stems part above that
            return true;
        }
        // Bushes of all ages with uneven gaps, most of them where it is wet by the lake: one old alder, one or two half grown behind it, and the young round its foot down to the water. All of one size and one distance they were an orchard.
        for (float up = end - Brook.Down[^26].s; up < Mathf.Min(330, end - 30) && grown.Count < 74; up += up < 110 ? Any(12, 20) : Any(16, 35))
        {
            bool behind = up < 100 || own.Next(3) > 0, begun = false;
            float size = Any(1.15f, 1.45f);
            for (int go = 0; go < 12 && !begun; go++)
            {
                var k = Brook.Down.First(d => d.s >= end - up - Any(0, 6));
                var out_ = Across(k);
                var away = out_ * Mathf.Sign(Vector2.Dot(out_, (Land.Small ? k.at : Brook.Mouth) - new Vector2(1036, 52))) * (behind ? 1 : -1); // from the camp
                var heart = k.at + away * (k.half + Any(3, 7));
                if (!(begun = Grow(heart, size, behind))) continue;
                float wide = grown[^1].crown;
                int half = own.Next(1, 3), all = up < 110 ? own.Next(6, 9) : own.Next(3, 5);
                for (int n = 1, tries = 0; n < all && tries < 40; tries++)
                {
                    bool young = n > half;
                    var side = (Vector2)(Quaternion.Euler(0, 0, Any(-100, 100)) * (young ? -away : away)); // the small ones towards the water, the larger behind
                    if (Grow(heart + side * (wide * Any(0.35f, 0.9f)), young ? Any(0.3f, 0.6f) : Any(0.7f, 0.95f), behind)) n++;
                }
            }
            if (!begun) Grow(Brook.Down.First(d => d.s >= end - up) is var by ? by.at + Across(by) * Mathf.Sign(Vector2.Dot(Across(by), Brook.Mouth - new Vector2(1036, 52))) * (by.half + Any(1.6f, 6)) : default, Any(0.3f, 0.5f), true);
            bush++;
        }
        Debug.Log($"STREAM alders in {bush} bushes, {grown.Count(g => (g.at - Brook.Mouth).magnitude < 110)} near the lake");
        Debug.Log($"STREAM alders {grown.Count}");
    }

    /// Metres from its stem to where a tree of this size ends, and to where the end of it hangs that is lower than a man can walk under.
    static (float crown, float low) Reaches(GameObject tree, float size)
    {
        var points = tree.GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("LOD0")).sharedMesh.vertices.Select(v => tree.transform.InverseTransformPoint(v) * size).ToArray();
        float Out(IEnumerable<Vector3> at) => at.Select(v => new Vector2(v.x, v.z).magnitude).DefaultIfEmpty().Max();
        return (Out(points), Out(points.Where(v => v.y < 2.4f)));
    }

    /// Whether a tree would stand in the way of whoever fishes the brook of the small land: round the feet, behind for the line, before eight metres of water up and down, or, near by, before the fall.
    static bool Shuts(Vector2 p, float crown) => Land.Small && PlacesBuilder.Casts.Any(q =>
    {
        float To(Vector2 end) { var way = end - q; return (q + way * Mathf.Clamp01(Vector2.Dot(p - q, way) / way.sqrMagnitude) - p).magnitude; }
        if ((q - p).magnitude < 4 + crown) return true;
        int by = Enumerable.Range(0, Brook.Down.Length).OrderBy(i => (Brook.Down[i].at - q).sqrMagnitude).First();
        var back = (q - Brook.Down[by].at).normalized;
        if (To(q + back * 12) < crown + 1.5f || To(q + (Brook.Foot - q).normalized * 18) < crown * 0.8f) return true;
        return Enumerable.Range(-4, 9).Any(i => To(Brook.Down[Mathf.Clamp(by + i * 4, 0, Brook.Down.Length - 1)].at) < crown * 0.8f);
    });

    /// 1 where the brook comes down its steep part.
    static float Wooded(float s) => Ease(13, 20, s) * (Land.Small ? Ease(36, 28, s) : Ease(80, 68, s));
    static Brook.Node Beside(Vector2 p)
    {
        var best = Brook.Down[0];
        for (int i = 1; i < 176; i++) if ((Brook.Down[i].at - p).sqrMagnitude < (best.at - p).sqrMagnitude) best = Brook.Down[i];
        return best;
    }

    /// There it runs through a copse: alders lean over it from the banks, young spruces stand behind them, and one sees the falls in pieces between leaves. Bare, it was a heap of gravel with water down its front.
    /// The way up beside the falls (Ways) stays free, and over the water nothing hangs lower than a cast.
    static void Copse()
    {
        var own = new System.Random(67);
        float Any(float a, float b) => a + (b - a) * (float)own.NextDouble();
        GameObject[] Kinds(string tree, string end) => "abc".Select(c => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/{tree}_{c}{end}.prefab")).ToArray();
        GameObject[] alders = Kinds("alder", ""), bushes = Kinds("alder", "_look"), firs = Kinds("fir", "_look");
        var way = rows.Select(i => Brook.Down[i].at + Across(Brook.Down[i]) * (inside[i] * (Brook.Down[i].half + 0.35f))).ToArray();
        var path = Object.FindAnyObjectByType<GroundCover>().trodden.Select(c => ((Vector2)c + Vector2.one / 2) / 2).ToArray();
        var grown = new List<(Vector2 at, float crown)>();
        int spruces = 0, cast = 0;
        float until = 0;
        for (float s = 15; s < 78; s += Any(0.35f, 0.7f))
        {
            var k = Brook.Down[(int)(s * 2)];
            bool fir = own.Next(5) < 2;
            float size = fir ? Any(0.12f, 0.34f) : Any(0.35f, 0.9f);
            var p = k.at + Across(k) * ((own.Next(2) * 2 - 1) * (k.half + (fir ? Any(2.5f, 9) : Any(0.8f, 4.5f))));
            int kind = own.Next(3);
            var model = (fir ? firs : size < 0.6f ? bushes : alders)[kind];
            var (crown, low) = Reaches(model, size);
            if (FromWater(p) < low * 0.8f || way.Any(w => (w - p).magnitude < low + 0.3f) || path.Any(w => (w - p).magnitude < low + 0.4f) || grown.Any(g => (g.at - p).magnitude < (g.crown + crown) * 0.42f) || Shuts(p, crown)) continue;
            grown.Add((p, crown));
            if (fir) spruces++;
            var tree = (GameObject)PrefabUtility.InstantiatePrefab(model, root);
            tree.name = fir ? "Young fir" : "Bank alder"; // not "Alder": in the shade of those fish lie (Holding)
            tree.transform.SetPositionAndRotation(Rooted(p, size, 0.1f), Quaternion.Euler(0, Any(0, 360), 0));
            tree.transform.localScale = Vector3.one * size;
            foreach (var r in tree.GetComponentsInChildren<MeshRenderer>()) if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) cast += r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
            var levels = tree.GetComponent<LODGroup>();
            until = Mathf.Max(until, levels.size * size * QualitySettings.lodBias / (levels.GetLODs()[2].screenRelativeTransitionHeight * 1.155f)); // at 60 degrees
            if (tree.TryGetComponent(out CapsuleCollider stem)) (stem.height, stem.center) = (4, Vector3.up * 2);
        }
        Debug.Log($"STREAM copse at the falls: {grown.Count - spruces} alders, {spruces} spruces, their shadows {cast} triangles a map, the last of them {until:0} m off; the path comes to {path.Min(w => FromWater(w)):0.0} m from the water");
    }

    static void Paint()
    {
        var data = ground.terrainData;
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float cell = Landscape.Size / res, half = Landscape.Size / 2;
        int x0 = (int)((West + half) / cell), z0 = (int)((South + half) / cell), wide = (int)(390 / cell), deep = (int)(520 / cell);
        var paint = data.GetAlphamaps(x0, z0, wide, deep);
        for (int z = 0; z < deep; z++) // the terrain answers on this thread only
        {
            for (int x = 0; x < wide; x++)
            {
                var p = new Vector2((x0 + x + 0.5f) * cell - half, (z0 + z + 0.5f) * cell - half);
                var local = Brook.Local(p);
                float off = FromWater(p), patch = Noise(p.x / 5, p.y / 5), mouth = Ease(40, 10, (p - Brook.Mouth).magnitude), fan = Brook.Gravel(p);
                void Put(int layer, float amount)
                {
                    if (amount <= paint[z, x, layer]) return;
                    float keep = (1 - amount) / Mathf.Max(1e-4f, 1 - paint[z, x, layer]);
                    for (int l = 0; l < layers; l++) paint[z, x, l] = l == layer ? amount : paint[z, x, l] * keep;
                }
                // Green banks, ferns and litter in the shade of the hollow, gravel at the water.
                if (off < 9) { Put(Grass, 0.8f * Ease(9, 3, off) * Ease(0.25f, 0.5f, patch)); Put(Litter, 0.85f * Wooded(Beside(p).s) * Ease(8, 5, off) * Ease(2.6f, 3.6f, off) * Ease(0.55f, 0.45f, patch)); }
                // The hollow before the fall: moss and grass with litter blown together in heaps, running out unevenly.
                float hollow = Ease(1.15f, 0.65f, new Vector2(local.x / 27, (local.y - 13) / 22).magnitude + (Noise(p.x / 8 + 40, p.y / 8) - 0.5f) * 0.9f), heap = Noise(p.x / 3.7f, p.y / 3.7f + 60) * 0.6f + patch * 0.4f;
                if (hollow > 0)
                {
                    float slide = Ease(30, 36, data.GetSteepness((p.x + half) / data.size.x, (p.y + half) / data.size.z)); // beside the wall lies what fell from it, and no turf holds on that
                    Put(Pebble, 0.95f * slide);
                    hollow *= 1 - slide;
                    Put(Grass, 0.85f * hollow);
                    Put(Litter, 0.85f * hollow * Ease(0.43f, 0.58f, heap));
                }
                if (Mathf.Abs(local.x) < 30 && local.y > -6 && local.y < 34)
                {
                    Put(Pebble, 0.9f * Ease(5, 1.5f, off + patch * 2));
                    if (Mathf.Abs(local.x) < 20 && local.y < Brook.WallAt(local.x) + 5) Put(Rock, 1);
                }
                // Under the gravel that thins out over the bank the meadow begins already, so that its tufts come up between the stones.
                Put(Pebble, Ease(1.5f + mouth * 5 + fan * 9, 0.1f + mouth * 3 + fan * 4, off + (patch - 0.5f) * (1.6f + fan * 11)));
                if (mouth < 0.5f && off is > 0.5f and < 4 && local.y > 30) Put(Grass, 0.75f * Ease(1, 2, off + (patch - 0.5f))); // nearer, tufts stood in the water and the wood's twigs lay across the gravel
                if (local.y < 3 && local.y > -70 && off < 4) Put(Cliff, 0.95f * Ease(3.5f, 1.5f, off));
                // Litter does not lie on a steep bank.
                if (off < 14) Put(Cliff, Ease(27, 35, data.GetSteepness((p.x + half) / data.size.x, (p.y + half) / data.size.z)) * (1 - 0.9f * Wooded(Beside(p).s))); // in the copse roots hold earth and fern there: bare, it was a white crust between moss and shingle
                // Only in the copse beside the falls: roots hold it there, moss, fern and fallen leaves down to the boulders.
                if (off is > 0.2f and < 13 && Wooded(Beside(p).s) * Ease(0.2f, 0.7f, off) * Ease(13, 8, off) * Ease(56, 44, data.GetSteepness((p.x + half) / data.size.x, (p.y + half) / data.size.z)) is > 0 and var wood) { Put(Grass, 0.95f * wood * Ease(0.5f, 0.6f, heap)); Put(Litter, 0.95f * wood * Ease(0.6f, 0.5f, heap)); }
            }
        }
        data.SetAlphamaps(x0, z0, paint);
    }

    // ---------------------------------------------------------------- how it looks

    internal static Material Make(string name, string shader)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        EditorUtility.SetDirty(m);
        void Done() { HDMaterial.ValidateMaterial(m); m.shader = Shader.Find(shader); }
        finish.Add(Done);
        return m;
    }
    internal static readonly List<Action> finish = new();

    internal static Texture2D Picture(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new System.IO.FileNotFoundException(path);

    internal static Material StoneSkin(string name, string picture)
    {
        var m = Make(name, "WildCamping/WetBed");
        m.SetTexture("_BaseColorMap", Picture(picture + "_d.jpg"));
        m.SetTexture("_NormalMap", Picture(picture + "_n.jpg"));
        m.SetFloat("_Smoothness", 0.25f);
        m.enableInstancing = true;
        finish.Add(() => m.SetTexture("_StreamNoise", Ripples()));
        return m;
    }

    static void Skins()
    {
        finish.Clear();
        bedSkin = StoneSkin("bed", "Assets/Art/Ground/pebble");
        bedSkin.SetFloat("_NormalScale", 1.3f);
        bedSkin.SetFloat("_Thickness", 0.5f); // gravel, see WetBed.hlsl
        const string gravel = "Assets/Art/Stream/gravel.png"; // Tools/make_gravel.py
        var picture = (TextureImporter)AssetImporter.GetAtPath(gravel);
        if (picture.sRGBTexture)
        {
            (picture.sRGBTexture, picture.anisoLevel, picture.textureCompression) = (false, 4, TextureImporterCompression.CompressedHQ);
            picture.SaveAndReimport();
        }
        bedSkin.SetTexture("_HeightMap", Picture(gravel)); // red: how far into the meadow each stone stays, blue: which stand out of the moss (WetBed.hlsl)
        waterSkin = Make("water", "WildCamping/Stream");
        waterSkin.SetFloat("_SurfaceType", 1);
        waterSkin.SetFloat("_BlendMode", 0);
        waterSkin.SetFloat("_EnableBlendModePreserveSpecularLighting", 0);
        waterSkin.SetFloat("_ReceivesSSRTransparent", 1);
        waterSkin.SetFloat("_TransparentDepthPrepassEnable", 1);
        waterSkin.SetFloat("_Smoothness", 0.95f);
        waterSkin.SetTexture("_HeightMap", Picture("Assets/Art/Ground/pebble_m.jpg")); // the water's edge runs round the pebbles of the bed (StreamWater.hlsl)
        wallSkin = Make("wall", "WildCamping/WetWall");
        foreach (var f in finish) f();
        finish.Clear();
        waterSkin.SetTexture("_StreamNoise", Ripples());
        waterSkin.SetTexture("_FallWater", Picture("Assets/Art/Stream/fall.png"));
        foreach (var map in new[] { "_GroundNoise", "_GroundShape", "_GroundCrag" }) wallSkin.SetTexture(map, ground.materialTemplate.GetTexture(map));
        wallSkin.SetTexture("_Speck", AssetDatabase.LoadAssetAtPath<Texture2D>(Cover + "boulder_grain.jpg")); // imported by Forest.Boulder
        const string skin = "Assets/Art/Climb/fall_wall_n.png";
        var laid = (TextureImporter)AssetImporter.GetAtPath(skin);
        if (laid.sRGBTexture)
        {
            (laid.sRGBTexture, laid.alphaIsTransparency, laid.wrapMode, laid.anisoLevel, laid.textureCompression) = (false, false, TextureWrapMode.Clamp, 4, TextureImporterCompression.CompressedHQ);
            laid.SaveAndReimport();
        }
        wallSkin.SetTexture("_NormalMapOS", AssetDatabase.LoadAssetAtPath<Texture2D>(skin));
        foreach (var layer in new[] { "Rock", "Cliff" })
            foreach (var map in new[] { "D", "N", "M" }) wallSkin.SetTexture($"_{layer}{map}", Picture($"Assets/Art/Ground/{layer.ToLower()}_{map.ToLower()}.jpg"));
    }

    static Material Air(string name, bool sheets)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("WildCamping/Fall")), path);
        m.SetTexture("_StreamNoise", Ripples());
        const string torn = "Assets/Art/Stream/fall.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(torn);
        if (importer.sRGBTexture)
        {
            (importer.sRGBTexture, importer.alphaIsTransparency, importer.anisoLevel, importer.textureCompression) = (false, false, 4, TextureImporterCompression.CompressedHQ);
            importer.SaveAndReimport();
        }
        m.SetTexture("_FallWater", Picture(torn));
        if (sheets) m.EnableKeyword("SHEETS"); else m.DisableKeyword("SHEETS");
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Repeats. Red and green: slope of ripples, blue: cloudy height, alpha: foam as a net of bubbles that tears where it is thin.
    internal static Texture2D Ripples()
    {
        const string path = World + "ripples.asset";
        const int n = 512;
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) is { } made) return made;
        static float Hash(int x, int y, int seed)
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            h = (h ^ (h >> 16)) * 2246822519;
            return (h ^ (h >> 15)) / (float)uint.MaxValue;
        }
        static float Cloud(float u, float v, int from, int to, int seed, float keep)
        {
            float sum = 0, amp = 0.5f, all = 0;
            for (int wrap = from; wrap <= to; wrap *= 2, amp *= keep)
            {
                float x = Mathf.Repeat(u, 1) * wrap, y = Mathf.Repeat(v, 1) * wrap;
                int i = (int)x, j = (int)y;
                x = Mathf.SmoothStep(0, 1, x - i); y = Mathf.SmoothStep(0, 1, y - j);
                float P(int a, int b) => Hash((i + a) % wrap, (j + b) % wrap, seed * 64 + wrap);
                sum += amp * Mathf.Lerp(Mathf.Lerp(P(0, 0), P(1, 0), x), Mathf.Lerp(P(0, 1), P(1, 1), x), y);
                all += amp;
            }
            return sum / all;
        }
        // Bubbles of all sizes, one to a cell: 1 on top of each, 0 at its rim and between them. The walls between cells were a net of straight threads, like a football goal's.
        static float Beads(float u, float v, int wrap, int seed)
        {
            float x = Mathf.Repeat(u, 1) * wrap, y = Mathf.Repeat(v, 1) * wrap, top = 0;
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
            for (int b = -1; b <= 1; b++)
                for (int a = -1; a <= 1; a++)
                {
                    int p = (i + a + wrap) % wrap, q = (j + b + wrap) % wrap;
                    float dx = i + a + Hash(p, q, seed) - x, dy = j + b + Hash(p, q, seed + 1) - y, size = Hash(p, q, seed + 2), r = 0.22f + 0.6f * size * size;
                    top = Mathf.Max(top, 1 - (dx * dx + dy * dy) / (r * r));
                }
            return top;
        }
        var high = new float[n * n];
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float c = Cloud(x / (float)n, y / (float)n, 4, 64, 1, 0.55f); high[y * n + x] = 1 - Mathf.Abs(c - 0.5f) * 2.2f; } });
        var pixels = new Color32[n * n];
        Parallel.For(0, n, y =>
        {
            for (int x = 0; x < n; x++)
            {
                float At(int a, int b) => high[(b + n) % n * n + (a + n) % n];
                float u = x / (float)n, v = y / (float)n, dx = (At(x + 2, y) - At(x - 2, y)) * 5, dy = (At(x, y + 2) - At(x, y - 2)) * 5;
                float bend = (Cloud(u, v, 8, 32, 5, 0.5f) - 0.5f) * 0.06f, patch = Cloud(u, v, 4, 32, 3, 0.6f);
                float beads = Mathf.Max(Beads(u + bend, v - bend, 31, 11), Mathf.Max(0.9f * Beads(u - bend, v + bend, 59, 17), 0.8f * Beads(u + bend, v + bend, 113, 23)));
                float foam = Mathf.Clamp01(patch * 1.25f - 0.28f + 0.42f * beads);
                pixels[y * n + x] = new Color32((byte)(255 * Mathf.Clamp01(0.5f + dx)), (byte)(255 * Mathf.Clamp01(0.5f + dy)), (byte)(255 * Cloud(u, v, 4, 64, 2, 0.6f)), (byte)(255 * foam));
            }
        });
        made = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        made.SetPixels32(pixels);
        made.Apply();
        AssetDatabase.CreateAsset(made, path);
        return made;
    }

    // ---------------------------------------------------------------- meshes

    internal class Shape
    {
        public readonly List<Vector3> points = new(), normals = new();
        public readonly List<Vector2> uvs = new();
        public readonly List<Vector4> tangents = new();
        public readonly List<Color> colours = new();
        public readonly List<int> faces = new();

        /// A sheet of `across` points a row, the first row at `first`, seen from the side `up` is on.
        public void Weave(int first, int rows, int across, bool flip = false)
        {
            for (int j = 1; j < rows; j++)
                for (int i = 1; i < across; i++)
                {
                    int k = first + j * across + i;
                    faces.AddRange(flip ? new[] { k - across - 1, k, k - 1, k - across - 1, k - across, k } : new[] { k - across - 1, k - 1, k, k - across - 1, k, k - across });
                }
        }

        public Mesh Save(string name)
        {
            var m = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(points);
            m.SetUVs(0, uvs);
            m.SetColors(colours);
            m.SetTriangles(faces, 0);
            if (normals.Count > 0) m.SetNormals(normals); else m.RecalculateNormals();
            if (tangents.Count > 0) m.SetTangents(tangents); else m.RecalculateTangents();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, World + name + ".asset");
            return m;
        }
    }

    internal static Renderer Put(Transform parent, string name, Mesh mesh, Material skin, bool shadow)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = skin;
        r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return r;
    }

    internal static LODGroup Levels(Transform on, params (float until, Renderer[] looks)[] levels)
    {
        var group = on.gameObject.AddComponent<LODGroup>();
        group.SetLODs(levels.Select(l => new LOD(l.until, l.looks)).ToArray());
        group.RecalculateBounds();
        return group;
    }

    // ---------------------------------------------------------------- bed and water

    /// 1 where thin quick water runs over stones, 0 in a glide or a pool.
    static float Riffle(in Brook.Node k) => Ease(0.36f, 0.24f, k.deep) * Ease(0.55f, 1.1f, k.pace);

    /// Splits a run into pieces that are drawn or left out on their own.
    static void Reach(string name, Brook.Node[] run)
    {
        const int piece = 56; // nodes of half a metre
        for (int from = 0, i = 0; from < run.Length - 1; from += piece, i++)
        {
            int to = Mathf.Min(from + piece, run.Length - 1);
            if (run.Length - 1 - to < 10) to = run.Length - 1;
            var part = new GameObject($"{name} {i}").transform;
            part.SetParent(root, false);
            string key = $"{name.ToLower()}_{i}";
            var bed = Bed(run, from, to, 1, 23).Save(key + "_bed");
            var near = Put(part, "rock bed", bed, bedSkin, false);
            near.gameObject.AddComponent<MeshCollider>().sharedMesh = bed;
            var water = Put(part, "water", Water(run, from, to, 0.5f, 41).Save(key + "_water"), waterSkin, false);
            var midWater = Put(part, "mid water", Water(run, from, to, 1, 11).Save(key + "_water_mid"), waterSkin, false);
            coarse = true;
            var farBed = Put(part, "far bed", Bed(run, from, to, 2, 15).Save(key + "_bed_far"), bedSkin, false);
            var farWater = Put(part, "far water", Water(run, from, to, run[to].fan > 0.5f ? 1.5f : run == Brook.Up ? 2 : 3, run[to].fan > 0.5f ? 7 : run == Brook.Up ? 9 : 4).Save(key + "_water_far"), waterSkin, false);
            coarse = false;
            // White water on a steep slope is seen from the lake, a quiet reach only from its banks.
            float steep = (run[from].level - run[to].level) / (run[to].s - run[from].s);
            Levels(part, (0.8f, new[] { near, water }), (0.28f, new[] { near, midWater }), (steep > 0.2f || run[to].fan > 0.5f ? 0.012f : 0.06f, new[] { farBed, farWater }));
            if (to == run.Length - 1) break;
        }
    }

    /// The node whose water stands at a place beside node i: the edge of a step is never a straight line across.
    static Brook.Node Ragged(Brook.Node[] run, float i, float off) => Ragged(run, i, off, out _);
    /// `at`: which place along the run that is.
    static Brook.Node Ragged(Brook.Node[] run, float i, float off, out float at)
    {
        var k = Between(run, i);
        at = Brook.Ragged(run, i, k.s, k.sills, off);
        int low = (int)at;
        (k.level, k.hole, k.deep, k.drop) = (Brook.Between(run[low], run[low + 1], at - low) + Stair(run, at), Mathf.Lerp(run[low].hole, run[low + 1].hole, at - low), Mathf.Lerp(run[low].deep, run[low + 1].deep, at - low), Mathf.Lerp(run[low].drop, run[low + 1].drop, at - low));
        return k;
    }

    static Brook.Node Between(Brook.Node[] run, float i)
    {
        int a = Mathf.Min((int)i, run.Length - 2);
        float t = i - a;
        Brook.Node k = run[a], n = run[a + 1];
        (k.at, k.along, k.s) = (Vector2.Lerp(k.at, n.at, t), Vector2.Lerp(k.along, n.along, t).normalized, Mathf.Lerp(k.s, n.s, t));
        k.lift = 0; // it is in the level below
        (k.pace, k.laid) = (Mathf.Lerp(k.pace, n.pace, t), Mathf.Lerp(k.laid, n.laid, t));
        (k.sills, k.hole) = (Mathf.Lerp(k.sills, n.sills, t), Mathf.Lerp(k.hole, n.hole, t));
        (k.level, k.half, k.deep, k.speed, k.drop) = (Brook.Between(k, n, t) + Stair(run, i), Mathf.Lerp(k.half, n.half, t), Mathf.Lerp(k.deep, n.deep, t), Mathf.Lerp(k.speed, n.speed, t), Mathf.Lerp(k.drop, n.drop, t));
        return k;
    }

    /// How high the water of the lower run stands at each node, and just after it: they differ where a row of boulders holds it back.
    static float[] stands = new float[0], after = new float[0];
    static Vector2[] pools; // the two as Brook wants them
    static readonly List<(int pool, Vector3 at)> drawn = new(); // points of the water's mesh in the cascades, for Agree
    static readonly HashSet<int> level = new(); // nodes of its pools
    static readonly Dictionary<int, float> inside = new(); // the bank of each fall on which one walks up
    static bool coarse; // for the meshes seen from afar, whose points lie further apart than the stairs

    /// A steep brook has no sloping water: it is pools that lie level, two metres long and more, and between them it falls over a lip; ours goes down one in two below the pool, so its lips are 0.3 to 1.2 m. The gravel follows them, and Dig the ground under it.
    static void Lay()
    {
        var run = Brook.Down;
        (stands, after) = (run.Select(k => k.level).ToArray(), run.Select(k => k.level).ToArray());
        rows.Clear();
        level.Clear();
        int last = 0;
        for (int i = 8; i < run.Length - 4; i++)
        {
            float now = after[i - 1];
            bool falls = Enumerable.Range(i - 1, 5).Any(n => Cascade(run, n));
            if (!falls) now = run[i].level + Mathf.Max(0, now - run[i - 1].level - 0.06f); // what is left runs off
            stands[i] = after[i] = Mathf.Max(now, run[i].level);
            if (falls && run[i].step <= 0 || stands[i] > run[i].level + 0.02f) level.Add(i);
            float fall = stands[i] - run[i + 2].level;
            if (!falls || run[i].step > 0 || i - last < 4 || fall < Mathf.Lerp(0.5f, 1, Noise(i * 0.7f, 8) * 1.6f - 0.3f)) continue;
            after[i] = Mathf.Max(run[i + 1].level, stands[i] - Mathf.Min(fall, 1.2f));
            if (stands[i] - after[i] < 0.25f) { after[i] = stands[i]; continue; }
            rows.Add(i);
            last = i;
        }
        // Half filled up and half cut in: only filled up, the brook ran along the top of a dam.
        var order = rows.OrderBy(i => i).ToArray();
        for (int n = 1; n < order.Length; n++)
        {
            var pool = Enumerable.Range(order[n - 1] + 1, order[n] - order[n - 1]);
            float lower = pool.Max(i => stands[i] - run[i].level) / 2;
            after[order[n - 1]] -= lower;
            foreach (int i in pool) { stands[i] -= lower; if (i < order[n]) after[i] -= lower; }
        }
        Brook.Pools = pools = stands.Zip(after, (x, y) => new Vector2(x, y)).ToArray();
        // The side of each row on which one walks up beside it, see Ways.
        inside.Clear();
        float turned = 1;
        foreach (int i in rows.OrderBy(i => i))
        {
            Vector2 came = run[Mathf.Max(0, i - 10)].along, goes = run[Mathf.Min(run.Length - 1, i + 10)].along;
            if (Mathf.Abs(came.x * goes.y - came.y * goes.x) > 0.2f) turned = Mathf.Sign(Vector2.Dot(Across(run[i]), goes - came)); // else it stays where the last row had it
            inside[i] = turned;
        }
        Debug.Log($"STREAM {rows.Count} falls between level pools: {string.Join(" ", rows.OrderBy(i => i).Select(i => $"{run[i].s:0.0}m {stands[i] - after[i]:0.00}"))}; most filled up {run.Select((k, i) => stands[i] - k.level).Max():0.00} m");
    }

    /// How far the water that is drawn stands above the height that float, feet and fish are told, pool by pool: by the brook's own slope, and with the pools.
    static void Agree()
    {
        var order = rows.OrderBy(i => i).ToArray();
        string Of(IEnumerable<float> all) { var o = all.OrderBy(x => x).ToArray(); return o.Length == 0 ? "none" : $"{o[o.Length / 2] * 100:0} ({o[o.Length / 10] * 100:0} to {o[o.Length * 9 / 10] * 100:0})"; }
        foreach (var pool in drawn.GroupBy(d => d.pool).OrderBy(g => g.Key))
        {
            var known = pool.Select(d => (d.at.y, level: Brook.Level(d.at), dip: Brook.Dip(d.at))).Where(d => !float.IsNaN(d.level)).ToArray();
            Debug.Log($"STREAM pool {Brook.Down[order[pool.Key - 1]].s:0.0} to {(pool.Key < order.Length ? Brook.Down[order[pool.Key]].s : 99):0.0} m: drawn above the slope {Of(known.Select(d => d.y - d.level - d.dip))} cm, above what Brook tells {Of(known.Select(d => d.y - d.level))} cm, {known.Length} points");
        }
    }

    /// Where the brook falls in cascades (Brook.Lay: no Stairs there) the water runs between boulders too, row behind row.
    static bool Cascade(Brook.Node[] run, int i) => run == Brook.Down && run[i].drop > 0.2f && run[i].sills == 0 && run[i].fan < 0.5f;

    /// How much higher than on Brook's slope the water stands at a place.
    static float Stair(Brook.Node[] run, float at)
    {
        if (run != Brook.Down || stands.Length != run.Length) return 0;
        float Lift(float at) => Brook.Stands(at) - Brook.Between(run[Mathf.Clamp((int)at, 0, run.Length - 2)], run[Mathf.Clamp((int)at, 0, run.Length - 2) + 1], at - Mathf.Clamp((int)at, 0, run.Length - 2));
        return coarse ? Enumerable.Range(-3, 7).Average(n => Lift(Mathf.Clamp(at + n, 0, run.Length - 1.001f))) : Lift(at);
    }
    const float Edge = Brook.Edge;

    /// The place along the run where the water stands that belongs to line `at` of a mesh: its lines follow the uneven lips, or each was torn into teeth.
    static float Along(Brook.Node[] run, float at, float off)
    {
        if (run != Brook.Down || rows.Count == 0) return at;
        float near = 0;
        for (int j = Mathf.Max(0, (int)at - 6); j <= (int)at + 7; j++) if (rows.Contains(j)) near = Mathf.Max(near, Ease(6, 2.5f, Mathf.Abs(at - j)));
        if (near == 0) return at;
        float i = at;
        for (int n = 0; n < 10; n++) { Ragged(run, i, off, out float place); // to within Edge, or a rag of the upper pool hangs over the lip
            i = Mathf.Clamp(i + at - place, 0, run.Length - 1.001f); }
        return Mathf.Lerp(at, i, near);
    }

    /// The lines across of a mesh: where a pool ends one at its lip and one just past it.
    static List<float> Lines(Brook.Node[] run, int from, int to, Func<float, float> every, float past = Edge)
    {
        var lines = new List<float>();
        for (float at = from; at < to; at += every(at)) lines.Add(at);
        lines.Add(to);
        if (run == Brook.Down && !coarse) foreach (int j in rows) if (j >= from && j < to) { lines.RemoveAll(l => Mathf.Abs(l - j) < 0.2f && l != from && l != to); lines.AddRange(new[] { j, j + past }); }
        return lines.Distinct().OrderBy(l => l).ToList();
    }

    static Vector2 Across(in Brook.Node k) => new(k.along.y, -k.along.x);

    /// Vertex blue of gravel and stones for WetBed.hlsl, `under` metres below the water: soaked from `reach` above it down, then deeper and deeper.
    /// The shader makes the curve of it: a curve in the vertices was a band as wide as the triangles.
    internal static float Damp(float under, float reach) => under < 0 ? 0.5f * Mathf.InverseLerp(-reach - 0.04f, -0.04f, under) : 0.5f + 0.5f * Mathf.Clamp01(under / 0.5f);

    const float Bank = 2.9f; // metres that the gravel reaches out from the water's edge

    /// Where the points of the bed lie from the middle out: close together at the water's edge, where wet gravel turns dry within a hand or two.
    static float Lay(float t, float half) => t < 0.36f ? Mathf.Lerp(0, half - 0.4f, t / 0.36f) : t < 0.73f ? Mathf.Lerp(half - 0.4f, half + 0.4f, (t - 0.36f) / 0.37f) : Mathf.Lerp(half + 0.4f, half + Bank, (t - 0.73f) / 0.27f);

    /// The seams that Lies reads for the fish, for the shader to lay foam in.
    static float Seam(Vector2 p, float level) => Lies.Seam(q => float.IsNaN(Brook.Level(q)) ? float.NaN : Brook.Drift(q).magnitude, new Vector3(p.x, level, p.y));

    /// The gravel beside place i of a run as it is seen and stood on. Brook.Cross ends at the water like a kerb, and so ruler-straight; a beach of one in six takes its place, whose unevenness lets the waterline wander half a metre in and out.
    static float Gravel(Brook.Node[] run, float i, float off, Vector2 p) => Gravel(run, i, off, p, out _, out _);
    /// `shore`: the height of the water that this gravel belongs to, `spray`: how much of a fall's spray it gets.
    static float Gravel(Brook.Node[] run, float i, float off, Vector2 p, out float shore, out float spray)
    {
        spray = 0;
        var here = Ragged(run, i, off, out float place);
        shore = here.level;
        float out_ = Mathf.Abs(off) - here.half, y = Brook.Cross(here, Mathf.Abs(off), p);
        float beach = here.level + 0.03f + 0.16f * out_ + (Noise(p.x / 1.2f + 60, p.y / 1.2f) - 0.5f) * 0.14f + (Noise(p.x / 3.7f + 20, p.y / 3.7f) - 0.5f) * 0.12f;
        y = Mathf.Lerp(y, beach, Ease(-0.6f, -0.12f, out_) * Ease(1.2f, 0.6f, out_) * Ease(0.35f, 0.15f, here.drop) * (1 - Mathf.Max(0, Brook.Undercut(here, p)) * Ease(0.15f, -0.05f, out_)));
        y += (Noise(p.x / 0.55f, p.y / 0.55f) - 0.5f) * 0.14f * (1 - Ease(0.9f, 1.8f, out_));
        // Beside a step the bank runs down evenly: gravel does not stand on the side of a wall.
        float even = 0, stairs = 0;
        for (int j = -3; j <= 3; j++)
        {
            float at = Mathf.Clamp(i + j, 0, run.Length - 1.001f);
            (even, stairs) = (even + Between(run, at).level / 7, stairs + Stair(run, at) / 7);
        }
        y += (Mathf.Max(even, here.level - 0.1f) - here.level) * Ease(0.1f, 0.6f, out_) - stairs * Ease(0.6f, 2, out_);
        // A row holds the water back with a sill just under it, and beside the last boulder with a ramp of rubble up which one walks.
        if (run == Brook.Down && !coarse)
            for (int j = Mathf.Max(0, (int)place - 5); j <= (int)place + 2; j++)
                if (rows.Contains(j))
                {
                    // The rubble lies as it has rolled, down into the pool too: as a wall it was hung with a picture of pebbles.
                    float past = (place - j) * 0.5f + 0.12f, ridge = Mathf.Lerp(Mathf.Abs(past), Mathf.Sqrt(past * past + 0.25f), Ease(0, 0.4f, out_)), // on the bank it is a rounded back that sinks to the meadow where the water ends, not a roof
                        heap = stands[j] + 0.04f - (past <= 0 ? 0.35f : 0.55f) * ridge - 0.95f * Mathf.Max(0, -0.1f - out_) + 0.16f * Mathf.Clamp(out_, 0, 0.5f) - 0.6f * Mathf.Max(0, out_ - 0.55f) + (Noise(p.x / 0.4f, p.y / 0.4f + 30) - 0.5f) * 0.12f;
                    float falls = Gaps(run[j], j).Max(gap => Ease(Wide(run[j], j, gap) + 1.05f, Wide(run[j], j, gap) + 0.4f, Mathf.Abs(off - gap)));
                    heap -= 3 * falls * Ease(0.3f, 0, out_); // not where the water comes down (Tongue moves it up to 0.3 m aside): it ran into the rubble and ended there in rags. Only within the brook: into the bank beside it that tore a pit with walls of slabs
                    // Its head stands just out of the water but where that goes over: a hand under it, the pool ended there as a plate of glass in the air.
                    float open = Gaps(run[j], j).Max(gap => Ease(Wide(run[j], j, gap) + 0.5f, Wide(run[j], j, gap) + 0.3f, Mathf.Abs(off - gap))), rim = Mathf.Lerp(-0.04f + (Noise(p.x / 0.3f + 7, p.y / 0.3f) - 0.5f) * 0.12f, 0.17f, open);
                    y = Mathf.Max(y, Mathf.Max(heap, stands[j] - (past <= 0 ? Mathf.Lerp(rim, 0.18f, Ease(-0.1f, -0.4f, past)) - 0.35f * past : rim + Mathf.Lerp(0.9f, 2.2f, Mathf.Max(falls, Ease(0.75f, 0.5f, Mathf.Abs(off) / here.half))) * past))); // let out along the brook at its sides: there one saw a wall with a drawn-out picture of pebbles; in the middle fish and water need the room
                    shore = Mathf.Max(shore, Mathf.Min(stands[j], heap));
                    spray = Mathf.Max(spray, Ease(-0.3f, 0, past) * Ease(1.5f, 0.6f, past) * Ease(0.1f, -0.4f, out_));
                }
        // A step of the riffles is stones packed between its boulders: where no gap is, the water only skins them. With the bed far below, a pane of clear water hung there with a dark hole under it.
        if (run == Brook.Down && !coarse && out_ < 0)
            for (int j = Mathf.Max(0, (int)place - 2); j <= (int)place + 1; j++)
                if (run[j].step > 0)
                {
                    float by = Mathf.Max(0, Mathf.Max(j - 0.2f - place, place - j - 0.9f));
                    spray = Mathf.Max(spray, Ease(1.2f, 0.4f, by)); // black with wet: pale, it was a wall of dry pebbles in the middle of the brook
                    y = Mathf.Max(y, here.level - 0.1f - 0.35f * by + (Noise(p.x / 0.3f, p.y / 0.3f + 50) - 0.5f) * 0.1f - 0.6f * Gaps(run[j], j).Max(gap => Ease(Gap + 0.8f, Gap, Mathf.Abs(off - gap)))); // no steeper than the bed's own points can follow, half a metre apart: between two gaps it stood in the pool as a tent of gravel
                }
        return out_ is < 0 or > 0.75f ? y : Mathf.Max(y, here.level + Mathf.Lerp(-0.6f, 0.03f, Ease(0.05f, 0.42f, out_))); // the water's own mesh ends half a metre out
    }

    /// In a cascade: the lowest of the ground that is seen under a stone so wide. Brook.Bed knows nothing of its ragged steps and lies up to half a metre above it.
    static bool Steep(Vector2 p, float wide, out float y)
    {
        y = float.MaxValue;
        var run = Brook.Down;
        int near = 0;
        for (int i = 1; i < run.Length; i++) if ((run[i].at - p).sqrMagnitude < (run[near].at - p).sqrMagnitude) near = i;
        if (near < 6 || (run[near].at - p).magnitude > run[near].half + 2 || run[near - 4].level - run[Mathf.Min(near + 4, run.Length - 1)].level < 0.8f) return false;
        for (int c = 0; c < 5; c++)
        {
            var q = p + (c == 0 ? Vector2.zero : (Vector2)(Quaternion.Euler(0, 0, c * 90) * Vector2.right) * (wide * 0.35f));
            float at = Mathf.Clamp(near + Vector2.Dot(q - run[near].at, run[near].along) * 2, 0, run.Length - 1.001f);
            var k = Between(run, at);
            y = Mathf.Min(y, Mathf.Max(Y(q), Gravel(run, at, Vector2.Dot(q - k.at, Across(k)), q)));
        }
        return true;
    }

    static float Draped(float y, float land, float over, float wood, float out_) => Mathf.Lerp(y, land < y - 1.5f ? y - 0.9f : land + over, Ease(Mathf.Lerp(0.9f, 0.4f, wood), Mathf.Lerp(1.8f, 1, wood), out_));

    /// Where the fish of the noon lies (Noon.Lie, found by BrookMarks) and which way the water runs there. shortcut: written down, since it is found only in play; to be read anew from WalkCheck.Midday's log when the bend or the stands beside it change.
    static readonly (Vector2 at, Vector2 along) Lie = (new(1013.94f, -49.29f), new(-0.908f, 0.419f));

    /// How much pale sand and fine gravel lie on the bed: a tongue some 2 by 4 m under that fish and downstream of it. The noon sun throws its shadow north, towards the stand, and from there the body is seen against the bed half a metre south of it: the sand holds both. Over the mixed cobble it was a speck.
    static float Sand(Vector2 p)
    {
        var from = p - Lie.at - Lie.along * 0.8f + Vector2.up * 0.45f;
        float down = Vector2.Dot(from, Lie.along) / 2.3f, over = (from.x * Lie.along.y - from.y * Lie.along.x) / 1.3f;
        return Ease(1.3f, 0.6f, Mathf.Sqrt(down * down + over * over) + (Noise(p.x / 0.9f + 11, p.y / 0.9f) - 0.5f) * 0.9f);
    }

    static Shape Bed(Brook.Node[] run, int from, int to, int every, int across)
    {
        var s = new Shape();
        int rows = 0;
        var laid = new List<(float[] longer, Vector2 across)>();
        var lines = Lines(run, from, to, _ => every, 0.35f); // rubble runs down from its head: with a wall as thin as the water's lip its pebbles were drawn out into a comb
        foreach (float row in lines)
        {
            float over = every > 1 ? 0.1f : 0.03f; // coarser triangles need more, or the ground stands through them
            var k = Between(run, row);
            var spots = new Vector2[across]; var places = new float[across];
            var (offs, highs, soaked, thins, sprays) = (new float[across], new float[across], new float[across], new float[across], new float[across]);
            for (int a = 0; a < across; a++)
            {
                float t = a / (across - 1f) * 2 - 1, off = offs[a] = Mathf.Sign(t) * Lay(Mathf.Abs(t), k.half);
                float out_ = Mathf.Abs(off) - k.half, at = Mathf.Lerp(Along(run, row, off), row, Ease(0.5f, 1.5f, out_));
                places[a] = at;
                var on = Between(run, at);
                var p = spots[a] = on.at + Across(on) * off;
                float level = Ragged(run, at, off).level, y = Gravel(run, at, off, p, out float shore, out float spray), wet = Mathf.Min(level - y, 0.12f - 0.4f * (out_ - 0.25f)), land = Y(p); // behind its bank the ground may lie lower than the pool, but not under water
                // Over the bank it lies on the land like a cloth, and thins out; out over the hollow there is no land.
                bool hangs = land < y - 1.5f;
                float cut = run == Brook.Down ? Mathf.Max(0, Brook.Undercut(on, p)) : 0, wood = run == Brook.Down ? Mathf.Max(Wooded(k.s), cut) : 0; // there moss and leaves come down to the water, as on the outer bank of the slow bend: gravel lies on its inner side alone
                y = Draped(y, land, over, wood, out_);
                if (!hangs && y < land + over) (y, wet) = (land + over, Mathf.Min(wet, level - land - over));
                (highs[a], soaked[a], sprays[a]) = (y, wet, spray);
                thins[a] = Mathf.Abs(t) > 0.999f ? 1 : Ease(Mathf.Lerp(0.7f, -0.2f, wood), Mathf.Lerp(Bank - 0.1f, 0.45f, wood), out_ + (Noise(p.x / 1.4f + 9, p.y / 1.4f) - 0.5f) * Mathf.Lerp(1.3f, 0.9f, wood)) * Ease(0.4f, 0.15f, y - land); // with a ditch under it, its end stood in the air as the edge of a roof
                if (run == Brook.Down && StreamBuilder.level.Contains((int)row)) thins[a] = Ease(0.05f, 0.35f, thins[a]); // among stones it ends at once: its last pebbles lay about as flakes
                // A brook leaves no gravel a metre above itself: there the bank is earth and turf.
                thins[a] = Mathf.Max(thins[a], Ease(0.45f, 0.95f, y - shore + (Noise(p.x / 0.9f, p.y / 0.9f + 70) - 0.5f) * 0.4f) * Ease(0.5f, 0.2f, y - land)); // only with that earth close under it, or it was a hole with a black pit behind
            }
            // Not beside the falls: there it differed from row to row and drew the pebbles out over the crest, and what is steep the shader lays on from the side.
            // The picture is laid along the slope, not from above, or on every steep bank its stones are drawn out into streaks. At the water's edge it lies as on the map: there the water runs round the same pebbles (StreamWater.hlsl).
            var more = new float[across];
            for (int a = 1; a < across; a++) { float flat = offs[a] - offs[a - 1], rise = highs[a] - highs[a - 1]; more[a] = more[a - 1] + Mathf.Sqrt(flat * flat + rise * rise) - flat; }
            float More(float off) { int a = 1; while (a < across - 1 && offs[a] < off) a++; return Mathf.Lerp(more[a - 1], more[a], Mathf.InverseLerp(offs[a - 1], offs[a], off)); }
            float left = More(-k.half), right = More(k.half);
            laid.Add((new float[across], Across(k)));
            for (int a = 0; a < across; a++)
            {
                float off = offs[a], wet = soaked[a], thin = thins[a];
                laid[rows].longer[a] = run == Brook.Down && StreamBuilder.level.Contains((int)row) ? 0 : (more[a] - (off < 0 ? left : right)) * Ease(0, 0.7f * k.half, Mathf.Abs(off));
                var p = spots[a];
                s.points.Add(new Vector3(p.x, highs[a], p.y));
                s.uvs.Add(p / 2.6f);
                float tone = Noise(p.x / 1.9f + 40, p.y / 1.9f);
                // Silt settles where the current slackens: along the banks of a glide and behind the stones, where the trout lie.
                float slack = Ease(0.42f, 0.14f, Brook.Pace(run, k, off, p)) * Ease(0.1f, 0.3f, wet), cut = run == Brook.Down ? Mathf.Max(0, Brook.Undercut(k, p)) : 0;
                slack = Mathf.Max(slack, 0.75f * cut * Ease(0.3f, 0.8f, wet)); // in the deep of the bend mud and old leaves lie
                if (run == Brook.Down && !coarse && StreamBuilder.rows.Any(j => places[a] >= j - 2 && places[a] < j + 1.4f && Mathf.Abs(off) < k.half - (places[a] < j ? 0 : 0.3f))) (tone, wet, sprays[a]) = (-0.9f, 0, 1); // what the falls come down over is black with wet, and the last metre before the lip: with silt on it, it was a pale slab in the air under the clear water
                float sand = run == Brook.Down ? Sand(p) * Ease(0.15f, 0.35f, wet) : 0;
                var colour = new Color(Mathf.LerpUnclamped(0.36f, 0.62f, tone) * (run == Brook.Down ? 1 - Mathf.Max(0.25f * Wooded(k.s), Mathf.Lerp(0.4f, 0.55f, Ease(2.2f, 0.4f, k.half - Mathf.Abs(off))) * cut) : 1), thin, Mathf.Max(0.5f * sprays[a], Damp(wet, 0.12f + 0.3f * Noise(p.x / 0.8f + 20, p.y / 0.8f))), wet > 0 ? slack : Ease(-0.02f, -0.25f, wet) * 0.9f); // the shader breaks the moss up
                (colour.r, colour.a) = (Mathf.Lerp(colour.r, 1, sand), Mathf.Max(colour.a, sand)); // brighter than any stone: what settles there is sand (WetBed.hlsl)
                s.colours.Add(colour);
            }
            rows++;
        }
        // As much longer as its neighbours within two metres along the brook: each row by itself, the picture slid sideways from row to row beside the steps, and the shingle was smeared down the slope.
        int reach = Mathf.Max(1, 4 / every);
        for (int r = 0; r < rows; r++)
            for (int a = 0; a < across; a++)
            {
                float longer = 0; int first = Mathf.Max(0, r - reach), last = Mathf.Min(rows - 1, r + reach);
                for (int j = first; j <= last; j++) longer += laid[j].longer[a] / (last - first + 1);
                s.uvs[r * across + a] += laid[r].across * (longer / 2.6f);
            }
        // Between its points the ground's own triangles stood up through the gravel as brown spikes.
        var lift = new float[s.points.Count];
        for (int c = 0; c < (rows - 1) * across; c++)
        {
            if (c % across == across - 1) continue;
            Clear(c, c + 1);
            Clear(c, c + across);
            Clear(c, c + 1, c + across, c + across + 1);
        }
        for (int c = 0; c < lift.Length; c++)
        {
            var p = s.points[c] + Vector3.up * lift[c];
            // Where it thins out it sinks into the turf: its last pebbles lay above the grass as white flakes.
            float land = Y(new Vector2(p.x, p.z)) - 0.04f;
            if (p.y > land && p.y < land + 0.45f) p.y = Mathf.Lerp(p.y, land, Ease(0.1f, 0.55f, s.colours[c].g));
            s.points[c] = p;
        }
        s.Weave(0, rows, across);
        return s;

        void Clear(params int[] around)
        {
            var mid = Vector3.zero;
            foreach (int c in around) mid += s.points[c] / around.Length;
            float need = Y(new Vector2(mid.x, mid.z)) + 0.02f - mid.y;
            if (need > 0 && need < 0.3f) foreach (int c in around) lift[c] = Mathf.Max(lift[c], need); // more is the lip of a fall
        }
    }

    /// What a stone does to quick water, from photographs of knee-deep riffles: a cushion in front, a ridge off either side that make a V, a slick hollow behind it,
    /// then waves that stand still, their arms swept downstream. `crest`: 1 where the first of them breaks, for the foam.
    static float Wake(Vector2 away, float size, Vector2 along, float pace, out float crest)
    {
        float r = size * 0.7f, after = Vector2.Dot(away, along), aside = Mathf.Abs(away.x * along.y - away.y * along.x);
        crest = 0;
        if (after < -r - 0.4f || after > r + 3 || aside > r + 1.6f) return 0;
        float high = Mathf.Clamp01(pace * 0.8f - 0.25f) * Mathf.Clamp(0.045f + 0.3f * r, 0.045f, 0.13f), length = Mathf.Clamp(0.6f * pace * pace, 0.45f, 1.05f); // a wave that stands is as long as the water is quick
        float back = Mathf.Max(0, after), arm = after < 0 ? away.magnitude - r * 1.1f : aside - r * 1.1f - back * 0.4f;
        float y = 0.8f * Mathf.Exp(-arm * arm / 0.012f) * Mathf.Exp(-back / (3 * r + 0.5f)), behind = after - r - aside * 0.55f;
        if (after > 0)
        {
            float wide = aside / (r + 0.12f + 0.4f * back), turn = Mathf.Cos((behind / length - 0.55f) * 2 * Mathf.PI), left = Mathf.Exp(-wide * wide) * Mathf.Exp(-Mathf.Max(0, behind) / (1.4f * length)) * Ease(-0.1f, 0.12f, behind);
            float peak = Mathf.Pow(0.5f + 0.5f * turn, 1.7f); // narrow crests, wide troughs
            y += (peak * 1.7f - 0.6f) * left;
            crest = peak * peak * left * Ease(1.2f * length, 0.7f * length, behind) * 1.5f;
        }
        crest = Mathf.Max(crest, 0.55f * Mathf.Exp(-arm * arm / 0.006f) * Ease(r * 1.6f + 0.3f, 0, back)) * Mathf.Clamp01(pace * 1.1f - 0.5f);
        return y * high;
    }

    /// The two or three gaps that a step (Brook.Stairs) leaves between its boulders: where their middles lie across the brook. None as wide as a man.
    static float[] Gaps(in Brook.Node k, int step)
    {
        var gaps = new float[k.half > 2.4f && !rows.Contains(step) ? 3 : 2]; // the third of a fall was a white hook between the stones
        for (int g = 0; g < gaps.Length; g++) gaps[g] = k.half * 0.85f * ((g + 0.5f + 0.9f * (Noise(g * 7.3f + 31, step * 1.7f) - 0.5f)) / gaps.Length * 2 - 1);
        return gaps;
    }
    const float Gap = 0.24f; // half as wide as they are
    static readonly HashSet<int> rows = new(); // nodes of the lower run where boulders stand across a cascade, which has no steps of its own

    /// Where a step lets the water through, 0 to 1.
    static float Gate(Brook.Node k, int step, float off) => Gaps(k, step).Max(gap => Ease(Wide(k, step, gap) + 0.12f, Wide(k, step, gap) - 0.06f, Mathf.Abs(off - gap)) * Share(k, step, gap));
    /// Half as wide as a gap is: in a cascade one is a door and the others are chinks.
    static float Wide(in Brook.Node k, int step, float gap) => rows.Contains(step) ? 0.1f + 0.28f * Share(k, step, gap) : Gap;

    /// How much of the water goes through a gap: in a cascade most of it finds one of them. In equal shares it was a built stair of curtains.
    static float Share(in Brook.Node k, int step, float gap)
    {
        if (!rows.Contains(step)) return 1;
        var gaps = Gaps(k, step);
        int which = Array.IndexOf(gaps, gap);
        return which == (int)(Noise(step * 3.7f, 5) * 7.9f) % gaps.Length ? 1.2f : 0.35f + 0.4f * Noise(step * 1.9f, which * 6.1f);
    }

    /// How high the stones of the brook reach at a place, as they are seen.
    static float Crest(Vector2 p, float y)
    {
        float top = float.MinValue;
        foreach (var hit in Physics.RaycastAll(new Vector3(p.x, y + 3, p.y), Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore)) if (hit.collider.name == "rock stones") top = Mathf.Max(top, hit.point.y);
        return top;
    }

    /// White below the nearest step above a place: only where its water strikes, for 20 to 60 cm. `wave`: how that water heaves behind it, in metres.
    static float Struck(Brook.Node[] run, float at, float off, out float wave)
    {
        wave = 0;
        for (int j = Mathf.Min((int)at, run.Length - 1), last = Mathf.Max(0, j - 4); j >= last; j--)
        {
            float far = (at - j - 0.75f) * 0.5f, high = run[j].step > 0 ? run[j].step : run == Brook.Down && rows.Contains(j) ? stands[j] - after[j] : 0; // metres below where it strikes
            float torn = run[j].step > 0 ? -0.06f : Mathf.Lerp(-0.12f, -0.35f, Mathf.InverseLerp(0.12f, 0.3f, high)); // what falls further is white before it lands
            if (high <= 0 || far < torn) continue;
            // What comes through a gap of a riffle spreads below it to both sides, and behind the boulders only lees stay dark: as wide as the gap all the way it was a white ribbon on a still pond.
            float open = run[j].step > 0 ? 0.55f * Mathf.Max(0, far) : 0;
            float gate = Gaps(run[j], j).Max(gap => Ease(Wide(run[j], j, gap) + 0.12f + open, Wide(run[j], j, gap) - 0.06f + 0.4f * open, Mathf.Abs(off - gap)) * Share(run[j], j, gap)), reach = (0.4f + 0.9f * Noise(off * 2.1f + 13, j * 3.1f)) * Mathf.Lerp(0.3f, 1, gate);
            wave = (run[j].step > 0 ? -0.3f : -0.1f) * Mathf.Min(high, 0.25f) * gate * Mathf.Cos(far / 0.7f * 2 * Mathf.PI) * Mathf.Exp(-Mathf.Max(0, far) / 0.5f) * Ease(-0.12f, 0.05f, far);
            reach *= 1.5f; // most of the white of a riffle lies below its steps, and thins out downstream
            return Mathf.Clamp(high / 0.18f, 0.35f, 1.1f) * Mathf.Lerp(0.3f, 1, gate) * Ease(torn, torn + 0.12f, far) * Ease(reach, reach * (run[j].step > 0 ? 0.45f : 0.05f), far); // under a fall whitest where it strikes and thinner from there on: white to the end, it was a sheet of snow with a rim
        }
        return 0;
    }

    /// `every`: nodes between two rows.
    static Shape Water(Brook.Node[] run, int from, int to, float every, int across)
    {
        if (from == 0 && every < 1 && run == Brook.Down) drawn.Clear();
        var s = new Shape();
        // Closer together in a riffle, or its small stones would part no water.
        bool lower = run == Brook.Down;
        var lines = Lines(run, from, to, at => every * (every < 1 && (Riffle(run[(int)at]) > 0.1f || run[(int)at].sills > 0 || Pools(at)) ? 0.5f : 1));
        int rows = lines.Count;
        bool Pools(float at) => lower && !coarse && level.Contains((int)at);
        var near = stones.FindAll(stone => { for (int i = from; i <= to; i += 4) if ((run[i].at - stone.at).sqrMagnitude < 64) return true; return false; });
        Physics.SyncTransforms();
        var tops = new List<float>(); // how high the stones stand at each point, where the water goes round them
        var crests = new List<float>(); // the same everywhere
        for (int j = 0; j < rows; j++)
        {
            float row = lines[j];
            int i = Mathf.Min((int)row, run.Length - 1);
            var k = Between(run, row);
            // Broken where it falls, and for a few metres after.
            float white = 0;
            for (int b = 0; b < 12 && i - b >= 0; b++) white = Mathf.Max(white, Mathf.Clamp01(run[i - b].drop * 1.35f - 0.12f) * Mathf.Exp(-b * 0.5f / (0.8f + run[i - b].drop)));
            float above = run[Mathf.Max(i - 1, 0)].level, below = run[Mathf.Min(i + 1, run.Length - 1)].level, gap = run[Mathf.Min(i + 1, run.Length - 1)].s - run[Mathf.Max(i - 1, 0)].s;
            var along = new Vector3(k.along.x, (below - above) / gap, k.along.y).normalized;
            float ends = lower ? Ease(run[^1].s, run[^1].s - 5, k.s) : 1;
            // Over a sill it runs down clear, and only where it strikes the slower water below does it break, and stands in waves for a few metres. A whole cascade is white all the way.
            float ramp = Mathf.Clamp01(k.drop * 1.35f - 0.12f), strike = Mathf.Clamp01((white - ramp) * 4), since = 0;
            while (since < 6 && i - (int)since > 0 && run[i - (int)since].drop < 0.12f) since++;
            since = (since + row - i) * 0.5f;
            float slope = (run[Mathf.Max(0, i - 12)].level - run[Mathf.Min(run.Length - 1, i + 12)].level) / 12, falls = lower ? Ease(0.15f, 0.4f, slope) : 0, cascade = lower ? Mathf.Max(k.fan, falls) : 1, stands = Mathf.Clamp(0.6f * k.pace * k.pace, 0.5f, 1.05f);
            // In a level pool: metres since the last fall.
            bool pools = Pools(row), parts = lower && every <= 1 && !pools && (falls == 0 || k.sills > 0);
            float past = 9;
            for (int b = i; b > i - 16 && b >= 0 && past > 8; b--) if (lower && StreamBuilder.rows.Contains(b) && row > b) past = (row - b) * 0.5f;
            float calm = Ease(0, 3, k.s) * Ease(0, 3, run[^1].s - k.s); // meets the pool, the lake and the lip evenly
            for (int a = 0; a < across; a++)
            {
                float t = a / (across - 1f) * 2 - 1, off = t * (k.half + 0.5f), mid = 1 - t * t;
                float on_ = Along(run, row, off);
                var on = Between(run, on_);
                var p = on.at + Across(on) * off;
                var here = Ragged(run, on_, off, out float place);
                float broken = Mathf.Max(white * 0.95f, Mathf.Clamp01(here.drop * 1.5f - 0.1f)), steps = every <= 1 ? k.sills : 0, struck = Struck(run, place, off, out float wave);
                // Most of the water finds one or two ways over a step; between them it runs thin over the stone.
                float chute = Ease(0.3f, 0.62f, Noise(off * 0.95f + 31, k.s * 0.13f));
                // Quick water stands in humps, falling water in ribs and lumps, and stones part it.
                float hump = (Noise(off * 1.4f, k.s * 1.1f) - 0.5f) * 0.11f * Mathf.Clamp01(k.speed - 0.5f);
                hump += (pools ? 0.25f : broken) * calm * (1 - 0.85f * steps) * ((chute - 0.55f) * 0.16f + (Noise(off * 3.3f + 5, k.s * 0.5f) - 0.5f) * 0.2f + (Noise(off * 2.6f, k.s * 2.4f + 17) - 0.5f) * 0.16f);
                float around = 0, quick = Mathf.Clamp01(k.speed * 0.55f - 0.15f), waves = 0;
                if (since < 3) waves = 0.09f * white * Mathf.Cos((since + (Noise(off * 0.9f, k.s * 0.1f + 70) - 0.5f) * 0.7f) / stands * 2 * Mathf.PI) * Mathf.Exp(-since / stands) * strike * (1 - steps);
                waves += (wave + 0.14f * struck * (Noise(off * 3.9f + 3, k.s * 3.1f + 9) - 0.5f)) * steps; // and it boils up in lumps there
                foreach (var (at, size, high) in near)
                {
                    var away = p - at;
                    float after = Vector2.Dot(away, k.along), aside = Mathf.Abs(away.x * k.along.y - away.y * k.along.x);
                    waves += Wake(away, size, k.along, k.pace, out float crest);
                    float dry = Ease(-0.05f, 0.03f, high); // white over a stone that nobody sees was a smear on the water
                    around = Mathf.Max(around, dry * crest * Mathf.Lerp(0.5f, 1.2f, Noise(off * 3.1f + 3, k.s * 2.3f)));
                    if (size < 0.5f || after < -size * 2 || after > size * 6 || aside > size * 2.5f) continue;
                    // A large block: a seam of foam trails from either side.
                    float seam = (aside - size * 0.8f - Mathf.Max(0, after) * 0.14f) / (0.12f + 0.12f * size + Mathf.Max(0, after) * 0.06f);
                    around = Mathf.Max(around, dry * Mathf.Exp(-seam * seam) * Ease(-size * 0.9f, size * 0.2f, after) * Ease(size * 5, size, after) * Mathf.Max(quick, Mathf.Clamp01(k.pace * 1.25f)) * 0.75f); // it parts even slow water
                }
                if (every < 1) hump += Mathf.Clamp(waves, -0.11f, 0.17f) * calm; // a coarser mesh would make lumps of them
                float y;
                float rock = lower && every <= 1 ? Crest(p, here.level) : float.MinValue;
                crests.Add(rock);
                if (parts) tops.Add(Crest(p, y = Brook.Top(here) + Mathf.Clamp(hump, -0.05f, 0.07f) * mid + 0.012f)); // lower than the shoulders of its stones, and no hump higher than they are
                else
                {
                    tops.Add(float.NaN);
                    y = here.level + Mathf.Clamp(hump, pools ? -0.04f : -0.14f, pools ? 0.1f : 0.2f) * mid + (lower ? 0.012f : 0);
                    // The ground is too coarse for the steps and stands above the water at their foot, and its pebbles hung in the white like rubbish: there the water runs over it.
                    if (falls > 0 && !pools)
                    {
                        Vector2 down = k.along * 0.3f, side = Across(k) * 0.3f;
                        y += Mathf.Clamp(Mathf.Max(Y(p), Y(p + down), Y(p - down), Y(p + side), Y(p - side)) + 0.1f - y, 0, 0.35f) * falls * Ease(0.8f, 0.45f, Mathf.Abs(t)); // not at the sides, where the ground is the bank: there it stood up as a spike
                    }
                    if (lower && every <= 1) y = Mathf.Lerp(y, Mathf.Min(y, rock - 0.08f), Ease(y - 0.2f, y - 0.02f, rock)); // a hand of water over a boulder's back was a hood of glass on it: it goes round
                }
                // Over the edge of a step it falls free in a bow, not down a ramp. Only as it is drawn: Brook.Between is what fish and feet go by.
                if (every < 1 && lower && run[(int)place].step > 0 && Mathf.InverseLerp(0.3f, 0.85f, place % 1) is var past_) y += run[(int)place].step * (Mathf.SmoothStep(0, 1, past_) - past_ * past_);
                s.points.Add(new Vector3(p.x, y, p.y));
                s.tangents.Add(new Vector4(along.x, along.y, along.z, 1));
                s.uvs.Add(new Vector2(off, k.laid));
                float own = broken * (0.75f + 0.75f * Noise(off * 1.9f + 7, k.s * 0.7f)) * Mathf.Lerp(0.85f, 1.3f, chute) * Mathf.Lerp(0.6f, 1, mid);
                own *= Mathf.Lerp(Mathf.Lerp(0.15f, 1, strike) * Mathf.Exp(-since * 0.8f), 1, cascade);
                if (pools) own = 0.5f * Noise(off * 2.3f + 7, k.s * 1.9f) * Mathf.Exp(-past / 0.7f) * Ease(0, 0.4f, past); // what the last fall has torn drifts off and dissolves
                own = Mathf.Max(Mathf.Lerp(own, 0, steps), struck * Mathf.Lerp(0.6f, 1, mid));
                // Down the face above the fall it wanders in its bed, here a thread and there a veil: from the camp it was a ribbon cut with scissors.
                if (!lower)
                {
                    float lip = Ease(12, 2, run[^1].s - k.s), side = (off / k.half - (Noise(k.s / 11, 3) - 0.5f) * 1.1f * (1 - lip)) / Mathf.Lerp(Mathf.Lerp(0.2f, 0.62f, Noise(k.s / 7, 9)), 1, lip); // at the lip it is where the fall is
                    own *= Mathf.Clamp01(1.3f - side * side) * Mathf.Lerp(0.6f, 1.1f, Noise(k.s / 4.5f, 21)) * Mathf.Max(lip, Ease(0.33f, 0.5f, Noise(k.s / 5.5f, 40))); // here and there it is lost behind rock
                }
                // A riffle: thin quick water over stones is ruffled all over and breaks here and there.
                float riffle = Riffle(k) * Ease(0.4f, 0.75f, Noise(off * 1.3f + 11, k.s * 0.8f)) * mid * 0.06f;
                s.colours.Add(new Color(Brook.Pace(run, k, off, p) / 5, Mathf.Clamp01(Mathf.Max(own, around * Ease(0.2f, 0.5f, mid), riffle)), 0.45f * Seam(p, k.level), ends < 1 ? 0.5f * ends : 0.5f + 0.5f * Ease(0.36f, 0.24f, k.deep) * Ease(0.3f, 0.6f, k.speed)));
            }
        }
        // It runs on level into the stones and ends inside them; only one that it hardly covers it leaves dry. Each point by itself let down where a stone was, the net stood between them in tents with cut corners.
        var open = tops.Select((r, i) => r <= s.points[i].y - 0.05f).ToArray();
        for (int ring = 0; ring < 5; ring++)
        {
            var now = (bool[])open.Clone();
            for (int i = 0; i < tops.Count; i++)
            {
                if (now[i] || float.IsNaN(tops[i])) continue;
                float low = float.MaxValue;
                for (int r = Mathf.Max(0, i / across - 1); r <= Mathf.Min(rows - 1, i / across + 1); r++)
                    for (int a = Mathf.Max(0, i % across - 1); a <= Mathf.Min(across - 1, i % across + 1); a++) if (now[r * across + a]) low = Mathf.Min(low, s.points[r * across + a].y);
                if (low == float.MaxValue && ring < 4) continue;
                s.points[i] = new Vector3(s.points[i].x, low == float.MaxValue ? s.points[i].y - 0.35f : tops[i] < low ? tops[i] - 0.02f : low, s.points[i].z);
                open[i] = true;
            }
        }
        // Evened out across the cascades: one point 15 cm above its neighbours stood there with straight edges, like a splinter of glass.
        if (lower)
            for (int r = 0; r < rows; r++)
            {
                int node = Mathf.Min((int)lines[r], run.Length - 1), first = r * across;
                float falls = Ease(0.15f, 0.4f, (run[Mathf.Max(0, node - 12)].level - run[Mathf.Min(run.Length - 1, node + 12)].level) / 12);
                if (falls <= 0) continue;
                var high = Enumerable.Range(0, across).Select(a => s.points[first + a].y).ToArray();
                for (int a = 2; a < across - 2; a++) s.points[first + a] += Vector3.up * (falls * ((high[a - 2] + high[a - 1] + high[a] + high[a + 1] + high[a + 2]) / 5 - high[a] + (Noise(s.points[first + a].x * 2.7f, s.points[first + a].z * 2.7f) - 0.5f) * (Pools(lines[r]) ? 0.03f : 0.14f))); // and over uneven stones: its lips were ruled lines
            }
        if (lower && every < 1)
            for (int r = 0; r < rows; r++)
                for (int a = across / 5; a < across - across / 5; a++)
                    if (Pools(lines[r]) && StreamBuilder.rows.Count(j => j < lines[r]) is > 0 and var pool) drawn.Add((pool, s.points[r * across + a]));
        if (lower && every <= 1) Collars();
        // From one pool to the next only what falls through the gaps (Tongue): the mesh ends at the lip.
        for (int r = 0, first = 0; r < rows; r++)
            if (r == rows - 1 || lower && !coarse && StreamBuilder.rows.Contains((int)lines[r]) && lines[r] == (int)lines[r]) { s.Weave(first * across, r + 1 - first, across); first = r + 1; }
        if (lower && every <= 1) foreach (int j in StreamBuilder.rows) if (j >= from && j < to) foreach (float gap in Gaps(run[j], j)) Tongue(s, rows * across, run, j, gap, every < 1);
        return s;

        // Round what stands out of the water, by its true outline: before a stone the current piles up in a lip and breaks in a white collar, along its flanks that runs off thinner, and behind it lies a smooth dark tongue.
        // After `drawn`: where fish bite does not hear of it.
        void Collars()
        {
            float wide = every < 1 ? 0.13f : 0.3f;
            var (y, white) = (s.points.Select(p => p.y).ToArray(), s.colours.Select(c => c.g).ToArray());
            for (int r = 0; r < rows; r++)
                for (int a = 0; a < across; a++)
                {
                    int i = r * across + a;
                    if (crests[i] > y[i]) continue;
                    var p = s.points[i];
                    float near = 0.6f; Vector3 to = default;
                    for (int j = Mathf.Max(0, r - 5); j <= Mathf.Min(rows - 1, r + 5); j++)
                        for (int b = Mathf.Max(0, a - 5); b <= Mathf.Min(across - 1, a + 5); b++)
                        {
                            int o = j * across + b;
                            if (crests[o] < y[o] + 0.03f) continue;
                            var way = s.points[o] - p; way.y = 0;
                            if (way.magnitude < near) (near, to) = (way.magnitude, way);
                        }
                    if (near >= 0.6f || near < 0.001f) continue;
                    near = Mathf.Max(0, near - 0.06f);
                    float quick = Mathf.Clamp01(s.colours[i].r * 5 * 1.4f - 0.15f), ahead = Vector2.Dot(new Vector2(to.x, to.z).normalized, Between(run, lines[r]).along), close = Mathf.Exp(-near * near / (wide * wide)) * quick;
                    float collar = close * Ease(0, 0.6f, ahead), flank = close * Ease(-0.7f, -0.1f, ahead) * Ease(0.6f, 0, ahead), lee = Ease(-0.45f, -0.85f, ahead) * Ease(0.55f, 0.2f, near) * quick;
                    s.points[i] += Vector3.up * (0.06f * collar + 0.015f * flank - 0.02f * lee);
                    var c = s.colours[i];
                    c.g = Mathf.Max(white[i] * (1 - 0.85f * lee), 0.95f * collar, 0.6f * flank);
                    s.colours[i] = c;
                }
        }
    }

    /// What falls through a gap in a row of boulders: a skin of water that lies on the stone under the lip, the heap where it lands and what springs up there. In the mesh of the water, after it, so that they are drawn over it.
    /// Uv0: a hundred for each sheet and metres across, seconds since the lip. Red: place between its edges, green: how much of it is water, blue: 1 for what springs up, alpha: how it begins and ends (StreamWater.hlsl, Thrown).
    static void Tongue(Shape s, int water, Brook.Node[] run, int j, float gap, bool fine)
    {
        float at = Mathf.Min(Along(run, j, gap), run.Length - 4), seed = Noise(j * 3.7f, gap * 5.1f), share = Share(run[j], j, gap);
        var k = Between(run, at);
        Vector2 At(float off, float far) => k.at + Across(k) * (gap + off) + k.along * far;
        // How high the water stands there, as it is drawn.
        float mid = (stands[j] + after[j]) / 2;
        float Top(Vector2 p, bool over = false)
        {
            float sum = 0, all = 0;
            for (int i = 0; i < water; i++)
            {
                float x = s.points[i].x - p.x, z = s.points[i].z - p.y, d = x * x + z * z;
                if (d < 0.16f && s.points[i].y > mid == over) { float w = 1 / (0.002f + d); sum += w * s.points[i].y; all += w; }
            }
            return all > 0 ? sum / all : over ? stands[j] : after[j];
        }
        // Where the boulders leave it room.
        float lip = 0;
        bool Free(float aside) => (lip = Top(At(aside, -0.1f), true) + 0.02f) > Crest(At(aside, 0), lip) + 0.03f && lip > Crest(At(aside, 0.25f), lip) + 0.03f;
        float room = new[] { 0, 0.1f, -0.1f, 0.2f, -0.2f, 0.3f, -0.3f }.Where(Free).Append(9).First();
        if (room > 8) return;
        gap += room;
        float Any(float a, float b, float n) => Mathf.Lerp(a, b, Mathf.Repeat(seed * 13.7f + n * 0.618f, 1));
        void Springs(float off, float half, float quick, float up, float from, float spread, float cover)
        {
            float high = Top(At(off, from + 0.4f * quick)) - 0.04f, last = (up + Mathf.Sqrt(up * up + 0.4f)) / 9.8f, aim = (seed - 0.5f) * 1.2f; // none falls straight down the slope
            int n = fine ? 7 : 4, m = fine ? 9 : 5, begin = s.points.Count, id = 1 + (int)(Noise(off * 9.1f, j + quick * 7) * 97);
            half *= share;
            for (int r = 0; r < m; r++)
                for (int a = 0; a < n; a++)
                {
                    float on = last * r / (m - 1f), e = a / (n - 1f) * 2 - 1, jag = Mathf.Sin(e * 5.3f + id) * 0.6f + Mathf.Sin(e * 11.7f + id * 2.1f) * 0.4f;
                    var p = At(off + aim * on + e * half * (1 + spread * on), from + quick * on * (1 + 0.16f * jag) + (1 - e * e) * 0.07f * on / last);
                    s.points.Add(new Vector3(p.x, high + up * on * (1 + 0.6f * jag) - 4.9f * on * on + (1 - e * e) * 0.03f, p.y));
                    s.tangents.Add(new Vector4(k.along.x, 0, k.along.y, 1));
                    s.uvs.Add(new Vector2(id * 100 + 50 + e * half, on));
                    s.colours.Add(new Color(e * 0.5f + 0.5f, cover * Mathf.Min(1, 0.5f + 0.5f * share), 1, r == 0 || r == m - 1 ? 0 : 1));
                }
            s.Weave(begin, m, n);
        }
        // As in films of falls this high: from boulder to boulder one skin of water, that slides over the round stone under the lip, clear enough to show it, parts where that bulges, and is white only from where it leaves it.
        // Each thread runs by itself: it falls, and where there is stone it slides along it. Green: how white it is, blue: an eighth.
        void Drape()
        {
            int n = fine ? 11 : 6, m = fine ? 13 : 6, begin = s.points.Count, id = 1 + (int)(seed * 97);
            float half = Wide(run[j], j, gap) + 0.14f, aim = (seed - 0.5f) * 0.4f, lands = 0, reach = 0;
            Vector3 down = new(k.along.x, 0, k.along.y), side = new(Across(k).x, 0, Across(k).y);
            var threads = new List<(Vector3 at, float t, float white)>[n];
            for (int a = 0; a < n; a++)
            {
                float e = a / (n - 1f) * 2 - 1, white = 0;
                var from = At(e * half, -0.22f);
                Vector3 at = new(from.x, lip, from.y), v = down * 0.9f + side * (e * 0.3f + aim);
                var way = threads[a] = new() { (at, -0.2f, 0) };
                for (float t = -0.2f; t < 1.2f; t += 0.02f)
                {
                    v.y -= 9.8f * 0.02f;
                    var next = at + v * 0.02f;
                    float rock = Crest(new Vector2(next.x, next.z), next.y) + 0.015f;
                    if (rock > next.y + 0.15f) { (next.x, next.z) = (at.x, at.z); v -= side * Vector3.Dot(v, side); rock = Crest(new Vector2(at.x, at.z), next.y) + 0.015f; } // the side of a boulder
                    bool lies = rock > next.y && rock < next.y + 0.15f;
                    // Under the bulge of a neighbour it runs down its face: inside the stone the fall was cut off along a slanting line and ended in a narrow foot.
                    var face = Physics.RaycastAll(next + down * 0.45f, -down, 0.45f, ~0, QueryTriggerInteraction.Ignore).Where(h => h.collider.name == "rock stones").OrderBy(h => h.distance).FirstOrDefault();
                    if (!lies && face.collider) { next = face.point + down * 0.02f; v -= face.normal * Mathf.Min(0, Vector3.Dot(v, face.normal)); lies = true; }
                    else
                    if (lies)
                    {
                        next.y = rock;
                        var up = new Vector3(rock - 0.015f - Crest(new Vector2(next.x + 0.05f, next.z), next.y), 0.05f, rock - 0.015f - Crest(new Vector2(next.x, next.z + 0.05f), next.y));
                        up = up.y / Mathf.Max(Mathf.Abs(up.x), Mathf.Abs(up.z), 0.001f) > 0.15f ? up.normalized : Vector3.up;
                        v = (v - up * Mathf.Min(0, Vector3.Dot(v, up))) * 0.97f;
                        if (Vector3.Dot(v, down) < 0.4f) v += down * 0.1f; // more comes after it
                    }
                    white = Mathf.Max(white, Mathf.Min(1, white + (lies ? 0.03f + 0.04f * Ease(0.7f, 1.6f, -v.y) : 0.055f) * Ease(0.02f, 0.15f, lip - next.y)));
                    way.Add((at = next, t + 0.02f, white));
                    if (at.y < Top(new Vector2(at.x, at.z)) - 0.04f) break;
                }
                lands += Vector2.Dot(new Vector2(at.x, at.z) - k.at, k.along) / n;
                reach += Mathf.Abs(Vector2.Dot(new Vector2(at.x, at.z) - k.at, Across(k)) - gap) / n;
            }
            (Vector3 at, float t, float white) Of(int a, float part)
            {
                var way = threads[Mathf.Clamp(a, 0, n - 1)];
                float i = part * (way.Count - 1.001f);
                var (x, y) = (way[(int)i], way[(int)i + 1]);
                return (Vector3.Lerp(x.at, y.at, i % 1), Mathf.Lerp(x.t, y.t, i % 1), Mathf.Lerp(x.white, y.white, i % 1));
            }
            for (int r = 0; r < m; r++)
            {
                var line = Enumerable.Range(0, n).Select(a => Of(a, r / (m - 1f))).ToArray();
                // Water holds together: each by itself, they left a crease where two stones meet.
                for (int even = fine ? 2 : 1; even > 0; even--)
                    line = line.Select((x, a) => (l: line[Mathf.Max(0, a - 1)], x, w: line[Mathf.Min(n - 1, a + 1)])).Select(q => (q.x.at / 2 + (q.l.at + q.w.at) / 4, q.x.t / 2 + (q.l.t + q.w.t) / 4, q.x.white / 2 + (q.l.white + q.w.white) / 4)).ToArray();
                for (int a = 0; a < n; a++)
                {
                    float e = a / (n - 1f) * 2 - 1;
                    var (at, t, white) = line[a];
                    float rock = Crest(new Vector2(at.x, at.z), at.y) + 0.012f;
                    if (rock > at.y && rock < at.y + 0.12f) at.y = rock;
                    s.points.Add(at);
                    s.tangents.Add(new Vector4(k.along.x, 0, k.along.y, 1));
                    s.uvs.Add(new Vector2(id * 100 + 50 + e * half, t));
                    s.colours.Add(new Color(e * 0.5f + 0.5f, white, 0.125f, r == 0 ? 0 : 1));
                }
            }
            s.Weave(begin, m, n);
            Debug.Log($"STREAM drape at {run[j].s:0.0} m, {gap:0.00} aside: {2 * half:0.00} wide, lands {lands:0.00} m out within {reach:0.00}, {threads[n / 2].Count * 0.02f:0.00} s");
            Heap(lands + 0.35f, half + 0.35f, 0.7f);
            foreach (float off in new[] { -0.55f, 0.1f, 0.6f }) Springs(off * half, 0.17f, 0.5f + 0.2f * off, 2 - 0.4f * off * off, lands - 0.02f, 1.6f, 0.95f); // as wide as it lands
        }
        // Where it lands it heaps up and boils, whiter than anything around it. Blue: a half, red: 0 in the middle and 1 at its edge, uv0.y: metres along.
        void Heap(float far, float wide, float along)
        {
            int n = fine ? 7 : 4, begin = s.points.Count, id = 1 + (int)(seed * 97);
            for (int r = 0; r < n; r++)
                for (int a = 0; a < n; a++)
                {
                    float u = a / (n - 1f) * 2 - 1, v = r / (n - 1f) * 2 - 1, edge = Mathf.Min(1, Mathf.Sqrt(u * u + v * v));
                    var p = At((seed - 0.5f) * 0.5f + u * wide, far + v * along);
                    s.points.Add(new Vector3(p.x, Top(p) + 0.02f + (0.02f + 0.09f * Noise(p.x * 4, p.y * 4)) * share * (1 - edge * edge), p.y));
                    s.tangents.Add(new Vector4(k.along.x, 0, k.along.y, 1));
                    s.uvs.Add(new Vector2(id * 100 + 50 + u * wide, v * along));
                    s.colours.Add(new Color(edge, 1, 0.5f, 1));
                }
            s.Weave(begin, n, n);
        }
        Drape();
    }

    /// The round pool: water that streams outwards from where the fall lands, and its floor of stones.
    static void Pool()
    {
        var part = new GameObject("Plunge pool").transform;
        part.SetParent(root, false);
        Shape Disc(bool water, int rings, int around)
        {
            var s = new Shape();
            for (int r = 0; r < rings; r++)
                for (int a = 0; a <= around; a++)
                {
                    float turn = a * Mathf.PI * 2 / around, out_ = Mathf.Pow(r / (rings - 1f), 0.8f);
                    // The stones reach further than the water, but not up onto the ledge behind the fall.
                    var rim = new Vector2(Mathf.Cos(turn) * Brook.PoolWide, Mathf.Sin(turn) * Brook.PoolLong) * (water ? 1.2f : Mathf.Lerp(1.2f, 1.35f, Ease(-0.4f, 0.2f, Mathf.Sin(turn)))) + new Vector2(0, Brook.PoolOut);
                    var local = Vector2.Lerp(new Vector2(0, Brook.Landing), rim, out_);
                    var p = Brook.Place(local.x, local.y);
                    float from = (local - new Vector2(0, Brook.Landing)).magnitude;
                    if (!water)
                    {
                        if (!Brook.Bed(p, out float y)) y = Y(p);
                        float edge = Ease(0.9f, 1, out_), wet = Brook.Floor - y;
                        y = Mathf.Lerp(y + (Noise(p.x / 0.6f, p.y / 0.6f) - 0.5f) * 0.16f, Y(p) + 0.03f, edge);
                        if (wet < 0.05f) y = Mathf.Max(y, Y(p) + 0.05f); // the dry ground would hide the soaked stones at the edge
                        s.points.Add(new Vector3(p.x, y, p.y));
                        s.uvs.Add(p / 2.6f);
                        s.colours.Add(new Color(0.45f, r == rings - 1 ? 1 : Ease(0.84f, 1, out_ + (Noise(p.x / 1.4f + 9, p.y / 1.4f) - 0.5f) * 0.12f), Damp(wet, 0.25f), wet > 0 ? 0.45f * Ease(0.5f, 0.25f, Brook.PoolPace(from)) * Ease(0.4f, 1.4f, wet) : Ease(-0.02f, -0.3f, wet) * 0.8f));
                        continue;
                    }
                    var away = (p - Brook.Place(0, Brook.Landing)).normalized;
                    if (r == 0) away = Brook.Face;
                    // The water under the fall heaves.
                    float boil = Ease(4.5f, 1, from), lift = boil * 0.26f + (Noise(p.x * 1.3f, p.y * 1.3f) - 0.5f) * 0.22f * Ease(6, 1.5f, from) + Ease(2.9f, 1.4f, from) * (0.05f + 0.25f * Mathf.Pow(Noise(p.x * 2.3f + 5, p.y * 2.3f), 2)); // in heads, or the fall ended on it in a straight line
                    s.points.Add(new Vector3(p.x, Brook.Floor + lift, p.y));
                    s.normals.Add(Vector3.up);
                    s.tangents.Add(new Vector4(away.x, 0, away.y, 1));
                    s.uvs.Add(new Vector2(a * 24f / around, from));
                    float speed = Brook.PoolPace(from), white = Mathf.Max(Ease(7.6f, 3.6f, from), 0.75f * Ease(9.5f, 3.5f, from));
                    // Towards the outflow it draws together and the sheet of the stream takes over.
                    s.colours.Add(new Color(speed / 5, white, 1, 1));
                }
            s.Weave(0, rings, around + 1, true);
            return s;
        }
        var bed = Disc(false, 30, 72).Save("pool_bed");
        var floor = Put(part, "rock pool", bed, bedSkin, false);
        floor.gameObject.AddComponent<MeshCollider>().sharedMesh = bed;
        Levels(part, (0.02f, new[] { floor, Put(part, "water", Disc(true, 30, 72).Save("pool_water"), waterSkin, false) }));
    }

    // ---------------------------------------------------------------- stones

    const float Little = 0.46f; // stones up to some 55 cm have 450 triangles even near by, larger ones 2200
    /// The same mesh with fewer triangles, by Unity's own hand.
    static Mesh Fewer(Mesh mesh, int most)
    {
        var all = Object.Instantiate(mesh);
        MeshLodUtility.GenerateMeshLods(all, -1);
        int level = 0;
        while (level < all.lodCount - 1 && all.GetLod(0, level).indexCount > most * 3) level++;
        var range = all.GetLod(0, level);
        // Mesh.GetIndices with a level gives nothing but noughts here: all stones far off had one point.
        using var raw = Mesh.AcquireReadOnlyMeshData(all);
        var faces = (all.indexFormat == IndexFormat.UInt16 ? raw[0].GetIndexData<ushort>().Select(v => (int)v) : raw[0].GetIndexData<int>().ToArray()).Skip((int)range.indexStart).Take((int)range.indexCount).ToList();
        var used = faces.Distinct().ToList();
        if (used.Count < 20) throw new System.Exception($"{mesh.name}: {used.Count} points and {faces.Count} indices in level {level} of {all.lodCount}");
        var place = used.Select((v, i) => (v, i)).ToDictionary(t => t.v, t => t.i);
        T[] Of<T>(T[] from) => used.Select(v => from[v]).ToArray();
        return new Mesh { name = mesh.name + " far", vertices = Of(mesh.vertices), normals = Of(mesh.normals), uv = Of(mesh.uv), triangles = faces.Select(v => place[v]).ToArray() };
    }

    static void Boulders()
    {
        // Read the forest's stones once: the middle level for near, the last for far.
        var shapes = Enumerable.Range(0, 13).Select(i =>
        {
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Cover + $"rock_{i}.fbx").GetComponentsInChildren<MeshFilter>();
            return new[] { '0', '1', '2' }.Select(l => parts.First(f => f.name[^1] == l)).Select(f => (mesh: f.sharedMesh, turn: f.transform.localToWorldMatrix)).ToArray();
        }).Select(l => l.Append((mesh: Fewer(l[2].mesh, 150), l[2].turn)).Append((mesh: Fewer(l[2].mesh, 60), l[2].turn)).ToArray()).ToArray();
        // 2200 triangles for what is larger than some 55 cm, 450 for what is smaller or 20 m off, 150 for what is no larger than two hands, 60 for those further off, for all small ones 35 m off and for what is no wider than some 30 cm.
        static int Detail(Matrix4x4 at, int level) => at.lossyScale.x >= Little ? level + 1 : at.lossyScale.x < 0.145f ? 4 : level == 0 && at.lossyScale.x > 0.2f ? 2 : level == 0 || level == 1 && at.lossyScale.x > 0.2f ? 3 : 4;
        var skins = new[] { StoneSkin("stones_1", Cover + "rock_moss_set_01"), StoneSkin("stones_2", Cover + "rock_moss_set_02") };
        foreach (var f in finish) f();
        finish.Clear();
        foreach (var skin in skins) Forest.Boulder(skin);

        // Flat ones first: most of them lies close under their top.
        var tables = Enumerable.Range(0, 13).OrderByDescending(kind =>
        {
            var (mesh, own) = shapes[kind][1];
            var points = mesh.vertices.Select(v => Matrix4x4.TRS(Vector3.zero, own.rotation, own.lossyScale).MultiplyPoint3x4(v)).ToArray();
            float low = points.Min(p => p.y), high = points.Max(p => p.y), wide = points.Max(p => Mathf.Abs(p.x));
            var tops = points.GroupBy(p => (Mathf.FloorToInt(p.x / wide * 6), Mathf.FloorToInt(p.z / wide * 6))).Select(g => g.Max(p => p.y)).ToArray();
            return tops.Count(t => t > Mathf.Lerp(low, high, 0.75f)) / (float)tops.Length;
        }).ToArray();
        var pointed = tables.Skip(9).ToArray();

        Lay();
        var put = new List<(int kind, Matrix4x4 at, float level, Vector2 spot, float soaked, int coarser)>(); // soaked: metres above the water that are wet; coarser: 1 for what others hide the most of
        var feet = Object.FindAnyObjectByType<GroundCover>().trodden.Select(c => ((Vector2)c + Vector2.one / 2) / 2).ToArray();
        var bits = new System.Random(9);
        var bedded = new Dictionary<Matrix4x4, Plane>(); // stones half sunk in the gravel, and its surface there
        var trees = root.Cast<Transform>().Where(c => c.name is "Bank alder" or "Young fir").OrderByDescending(t => t.localScale.y).ToArray(); // the larger first: of two that a boulder moves to one place the smaller goes
        var leaning = new List<(Vector2 at, Vector2 down, float reach, float level)>(); // large ones whose foot shows on the side the bank falls to
        // `above`: how far its top stands out of the water. It lies on the bed all the same, and is made large enough for that. `more`: further still, without the current knowing: the fish lie where they lay.
        void Stone(Vector2 p, float size, float level, float sunk = 0.5f, float above = 0, float most = 1.5f, float more = 0)
        {
            // On the shoulder above the fall a block would stand against the sky like a cone.
            if (Brook.Local(p).y < 2 && Brook.Local(p).y > -34) (size, sunk) = (Mathf.Min(size, 0.4f), 0.6f);
            bool bank = FromWater(p) > 0.9f;
            bool ashore = bank || size > 0.6f && above == 0 && FromWater(p) > 0.2f, land = !Brook.Bed(p, out float y) || ashore; // a large one at the water's very edge hung over the bank too
            var asked = p; // there the current knows it
            if (land) y = Y(p);
            int kind = rng.Next(13);
            if (size > 0.8f && pointed.Contains(kind)) kind = tables[size > 1.1f ? 0 : 1]; // they stand like pyramids
            float flat = R(0.75f, 1.1f);
            var turn = Quaternion.Euler(R(-14, 14), R(0, 360), R(-14, 14));
            var (mesh, own) = shapes[kind][1];
            var m = Matrix4x4.TRS(Vector3.zero, turn, new Vector3(1, flat, 1)) * Matrix4x4.TRS(Vector3.zero, own.rotation, own.lossyScale);
            float top = bank ? 1 : mesh.vertices.Max(v => m.MultiplyPoint3x4(v).y) - sunk * 0.6f, least = size;
            float Reaching(float high, float most) => Mathf.Clamp((level + high - y) / top, least, most);
            if (above > 0) size = Reaching(above, most);
            float drawn = above > 0 ? Reaching(above + more, most) : size, high = y + drawn * top - level;
            // A stone just under the surface lay there as if under a pane of glass: it stands out, or lies deep.
            if (!bank && high > -0.15f && high < 0.08f) high = y + (drawn = Reaching(0.1f, Mathf.Max(least, size * 1.7f))) * top - level;
            if (bank && feet.Any(f => (f - p).magnitude < size * 0.6f + 0.2f)) return; // nobody treads a path into a block
            var lies = new Vector3(p.x, y - drawn * sunk * 0.6f, p.y);
            if (land)
            {
                // On a slope it lies as the slope does, on its broad side and a third or more in the ground: upright, a large one touched it at one point like an egg.
                float reach = 0, low = float.MaxValue, high_ = float.MinValue;
                foreach (var v in mesh.vertices) { var at = m.MultiplyPoint3x4(v); (low, high_, reach) = (Mathf.Min(low, at.y), Mathf.Max(high_, at.y), Mathf.Max(reach, 0.8f * drawn * new Vector2(at.x, at.z).magnitude)); }
                Vector3 up;
                float hangs;
                for (int back = 0; ; back++)
                {
                    y = Y(p);
                    up = new Vector3(Y(p - Vector2.right * reach) - Y(p + Vector2.right * reach), 2 * reach, Y(p - Vector2.up * reach) - Y(p + Vector2.up * reach)).normalized;
                    foreach (var side in new[] { Vector2.right, Vector2.up }) y = Mathf.Min(y, (Y(p - side * reach) + Y(p + side * reach)) / 2); // on a ridge as deep as its ends need
                    // Over the edge of a bank the ground falls away faster than that slope: there its underside hung in the air. A large one lies further back.
                    var tilt = Quaternion.FromToRotation(Vector3.up, up);
                    float deep = low + Mathf.Lerp(0.35f, 0.6f, sunk) * (high_ - low);
                    hangs = size <= 0.6f ? 0 : mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).Where(at => at.y < deep).Max(at => { var v = tilt * (at - Vector3.up * deep) * drawn; return y + v.y - Y(p + new Vector2(v.x, v.z)); }); // what should be under the ground
                    var behind = p + (p - Beside(p).at).normalized * 0.15f;
                    if (size <= 0.6f || !ashore || back == 8 || hangs < 0.12f * drawn * (high_ - low) || feet.Any(f => (f - behind).magnitude < size * 0.6f + 0.2f)) break;
                    p = behind;
                }
                turn = Quaternion.FromToRotation(Vector3.up, up) * turn;
                lies = new Vector3(p.x, y, p.y) - up * (drawn * (low + Mathf.Lerp(0.35f, 0.6f, sunk) * (high_ - low)) + (size > 0.6f ? Mathf.Clamp(hangs, 0, 0.4f * drawn * (high_ - low)) : 0));
                if (size > 0.6f && hangs > 0.08f) leaning.Add((p, new Vector2(up.x, up.z).normalized, reach, level));
                // No tree stands in a boulder: it moves out behind it, away from the brook.
                if (size > 0.6f)
                    foreach (var tree in trees)
                    {
                        if (tree == null) continue;
                        var stem = new Vector2(tree.position.x, tree.position.z);
                        if ((stem - p).magnitude > reach + 0.2f) continue;
                        var away = (stem - Beside(stem).at).normalized;
                        while ((stem - p).magnitude <= reach + 0.2f) stem += away * 0.1f;
                        if (feet.Any(f => (f - stem).magnitude < 0.8f) || trees.Any(t => t && t != tree && new Vector2(t.position.x - stem.x, t.position.z - stem.y).magnitude < 0.5f)) Object.DestroyImmediate(tree.gameObject);
                        else tree.position = Rooted(stem, tree.localScale.y, 0.1f);
                    }
            }
            put.Add((kind, Matrix4x4.TRS(lies, turn, new Vector3(drawn, drawn * flat, drawn)), level, p, 0.28f, 0));
            if (!bank) stones.Add((asked, size * 0.75f, high));
            // What broke off it lies at its foot, half in the ground.
            else if (size > 0.6f) for (int i = 0; i < 3; i++) Stone(p + (Vector2)(Quaternion.Euler(0, 0, (float)bits.NextDouble() * 360) * Vector2.right) * size * (0.55f + 0.3f * (float)bits.NextDouble()), 0.1f + 0.16f * (float)bits.NextDouble(), level, 0.5f);
        }
        // A boulder so wide that stands dry with its top at a height, its foot in the bed whatever that takes.
        // `wedged`: laid by the flood on its broad side, along or across the flow, tilted by 4 to 16 degrees, most of them downstream against the next. `lies`: small, on the ground as it finds it, whatever `top` says.
        // Returns how wide it became, 0 if it was not laid.
        float Block(Vector2 p, float wide, float top, float level, Vector2 along = default, float front = 0, bool wedged = false, bool lies = false, float soaked = 0.28f, int coarser = 0)
        {
            if (feet.Any(f => (f - p).magnitude < wide * 0.5f + 0.2f)) return 0;
            if (lies && FromWater(p) > 0.9f || !Brook.Bed(p, out float y)) y = Y(p); // out there the land lies as it likes, and a stone hung over it
            else if (Brook.Bed(p + along * (wide * 0.35f), out float lower)) y = Mathf.Min(y, lower); // on the side it falls to its foot hung in the air
            bool steep = Steep(p, wide, out float seen);
            if (steep) y = Mathf.Min(y, seen);
            int kind = rng.Next(13);
            if (wedged) while (pointed.Contains(kind)) kind = rng.Next(13); // like teeth, side by side
            else if (kind == 3) kind = 6;
            var (mesh, own) = shapes[kind][1];
            const float lean = 9;
            var turn = Quaternion.Euler(R(-lean, lean), R(0, 360), R(-lean, lean));
            if (wedged)
            {
                var over = Quaternion.Euler(0, R(-50, 50) + (R(0, 1) < 0.75f ? 0 : 180), 0) * new Vector3(along.y, 0, -along.x);
                turn = Quaternion.AngleAxis(R(4, 16), over) * Quaternion.Euler(0, Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg + rng.Next(4) * 90 + R(-20, 20), 0);
            }
            var points = mesh.vertices;
            Bounds Box(float flat)
            {
                var m = Matrix4x4.TRS(Vector3.zero, turn, new Vector3(1, flat, 1)) * Matrix4x4.TRS(Vector3.zero, own.rotation, own.lossyScale);
                var box = new Bounds(m.MultiplyPoint3x4(points[0]), Vector3.zero);
                foreach (var v in points) box.Encapsulate(m.MultiplyPoint3x4(v));
                return box;
            }
            var round = Box(1);
            for (int n = 0; wedged && n < 6 && round.size.y > 0.75f * Mathf.Min(round.size.x, round.size.z); n++) { turn = Quaternion.AngleAxis(R(5, 25), new Vector3(along.y, 0, -along.x)) * Quaternion.Euler(0, R(0, 360), 0); round = Box(1); } // no flood leaves one standing on its end
            float size = wide * 2 / (round.size.x + round.size.z);
            if (lies) top = y + round.size.y * size * R(0.5f, 0.75f);
            float need = (top - y + 0.12f) / (round.size.y * size);
            float grown = Mathf.Clamp(need, 1, 1.35f); // drawn up only, it was a post, its grain in long stripes
            size *= grown;
            float flat = Mathf.Clamp(need / grown, 0.75f, 1.15f);
            if (!steep) top = Mathf.Max(top - 0.2f, Mathf.Min(top, y - 0.05f + round.size.y * size * flat)); // rather lower than hanging in the air; in a cascade it gets another under it, and steps keep their height
            float high = round.size.y * size * flat;
            // In a cascade the water falls past it: only its foot is brown with algae as under water.
            put.Add((kind, Matrix4x4.TRS(new Vector3(p.x + along.x * front, top - Box(flat).max.y * size, p.y + along.y * front), turn, new Vector3(size, size * flat, size)), steep ? Mathf.Min(level, top - 0.85f * high) : level, p, soaked, coarser));
            if (steep && top - high > y + (wedged ? 0.25f : 0.08f)) Block(p + along * (wide * 0.15f), Mathf.Max(wide * 1.15f, 0.7f), top - high * 0.6f, Mathf.Min(level, top - high * 0.6f - 0.3f), along, front: wide * 0.15f, wedged: wedged, soaked: soaked, coarser: 1); // it lies on another, which stands out through the falling water, or the upper one seems to float
            return wide * grown;
        }
        foreach (var run in new[] { Brook.Down, Brook.Up })
            for (int i = 4; i < run.Length - 1; i++)
            {
                var k = run[i];
                float steep = Mathf.Clamp01((run[Mathf.Max(0, i - 12)].level - run[Mathf.Min(run.Length - 1, i + 12)].level) / 4), side = rng.Next(2) * 2 - 1;
                bool brink = run == Brook.Up && k.s > run[^1].s - 5;
                int had = put.Count;
                // A sill of stones holds every step, others line the edge, a few lie in the water.
                if (k.drop > 0.35f && rng.NextDouble() < 0.75 && !brink) Stone(k.at + Across(k) * (side * k.half * R(0.45f, 1.25f)), R(0.35f, 0.85f), k.level);
                if (rng.NextDouble() < 0.3 + 0.35 * steep) Stone(k.at + Across(k) * (side * (k.half + R(-0.25f, 1.3f))), R(0.14f, 0.45f) * (1 + steep * 0.7f), k.level);
                if (rng.NextDouble() < 0.09 && !brink) Stone(k.at + Across(k) * R(-0.7f, 0.7f) * k.half, R(0.16f, 0.4f), k.level);
                if (rng.NextDouble() < 0.05 + 0.1 * steep && !brink) Stone(k.at + Across(k) * (side * (k.half + R(0.8f, 3.2f))), R(0.6f, 1.35f), k.level);
                // In a cascade the rows below take the place of what lies in the water; the current keeps it.
                if (Cascade(run, i)) for (int q = put.Count - 1; q >= had; q--) if ((put[q].spot - k.at).magnitude < k.half + 0.3f) put.RemoveAt(q);
            }
        // Down in the meadow a block stands in the deeper water every dozen metres: behind it the water is slack, with a seam on either side, and there the trout hold.
        var own = new System.Random(5);
        Blocks.Clear();
        for (int i = Land.Small ? 60 : 330; i < Brook.Down.Length - 50; i++)
        {
            var k = Brook.Down[i];
            if (k.deep < 0.4f || k.drop > 0.05f) continue;
            float size = 0.7f + 0.3f * (float)own.NextDouble(), side = own.Next(2) * 2 - 1;
            Blocks.Add(k.at + Across(k) * (side * k.half * (0.25f + 0.2f * (float)own.NextDouble())));
            Stone(Blocks[^1], size, k.level, 0.1f, 0.12f + 0.18f * (float)own.NextDouble());
            i += own.Next(20, 34);
        }
        // On the fan stones stand out of flat water: the shader lays a white collar before each, and nothing else there is white.
        int bare = put.Count;
        for (int i = 0; i < Brook.Down.Length - 14; i++)
        {
            var k = Brook.Down[i];
            if (k.fan < 0.5f || own.NextDouble() > 0.3) continue;
            Stone(k.at + Across(k) * (k.half * (-0.9f + 1.8f * (float)own.NextDouble())), 0.25f + 0.3f * (float)own.NextDouble(), k.level, 0.25f, 0.08f + 0.2f * (float)own.NextDouble());
        }
        Debug.Log($"STREAM stones on the fan {put.Count - bare}");
        // Half sunk along the line where gravel and grass meet.
        for (int i = 12; i < Brook.Down.Length - 20; i++)
        {
            if (own.NextDouble() < 0.45) continue;
            var k = Brook.Down[i];
            float far = (float)own.NextDouble(), small = (float)own.NextDouble();
            Stone(k.at + Across(k) * ((own.Next(2) * 2 - 1) * (k.half + 0.95f + far * far * 2.6f)), 0.1f + 0.26f * small * small, k.level, 0.55f);
        }
        // Blocks that fell from the wall lie around the pool, the path to the ledge stays open: on either side it climbs from the bank along the wall.
        var path = new Vector2[] { new(18, 17), new(17, 11), new(14, 5.8f), new(11, 3.6f), new(8, 0.6f) };
        bool OnPath(Vector2 l) => path.Zip(path.Skip(1), (a, b) => (new Vector2(Mathf.Abs(l.x), l.y) - Vector2.Lerp(a, b, Mathf.Clamp01(Vector2.Dot(new Vector2(Mathf.Abs(l.x), l.y) - a, b - a) / (b - a).sqrMagnitude))).magnitude).Min() < 2.6f;
        for (int i = 0; i < 70; i++)
        {
            float a = R(0, Mathf.PI * 2), far = R(0.97f, 1.5f);
            var local = new Vector2(Mathf.Cos(a) * Brook.PoolWide * far, Brook.PoolOut + Mathf.Sin(a) * Brook.PoolLong * far);
            if (local.y < Brook.WallAt(local.x) + 3.5f || Mathf.Abs(local.x) < 3 && local.y > 14 || OnPath(local)) continue;
            Stone(Brook.Place(local.x, local.y), far < 1.15f ? R(0.2f, 0.75f) : R(0.3f, 1.6f), Brook.Floor);
        }

        // Three boulders stand where the water comes down and part it.
        foreach (var (right, out_, size) in new[] { (1.5f, 4.9f, 0.9f), (-1.1f, 5.4f, 0.8f), (-2.6f, 4.3f, 0.9f) }) stones.Add((Brook.Place(right, out_), size, 0.5f));
        foreach (var (_, right, front, top, wide, _) in Perched) if (top > 30) stones.Add((Brook.Place(right, front - wide / 2), wide / 2, 0.5f));

        // Loose bars lie across every riffle: that is what its water breaks on. A fourth of the stones only just stays under. With numbers of their own, or everything else would come to lie elsewhere.
        var before = rng;
        rng = new System.Random(41);
        var lees = new System.Random(47);
        float L(float a, float b) => a + (b - a) * (float)lees.NextDouble();
        var lee = new List<(Vector2 at, float wide, float top, float level)>();
        int riffles = put.Count;
        for (int i = 20; i < Brook.Down.Length - 14; i += rng.Next(3, 6))
        {
            var k = Brook.Down[i];
            if (Riffle(k) < 0.3f || k.fan > 0.5f) continue;
            float lean = R(-0.5f, 0.5f);
            for (float off = -k.half * R(0.7f, 1); off < k.half; off += R(0.4f, 0.95f))
            {
                float small = R(0, 1);
                if (rng.NextDouble() < 0.3) continue;
                Stone(k.at + Across(k) * off + k.along * (off * lean + R(-0.3f, 0.3f)), 0.15f + 0.3f * small * small, k.level, 0.3f, rng.NextDouble() < 0.25 ? 0 : 0.03f + 0.17f * small, 1.5f, 0.05f + 0.2f * small * small);
                // Small ones gather in the lee of a large one.
                if (small > 0.6f) for (int l = 0; l < 2; l++) lee.Add((put[^1].spot + k.along * L(0.45f, 0.9f) + Across(k) * L(-0.35f, 0.35f), L(0.18f, 0.34f), k.level + L(0.02f, 0.09f), k.level));
            }
        }
        // Made large enough to reach from the bed to the surface, stones meant to be two hands wide had become slabs of two and three metres just under it, and the steps had neither pools nor ledges. Only what is drawn: `stones`, and with it the current, the seams and the fish, stays.
        int slabs = 0;
        for (int q = 0; Land.Small && q < put.Count; q++)
        {
            var one = put[q];
            int near = Enumerable.Range(0, Brook.Down.Length).OrderBy(i => (Brook.Down[i].at - one.spot).sqrMagnitude).First();
            var k = Brook.Down[near];
            if (k.s is < 8 or > 28 || (k.at - one.spot).magnitude > k.half) continue;
            var (form, lain) = shapes[one.kind][1];
            var box = GeometryUtility.CalculateBounds(form.vertices, one.at * Matrix4x4.TRS(Vector3.zero, lain.rotation, lain.lossyScale));
            float wide = Mathf.Max(box.size.x, box.size.z), less = Mathf.Lerp(0.4f, 0.75f, Noise(one.spot.x * 1.7f, one.spot.y * 1.7f)) / wide;
            if (wide < 0.8f) continue;
            var top = new Vector3(box.center.x, box.max.y, box.center.z);
            float hangs = box.max.y - box.size.y * less - (k.level - k.deep - 0.05f);
            one.at = Matrix4x4.Translate(top + Vector3.down * Mathf.Max(0, hangs)) * Matrix4x4.Scale(Vector3.one * less) * Matrix4x4.Translate(-top) * one.at;
            put[q] = one;
            slabs++;
        }
        Debug.Log($"STREAM {slabs} slabs in the steps made as small as they were meant");
        // The boulders that hold the steps, shoulder to shoulder and dry, with the gaps between them that the water falls through. They part no water in Brook.Pace: the riffles drift as before, and with them the seams the fish know.
        rng = new System.Random(43);
        foreach (var (at, wide, top, level) in lee) Block(at, wide, top, level);
        // Where the fall lands: one round block in the place of the wall's box (Scans), one over the other.
        Block(Brook.Place(1.5f, 5), 1.9f, Brook.Floor + 0.55f, Brook.Floor);
        Block(Brook.Place(-1.1f, 5.5f), 2.1f, Brook.Floor + 0.6f, Brook.Floor);
        int sills = put.Count;
        var calm = Brook.Down.Where(n => n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f).ToArray();
        var holds = calm.Select(n => n.at).ToArray(); // where Holding lets fish stand
        var pools = new List<Brook.Node>(); // and where it does put them: one in 6 m, as in Holding.Begin
        foreach (var c in calm) if (pools.Count == 0 || c.s - pools[^1].s > 6) pools.Add(c);
        var great = new List<(Vector2 at, float wide)>();
        lee.Clear();
        // `cascade`: one boulder as large as a man from gap to gap, and in the gaps and at their feet what the flood has jammed there, in three sizes.
        void Row(int i, float at, float up, float down, bool cascade = false)
        {
            var k = Brook.Down[i];
            var gaps = Gaps(k, i);
            // On the side of the way it ends in the water: a boulder that reached into the way was taken out whole, and the water hung there from bank to bank.
            float past(float side) => cascade && inside[i] == side ? -0.2f : 0.4f;
            float from = -k.half - past(-1);
            // Under each gap lies the stone over which it falls.
            if (cascade)
                foreach (float gap in gaps)
                {
                    var q = Between(Brook.Down, Along(Brook.Down, i, gap));
                    Block(q.at + Across(q) * gap - q.along * 0.3f, 2 * Wide(k, i, gap) + 0.3f, up - 0.07f, down, q.along, soaked: 2.5f, coarser: 1);
                }
            for (int g = 0; g <= gaps.Length; g++)
            {
                float to = g < gaps.Length ? gaps[g] - Wide(k, i, gaps[g]) : k.half + past(1), wide = to - from;
                // A great one and a small one, now this side and now that: all of a size, row behind row, they were a flight of stairs.
                bool two = wide > (cascade ? 2.1f : 0.8f), first = rng.Next(2) == 0;
                float share = two ? R(0.6f, 0.78f) : 1;
                for (int b = 0; b < (two ? 2 : 1) && wide > 0.25f; b++)
                {
                    float own = wide * (b == 0 == first ? share : 1 - share), off = b == 0 ? from + own / 2 : to - own / 2;
                    if (!two) (own, off) = (wide, (from + to) / 2);
                    Ragged(Brook.Down, i, off, out float place);
                    var q = Between(Brook.Down, cascade ? Along(Brook.Down, i, off) : Mathf.Max(0, 2 * i + at - place));
                    var p = q.at + Across(q) * off + q.along * R(-0.2f, 0.25f);
                    bool fish = (cascade ? pools.Select(n => n.at) : holds).Any(h => (h - p).magnitude < own * 0.5f + 0.3f);
                    if (fish && cascade)
                    {
                        // In the steps only where one does stand, and there a flat-topped one just below it: with none the pool ended over a wall of gravel, its water cut off as with a ruler.
                        while (pools.Any(n => (n.at - p).magnitude < own * 0.56f + 0.3f)) p += q.along * 0.1f;
                        var dice = rng;
                        rng = new System.Random(i); // or all below it came to lie elsewhere
                        Debug.Log($"STREAM row at {k.s:0.0} m: a fish stands there, its boulder {own:0.0} wide lies {(p - q.at).magnitude:0.0} m off, {Block(p, own * 1.05f, up - 0.08f, Mathf.Lerp(down, up, 0.15f), q.along, wedged: true, soaked: 2):0.0} wide, the water there {up - k.level:0.00} above the brook's"); // a hand under the water, for it is a broad one: lower, the lip showed as straight as a ruler over the gravel; 15 cm higher, 16 lines of 184 lay on a stone, so 14
                        rng = dice;
                    }
                    if (fish) continue;
                    float low = cascade ? Mathf.Lerp(down, up, 0.15f) : down - 0.04f; // the water at its foot: by one half way up, the foot was brown with algae in the open air
                    float laid = Block(p, own * (cascade ? 1.12f : 0.98f), // in the riffles they reached into the gap, and its water was a bent ribbon
                         up + (Mathf.Abs(off) > k.half * 0.8f ? R(0.05f, 0.15f) : own > 0.8f ? R(cascade ? 0.18f : 0.1f, cascade ? 0.42f : 0.36f) : R(cascade ? 0.12f : 0.04f, cascade ? 0.3f : 0.2f)), low, q.along, wedged: cascade, soaked: 0.1f + 2 * Mathf.Max(0, up - low)); // to a hand above where the water comes over; its back stays dry
                    if (laid > 0) great.Add((p, laid));
                    if (cascade)
                        foreach (var (many, least, most) in new[] { (1, 0.4f, 0.6f), (2, 0.22f, 0.36f), (3, 0.11f, 0.2f) })
                            for (int l = 0; l < many; l++)
                            {
                                float beside = (rng.Next(2) * 2 - 1) * own * R(0.35f, 0.62f), small = R(least, most);
                                // Not where the water comes down: a round stone stood dry in the middle of the fall.
                                float room = Mathf.Max(0, gaps.Min(gap => (gap - off) * beside > 0 ? Mathf.Abs(gap - off) : 9) - 0.4f - small * 0.5f);
                                beside = Mathf.Clamp(beside, -room, room);
                                Block(p + Across(q) * beside + q.along * R(-0.2f, 0.95f), small, 0, down, q.along, lies: true, soaked: 0.8f);
                            }
                    else for (int l = rng.Next(5) / 2; l > 0; l--) lee.Add((p + q.along * (own * 0.5f + R(0.1f, 0.45f)) + Across(q) * R(-0.35f, 0.35f), R(0.15f, 0.42f), down + R(0, 0.12f), down));
                }
                if (g < gaps.Length) from = gaps[g] + Wide(k, i, gaps[g]);
            }
        }
        // The sides of the pools under the falls are the flood's boulders, not a slope of pebbles.
        void Sides(int i)
        {
            int next = rows.Where(j => j > i).Append(i + 8).Min();
            foreach (int side in new[] { 1, -1 })
                for (float at = i + R(0.5f, 0.9f); at < Mathf.Min(next - 0.4f, i + 5); at += R(0.7f, 1.2f))
                {
                    var q = Between(Brook.Down, at);
                    float wide = R(0.38f, 0.8f), off = side * (q.half + (side == inside[i] ? R(-0.8f, -0.45f) : R(-0.45f, 0))); // clear of the way up
                    var p = q.at + Across(q) * off;
                    if (holds.Any(h => (h - p).magnitude < wide * 0.5f + 0.3f)) continue;
                    Block(p, wide, Gravel(Brook.Down, at, off, p) + R(0.04f, 0.2f), after[i], q.along, wedged: true, soaked: 0.4f + 0.8f * Ease(i + 3, i + 1, at), coarser: 1);
                }
        }
        for (int i = 8; i < Brook.Down.Length - 2; i++)
        {
            var k = Brook.Down[i];
            if (k.step > 0) Row(i, 0.4f, k.level, Brook.Down[i + 1].level);
            if (!rows.Contains(i)) continue;
            // Each with dice of its own, or every change at one fall moved the boulders of all below.
            var others = rng;
            rng = new System.Random(45 + i);
            Sides(i);
            Row(i, 0, stands[i], after[i], true);
            rng = others;
        }
        foreach (var (at, wide, top, level) in lee) if (!great.Any(g => (g.at - at).magnitude < g.wide * 0.5f + 0.05f)) Block(at, wide, top, level); // not on the back of the next one
        var ways = new List<(Vector2 at, float top)>();
        Ways();
        // Cobbles along the water, single and in drifts, the larger the nearer: the gravel beside them is a picture with stones to a hand's breadth.
        rng = new System.Random(59);
        int cobbles = put.Count;
        for (int i = 16; i < Brook.Down.Length - 16; i++)
            foreach (int side in new[] { 1, -1 })
            {
                float at = i + R(-0.5f, 0.5f), near = R(0, 1), big = R(0, 1), drift = Noise(i * 0.13f + 40, side * 9.7f);
                var k = Between(Brook.Down, at);
                float wide = 0.1f + 0.08f * near + (1 - near) * 0.34f * big * big * big, off = side * (k.half - 0.3f + 1.7f * near * near);
                if (R(0, 1) > Ease(0.35f, 0.6f, drift) || k.drop > 0.2f) continue;
                var p = k.at + Across(k) * off;
                if (holds.Any(h => (h - p).magnitude < 0.6f) || ways.Any(w => (w.at - p).magnitude < 0.9f)) continue;
                Block(p, wide, Gravel(Brook.Down, at, off, p) + wide * R(0.2f, 0.45f), k.level);
            }
        // Beside the cascades the banks are stones of every size, half sunk, the large first and the small between them: the gravel under them is a picture, and on a bank it was wallpaper.
        rng = new System.Random(61);
        var packed = new List<(Vector2 at, float half)>();
        Vector3 Seen(float at, float off)
        {
            var k = Between(Brook.Down, at);
            var p = k.at + Across(k) * off;
            float land = Y(p);
            return new Vector3(p.x, Mathf.Max(land, Draped(Gravel(Brook.Down, at, off, p), land, 0.03f, Wooded(k.s), Mathf.Abs(off) - k.half)), p.y);
        }
        foreach (var (many, least, most, far) in new[] { (1, 0.42f, 0.45f, 0), (3, 0.45f, 0.8f, 1.6f), (9, 0.28f, 0.5f, 1.3f), (16, 0.15f, 0.28f, 1f) })
        {
            rng = far == 0 ? new System.Random(77) : many == 3 ? new System.Random(61) : rng;
            for (int i = 6; i < Brook.Down.Length - 6; i++)
            {
                if (far == 0 && (i < 54 || i > 56)) continue; // three to tread on, up the bare gravel at brook-28
                if (!Enumerable.Range(i - 3, 7).Any(j => Cascade(Brook.Down, j))) continue;
                foreach (int side in new[] { 1, -1 })
                    for (int m = far == 0 && side != inside[53] ? 1 : 0; m < many; m++)
                    {
                        float at = i + R(-0.5f, 0.5f), wide = R(least, most), out_ = far == 0 ? 0.35f : R(-0.5f, far), stands_ = R(0.25f, 0.42f) * (wide > 0.5f ? 0.75f : 1);
                        int kind = tables[rng.Next(9)];
                        float turned = R(0, 360);
                        var k = Between(Brook.Down, at);
                        float off = side * (k.half + out_), level = Ragged(Brook.Down, at, off).level;
                        var seen = Seen(at, off);
                        var p = new Vector2(seen.x, seen.z);
                        // In the brook only on the rubble that stands out of it, and not where the water comes down.
                        if (out_ < 0.1f && (seen.y < level + 0.03f || rows.Any(j => Mathf.Abs(j - at) < 3 && Gaps(Brook.Down[j], j).Any(gap => Mathf.Abs(off - gap) < Wide(Brook.Down[j], j, gap) + 0.15f + wide / 2)))) continue;
                        if (holds.Any(h => (h - p).magnitude < 0.35f + wide / 2) || feet.Any(f => (f - p).magnitude < wide / 2 + 0.3f)) continue;
                        // The way up stays: there they are cobbles one treads on.
                        bool way = ways.Any(w => (w.at - p).magnitude < 0.4f + wide / 2);
                        if (way && wide > 0.45f || packed.Any(s => (s.at - p).magnitude < (s.half + wide / 2) * 0.8f) || great.Any(g => (g.at - p).magnitude < (g.wide + wide) * 0.4f)) continue;
                        var up = Vector3.Cross(Seen(at + 0.4f, off) - Seen(at - 0.4f, off), Seen(at, off + 0.2f) - Seen(at, off - 0.2f)).normalized;
                        if (up.y < 0) up = -up;
                        up = (up + Vector3.up * 0.25f).normalized;
                        var (mesh, laid) = shapes[kind][1];
                        var turn = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turned, 0);
                        var flat = Matrix4x4.TRS(Vector3.zero, laid.rotation, laid.lossyScale);
                        var box = GeometryUtility.CalculateBounds(mesh.vertices, flat);
                        float size = wide * 2 / (box.size.x + box.size.z);
                        packed.Add((p, wide / 2));
                        var lies = Matrix4x4.TRS(seen + up * ((way ? Mathf.Min(0.18f, wide * stands_) : wide * stands_) - box.max.y * size), turn, Vector3.one * size);
                        var bed = new Plane(up, seen - up * (wide > 0.4f ? wide * 0.45f : 0.1f)); // the ground bends away under a large one
                        if (!new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(o => !bed.GetSide(Seen(at + o.Item1 * wide, off + o.Item2 * wide / 2)))) bedded[lies] = bed; // on a crest it is seen from below: cut there, it had a flat face like concrete
                        if (far == 0) Debug.Log($"STREAM a step at {k.s:0.0} m, {off:0.0} aside");
                        put.Add((kind, lies, level, p, out_ < 0.1f ? 0.9f : 0.2f, wide > 0.65f ? 0 : 1));
                    }
            }
        }
        Debug.Log($"STREAM {packed.Count} stones on the banks of the cascades, {packed.Sum(s => Mathf.PI * s.half * s.half):0} m2");
        cobbles = put.Count - cobbles;

        // A brook is fished upstream, behind the trout, from pool to pool. Between the boulders of the steps one gets up as it is (WadeCheck), but not in the cascades: there one walks up the gravel at the water's edge, on the inside of the bend, as anglers do, and no boulder lies in that way. Flat stones laid as steps were a pile of loaves.
        void Ways()
        {
            rng = new System.Random(53);
            var crests = new List<Vector2>();
            foreach (int i in rows.OrderBy(i => i))
            {
                var k = Brook.Down[i];
                float off = inside[i] * (k.half + 0.35f);
                var q = Between(Brook.Down, Along(Brook.Down, i, off));
                crests.Add(q.at + Across(q) * off);
            }
            ways.Clear();
            for (int c = 0; c < crests.Count; c++)
            {
                var at = crests[c];
                bool next = c + 1 < crests.Count && (crests[c + 1] - at).magnitude < 4;
                var foot = next ? crests[c + 1] : at + Brook.Down.OrderBy(n => (n.at - at).sqrMagnitude).First().along * 1.3f;
                for (float t = 0; t < 1; t += 0.4f / (foot - at).magnitude)
                {
                    var p = Vector2.Lerp(at, foot, t);
                    ways.Add((p, Steep(p, 0.2f, out float seen) ? seen : Y(p)));
                }
            }
            // What stands in it higher than a step goes; the current keeps it, as in the cascades.
            int gone = put.RemoveAll(s =>
            {
                var near = ways.Where(w => (w.at - s.spot).sqrMagnitude < 6).ToArray();
                if (near.Length == 0 || Blocks.Contains(s.spot)) return false;
                var (mesh, own) = shapes[s.kind][1];
                var m = s.at * Matrix4x4.TRS(Vector3.zero, own.rotation, own.lossyScale);
                return mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).Any(v => near.Any(w => v.y > w.top + 0.2f && (w.at - new Vector2(v.x, v.z)).magnitude < 0.5f));
            });
            Debug.Log($"STREAM {crests.Count} rows with a way up beside them, {gone} boulders taken out of it");
        }
        // Small ones have come to rest against the foot of the large.
        rng = new System.Random(71);
        foreach (var (at, down, reach, level) in leaning)
            for (int i = 0; i < 8; i++)
            {
                var p = at + (Vector2)(Quaternion.Euler(0, 0, R(-100, 100)) * down) * (reach * R(0.85f, 1.2f));
                if (FromWater(p) > 0.3f && !ways.Any(w => (w.at - p).magnitude < 0.9f)) Stone(p, R(0.12f, 0.42f), level, 0.5f);
            }
        Debug.Log($"STREAM {cobbles} cobbles along the water, {leaning.Count} boulders on the edge of a bank");
        Debug.Log($"STREAM {Brook.Down.Count(k => k.step > 0)} steps, {Brook.Down.Where(k => k.step > 0).Min(k => k.step):0.00} to {Brook.Down.Max(k => k.step):0.00} m, held by {put.Count - sills} stones, {put.Skip(sills).Sum(s => shapes[s.kind][Detail(s.at, 0)].mesh.triangles.Length / 3)} triangles near; a stone has {shapes.Average(s => s[1].mesh.triangles.Length / 3):0} or {shapes.Average(s => s[2].mesh.triangles.Length / 3):0}");
        rng = before;
        Debug.Log($"STREAM stones in the riffles {put.Count - riffles} ({put.Skip(riffles).Count(s => s.at.lossyScale.x >= Little && s.coarser == 0)} cast shadows far off, {put.Skip(riffles).Sum(s => shapes[s.kind][Detail(s.at, 0)].mesh.triangles.Length / 3)} triangles near), all {put.Count}; riffles at {string.Join(" ", Brook.Down.Where((k, i) => i > 20 && k.fan < 0.5f && Riffle(k) >= 0.3f && Riffle(Brook.Down[i - 1]) < 0.3f).Select(k => k.s.ToString("0")))} m");

        // Blocks have come down the hill to the outer bank of bend and run, the large ones nearer the slope.
        static float Outer(in Brook.Node k) => -Mathf.Sign(Vector2.Dot(Across(k), new Vector2(1036, 52) - k.at));
        before = rng;
        rng = new System.Random(83);
        if (Land.Small)
            for (int i = 70; i < 158; i += rng.Next(3, 7))
            {
                var k = Brook.Down[i];
                float far = R(0, 1), size = Mathf.Lerp(0.5f, 1.5f, far * R(0.6f, 1));
                var p = k.at + Across(k) * (Outer(k) * (k.half + 2.4f + 7 * far));
                if (new Vector2(Y(p + Vector2.right) - Y(p - Vector2.right), Y(p + Vector2.up) - Y(p - Vector2.up)).magnitude > 1.5f) continue; // steeper than some 37 degrees none comes to rest
                int first = put.Count;
                Stone(p, size, k.level);
                if (put.Count == first) continue;
                // They have lain there since before the moss: half in the ground, and what broke off them is long buried. On top of the slope they looked hung up.
                if (put.Count > first + 1) put.RemoveRange(first + 1, put.Count - first - 1);
                var one = put[first];
                one.at = Matrix4x4.Translate(Vector3.down * 0.3f * size) * one.at;
                put[first] = one;
            }

        Settle();
        var shelves = new HashSet<Vector2>(); // grown over like the bank they are part of, and black with wet at the foot: as pale as the loose blocks they looked laid there
        // The bend has washed its outer bank out from under flat rock: slabs lie on the edge and reach two feet over deep water, with the dark under them where the fish stand.
        if (Land.Small)
            foreach (var (from, wide) in new[] { (-10, 2.3f), (-4, 3.2f), (1, 1.5f), (6, 2.8f), (11, 1.8f) }) // of one size and one distance they were stepping stones
            {
                var k = Brook.Down[Brook.Bend + from];
                int kind = tables[rng.Next(4)];
                var (mesh, laid) = shapes[kind][1];
                var turn = Quaternion.Euler(R(-7, 7), R(0, 360), R(-7, 7));
                var m = Matrix4x4.TRS(Vector3.zero, turn, Vector3.one) * Matrix4x4.TRS(Vector3.zero, laid.rotation, laid.lossyScale);
                var box = GeometryUtility.CalculateBounds(mesh.vertices, m);
                float size = wide * 2 / (box.size.x + box.size.z), thick = wide * R(0.2f, 0.32f), flat = thick / (box.size.y * size);
                var p = k.at + Across(k) * (Outer(k) * (k.half + wide / 2 - wide * R(0.25f, 0.38f)));
                put.Add((kind, Matrix4x4.TRS(new Vector3(p.x, k.level - 0.04f - box.min.y * size * flat, p.y), turn, new Vector3(size, size * flat, size)), k.level, p, 0.5f, 0));
                shelves.Add(p);
            }
        // The slope over the bend: single stones that came down it long ago, pressed in to a half or more, their broad side along the ground, moss on top. Without one it was a carpet over a hump.
        rng = new System.Random(101);
        int pressed = put.Count;
        if (Land.Small)
            for (int i = 0; i < 26; i++)
            {
                var k = Brook.Down[Brook.Bend + rng.Next(-22, 24)];
                float far = R(0, 1), small = R(0, 1), wide = Mathf.Lerp(0.22f, 0.95f, small * small);
                var p = k.at + Across(k) * (Outer(k) * (k.half + 2.2f + 7 * far));
                var up = new Vector3(Y(p - Vector2.right * 0.5f) - Y(p + Vector2.right * 0.5f), 1, Y(p - Vector2.up * 0.5f) - Y(p + Vector2.up * 0.5f)).normalized;
                if (FromWater(p) < 1.8f || up.y < 0.5f || put.Any(s => (s.spot - p).magnitude < 0.9f)) continue;
                int kind = tables[rng.Next(6)];
                var (mesh, laid) = shapes[kind][1];
                var spun = Quaternion.Euler(R(-12, 12), R(0, 360), R(-12, 12));
                var lies = Matrix4x4.Rotate(spun) * Matrix4x4.TRS(Vector3.zero, laid.rotation, laid.lossyScale);
                var box = GeometryUtility.CalculateBounds(mesh.vertices, lies); // as it lies on the slope: y out of the ground
                float size = wide * 2 / (box.size.x + box.size.z);
                put.Add((kind, Matrix4x4.TRS(new Vector3(p.x, Y(p), p.y) - up * ((box.min.y + box.size.y * R(0.5f, 0.68f)) * size), Quaternion.FromToRotation(Vector3.up, up) * spun, Vector3.one * size), k.level, p, 0.3f, 0));
                shelves.Add(p);
            }
        Debug.Log($"STREAM stones pressed into the slope over the bend {put.Count - pressed}, {put.Skip(pressed).Sum(s => shapes[s.kind][Detail(s.at, 0)].mesh.triangles.Length / 3)} triangles near, {put.Skip(pressed).Count(s => s.at.lossyScale.x >= Little)} cast shadows far off");
        // Along the broken rim of the ledge and at the foot of the wall lie boulders like all others of the brook, a third in the ground, clear of the way up. The current does not know them.
        rng = new System.Random(4);
        var foot = new HashSet<Vector2>(); // wet with spray
        void Lie(float right, float out_, float wide, float top = float.NaN, int coarser = 0)
        {
            float Off(Vector2 a, Vector2 b) { var l = new Vector2(Mathf.Abs(right), out_); return (l - Vector2.Lerp(a, b, Vector2.Dot(l - a, b - a) / (b - a).sqrMagnitude)).magnitude; }
            while (WadeCheck.Path.Zip(WadeCheck.Path.Skip(1), Off).Min() < wide * 0.6f + 0.9f) out_ += 0.1f;
            var p = Brook.Place(right, out_);
            if (float.IsNaN(top)) top = Mathf.Max(Y(p), Brook.Bed(p, out float bed) ? bed : float.MinValue) + wide * R(0.28f, 0.38f);
            if (Block(p, wide, top, Brook.Floor, Brook.Right, wedged: true, soaked: Mathf.Lerp(1.2f, 6, Ease(11, 4, Mathf.Abs(right))), coarser: coarser) > 0) foot.Add(p);
        }
        foreach (int side in new[] { 1, -1 })
            for (float x = side > 0 ? 2.8f : 3; x < 15;)
            {
                float wide = R(1.5f, 2.6f), rim = x * x / 42 + 0.9f + 1.5f * Ease(8, 13.5f, x);
                Lie(side * x, rim + R(0, 0.5f), wide, Brook.Ledge(x) - R(0.1f, 0.6f), 1); // the row before it hides most of these
                if (R(0, 1) < 0.8f) Lie(side * (x + R(-0.6f, 0.6f)), rim + R(1.7f, 2.6f), R(0.9f, 2));
                for (int i = 0; i < 2; i++) Lie(side * (x + R(-1, 1)), rim + R(1.6f, 3.2f), R(0.3f, 0.65f), coarser: 1);
                x += wide * R(0.7f, 0.95f);
            }
        foreach (var (right, out_, wide) in new[] { (-2.6f, 4.3f, 1.7f), (20.5f, 14.5f, 2.4f), (-21, 15.5f, 2.5f), (-21.5f, 13.2f, 1.9f), (24.5f, 19.5f, 2.1f), (-25.5f, 21, 2.2f) }) Lie(right, out_, wide);
        Debug.Log($"STREAM {foot.Count} boulders at the foot of the wall");
        // The wall's left end, where it goes into the hill, is one flat face, seen from the bend: great blocks half in it, one upon the other, are a broken buttress before it.
        var buttress = new HashSet<Vector2>();
        if (Land.Small)
        {
            // Kind, right of the fall, out from the wall, the middle's height over the pool, width, how much taller than its scan, turn.
            foreach (var (kind, right, out_, up, wide, tall, turned) in new[]
            {
                (3, -26.2f, 15.9f, 2.1f, 7.2f, 1.2f, new Vector3(6, 75, -4)), (12, -25.5f, 14.6f, 5.4f, 5.8f, 1.5f, new Vector3(-12, 115, 10)), (3, -22.9f, 12.4f, 8.4f, 6.8f, 1.2f, new Vector3(8, 200, -32)),
                (12, -24.1f, 11.4f, 11.4f, 6.4f, 1.3f, new Vector3(8, 85, -6)), (7, -21.8f, 8.4f, 15.2f, 5.6f, 1.3f, new Vector3(-8, 60, 16)), (10, -21.4f, 5.2f, 16.6f, 5, 0.9f, new Vector3(0, 30, 10)),
            })
            {
                var (mesh, laid) = shapes[kind][1];
                var turn = Quaternion.Euler(turned);
                var one = GeometryUtility.CalculateBounds(mesh.vertices, Matrix4x4.TRS(Vector3.zero, turn, new Vector3(1, tall, 1)) * Matrix4x4.TRS(Vector3.zero, laid.rotation, laid.lossyScale));
                float size = wide * 2 / (one.size.x + one.size.z);
                var p = Brook.Place(right, out_);
                var lies = new Vector3(p.x, Brook.Floor + up, p.y) - one.center * size;
                put.Add((kind, Matrix4x4.TRS(lies, turn, new Vector3(size, size * tall, size)), Brook.Floor, p, 0.3f, 0));
                buttress.Add(p); // not in `shelves`: with their thick moss it was one yellow-green lump in the evening
            }
        }
        rng = before;
        // A stone on a bank lies on its broad side, a third of it in the ground all round, or the downhill side of it hung in the air or it stood on its tip. What cannot lie there is left out.
        void Settle()
        {
            int turned = 0, sunk = 0, gone = 0;
            for (int i = put.Count - 1; i >= 0; i--)
            {
                var one = put[i];
                if (FromWater(one.spot) < 0.15f || great.Any(g => g.at == one.spot)) continue;
                var (mesh, own) = shapes[one.kind][3];
                var inner = Matrix4x4.TRS(Vector3.zero, own.rotation, own.lossyScale);
                var points = mesh.vertices.Select(v => (one.at * inner).MultiplyPoint3x4(v)).ToArray();
                var middle = points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Length;
                float reach = points.Average(v => new Vector2(v.x - middle.x, v.z - middle.z).magnitude);
                if (reach < 0.14f) continue;
                int near = 0;
                for (int n = 1; n < Brook.Down.Length; n++) if ((Brook.Down[n].at - one.spot).sqrMagnitude < (Brook.Down[near].at - one.spot).sqrMagnitude) near = n;
                var by = Brook.Down[near];
                bool gravel = near > 6 && near < Brook.Down.Length - 6 && (by.at - one.spot).magnitude < by.half + 4;
                float Land(float x, float z) { var q = new Vector2(x, z) - by.at; return gravel ? Seen(near + Vector2.Dot(q, by.along) * 2, Vector2.Dot(q, Across(by))).y : Y(new Vector2(x, z)); }
                var up = new Vector3(Land(middle.x - reach, middle.z) - Land(middle.x + reach, middle.z), 2 * reach, Land(middle.x, middle.z - reach) - Land(middle.x, middle.z + reach)).normalized;
                float Wide(Vector3 way) => points.Max(v => Vector3.Dot(v, way)) - points.Min(v => Vector3.Dot(v, way));
                var level = Vector3.Cross(up, Mathf.Abs(up.x) < 0.7f ? Vector3.right : Vector3.forward).normalized;
                var thin = Enumerable.Range(0, 12).Select(n => Quaternion.AngleAxis(n * 15, up) * level).OrderBy(Wide).First();
                var at = one.at;
                if (Wide(up) > 1.1f * Wide(thin))
                {
                    var over = Matrix4x4.Translate(middle) * Matrix4x4.Rotate(Quaternion.AngleAxis(90, Vector3.Cross(up, thin))) * Matrix4x4.Translate(-middle);
                    at = over * at;
                    points = points.Select(v => over.MultiplyPoint3x4(v)).ToArray();
                    turned++;
                }
                float high = Wide(up);
                // How deep it must go: its lowest third, and whatever of it faces the ground, but for the odd dent.
                float Need(Matrix4x4 as_)
                {
                    var m = as_ * inner;
                    var faces = mesh.normals.Select(n => m.inverse.transpose.MultiplyVector(n).normalized).ToArray();
                    var at_ = mesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
                    float third = at_.Min(v => Vector3.Dot(v, up)) + high / 3;
                    var over = at_.Where((v, n) => Vector3.Dot(v, up) < third || Vector3.Dot(faces[n], up) < -0.2f).Select(v => v.y - Land(v.x, v.z)).OrderBy(h => h).ToArray();
                    return over[(int)(over.Length * 0.93f)] + 0.02f;
                }
                float down = Need(at);
                var other = Matrix4x4.Translate(middle) * Matrix4x4.Rotate(Quaternion.AngleAxis(180, thin)) * Matrix4x4.Translate(-middle) * at;
                if (down > 0.15f * high && Need(other) is var less && less < down - 0.05f * high) { (at, down) = (other, less); points = mesh.vertices.Select(v => (other * inner).MultiplyPoint3x4(v)).ToArray(); turned++; } // its broad side lay on top
                if (down <= 0 && at == one.at) continue;
                down = Mathf.Max(0, down);
                if (down > 0.65f * high || points.Max(v => v.y - Land(v.x, v.z)) - down < 0.06f) { put.RemoveAt(i); gone++; continue; }
                if (down > 0.03f) sunk++;
                bedded.Remove(one.at);
                one.at = Matrix4x4.Translate(Vector3.down * down) * at;
                put[i] = one;
            }
            Debug.Log($"STREAM settled the stones on the banks: {turned} laid on their broad side, {sunk} sunk deeper, {gone} left out");
        }

        // Pieces of 15 metres, each one mesh for each picture: of larger ones too much lay behind the eye or too far off for its finer stones.
        int n = 0;
        foreach (var piece in put.GroupBy(s => (Mathf.FloorToInt(s.spot.x / 15), Mathf.FloorToInt(s.spot.y / 15), under: foot.Contains(s.spot) || buttress.Contains(s.spot), buttress.Contains(s.spot))))
        {
            var part = new GameObject("Stones " + n).transform;
            part.SetParent(root, false);
            var looks = new Renderer[3][];
            for (int level = 0; level < 3; level++)
            {
                var found = new List<Renderer>();
                for (int look = 0; look < 4; look++)
                {
                    // What lies hidden between others, and far off all small ones, are drawn by themselves and cast no shadow.
                    int skin = look % 2;
                    bool Alone(Matrix4x4 at, int hidden) => hidden > 0 || level > 0 && at.lossyScale.x < Little;
                    var s = new Shape();
                    foreach (var (kind, at, water, spot, soaked, coarser) in piece.Where(p => p.kind < 6 == (skin == 0) && Alone(p.at, p.coarser) == look > 1))
                    {
                        var (mesh, turn) = shapes[kind][Mathf.Max(Detail(at, level), Mathf.Min(level == 0 ? 3 : 4, Detail(at, level) + (level < 2 ? coarser : 0)))];
                        var m = at * Matrix4x4.TRS(Vector3.zero, turn.rotation, turn.lossyScale);
                        int first = s.points.Count;
                        var normals = mesh.normals;
                        var points = mesh.vertices;
                        float tone = R(0.42f, 0.64f), ashore = Ease(0.1f, 0.9f, FromWater(spot));
                        bool shelf = shelves.Contains(spot);
                        if (shelf) (tone, ashore) = (tone * 0.6f, 0);
                        if (foot.Contains(spot)) (tone, ashore) = (tone * 0.75f, 0);
                        bool wall = buttress.Contains(spot);
                        if (wall) tone = 0.3f; // as dark as the scanned wall beside it: like the brook's stones it was the brightest thing at the bend
                        for (int v = 0; v < points.Length; v++)
                        {
                            var p = m.MultiplyPoint3x4(points[v]);
                            var normal = m.inverse.transpose.MultiplyVector(normals[v]).normalized;
                            s.points.Add(p);
                            s.normals.Add(normal);
                            // Spray and the last high water wet it to an uneven edge, half of `soaked` up; out on the bank it is dry, below the height of the water too: there one had a brown film and no rain wet it. The water looks white only against stones that are nearly black there.
                            float above = p.y < water && FromWater(new Vector2(p.x, p.z)) > 0.15f ? 0.4f : p.y - water, edge = (Noise((p.x + p.y) / 0.45f + 11, (p.z - p.y) / 0.45f) - 0.5f) * 0.3f;
                            float wet = Damp(above > 0 ? Mathf.Min(0, edge * Ease(0, 0.1f, above) - above) : -above, soaked * Mathf.Lerp(1, 0.15f, ashore));
                            if (wall) wet = Mathf.Max(wet, 0.2f * Ease(0.5f, 0.68f, Noise((p.x - p.z) / 0.9f, p.y / 7))); // dark streaks from above
                            s.colours.Add(new Color(tone, shelf ? 0.02f : 0, wet, above > 0 ? Ease(0.5f, 0.2f, wet) * Mathf.Clamp01(normal.y * (shelf ? 2 : 1) + (shelf ? 0.6f : 0.35f)) : 0));
                        }
                        s.uvs.AddRange(mesh.uv);
                        bool mirrored = m.determinant < 0;
                        var t = mesh.triangles;
                        // Nobody sees what lies in the ground: of a stone half sunk that is half its triangles.
                        bool on = bedded.TryGetValue(at, out var top);
                        float bottom = !on && Steep(spot, at.lossyScale.x * 2.3f, out float floor_) ? floor_ - 0.15f : float.MinValue; // under the lowest of the gravel round it
                        var sunk = Enumerable.Range(first, points.Length).Select(v => s.points[v]).Select(p => on && top.GetDistanceToPoint(p) < 0 || p.y < bottom || p.y < Y(new Vector2(p.x, p.z)) - 0.08f).ToArray();
                        for (int f = 0; f < t.Length; f += 3) if (!(sunk[t[f]] && sunk[t[f + 1]] && sunk[t[f + 2]])) { s.faces.Add(first + t[f]); s.faces.Add(first + t[f + (mirrored ? 2 : 1)]); s.faces.Add(first + t[f + (mirrored ? 1 : 2)]); }
                    }
                    if (s.points.Count == 0) continue;
                    var made = s.Save($"stones_{n}_{level}{look}");
                    var r = Put(part, "rock stones", made, skins[skin], look < 2);
                    if (level == (piece.Key.under ? 1 : 0)) r.gameObject.AddComponent<MeshCollider>().sharedMesh = made; // nobody casts between those at the foot of the wall: the coarser mesh will do
                    found.Add(r);
                }
                looks[level] = found.ToArray();
            }
            // The finer ones within some 17 m, the middling ones to 35 m; from 70 m on, where they are a few pixels, without the small ones.
            Levels(part, (0.9f, looks[0]), (0.42f, looks[1]), (0.22f, looks[2]), (0.035f, looks[2].Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off).ToArray()));
            n++;
        }
    }

    // ---------------------------------------------------------------- the rock

    /// One column of the hollow's face, from the ground on top down to the pool. x: out from the wall, y: height.
    static List<(Vector2 at, float rough)> Profile(float right)
    {
        float a = Brook.Hollow(right), wall = Brook.WallAt(right), brink = Brook.Brink(right) - 2.8f, f = Brook.Floor, ledge = Brook.Ledge(right);
        // The edge of the solid ground, evened out, and the stream's bed let into it.
        float top = 0, over = wall + Brook.LipOut * a;
        for (int i = -3; i <= 3; i++) { float r = right + i, w = Brook.Brink(r) - 4; top += Y(Brook.Place(Mathf.Abs(r) < 4 ? 4 * Mathf.Sign(r + 0.01f) : r, w)) / 7; }
        // Where the wall runs out into the hillside its top comes down with the slope, or it would stand out of the grass like a stump.
        float foot = Y(Brook.Place(right, wall + 3)), low = Ease(12, 4, top - foot);
        // Brook.Hollowed cuts the hill away as far as 36 m to either side; past that the rock runs in under the grass.
        float end = Ease(35, 38.5f, Mathf.Abs(right));
        float Ground(float out_) => Top(out_) - 1.2f * end;
        float Top(float out_)
        {
            var p = Brook.Place(right, out_);
            float solid = out_ < brink - 1.2f ? Y(p) : Mathf.Lerp(top - 0.12f * (out_ - brink + 1.2f), foot, low * Ease(brink - 1.2f, over, out_));
            return Mathf.Lerp(Brook.Bed(p, out float bed) && bed > f + 8 ? bed : solid, solid, Ease(3, 4.6f, Mathf.Abs(right)));
        }
        var line = new List<(Vector2, float)> { (new(brink - 4, Ground(brink - 4) - 0.7f), 0), (new(brink - 2, Ground(brink - 2) + 0.02f), 0.1f) };
        // Where the bed runs out over the hollow it lies on this rock.
        // Beside it the edge is broken into blocks.
        float edge = Ease(3.5f, 5.5f, Mathf.Abs(right)) * 1.5f * Mathf.Repeat(Mathf.Sin(Mathf.Floor(right / 2.1f + 0.4f * Noise(right, 3)) * 12.9898f) * 43758.5453f, 1) * (1 - end);
        float blunt = Land.Small ? 0.3f : 1; // as high as they were cut they stood as a row of teeth on the small hill's brow. What hangs below keeps its measure: rock.npy has it
        for (int i = 1; i < 6; i++) { float w = Mathf.Lerp(brink - 2, over - 0.35f, i / 5f); line.Add((new(w, Ground(w) + (i > 2 ? edge * blunt : 0)), 0.12f)); }
        float lip = Ground(over - 0.3f) + edge, high = lip - ledge;
        if (high < 1.5f) { line.Add((new(wall + 1.5f, f - 1), 0.3f)); return Under(); }
        float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f) * 43758.5453f, 1);
        float Hollow(float share)
        {
            float block = Mathf.Floor(right / 1.5f + Hash(share * 7) + 100), at = (block + 0.5f - 100) * 1.5f;
            return Brook.Hollow(Mathf.Lerp(right, at, 0.7f) + (Hash(block + share * 31) - 0.5f) * 4.5f);
        }
        // The ledge is the top of a bed that broke off in blocks: its rim runs in and out, and no two blocks lie level.
        float Broken(float wide, float seed) { float b = right / wide + 0.3f * Noise(right / 2, seed), i = Mathf.Floor(b); return Mathf.Lerp(Hash(i + seed), Hash(i + 1 + seed), Ease(0.55f, 1, b - i)); }
        float worn = -0.16f * Broken(1.7f, 40);
        float back = Hollow(0);
        // Where the hollow ends the beds of rock break off one by one.
        void Add(float w, float share, float rough) => line.Add((new(wall + w * (share < 0.15f ? back : Hollow(share)), ledge + high * share), rough));
        line.Add((new(over, lip - edge * (1 - blunt) - 0.45f), 0.06f));
        line.Add((new(over - 0.1f * a, lip - Mathf.Min(2.2f, high * 0.2f)), 0.5f));
        Add(1.2f, 0.82f, 1); Add(0.8f, 0.6f, 1); Add(0.1f, 0.44f, 1); Add(-1.1f, 0.3f, 0.9f); Add(-2.6f, 0.17f, 1); Add(-3.2f, 0.07f, 0.4f);
        line.Add((new(wall - 3.1f * back, ledge + 0.12f + worn), 0.15f));
        float front = wall + Mathf.Lerp(2.4f, 0.9f, a) + (Broken(2.3f, 17) - 0.5f) * 0.9f;
        line.Add((new(Mathf.Lerp(wall - 2 * a, front, 0.5f), ledge + worn * 0.6f), 0.1f));
        line.Add((new(front, ledge - 0.1f - 0.14f * Broken(1.1f, 71)), 0.2f));
        line.Add((new(front + 0.25f, Mathf.Min(ledge - 0.6f, f + 0.3f)), 0.8f));
        line.Add((new(front + 1.1f, f - 1.2f), 0.4f));
        return Under();

        // Out there the hill lies lower than the pool's floor, which the foot of the wall is measured from.
        List<(Vector2, float)> Under() => line.Select((l, i) => i < 7 ? l : (new Vector2(l.Item1.x, Mathf.Lerp(l.Item1.y, Mathf.Min(l.Item1.y, foot - 0.6f), low)), l.Item2)).ToList();
    }

    /// The small land's hill ends to the left of the fall: from there the rock goes down into the ground, or its last faces would stand across the brook's bend.
    static float Sunk(float right) => Land.Small ? 11 * Ease(-22, -31, right) : 0;

    static void Wall()
    {
        var part = new GameObject("Fall's rock").transform;
        part.SetParent(root, false);
        Shape Face(int columns, int rows)
        {
            var s = new Shape();
            for (int i = 0; i < columns; i++)
            {
                float across = i / (columns - 1f) * 2 - 1, right = 39 * across * (0.55f + 0.45f * across * across); // closest where one stands before it
                var line = Profile(right);
                var gone = new float[line.Count];
                for (int k = 1; k < line.Count; k++) gone[k] = gone[k - 1] + (line[k].at - line[k - 1].at).magnitude;
                for (int j = 0; j < rows; j++)
                {
                    // Half of the points by length, half shared out evenly between the corners, so the ledge keeps its edges.
                    float share = j / (rows - 1f), even = share * (line.Count - 1), way = share * gone[^1];
                    int e = Mathf.Min((int)even, line.Count - 2);
                    way = Mathf.Lerp(way, Mathf.Lerp(gone[e], gone[e + 1], even - e), 0.5f);
                    int c = 0;
                    while (c < line.Count - 2 && gone[c + 1] < way) c++;
                    float t = Mathf.InverseLerp(gone[c], gone[c + 1], way);
                    var at = Vector2.Lerp(line[c].at, line[c + 1].at, t);
                    float rough = Mathf.Lerp(line[c].rough, line[c + 1].rough, t);
                    float low = Brook.Ledge(right), high = line.Max(l => l.at.y);
                    var p = Brook.Place(right, at.x - 2.6f * Ease(low + 2.4f, low + 4, at.y) * Ease(high - 1, high - 4, at.y));
                    var face = (line[c + 1].at - line[c].at).normalized;
                    Vector2 turned = new(-face.y, face.x); // out of the rock, in the plane of the column
                    float out_ = Relief(right, at) * rough;
                    // Above a man's height the scanned rock stands before this, which then only closes what is behind it (make_fall_wall.py knows it so).
                    float behind = c is >= 6 and <= 12 ? Ease(1.8f, 3.2f, at.y - Brook.Ledge(right)) : 0;
                    out_ = Mathf.Lerp(out_, out_ * 0.3f - 0.6f, behind);
                    // Below it too: the skin lies on this same face, but no triangle on another, and this one came through it in thorns and flat panes. rock.npy knows it without this step back.
                    if (c is >= 6 and <= 14) p -= Brook.Face * (0.6f * (1 - behind) * Ease(0.1f, 0.4f, at.y - low) * Ease(20, 18, Mathf.Abs(right)));
                    var point = new Vector3(p.x, at.y, p.y) + new Vector3(Brook.Face.x * turned.x, turned.y * 0.2f, Brook.Face.y * turned.x) * out_;
                    point += new Vector3(Brook.Right.x, 0, Brook.Right.y) * ((Noise(at.y / 2.3f, right / 2.7f + 30) - 0.5f) * 0.22f * rough);
                    // The ledge and its rim are broken rock too, though never too rough to walk.
                    if (c >= 14) point.y += ((Noise(right / 0.8f + 5, at.x / 0.8f) - 0.5f) * 0.2f + (Noise(right / 2.3f, at.x / 1.1f + 60) - 0.5f) * 0.24f) * Ease(0, 0.6f, line[^1].at.x - at.x);
                    point.y -= Sunk(right);
                    // Beside the hollow its top came up through the grass at so flat a slant that its edge was a saw, with scraps before it: what stands less than two feet out stays under. Between 16 and 6 m left it goes down by a foot and a half at most, without a jump.
                    if (Land.Small && c < 6 && (right < -16 || right > 6) && point.y - Y(new Vector2(point.x, point.z)) is > -0.5f and < 0.6f and var stands) point.y -= stands + 0.5f;
                    if (Land.Small && c < 6 && right is >= -16 and < -5) { float above = point.y - Y(new Vector2(point.x, point.z)); point.y -= 0.45f * Ease(-5, -7, right) * Ease(-0.5f, 0, above) * Ease(1.1f, 0.3f, above); }
                    s.points.Add(point);
                    s.uvs.Add(new Vector2(right, way) / 5);
                    s.colours.Add(default);
                }
            }
            s.Weave(0, columns, rows);
            return s;
        }
        var looks = new List<Renderer>();
        foreach (var (columns, rows, name) in new[] { (130, 71, "fall_rock"), (88, 50, "fall_rock_mid"), (48, 28, "fall_rock_far") })
        {
            var shape = Face(columns, rows);
            var mesh = shape.Save(name);
            if (mesh.normals.Average(n => n.y) < 0) { mesh.triangles = mesh.triangles.Reverse().ToArray(); mesh.RecalculateNormals(); }
            var normals = mesh.normals;
            var points = mesh.vertices;
            var colours = new Color[points.Length];
            // How far each point stands out from those around it: clefts hold dirt and shade, edges are worn bright.
            int span = columns > 100 ? 2 : 1;
            float Out(int i)
            {
                int c = i / rows, r = i % rows;
                var sum = Vector3.zero;
                foreach (var (dc, dr) in new[] { (-span, 0), (span, 0), (0, -span), (0, span), (-span, -span), (span, span), (-span, span), (span, -span) })
                    sum += points[Mathf.Clamp(c + dc, 0, points.Length / rows - 1) * rows + Mathf.Clamp(r + dr, 0, rows - 1)];
                return Vector3.Dot(points[i] - sum / 8, normals[i]);
            }
            for (int i = 0; i < points.Length; i++)
            {
                colours[i] = Damp(points[i], normals[i], Mathf.Clamp01(0.5f + Out(i) * 2.2f + (Noise(points[i].x / 1.3f + points[i].y, points[i].z / 1.3f) - 0.5f) * 0.25f));
            }
            mesh.colors = colours;
            mesh.RecalculateTangents();
            var r = Put(part, "rock " + name, mesh, wallSkin, true);
            if (looks.Count == 0) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            looks.Add(r);
        }
        if (Land.Small) Tuck(looks[0].GetComponent<MeshCollider>());
        var scans = new[] { 0, 1, 2 }.Select(level => Put(part, "scanned rock " + level, Scans(level), wallSkin, true)).ToArray();
        scans[0].gameObject.AddComponent<MeshCollider>().sharedMesh = scans[1].GetComponent<MeshFilter>().sharedMesh;
        Levels(part, (0.6f, new[] { looks[0], scans[0] }), (0.25f, new[] { looks[1], scans[1] }), (0.004f, new[] { looks[2], scans[2] })); // 85 and 200 m
    }

    /// The hill's last points before the drop stood up to a metre over the rock's rim, one metre apart: a row of dark teeth. Beside the fall they go under the rock, and the rim is the rock's own.
    static void Tuck(MeshCollider rock)
    {
        Physics.SyncTransforms();
        var data = ground.terrainData;
        float cell = data.size.x / (data.heightmapResolution - 1), half = Landscape.Size / 2, low = ground.transform.position.y;
        var middle = Brook.Place(0, 0);
        const int far = 32;
        int x0 = Mathf.RoundToInt((middle.x - far + half) / cell), z0 = Mathf.RoundToInt((middle.y - far + half) / cell), n = Mathf.RoundToInt(2 * far / cell), tucked = 0;
        var h = data.GetHeights(x0, z0, n, n);
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x0 + x) * cell - half, (z0 + z) * cell - half);
                var l = Brook.Local(p);
                float inwards = Ease(4.5f, 6, Mathf.Abs(l.x)) * Ease(27, 23, Mathf.Abs(l.x)) * Ease(-6.8f, -5.2f, l.y - Brook.Brink(l.x)), y = h[z, x] * data.size.y + low;
                if (inwards <= 0 || !rock.Raycast(new Ray(new Vector3(p.x, y + 4, p.y), Vector3.down), out var hit, 8)) continue;
                float under = Mathf.Lerp(y, Mathf.Min(y, hit.point.y - 0.6f), inwards);
                if (under < y - 0.01f) (h[z, x], tucked) = ((under - low) / data.size.y, tucked + 1);
            }
        data.SetHeights(x0, z0, h);
        Debug.Log($"STREAM {tucked} points of the hill tucked under the rim of the fall's rock");
    }

    /// What WetWall.hlsl wants to know of a point of the wall. `edge`: 0 in a corner, 1 where it stands out.
    static Color Damp(Vector3 p, Vector3 normal, float edge)
    {
        var local = Brook.Local(new Vector2(p.x, p.z));
        float up = p.y - Brook.Floor, side = Mathf.Abs(local.x + (Noise(up / 4, 3) - 0.5f) * 3), drift = side + (Noise(local.x / 2.6f + 30, up / 9) - 0.5f) * 7;
        // Spray keeps the foot and the hollow dripping, and drifts far along the rock: black beside the water, then in streaks, then only darker. Higher up it is a narrower band.
        float wet = Mathf.Max(Ease(Mathf.Lerp(23, 10, Mathf.Clamp01(up / 30)), Mathf.Lerp(8, 3.5f, Mathf.Clamp01(up / 30)), drift), Ease(2.5f, 0.6f, up));
        // Moss is thick where the spray reaches and none stands in the stream itself; that it lies on what looks up, the shader sees to.
        float moss = Mathf.Lerp(0.35f, 1, Ease(26, 12, Mathf.Abs(local.x))) * Ease(1.6f, 3.6f, side) * Mathf.Lerp(1, 0.75f, up / 34);
        return new Color(0, edge, wet, moss);
    }

    /// Stones that part the water at the lip, and those it strikes on the step a good third of the way down. Kind of rock, metres right of the fall, how far out its front stands, its top over the pool, width, turn.
    static readonly (int kind, float right, float front, float top, float wide, float turned)[] Perched =
    {
        (6, -1.35f, 2.3f, 34.4f, 1.3f, 40), (2, 0.85f, 2.35f, 34.3f, 1.1f, 130), (9, 2.75f, 2.2f, 34.5f, 1.7f, 250),
        (12, -0.9f, 3.5f, 20.7f, 3.6f, 20), (4, -2.6f, 3, 20.4f, 2.2f, 200),
    };

    /// Nine faces of rock as large as houses (Tools/make_fall_wall.py), in the place they were made for: x right of the fall, y over the pool, z out from the wall.
    static Mesh Scans(int level)
    {
        const string path = "Assets/Art/Climb/fall_wall.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        (importer.isReadable, importer.materialImportMode) = (true, ModelImporterMaterialImportMode.None);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var part = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshFilter>().First(f => f.name.EndsWith("_LOD" + level));
        var turn = part.transform.localToWorldMatrix;
        var marks = part.sharedMesh.colors;
        var laid = part.sharedMesh.uv; // where its own picture lies on the skin
        int own = laid.Length;
        Debug.Assert(own == part.sharedMesh.vertexCount, "fall_wall.fbx has no uv");
        var s = new Shape();
        // Its rim runs back over the brow as thin lids. They were made for another hill and stood up to 4 m over this one, black from behind: behind the brow they go under the grass, before it no higher than the ground does.
        var tops = new Dictionary<int, List<(Vector2 at, float rough)>>();
        float Under(Vector3 l)
        {
            int column = Mathf.RoundToInt(l.x * 4);
            if (!tops.TryGetValue(column, out var line)) tops[column] = line = Profile(column / 4f).Take(7).ToList();
            float brow = line[6].at.x, high = Y(Brook.Place(l.x, l.z)); // the hill itself
            if (l.z > line[1].at.x)
            {
                int c = 1;
                while (c < 5 && line[c + 1].at.x < l.z) c++;
                high = Mathf.Lerp(line[c].at.y, line[c + 1].at.y, Mathf.InverseLerp(line[c].at.x, line[c + 1].at.x, l.z));
            }
            float more = Brook.Floor + l.y - high;
            // Not where the water goes over.
            return l.y - Ease(4, 6, Mathf.Abs(l.x)) * Mathf.Lerp(Mathf.Max(0, more) * 0.8f, Mathf.Max(0, more + 1), Ease(brow, brow - 1.5f, l.z)); // a metre: the wall's own top goes down by a foot and a half there (Wall), and a hand's breadth of this stood out of it as blades
        }
        foreach (var v in part.sharedMesh.vertices)
        {
            var l = turn.MultiplyPoint3x4(v);
            l.y = Under(l);
            l.y -= Sunk(l.x);
            var p = Brook.Place(l.x, l.z);
            s.points.Add(new Vector3(p.x, Brook.Floor + l.y, p.y));
            s.uvs.Add(laid[s.uvs.Count]);
            s.colours.Add(default);
        }
        var t = part.sharedMesh.triangles;
        float outward = 0;
        for (int i = 0; i < t.Length; i += 3) outward += Vector3.Dot(new Vector3(Brook.Face.x, 0, Brook.Face.y), Vector3.Cross(s.points[t[i + 1]] - s.points[t[i]], s.points[t[i + 2]] - s.points[t[i]]));
        s.faces.AddRange(outward < 0 ? t.Reverse() : t);
        var edges = marks.Select(m => m.g).ToList();
        foreach (var (kind, right, front, top, wide, turned) in Perched)
        {
            var rock = AssetDatabase.LoadAssetAtPath<GameObject>(Cover + $"rock_{kind}.fbx").GetComponentsInChildren<MeshFilter>().First(f => f.name[^1] == (level == 0 ? '1' : '2'));
            // Laid along the wall: x right, y up, z out.
            var m = Matrix4x4.Rotate(Quaternion.Euler(6, turned, -5)) * Matrix4x4.TRS(Vector3.zero, rock.transform.rotation, rock.transform.lossyScale);
            var points = rock.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)).ToArray();
            float size = wide / (points.Max(v => v.x) - points.Min(v => v.x)), ahead = points.Max(v => v.z) * size, high = points.Max(v => v.y) * size, middle = (points.Max(v => v.x) + points.Min(v => v.x)) / 2 * size;
            int first = s.points.Count;
            foreach (var v in points)
            {
                var p = Brook.Place(right + v.x * size - middle, front + v.z * size - ahead);
                s.points.Add(new Vector3(p.x, Brook.Floor + top + v.y * size - high, p.y));
                s.uvs.Add(new Vector2(right + v.x * size, top + v.y * size) / 5);
                s.colours.Add(default);
                edges.Add(0.6f);
            }
            var f = rock.sharedMesh.triangles;
            bool mirrored = m.determinant * Vector3.Dot(Vector3.Cross(new Vector3(Brook.Right.x, 0, Brook.Right.y), Vector3.up), new Vector3(Brook.Face.x, 0, Brook.Face.y)) < 0;
            for (int i = 0; i < f.Length; i += 3) { s.faces.Add(first + f[i]); s.faces.Add(first + f[i + (mirrored ? 2 : 1)]); s.faces.Add(first + f[i + (mirrored ? 1 : 2)]); }
        }
        var mesh = s.Save("fall_scans_" + level);
        var normals = mesh.normals;
        mesh.colors = s.points.Select((p, i) => { var c = Damp(p, normals[i], edges[i]); if (i < own) c.r = 0.005f; return c; }).ToArray(); // a trace of red: WetWall.hlsl lays the picture on it. From 0.01 on Rock.hlsl takes it for the practice cliff
        mesh.Optimize();
        var box = mesh.bounds;
        Debug.Log($"STREAM scanned rock at the fall, level {level}: {t.Length / 3} triangles, {box.size}, middle {Brook.Local(new Vector2(box.center.x, box.center.z))}");
        return mesh;
    }

    static Color32[] scan;
    static int scanWide;

    /// What three scanned faces of the north wall stand out by, in metres (Tools/make_fall_relief.py: 0.1 m a pixel).
    static float Scanned(float right, float up)
    {
        if (scan == null)
        {
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            picture.LoadImage(System.IO.File.ReadAllBytes("Assets/Art/Climb/fall_relief.png"));
            (scan, scanWide) = (picture.GetPixels32(), picture.width);
            Object.DestroyImmediate(picture);
        }
        int high = scan.Length / scanWide;
        float x = Mathf.Repeat(right / 0.1f + 20, scanWide), y = Mathf.PingPong(up / 0.1f + 7, high - 1.001f);
        int i = (int)x % scanWide, j = (int)y;
        float At(int a, int b) => scan[Mathf.Min(b, high - 1) * scanWide + a % scanWide].r / 255f;
        return (Mathf.Lerp(Mathf.Lerp(At(i, j), At(i + 1, j), x % 1), Mathf.Lerp(At(i, j + 1), At(i + 1, j + 1), x % 1), y % 1) - 0.5f) * 4;
    }

    /// How far the rock stands out: the scans, and under them beds of different hardness, cut by joints into blocks, and the hollows between.
    static float Relief(float right, Vector2 at)
    {
        float y = at.y + right * 0.06f + (Noise(right / 9, at.y / 9) - 0.5f) * 1.6f, sum = (Noise(right / 6.5f + 11, y / 8) - 0.5f) * 2.4f;
        float Bed(float thick, int seed)
        {
            float b = y / thick, i = Mathf.Floor(b), f = b - i;
            float Out(float n)
            {
                if (thick < 1) return Mathf.Repeat(Mathf.Sin(n * 127.1f + seed) * 43758.5453f, 1);
                float joint = right / (thick * 1.7f) + Mathf.Repeat(n * 0.618f + seed * 0.3f, 1) + (Noise(y / 3, n) - 0.5f) * 0.5f, j = Mathf.Floor(joint);
                float Block(float at) => Mathf.Repeat(Mathf.Sin(n * 127.1f + at * 311.7f + seed) * 43758.5453f, 1);
                return Mathf.Lerp(Block(j), Block(j + 1), Ease(0.25f + 0.5f * Noise(j * 3.7f, n * 5.3f), 1, joint - j)); // weathered round: a sheer side a column wide draws a black step
            }
            return Mathf.Lerp(Out(i), Out(i + 1), Ease(0.82f, 1, f));
        }
        // Along some of the beds the soft rock has gone and left a dark cleft.
        float cleft = (y + (Noise(right / 7, y / 5 + 20) - 0.5f) * 5) / 3.1f, depth = Mathf.Repeat(Mathf.Sin(Mathf.Floor(cleft + 0.5f) * 78.2f) * 43758.5453f, 1), near = Mathf.Abs(Mathf.Repeat(cleft + 0.5f, 1) - 0.5f) * 2.3f;
        sum -= Ease(0.55f, 0.1f, near) * Ease(0.35f, 0.8f, depth) * 0.6f * Ease(0.45f, 0.65f, Noise(right / 4, depth * 40));
        // And upright joints, that end at a bed.
        float joint = right / 3.7f + 0.5f * Noise(right / 3, y / 4), which = Mathf.Repeat(Mathf.Sin(Mathf.Floor(joint + 0.5f) * 45.1f + Mathf.Floor(y / 4.3f) * 17.7f) * 43758.5453f, 1);
        sum -= Ease(0.4f, 0.05f, Mathf.Abs(Mathf.Repeat(joint + 0.5f, 1) - 0.5f) * 3.7f) * Ease(0.45f, 0.7f, which) * 0.7f;
        return sum + (Bed(2.3f, 1) - 0.5f) * 0.3f + Scanned(right, at.y) * 1.8f;
    }

    // ---------------------------------------------------------------- the fall

    /// Curved sheets, one behind the other, that follow the water from the lip to the pool. The great one draws together until it strikes the slab and flies apart from there as a fan (Ontaki, 43 m: 0.7 m wide above
    /// its step, 7 m at the foot); a thin one goes over beside it. The picture on them is tied to the ways the water takes, so its threads run apart with them.
    /// Uv0: metres across, seconds since the lip, place between its edges, how far below the lip it strikes the slab; uv1: what tells it from the others, how much water is here, 0, half of what it falls quicker by in a second.
    static Mesh Sheets(string name, int across, int rows)
    {
        var s = new Shape();
        var more = new List<Vector4>(); var uvs = new List<Vector4>();
        int index = 0;
        // `kick`: it jumps so many metres out from the slab, and its edges fly `left` and `right`, m/s. `heavy`: where between its edges most of it is. `strike`: how far below the lip it lands, `slant`: how much
        // lower at its right edge; no level step, or the water stood on it like a bell. `drift`: metres it is led aside before that; `below`: how far under the lip its notch lies.
        void Fall(float side, float back, float wide, float speed, float thick, float pull, float narrow, float grow, float kick, float left, float right, float heavy, float strike, float slant, float drift = 0, float below = 0)
        {
            const float after = 4.5f, slows = 0.35f; // what is left of its fall, m/s; how soon the air holds it back sideways
            float brim = Brook.Lip + 0.1f - Mathf.Abs(side) * 0.05f - below, all = brim - Brook.Floor + 0.4f;
            int from = s.points.Count, n = wide > 0.5f ? across : Mathf.Max(3, across * 2 / 5), bend = (int)(rows * 0.45f);
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < n; i++)
                {
                    float k = i / (n - 1f) * 2 - 1, jag = Mathf.Sin(k * 7.3f + side * 3) * 0.5f + Mathf.Sin(k * 17.1f + 1.3f) * 0.5f, lands = strike + slant * (k + 1) / 2 + 0.35f * jag;
                    float hit = Mathf.Sqrt(lands / pull), last = (Mathf.Sqrt(after * after + 4 * pull * (all - lands)) - after) / (2 * pull);
                    float t = j <= bend ? hit * Mathf.Pow(j / (float)bend, 0.8f) : hit + last * (j - bend) / (rows - 1 - bend);
                    float low = Mathf.Min(t, hit), on = t - low, flown = 1 - Mathf.Exp(-2.5f * on), apart = (1 - Mathf.Exp(-slows * on)) / slows;
                    float fan = k > heavy ? right * (k - heavy) / (1 - heavy) : left * (k - heavy) / (1 + heavy), off = Mathf.Abs(k - heavy) / (1 + Mathf.Abs(heavy));
                    var p = Brook.Place(side + drift * Mathf.Pow(Mathf.Min(low / 1.7f, 1), 1.5f) + k * wide * (1 - narrow * Mathf.Min(low / 1.7f, 1)) * (1 + grow * low) + fan * apart,
                        Brook.LipOut - 0.35f + speed * low + kick * (1 + 0.3f * jag) * flown * (1 - 0.35f * k * k) - back * Mathf.Min(1, low) + (1 - k * k) * 0.22f * (0.6f + t));
                    s.points.Add(new Vector3(p.x, brim - pull * low * low - after * on - pull * on * on, p.y));
                    s.normals.Add(Vector3.up);
                    s.colours.Add(Color.white);
                    s.uvs.Add(default);
                    uvs.Add(new Vector4(side + k * (wide * 1.4f + (left + right) * 0.35f), t, k, lands + below));
                    // The shader takes its speed for twice the last number times t.
                    more.Add(new Vector4(index * 0.37f + 0.1f, thick * (1 - 0.12f * on) * (1 - 0.6f * Mathf.Min(on * 1.6f, 1) * Mathf.Min(off, 1)), 0, on > 0 ? (after / 2 + pull * on) / t : pull));
                }
            s.Weave(from, rows, n);
            index++;
        }
        // A stone parts it at the lip (Perched): most goes over beside it, the rest through a lower notch, and they meet on the slab. The hindmost first.
        Fall(-0.3f, 0.15f, 0.75f, 0.5f, 1, 4.5f, 0.15f, 0, 0.9f, 0.9f, 3.2f, -0.3f, Stream.Strike, 1.8f);
        Fall(-0.15f, 0, 0.85f, 0.55f, 1.15f, 4.6f, 0.25f, 0, 1.25f, 0.35f, 2.1f, -0.45f, Stream.Strike, 1.8f);
        Fall(1.5f, 0.05f, 0.33f, 0.6f, 0.85f, 4.4f, 0.1f, 0.2f, 0.7f, 0.4f, 1.2f, 0, Stream.Strike + 1.1f, 0.8f, -0.7f, 0.45f);
        var mesh = s.Save(name);
        mesh.SetUVs(0, uvs);
        mesh.SetUVs(1, more);
        mesh.RecalculateBounds();
        // Save has already written the file. Read back from there it had no uvs, and the fall was gone but for its drops.
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return mesh;
    }

    // ---------------------------------------------------------------- what grows and what lies there

    static void Ferns()
    {
        var parts = new[] { "fern_0", "fern_1" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(Cover + n + ".fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray()).ToArray();
        var skin = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/fern_02.mat");
        int count = 0, stony = 0;
        var data = ground.terrainData;
        float half = Landscape.Size / 2, cell = Landscape.Size / data.alphamapResolution;
        void Fern(Vector2 p, bool anywhere = false)
        {
            if (FromWater(p) < 0.15f) return;
            // On turf and litter only, and above what the lake's waves reach.
            var paint = data.GetAlphamaps((int)((p.x + half) / cell), (int)((p.y + half) / cell), 1, 1);
            if (!anywhere && paint[0, 0, Grass] + paint[0, 0, Litter] < 0.6f || Y(p) < GroundCover.Dry) { stony++; return; }
            var model = parts[rng.Next(2)];
            var go = new GameObject("Fern").transform;
            go.SetParent(root, false);
            go.SetPositionAndRotation(new Vector3(p.x, Y(p) - 0.03f, p.y), Quaternion.Euler(R(-12, 12), R(0, 360), R(-12, 12)));
            go.localScale = Vector3.one * R(0.8f, 1.5f);
            Levels(go, (0.2f, new[] { Put(go, "fern", model[1].sharedMesh, skin, false) }), (0.02f, new[] { Put(go, "fern", model[2].sharedMesh, skin, false) }));
            count++;
        }
        foreach (var k in Brook.Down) if (k.s > 4 && k.s < 400 && rng.NextDouble() < 0.2 && Noise(k.s / 13, 5) > 0.42f) Fern(k.at + Across(k) * ((rng.Next(2) * 2 - 1) * (k.half + R(1.8f, 3.4f)))); // behind the gravel of Bed()
        for (int i = 0; i < 70; i++)
        {
            float a = R(-0.5f, Mathf.PI + 0.5f), far = R(1.2f, 1.9f);
            var local = new Vector2(Mathf.Cos(a) * Brook.PoolWide * far, Brook.PoolOut + Mathf.Sin(a) * Brook.PoolLong * far);
            if (local.y > Brook.WallAt(local.x) + 3 && Mathf.Abs(local.x) > 3.5f) Fern(Brook.Place(local.x, local.y));
        }
        for (int i = 26; i < 160; i++) if (rng.NextDouble() < 0.6f * Wooded(Brook.Down[i].s)) { var k = Brook.Down[i]; float far = R(0, 1); Fern(k.at + Across(k) * ((rng.Next(2) * 2 - 1) * (k.half + 0.6f + 3.5f * far * far))); }
        // The small land's mossy hill (Ground.hlsl, `soil`): ferns stand on it over bend and run, thickest along the edge of the fall's rock, where young trees hide how the one goes into the other.
        if (Land.Small)
        {
            var before = rng;
            rng = new System.Random(89);
            // In clumps, as they grow; one by one they were stars on a slope.
            void Clump(Vector2 p) { for (int n = rng.Next(4, 8); n > 0; n--) Fern(p + new Vector2(R(-1, 1), R(-1, 1)), true); }
            for (int i = 0; i < 10; i++) { float right = R(-21, -35); Clump(Brook.Place(right, Brook.WallAt(right) + R(0, 3))); }
            for (int i = 0; i < 16; i++) { float far = R(0, 1); var k = Brook.Down[rng.Next(76, 158)]; Clump(k.at - Across(k) * (Mathf.Sign(Vector2.Dot(Across(k), new Vector2(1036, 52) - k.at)) * (k.half + 2.5f + 8 * far * far))); }
            var models = new[] { "fir_a", "alder_b", "fir_c", "alder_a", "fir_b" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/{n}_look.prefab")).ToArray();
            var young = new[] { new Vector2(-28.6f, 13.6f), new(-27.4f, 10.2f), new(-26.2f, 7.4f), new(-29.8f, 15.4f) }; // young firs on the slope before the buttress (Boulders)
            for (int i = 0; i < 9 + young.Length; i++)
            {
                float right = -21.5f - 1.9f * i + R(-0.6f, 0.6f), size = i % 5 is 1 or 3 ? R(0.35f, 0.55f) : R(0.13f, 0.2f); // larger, a fir from the wood stands on a bare stem
                var p = Brook.Place(right, Brook.WallAt(right) + R(0.6f, 2.6f));
                if (i >= 9) (p, size) = (Brook.Place(young[i - 9].x, young[i - 9].y), R(0.15f, 0.22f));
                if (Shuts(p, Reaches(models[i < 9 ? i % 5 : i % 3 * 2], size).crown)) continue;
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(models[i < 9 ? i % 5 : i % 3 * 2], root);
                tree.name = "Hill tree"; // not "Alder": in the shade of those fish lie (Holding)
                tree.transform.SetPositionAndRotation(Rooted(p, size, 0.1f), Quaternion.Euler(0, R(0, 360), 0));
                tree.transform.localScale = Vector3.one * size;
                if (tree.TryGetComponent(out CapsuleCollider stem)) (stem.height, stem.center) = (4, Vector3.up * 2);
            }
            for (int i = 0; i < 5; i++) { float right = -7.5f - 1.8f * i; Clump(Brook.Place(right, Brook.Brink(right) - R(1, 4))); } // over the seam where the brow's rock goes under the grass
            rng = before;
        }
        Debug.Log($"STREAM ferns {count}, {stony} left out on stones");
    }

    /// The cup, upside down on a flat stone at the back of the hollow, and a few white pebbles that others have laid beside it.
    static void Left(GameObject player)
    {
        Physics.SyncTransforms();
        Vector3 On(float right, float out_)
        {
            var p = Brook.Place(right, out_);
            return Physics.Raycast(new Vector3(p.x, Brook.Floor + 5.2f, p.y), Vector3.down, out var hit, 6) ? hit.point : new Vector3(p.x, Brook.Ledge(right), p.y);
        }
        var seat = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/rock_9_look.prefab"), root);
        seat.transform.SetPositionAndRotation(On(1.6f, -1.9f) + Vector3.down * 0.05f, Quaternion.Euler(0, 60, 0));
        seat.transform.localScale = Vector3.one * 0.7f;
        Physics.SyncTransforms();
        var top = On(1.6f, -1.9f);

        var cup = Object.Instantiate(player.GetComponent<Flask>().cup.gameObject, root);
        cup.name = "Cup behind the fall";
        cup.SetActive(true);
        cup.transform.SetPositionAndRotation(top + Vector3.up * 0.085f, Quaternion.Euler(180, 30, 0));
        var box = cup.AddComponent<BoxCollider>();
        (box.center, box.size) = (new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.1f, 0.12f));
        cup.AddComponent<CampSpot>().kind = CampSpot.Kind.Cup;
        var dipper = player.AddComponent<Dipper>();
        dipper.cup = cup.transform;
        dipper.water = cup.GetComponentsInChildren<Renderer>(true).First(r => r.name.Contains("broth"));
        dipper.water.gameObject.SetActive(false);
        dipper.splashes = SoundBuilder.Takes("Fishing/plop");

        for (int i = 0; i < 9; i++)
        {
            var pebble = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/World/rock_{6 + i % 7}_look.prefab"), root);
            Object.DestroyImmediate(pebble.GetComponent<Collider>());
            pebble.transform.SetPositionAndRotation(On(1.95f + i * 0.085f, -2.05f + 0.05f * Mathf.Sin(i * 1.7f)) + Vector3.up * 0.005f, Quaternion.Euler(0, i * 67, 0));
            pebble.transform.localScale = Vector3.one * R(0.028f, 0.045f);
        }
    }

    // ---------------------------------------------------------------- trying it out

    public static void Try()
    {
        WorldBuilder.Build();
        BuildCheck();
    }

    /// Only the stream anew, in the saved scene.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        if (GameObject.Find("Stream") is { } old) Object.DestroyImmediate(old);
        var player = GameObject.Find("Player");
        if (player.TryGetComponent<Dipper>(out var dipper)) Object.DestroyImmediate(dipper);
        Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        BuildCheck();
    }

    /// A player for Tools/check_stream.sh.
    public static void BuildCheck()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        PlayerSettings.runInBackground = true;
        PlayerSettings.enableFrameTimingStats = true;
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Lake.unity" }, "Builds/StreamCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "STREAM PLAYER BUILT" : "PLAYER FAILED");
    }
}
