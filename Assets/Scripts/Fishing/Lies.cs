using System;
using UnityEngine;

/// Where a fish holds, as an angler reads it off the water: the line where quick water meets slow, the lip where the bottom falls away,
/// shade over the water, sunken wood, and the mouth where the brook comes in. Each is 0 to 1.
public enum Lie { None, Seam, Drop, Shade, Wood, Inlet }

public struct Reading
{
    public float seam, drop, shade, wood, inlet;

    public readonly (Lie lie, float strength) Best
    {
        get
        {
            var best = (Lie.None, 0.3f); // less than that nobody would point at
            foreach (var (lie, v) in new[] { (Lie.Seam, seam), (Lie.Drop, drop), (Lie.Shade, shade), (Lie.Wood, wood), (Lie.Inlet, inlet) })
                if (v > best.Item2) best = (lie, v);
            return best;
        }
    }

    /// How much sooner a fish comes to a fly or lure here than over open, even water: the best lie counts whole, the others a little.
    public readonly float Bites => Mathf.Min(2.4f, 1 + 1.1f * Mathf.Max(Mathf.Max(seam, drop), Mathf.Max(Mathf.Max(shade, wood), inlet)) + 0.25f * (seam + drop + shade + wood + inlet - Mathf.Max(Mathf.Max(seam, drop), Mathf.Max(Mathf.Max(shade, wood), inlet))));
}

public static class Lies
{
    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));

    static Vector3 Round(int i, float r) => new(Mathf.Sin(i * Mathf.PI / 4) * r, 0, Mathf.Cos(i * Mathf.PI / 4) * r);

    /// From the surface speed in m/s round a place: quick water within a metre of slow. A fish lies in the slow side and takes what the quick brings, so the quick side counts less.
    /// `speed` is NaN on dry land, which is left out: a bank is no seam.
    public static float Seam(Func<Vector3, float> speed, Vector3 p)
    {
        float here = speed(p), lo = here, hi = here;
        if (float.IsNaN(here)) return 0;
        for (int i = 0; i < 8; i++) { float s = speed(p + Round(i, 1.1f)); if (float.IsNaN(s)) continue; lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); }
        return Ease(0.3f, 0.8f, hi - lo) * (here < (lo + hi) / 2 ? 1 : 0.6f);
    }

    /// From the height of the bottom round a place: a metre of fall within some 1.5 m, in water that is not too shallow to hold a fish.
    /// Bottom above `level` is the bank, not a drop-off, and is left out.
    public static float Drop(Func<Vector3, float> ground, Vector3 p, float depth, float level)
    {
        float lo = ground(p), hi = lo;
        for (int i = 0; i < 8; i++) { float g = ground(p + Round(i, 1.5f)); if (g > level - 0.1f) continue; lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
        return Ease(0.5f, 1.2f, hi - lo) * Ease(0.3f, 0.8f, depth);
    }

    /// From the trees standing within reach of the water there: one may do, two are plenty. Shade is worth most under a high sun, and nothing at night.
    public static float Shade(int trees, float sun) => Mathf.Min(1, trees / 2f) * Mathf.Lerp(0.5f, 1, sun) * (sun > 0 ? 1 : 0);

    /// From the distance in metres to where the brook runs into still water.
    public static float Inlet(float far) => Ease(26, 8, far);
}
