using System.Threading.Tasks;
using UnityEngine;

/// Height of the world in metres. The lake surface is y = 0; its middle is Land.Lake.
/// Two lands are made here: the first, wide one with its lake around the origin, and the one that is walked, which takes the places out of it (Land).
public static class Landscape
{
    public const float Size = 4096, Bottom = -60, Height = 1400;

    static float Noise(float x, float z, float wavelength) =>
        Mathf.PerlinNoise(x / wavelength + 5317.3f, z / wavelength + 7919.7f) * 2 - 1;

    static float Fbm(float x, float z, float wavelength, int octaves)
    {
        float sum = 0, amp = 0.5f;
        for (int i = 0; i < octaves; i++, amp *= 0.5f, wavelength *= 0.5f) sum += amp * Noise(x + i * 131, z - i * 77, wavelength);
        return sum;
    }

    static float Ridges(float x, float z, float wavelength, int octaves)
    {
        float sum = 0, amp = 0.5f, weight = 1;
        for (int i = 0; i < octaves; i++, amp *= 0.5f, wavelength *= 0.5f)
        {
            float n = 1 - Mathf.Abs(Noise(x + i * 211, z + i * 157, wavelength));
            n *= n * weight;
            weight = Mathf.Clamp01(n * 2);
            sum += n * amp;
        }
        return sum;
    }

    /// Metres from the shoreline: negative on the lake.
    public static float ShoreDistance(float x, float z) => Land.ShoreDistance(x, z);

    public static float FirstShore(float x, float z)
    {
        float wx = x + Fbm(x, z, 900, 4) * 420, wz = z + Fbm(x + 4000, z, 900, 4) * 420;
        return Mathf.Sqrt(wx * wx * 0.55f + wz * wz * 1.3f) - 780;
    }

    public static float HeightAt(float x, float z) => Rise(x - Land.Lake.x, z - Land.Lake.y, ShoreDistance(x, z), 120, 900, 1500);
    static float FirstHeight(float x, float z) => Rise(x, z, FirstShore(x, z), 160, 1300, 1900);

    /// From the middle of the lake, `s` metres from its shore. The mountains begin `near` metres from the shore and have their full height `far` metres on.
    static float Rise(float x, float z, float s, float near, float far, float wide)
    {
        if (s < 0) return Mathf.Lerp(0, -38, Mathf.SmoothStep(0, 1, -s / 120)) + s * 0.1f;

        float bank = 2.2f * (1 - Mathf.Exp(-s / 9));
        float meadow = bank + s * 0.03f + Fbm(x, z, 260, 5) * 34 * Mathf.SmoothStep(0, 1, s / 350);
        // The range stays low to the west (-x) so the evening sun reaches the lake.
        float west = Mathf.Clamp01(-x / (Mathf.Sqrt(x * x + z * z) + 1));
        float range = Mathf.SmoothStep(0, 1, (s - near) / far) * Mathf.Lerp(1, 0.28f, Mathf.SmoothStep(0, 1, (west - 0.55f) / 0.4f));
        float mountains = Ridges(x + Fbm(x, z, 700, 3) * 160, z, wide, 8) * 1250 * range;
        return Mathf.Max(0.1f + bank * 0.5f, meadow) + mountains;
    }

    /// Normalised heights [z, x] for a square terrain centred on the origin.
    public static float[,] Build(int resolution, float size) => Build(resolution, size, HeightAt);

    static float[,] Build(int resolution, float size, System.Func<float, float, float> height)
    {
        var h = new float[resolution, resolution];
        float step = size / (resolution - 1);
        Parallel.For(0, resolution, j =>
        {
            for (int i = 0; i < resolution; i++)
                h[j, i] = (height(i * step - size / 2, j * step - size / 2) - Bottom) / Height;
        });
        return h;
    }

    /// Droplet erosion: carves gullies and fills valley floors, then lets slopes too steep to hold slump, then shapes the high ground.
    /// The lake stays as it is, and nothing within `hold` metres of the main map's border moves before the high ground is shaped.
    /// The main map then gets its places.
    public static void Erode(float[,] h, float size, int drops, int seed, float hold = 120)
    {
        Weather(h, size, drops, seed, hold, false);
        if (size != Size) return;
        var first = Build(h.GetLength(0), Size, FirstHeight);
        Weather(first, Size, 900_000, 7, 120, true);
        Land.Join(h, first);
        Land.First = first;
    }

    /// `first`: the ground keeps its shape where the first land's places were found on it.
    static void Weather(float[,] h, float size, int drops, int seed, float hold, bool first)
    {
        float cell = size / (h.GetLength(0) - 1);
        float Free(int x, int z)
        {
            float out_ = Mathf.Max(Mathf.Abs(x * cell - size / 2), Mathf.Abs(z * cell - size / 2));
            return Mathf.Clamp01((Mathf.Abs(out_ - Size / 2) - cell) / hold);
        }
        Carve(h, size, drops, seed, Free);
        Slump(h, size, 60, 0.8f, 2.1f, Free);
        Crags(h, size, drops / 2, seed + 1, first);
        Valleys(h, size, seed + 2, first);
        if (size == Size) Settle(h);
    }

    /// Soil creeps: the heaps and pits that single drops left on walkable ground, one or two cells wide, go. Hills, banks and rock keep their shape.
    static void Settle(float[,] h)
    {
        int n = h.GetLength(0);
        float cell = Size / (n - 1);
        for (int pass = 0; pass < 8; pass++)
        {
            var was = (float[,])h.Clone();
            Parallel.For(1, n - 1, z =>
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float y = was[z, x] * Height + Bottom;
                    // The shore stays, and everything up to the height where the old paths begin.
                    float soil = Mathf.SmoothStep(0, 1, (y - 3) / 3) * Mathf.SmoothStep(0, 1, (300 - y) / 60);
                    if (soil == 0) continue;
                    float gx = was[z, x + 1] - was[z, x - 1], gz = was[z + 1, x] - was[z - 1, x], steep = Mathf.Sqrt(gx * gx + gz * gz) * Height / (2 * cell);
                    soil *= 1 - Mathf.SmoothStep(0, 1, (steep - 0.75f) / 0.35f);
                    float mean = (was[z, x] * 4 + (was[z, x - 1] + was[z, x + 1] + was[z - 1, x] + was[z + 1, x]) * 2 + was[z - 1, x - 1] + was[z - 1, x + 1] + was[z + 1, x - 1] + was[z + 1, x + 1]) / 16;
                    h[z, x] = Mathf.Lerp(was[z, x], mean, soil);
                }
            });
        }
    }

    /// The ways between the places of the first land, and the last part of the way to its hot spring: the mountain keeps its shape along them.
    static readonly Vector2[] OldWay = { new(985, 1092), new(1000, 1058) }, HutWay = { new(40, 1478), new(180, 1254), new(505, 1474) },
        SpringWay = { new(936, -688), new(876, -844), new(832, -928), new(776, -988), new(732, -1068), new(716, -1180), new(712, -1232), new(760, -1272), new(824, -1256), new(956, -1212), new(1020, -1166) };

    /// 1 on the high ground that nobody stands on, 0 where a place, a path or the long climb counts on its heights.
    static float Remote(float x, float z, float y, bool first)
    {
        float free = Mathf.SmoothStep(0, 1, (y - 310) / 130);
        if (free == 0 || !first) return free;
        free *= Away(x, z, SpringWay, 60, 110);
        // The north wall with its ledges, and the hollow behind the summit.
        float dx = Mathf.Max(Mathf.Max(-560 - x, x - 290), 0), dz = Mathf.Max(Mathf.Max(1420 - z, z - Size / 2), 0);
        return free * Open(x, z, true) * Mathf.SmoothStep(0, 1, (Mathf.Sqrt(dx * dx + dz * dz) - 10) / 190);
    }

    /// Water and frost shape the far mountains: every slope drains into a gully, gullies meet in valleys, and what is left between them is ridges and spurs.
    /// Each cell sinks towards the neighbour it drains to, the faster the more ground drains through it, and none stands steeper than its rock can hold.
    static void Valleys(float[,] h, float size, int seed, bool first)
    {
        int n = h.GetLength(0);
        var free = new float[n, n];
        var old = new float[n, n];
        var wide = Blur(h, Mathf.RoundToInt(56 * (n - 1) / size));
        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                float px = x * size / (n - 1) - size / 2, pz = z * size / (n - 1) - size / 2;
                old[z, x] = h[z, x] * Height + Bottom;
                free[z, x] = Remote(px, pz, wide[z, x] * Height + Bottom, first);
            }
        });
        float[,] made = null;
        // The large valleys first, on a coarse grid, then what finer grids can add to them.
        for (int skip = 4; skip >= 1; skip /= 2)
        {
            int m = (n - 1) / skip + 1;
            float cell = size * skip / (n - 1);
            var y = new float[m * m];
            var goal = new float[m * m];
            var hold = new float[m * m];
            var share = new float[m * m];
            var dip = new float[m * m];
            var before = made;
            Parallel.For(0, m, z =>
            {
                for (int x = 0; x < m; x++)
                {
                    int i = z * m + x;
                    float px = x * cell - size / 2, pz = z * cell - size / 2, was = old[z * skip, x * skip], mass = wide[z * skip, x * skip] * Height + Bottom;
                    share[i] = free[z * skip, x * skip];
                    // How high it would stand if nothing wore it down: the old mass without its teeth, with summits and saddles of its own.
                    goal[i] = mass + 90 + Fbm(px + 700, pz - 300, 640, 4) * 420;
                    if (goal[i] > 1080) goal[i] = 1080 + (goal[i] - 1080) * (size == Size ? 0.25f : 0.6f); // the summit stays the highest
                    hold[i] = Mathf.Lerp(0.85f, 1.6f, Mathf.SmoothStep(0, 1, (Fbm(px - 900, pz, 600, 3) + 0.35f) / 0.7f)) * (1 + 1.1f * Fbm(px, pz + 500, 130, 4));
                    dip[i] = px * 0.13f + pz * 0.06f + Fbm(px + 900, pz, 420, 4) * 90;
                    if (before == null) y[i] = Mathf.Lerp(was, mass, share[i]);
                    else
                    {
                        int a = x / 2, b = z / 2, c = Mathf.Min(a + x % 2, before.GetLength(0) - 1), d = Mathf.Min(b + z % 2, before.GetLength(0) - 1);
                        y[i] = Mathf.Lerp(was, (before[b, a] + before[b, c] + before[d, a] + before[d, c]) / 4, share[i]);
                    }
                }
            });
            Drain(y, goal, hold, dip, share, m, cell, skip == 4 ? 90 : skip == 2 ? 24 : 8, seed + skip);
            made = new float[m, m];
            for (int i = 0; i < y.Length; i++) made[i / m, i % m] = y[i];
        }
        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                if (free[z, x] == 0) continue;
                h[z, x] = Mathf.Clamp01((Mathf.Lerp(old[z, x], made[z, x], free[z, x]) - Bottom) / Height);
            }
        });
        float Free(int x, int z) => free[z, x];
        Slump(h, size, 4, 1.3f, 2.6f, Free);
    }

    public static void Drain(float[] y, float[] goal, float[] hold, float[] dip, float[] share, int m, float cell, int rounds, int seed)
    {
        const float wear = 0.03f, grow = 0.02f;
        var moving = new System.Collections.Generic.List<int>();
        for (int i = 0; i < y.Length; i++) if (share[i] > 0) moving.Add(i);
        var order = moving.ToArray();
        var key = new float[order.Length];
        var to = new int[y.Length];
        var area = new float[y.Length];
        int[] step = { 1, -1, m, -m, m + 1, m - 1, -m + 1, -m - 1 };
        for (int round = 0; round < rounds; round++)
        {
            Parallel.For(0, order.Length, k =>
            {
                int i = order[k];
                float best = 0;
                to[i] = -1;
                area[i] = cell * cell;
                for (int s = 0; s < 8; s++)
                {
                    int j = i + step[s];
                    if (j < 0 || j >= y.Length || Mathf.Abs(j % m - i % m) > 1) continue;
                    // A little chance, or everything would run along the eight directions of the grid.
                    uint dice = (uint)(i * 8 + s + round * 7919 + seed * 104729) * 2654435761;
                    dice = (dice ^ (dice >> 15)) * 2246822519;
                    float fall = (y[i] - y[j]) / (s < 4 ? 1 : 1.4142f) * (0.7f + 0.6f * ((dice >> 8) & 0xffff) / 65535f);
                    if (fall > best) (best, to[i]) = (fall, j);
                }
                key[k] = -y[i];
            });
            System.Array.Sort(key, order);
            foreach (int i in order) if (to[i] >= 0) area[to[i]] += area[i];
            for (int k = order.Length - 1; k >= 0; k--)
            {
                int i = order[k], j = to[i];
                float was = y[i], now;
                if (j < 0) now = was + (goal[i] - was) * grow;
                else
                {
                    float far = Mathf.Abs(i - j) is var d && (d == 1 || d == m) ? cell : cell * 1.4142f, f = wear * Mathf.Sqrt(area[i]) / far;
                    now = Mathf.Min((was + grow * goal[i] + f * y[j]) / (1 + grow + f), y[j] + hold[i] * far * (0.45f + 1.6f * Mathf.PerlinNoise((was + dip[i]) / 31 + 500, dip[i] / 160 + 500))); // hard beds stand as walls, soft ones lie back as ledges
                }
                y[i] = now;
            }
        }
    }

    static float Open(float x, float z, bool first) => first ? Mathf.Min(Away(x, z, OldWay, 70, 90), Away(x, z, HutWay, 70, 90)) : 1;

    /// 0 within `near` metres of a line of places, 1 from `blend` metres further on, where the rock may change freely.
    static float Away(float x, float z, Vector2[] line, float near, float blend)
    {
        float least = float.MaxValue;
        var p = new Vector2(x, z);
        for (int i = 1; i < line.Length; i++)
        {
            Vector2 a = line[i - 1], b = line[i];
            float along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1));
            least = Mathf.Min(least, (p - Vector2.Lerp(a, b, along)).magnitude);
        }
        return Mathf.SmoothStep(0, 1, (least - near) / blend);
    }

    /// Sharp ridges, ribs and broken cliff bands, on steep rock and crests above about 300 m only, so that paths and places stay where they are.
    static void Crags(float[,] h, float size, int drops, int seed, bool first)
    {
        int n = h.GetLength(0);
        float cell = size / (n - 1);
        var high = new float[n, n];
        var wide = Blur(h, Mathf.RoundToInt(44 / cell));
        Parallel.For(0, n, z =>
        {
            for (int x = 0; x < n; x++)
            {
                float px = x * cell - size / 2, pz = z * cell - size / 2, y = h[z, x] * Height + Bottom;
                float free = Mathf.SmoothStep(0, 1, (y - 300) / 130);
                high[z, x] = 0;
                if (free == 0 || (free *= Open(px, pz, first)) == 0) continue;
                float gx = wide[z, Mathf.Min(x + 1, n - 1)] - wide[z, Mathf.Max(x - 1, 0)], gz = wide[Mathf.Min(z + 1, n - 1), x] - wide[Mathf.Max(z - 1, 0), x];
                float steep = Mathf.SmoothStep(0, 1, (Mathf.Sqrt(gx * gx + gz * gz) * Height / (2 * cell) - 0.35f) / 0.6f);

                float crest = y - (wide[z, x] * Height + Bottom), top = Mathf.SmoothStep(0, 1, (crest - 4) / 12);
                free *= Mathf.Max(steep, top);
                high[z, x] = free;
                y += Mathf.Clamp(crest * 0.9f, -8, 30) * free;
                y += (Ridges(px + Fbm(px, pz, 300, 2) * 70, pz, 260, 5) - 0.45f) * Mathf.Lerp(30, 80, steep) * free;

                // Hard beds stand as walls between softer ones that weather back to ledges.
                float bedHeight = 62, dip = px * 0.13f + pz * 0.06f + Fbm(px + 900, pz, 420, 4) * 90;
                float bed = (y + dip) / bedHeight, f = bed - Mathf.Floor(bed);
                float stepped = (Mathf.Floor(bed) + Mathf.SmoothStep(0, 1, (f - 0.3f) / 0.4f)) * bedHeight - dip;
                float hard = Mathf.SmoothStep(0, 1, (Fbm(px - 3000, pz + 800, 700, 3) + 0.25f) / 0.4f);
                y = Mathf.Lerp(y, stepped, 0.75f * hard * steep * (1 - top) * free);
                if (size == Size && y > 1105) y = 1105 + (y - 1105) * 0.3f; // the summit stays the highest
                h[z, x] = Mathf.Clamp01((y - Bottom) / Height);
            }
        });
        float Free(int x, int z) => high[z, x];
        Carve(h, size, drops, seed, Free);
        Slump(h, size, 6, 1.6f, 4.5f, Free);
    }

    /// Mean of the square that reaches `radius` cells to each side.
    public static float[,] Blur(float[,] h, int radius)
    {
        int n = h.GetLength(0);
        float[,] Rows(float[,] from)
        {
            var to = new float[n, n];
            Parallel.For(0, n, z =>
            {
                double sum = 0;
                for (int i = -radius; i <= radius; i++) sum += from[z, Mathf.Clamp(i, 0, n - 1)];
                for (int x = 0; x < n; x++)
                {
                    to[x, z] = (float)(sum / (2 * radius + 1)); // turned, so that twice gives both directions
                    sum += from[z, Mathf.Min(x + radius + 1, n - 1)] - from[z, Mathf.Max(x - radius, 0)];
                }
            });
            return to;
        }
        return Rows(Rows(h));
    }

    static void Carve(float[,] h, float size, int drops, int seed, System.Func<int, int, float> Free)
    {
        const int brush = 3;
        int n = h.GetLength(0);
        float cell = size / (n - 1), toCells = Height / cell, water = -Bottom / Height;
        var weights = new float[2 * brush + 1, 2 * brush + 1];
        float total = 0;
        for (int j = -brush; j <= brush; j++)
            for (int i = -brush; i <= brush; i++)
                total += weights[j + brush, i + brush] = Mathf.Max(0, brush - Mathf.Sqrt(i * i + j * j));

        var rng = new System.Random(seed);
        for (int d = 0; d < drops; d++)
        {
            float px = (float)rng.NextDouble() * (n - 11) + 5, pz = (float)rng.NextDouble() * (n - 11) + 5;
            float dx = 0, dz = 0, speed = 1, volume = 1, load = 0;
            for (int life = 0; life < 80; life++)
            {
                int x = (int)px, z = (int)pz;
                float u = px - x, v = pz - z;
                float a = h[z, x], b = h[z, x + 1], c = h[z + 1, x], e = h[z + 1, x + 1];
                float here = (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + e * u) * v;
                if (here < water + 2f / Height) break;
                float gx = ((b - a) * (1 - v) + (e - c) * v) * toCells, gz = ((c - a) * (1 - u) + (e - b) * u) * toCells;
                dx = dx * 0.3f - gx * 0.7f; dz = dz * 0.3f - gz * 0.7f;
                float len = Mathf.Sqrt(dx * dx + dz * dz);
                if (len < 1e-5f) break;
                dx /= len; dz /= len; px += dx; pz += dz;
                if (px < 5 || pz < 5 || px >= n - 6 || pz >= n - 6) break;
                int x2 = (int)px, z2 = (int)pz;
                float u2 = px - x2, v2 = pz - z2;
                float next = (h[z2, x2] * (1 - u2) + h[z2, x2 + 1] * u2) * (1 - v2) + (h[z2 + 1, x2] * (1 - u2) + h[z2 + 1, x2 + 1] * u2) * v2;
                float drop = (next - here) * toCells;
                float capacity = Mathf.Max(-drop, 0.01f) * speed * volume * 4, free = Free(x, z) / toCells;
                if (drop > 0 || load > capacity)
                {
                    float put = drop > 0 ? Mathf.Min(drop, load) : (load - capacity) * 0.3f;
                    load -= put;
                    put *= free;
                    h[z, x] += put * (1 - u) * (1 - v); h[z, x + 1] += put * u * (1 - v);
                    h[z + 1, x] += put * (1 - u) * v; h[z + 1, x + 1] += put * u * v;
                }
                else
                {
                    float take = Mathf.Min((capacity - load) * 0.3f, -drop);
                    load += take;
                    take *= free / total;
                    for (int j = -brush; j <= brush; j++)
                        for (int i = -brush; i <= brush; i++)
                            h[z + j, x + i] -= take * weights[j + brush, i + brush];
                }
                speed = Mathf.Min(6, Mathf.Sqrt(Mathf.Max(0, speed * speed - drop * 3)));
                volume *= 0.98f;
            }
        }
    }

    /// Slopes steeper than they can hold slide down. `soil` and `stone` are the steepest rise per metre of either.
    static void Slump(float[,] h, float size, int passes, float soil, float stone, System.Func<int, int, float> Free)
    {
        int n = h.GetLength(0);
        float cell = size / (n - 1), toCells = Height / cell;
        var from = h;
        for (int pass = 0; pass < passes; pass++)
        {
            var src = (float[,])from.Clone();
            Parallel.For(1, n - 1, z =>
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float y = src[z, x], rock = Mathf.PerlinNoise(x * cell / 340 + 50, z * cell / 340 + 50);
                    float hold_ = Mathf.Lerp(soil, stone, Mathf.SmoothStep(0, 1, (rock - 0.4f) / 0.25f)) / toCells, flow = 0;
                    void Side(float other) { float diff = other - y; flow += diff > hold_ ? diff - hold_ : diff < -hold_ ? diff + hold_ : 0; }
                    Side(src[z, x - 1]); Side(src[z, x + 1]); Side(src[z - 1, x]); Side(src[z + 1, x]);
                    from[z, x] = y + flow * 0.2f * Free(x, z);
                }
            });
        }
    }
}
