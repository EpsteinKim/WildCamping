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
        if (s < 0) return Mathf.Lerp(0, -38, Mathf.SmoothStep(0, 1, -s / 120)) + s * 0.07f;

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

    /// Droplet erosion: carves gullies and fills valley floors, then lets slopes too steep to hold slump.
    /// The lake stays as it is, and nothing within `hold` metres of the main map's border moves, so both terrains meet.
    public static void Erode(float[,] h, float size, int drops, int seed, float hold = 120)
    {
        const int brush = 3;
        int n = h.GetLength(0);
        float cell = size / (n - 1), toCells = Height / cell, water = -Bottom / Height;
        var weights = new float[2 * brush + 1, 2 * brush + 1];
        float total = 0;
        for (int j = -brush; j <= brush; j++)
            for (int i = -brush; i <= brush; i++)
                total += weights[j + brush, i + brush] = Mathf.Max(0, brush - Mathf.Sqrt(i * i + j * j));

        float Free(int x, int z)
        {
            float out_ = Mathf.Max(Mathf.Abs(x * cell - size / 2), Mathf.Abs(z * cell - size / 2));
            return Mathf.Clamp01((Mathf.Abs(out_ - Size / 2) - cell) / hold);
        }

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

        // Slumping: soil holds to about 40 degrees, the high rock walls to about 65.
        var from = h;
        for (int pass = 0; pass < 60; pass++)
        {
            var src = (float[,])from.Clone();
            Parallel.For(1, n - 1, z =>
            {
                for (int x = 1; x < n - 1; x++)
                {
                    float y = src[z, x], rock = Mathf.PerlinNoise(x * cell / 340 + 50, z * cell / 340 + 50);
                    float hold_ = Mathf.Lerp(0.8f, 2.1f, Mathf.SmoothStep(0, 1, (rock - 0.4f) / 0.25f)) / toCells, flow = 0;
                    void Side(float other) { float diff = other - y; flow += diff > hold_ ? diff - hold_ : diff < -hold_ ? diff + hold_ : 0; }
                    Side(src[z, x - 1]); Side(src[z, x + 1]); Side(src[z - 1, x]); Side(src[z + 1, x]);
                    from[z, x] = y + flow * 0.2f * Free(x, z);
                }
            });
        }
    }
}
