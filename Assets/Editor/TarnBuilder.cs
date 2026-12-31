using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The lake behind the summit and the path down to it. Call after BoatBuilder.Add and MapBuilder.Add: it cuts into the refined ground, below what WallBuilder has cut.
public static class TarnBuilder
{
    const string Places = "Assets/Art/Places/", World = "Assets/World/";
    const int Grass = 0, Litter = 1, Rock = 2, Pebble = 3, Snow = 4, Cliff = 5;
    const float L = Tarn.Level;

    const float From = 1178.8f, Half = 1.7f, CampUp = 1.3f;
    public static readonly Vector2 Camp = new Vector2(-327, 1786) + Land.North;
    static readonly Vector2 ToCamp = (Camp - Tarn.Centre).normalized;

    static Terrain ground;
    static System.Random rng;
    static float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    static float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    static Vector3 On(Vector2 p, float up = 0) => new(p.x, Y(p.x, p.y) + up, p.y);
    static float Soft(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static float Noise(Vector2 p, float wide, float seed) => Mathf.PerlinNoise((p.x - Land.North.x) / wide + seed + 100, (p.y - Land.North.y) / wide + seed + 100);

    static Vector2[] line; // the path

    /// The path with its heights.
    public static Vector3[] Steps()
    {
        var line = Tarn.Curve();
        var run = new float[line.Count];
        float gone = 0;
        for (int i = 1; i < run.Length; i++)
        {
            float step = (line[i] - line[i - 1]).magnitude;
            gone += step;
            // It goes round the turns nearly level, for their inner side would be too steep to walk, and leaves the climb level too.
            float bend = Vector2.Angle(line[i] - line[Mathf.Max(0, i - 3)], line[Mathf.Min(run.Length - 1, i + 2)] - line[i - 1]);
            run[i] = run[i - 1] + step * Mathf.Lerp(1, 0.3f, Soft(12, 55, bend)) * Soft(2, 10, gone);
        }
        return line.Select((p, i) => new Vector3(p.x, Mathf.Lerp(From, L + CampUp, run[i] / run[^1]), p.y)).ToArray();
    }

    public static void Add(GameObject player, Terrain terrain)
    {
        PlacesBuilder.Walkable(terrain);
        if (without || Land.Small) return;
        ground = terrain;
        rng = new System.Random(41);
        var steps = Steps();
        line = steps.Select(s => new Vector2(s.x, s.z)).ToArray();
        TarnRock.Peaks(ground.terrainData, steps);
        WallBuilder.ground = ground;
        var slabs = Cut(steps);
        TarnRock.Shade(ground, X0, Z0, W);
        // Its edge is dark and wet like the lake's.
        ground.materialTemplate.SetVector("_Tarn", new Vector4(Tarn.Centre.x, Tarn.Centre.y, Tarn.Reach + 4, L));
        EditorUtility.SetDirty(ground.materialTemplate);
        var root = new GameObject("Tarn").transform;
        Open(steps);
        var water = Water(root);
        MirrorBuilder.Reflect(water, 140, ground);
        Stones(root, steps, slabs);
        var flat = steps.Select(s => new Vector2(s.x, s.z)).ToList();
        var turns = Marks(flat);
        PlacesBuilder.Track(ground, "tarn", flat, turns);
        Chips(root, flat);
        var leaves = (flat[3] - flat[1]).normalized;
        PlacesBuilder.Sign(flat[2] + new Vector2(leaves.y, -leaves.x) * 1.4f, new[] { flat[2] - leaves * 5 }, ("산정 호수", flat[8]));
        var tarn = root.gameObject.AddComponent<Tarn>();
        (tarn.player, tarn.ground, tarn.water) = (player.transform, ground, water);
        tarn.ring = Rest(root, player);
        (tarn.lapping, tarn.stones) = (SoundBuilder.Clip("Ambience/lake_calm"), SoundBuilder.Takes("Steps/cliff"));
        Debug.Log($"TARN ADDED path {steps.Zip(steps.Skip(1), Vector3.Distance).Sum():0} m, camp {On(Camp)}, deepest {L - Y(Tarn.Centre.x, Tarn.Centre.y):0.0} m");
    }

    // ---------------------------------------------------------------- the ground

    const int W = 388, D = W; // metres and samples; square, for Landscape.Blur
    static readonly int X0 = -480 + (int)Land.North.x, Z0 = 1618 + (int)Land.North.y;

    /// The middle of the snow gully, `up` metres north of the tarn's middle.
    internal static Vector2 Gully(float up) => Tarn.Centre + new Vector2(9 + 0.22f * up - 2.5f * Mathf.Sin(up / 9), up);

    /// 0 to 1: the gully in the headwall where the snow lies all summer. It winds a little.
    static float Tongue(Vector2 p)
    {
        var d = p - Tarn.Centre - new Vector2(9, 0);
        return d.y < 10 ? 0 : 1 - Soft(3.2f, 8, Mathf.Abs(d.x - 0.22f * d.y + 2.5f * Mathf.Sin(d.y / 9)) - d.y * 0.05f);
    }

    /// What the basin makes of natural ground at a place.
    static float Basin(Vector2 p, float natural)
    {
        float out_ = Tarn.Out(p);
        if (out_ > 90) return natural;
        var way = (p - Tarn.Centre).normalized;
        // Gravel towards the camp; elsewhere the rock goes down at once.
        float beach = Soft(0.72f, 0.95f, Vector2.Dot(way, ToCamp)), rough = Noise(p, 5, 3) - 0.5f;
        if (out_ < 0)
        {
            float s = -out_, depth = s * Mathf.Lerp(0.62f, 0.2f, beach) + Mathf.Max(0, s - 7) * Mathf.Lerp(0, 0.36f, beach);
            return L - Mathf.Min(depth, 10 + 2 * rough) + rough * Mathf.Min(1.1f, s * 0.2f) * (1 - 0.8f * beach);
        }
        // Towards the mountain fallen stone, and above it cliffs and ledges; but for one gully, where a tongue of old snow reaches the water. Round the camp the bank is lower.
        float angle = Mathf.Atan2(way.x, way.y), shore = L + 0.04f + out_ * Mathf.Lerp(0.3f, 0.14f, beach);
        float bank = shore + Mathf.Max(0, out_ - Mathf.Lerp(3, 14, beach)) * Mathf.Lerp(0.36f, 0.5f, beach) + Mathf.Max(0, out_ - 24) * 1.2f;
        float ceiling = Mathf.Lerp(bank, TarnRock.Steps(p), Soft(1.6f, 1.3f, angle) * Soft(-2.3f, -1.9f, angle));
        // Nothing stands between the water and the view over the valley.
        ceiling = Mathf.Lerp(ceiling, shore + Mathf.Max(0, out_ - 4) * 0.2f, Mathf.Max(Soft(-1.9f, -2.2f, angle), Soft(2.5f, 2.8f, angle)));
        ceiling = Mathf.Lerp(ceiling, L + 0.04f + out_ * 0.3f + Mathf.Max(0, out_ - 4) * 0.5f, Tongue(p));
        float sill = L + Mathf.Min(0.04f + out_ * Mathf.Lerp(0.3f, 0.14f, beach), 1.3f) + Mathf.Min(1, out_ * 0.2f) * (rough * 1.2f + 0.25f) * (1 - beach), edge = 8 + 7 * beach + 4 * (Noise(p, 11, 8) - 0.5f);
        // The step down is broken by ribs and gullies and by beds that stand out.
        float past = Mathf.Max(0, out_ - edge), turn = angle * 9;
        past += Mathf.Min(1, past / 6) * ((Mathf.PerlinNoise(turn + 50, past / 30 + 9) - 0.5f) * 13 + (Mathf.PerlinNoise(turn * 2.7f + 20, past / 9 + 70) - 0.5f) * 5);
        float floor = sill - Mathf.Max(0, past) * 1.8f;
        return Mathf.Lerp(Mathf.Clamp(natural, Mathf.Min(floor, ceiling), ceiling), natural, Soft(70, 90, out_));
    }

    /// The points of a face at its own size, all of them and those of its open rim.
    static (Vector3[] all, Vector3[] rim, float scale) Shape(string name)
    {
        if (shapes.TryGetValue(name, out var known)) return known;
        var face = WallBuilder.Shell(name, null, Vector3.zero, Quaternion.identity, 1);
        var (mesh, place, whole) = (face.sharedMesh, face.transform.localToWorldMatrix, face.GetComponentInParent<LODGroup>());
        var (at, tris) = (mesh.vertices, mesh.triangles);
        var edges = Enumerable.Range(0, tris.Length).Select(i => (a: at[tris[i]], b: at[tris[i / 3 * 3 + (i + 1) % 3]])).ToArray(); // by place: the skin's seams are no rim
        var there = new HashSet<(Vector3, Vector3)>(edges);
        shapes[name] = known = (at.Select(place.MultiplyPoint3x4).ToArray(), edges.Where(e => !there.Contains((e.b, e.a))).Select(e => place.MultiplyPoint3x4(e.a)).Distinct().ToArray(), whole.transform.localScale.x);
        Object.DestroyImmediate(whole.gameObject);
        return known;
    }
    static readonly Dictionary<string, (Vector3[], Vector3[], float)> shapes = new();

    /// A face is an open shell. Where the path or another cut has taken the ground from its rim it hangs in the air. How much of the rim has no ground within a metre and a half
    /// at its own height: beside a wall as steep as this the height above the ground says nothing. Stricter by the path.
    static bool Hangs(string name, Vector3 foot, Quaternion turn, float size, Vector3[] steps, System.Func<Vector2, float> ground, float spare = 0)
    {
        var rim = Shape(name).rim;
        bool Free(Vector3 p) => Enumerable.Range(0, 24).All(i => ground(new Vector2(p.x, p.z) + new Vector2(Mathf.Sin(i * Mathf.PI / 4), Mathf.Cos(i * Mathf.PI / 4)) * (0.5f * (1 + i / 8))) < p.y - 0.4f);
        return rim.Count(p => Free(foot + turn * (p * size))) > rim.Length * (steps.Min(q => (q - foot).magnitude) < 30 ? 0.3f : 0.5f) - rim.Length * spare;
    }

    /// Where one stands and looks, by numbers: the end of the ridge above the bend at 240 m, seen from 204 m, and the flank along the ridge from 340 m to 391 m: which step of the path, how far from it the wall stands, how high (0: only the loose stone reaches as far), which face, how it is turned.
    /// Fifty degrees steep it was neither wall nor scree and looked like mud whatever was painted on it. In its place there is a wall, and against its foot what fell from it, as steep as loose stone lies.
    static readonly (int step, float off, float high, int like, float turn)[][] Flanks =
    {
        new[] { (129, 14.5f, 8.5f, 2, 8f), (130, 17.5f, 15.5f, 6, 6f), (133, 15.5f, 9.5f, 3, -6f) },
        new[] { (180, 18.5f, 0f, 0, 0f), (185, 18, 0, 0, 0), (188, 15, 0, 0, 0), (191, 14.5f, 15, 6, 6), (194, 11, 16, 4, -5), (198, 9.5f, 17, 9, 4), (202, 9.8f, 18, 1, -6), (206, 9.5f, 16, 7, 5) },
    };
    const float Lies = 0.62f; // 32 degrees

    /// The tower the ridge ends in, first thing the eye meets from 212 m. Three faces, the middle one 15 m high, were a ruined house, square, with a lid; now one leans west as its joints do and the bare mountain rises to a point round it.
    /// More of them did not hold: the ridge is too thin there, and what was heaped up behind them stayed as needles.
    static TarnRock.Slab Tower()
    {
        var like = WallBuilder.Find("p11");
        return new TarnRock.Slab { like = like, size = 12.5f / like.high, foot = new Vector3(232, 1032, 1437), into = Quaternion.Euler(0, -24, 0) * Vector3.forward, dip = -21 };
    }

    static IEnumerable<TarnRock.Slab> Wall(Vector3[] steps) => Flanks.Skip(1).SelectMany(f => f).Where(f => f.high > 0).Select(f =>
    {
        var into = Vector3.Cross(Vector3.up, Vector3.Scale(steps[f.step + 2] - steps[f.step - 2], new Vector3(1, 0, 1)).normalized);
        var like = WallBuilder.Pitches[f.like];
        return new TarnRock.Slab { like = like, buried = f.high > 14, size = f.high / like.high, foot = steps[f.step] + into * f.off + Vector3.up * ((f.off - Half) * Lies - 0.6f), into = Quaternion.Euler(0, f.turn, 0) * into };
    });

    /// The bare pillar over the cove, 107 m from where the path at 204 m looks down on it: foot, how high, which face, which way it runs in. Too narrow for the dice (TarnRock.Patches), it stood smooth and streaked among cracked walls.
    static readonly (float x, float y, float z, float high, int like, float heading)[] Pillar = { (-263, 984, 1878, 18, 5, -34), (-253, 1003, 1886, 20, 9, -40), (-259, 1022, 1895, 19, 2, -30), (-262, 1041, 1901, 13, 7, -44) };
    static IEnumerable<TarnRock.Slab> Clad() => Pillar.Select(f =>
    {
        var like = WallBuilder.Pitches[f.like];
        return new TarnRock.Slab { like = like, buried = true, size = f.high / like.high, foot = new Vector3(f.x + Land.North.x, f.y, f.z + Land.North.y), into = Quaternion.Euler(0, f.heading, 0) * Vector3.forward };
    });

    /// Round the first of them nothing is left to chance: the dice had put a box with two lids of snow there, and a boulder on its edge.
    static bool Fixed(Vector3[] steps, Vector2 p) => Flanks[0].Any(f => (steps[f.step] + Vector3.Cross(Vector3.up, Vector3.Scale(steps[f.step + 2] - steps[f.step - 2], new Vector3(1, 0, 1)).normalized) * f.off - new Vector3(p.x, steps[f.step].y, p.y)).sqrMagnitude < 13 * 13);

    /// The loose stone before them. It fills the ditch there too; where the wall has not begun it runs out in a cone, and takes the edge off the bank.
    static float Scree(Vector3[] steps, Vector2 p, float y)
    {
        foreach (var flank in Flanks)
        {
            int near = 0, first = flank[0].step, last = flank[^1].step;
            float least = float.MaxValue;
            for (int k = first - 5; k <= last + 2; k++) { float d = (new Vector2(steps[k].x, steps[k].z) - p).sqrMagnitude; if (d < least) (least, near) = (d, k); }
            if (least > 20 * 20) continue;
            Vector2 At(int k) => new(steps[k].x, steps[k].z);
            Vector2 Along(int k) => (At(k + 1) - At(k - 1)).normalized;
            Vector2 along = Along(near), off = p - At(near);
            float past = Vector2.Dot(off, along), right = Vector2.Dot(off, new Vector2(along.y, -along.x)), k_ = near + past / 2; // steps of about two metres
            if (right < Half) continue;
            int b = Mathf.Clamp(System.Array.FindIndex(flank, f => f.step > k_), 1, flank.Length - 1);
            if (k_ >= last) b = flank.Length - 1;
            float wall = Mathf.Lerp(flank[b - 1].off, flank[b].off, Mathf.InverseLerp(flank[b - 1].step, flank[b].step, k_));
            float lies = Mathf.Lerp(steps[near].y, steps[near + (past > 0 ? 1 : -1)].y, Mathf.Abs(past) / 2) + (right - Half) * Lies + (Noise(p, 6, 47) - 0.45f) * 1.8f * Soft(Half, wall, right); // in cones
            float cone = lies - Lies * Mathf.Max(0, Vector2.Dot(At(first) - p, Along(first)), Vector2.Dot(p - At(last), Along(last)));
            float laid = Mathf.Max(Mathf.Min(y, lies), Mathf.Lerp(cone, y, Soft(3, 7, cone - y))); // into the abyss beside the ridge nothing is heaped
            float share = Soft(first - 5, first - 2, k_) * Soft(last + 2, last, k_) * Soft(Half, Half + 0.6f, right) * Soft(wall + (flank[b - 1].high > 0 ? 1.2f : 6), wall + 0.3f, right); // without a wall it ended in a comb, one tooth to a cell
            y = Mathf.Lerp(y, laid, share);
        }
        return y;
    }

    static List<TarnRock.Slab> Cut(Vector3[] steps)
    {
        var data = ground.terrainData;
        float cell = data.size.x / (data.heightmapResolution - 1), half = Landscape.Size / 2;
        if (cell > 1.01f) throw new System.Exception("TarnBuilder.Add comes after GroundBuilder.Refine");
        int x0 = Mathf.RoundToInt((X0 + half) / cell), z0 = Mathf.RoundToInt((Z0 + half) / cell);
        var h = data.GetHeights(x0, z0, W, D);
        var broad = Landscape.Blur(h, 6);
        var mountain = h;
        h = (float[,])h.Clone();
        float Natural(Vector2 p) => TarnRock.Up(mountain[Mathf.Clamp(Mathf.RoundToInt((p.y - Z0) / cell), 0, D - 1), Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / cell), 0, W - 1)]);
        var slabs = TarnRock.Slabs(Natural, Tongue, steps);
        slabs.AddRange(TarnRock.Gully(Gully, Natural, steps));
        slabs.AddRange(Wall(steps));
        slabs.AddRange(Clad());
        slabs.Add(Tower());
        TarnRock.Dip(slabs);
        // None may reach over the path with the curled back of its top. Known before the ground is raised behind it: that would be left standing like a blade.
        bool Reaches(TarnRock.Slab s)
        {
            var by = steps.Where(q => (new Vector2(q.x, q.z) - new Vector2(s.foot.x, s.foot.z)).magnitude < s.Wide + s.Depth + 6 * s.size).ToArray();
            var turn = s.Turn;
            return by.Length > 0 && Shape(s.like.name).all.Select(p => s.foot + turn * (p * s.size)).Any(p => by.Any(q => p.y > q.y + 0.4f && p.y < q.y + 5 && new Vector2(p.x - q.x, p.z - q.z).sqrMagnitude < 1.2f * 1.2f));
        }
        int over = slabs.RemoveAll(Reaches);
        var loose = new float[D, W];
        var near = new float[D, W];
        var climb = WallBuilder.Ways.SelectMany(w => w.Zip(w.Skip(1), (a, b) => (a: (Vector3)a, b: (Vector3)b))).Where(s => s.a.x < Land.North.x - 80 && s.a.z > Land.North.y + 1800).ToArray();
        static float Off(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            var along = b - a;
            t = Mathf.Clamp01(Vector2.Dot(p - a, along) / Mathf.Max(0.01f, along.sqrMagnitude));
            return (p - a - along * t).magnitude;
        }
        Parallel.For(0, D, j =>
        {
            for (int i = 0; i < W; i++)
            {
                var p = new Vector2(X0 + i * cell, Z0 + j * cell);
                float was = h[j, i] * Landscape.Height + Landscape.Bottom;
                // The teeth of the mountain are too rough to walk between: near the path and the water it keeps only its large shape.
                float apart = 99;
                for (int k = 1; k < steps.Length; k++)
                    if (Mathf.Abs(steps[k].x - p.x) < 30 && Mathf.Abs(steps[k].z - p.y) < 30) apart = Mathf.Min(apart, (new Vector2(steps[k].x, steps[k].z) - p).magnitude);
                float y = Basin(p, Mathf.Lerp(broad[j, i] * Landscape.Height + Landscape.Bottom, was, Soft(8, 22, apart)));
                y = TarnRock.Before(slabs, p, y);
                bool under = TarnRock.Behind(slabs, p, ref y);
                float steep = Mathf.Lerp(2.6f, 5, Noise(p, 10, 14)) * Mathf.Lerp(0.3f, 1, Soft(8, 19, (p - Camp).magnitude)), most = float.MaxValue, least = float.MinValue, least_ = float.MaxValue, mixed = 0, shares = 0, flat = 0, share = 0;
                for (int k = 1; k < steps.Length; k++)
                {
                    Vector3 a = steps[k - 1], b = steps[k];
                    if (Mathf.Abs(a.x - p.x) > 28 || Mathf.Abs(a.z - p.y) > 28) continue;
                    float away = Off(p, new(a.x, a.z), new(b.x, b.z), out float t) - Half - (Noise(p, 5, 7) - 0.25f) * 1.2f, here = Mathf.Lerp(a.y, b.y, t);
                    least_ = Mathf.Min(least_, away);
                    if (away > 24) continue;
                    float bent = away <= 0 ? 0 : steep * away * away / (away + 1.3f);
                    most = Mathf.Min(most, here + bent);
                    least = Mathf.Max(least, here - bent * 0.75f);
                    float pull = Mathf.Pow(Mathf.Max(0.05f, away), -3), inside = Mathf.Max(0, 0.6f - away);
                    mixed += here * pull; shares += pull;
                    flat += here * inside * inside; share += inside * inside;
                }
                // Where one turn lies close above another neither cut nor fill has room, and the rock goes evenly from one to the other.
                if (shares > 0) y = least_ <= 0 ? flat / share : Mathf.Lerp(Mathf.Clamp(y, Mathf.Min(least, most), most), mixed / shares, Soft(-7, 0, least - most));
                // Level ground for the camp.
                float camp = (p - Camp).magnitude, out_ = Tarn.Out(p);
                // Broken beds wherever nobody walks.
                float ring = Mathf.Atan2(p.x - Tarn.Centre.x, p.y - Tarn.Centre.y), cliffs = Soft(1.5f, 1.2f, ring) * Soft(-2, -1.7f, ring) * Soft(80, 65, out_); // there the faces are the rock
                float climbs = new Vector2(Natural(p + Vector2.right * 3) - Natural(p + Vector2.left * 3), Natural(p + Vector2.up * 3) - Natural(p + Vector2.down * 3)).magnitude / 6;
                if (!under) y += TarnRock.Beds(p, y) * (0.5f + 0.45f * Mathf.Min(climbs, 2.5f)) * Soft(0.6f, 4, least_) * Soft(6, 13, out_) * Mathf.Max(1 - Soft(70, 90, out_), 1 - Soft(25, 45, least_)) * Soft(7, 14, camp) * (1 - 0.7f * Tongue(p)) * Mathf.Lerp(1, 0.3f, cliffs);
                y = Scree(steps, p, y);
                y = Mathf.Lerp(L + CampUp, y, Soft(4.4f, 8, camp));
                // What the climb stands on stays, and the path leaves it without a step.
                float own = 0;
                foreach (var (a, b) in climb)
                {
                    float off = Off(p, new(a.x, a.z), new(b.x, b.z), out float t);
                    float beyond = Soft(0.4f, 4.5f, least_); // the two rules run into each other, or the ground would drop between them
                    own = Mathf.Max(own, 1 - Mathf.Lerp(Soft(1.6f, 2, off), Soft(3, 6, off), beyond));
                    if (off < 5) y = Mathf.Lerp(y, Mathf.Lerp(Mathf.Lerp(a.y, b.y, t), y, Soft(1.6f, 5, off)), 1 - beyond);
                }
                y = Mathf.Lerp(y, was, own);
                near[j, i] = Mathf.Min(least_, camp - 3.5f);
                loose[j, i] = under || Mathf.Abs(y - was) < 0.02f || own > 0 || near[j, i] < 0.8f ? 0 : Soft(0.5f, 4, Mathf.Abs(Tarn.Out(p)));
                h[j, i] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
        var (bared, free) = ((float[,])h.Clone(), (float[,])loose.Clone());
        var floor = new float[D, W]; // the height of the path at its nearest
        Parallel.For(0, D, j => { for (int i = 0; i < W; i++) if (near[j, i] < 14) { var p = new Vector2(X0 + i * cell, Z0 + j * cell); floor[j, i] = TarnRock.Down(steps.OrderBy(q => (new Vector2(q.x, q.z) - p).sqrMagnitude).First().y + 0.3f); } });
        // Where the path has cut the mountain, faces of rock stand too.
        var cut = (float[,])h.Clone();
        float Ground(Vector2 p)
        {
            float x = Mathf.Clamp((p.x - X0) / cell, 0, W - 1.01f), z = Mathf.Clamp((p.y - Z0) / cell, 0, D - 1.01f);
            int i = (int)x, j = (int)z;
            return TarnRock.Up(Mathf.Lerp(Mathf.Lerp(cut[j, i], cut[j, i + 1], x - i), Mathf.Lerp(cut[j + 1, i], cut[j + 1, i + 1], x - i), z - j));
        }
        bool Taken(Vector2 p) => Tarn.Out(p) < 3 || Fixed(steps, p) || Tongue(p) > 0.3f || (p - Camp).magnitude < 7 || climb.Any(s => Off(p, new(s.a.x, s.a.z), new(s.b.x, s.b.z), out _) < 4.5f)
            || slabs.Any(s => { var d = new Vector3(p.x - s.foot.x, 0, p.y - s.foot.z); return Mathf.Abs(Vector3.Dot(d, s.Right)) < s.Wide * 0.4f && Vector3.Dot(d, s.into) > -1 && Vector3.Dot(d, s.into) < s.Depth; });
        var beside = TarnRock.Beside(steps, Half, Ground, Taken);
        TarnRock.Dip(beside);
        over += beside.RemoveAll(Reaches);
        bool Kept(Vector2 p) => Tarn.Out(p) < 4 || Tongue(p) > 0.5f || (p - Camp).magnitude < 4.8f || climb.Any(s => Off(p, new(s.a.x, s.a.z), new(s.b.x, s.b.z), out _) < 4.5f);
        var patches = new List<TarnRock.Slab>();
        int hung = 0, heaped = 0, blades = 0;
        Settle(); // first the great ones, or a patch is fitted to ground that goes with one of them
        patches = TarnRock.Patches(Ground, p => Kept(p) || Fixed(steps, p), steps, slabs.Concat(beside).ToList(), 270);
        TarnRock.Dip(patches);
        over += patches.RemoveAll(Reaches);
        Settle();
        Debug.Log($"TARN {beside.Count} faces beside the path, {patches.Count} patches, {over} that would reach over the path, {hung} that would hang and {heaped} with no mountain behind them are left out, {blades} samples of blades taken away");
        slabs.AddRange(beside.Concat(patches));
        // One that would hang goes with the ground that was raised for it, and then perhaps its neighbour hangs. Judged by the ground as it is in the end: what went later left its ground standing as a fin.
        void Settle()
        {
            foreach (var s in patches.Concat(beside)) Shape(s.like.name); // only the main thread may read a mesh
            var alone = beside.Concat(patches).Where(Heaped).ToHashSet();
            heaped += alone.Count;
            beside.RemoveAll(alone.Contains); patches.RemoveAll(alone.Contains);
            while (true)
            {
                System.Array.Copy(bared, h, h.Length); System.Array.Copy(free, loose, loose.Length);
                Lean(); Back(); Weather();
                cut = (float[,])h.Clone();
                // Stricter than Stones, which takes away the face alone.
                var out_ = beside.Concat(patches).AsParallel().Where(s => Hangs(s.like.name, s.foot, s.Turn, s.size, steps, Ground, 0.06f)).ToHashSet();
                if (out_.Count == 0) return;
                hung += out_.Count;
                beside.RemoveAll(out_.Contains); patches.RemoveAll(out_.Contains);
            }
        }
        // Whether the mountain lacks more than three metres to its top, in the middle or at either end: heaped up, that stood as a tower of its own.
        bool Heaped(TarnRock.Slab s) => new[] { -0.35f, 0, 0.35f }.Any(a =>
        {
            var q = s.foot + s.Right * (a * s.Wide) + s.into * (s.Depth + 0.5f);
            return TarnRock.Up(bared[Mathf.Clamp(Mathf.RoundToInt((q.z - Z0) / cell), 0, D - 1), Mathf.Clamp(Mathf.RoundToInt((q.x - X0) / cell), 0, W - 1)]) < s.foot.y - a * s.Wide * Mathf.Tan(s.dip * Mathf.Deg2Rad) + s.High - 3;
        });
        void Lean()
        {
            Parallel.For(0, D, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    if (near[j, i] < 0.35f) continue;
                    var p = new Vector2(X0 + i * cell, Z0 + j * cell);
                    float was = TarnRock.Up(h[j, i]), y = TarnRock.Before(beside, p, was);
                    if (TarnRock.Behind(beside, p, ref y)) loose[j, i] = 0;
                    h[j, i] = TarnRock.Down(Mathf.Lerp(was, y, Soft(0.35f, 1, near[j, i])));
                }
            });
        }
        void Back()
        {
            Parallel.For(0, D, j =>
            {
                for (int i = 0; i < W; i++)
                {
                    if (near[j, i] < 0.8f) continue;
                    float y = TarnRock.Up(h[j, i]);
                    if (TarnRock.Behind(patches, new Vector2(X0 + i * cell, Z0 + j * cell), ref y)) loose[j, i] = 0;
                    h[j, i] = TarnRock.Down(y);
                }
            });
        }
        void Weather()
        {
            // The grid makes flutes of steep cuts; a little weathering takes them away.
            for (int pass = 0; pass < 3; pass++)
            {
                var was = (float[,])h.Clone();
                for (int j = 1; j < D - 1; j++)
                    for (int i = 1; i < W - 1; i++)
                        if (loose[j, i] > 0) h[j, i] = Mathf.Lerp(was[j, i], (was[j, i] * 4 + (was[j - 1, i] + was[j + 1, i] + was[j, i - 1] + was[j, i + 1]) * 2 + was[j - 1, i - 1] + was[j - 1, i + 1] + was[j + 1, i - 1] + was[j + 1, i + 1]) / 16, loose[j, i]);
            }
            // A strip of the mountain a metre thin, left between two cuts, stands like a blade. What stands behind a face stays.
            blades = 0;
            var shorn = new bool[D, W];
            bool Stays(Vector2 p) => Kept(p) && !(Tarn.Out(p) > 0 && (p - Camp).magnitude is > 4.8f and < 16); // by the camp a dome of bare rock was left at the water's edge
            bool Held(Vector2 p) => slabs.Concat(beside).Concat(patches).Any(s => { var d = new Vector3(p.x - s.foot.x, 0, p.y - s.foot.z); return s.Aside(d) < s.Wide / 2 + 1 && Vector3.Dot(d, s.into) > -1 && Vector3.Dot(d, s.into) < s.Depth + s.Fall; }); // as far as Behind lets the mountain fall away: shorn nearer, the rim was left as a comb
            for (int pass = 0; pass < 3; pass++)
            {
                var was = (float[,])h.Clone();
                for (int j = 2; j < D - 2; j++)
                    for (int i = 2; i < W - 2; i++)
                    {
                        if (near[j, i] < 0.35f) continue;
                        float lowest = was[j, i];
                        var p = new Vector2(X0 + i * cell, Z0 + j * cell);
                        // By the path humps and rows of teeth up to twelve metres wide go too, but never down past the path itself.
                        int most = near[j, i] < 14 ? 3 : 1;
                        float path = most > 1 ? floor[j, i] : 0;
                        foreach (var (dx, dz) in new[] { (2, 0), (0, 2), (2, 2), (2, -2) })
                            for (int m = 1; m <= most; m++)
                            {
                                if (j - 2 * m < 0 || j + 2 * m >= D || i - 2 * m < 0 || i + 2 * m >= W) continue;
                                float side = Mathf.Max(was[j + dz * m, i + dx * m], was[j - dz * m, i - dx * m]);
                                lowest = Mathf.Min(lowest, m == 1 ? side : Mathf.Max(side, path));
                            }
                        if ((was[j, i] - lowest) * Landscape.Height > 1.5f && !Stays(p) && !Held(p)) { h[j, i] = lowest; blades++; for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) shorn[j + b, i + a] = true; }
                    }
            }
            // What is left of it are teeth as wide as the grid.
            for (int pass = 0; pass < 4; pass++)
            {
                var was = (float[,])h.Clone();
                for (int j = 1; j < D - 1; j++)
                    for (int i = 1; i < W - 1; i++)
                    {
                        var p = new Vector2(X0 + i * cell, Z0 + j * cell);
                        if (shorn[j, i] && near[j, i] >= 0.35f && !Stays(p) && !Held(p)) h[j, i] = (was[j, i] * 4 + (was[j - 1, i] + was[j + 1, i] + was[j, i - 1] + was[j, i + 1]) * 2 + was[j - 1, i - 1] + was[j - 1, i + 1] + was[j + 1, i - 1] + was[j + 1, i + 1]) / 16;
                    }
            }
        }
        data.SetHeights(x0, z0, h);
        Paint(data, near, cell);

        var origin = ground.transform.position;
        data.SetTreeInstances(data.treeInstances.Where(t =>
        {
            var p = Vector3.Scale(t.position, data.size) + origin;
            var q = new Vector2(p.x, p.z);
            int i = Mathf.RoundToInt((p.x - X0) / cell), j = Mathf.RoundToInt((p.z - Z0) / cell);
            if (i < 0 || j < 0 || i >= W || j >= D) return true;
            return Tarn.Out(q) > 12 && near[j, i] > 1.2f && data.GetSteepness(t.position.x, t.position.z) <= GroundBuilder.StonesUpTo;
        }).ToArray(), true);
        return slabs;
    }

    /// The hollow lies open to the sun: snow is left in the gully and on the ledges, and there is gravel, broken rock and thin grass below.
    static void Paint(TerrainData data, float[,] near, float cell)
    {
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float texel = Landscape.Size / res, half = Landscape.Size / 2;
        int x0 = Mathf.RoundToInt((X0 + half) / texel), z0 = Mathf.RoundToInt((Z0 + half) / texel), w = Mathf.FloorToInt((W - 1) * cell / texel), d = Mathf.FloorToInt((D - 1) * cell / texel);
        var paint = data.GetAlphamaps(x0, z0, w, d);
        for (int j = 0; j < d; j++)
            for (int i = 0; i < w; i++)
            {
                var p = new Vector2((x0 + i + 0.5f) * texel - half, (z0 + j + 0.5f) * texel - half);
                float u = (p.x + half) / Landscape.Size, v = (p.y + half) / Landscape.Size, steep = 0, out_ = Tarn.Out(p), y = Y(p.x, p.y);
                for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) steep = Mathf.Max(steep, data.GetSteepness(u + a * 0.5f / res, v + b * 0.5f / res));
                float off = near[Mathf.Clamp(Mathf.RoundToInt((p.y - Z0) / cell), 0, D - 1), Mathf.Clamp(Mathf.RoundToInt((p.x - X0) / cell), 0, W - 1)], way = 1 - Soft(0, 1.2f, off), beside = 1 - Soft(6, 13, off + (Noise(p, 5, 23) - 0.5f) * 8);
                // Within the hollow everything is laid anew; on the way down only the path and a few steps to either side: bare, the humps there were as smooth as wet clay.
                float here = data.GetSteepness(u, v), hollow = 1 - Soft(70, 88, out_ + (Noise(p, 9, 21) - 0.5f) * 14), round = 16 * (1 - Soft(10, 17, (p - Camp).magnitude)), wall = Soft(38 + round, 48 + round, steep), mine = Mathf.Max(hollow, way, beside);
                var now = new float[layers];
                float left = 1;
                float Take(float amount) { float t = left * Mathf.Clamp01(amount); left -= t; return t; }
                float old = Take(Soft(52, 44, here) * Soft(0.35f, 0.6f, Tongue(p) + (Noise(p, 5, 91) - 0.5f) * 0.9f + (Noise(p, 2.1f, 95) - 0.5f) * 0.6f) * Soft(0.4f, 2, out_) * hollow * (1 - way) * Mathf.Clamp01(0.35f + 1.15f * Noise(p, 3.3f, 99) - 0.12f * Mathf.Abs(Mathf.Sin(p.x * 0.9f + p.y * 0.35f))));
                float bare = Take(wall * (1 - way * Soft(38, 30, here))); // the path keeps its gravel where a wall touches it, but none hangs on the wall
                float snow = Take(hollow > way ? (Noise(p, 7, 33) - 0.75f + Soft(L + 14, L + 60, y) * 0.55f) / 0.2f * Soft(L + 7, L + 14, y) : Soft(880, 1060, y) * (0.75f - Noise(p, 3.1f, 5) * 0.5f - 0.5f * way));
                float gravel = Take(Mathf.Max(way * 0.35f, 1 - Soft(2, 11, out_ + (Noise(p, 4, 44) - 0.5f) * 4)) * (0.65f + 0.5f * Noise(p, 6, 51)));
                float grass = Take((Noise(p, 7, 61) * 0.6f + Noise(p, 2.6f, 71) * 0.4f - 0.4f) / 0.3f * Soft(34, 22, steep) * (1 - way) * 0.6f * hollow * Soft(16, 9, out_));
                // What is not too steep lies under stone that the frost has broken.
                float broken = 0.92f * Soft(38 + Mathf.Max(round, 6 * beside), 30 + Mathf.Max(round, 5 * beside), here) * (1 - 0.75f * way * Soft(0.3f, 0.6f, Noise(p, 5, 37))); // the bench of the path is bare rock in places: under stones from edge to edge it looked paved
                float strata = Mathf.Max(way, Soft(0.2f, 0.8f, Mathf.PerlinNoise((p.x - Land.North.x) / 37 + 60, y / 14 + (p.y - Land.North.y) / 60 + 60) * 0.7f + Noise(p, 6, 81) * 0.3f)); // beds, not stripes down the wall. The path lies on the sharper of the two scans
                (now[Snow], now[Pebble], now[Grass]) = (snow + old, gravel + left * broken, grass);
                now[Litter] = 0;
                (now[Rock], now[Cliff]) = ((bare + left * (1 - broken)) * (1 - strata), (bare + left * (1 - broken)) * strata);
                for (int l = 0; l < layers; l++) paint[j, i, l] = Mathf.Lerp(paint[j, i, l], now[l], mine);
            }
        data.SetAlphamaps(x0, z0, paint);
    }

    /// Takes away the outcrops and stones of the climb that would stand in the path.
    static void Open(Vector3[] steps)
    {
        Physics.SyncTransforms();
        var gone = new HashSet<GameObject>();
        foreach (var s in steps)
            foreach (var c in Physics.OverlapSphere(On(new Vector2(s.x, s.z), 1), 1.5f))
                if (c is not TerrainCollider && c.name.StartsWith("rock_")) gone.Add(c.gameObject);
        foreach (Transform t in GameObject.Find("North wall").transform)
            if (t.name.StartsWith("Outcrop") && t.GetComponentsInChildren<MeshRenderer>().Any(r => steps.Any(s => r.bounds.SqrDistance(s + Vector3.up) < 1))) gone.Add(t.gameObject);
        foreach (var g in gone) if (g) Object.DestroyImmediate(g);
        var crags = Object.FindAnyObjectByType<Crags>();
        crags.faces = crags.faces.Where(f => f).ToArray();
        Debug.Log($"TARN cleared {gone.Count} stones from the path");
    }

    // ---------------------------------------------------------------- the water

    static WaterSurface Water(Transform root)
    {
        // Follows the waterline a little way into the bank, so that nothing of it hangs out over the valley.
        const int turns = 72, rings = 22;
        var points = new List<Vector3> { Vector3.zero };
        var tris = new List<int>();
        for (int a = 0; a < turns; a++)
        {
            float angle = a * Mathf.PI * 2 / turns, far = 10;
            var way = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            while (Tarn.Out(Tarn.Centre + way * far) < 1.6f) far += 0.1f;
            for (int r = 1; r <= rings; r++) points.Add(new Vector3(way.x, 0, way.y) * (far * r / rings));
            int here = 1 + a * rings, next = 1 + (a + 1) % turns * rings;
            tris.AddRange(new[] { 0, here, next });
            for (int r = 0; r < rings - 1; r++) tris.AddRange(new[] { here + r, here + r + 1, next + r + 1, here + r, next + r + 1, next + r });
        }
        var mesh = new Mesh { name = "Tarn water", vertices = points.ToArray(), triangles = tris.ToArray(), uv = points.Select(p => new Vector2(p.x, p.z)).ToArray() };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(2 * Tarn.Reach, 2, 2 * Tarn.Reach));
        AssetDatabase.CreateAsset(mesh, World + "TarnWater.asset");

        var at = new Vector3(Tarn.Centre.x, L, Tarn.Centre.y);
        var sheet = new GameObject("Tarn sheet", typeof(MeshFilter), typeof(MeshRenderer));
        sheet.transform.SetParent(root, false);
        sheet.transform.position = at;
        sheet.GetComponent<MeshFilter>().sharedMesh = mesh;
        var shape = sheet.GetComponent<MeshRenderer>();
        shape.enabled = false; // only its shape is wanted

        var water = new GameObject("Tarn water").AddComponent<WaterSurface>();
        water.transform.SetParent(root, false);
        water.transform.position = at;
        water.transform.localScale = new Vector3(2 * Tarn.Reach, 1, 2 * Tarn.Reach); // for Mirror, which asks how far it reaches
        water.surfaceType = WaterSurfaceType.Pool;
        water.geometryType = WaterGeometryType.Custom;
        water.meshRenderers = new List<MeshRenderer> { shape };
        water.scriptInteractions = true;
        water.ripplesWindSpeed = 1.6f;
        water.ripplesChaos = 1;
        // Meltwater: one sees the stones far down, and then blue.
        water.refractionColor = new Color(0.2f, 0.56f, 0.6f).linear;
        water.scatteringColor = new Color(0.01f, 0.11f, 0.15f).linear;
        water.maxRefractionDistance = 0.5f;
        water.absorptionDistance = 8;
        water.caustics = false;
        // Rings, as on the lake.
        water.deformation = true;
        water.deformationRes = WaterSurface.WaterDecalRegionResolution.Resolution512;
        water.decalRegionSize = new Vector2(60, 60);
        water.enabled = false; // Tarn switches it on
        return water;
    }

    // ---------------------------------------------------------------- what lies about

    /// Where the cairns stand: each is seen from the one before it, and from as many of the steps between as can be, before the sky, the far valley or snow. Before gravel and rock of its own colour nobody found the next one.
    static List<Vector2> Marks(List<Vector2> flat)
    {
        const float Each = 4; // what one more cairn costs, in metres walked without seeing the next
        var shut = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => !c.enabled).ToArray(); // solid only under a climber's hand, but seen by everyone
        foreach (var c in shut) c.enabled = true;
        Physics.SyncTransforms();
        var data = ground.terrainData;
        var paint = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
        var run = new float[flat.Count];
        for (int i = 1; i < run.Length; i++) run[i] = run[i - 1] + (flat[i] - flat[i - 1]).magnitude;
        // How well a thing shows before what lies behind it, 0 to 1.
        float Behind(Vector3 eye, Vector3 top)
        {
            var way = (top - eye).normalized;
            if (!Physics.Raycast(top + way * 0.8f, way, out var hit, 1500, ~0, QueryTriggerInteraction.Ignore)) return 1;
            float far = 0.8f * Soft(60, 500, hit.distance);
            if (hit.collider is not TerrainCollider) return far;
            float share = paint[Mathf.Clamp((int)((hit.point.z / Landscape.Size + 0.5f) * paint.GetLength(0)), 0, paint.GetLength(0) - 1), Mathf.Clamp((int)((hit.point.x / Landscape.Size + 0.5f) * paint.GetLength(1)), 0, paint.GetLength(1) - 1), Snow];
            return Mathf.Max(far, 0.9f * Soft(0.4f, 0.7f, share) * Soft(0.6f, 0.75f, hit.normal.y));
        }
        // From a step of the way: 0 hidden, 1 at its best.
        float Shows(int from, Vector2 c)
        {
            var eye = On(flat[from], 1.65f);
            if (Physics.Linecast(eye, On(c, 0.7f), ~0, QueryTriggerInteraction.Ignore)) return 0;
            float aside = Vector2.Angle(flat[Mathf.Min(from + 5, flat.Count - 1)] - flat[from], c - flat[from]);
            return (0.25f + 0.75f * (0.4f * Behind(eye, On(c, 1)) + 0.6f * Behind(eye, On(c, 1.9f)))) * Mathf.Lerp(1, 0.4f, Soft(20, 45, aside));
        }
        var spots = new List<(int at, Vector2 c)> { (2, flat[2] + Vector2.Perpendicular((flat[3] - flat[1]).normalized) * 1.5f) }; // where it leaves the climb
        for (int i = 4; i < flat.Count - 4; i++)
            foreach (float off in new[] { -3, -2.2f, -1.5f, 1.5f, 2.2f, 3 })
            {
                var c = flat[i] + Vector2.Perpendicular((flat[i + 1] - flat[i - 1]).normalized) * off;
                if (Mathf.Abs(Y(c.x, c.y) - Y(flat[i].x, flat[i].y)) < 0.9f && Steep(c) < 38 && Tarn.Out(c) > 1 && (c - Camp).magnitude > 6 && flat.All(p => (p - c).magnitude > 1.45f)
                    && !Physics.OverlapSphere(On(c, 0.8f), 0.7f).Any(h => h is not TerrainCollider)) spots.Add((i, c));
            }
        var (cost, before) = (new float[spots.Count], new int[spots.Count]);
        for (int k = 1; k < spots.Count; k++)
        {
            cost[k] = float.MaxValue;
            var seen = new Dictionary<int, float>();
            for (int j = k - 1; j >= 0 && run[spots[k].at] - run[spots[j].at] < 40; j--)
            {
                float gap = run[spots[k].at] - run[spots[j].at];
                if (gap < 7 || cost[j] == float.MaxValue) continue;
                float sum = Each + 4 * Mathf.Max(0, gap - 17); // the rag is no larger than a hand from there, and by lamp one sees 20 m
                for (int n = spots[j].at; n < spots[k].at && run[spots[k].at] - run[n] > 5; n++)
                {
                    if (!seen.TryGetValue(n, out float shows)) seen[n] = shows = Shows(n, spots[k].c);
                    sum += (1 - shows) * (run[n + 1] - run[n]) + (n == spots[j].at ? 12 * (1 - shows) : 0); // one stops at a cairn and looks for the next
                }
                if (cost[j] + sum < cost[k]) (cost[k], before[k]) = (cost[j] + sum, j);
            }
        }
        int last = Enumerable.Range(1, spots.Count - 1).Where(k => run[^1] - run[spots[k].at] < 22 && cost[k] < float.MaxValue).OrderBy(k => cost[k]).First();
        var way_ = new List<int> { last };
        while (way_[0] != 0) way_.Insert(0, before[way_[0]]);
        var log = new System.Text.StringBuilder();
        for (int n = 1; n < way_.Count; n++)
        {
            var (at, c) = (spots[way_[n - 1]].at, spots[way_[n]].c);
            Vector3 to = On(c, 1) - On(flat[at], 1.65f);
            log.Append(System.FormattableString.Invariant($"\nMARK {n} {flat[at].x:0.0} {flat[at].y:0.0} heading {Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg:0} pitch {-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg:0} far {to.magnitude:0} shows {Shows(at, c):0.00} at {run[at]:0} m"));
        }
        Debug.Log($"TARN {way_.Count} cairns, {Enumerable.Range(1, way_.Count - 1).Count(n => Shows(spots[way_[n - 1]].at, spots[way_[n]].c) == 0)} not seen from the one before{log}");
        foreach (var c in shut) c.enabled = false;
        return way_.Select(k => spots[k].c).ToList();
    }

    /// What feet and frost pushed off the path lies loose along both its sides, thickest at the rim: painted stones alone were a paved yard, and the way in it was not seen.
    static void Chips(Transform root, List<Vector2> way)
    {
        var shapes = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>($"{Places}chip_{i}.fbx").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).ToArray()).ToArray();
        var skin = AssetDatabase.LoadAssetAtPath<Material>(World + "waymark.mat");
        var dice = new System.Random(56); // its own, or all that is laid later would move with their number
        float Any(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        var data = ground.terrainData;
        var put = new List<(int piece, int kind, Matrix4x4 at)>();
        float gone = 0;
        for (int i = 1; i < way.Count; i++)
        {
            Vector2 along = way[i] - way[i - 1];
            for (int k = 0, many = Mathf.RoundToInt(along.magnitude * 9); k < many; k++)
            {
                float off = 0.5f + 3.4f * Mathf.Pow(Any(0, 1), 1.7f), size = 0.07f + 0.27f * Mathf.Pow(Any(0, 1), 2) * Mathf.Clamp01(off - 0.4f); // they are not solid: beside one's feet only small ones
                var p = way[i - 1] + along * Any(0, 1) + new Vector2(along.y, -along.x).normalized * (dice.Next(2) == 0 ? off : -off);
                var up = data.GetInterpolatedNormal((p.x - ground.transform.position.x) / data.size.x, (p.y - ground.transform.position.z) / data.size.z);
                var turn = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(Any(-14, 14), Any(0, 360), Any(-14, 14));
                if (Tarn.Out(p) < 1 || up.y < 0.72f || way.Any(w => (w - p).magnitude < 0.45f)) continue;
                put.Add(((int)(gone / 24), dice.Next(4), Matrix4x4.TRS(On(p, 0.18f * size), turn, Vector3.one * size)));
            }
            gone += along.magnitude;
        }
        foreach (var piece in put.GroupBy(s => s.piece))
        {
            var part = new GameObject("Chips").transform;
            part.SetParent(root, false);
            Renderer[] Look(int level)
            {
                var mesh = new Mesh { name = $"tarn_chips_{piece.Key}_{level}" };
                mesh.CombineMeshes(piece.Select(s => new CombineInstance { mesh = shapes[s.kind][level].sharedMesh, transform = s.at * shapes[s.kind][level].transform.localToWorldMatrix }).ToArray());
                AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
                return new[] { StreamBuilder.Put(part, "chips", mesh, skin, level == 0) };
            }
            StreamBuilder.Levels(part, (0.9f, Look(0)), (0.35f, Look(1)), (0.1f, Look(2)));
        }
        Debug.Log($"TARN {put.Count} chips");
    }

    static GameObject Stone(Transform root, Vector2 at, float size, float sink, int kind = -1)
    {
        // The scans are three metres long: four times as large they were lumps of clay. And nothing large lies by the path: it hid the way on.
        size = Mathf.Min(size, 1.5f, 0.12f + 0.12f * line.Min(p => (p - at).magnitude));
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{World}rock_{(kind < 0 ? rng.Next(13) : kind)}_look.prefab"), root);
        var data = ground.terrainData;
        var up = data.GetInterpolatedNormal((at.x - ground.transform.position.x) / data.size.x, (at.y - ground.transform.position.z) / data.size.z);
        go.transform.SetPositionAndRotation(On(at, -sink * size), Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 0.6f) * Quaternion.Euler(0, R(0, 360), 0));
        go.transform.localScale = Vector3.one * size;
        // The forest's stones are pale with lichen. Up here they are of the mountain's own rock.
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = Local(r.sharedMaterial);
        return go;
    }

    static Material Local(Material stone) => Of(stone, "tarn_", new Color(0.59f, 0.555f, 0.51f)); // the walls and the ground up here are brown: grey-green and twice as bright they had been carried there from somewhere else

    /// The forest's stone in the colour of the rock of a place.
    internal static Material Of(Material stone, string place, Color colour)
    {
        if (stone.name.StartsWith(place)) return stone;
        string path = World + place + stone.name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(stone), path);
        m.CopyPropertiesFromMaterial(stone);
        m.SetColor("_BaseColor", colour);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static float Steep(Vector2 p) => ground.terrainData.GetSteepness((p.x + Landscape.Size / 2) / Landscape.Size, (p.y + Landscape.Size / 2) / Landscape.Size);

    static void Stones(Transform root, Vector3[] steps, List<TarnRock.Slab> slabs)
    {
        var ledges = WallBuilder.Ways.SelectMany(w => w.Zip(w.Skip(1), (a, b) => (a: new Vector2(a.x, a.z), b: new Vector2(b.x, b.z)))).Where(s => s.a.x < Land.North.x - 60).ToArray();
        bool Ledge(Vector2 p, float room) => ledges.Any(s => (p - Vector2.Lerp(s.a, s.b, Mathf.Clamp01(Vector2.Dot(p - s.a, s.b - s.a) / Mathf.Max(0.01f, (s.b - s.a).sqrMagnitude)))).magnitude < 2 + room);
        // On the brink of a drop, half of it over nothing, a large one hung there as if glued on: the ground under it may not bend away.
        bool Brink(Vector2 p, float size) => size > 1.2f && Steep(p) > GroundBuilder.StonesUpTo || size > 0.5f && Enumerable.Range(0, 4).Any(i => { var d = new Vector2(Mathf.Sin(i * Mathf.PI / 4), Mathf.Cos(i * Mathf.PI / 4)) * (1.2f * size); return Y(p.x, p.y) - (Y(p.x + d.x, p.y + d.y) + Y(p.x - d.x, p.y - d.y)) / 2 > 0.35f * size; })
            || size > 0.5f && Enumerable.Range(0, 8).Any(i => Y(p.x, p.y) - Y(p.x + Mathf.Sin(i * Mathf.PI / 4) * 1.4f * size, p.y + Mathf.Cos(i * Mathf.PI / 4) * 1.4f * size) > (size > 1.2f ? 0.75f : 1.05f) * size); // nor drop from under one end of it: the models are three metres long
        bool Open(Vector2 p, float room) => !Brink(p, room) && (p - Camp).magnitude > 5 + room && steps.All(s => (new Vector2(s.x, s.z) - p).magnitude > Half + 0.6f + room) && !Ledge(p, room);
        bool Beach(Vector2 p) => Vector2.Dot((p - Tarn.Centre).normalized, ToCamp) > 0.86f;
        // Blocks from the headwall crowd the mountain's side; small ones line the rest. The gravel by the camp stays free for feet and float.
        int put = 0;
        for (int i = 0; i < 1500 && put < 190; i++)
        {
            float a = R(0, Mathf.PI * 2), far = R(20, 62);
            var p = Tarn.Centre + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * far;
            float out_ = Tarn.Out(p), size = 0.22f + Mathf.Pow(R(0, 1), 3) * (p.y > Tarn.Centre.y ? 4.2f : 1.5f);
            if (out_ < -3.5f || out_ > 15 || !Open(p, size) || Tongue(p) > 0.2f && out_ > 0 || Beach(p) && (out_ < 2 || size > 0.5f) || Steep(p) > (out_ < 3 ? 44 : GroundBuilder.StonesUpTo)) continue;
            Stone(root, p, size, 0.2f + Steep(p) / 200);
            put++;
        }
        // Seen through the clear water where the gravel ends: fish lie beside them.
        for (int i = 0, sunk = 0; i < 300 && sunk < 14; i++)
        {
            var p = Tarn.Centre + new Vector2(R(-34, 38), R(-24, 22));
            if (Tarn.Out(p) is > -5 or < -13) continue;
            Stone(root, p, R(0.6f, 1.7f), 0.25f);
            sunk++;
        }
        // Broken stone round the camp, where the level ground ends.
        for (int i = 0, lies = 0; i < 300 && lies < 34; i++)
        {
            var p = Camp + new Vector2(R(-10, 10), R(-10, 10));
            if ((p - Camp).magnitude < 4.6f || Tarn.Out(p) < 4 || steps.Any(s => (new Vector2(s.x, s.z) - p).magnitude < Half + 0.5f) || Steep(p) > 55) continue;
            Stone(root, p, R(0.12f, 0.35f) + Mathf.Pow(R(0, 1), 4) * 0.7f, 0.25f);
            lies++;
        }
        // Stones that came down on the snow.
        for (int i = 0, down = 0; i < 400 && down < 26; i++)
        {
            var p = Tarn.Centre + new Vector2(R(2, 34), R(18, 75));
            if (Tongue(p) < 0.45f || Tarn.Out(p) < 1 || Steep(p) > 48) continue;
            Stone(root, p, R(0.12f, 0.3f) + Mathf.Pow(R(0, 1), 5) * 0.9f, 0.3f);
            down++;
        }
        // The cliffs themselves, blocks that fell from them, and smaller broken rock wherever the ground between stands steep, also beside the path.
        var faces = slabs.Select(s => WallBuilder.Shell(s.like.name, root, s.foot, s.Turn, s.size)).ToArray();
        bool Astray(MeshCollider face)
        {
            var whole = face.GetComponentInParent<LODGroup>().transform;
            string name = whole.name.Split(' ')[1];
            return Hangs(name, whole.position, whole.rotation, whole.localScale.x / Shape(name).scale, steps, p => Y(p.x, p.y));
        }
        var stray = faces.Select(Astray).ToArray();
        foreach (var (face, gone) in faces.Zip(stray, (f, g) => (f, g))) if (gone) Object.DestroyImmediate(face.GetComponentInParent<LODGroup>().gameObject);
        (faces, slabs) = (faces.Where((_, i) => !stray[i]).ToArray(), slabs.Where((_, i) => !stray[i]).ToList());
        Debug.Log($"TARN {stray.Count(g => g)} faces hung free, {faces.Length} left, {slabs.Count(s => s.foot.x is > 150 and < 230 && s.foot.z is > 1430 and < 1482)} on the head over the cove");
        var rocks = faces.Where((_, i) => !slabs[i].soft).ToList();
        int fallen = 0;
        foreach (var s in slabs)
            for (int k = 0; k < 4; k++)
            {
                var q = s.foot + s.Right * R(-0.5f, 0.5f) * s.Wide + s.into * (k == 3 ? s.Depth + R(1.5f, 4) : R(-5, -0.8f));
                var p = new Vector2(q.x, q.z);
                float size = 0.35f + Mathf.Pow(R(0, 1), 2.5f) * 2.4f;
                if (Fixed(steps, p)) size = Mathf.Min(size, 0.25f * Vector3.Dot(s.foot - q, s.into)); // the large ones rolled furthest; k = 3 lies above the wall: none
                if (!Open(p, size) || Tongue(p) > 0.3f || Steep(p) > 46 || size <= 0) continue;
                Stone(root, p, size, 0.25f);
                fallen++;
            }
        var spots = new List<(Vector3, float)>();
        foreach (var s in steps.Where((_, i) => i % 6 == 1))
            for (int side = -1; side <= 1; side += 2) spots.Add((s + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * R(4.5f, 9), 3));
        for (int i = 0; i < 60; i++)
        {
            float a = R(0, Mathf.PI * 2), far = R(26, 95);
            spots.Add((new Vector3(Tarn.Centre.x + Mathf.Sin(a) * far, 0, Tarn.Centre.y + Mathf.Cos(a) * far), 4));
        }
        bool Off(Vector3 q, TarnRock.Slab s) { var d = q - s.foot; return Mathf.Abs(Vector3.Dot(d, s.Right)) > s.Wide * 0.4f || Vector3.Dot(d, s.into) < -1 || Vector3.Dot(d, s.into) > s.Depth; }
        var outcrops = WallBuilder.Outcrops(root, spots, q =>
        {
            var p = new Vector2(q.x, q.z);
            return Tarn.Out(p) > 2 && Tongue(p) < 0.3f && !Fixed(steps, p) && steps.All(s => (new Vector2(s.x, s.z) - p).magnitude > Half + 5 || Mathf.Abs(s.y + 1 - q.y) > 5) && (p - Camp).magnitude > 8 && slabs.All(s => Off(q, s));
        }).ToLookup(Astray);
        foreach (var o in outcrops[true]) Object.DestroyImmediate(o.GetComponentInParent<LODGroup>().gameObject);
        rocks.AddRange(outcrops[false]);
        Debug.Log($"TARN {slabs.Count} cliffs, {rocks.Count - slabs.Count(s => !s.soft)} outcrops, {fallen} fallen blocks");
        var crags = Object.FindAnyObjectByType<Crags>();
        crags.faces = crags.faces.Concat(rocks).ToArray();
        // Dwarfed pines in the lee of the blocks, no taller than a man.
        int trees = 0;
        for (int i = 0; i < 400 && trees < 7; i++)
        {
            var p = Camp + new Vector2(R(-32, 12), R(-14, 22));
            if (Tarn.Out(p) < 3 || Tarn.Out(p) > 14 || !Open(p, 1) || Steep(p) > 28) continue;
            var tree = BoatBuilder.Model(Places + "bent_tree.fbx", root, n => World + (n == "twig" ? "bent_twig.mat" : "bent_bark.mat"));
            float size = R(0.11f, 0.2f);
            tree.transform.SetPositionAndRotation(On(p, -0.12f), Quaternion.Euler(0, 180 - Wind.Heading + R(-25, 25), 0));
            tree.transform.localScale = new Vector3(size * 1.5f, size * R(0.4f, 0.6f), size * 1.5f * (trees % 2 == 0 ? 1 : -1));
            BoatBuilder.Lods(tree, 0.3f, 0.12f, 0.008f);
            trees++;
        }
        // What the frost broke out lies half sunk in the humps beside the path: bare, they were as smooth as dough.
        int strewn = 0;
        foreach (var s in steps)
            for (int i = 0; i < 5; i++)
            {
                float a = R(0, Mathf.PI * 2), far = R(2.6f, 9), size = 0.18f + Mathf.Pow(R(0, 1), 3) * 1.5f;
                var p = new Vector2(s.x + Mathf.Sin(a) * far, s.z + Mathf.Cos(a) * far);
                if (R(0, 1) > 120f / steps.Length || !Open(p, size) || Tarn.Out(p) < 2 || Tongue(p) > 0.3f || Steep(p) > 50 || Mathf.Abs(Y(p.x, p.y) - s.y) > 4) continue;
                Stone(root, p, size, 0.3f + Steep(p) / 200);
                strewn++;
            }
        // And along the lip of every drop beside it: the height map's cells cut it off against the valley with a ruler, bare and smooth. Half a metre to a metre long: smaller ones were not seen from ten paces.
        int lip = 0;
        for (int i = 2; i < 2 * steps.Length - 4; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                float keeps = R(0, 1), size = 0.15f + Mathf.Pow(R(0, 1), 2) * 0.27f, turn = R(-0.3f, 0.3f);
                Vector3 at = Vector3.Lerp(steps[i / 2], steps[i / 2 + 1], i % 2 / 2f), along = steps[i / 2 + 1] - steps[i / 2];
                Vector2 from = new(at.x, at.z), way = new Vector2(along.z, -along.x).normalized * side;
                if (keeps > 0.3f || along.sqrMagnitude < 0.01f) continue;
                float m = Half + 0.7f;
                while (m < 7 && Y(from.x + way.x * m, from.y + way.y * m) - Y(from.x + way.x * (m + 0.8f), from.y + way.y * (m + 0.8f)) < 0.8f) m += 0.25f;
                var p = from + way * (m + turn);
                if (m >= 7 || Tarn.Out(p) < 2 || (p - Camp).magnitude < 6 || steps.Any(s => (new Vector2(s.x, s.z) - p).magnitude < Half + 0.3f + size) || Ledge(p, size)) continue;
                Stone(root, p, size, 0.2f);
                lip++;
            }
        Debug.Log($"TARN {put} stones, {strewn} beside the path of {steps.Length} steps, {lip} along the lip, {trees} pines, {Edges(root, steps)} blocks in straight edges");
    }

    /// Where the mountain is cut, rock ended against the sky and the far valley in lines by the ruler: wherever one sees that from the path, broken blocks lie on the ledge behind the edge.
    static int Edges(Transform root, Vector3[] steps)
    {
        var faces = Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Where(c => !c.enabled).ToArray(); // the walls are solid only under a climber's hand, but seen by everyone
        foreach (var f in faces) f.enabled = true;
        Physics.SyncTransforms();
        const int Wide = 480, High = 64; // 0.75 degrees round, 1 degree up, from 18 below the eye
        var rims = new List<(Vector3 at, Vector3 way, float far)>();
        for (int n = 10; n < steps.Length; n += 12)
        {
            var eye = steps[n] + Vector3.up * 1.65f;
            var far = new float[Wide, High];
            Vector3 Way(int a, int e) => Quaternion.Euler(18 - e, a * 0.75f, 0) * Vector3.forward;
            for (int a = 0; a < Wide; a++) for (int e = 0; e < High; e++) far[a, e] = Physics.Raycast(eye, Way(a, e), out var hit, 400, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 400;
            bool Rim(int a, int e, int aside, int up) => far[a, e] is > 6 and < 110 && far[(a + aside + Wide) % Wide, e + up] > far[a, e] * 2.5f;
            void Run(int count, int least, System.Func<int, bool> rim, System.Func<int, (int, int)> cell)
            {
                for (int i = 0, run = 0; i <= count; i++)
                {
                    if (i < count && rim(i)) { run++; continue; }
                    if (run >= least) for (int k = i - run; k < i; k++) { var (a, e) = cell(k); rims.Add((eye + Way(a, e) * far[a, e], Vector3.ProjectOnPlane(Way(a, e), Vector3.up).normalized, far[a, e])); }
                    run = 0;
                }
            }
            for (int a = 0; a < Wide; a++) foreach (int aside in new[] { -1, 1 }) Run(High, 7, e => Rim(a, e, aside, 0), e => (a, e));
            for (int e = 0; e < High - 1; e++) Run(Wide, 8, a => Rim(a, e, 0, 1), a => (a, e));
        }
        var put = new List<(Vector3 at, float size)>();
        foreach (var (edge, way, far) in rims.OrderBy(_ => rng.Next()))
        {
            if (put.Count == 140) break;
            float size = R(0.9f, 2.4f) * Mathf.Clamp(far / 30, 0.5f, 1.8f);
            if (!Physics.Raycast(edge + way * size * 0.5f + Vector3.up * size, Vector3.down, out var ledge, 2 * size, ~0, QueryTriggerInteraction.Ignore) || ledge.normal.y < 0.6f) continue; // in an upright edge it hung on the wall like a snail
            var at = ledge.point;
            // It lies with its whole foot on the ledge, moved in from a corner: half over the drop it was a block glued to the wall, on a narrow top the hat of a mushroom.
            bool Rests(Vector3 p) => Physics.Raycast(p + Vector3.up * size, Vector3.down, out var under, 2 * size, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(under.point.y - p.y) < 0.6f * size;
            var side = Vector3.Cross(Vector3.up, way) * (0.5f * size);
            if (Rests(at + side) != Rests(at - side)) at += Rests(at + side) ? side : -side;
            if (Physics.Raycast(at + Vector3.up * size, Vector3.down, out var rest, 2 * size, ~0, QueryTriggerInteraction.Ignore)) at = rest.point;
            if (!Rests(at) || !Rests(at + side * 2.2f) || !Rests(at - side * 2.2f) || !Rests(at + way * (0.6f * size))) continue;
            if (Fixed(steps, new Vector2(at.x, at.z)) || put.Any(o => (o.at - at).magnitude < 0.8f * (o.size + size)) || steps.Any(q => new Vector2(q.x - at.x, q.z - at.z).magnitude < Half + 0.8f + size && at.y - q.y is > -3 and < 7) || (new Vector2(at.x, at.z) - Camp).magnitude < 9) continue;
            var stone = Stone(root, new Vector2(at.x, at.z), size, 0);
            stone.transform.SetPositionAndRotation(at + Vector3.down * size * 0.15f, Quaternion.Euler(R(-35, 35), R(0, 360), R(-35, 35)));
            stone.transform.localScale = new Vector3(1, R(0.9f, 1.6f), 1) * size;
            put.Add((at, size));
        }
        foreach (var f in faces) f.enabled = false;
        return put.Count;
    }

    /// A fire ring, a bag behind a low wall, a stone to sit on before the water, and a sheet under a pebble.
    static Transform Rest(Transform root, GameObject player)
    {
        float yaw = Mathf.Atan2(-ToCamp.x, -ToCamp.y) * Mathf.Rad2Deg;
        var turn = Quaternion.Euler(0, yaw, 0);
        var camp = On(Camp);
        var bag = WallBuilder.Bivouac(root, camp, yaw);
        var beds = Object.FindAnyObjectByType<Bivouacs>();
        beds.bags = beds.bags.Append(bag).ToArray();

        var ring = BoatBuilder.Model(Places + "firering.fbx", root, n => World + n + ".mat");
        ring.name = "Tarn ring";
        var before = camp + turn * new Vector3(1.6f, 0, 1.5f);
        var hearth = new Vector2(before.x, before.z);
        ring.transform.SetPositionAndRotation(On(hearth, 0.01f), PlacesBuilder.Lie(ground, hearth) * Quaternion.Euler(0, 250, 0));
        BoatBuilder.Lods(ring, 0.3f, 0.1f, 0.02f);

        var beside = camp + turn * new Vector3(2.3f, 0, -0.9f);
        var stand = new Vector2(beside.x, beside.z);
        var stone = Stone(root, stand, 0.5f, 0, 9);
        Physics.SyncTransforms();
        Vector3 Top(Vector2 p) => stone.GetComponent<Collider>().Raycast(new Ray(On(p, 3), Vector3.down), out var on, 5) ? on.point : On(p);
        var skin = Forest.Surface("tarn_note", "tarn_note_d.jpg", null, false, Places, "HDRP/Lit");
        skin.SetFloat("_Smoothness", 0.12f);
        skin.SetFloat("_DoubleSidedEnable", 1);
        skin.SetTexture("_EmissiveColorMap", skin.GetTexture("_BaseColorMap"));
        skin.SetFloat("_EmissiveExposureWeight", 0);
        HDMaterial.ValidateMaterial(skin);
        skin.EnableKeyword("_EMISSIVE_COLOR_MAP");
        var page = BoatBuilder.Model(Places + "page.fbx", root, _ => World + "tarn_note.mat");
        page.name = "Tarn note";
        float high = 0;
        for (int i = 0; i < 25; i++) high = Mathf.Max(high, Top(stand + new Vector2(i % 5 - 2, i / 5 - 2) * 0.045f).y + 0.008f);
        page.transform.SetPositionAndRotation(new Vector3(stand.x, high, stand.y), Quaternion.Euler(0, yaw + 180, 0));
        var pebble = Stone(root, stand, 0.05f, 0, 7);
        pebble.transform.position = new Vector3(stand.x, high + 0.004f, stand.y) + turn * new Vector3(0.03f, 0, 0.07f);
        Object.DestroyImmediate(pebble.GetComponent<Collider>());
        player.AddComponent<IslandNote>().sheet = page.GetComponentInChildren<Renderer>();
        return ring.transform;
    }

    // ---------------------------------------------------------------- trying it out

    static bool without;

    /// The world without the tarn, kept in Logs/tarn-base for Again.
    public static void Base()
    {
        without = true;
        WorldBuilder.Build();
        System.IO.Directory.CreateDirectory("Logs/tarn-base");
        foreach (var file in new[] { "Assets/World/Ground.asset", "Assets/World/Ground shape.asset", "Assets/Scenes/Lake.unity" }) System.IO.File.Copy(file, "Logs/tarn-base/" + System.IO.Path.GetFileName(file), true);
        Debug.Log("TARN BASE KEPT");
    }

    /// Only the tarn anew, after the two files of Logs/tarn-base were copied back.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        Place();
    }

    static void Place()
    {
        Add(GameObject.Find("Player"), GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("TARN TRIED");
    }
}
