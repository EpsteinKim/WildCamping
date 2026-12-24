using UnityEngine;

/// The line a bait follows when it is threaded round a hook: along the wire, and free at both ends.
public static class BaitLine
{
    public const int Points = 40;
    /// Of the bait's length: the free end the hook goes in behind, how much is drawn onto the hook, and where the fingers hold it.
    public const float In = 0.15f, On = 0.5f, Held = 0.86f;

    /// How far a bait of this length is drawn onto a hook with this shank: round the bend and some way up; a short one until its middle lies in the bend, and the point comes out again.
    public static float Room(float size, float length) => Mathf.Min(1.6f * size, Mathf.Max(On * length, Mathf.Min(0.72f * size + 0.35f * length, 1.3f * size)));

    /// On a hook as Tube.Hook has it (eye at the origin, shank along -z, point up), `s` metres back from the point along the wire; and which way the wire runs there, away from the point.
    public static (Vector3 at, Vector3 way) Wire(float size, float s)
    {
        float leg = 0.28f * size, r = 0.28f * size, bend = Mathf.PI * r;
        if (s < leg) return (new Vector3(0, 2 * r, -0.72f * size - s), Vector3.back);
        if (s < leg + bend) { float a = (s - leg) / r; return (new Vector3(0, r + r * Mathf.Cos(a), -size - r * Mathf.Sin(a)), new Vector3(0, -Mathf.Sin(a), -Mathf.Cos(a))); }
        return (new Vector3(0, 0, -size + s - leg - bend), Vector3.forward);
    }

    /// Of a grasshopper's length from its tail: behind the shield of its neck, where the hook goes through, and where the fingers hold it, by belly and wings.
    public const float Collar = 0.64f, Grasp = 0.3f;
    /// The lowest place of the bend, in metres back from the point; there it hangs.
    public static float Seat(float size) => (0.28f + 0.14f * Mathf.PI) * size;

    /// What does not bend stays straight across the wire, `s` metres back from the point, its tail to the outside; in the hook's space. Returns where its back is.
    public static Vector3 Skewer(Vector3[] line, float size, float length, float s)
    {
        var (at, way) = Wire(size, s);
        var tail = Vector3.Cross(Vector3.right, way);
        for (int k = 0; k < Points; k++) line[k] = at + tail * (length * (Collar - k / (Points - 1f)));
        return -way;
    }

    /// An end that hangs free from `at`, setting out along `way` and falling over towards `down`; `limp` 1 for a worm. It writhes with `time`. Every step is `step` long.
    public static void Hang(Vector3[] line, int first, int last, Vector3 at, Vector3 way, Vector3 down, float step, float limp, float time)
    {
        int by = last < first ? -1 : 1;
        var side = Vector3.Cross(down, way);
        side = (side.sqrMagnitude > 1e-4f ? side : Vector3.Cross(down, Vector3.one)).normalized;
        var front = Vector3.Cross(side, down);
        way = way.normalized;
        for (int k = first; k != last + by; k += by)
        {
            line[k] = at;
            float wave = k * 0.42f * by;
            way = (way + (down * 90 + (side * Mathf.Sin(time * 2.9f - wave) + front * Mathf.Sin(time * 2.1f - wave * 1.3f + 1)) * 130) * (step * limp)).normalized;
            at += way * step;
        }
    }

    /// The bait with `drawn` metres of it on the hook, both ends free; in the hook's space, and `down` too.
    public static void OnHook(Vector3[] line, float size, float length, float drawn, Vector3 down, float limp, float time)
    {
        float step = length / (Points - 1), end = In * length + drawn;
        int a = Mathf.CeilToInt(In * length / step), b = Mathf.Min(Points - 1, Mathf.FloorToInt(end / step));
        for (int k = a; k <= b; k++) line[k] = Wire(size, end - k * step).at;
        var (hole, way) = Wire(size, drawn);
        // Behind the hole the wire leaves the bait sideways, on the outside of the bend.
        var away = Vector3.Cross(Vector3.right, way);
        Hang(line, a - 1, 0, hole + (way + away * 0.6f).normalized * (In * length - (a - 1) * step), way + away * 0.6f, down, step, limp, time);
        if (b < Points - 1) Hang(line, b + 1, Points - 1, Wire(size, 0).at + Vector3.forward * ((b + 1) * step - end), Vector3.forward, down, step, limp, time + 5);
    }
}
