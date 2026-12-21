using System;
using UnityEngine;

/// Where a fish holds, as an angler reads it off the water: the line where quick water meets slow, the lip where the bottom falls away,
/// shade over the water, sunken wood, the edge of a weed bed, a boulder, and the mouth where a stream comes in. Each is 0 to 1.
public enum Lie { None, Seam, Drop, Shade, Wood, Weed, Stone, Inlet, Lamp, Foam }

public struct Reading
{
    public float seam, drop, shade, wood, weed, stone, inlet, lamp, foam;

    readonly (Lie, float)[] All => new[] { (Lie.Seam, seam), (Lie.Drop, drop), (Lie.Shade, shade), (Lie.Wood, wood), (Lie.Weed, weed), (Lie.Stone, stone), (Lie.Inlet, inlet), (Lie.Lamp, lamp), (Lie.Foam, foam) };

    public readonly (Lie lie, float strength) Best
    {
        get
        {
            var best = (Lie.None, 0.3f); // less than that nobody would point at
            foreach (var (lie, v) in All) if (v > best.Item2) best = (lie, v);
            return best;
        }
    }

    /// How much sooner a fish comes to a fly or lure here than over open, even water: the best lie counts whole, the others a little.
    public readonly float Bites
    {
        get
        {
            float top = 0, sum = 0;
            foreach (var (_, v) in All) { top = Mathf.Max(top, v); sum += v; }
            return Mathf.Min(2.4f, 1 + 1.1f * top + 0.25f * (sum - top));
        }
    }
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

    /// From the height of the bottom round a place: the lip where a shallow, gently sloping bed breaks into a steep fall, in water not too shallow to hold a fish.
    /// An even slope, however steep, is no lip. Bottom above `level` is the bank, not a drop-off.
    public static float Drop(Func<Vector3, float> ground, Vector3 p, float depth, float level)
    {
        const float step = 1.5f;
        float here = ground(p), low = here;
        var down = Vector3.zero;
        for (int i = 0; i < 8; i++) { var d = Round(i, step); float g = ground(p + d); if (g < low) (low, down) = (g, d); }
        if (down == Vector3.zero) return 0;
        float behind = ground(p - down);
        if (behind > level - 0.1f) return 0;
        float steeper = ((here - low) - (behind - here)) / step; // metres per metre more fall on the deep side than on the shallow one
        return Ease(0.3f, 0.8f, steeper) * Ease(0.3f, 0.8f, depth);
    }

    /// From the trees standing within 5 m of the water there: one may do, two are plenty. Shade is worth most under a high sun, and nothing at night.
    public static float Shade(int trees, float sun) => Mathf.Min(1, trees / 2f) * Mathf.Lerp(0.5f, 1, sun) * (sun > 0 ? 1 : 0);

    /// From how thick the weed is there, 0 to 1: its edge holds fish, the middle of a thick bed only snags.
    public static float WeedEdge(float weeds) => Mathf.Min(Ease(0.05f, 0.3f, weeds), Ease(1, 0.6f, weeds));

    /// From the distance in metres to where a stream runs into still water.
    public static float Inlet(float far) => Ease(26, 8, far);

    /// Whether a lure hangs straight down from the rod tip, as when jigging: within some 1.5 m aside, or a third of the depth below the tip.
    public static bool Under(Vector3 tip, Vector3 lure) => new Vector2(tip.x - lure.x, tip.z - lure.z).magnitude < Mathf.Max(1.5f, 0.35f * (tip.y - lure.y));

    /// At night, from the distance in metres to a lantern standing by the water: small things gather in its light, and the bigger fish hunt at its edge, 2.5 to 6 m out.
    public static float LampEdge(float far) => Ease(1.2f, 2.5f, far) * Ease(8, 6, far);

    /// A lantern set down by water: whether there is water within 1.5 m of it (the edge the player sees), which way it lies, and the lit water
    /// out along that way where it first gets 0.6 m deep (at most 8 m out): there the fish gather and the bites come. `depth` is negative on land.
    public static bool LampWater(Func<Vector3, float> depth, Vector3 lamp, out Vector3 toward, out Vector3 spot)
    {
        (toward, spot) = (Vector3.zero, lamp);
        for (float r = 0.5f; r <= 1.5f && toward == Vector3.zero; r += 0.5f)
        {
            float best = 0.05f; // the way the water is deepest, which is the way the shore falls
            for (int a = 0; a < 24; a++)
            {
                var way = Quaternion.Euler(0, a * 15, 0) * Vector3.forward;
                float d = depth(lamp + way * r);
                if (d > best) (best, toward) = (d, way);
            }
        }
        if (toward == Vector3.zero) return false;
        float deepest = -1;
        for (float r = 1; r <= 8; r += 0.5f)
        {
            var p = lamp + toward * r;
            float d = depth(p);
            if (d > deepest) (deepest, spot) = (d, p);
            if (d >= 0.6f) break;
        }
        return true;
    }

    /// How much of the lit water a place is in: the ring 2.5 to 6 m round the lantern, and round the deep enough water its light reaches.
    public static float LampLit(Vector3 lamp, Vector3 spot, Vector3 p)
    {
        float ring = LampEdge(new Vector2(p.x - lamp.x, p.z - lamp.z).magnitude);
        float pool = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(3.5f, 6, new Vector2(p.x - spot.x, p.z - spot.z).magnitude));
        return Mathf.Max(ring, pool);
    }
}
