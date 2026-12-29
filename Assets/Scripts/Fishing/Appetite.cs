using System;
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

    /// How fast the wait for a fish to look at a fly runs by the hour: evening and early morning are the hours of the hatch, when fish look up, on top of their being hungrier then.
    public static float ForFly(double hour) => hour is > 16.5 and < 21 or > 4.3 and < 8.5 ? 1.4f : hour is > 21 or < 4.3 ? 0.6f : 1;

    /// The same for a lure `depth` metres down. By day they keep below, where it is cool and dim; in the evening they hunt near the top too.
    /// In the brook, where all water is thin, a lure waits no longer than a fly does (user, 2026-12-29).
    public static float ForLure(double hour, float depth, bool brook)
    {
        float good = hour is > 8 and < 17 ? Mathf.Lerp(0.25f, 1.3f, Mathf.InverseLerp(0.5f, 2.2f, depth)) : Mathf.Lerp(0.9f, 1.2f, depth);
        return brook ? Mathf.Max(good, ForFly(hour)) : good;
    }

    /// How many feeding fish show themselves within sight in a minute: hardly one at bright noon, one every four seconds before rain.
    public static float PerMinute(float appetite) => 0.3f * appetite + 10.5f * Mathf.Pow(Mathf.Max(0, appetite - 0.55f), 1.15f);

    public const float Deep = 1.6f; // metres; no float stands in less
    /// Seconds from one call of Rises to the next.
    public const float Beat = 0.5f;

    /// Whether a fish shows itself in this beat, and where, round somebody who stands at `feet`. Any deep enough place in sight may be asked; it answers by its own appetite,
    /// so the places where they feed show more of them. `depth` is negative on land, `roll` gives numbers from 0 to 1, `more` multiplies a place's appetite.
    public static bool Rises(Vector3 feet, Func<Vector3, float> depth, Func<Vector3, Waters> kind, double clock, Func<float> roll, out Vector3 at, out float deep, Func<Vector3, float> more = null)
    {
        (at, deep) = (default, 0);
        for (int i = 0; i < 60; i++) // deep water may be a narrow strip far out
        {
            float a = roll() * Mathf.PI * 2, far = Mathf.Sqrt(Mathf.Lerp(5 * 5, 29 * 29, roll()));
            at = feet + new Vector3(Mathf.Sin(a) * far, 0, Mathf.Cos(a) * far);
            deep = depth(at);
            if (deep >= Deep) return roll() * 60 < PerMinute(At(kind(at), deep, clock) * (more?.Invoke(at) ?? 1)) * Beat;
        }
        return false;
    }

    // ---- where one has just shown itself

    const float Reach = 4, Lasts = 45;
    static readonly (Vector3 at, float when)[] rises = new (Vector3, float)[8];
    static int next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Forget() => Array.Fill(rises, (default, float.MinValue));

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
