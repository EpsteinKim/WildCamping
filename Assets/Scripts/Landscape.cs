using System.Threading.Tasks;
using UnityEngine;

/// Height of the world in metres. The lake surface is y = 0 and the lake is centred on the origin.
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
    public static float ShoreDistance(float x, float z)
    {
        float wx = x + Fbm(x, z, 900, 4) * 420, wz = z + Fbm(x + 4000, z, 900, 4) * 420;
        return Mathf.Sqrt(wx * wx * 0.55f + wz * wz * 1.3f) - 780;
    }

    public static float HeightAt(float x, float z)
    {
        float s = ShoreDistance(x, z);
        if (s < 0) return Mathf.Lerp(0, -38, Mathf.SmoothStep(0, 1, -s / 120)) + s * 0.1f;

        float bank = 2.2f * (1 - Mathf.Exp(-s / 9));
        float meadow = bank + s * 0.03f + Fbm(x, z, 260, 5) * 34 * Mathf.SmoothStep(0, 1, s / 350);
        // The range stays low to the west (-x) so the evening sun reaches the lake.
        float west = Mathf.Clamp01(-x / (Mathf.Sqrt(x * x + z * z) + 1));
        float range = Mathf.SmoothStep(0, 1, (s - 160) / 1300) * Mathf.Lerp(1, 0.28f, Mathf.SmoothStep(0, 1, (west - 0.55f) / 0.4f));
        float mountains = Ridges(x + Fbm(x, z, 700, 3) * 160, z, 1900, 8) * 1250 * range;
        return Mathf.Max(0.1f + bank * 0.5f, meadow) + mountains;
    }

    /// Normalised heights [z, x] for a square terrain centred on the origin.
    public static float[,] Build(int resolution, float size)
    {
        var h = new float[resolution, resolution];
        float step = size / (resolution - 1);
        Parallel.For(0, resolution, j =>
        {
            for (int i = 0; i < resolution; i++)
                h[j, i] = (HeightAt(i * step - size / 2, j * step - size / 2) - Bottom) / Height;
        });
        return h;
    }

    /// Droplet erosion: carves gullies and fills valley floors, then lets slopes too steep to hold slump, then shapes the high ground.
    /// The lake stays as it is, and nothing within `hold` metres of the main map's border moves before the high ground is shaped.
    public static void Erode(float[,] h, float size, int drops, int seed, float hold = 120)
    {
        float cell = size / (h.GetLength(0) - 1);
        float Free(int x, int z)
        {
            float out_ = Mathf.Max(Mathf.Abs(x * cell - size / 2), Mathf.Abs(z * cell - size / 2));
            return Mathf.Clamp01((Mathf.Abs(out_ - Size / 2) - cell) / hold);
        }
        Carve(h, size, drops, seed, Free);
        Slump(h, size, 60, 0.8f, 2.1f, Free);
        Crags(h, size, drops / 2, seed + 1);
    }

    /// 0 around the places to find and the ways between them, 1 where the rock may change freely.
    static float Apart(float x, float z)
    {
        float apart = 1;
        void Keep(Vector2 a, Vector2 b)
        {
            var p = new Vector2(x, z);
            float along = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1));
            apart = Mathf.Min(apart, Mathf.SmoothStep(0, 1, ((p - Vector2.Lerp(a, b, along)).magnitude - 70) / 90));
        }
        Keep(Sites.Pass, Sites.BentTree); Keep(Sites.Hut, Sites.Foot); Keep(Sites.Hut, Sites.Pond);
        return apart;
    }

    /// Sharp ridges, ribs and broken cliff bands, on steep rock and crests above about 300 m only, so that paths and places stay where they are.
    static void Crags(float[,] h, float size, int drops, int seed)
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
                if (free == 0 || (free *= Apart(px, pz)) == 0) continue;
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
