using System;
using UnityEngine;

/// Where to throw to a fish that has been seen, so that the current, or the line wound in, brings it before that fish: looked for back up the current from the fish, by the same reach and the same
/// frights as Holding asks (Wary), with room for a beginner's error. For the mark only: what the fish does is not changed here.
public static class Lead
{
    /// In the order of Tackle.
    public enum Rig { Float, Fly, Lure }

    public const float Error = 0.7f;                // metres a throw at the ring goes astray
    const float Leader = FlyLine.LeaderPieces * FlyLine.Piece, Falls = 10, Shy = 0.6f, Settles = 0.8f; // metres of the fly line's end that frighten nothing (Angler.LineAt); m/s at which float and lure come down; as shy as a brook's trout; seconds before what has come down is looked at
    const float Step = 0.25f;

    /// Whether what comes down there passes through the fish's window before anything of it has frightened the fish. `nearest`: how close it comes, flat. `flow`: the surface's current in m/s.
    public static bool Passes(Rig rig, Vector3 lands, Vector3 stand, Vector3 fish, Vector3 face, Func<Vector3, Vector3> flow, out float nearest)
    {
        nearest = Flat(lands - fish);
        if (rig != Rig.Fly && Wary.Splash(nearest, Falls, Shy) > Wary.Uneasy) return false;
        bool passes = false;
        float gone = 0;
        var p = lands;
        for (int i = 0; i < 40; i++)
        {
            if (rig == Rig.Fly && !passes && Wary.Line(ToLine(fish, stand, p), Shy) > Wary.Uneasy) return false;
            nearest = Mathf.Min(nearest, Flat(p - fish));
            if (gone >= Settles) passes |= rig == Rig.Fly ? Wary.InLane(p - fish, face) : rig == Rig.Lure ? Wary.ToLure(Habit.Current, 1, Flat(p - fish)) == Lured.Follows : Flat(p - fish) < Wary.Notices - 0.5f; // the hook hangs lower than the float
            var way = rig == Rig.Lure ? Level(stand - p) : Level(flow(p));
            float pace = rig == Rig.Lure ? 0.7f : way.magnitude;
            if (pace < 0.02f || rig == Rig.Lure && way.magnitude < 1) break; // still water, or wound in to the feet
            p += way.normalized * Step;
            gone += Step / pace;
        }
        return passes;
    }

    /// The place to throw at from `stand`, `least` to `most` metres off and best at `best`; null where nothing passes. `open`: water deep and free enough to throw at.
    public static Vector3? Above(Rig rig, Vector3 stand, Vector3 fish, Vector3 face, float least, float most, float best, Func<Vector3, Vector3> flow, Func<Vector3, bool> open)
    {
        Vector3? found = null;
        float worth = 0;
        var across = Vector3.Cross(Vector3.up, face).normalized;
        for (float aside = -0.6f; aside < 0.7f; aside += 0.2f)
        {
            var p = fish + across * aside;
            for (float up = Step; up < 5; up += Step)
            {
                var back = Level(flow(p));
                if (back.sqrMagnitude < 1e-4f) break;
                p -= back.normalized * Step;
                float far = Flat(p - stand);
                if (up < 0.9f || far < least || far > most || !Passes(rig, p, stand, fish, face, flow, out float nearest)) continue;
                float now = 1 - 0.4f * nearest - 0.3f * Mathf.Abs(far - best);
                for (int i = 0; i < 4; i++) if (Passes(rig, p + (i < 2 ? face : across) * (i % 2 == 0 ? Error : -Error), stand, fish, face, flow, out _)) now++;
                if (now > worth && open(p)) (worth, found) = (now, p);
            }
        }
        return found;
    }

    /// The same, and the place to stand: a first fly cast goes `best` metres and no less, so one stands up to a metre and a half farther back, until the ring is that far off. From nearer the line itself came down over the fish (walk/494).
    /// `stands`: whether one can stand there and throw to that ring.
    public static (Vector3 stand, Vector3 lands)? From(Rig rig, Vector3 stand, Vector3 fish, Vector3 face, float least, float most, float best, Func<Vector3, Vector3> flow, Func<Vector3, bool> open, Func<Vector3, Vector3, bool> stands)
    {
        (Vector3, Vector3)? found = null;
        float off = 99;
        var away = Level(stand - fish).normalized;
        for (float back = 0; back < (rig == Rig.Fly ? 1.6f : 0.1f); back += Step)
            if (stand + away * back is var at && Above(rig, at, fish, face, least, most, best, flow, open) is { } lands && Mathf.Abs(Flat(lands - at) - best) is var now && now < off && (back == 0 || stands(at, lands))) (off, found) = (now, (at, lands));
        return found;
    }

    static float ToLine(Vector3 fish, Vector3 stand, Vector3 fly)
    {
        var way = Level(fly - stand);
        float length = way.magnitude - Leader;
        if (length <= 0) return 9;
        way.Normalize();
        var to = Level(fish - stand);
        return (to - way * Mathf.Clamp(Vector3.Dot(to, way), 0, length)).magnitude;
    }

    static Vector3 Level(Vector3 v) { v.y = 0; return v; }
    static float Flat(Vector3 v) => Level(v).magnitude;
}
