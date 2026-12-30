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
    /// Metres from the fly back to the line that frightens (Angler.LineAt), as the leader lies in the moment it comes down, which decides: that it lies straight 1.4 s later, 2.69 m, changed nothing in NoonTests (method, RodProbe).
    public const float Reach = 1.96f;
    /// Metres to where a first cast lies, thrown when the line is straight behind (the same measure).
    public const float Cast = 9.9f; // 9.4 until the leader turned over and the stroke went along its plane (RodFlyAim, 22-rods-flyaim)
    const float Falls = 10, Settles = 0.8f; // m/s at which float and lure come down; seconds before what has come down is looked at
    const float Step = 0.25f, Even = 0.15f; // Even: a rise in half a metre that nobody minds standing on

    /// Whether what comes down there passes through the fish's window before anything of it has frightened the fish. `nearest`: how close it comes, flat. `flow`: the surface's current in m/s. `shy`: as Species.shy.
    public static bool Passes(Rig rig, float shy, Vector3 lands, Vector3 stand, Vector3 fish, Vector3 face, Func<Vector3, Vector3> flow, out float nearest)
    {
        nearest = Flat(lands - fish);
        if (rig != Rig.Fly && Wary.Splash(nearest, Falls, shy) > Wary.Uneasy) return false;
        bool passes = false;
        float gone = 0;
        var p = lands;
        for (int i = 0; i < 40; i++)
        {
            if (rig == Rig.Fly && !passes && Wary.Line(ToLine(fish, stand, p), shy) > Wary.Uneasy) return false;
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

    /// Where to stand and where to throw, `least` to `most` metres off and best at `best`. A first fly cast goes `best` metres and no less, so there one stands up to two metres farther back than `stand` (a metre and a half while it went 9.4), until the
    /// ring is that far off: from nearer the line itself came down over the fish (walk/494). Reckoned a ring at a time, for all at once takes some 10 ms: the last one given is the answer, null where nothing passes.
    /// `open`: 0 where the water is not deep and free enough to throw at, up to 1 where nothing stands in the ring at all. `stands`: whether one can stand there and throw to that ring.
    /// `steep`: how far the ground rises or falls there in half a metre. From a slope one steps aside too, when it is flatter there and passes as well.
    public static IEnumerable<(Vector3 stand, Vector3 lands)?> From(Rig rig, float shy, Vector3 stand, Vector3 fish, Vector3 face, float least, float most, float best, Func<Vector3, Vector3> flow, Func<Vector3, float> open, Func<Vector3, float> steep, Func<Vector3, Vector3, bool> stands)
    {
        (Vector3, Vector3)? found = null;
        float off = 99, tilt = 0; // of the one found: the less the better; how steep beyond Even
        Vector3 away = Level(stand - fish).normalized, across = Vector3.Cross(Vector3.up, face).normalized;
        var beside = Vector3.Cross(Vector3.up, away);
        for (int row = 0; row < 3; row++)
        for (float back = 0; back < (rig == Rig.Fly ? 2.1f : 0.1f); back += Step)
        {
            float left = row == 0 ? 0 : row == 1 ? -0.75f : 0.75f;
            var at = stand + away * back + beside * left;
            float lean = Mathf.Max(0, steep(at) - Even);
            if (row > 0 && (found == null || lean > tilt - 0.05f)) continue; // aside only for flatter ground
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
                    if (Passes(rig, shy, p, at, fish, face, flow, out float nearest))
                    {
                        float now = 1 - 0.4f * nearest - 0.3f * Mathf.Abs(far - best);
                        for (int i = 0; i < 4 && now + 5 - i > worth; i++) if (Passes(rig, shy, p + (i < 2 ? face : across) * (i % 2 == 0 ? Error : -Error), at, fish, face, flow, out _)) now++;
                        if (now + 1 > worth && open(p) is > 0 and var free && now + free > worth) (worth, lands) = (now + free, p);
                    }
                    yield return found;
                }
            }
            float now_ = Mathf.Abs(Flat(lands - at) - best) + 2 * lean - 0.3f * worth;
            if (worth > 0 && now_ < off && (back == 0 && row == 0 || stands(at, lands))) (off, tilt, found) = (now_, lean, (at, lands));
        }
        yield return found;
    }

    static float ToLine(Vector3 fish, Vector3 stand, Vector3 fly)
    {
        var way = Level(fly - stand);
        float length = way.magnitude - Reach;
        if (length <= 0) return 9;
        way.Normalize();
        var to = Level(fish - stand);
        return (to - way * Mathf.Clamp(Vector3.Dot(to, way), 0, length)).magnitude;
    }

    static Vector3 Level(Vector3 v) { v.y = 0; return v; }
    static float Flat(Vector3 v) => Level(v).magnitude;
}
