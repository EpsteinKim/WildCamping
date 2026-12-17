using UnityEngine;

/// How gladly fish feed at a place right now. The bites and every sign of them on the water read this one number, so what is seen there is what will come to the hook.
public static class Appetite
{
    static float Ease(float from, float to, double x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, (float)x));

    /// 0 to 1 over the last three hours before rain.
    public static float Before(double clock)
    {
        var s = Weather.Near(clock);
        double until = s.Start - clock;
        return s.Comes && s.Strength > 0 ? Ease(3, 1, until) * Ease(-0.3f, 0, until) : 0;
    }

    /// 1 as the rain clears, gone three hours later.
    public static float After(double clock)
    {
        var s = Weather.Near(clock);
        double since = clock - s.Start - s.Long;
        return s.Comes && s.Strength > 0 ? Ease(-0.3f, 0, since) * Ease(3, 1, since) : 0;
    }

    /// 1 while a high sun stands on open water.
    public static float Glare(double clock) => Ease(10, 11.5f, clock % 24) * Ease(16, 14.5f, clock % 24) * Weather.At(clock).Sun;

    /// 1 is an ordinary afternoon. `depth` in metres.
    public static float At(Waters waters, float depth, double clock)
    {
        double hour = clock % 24;
        float shallow = 1 - Ease(1.8f, 3.2f, depth);
        float dawn = Ease(4, 5, hour) * Ease(8.5f, 7.5f, hour), dusk = Ease(16.5f, 17.5f, hour) * Ease(20.8f, 20, hour), night = Mathf.Max(Ease(20, 21, hour), Ease(5, 4, hour));
        float a = 1 + dawn * Mathf.Lerp(-0.1f, 0.8f, shallow) + dusk * 0.35f;
        // Among drowned trees they come out by night; on open water most of them sleep.
        a += night * ((waters & Waters.Bay) != 0 ? 0.6f : -0.4f);
        // White water and the rock above it keep the light off.
        a *= 1 - Glare(clock) * Mathf.Lerp(0.4f, 0.7f, shallow) * ((waters & Waters.Fall) != 0 ? 0.4f : 1);
        return a * (1 + 0.9f * Before(clock) + 0.8f * After(clock) + Mathf.Min(1, Weather.At(clock).Rain * 2));
    }

    /// How likely feeding fish are to break the surface at such an appetite: never when they lie still, always when they feed hard.
    public static float Shows(float appetite) => Mathf.InverseLerp(0.75f, 1.35f, appetite);

    // ---- where one has just shown itself

    const float Reach = 4, Lasts = 45;
    static readonly (Vector3 at, float when)[] rises = new (Vector3, float)[8];
    static int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget() => System.Array.Fill(rises, (default, float.MinValue));

    public static void Rose(Vector3 at, float now) => rises[next++ % rises.Length] = (at, now);

    /// Up to 2 where a feeding fish broke the surface a moment ago, else 1.
    public static float Near(Vector3 at, float now)
    {
        float best = 0;
        foreach (var (p, when) in rises)
            if (now - when < Lasts) best = Mathf.Max(best, 1 - new Vector2(p.x - at.x, p.z - at.z).magnitude / Reach);
        return 1 + Mathf.Clamp01(best * 2);
    }
}
