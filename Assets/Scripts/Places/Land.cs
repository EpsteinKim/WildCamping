using System;
using System.Threading.Tasks;
using UnityEngine;

/// The land as it is walked since 2026-12-23. The first land lay four kilometres wide with nothing between its places. Those are cut out of it
/// in their own size and laid close together on smaller, new ground; whatever is built on them moves along unchanged.
public static class Land
{
    /// The one switch (2026-12-29, "a very small map first"): every place that stays lies within a minute's walk of the camp, and the hut, the pond, the tarn, the summit,
    /// the climb, the hot spring and the bent tree are not built. False brings the larger land back as it was, and with it its own journey: the small land has a save file of its own.
    public const bool Small = true;
    public const float FallLift = -45; // how far the fall came down with it; here, so that the kept land (WorldBuilder.Worn) knows of it

    public class Piece
    {
        public Vector2 move;       // from the first land to this one
        public float lift;
        public float reach, soft;  // metres to each side of its line that stay as they were, and how far beyond them it melts into the new ground
        public bool shore;         // it brings its own waterline
        public bool over;          // it lies upon the pieces before it, instead of sharing the ground with them
        public Vector2[] line;     // on the first land

        /// Metres outside it, for a place on the first land; negative inside.
        public float Off(Vector2 first)
        {
            float least = float.MaxValue;
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 a = line[i], b = line[Mathf.Min(i + 1, line.Length - 1)];
                float along = Mathf.Clamp01(Vector2.Dot(first - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1));
                least = Mathf.Min(least, (first - Vector2.Lerp(a, b, along)).sqrMagnitude);
            }
            return Mathf.Sqrt(least) - reach;
        }
    }

    /// What cannot see this file is told of the switch before anything asks.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Tell()
    {
        if (!Small) return;
        (Save.Land, Save.Name) = (2, "save-small");
        Species.CharsUnderTheFall();
        Goals.Onward["폭포"] = ("폭포에 닿았다. 물이 깊고 차다. 흰 거품 가장자리에 던져 보세요", null);
        Goals.Onward["잠긴 나무"] = ("잠긴 나무에 닿았다. 물에 선 줄기 둘레에 던져 보세요", null);
    }

    /// How far each went, in whole steps of the height grid (2 m), so that its ground is the same to the millimetre. The camp, its shore and the bay lie where they lay.
    public static readonly Vector2 Stream = Small ? new(66, 760) : new(154, 332), Gap = new(34, -316), North = new(440, -440), Warm = new(480, 830);
    public const float WarmLift = -312;

    static readonly Piece[] Pieces =
    {
        new() { reach = 60, soft = 50, line = Line(640, -110) },                                         // the island's part of the lake
        new() { shore = true, reach = 95, soft = 60, line = Line(1010, -40, 1030, 50, 1040, 150, 1030, 250, 990, 370, 975, 440) },
        new() { shore = true, move = new(154, 332), reach = 52, soft = 50, line = Line(709, -462, 770, -520, 820, -590, 870, -660, 950, -725, 1010, -794, 1018, -811, 1045, -875) },
        new() { move = Gap, reach = 48, soft = 100, line = Line(985, 1092, 1000, 1058) },
        new() { move = North, reach = 215, soft = 60, line = Line(-340, 1760, 130, 1760) },               // the north wall, the summit and the tarn behind it
        new() { move = North, reach = 95, soft = 60, line = Line(40, 1478, 180, 1254, 505, 1474) },      // the foot of the wall, the hut, the pond
        new() { move = Warm, lift = WarmLift, reach = 26, soft = 34, line = Line(1020, -1166) },
    };

    /// What the ground is joined from. The shoreline is that of the pieces above in either land, so the lake is the same one.
    static readonly Piece[] Laid = !Small ? Pieces : new Piece[]
    {
        Pieces[0],
        new() { reach = 60, soft = 45, line = Pieces[1].line },
        Pieces[4], Pieces[5],                                                                            // the mountain in the north, to look at
        new() { over = true, move = Stream, lift = FallLift, reach = 44, soft = 45, line = Line(1026, -828, 1034, -849) }, // the rock of the fall and the slope behind it
    };

    /// Whether a place of the larger land lies there on the small one too: the camp and its shore, but not where the brook runs now or the hill of the fall begins.
    static bool Kept(Vector2 p) => Laid[1].Off(p) <= 0 && p.y > -12 && (p - new Vector2(1092, -68)).magnitude > 112;
    static readonly Vector2 Camp = new(1036, 52);

    /// The slope behind the fall on the small land, height in metres: a hill and no mountain, or it stood 170 m high over the camp; and before it no hole in the shore.
    public static float Lowered(float y) => Mathf.Max(3.5f, y < 45 ? y : 45 + (y - 45) * 0.3f);

    static Vector2[] Line(params float[] n)
    {
        var line = new Vector2[n.Length / 2];
        for (int i = 0; i < line.Length; i++) line[i] = new Vector2(n[i * 2], n[i * 2 + 1]);
        return line;
    }

    /// The middle of the lake, and its size as a share of the first one's.
    public static readonly Vector2 Lake = new(470, 110);
    public const float Share = 0.56f;

    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    /// The first land's heights, two metres apart, while a world is being built: what a piece leant on where it lay.
    public static float[,] First;

    /// 1 on the piece with the north wall and the tarn, 0 where the new land begins.
    public static float Northern(Vector2 p) => Ease(60, 0, Pieces[4].Off(p - North));

    /// Metres from the shoreline: a smaller lake of the same kind, with the first one's shore where a piece brings it.
    public static float ShoreDistance(float x, float z)
    {
        float sum = Landscape.FirstShore((x - Lake.x) / Share, (z - Lake.y) / Share) * Share, all = 1;
        foreach (var k in Pieces)
        {
            if (!k.shore) continue;
            float w = Ease(170, -10, k.Off(new Vector2(x, z) - k.move));
            if (w <= 0) continue;
            w /= 1.0001f - w; // inside a piece nothing else counts
            sum += w * Landscape.FirstShore(x - k.move.x, z - k.move.y);
            all += w;
        }
        return sum / all;
    }

    /// Where a place on the first land has gone, for journeys saved there. On a piece it is the very same spot, and `same` is true;
    /// elsewhere it goes along with the nearest pieces and the lake, and its height means nothing any more.
    public static Vector3 At(Vector3 first, out bool same)
    {
        same = true;
        if (Save.From == 0) first = Larger(first, out same);
        if (!Small) return first;
        same &= Kept(new Vector2(first.x, first.z));
        return same ? first : new Vector3(Camp.x, first.y, Camp.y);
    }

    /// A place the small land has not: what the fish there remember is left behind, or it would all gather at the camp's shore and make its fish wary.
    public static bool Gone(Vector3 first)
    {
        At(first, out bool same);
        return Small && !same;
    }

    static Vector3 Larger(Vector3 first, out bool same)
    {
        var p = new Vector2(first.x, first.z);
        var sum = Lake + p * Share;
        float all = 1;
        same = false;
        foreach (var k in Pieces)
        {
            float off = k.Off(p), w = Ease(300, 0, off);
            if (off <= 0) { same = true; return new Vector3(p.x + k.move.x, first.y + k.lift, p.y + k.move.y); }
            if (w <= 0) continue;
            w /= 1.0001f - w;
            sum += w * (p + k.move);
            all += w;
        }
        sum /= all;
        return new Vector3(sum.x, first.y, sum.y);
    }

    /// The same for something that stands on the ground: where the land is no longer the same, the nearest dry and even spot.
    public static Vector3 At(Vector3 first, Terrain ground)
    {
        if (!float.IsFinite(first.x + first.y + first.z)) return first; // whoever asked mends a damaged file as before
        var p = At(first, out bool same);
        if (same) return p;
        float Y(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
        for (float r = 0; r < 300; r += 4)
            for (int i = 0; i < (r == 0 ? 1 : 16); i++)
            {
                float x = p.x + r * Mathf.Cos(i * Mathf.PI / 8), z = p.z + r * Mathf.Sin(i * Mathf.PI / 8), y = Y(x, z);
                if (y > 0.3f && new Vector2(Y(x + 1, z) - Y(x - 1, z), Y(x, z + 1) - Y(x, z - 1)).magnitude < 1.4f) return new Vector3(x, y, z);
            }
        return new Vector3(p.x, Y(p.x, p.z), p.z);
    }

    /// Lays the pieces of the first land on the new ground, both as normalised heights of the main map. What the ground must rise or sink by to meet them fades away from them.
    public static void Join(float[,] ground, float[,] first)
    {
        const int skip = 4;
        const float fades = 160; // metres
        int n = ground.GetLength(0), m = (n - 1) / skip + 1;
        float cell = Landscape.Size / (n - 1), half = Landscape.Size / 2;
        var goal = new float[n, n];
        var share = new float[n, n];
        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                float all = 0;
                foreach (var k in Laid)
                {
                    int x0 = x - Mathf.RoundToInt(k.move.x / cell), z0 = z - Mathf.RoundToInt(k.move.y / cell);
                    if (x0 < 0 || z0 < 0 || x0 >= n || z0 >= n) continue;
                    float off = k.Off(new Vector2(x0 * cell - half, z0 * cell - half));
                    if (off > k.soft * 1.5f) continue;
                    // The seam runs in and out: an even one shows from above as a drawn line.
                    float w = Ease(k.soft * (0.5f + Mathf.Clamp01(Mathf.PerlinNoise(x0 * cell / 37 + 90, z0 * cell / 37 + 90))), 0, off);
                    if (w <= 0) continue;
                    share[z, x] = Mathf.Max(share[z, x], w);
                    if (k.over)
                    {
                        float others = (1 - w) * all / (1 + all);
                        goal[z, x] = ((all > 0 ? goal[z, x] / all * others : 0) + w * (Lowered(first[z0, x0] * Landscape.Height + Landscape.Bottom + k.lift) - Landscape.Bottom) / Landscape.Height) / (others + w);
                        all = 1;
                        continue;
                    }
                    w /= 1.0001f - w;
                    goal[z, x] += w * (first[z0, x0] + k.lift / Landscape.Height);
                    all += w;
                }
                if (all > 0) goal[z, x] /= all;
            }
        });

        var rise = new float[m, m];
        var held = new bool[m, m];
        Parallel.For(0, m, j =>
        {
            for (int i = 0; i < m; i++)
            {
                if (share[j * skip, i * skip] <= 0.02f)
                {
                    held[j, i] = ShoreDistance(i * skip * cell - half, j * skip * cell - half) < 12; // the lake and its banks stay as they are
                    continue;
                }
                float sum = 0, count = 0;
                for (int b = -4; b <= 4; b += 2)
                    for (int a = -4; a <= 4; a += 2)
                    {
                        int x = Mathf.Clamp(i * skip + a, 0, n - 1), z = Mathf.Clamp(j * skip + b, 0, n - 1);
                        if (share[z, x] > 0) { sum += goal[z, x] - ground[z, x]; count++; }
                    }
                rise[j, i] = sum / count;
                held[j, i] = true;
            }
        });
        float leak = cell * skip * cell * skip / (fades * fades);
        for (int round = 0; round < 900; round++)
            for (int odd = 0; odd < 2; odd++)
                Parallel.For(1, m - 1, j =>
                {
                    for (int i = 1 + (j + odd) % 2; i < m - 1; i += 2)
                        if (!held[j, i]) rise[j, i] += ((rise[j - 1, i] + rise[j + 1, i] + rise[j, i - 1] + rise[j, i + 1]) / (4 + leak) - rise[j, i]) * 1.85f;
                });

        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                if (share[z, x] >= 1) { ground[z, x] = Mathf.Clamp01(goal[z, x]); continue; }
                float u = x / (float)skip, v = z / (float)skip;
                int i = Mathf.Min((int)u, m - 2), j = Mathf.Min((int)v, m - 2);
                float y = ground[z, x] + Mathf.Lerp(Mathf.Lerp(rise[j, i], rise[j, i + 1], u - i), Mathf.Lerp(rise[j + 1, i], rise[j + 1, i + 1], u - i), v - j);
                // The ground sinks towards a low piece, but nowhere under the lake's level: water would stand there.
                float s = ShoreDistance(x * cell - half, z * cell - half);
                if (s > 0) y = Mathf.Max(y, (0.3f + 1.6f * (1 - Mathf.Exp(-s / 9)) + Mathf.Min(s, 300) * 0.012f - Landscape.Bottom) / Landscape.Height);
                ground[z, x] = Mathf.Clamp01(Mathf.Lerp(y, goal[z, x], share[z, x]));
            }
        });
    }
}
