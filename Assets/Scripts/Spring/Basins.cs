using System.Threading.Tasks;
using UnityEngine;

/// The warm basins on the shoulder south-east of the lake: where they lie, how the ground holds them and where one runs over into the next.
/// Everything is worked out from the table below alone, so ground, rock, water, steam, sounds and the bather agree.
public static class Basins
{
    public readonly struct Pool
    {
        public readonly Vector2 At;
        public readonly float Level, Long, Short, Deep, Seed;
        public Pool(Vector2 at, float level, float @long, float @short, float deep, float seed) => (At, Level, Long, Short, Deep, Seed) = (at, level, @long, @short, deep, seed);
    }

    /// Down the slope, towards the lake, and across it.
    public static readonly Vector2 Centre = new Vector2(1020, -1166) + Land.Warm, Down = new(-0.62f, 0.7846f), Across = new(0.7846f, 0.62f);
    const float Slope = 0.5f, Middle = 389.5f + Land.WarmLift; // of the shoulder before the spring built on it

    public static Vector2 Place(float across, float down) => Centre + Across * across + Down * down;

    /// The one that bathers sit in, the spring above it, and the last one below.
    public static readonly Pool Main = new(Centre, 389.9f + Land.WarmLift, 3.3f, 2.35f, 0.86f, 0.4f), Source = new(Place(1.9f, -4.7f), 391.2f + Land.WarmLift, 1.7f, 1.25f, 0.6f, 2.1f), Last = new(Place(-1.5f, 4.9f), 388.05f + Land.WarmLift, 2.1f, 1.55f, 0.45f, 4.3f);
    public static readonly Pool[] All = { Last, Main, Source };
    /// Where water leaves the last one, down among the stones.
    static readonly Vector2 Gone = Place(-3.6f, 14);
    public const float Reach = 24;

    /// A stone under water to sit on, near enough to the lip that the lake shows over it; the edge where one gets in; and the boots' and the rod's places there.
    public static readonly Vector2 Seat = Place(-0.55f, 0.95f), Step = Place(-3.6f, -0.75f), Boots = Place(-3.5f, -1.3f), Butt = Place(-3.35f, -1.9f), Tip = Place(-1.3f, -3.5f);
    public static float Facing => Mathf.Atan2(Down.x, Down.y) * Mathf.Rad2Deg;

    public static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    /// The same small shapes as on the first land.
    static float Rough(Vector2 p, float wide, float along = 0) => Noise((p.x - Land.Warm.x) / wide + along, (p.y - Land.Warm.y) / wide);
    public static float Noise(float x, float y) => Mathf.PerlinNoise(x + 531.7f, y + 1377.9f);

    /// Metres from the water's edge, negative in the water.
    public static float Out(in Pool k, Vector2 p)
    {
        var off = p - k.At;
        float a = Vector2.Dot(off, Across) / k.Long, b = Vector2.Dot(off, Down) / k.Short, turn = Mathf.Atan2(b, a);
        return (Mathf.Sqrt(a * a + b * b) / Lobes(k, turn) - 1) * k.Short;
    }

    static float Lobes(in Pool k, float turn) => 1 + 0.09f * Mathf.Sin(turn * 3 + k.Seed) + 0.055f * Mathf.Sin(turn * 5 + k.Seed * 2.3f) + 0.02f * Mathf.Sin(turn * 11 + k.Seed);

    /// The place `out_` metres outside the edge in one direction, or a share of the way there from the middle.
    public static Vector2 Edge(in Pool k, float turn, float out_, float share = 1)
    {
        float far = Lobes(k, turn) * (1 + out_ / k.Short) * share;
        return k.At + Across * (Mathf.Cos(turn) * k.Long * far) + Down * (Mathf.Sin(turn) * k.Short * far);
    }

    public static float Out(Vector2 p) => Mathf.Min(Out(Main, p), Mathf.Min(Out(Source, p), Out(Last, p)));

    // ---- what runs over

    /// The three runs from edge to edge. `t` 0 is in the upper water, 1 in the lower.
    public static (Vector2 from, Vector2 to, float wide) Run(int i) => i switch
    {
        0 => (Source.At + (Main.At - Source.At).normalized * 0.75f, Main.At + (Source.At - Main.At).normalized * 1.6f, 0.34f),
        1 => (Main.At + Across * -1 + Down * 1.65f, Last.At + (Main.At - Last.At).normalized * 0.7f, 0.5f),
        _ => (Last.At + (Gone - Last.At).normalized * 0.9f, Gone, 0.42f),
    };

    /// A place on a run: a little winding, and its half width there.
    public static Vector2 Along(int i, float t, out float half)
    {
        var (from, to, wide) = Run(i);
        var side = new Vector2(to.y - from.y, from.x - to.x).normalized;
        float long_ = (to - from).magnitude;
        half = wide * (0.75f + 0.6f * Noise(t * long_ * 0.5f, i * 7.1f)) * (i == 2 ? 1 + 0.6f * t : 1);
        return Vector2.Lerp(from, to, t) + side * ((Noise(t * long_ * 0.32f, i * 3.7f + 20) - 0.5f) * (i == 2 ? 2.4f : 0.5f) * Mathf.Sin(t * Mathf.PI));
    }

    /// Metres from the middle of the nearest run as a share of its width, and how far down it.
    public static float Runs(Vector2 p, out int which, out float t)
    {
        float least = 99;
        (which, t) = (0, 0);
        for (int i = 0; i < 3; i++)
        {
            var (from, to, _) = Run(i);
            float guess = Vector2.Dot(p - from, to - from) / (to - from).sqrMagnitude;
            if (guess < -0.05f || guess > 1.05f) continue;
            guess = Mathf.Clamp01(guess);
            float off = (Along(i, guess, out float half) - p).magnitude / half;
            if (off < least) (least, which, t) = (off, i, guess);
        }
        return least;
    }

    // ---- the ground

    /// The ground with the basins in it, as it is seen. `natural`: the slope as it was.
    public static float Ground(Vector2 p, float natural)
    {
        float away = (p - Centre).magnitude, plane = Middle + Vector2.Dot(p - Centre, Down) * -Slope;
        plane += (Rough(p, 3.1f) - 0.5f) * 0.9f + (Rough(p, 1.1f) - 0.5f) * 0.22f;
        // The lie of the land is kept further up and to the sides; down the slope one has to see over it.
        float y = Mathf.Lerp(plane, natural, Ease(8, 19, away));
        float run = Runs(p, out int which, out _);
        foreach (var k in All) y = Mathf.Min(y, k.Level + 0.16f + Mathf.Max(0, Out(k, p)) * 0.85f);
        foreach (var k in All)
        {
            // Mineral rims that the water has built up itself, sagging outwards in steps.
            float out_ = Out(k, p), rim = 0.22f + 0.3f * Rough(p, 0.9f, k.Seed), wall = k.Level - 0.03f + (0.08f + 0.07f * Rough(p, 0.5f)) * Ease(0, 0.28f, out_) - 0.085f * Lip(k, p) - Mathf.Max(0, out_ - rim) * (out_ < 1.6f ? 1.5f : 1.1f);
            if (out_ > 0) y = Mathf.Max(y, wall);
        }
        // Steps on the apron below the rims.
        float apron = Apron(p);
        if (apron > 0)
        {
            float tall = 0.26f, s = (y + (Rough(p, 1.4f, 60) - 0.5f) * 0.3f) / tall, f = s - Mathf.Floor(s);
            y += (Ease(0.45f, 1, f) - f) * tall * 0.8f * apron;
        }
        foreach (var k in All)
        {
            float out_ = Out(k, p);
            if (run < 1.5f && out_ is > -0.5f and < 1.2f && Upper(which).Level == k.Level) y = Mathf.Min(y, Mathf.Lerp(k.Level - 0.035f - 0.5f * Mathf.Max(0, out_ - 0.25f), y, Ease(0.7f, 1.5f, run)));
            if (out_ < 0) y = Mathf.Lerp(Mathf.Clamp(y, k.Level - 0.05f, k.Level), k.Level - 0.03f - Depth(k, p, out_), Ease(0, -0.12f, out_));
        }
        if (which == 2 && run < 1.6f) y -= 0.09f * Ease(1.6f, 0.4f, run); // the last run has cut itself a little bed
        return y;
    }

    /// 1 in front of the seat, where the rim is level with the water over the width of a view.
    static float Lip(in Pool k, Vector2 p)
    {
        if (k.Level != Main.Level) return 0;
        var off = p - k.At;
        return Ease(2.3f, 1.2f, Mathf.Abs(Vector2.Dot(off, Across) + 0.75f)) * Ease(0.8f, 1.4f, Vector2.Dot(off, Down));
    }

    static Pool Upper(int run) => run == 0 ? Source : run == 1 ? Main : Last;

    static float Depth(in Pool k, Vector2 p, float out_)
    {
        float full = Mathf.Min(k.Deep, k.Short * 0.75f), deep = full * Ease(0, -k.Short * 0.5f, out_);
        if (k.Level == Main.Level)
        {
            // The stone to sit on.
            deep = Mathf.Lerp(0.43f, full * Ease(0, -1.25f, out_), Ease(0.3f, 0.75f, (p - Seat).magnitude / (1 + 0.3f * Rough(p, 0.5f))));
        }
        return deep + (Rough(p, 0.45f) - 0.5f) * 0.09f * Ease(0, -0.4f, out_);
    }

    /// 0 to 1: below the rims, where the water has run at one time or another and left its stone.
    public static float Apron(Vector2 p)
    {
        float below = 0;
        foreach (var k in All)
        {
            float out_ = Out(k, p), lie = Vector2.Dot((p - k.At).normalized, Down);
            if (out_ > 0) below = Mathf.Max(below, Ease(-0.35f, 0.5f, lie) * Ease(k.Level == Last.Level ? 5.5f : 3, 0.3f, out_ + 1.6f * Rough(p, 1.7f)));
        }
        return below;
    }

    /// Cuts the place into a part of the map's heights. Called once on the coarse grid and, around the spring, again on the fine one.
    public static void Shape(float[,] h, Vector2 corner, float cell)
    {
        Parallel.For(0, h.GetLength(0), z =>
        {
            for (int x = 0; x < h.GetLength(1); x++)
            {
                var at = corner + new Vector2(x, z) * cell;
                float away = (at - Centre).magnitude;
                if (away > Reach) continue;
                float y = h[z, x] * Landscape.Height + Landscape.Bottom;
                // Under the model of the rock, so that it never shows through.
                y = Ground(at, y) - Under(away);
                h[z, x] = (y - Landscape.Bottom) / Landscape.Height;
            }
        });
    }

    /// Height of what one sees and stands on: the model of the rock, over the terrain that lies `Under` it.
    public static float Seen(Vector2 p, float terrain)
    {
        float away = (p - Centre).magnitude, natural = terrain + Under(away);
        if (away > Rock) return natural;
        float y = Mathf.Lerp(Basins.Ground(p, natural), natural, Ease(7.5f, 10.5f, away)), off = Out(p);
        // Broken surface, smoother where mineral lies on it and in the water.
        y += ((Rough(p, 0.55f) - 0.5f) * 0.2f + (Rough(p, 0.21f) - 0.5f) * 0.07f) * Mathf.Lerp(0.25f, 1, Ease(0.4f, 2, off)) * Ease(0, 0.5f, Mathf.Abs(off) + 0.15f);
        return y - 0.25f * Ease(11.4f, Rock, away);
    }

    /// How far the terrain lies below the model: its wide grid would cut through the thin rims.
    public static float Under(float away) => 1.5f * Ease(Rock - 0.5f, Rock - 4, away);

    /// The rock around the basins is a model of its own as far as this from the centre.
    public const float Rock = 12.5f;

    // ---- for whoever stands in it

    /// Height of the water at a place, or NaN where there is none.
    public static float Level(Vector3 p)
    {
        var at = new Vector2(p.x, p.z);
        if (Land.Small || (at - Centre).sqrMagnitude > 12 * 12) return float.NaN;
        foreach (var k in All) if (Mathf.Abs(p.y - k.Level) < 2 && Out(k, at) < 0) return k.Level;
        return float.NaN;
    }
}
