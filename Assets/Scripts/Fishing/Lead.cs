using System;
using System.Collections.Generic;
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
            if (passes && Vector3.Dot(p - fish, face) < 0 || Vector3.Dot(p - fish, face) < -Wary.Notices) break; // by, and it comes no nearer
            if (gone >= Settles) passes |= rig == Rig.Fly ? Wary.InLane(p - fish, face) : rig == Rig.Lure ? Wary.ToLure(Habit.Current, 1, Flat(p - fish)) == Lured.Follows : Flat(p - fish) < Wary.Notices - 0.5f; // the hook hangs lower than the float
            var way = rig == Rig.Lure ? Level(stand - p) : Level(flow(p));
            float pace = rig == Rig.Lure ? 0.7f : way.magnitude;
            if (pace < 0.02f || rig == Rig.Lure && way.magnitude < 1) break; // still water, or wound in to the feet
            p += way.normalized * Step;
            gone += Step / pace;
        }
        return passes;
    }

    /// Where to stand and where to throw, `least` to `most` metres off and best at `best`. A first fly cast goes `best` metres and no less, so there one stands up to a metre and a half farther back than `stand`, until the
    /// ring is that far off: from nearer the line itself came down over the fish (walk/494). Reckoned a ring at a time, for all at once takes some 10 ms: the last one given is the answer, null where nothing passes.
    /// `open`: water deep and free enough to throw at. `stands`: whether one can stand there and throw to that ring.
    public static IEnumerable<(Vector3 stand, Vector3 lands)?> From(Rig rig, Vector3 stand, Vector3 fish, Vector3 face, float least, float most, float best, Func<Vector3, Vector3> flow, Func<Vector3, bool> open, Func<Vector3, Vector3, bool> stands)
    {
        (Vector3, Vector3)? found = null;
        float off = 99;
        Vector3 away = Level(stand - fish).normalized, across = Vector3.Cross(Vector3.up, face).normalized;
        for (float back = 0; back < (rig == Rig.Fly ? 1.6f : 0.1f); back += Step)
        {
            var at = stand + away * back;
            var lands = fish;
            float worth = 0;
            for (float aside = -0.6f; aside < 0.7f; aside += 0.2f)
            {
                var p = fish + across * aside;
                for (float up = Step; up < 5; up += Step)
                {
                    var upstream = Level(flow(p));
                    if (upstream.sqrMagnitude < 1e-4f) break;
                    p -= upstream.normalized * Step;
                    float far = Flat(p - at);
                    if (up < 0.9f || far < least || far > most) continue;
                    if (Passes(rig, p, at, fish, face, flow, out float nearest))
                    {
                        float now = 1 - 0.4f * nearest - 0.3f * Mathf.Abs(far - best);
                        for (int i = 0; i < 4 && now + 4 - i > worth; i++) if (Passes(rig, p + (i < 2 ? face : across) * (i % 2 == 0 ? Error : -Error), at, fish, face, flow, out _)) now++;
                        if (now > worth && open(p)) (worth, lands) = (now, p);
                    }
                    yield return found;
                }
            }
            float astray = Mathf.Abs(Flat(lands - at) - best);
            if (worth > 0 && astray < off && (back == 0 || stands(at, lands))) (off, found) = (astray, (at, lands));
        }
        yield return found;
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
