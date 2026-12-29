using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

/// Where the stream runs, from its spring over the fall and through the plunge pool down to the lake, and the bed it has cut into the ground.
/// Everything is worked out from the table below alone, so the ground, the water, the sounds and the feet agree.
public static class Brook
{
    public struct Node
    {
        public Vector2 at, along;
        public float level, half, deep; // height of the water, half its width, depth in the middle
        public float s, speed, drop;    // metres from the start, m/s, fall per metre
        public float fan;               // 1 on the gravel it has built into the lake, where it has hardly any banks
        public float pace, laid;        // how fast the surface runs in the middle; how far along the pattern of its ripples is there
        public float lift;              // how far the pools of the cascades (Pools) hold the water above `level` there, or below it
        public float step, hole, sills; // metres it falls over stones just below here; how much deeper the last step has dug the bed; 1 where such steps follow each other (Stairs)
    }

    /// The rock wall's foot in the middle of the fall, and which way it looks.
    public static readonly Vector2 Foot = new Vector2(1018, -811) + Land.Stream, Face = new(Mathf.Sin(335 * Mathf.Deg2Rad), Mathf.Cos(335 * Mathf.Deg2Rad)), Right = new(Face.y, -Face.x);
    public const float Floor = Land.Small ? 50 + Land.FallLift : 50, Lip = Floor + 34, LipOut = 2.2f, Landing = 4.8f;
    public const float PoolWide = 10.5f, PoolLong = 8.6f, PoolOut = 9.6f, PoolDeep = 2.7f;
    const float Water = 0.8f, Step = 0.5f; // cubic metres a second; metres between nodes

    static readonly Vector3[] Course = Land.Small ? Short() : Table(
        1010.1f, -794.4f, 50, 1009, -792, 49.98f, 1003.5f, -783.7f, 49.7f, 997.2f, -776, 47.2f, 990.2f, -768.9f, 42.2f, 983.3f, -761.6f, 37.5f, 976.6f, -754.2f, 33.6f, 970, -746.7f, 30.2f,
        963.3f, -739.3f, 27.5f, 956.3f, -732.1f, 25.3f, 949.1f, -725.2f, 23.2f, 941.9f, -718.2f, 21.35f, 935, -711, 19.8f, 929, -703, 18.5f, 923.5f, -694.6f, 17.4f, 917.7f, -686.5f, 16.4f,
        910.4f, -679.7f, 15.6f, 901.6f, -674.9f, 14.9f, 892.2f, -671.5f, 14.4f, 883, -667.7f, 13.85f, 874.9f, -662, 13.1f, 868.8f, -654.1f, 12.25f, 864.3f, -645.2f, 11.3f, 859.8f, -636.2f, 10.5f,
        853.9f, -628.2f, 9.9f, 846.1f, -621.9f, 9.3f, 837.4f, -617, 8.7f, 828.9f, -611.7f, 8.05f, 822, -604.5f, 7.4f, 818.3f, -595.3f, 6.85f, 818.2f, -585.4f, 6.4f, 820.2f, -575.6f, 6.05f,
        820.6f, -565.6f, 5.8f, 817.3f, -556.3f, 5.55f, 810.5f, -549, 5.35f, 801.7f, -544.3f, 5.15f, 792.7f, -540, 4.95f, 784.3f, -534.6f, 4.75f, 777.4f, -527.4f, 4.55f, 771.5f, -519.3f, 4.3f,
        765.6f, -511.3f, 3.9f, 758.8f, -504, 3.5f,
        // Over the fan of its own gravel, on the side that faces the camp.
        752.5f, -496, 3.1f, 749, -486, 2.75f, 749.5f, -475.5f, 2.35f, 753.5f, -465.5f, 1.95f, 755.5f, -455, 1.55f, 753, -444.5f, 1.15f, 752.5f, -434, 0.72f, 756, -424.5f, 0.35f, 759.5f, -416, 0.08f, 762, -407, -0.06f);

    /// On the smallest land: out of the pool over a few steps, then in bends past the camp's cove, and over a small fan into the lake. x, z and level on the map itself.
    static Vector3[] Short() => System.Array.ConvertAll(new[]
    {
        (1076.1f, -34.4f, Floor), (1075, -32.1f, 4.98f), (1069.5f, -27, 4.75f), (1062, -25.5f, 3.9f), (1053, -28, 3), (1046, -34, 2.5f), (1043.5f, -42.5f, 2.2f), (1036, -50, 2), (1024.5f, -52, 1.8f),
        (1015, -49, 1.6f), (1006.5f, -43.5f, 1.4f), (998, -40.5f, 1.2f), (988, -42, 1), (979.5f, -46, 0.75f), (971, -47.5f, 0.5f), (963, -44.5f, 0.25f), (958.5f, -41, 0.06f), (955, -38, -0.06f),
    }, p => new Vector3(p.Item1, p.Item3, p.Item2));

    /// The kinds of water below its steps, so that each place wants another way of fishing: a pocket, the slow deep bend, a quick even run, a pool at the wood's edge, a riffle.
    /// Metres from the start, half the width and the depth in the middle and where it is narrow, metres it falls at its lower end; `even`: below 1 it keeps its depth over most of its length.
    static readonly (float from, float to, float half, float deep, float narrow, float run, float even)[] Kinds = !Land.Small ? null : new (float, float, float, float, float, float, float)[]
    {
        (26, 36, 2.2f, 0.7f, 1.6f, 2.5f, 1), (36, 56, 3.4f, 1.15f, 1.9f, 3, 0.5f), (56, 74, 1.6f, 0.55f, 1.5f, 3, 0.35f), (74, 90, 2.8f, 0.85f, 1.6f, 3, 0.7f), (90, 102, 2.2f, 0.4f, 1.6f, 6, 1f),
    };
    /// The nodes in the middle of the deep bend, the run and the last pool of the small land.
    public const int Bend = 92, Quick = 130, Last = 164;

    static Vector3[] Table(params float[] n)
    {
        var t = new Vector3[n.Length / 3];
        for (int i = 0; i < t.Length; i++) t[i] = new Vector3(n[i * 3] + Land.Stream.x, n[i * 3 + 2], n[i * 3 + 1] + Land.Stream.y);
        return t;
    }

    /// Whether a place on the map can belong to the stream at all.
    public static bool Near(Vector2 at) => (at -= Land.Stream) is { x: > 700 and < 1070, y: > -890 and < -395 };

    /// Metres before its end from which the stream runs wide and thin over the fan it has built.
    const float FanLong = Land.Small ? 40 : 92, FanHigh = Land.Small ? 1.05f : 3.05f, FanFalls = Land.Small ? 0.028f : 0.0345f;
    static readonly Vector2 FanTop = Land.Small ? new(988, -42) : new Vector2(752, -497) + Land.Stream, FanWay = (Land.Small ? new Vector2(-33, 4) : new Vector2(10, 90)).normalized;

    /// Below the pool, and above the fall.
    public static readonly Node[] Down = Run(Course, 11), Up = Run(Above(), 5);
    public static Vector2 Mouth => Down[^8].at;
    public static Vector3 Pool => new(Foot.x + Face.x * PoolOut, Floor, Foot.y + Face.y * PoolOut);

    /// From metres right of the fall's middle and out from the wall to the map.
    public static Vector2 Place(float right, float outward) => Foot + Right * right + Face * outward;
    public static Vector2 Local(Vector2 p) => new(Vector2.Dot(p - Foot, Right), Vector2.Dot(p - Foot, Face));

    static Vector3[] Above()
    {
        var run = new[] { (3f, -66f, Lip + 67), (-1, -58, Lip + 56), (-4, -50, Lip + 45.5f), (-3, -42, Lip + 35.5f), (1, -34, Lip + 26), (3, -27, Lip + 17.5f), (2, -20, Lip + 9.5f), (0, -14, Lip + 4), (-0.6f, -9, Lip + 0.8f), (-0.2f, -4, Lip + 0.25f), (0, 0.4f, Lip + 0.08f), (0, LipOut, Lip) };
        return System.Array.ConvertAll(run, r => { var p = Place(r.Item1, r.Item2); return new Vector3(p.x, Land.Small ? Land.Lowered(r.Item3) : r.Item3, p.y); });
    }

    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    /// The same small shapes as on the first land.
    static float Rough(Vector2 at, float wide) => Noise((at.x - Land.Stream.x) / wide, (at.y - Land.Stream.y) / wide);
    static float Noise(float x, float y) => Mathf.PerlinNoise(x + 731.3f, y + 417.9f);

    static Node[] Run(Vector3[] course, int seed)
    {
        // A smooth line through the table, then a node every half metre.
        var line = new List<Vector3>();
        for (int i = 0; i < course.Length - 1; i++)
        {
            Vector3 a = course[Mathf.Max(i - 1, 0)], b = course[i], c = course[i + 1], d = course[Mathf.Min(i + 2, course.Length - 1)];
            for (int k = 0; k < 24; k++)
            {
                float t = k / 24f;
                var p = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
                p.y = Mathf.Lerp(b.y, c.y, t);
                line.Add(p);
            }
        }
        line.Add(course[^1]);
        var nodes = new List<Node>();
        var plain = new List<float>();
        float gone = 0, next = 0;
        for (int i = 1; i < line.Count; i++)
        {
            Vector3 a = line[i - 1], b = line[i];
            float way = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            for (; next <= gone + way; next += Step)
            {
                var p = Vector3.Lerp(a, b, (next - gone) / way);
                nodes.Add(new Node { at = new Vector2(p.x, p.z), s = next });
                plain.Add(p.y);
            }
            gone += way;
        }
        int n = nodes.Count;
        // Below the hollow it swings from side to side (the short one has its bends in the table): straight down the slope one looked up it as up a chute. Only the places move: with a longer course every pool below, and the fish in it, would lie elsewhere.
        if (seed == 11 && !Land.Small)
        {
            var straight = nodes.ToArray();
            for (int i = 1; i < n - 1; i++)
            {
                var k = straight[i];
                var ahead = (straight[i + 1].at - straight[i - 1].at).normalized;
                k.at += new Vector2(ahead.y, -ahead.x) * (3 * Mathf.Sin((k.s - 14) / 30 * 2 * Mathf.PI) * Ease(14, 22, k.s) * Ease(74, 66, k.s));
                nodes[i] = k;
            }
        }
        float Plain(int i) => plain[Mathf.Clamp(i, 0, n - 1)];
        // Steps and pools where it is steep, riffles and pools where it is not.
        var rng = new System.Random(seed);
        float R(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
        var level = new float[n]; var half = new float[n]; var deep = new float[n];
        bool down = seed == 11;
        for (int start = 0; start < n;)
        {
            float grade = (Plain(start) - Plain(start + 16)) / (16 * Step), steep = Mathf.Clamp01(grade / 0.2f);
            float tread = grade > 0.07f ? Mathf.Clamp(R(0.55f, 1.35f) / grade, 2, 9) : R(11, 19), run = Mathf.Min(Mathf.Lerp(7, 0.9f, Mathf.Sqrt(steep)), tread * 0.6f);
            var kind = down && Land.Small ? System.Array.Find(Kinds, k => start * Step >= k.from && start * Step < k.to - 1) : default;
            if (kind.to > 0) (tread, run) = (kind.to - start * Step, kind.run);
            else if (down && Land.Small && start * Step < Kinds[0].from) tread = Mathf.Min(tread, Kinds[0].from - start * Step);
            int end = Mathf.Min(n, start + Mathf.Max(4, Mathf.RoundToInt(tread / Step))), rapid = Mathf.Max(start + 1, end - Mathf.Max(2, Mathf.RoundToInt(run / Step)));
            float top = Mathf.Lerp(Plain(start), Plain((start + end) / 2), start == 0 ? 0 : 0.5f), bottom = end >= n ? Plain(n - 1) : Mathf.Lerp(Plain(end), Plain(end + (end - start) / 2), 0.5f);
            if (start > 0) top = Mathf.Min(top, level[start - 1]);
            bottom = Mathf.Min(bottom, top - 0.01f);
            float wide = R(2.1f, 3) * Mathf.Lerp(1, 0.8f, steep), pool = R(0.5f, 0.85f), narrow = R(1.35f, 1.9f);
            if (kind.to > 0) (wide, pool, narrow) = (kind.half, kind.deep, kind.narrow);
            for (int i = start; i < end; i++)
            {
                float t = (i - start) / (float)(end - start), fall = i < rapid ? 0.08f * (i - start) / (rapid - start) : Mathf.Lerp(0.08f, 1, Ease(rapid, end - 0.5f, i));
                level[i] = Mathf.Lerp(top, bottom, fall);
                float quiet = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * (end - start) / (rapid - start + 1f)));
                if (kind.to > 0) quiet = Mathf.Pow(Mathf.Max(0, quiet), kind.even);
                half[i] = Mathf.Lerp(narrow, wide, quiet);
                deep[i] = Mathf.Lerp(0.2f, pool, quiet);
            }
            start = end;
        }
        for (int i = 0; i < n; i++)
        {
            var k = nodes[i];
            float w = 0, d = 0, sum = 0;
            for (int j = -3; j <= 3; j++) { int q = Mathf.Clamp(i + j, 0, n - 1); w += half[q]; d += deep[q]; sum++; }
            (k.level, k.half, k.deep) = (level[i], w / sum, d / sum);
            if (down)
            {
                // Out of the pool as wide as its sill, and over the gravel of the mouth wide and thin.
                k.half = Mathf.Lerp(2.6f, k.half, Ease(0, 7, k.s));
                k.deep = Mathf.Lerp(0.3f, k.deep, Ease(0, 5, k.s));
                k.fan = Ease(FanLong, FanLong - 18, nodes[^1].s - k.s);
                k.half = Mathf.Lerp(k.half, Mathf.Max(k.half, 3.8f), k.fan);
                k.deep = Mathf.Lerp(k.deep, 0.18f, k.fan * 0.75f);
                float mouth = Ease(nodes[^1].s - 26, nodes[^1].s - 5, k.s);
                k.half = Mathf.Lerp(k.half, 5.5f, mouth);
                k.deep = Mathf.Lerp(k.deep, 0.13f, mouth);
            }
            else
            {
                k.half = Mathf.Lerp(0.5f, k.half, Ease(0, 12, k.s));
                float brink = Ease(nodes[^1].s - 8, nodes[^1].s - 1, k.s);
                k.half = Mathf.Lerp(k.half, 2.3f, brink);
                k.deep = Mathf.Lerp(k.deep, 0.16f, brink);
            }
            k.along = (nodes[Mathf.Min(i + 1, n - 1)].at - nodes[Mathf.Max(i - 1, 0)].at).normalized;
            k.drop = Mathf.Max(0, level[Mathf.Max(i - 1, 0)] - level[Mathf.Min(i + 1, n - 1)]) / (2 * Step);
            k.speed = Mathf.Min(Water / (2 * k.half * k.deep * 0.7f) + k.drop * 2.2f, 4.5f);
            nodes[i] = k;
        }
        for (int i = 0; i < n; i++)
        {
            var k = nodes[i];
            for (int b = -5; b <= 5; b++) k.pace += nodes[Mathf.Clamp(i + b, 0, n - 1)].speed / 11;
            k.pace *= Mathf.Lerp(0.75f, 1, Mathf.InverseLerp(1.2f, 3, k.pace));
            // Summed up from step to step. Multiplying the metres from the spring by a share that changes with the speed pressed the pattern together, the more the further down.
            k.laid = i == 0 ? 0 : nodes[i - 1].laid + Step * (Drawn(nodes[i - 1].pace) + Drawn(k.pace)) / 2;
            nodes[i] = k;
        }
        var made = nodes.ToArray();
        if (down) Stairs(made);
        return made;
    }

    /// No brook runs down an even ramp: stones hold it back in uneven steps, a stride or two apart, and below each it has dug a small hole.
    /// Only the heights change. `deep`, `drop`, speed and drift stay as the ramp had them, and with them where the fish lie and what a riffle sounds like.
    static void Stairs(Node[] run)
    {
        var rng = new System.Random(23);
        float R(float from, float to) => Mathf.Lerp(from, to, (float)rng.NextDouble());
        bool Shallow(int i) => i > 0 && i < run.Length - 1 && run[i].deep < 0.42f && run[i].drop <= 0.04f && run[i].fan < 0.5f && run[i].sills == 0;
        for (int i = 1, next; i < run.Length - 1; i = next)
        {
            next = i + 1;
            if (run[i].drop <= 0.04f || run[i].fan >= 0.5f) continue;
            int a = i - 1, b = i;
            while (b < run.Length - 1 && run[b].drop > 0.04f) b++;
            next = b + 1;
            float fall = run[a].level - run[b].level;
            if (fall < 0.18f || b - a > 16) continue; // longer ones are the cascades below the pool, which have their steps
            int many = Mathf.Clamp(Mathf.RoundToInt(fall / 0.15f), 2, 6);
            // Room for them is taken from the shallow water on either side, never from a pool.
            for (bool more = true; more && b - a < many * 2.6f;)
            {
                more = false;
                if (Shallow(b + 1)) { b++; more = true; }
                if (b - a < many * 2.6f && Shallow(a - 1)) { a--; more = true; }
            }
            next = b + 1;
            many = Mathf.Min(many, (b - a) / 2);
            if (many < 2) continue;
            float top = run[a].level, slope = 0.06f * (top - run[b].level) / (b - a), sum = 0;
            var high = new float[many];
            for (int j = 0; j < many; j++) sum += high[j] = R(0.6f, 1.4f);
            for (int j = 0, last = a - 2; j < many; j++)
            {
                last = Mathf.Clamp(a + Mathf.RoundToInt((j + R(0, 0.6f)) * (b - a) / many), last + 2, b - 1 - 2 * (many - 1 - j));
                run[last].step = high[j] / sum * 0.94f * (top - run[b].level);
                run[last + 1].hole = Mathf.Min(0.14f, 0.04f + 0.6f * run[last].step);
            }
            float level = top;
            for (int j = a; j <= b; j++)
            {
                run[j].sills = 1;
                if (j > a) run[j].level = level = level - slope - run[j - 1].step;
            }
        }
    }

    /// Height of the water between two nodes: over a step it slides down within a foot, elsewhere it runs on evenly.
    public static float Between(in Node a, in Node b, float t) => Mathf.Lerp(a.level, b.level, a.step > 0 ? Ease(0.3f, 0.85f, t) : t);

    /// Where the surface is seen: among the stones of a riffle it runs a little lower than the levels by which its bed and boulders are laid.
    public static float Top(in Node k) => k.level + k.lift - 0.05f * k.sills;

    /// How high the water of Down stands at each node (x) and just after it (y): they differ where a row of boulders holds back a pool. The builder lays them, and Stream hands them over as it does Rocks.
    /// `level` stays what it was: by it the fish lie and bite (Dip).
    public static Vector2[] Pools
    {
        set
        {
            pools = value is { } v && v.Length == Down.Length ? v : null;
            for (int i = 0; i < Down.Length; i++) Down[i].lift = pools == null ? 0 : pools[i].x - Down[i].level;
        }
    }
    static Vector2[] pools;
    public const float Edge = 0.04f; // nodes from the end of a pool to where the next one is measured

    /// Height of Down's water at a place between its nodes, pools and all.
    public static float Stands(float at)
    {
        int a = Mathf.Clamp((int)at, 0, Down.Length - 2);
        float t = at - a;
        if (pools == null || pools[a].x == Down[a].level && pools[a].y == Down[a].level && pools[a + 1].x == Down[a + 1].level) return Between(Down[a], Down[a + 1], t);
        return Mathf.Lerp(pools[a].x == pools[a].y ? pools[a].y : Mathf.Lerp(pools[a].x, pools[a].y, t / Edge), pools[a + 1].x, t);
    }

    /// The edge of a step is never a straight line across: the place along the run whose water stands beside place i, `off` metres to the right of the middle.
    public static float Ragged(Node[] run, float i, float s, float sills, float off)
    {
        int node = Mathf.Min((int)i, run.Length - 2);
        static float Noise(float x, float y) => Mathf.PerlinNoise(x + 213.7f, y + 91.3f);
        float shift = (Noise(off * 0.55f + 3, s * 0.06f) - 0.5f) * 6 + (Noise(off * 1.7f, s * 0.2f + 9) - 0.5f) * 3;
        float steep = Mathf.Clamp01((run[Mathf.Max(0, node - 6)].level - run[Mathf.Min(run.Length - 1, node + 6)].level) / 3);
        return Mathf.Clamp(i + shift * Mathf.Lerp(Mathf.Lerp(1, 0.4f, steep), 0.25f, sills) * Mathf.Clamp01(s / 4) * Mathf.Clamp01((run[^1].s - s) / 4), 0, run.Length - 1.001f);
    }

    // ---- how the surface runs: what is drawn, and what the float and the fly drift with

    /// Quick water draws its ripples out along the stream: how much of the pattern lies on a metre. StreamWater.hlsl has the same line.
    public static float Drawn(float speed) => Mathf.Lerp(1, 0.55f, speed / 1.7f);

    /// Stones in the water: x and z on the map, y their size. Stream hands them over, the builder before it makes the water.
    public static Vector3[] Rocks { set { wakes[0] = Wakes(Down, value); wakes[1] = Wakes(Up, value); } }
    static readonly List<Vector3>[][] wakes = new List<Vector3>[2][];
    const float Patch = 4; // metres of the stream that share a list of stones

    static List<Vector3>[] Wakes(Node[] run, Vector3[] rocks)
    {
        var lists = new List<Vector3>[(int)(run[^1].s / Patch) + 1];
        foreach (var r in rocks)
        {
            Closest(run, new Vector2(r.x, r.z), out var k, out float off);
            if (off > k.half + r.y) continue;
            for (int i = Mathf.Max(0, (int)((k.s - r.y * 2 - 1) / Patch)); i <= Mathf.Min(lists.Length - 1, (int)((k.s + r.y * 5 + 1) / Patch)); i++) (lists[i] ??= new()).Add(r);
        }
        return lists;
    }

    /// Speed of the surface in m/s on a dry day, `off` metres from the middle: slower along the banks, and almost still behind a stone.
    public static float Pace(Node[] run, in Node k, float off, Vector2 at)
    {
        float t = Mathf.Min(1, Mathf.Abs(off) / k.half), still = 0;
        if (wakes[run == Down ? 0 : 1]?[Mathf.Clamp((int)(k.s / Patch), 0, (int)(run[^1].s / Patch))] is { } near)
            foreach (var r in near)
            {
                var away = at - new Vector2(r.x, r.z);
                float after = Vector2.Dot(away, k.along), aside = Mathf.Abs(away.x * k.along.y - away.y * k.along.x), wide = r.y * (1.1f - 0.12f * Mathf.Max(0, after) / r.y);
                still = Mathf.Max(still, Ease(wide, wide * 0.45f, aside) * Ease(-r.y, 0, after) * Ease(r.y * 5, r.y * 1.5f, after));
            }
        return k.pace * Mathf.Lerp(1, 0.35f, t * t * t * t) * (1 - 0.8f * still);
    }

    /// The same in the plunge pool, so many metres from where the fall lands.
    public static float PoolPace(float from) => 1.9f / (1 + from * from / 4);

    /// Where whatever floats at a place is carried, in m/s. Nothing where there is no stream.
    public static Vector3 Drift(Vector3 p)
    {
        var at = new Vector2(p.x, p.z);
        if (!Near(at) || !Wet(p, out _)) return Vector3.zero;
        if (InPool(p))
        {
            var off = at - Place(0, Landing);
            float from = off.magnitude;
            off *= PoolPace(from) / Mathf.Max(from, 0.1f) * Stream.Flow;
            return new Vector3(off.x, 0, off.y);
        }
        var run = Local(at).y < LipOut && p.y > Lip - 2 ? Up : Down;
        Closest(run, at, out var k, out float away);
        return new Vector3(k.along.x, 0, k.along.y) * (Pace(run, k, away, at) * Stream.Flow);
    }

    // ---- the ground

    /// The floor of the hollow under the fall and the edge of the wall that stands around it.
    public static float WallAt(float right) => right * right / 42;
    /// 1 where the rock behind the falling water is hollowed out.
    public static float Hollow(float right) => 1 - Ease(8, 13.5f, Mathf.Abs(right));
    /// How far out the solid ground on top reaches. In front of it the rock is a model of its own.
    public static float Brink(float right) => WallAt(right) - Mathf.Lerp(3.2f, 6, Hollow(right));
    const float Slope = 2.6f; // the ground falls over this far behind the model: a step of one cell would show as teeth
    /// The path behind the water rises from the floor on either side.
    public static float Ledge(float right) => Floor + 0.55f + 2 * (1 - Ease(5, 17, Mathf.Abs(right)));

    /// -1 in the middle of the plunge pool, 0 at its edge.
    static float Out(Vector2 local)
    {
        float turn = Mathf.Atan2(local.y - PoolOut, local.x);
        return new Vector2(local.x / PoolWide, (local.y - PoolOut) / PoolLong).magnitude / (1 + 0.07f * Mathf.Sin(turn * 3 + 1) + 0.04f * Mathf.Sin(turn * 7)) - 1;
    }

    static float PoolBed(Vector2 local)
    {
        float out_ = Out(local), y = out_ < 0 ? Floor - PoolDeep * Mathf.Pow(1 - (1 + out_) * (1 + out_), 0.75f) : Floor + 0.1f + out_ * 2.2f;
        return y + (Noise(local.x / 2.1f, local.y / 2.1f) - 0.5f) * 0.3f;
    }

    /// In the slow bend of the small land the current has cut the outer bank steep, waist-deep at its very foot, and laid a flat bar against the inner one. 1 at the outer bank, -1 at the inner, 0 elsewhere.
    public static float Undercut(in Node k, Vector2 at) =>
        !Land.Small ? 0 : Ease(37, 41, k.s) * Ease(55, 51, k.s) * Mathf.Sign(Vector2.Dot(at - k.at, new Vector2(-k.along.y, k.along.x)));

    /// The gravelly bed across one place of the stream, `off` metres from its middle.
    public static float Cross(in Node k, float off, Vector2 at)
    {
        float t = off / k.half, bars = (Rough(at, 1.7f) - 0.5f) * (k.s > Down[^1].s - 30 ? 0.3f : 0.12f);
        float bend = Undercut(k, at), round = Mathf.Lerp(0.8f, bend > 0 ? 0.3f : 1.25f, Mathf.Abs(bend));
        return (t < 1 ? k.level - (k.deep + k.hole) * Mathf.Pow(1 - t * t, round) : k.level + 0.06f + (off - k.half) * Mathf.Lerp(0.24f, 0.05f, k.fan)) + bars * Mathf.Min(1, k.deep * 4);
    }

    /// The bed as it is seen, near the water. Returns false away from it.
    public static bool Bed(Vector2 at, out float y)
    {
        y = 0;
        var local = Local(at);
        if (Out(local) < 0.35f && local.y > -1) { y = PoolBed(local); if (Closest(Down, at, out var o, out float a) && a < o.half + 2) y = Mathf.Min(y, Cross(o, a, at)); return true; }
        if (!Closest(Down, at, out var k, out float off) | !Closest(Up, at, out var u, out float over)) return false;
        if (local.y < LipOut + 1 && over < u.half + 3) { y = Cross(u, over, at); return true; }
        if (off >= k.half + 3) return false;
        y = Cross(k, off, at);
        return true;
    }

    static bool Closest(Node[] run, Vector2 at, out Node node, out float off)
    {
        int best = 0;
        float least = float.MaxValue;
        for (int i = 0; i < run.Length; i += 4) { float d = (run[i].at - at).sqrMagnitude; if (d < least) (best, least) = (i, d); }
        int middle = best;
        for (int i = Mathf.Max(0, middle - 3); i <= Mathf.Min(run.Length - 1, middle + 3); i++) { float d = (run[i].at - at).sqrMagnitude; if (d < least) (best, least) = (i, d); }
        node = run[best];
        // Along the line between two nodes the water level runs on.
        float t = Mathf.Clamp(Vector2.Dot(at - node.at, node.along) / Step, -1, 1);
        var other = run[Mathf.Clamp(best + (t < 0 ? -1 : 1), 0, run.Length - 1)];
        float level = t < 0 ? Between(other, node, 1 + t) : Between(node, other, t);
        t = Mathf.Abs(t);
        (node.level, node.sills, node.half, node.deep, node.pace, node.hole) = (level, Mathf.Lerp(node.sills, other.sills, t), Mathf.Lerp(node.half, other.half, t), Mathf.Lerp(node.deep, other.deep, t), Mathf.Lerp(node.pace, other.pace, t), Mathf.Lerp(node.hole, other.hole, t));
        off = (Vector2.Lerp(node.at, other.at, t) - at).magnitude;
        return true;
    }

    /// Cuts the bed and the hollow into a part of the map's heights. Called once on the coarse grid and, around the stream, again on the fine one.
    public static void Shape(float[,] h, Vector2 corner, float cell)
    {
        const float reach = 46;
        Parallel.For(0, h.GetLength(0), z =>
        {
            for (int x = 0; x < h.GetLength(1); x++)
            {
                var at = corner + new Vector2(x, z) * cell;
                if (Mathf.Abs(at.x - Land.Stream.x - 885) > 195 || Mathf.Abs(at.y - Land.Stream.y + 640) > 260) continue;
                float y = h[z, x] * Landscape.Height + Landscape.Bottom, was = y;
                var local = Local(at);
                if (local.magnitude < reach) y = Hollowed(local, y);
                y = Channel(Up, at, y, local.y < Brink(local.x) - Slope); // further out the model of the rock carries it
                y = Channel(Down, at, Fan(at, Cone(at, y)), local.y > PoolOut);
                if (y != was) h[z, x] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
    }

    static float Hollowed(Vector2 local, float natural)
    {
        float side = Mathf.Abs(local.x), brink = Brink(local.x);
        // A shoulder of hard rock carries the stream out to the lip.
        float top = Lip + 0.5f - Mathf.Max(0, side - 4) * 0.55f - Mathf.Max(0, side - 12) * 0.8f + (Noise(local.x / 5, local.y / 5) - 0.5f) * 1.2f;
        top = Mathf.Max(natural, Mathf.Lerp(top, natural, Ease(-10, -24, local.y - brink)));
        if (local.y < brink - Slope) return top;
        float floor = Floor + 0.55f + (Noise(local.x / 4, local.y / 4) - 0.5f) * 0.7f + Mathf.Max(0, side - 21) * 0.9f + Mathf.Max(0, local.y - 22) * 0.05f;
        if (local.y < WallAt(local.x) + 1.5f) floor = Floor - 0.6f; // under the rock
        if (Out(local) is < 0.5f and var out_) floor = Mathf.Lerp(PoolBed(local), floor, Ease(0.05f, 0.5f, out_)) - 0.15f * Ease(0.2f, 0.1f, out_); // under the model of the bed
        floor = Mathf.Min(natural, floor);
        return local.y < brink ? Mathf.Lerp(top, floor, (local.y - brink + Slope) / Slope) : floor;
    }

    static float Channel(Node[] run, Vector2 at, float natural, bool here)
    {
        if (!here) return natural;
        Closest(run, at, out var k, out float off);
        if (off > 13 || Vector2.Dot(at - run[^1].at, run[^1].along) > 0) return natural;
        float bank = Cross(k, off, at), far = 5 + 4 * Rough(at, 11);
        // Under the model of the bed, so that it never shows through.
        if (off < k.half + 0.5f) bank -= 0.3f;
        if (natural < 0.2f) far = 1.6f; // no banks out in the lake
        bank = Mathf.Lerp(bank, natural, Ease(k.half + Mathf.Min(0.9f, far - 1), k.half + far, off));
        // Behind its first node lies the plunge pool: the stream opens its sill, but heaps up no bank in it.
        return run == Down && Vector2.Dot(at - run[0].at, run[0].along) < 0 ? Mathf.Min(bank, natural) : bank;
    }

    /// The stream has built a low cone from the wood's edge to the lake, highest along its own bed: from the camp one looks over its flank at the water. Beside it the ground stays above what the lake keeps wet and dark.
    static float Cone(Vector2 at, float y)
    {
        var from = at - FanTop;
        float ahead = Vector2.Dot(from, FanWay), aside = Vector2.Dot(from, new Vector2(FanWay.y, -FanWay.x)), run = Mathf.Max(0, ahead); // aside: positive towards the camp
        if (ahead < -20 || y < 0.3f) return y;
        float wide = aside > 0 ? 28 + 0.6f * run : 12 + 0.2f * run, part = Ease(wide + 26, wide, Mathf.Abs(aside)) * Ease(-20, 0, ahead);
        float cone = FanHigh - FanFalls * run - 0.012f * Mathf.Max(0, Mathf.Abs(aside) - 6) + (Rough(at, 9) - 0.5f) * 0.16f;
        return Mathf.Min(y, Mathf.Lerp(y, Mathf.Max(Mathf.Lerp(0.35f, 0.8f, Ease(8, 30, Mathf.Abs(aside))), cone), part));
    }

    /// How far down the fan a place lies: 0 at its top and above, 1 at the lake. The bare gravel spreads with it.
    public static float Gravel(Vector2 at) => Ease(0, FanLong - 17, Vector2.Dot(at - FanTop, FanWay));

    /// Gravel that the stream has carried into the lake.
    static float Fan(Vector2 at, float y)
    {
        var from = at - Mouth;
        float away = from.magnitude, reach = 15 + 5 * Rough(at, 6);
        if (away > reach || y > 0.3f) return y;
        // The water keeps its way open through it.
        float ahead = Vector2.Dot(from, Down[^1].along), aside = Mathf.Abs(from.x * Down[^1].along.y - from.y * Down[^1].along.x);
        float way = ahead > -3 ? 0.42f * Ease(5.5f, 2, aside) : 0;
        float gravel = 0.12f - way - away * 0.045f - away * away * 0.0035f + (Rough(at, 2.6f) - 0.5f) * 0.28f;
        return Mathf.Max(y, gravel);
    }

    // ---- for whoever stands in it

    /// Height of the stream's water at a place, or NaN where there is none.
    public static float Level(Vector3 p) => Wet(p, out _) ? surface : float.NaN;

    /// How far the drawn water lies below the level its places were laid by; negative where a pool holds it higher. What bites where goes by that one: with the drawn water alone, riffles of 0.40 to 0.45 m had no fish any more.
    public static float Dip(Vector3 p) => Wet(p, out _) ? dip : 0;

    static float surface, dip;

    /// Whether a pool of the cascades holds the water there.
    static bool Lifted(float at) => (int)at is var a && (Down[a].lift != 0 || pools[a].y != Down[a].level || Down[a + 1].lift != 0);

    public static bool InPool(Vector3 p) => Mathf.Abs(p.y - Floor) < 4 && Out(Local(new Vector2(p.x, p.z))) < 0;

    /// Whether there is stream water at a place on the map, with its current in m/s. `Level` is the height of that water.
    static bool Wet(Vector3 p, out Vector3 current)
    {
        (current, dip) = (default, 0);
        if (Basins.Level(p) is var warm && !float.IsNaN(warm)) { surface = warm; return true; } // the hot spring up the mountain, still water
        var at = new Vector2(p.x, p.z);
        if (!Near(at)) return false;
        var local = Local(at);
        if (InPool(p))
        {
            // Out from where the fall lands.
            surface = Floor;
            var off = at - Place(0, Landing);
            var push = off / Mathf.Max(off.sqrMagnitude, 4) * 1.6f;
            current = new Vector3(push.x, 0, push.y);
            return true;
        }
        bool above = local.y < LipOut && p.y > Lip - 2;
        Closest(above ? Up : Down, at, out var k, out float away);
        if (away > k.half || Mathf.Abs(p.y - k.level) > 2.5f) return false;
        surface = k.level - 0.05f * k.sills;
        if (!above && pools != null && k.sills == 0)
        {
            var from = at - k.at;
            float i = Mathf.Clamp(k.s / Step + Mathf.Clamp(Vector2.Dot(from, k.along) / Step, -1, 1), 0, Down.Length - 1.001f), place = Ragged(Down, i, i * Step, 0, from.x * k.along.y - from.y * k.along.x);
            if (Lifted(place)) surface = Stands(place);
        }
        dip = k.level - surface;
        float share = 1 - away / k.half;
        current = new Vector3(k.along.x, 0, k.along.y) * (k.speed * Mathf.Sqrt(share));
        return true;
    }

    /// What the water does to someone wading: the push in m/s, and how deep he stands, 0 when he does not.
    public static Vector3 Push(Vector3 feet, out float depth)
    {
        depth = Wet(feet, out var current) ? Mathf.Max(0, surface - feet.y) : 0;
        return current * (0.42f * Mathf.Clamp01(depth / 0.6f) * Stream.Flow);
    }
}
