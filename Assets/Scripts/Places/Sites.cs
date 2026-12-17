using System;
using UnityEngine;

/// Where the places to find lie on the map, and the small changes the ground needs to hold them.
public static class Sites
{
    public static readonly Vector2 Bay = new(985, 362), Pass = new(985, 1092), BentTree = new(1000, 1058), Pond = new(505, 1474),
        Hut = new(180, 1254), Foot = new(40, 1478), Summit = new(-112, 1808);
    public const float PondLevel = 380, PondLong = 24, PondWide = 11, PondReach = 95;
    /// Where the pond runs over, and which way: down the open south-west slope, in sight of the hut's meadow.
    public static readonly Vector2 Sill = Pond + new Vector2(-20.5f, -5.7f), SpillWay = new Vector2(-44, -26).normalized;

    /// The ways between the places, and the last part of the way to the hot spring: the mountain keeps its shape along them.
    public static readonly Vector2[] OldWay = { Pass, BentTree }, HutWay = { Foot, Hut, Pond },
        SpringWay = { new(936, -688), new(876, -844), new(832, -928), new(776, -988), new(732, -1068), new(716, -1180), new(712, -1232), new(760, -1272), new(824, -1256), new(956, -1212), new(1020, -1166) };

    /// Call on the main map's heights after erosion and before its terrain is made.
    public static void Shape(float[,] h)
    {
        // The drowned wood stands on a shelf; below the shelf the lake falls away as before.
        Each(h, Bay, 85, (dx, dz, y) =>
        {
            float shelf = -3 + Mathf.PerlinNoise(dx / 14 + 60, dz / 14 + 60) * 1.6f;
            return y > shelf ? y : Mathf.Lerp(shelf, y, Mathf.SmoothStep(0, 1, (new Vector2(dx, dz).magnitude - 45) / 38));
        });
        // A knoll of its own lifts the lone tree above the rise people come up behind.
        Each(h, BentTree, 27, (dx, dz, y) => { float k = 1 - (dx * dx + dz * dz) / (27 * 27f); return y + 6.5f * k * k; });
        Flatten(h, Pass, 4, 7);
        Flatten(h, Hut, 4.5f, 6);
        Flatten(h, Foot, 3, 5);

        // A basin in the cleft behind the knoll: steep banks to the wall, a low sill to the south-west where it spills.
        Each(h, Pond, PondReach, (dx, dz, y) =>
        {
            float natural = y, d = new Vector2(dx / PondLong, dz / PondWide).magnitude, outside = (d - 1) * PondWide;
            if (d < 1) y = PondLevel - 0.15f - 3.2f * Mathf.Pow(1 - d * d, 0.7f);
            else
            {
                // Fallen rock has built a shore under the banks, here wide, there none.
                float shore = Mathf.Clamp(Mathf.PerlinNoise(dx / 9 + 20, dz / 9 + 20) * 9 - 2, 0.5f, 5);
                y = Mathf.Min(y, PondLevel + 0.1f + Mathf.Min(outside, shore) * 0.28f + Mathf.Max(0, outside - shore) * 1.25f);
                y = Mathf.Max(y, Mathf.Lerp(PondLevel + 0.1f + 0.35f * Mathf.Clamp01(outside / 3), y, Mathf.SmoothStep(0, 1, (outside - 2.5f) / 6)));
            }
            var from = Pond + new Vector2(dx, dz) - Sill;
            float along = Vector2.Dot(from, SpillWay), aside = Mathf.Abs(from.x * SpillWay.y - from.y * SpillWay.x);
            if (along > -4 && along < 14 && aside < 2.2f) y = Mathf.Min(y, PondLevel - 0.12f - Mathf.Max(0, along - 1) * 0.3f);
            // Runs out into the slopes around it instead of ending in a step.
            return Mathf.Lerp(y, natural, Mathf.SmoothStep(0, 1, (new Vector2(dx, dz).magnitude - 48) / (PondReach - 48)));
        });
        // The creases where the banks meet the old slopes would show the height grid as teeth against the sky. Water, rim and spillway stay as they are.
        for (int pass = 0; pass < 6; pass++)
        {
            var was = (float[,])h.Clone();
            float At(float x, float z) => was[Index(Pond.y + z, h), Index(Pond.x + x, h)] * Landscape.Height + Landscape.Bottom;
            Each(h, Pond, PondReach + 12, (dx, dz, y) =>
            {
                float outside = (new Vector2(dx / PondLong, dz / PondWide).magnitude - 1) * PondWide, far = new Vector2(dx, dz).magnitude;
                var from = Pond + new Vector2(dx, dz) - Sill;
                float along = Vector2.Dot(from, SpillWay), aside = Mathf.Abs(from.x * SpillWay.y - from.y * SpillWay.x);
                float keep = Mathf.Max(1 - Mathf.Clamp01((outside - 4) / 5), along > -6 ? 1 - Mathf.Clamp01((aside - 5) / 6) : 0, Mathf.Clamp01((far - PondReach) / 12));
                const float c = 2; // the grid's step
                float mean = (At(dx - c, dz) + At(dx + c, dz) + At(dx, dz - c) + At(dx, dz + c)) / 8 + (At(dx - c, dz - c) + At(dx + c, dz - c) + At(dx - c, dz + c) + At(dx + c, dz + c)) / 16 + y / 4;
                return Mathf.Lerp(mean, y, keep);
            });
        }

        // The banks above the waterline are broken rock: ribs, hollows and beds that stand out, not the even slope of a bowl.
        Each(h, Pond, PondReach, (dx, dz, y) =>
        {
            var from = Pond + new Vector2(dx, dz) - Sill;
            float along = Vector2.Dot(from, SpillWay), aside = Mathf.Abs(from.x * SpillWay.y - from.y * SpillWay.x), outside = (new Vector2(dx / PondLong, dz / PondWide).magnitude - 1) * PondWide;
            float rough = Mathf.SmoothStep(0, 1, (y - PondLevel - 0.6f) / 4) * Mathf.SmoothStep(0, 1, (outside - 1) / 4) * (1 - Mathf.SmoothStep(0, 1, (new Vector2(dx, dz).magnitude - 60) / 35));
            if (along > -8) rough *= Mathf.SmoothStep(0, 1, (aside - 5) / 6);
            // Low in the south-west one walks up to the water.
            float front = Mathf.SmoothStep(0, 1, -dx / 10) * Mathf.SmoothStep(0, 1, -dz / 7);
            rough *= Mathf.Lerp(1, Mathf.SmoothStep(0, 1, (y - PondLevel - 4) / 6), front);
            float bed = (y + (Mathf.PerlinNoise(dx / 23 + 80, dz / 23 + 80) - 0.5f) * 7) / 4.6f, f = bed - Mathf.Floor(bed);
            float ledge = (Mathf.SmoothStep(0, 1, (f - 0.25f) / 0.5f) - f) * 4.6f;
            return y + rough * (ledge * 0.6f + (Mathf.PerlinNoise(dx / 12 + 30, dz / 12 + 30) - 0.5f) * 5.5f + (Mathf.PerlinNoise(dx / 5 + 50, dz / 5 + 50) - 0.5f) * 1.8f);
        });

        // The highest point within reach must be this one: its neighbour at the map's edge is 77 m higher.
        Each(h, Summit, 235, (dx, dz, y) => { float k = 1 - (dx * dx + dz * dz) / (235 * 235f); return y + 90 * k * k; });
        Flatten(h, Summit, 3.5f, 5);
        Brook.Shape(h, Vector2.one * (-Landscape.Size / 2), Landscape.Size / (h.GetLength(0) - 1));
        // Steep, broken steps on the way up to the hot spring.
        Tread(h, new(857, -884), new(843, -910)); Tread(h, new(818, -948), new(803, -970)); Tread(h, new(854, -1253), new(898, -1249)); Tread(h, new(898, -1249), new(920, -1230));
        Basins.Shape(h, Vector2.one * (-Landscape.Size / 2), Landscape.Size / (h.GetLength(0) - 1));
    }

    /// Evens out a steep, broken step of a slope along a line, so that feet find one way up it.
    static void Tread(float[,] h, Vector2 from, Vector2 to)
    {
        float At(Vector2 p) => h[Index(p.y, h), Index(p.x, h)] * Landscape.Height + Landscape.Bottom;
        float low = At(from), high = At(to);
        var middle = (from + to) / 2;
        Each(h, middle, (to - from).magnitude / 2 + 7, (dx, dz, y) =>
        {
            var p = middle + new Vector2(dx, dz);
            float t = Mathf.Clamp01(Vector2.Dot(p - from, to - from) / (to - from).sqrMagnitude);
            return Mathf.Lerp(Mathf.Lerp(low, high, t), y, Mathf.SmoothStep(0, 1, ((p - Vector2.Lerp(from, to, t)).magnitude - 2) / 5));
        });
    }

    static int Index(float world, float[,] h) => Mathf.Clamp(Mathf.RoundToInt((world + Landscape.Size / 2) / (Landscape.Size / (h.GetLength(0) - 1))), 0, h.GetLength(0) - 1);

    static void Flatten(float[,] h, Vector2 at, float flat, float blend)
    {
        float level = 0, count = 0;
        Each(h, at, flat + 2, (_, _, y) => { level += y; count++; return y; });
        level /= count;
        Each(h, at, flat + blend, (dx, dz, y) => Mathf.Lerp(level, y, Mathf.SmoothStep(0, 1, (new Vector2(dx, dz).magnitude - flat) / blend)));
    }

    static void Each(float[,] h, Vector2 at, float reach, Func<float, float, float, float> change)
    {
        int n = h.GetLength(0);
        float cell = Landscape.Size / (n - 1), half = Landscape.Size / 2;
        for (int z = Mathf.Max(0, Mathf.CeilToInt((at.y - reach + half) / cell)); z <= Mathf.Min(n - 1, (at.y + reach + half) / cell); z++)
            for (int x = Mathf.Max(0, Mathf.CeilToInt((at.x - reach + half) / cell)); x <= Mathf.Min(n - 1, (at.x + reach + half) / cell); x++)
            {
                float dx = x * cell - half - at.x, dz = z * cell - half - at.y;
                if (dx * dx + dz * dz > reach * reach) continue;
                h[z, x] = (change(dx, dz, h[z, x] * Landscape.Height + Landscape.Bottom) - Landscape.Bottom) / Landscape.Height;
            }
    }
}
