using UnityEngine;

/// How a kind spends its time where it can be seen.
public enum Habit { Cruise, Nose, Still, Current }

public enum Lured { Ignores, Follows, Darts, Flees }

/// What fish that can be seen make of steps, splashes and a bait. Numbers only; Holding moves the fish.
/// Alarm runs from 0 to 1: from Uneasy on a fish looks at nothing but the danger, at 1 it bolts.
public static class Wary
{
    public const float Uneasy = 0.4f;
    /// Metres from which one notices a bait that lies or drifts.
    public const float Notices = 4.5f;

    public static Habit HabitOf(Species s, Waters waters) =>
        (waters & Waters.Stream) != 0 ? Habit.Current : s.nature.wedges > 0.7f ? Habit.Still : s.nature.lifts ? Habit.Nose : Habit.Cruise;

    /// How many keep together. `roll` from 0 to 1.
    public static int Together(Habit habit, float roll) => habit switch { Habit.Nose => 2 + (int)(roll * 2.99f), Habit.Cruise => roll < 0.35f ? 2 : 1, _ => 1 };

    /// Whether a kind would stand at such a place: each has its own cover on the lake, and small clear waters are cover enough.
    public static bool Suits(Habit habit, Waters waters, float weeds, float timber, float stones, float edge)
    {
        if ((waters & Waters.Lake) == 0) return true;
        return habit switch
        {
            Habit.Nose => weeds > 0.3f,
            Habit.Still => stones > 0.3f || (waters & Waters.Rocks) != 0,
            _ => timber > 0.2f || edge > 0.4f || weeds > 0.5f || (waters & Waters.Bay) != 0,
        };
    }

    /// Alarm per second from someone who moves at `pace` m/s so many metres away. Standing still one is a tree, until close by.
    public static float Steps(float away, float pace, float shy) => 4 * Mathf.Clamp01(1 - away / (1.5f + pace * (1.8f + shy)));

    /// Alarm per second from a shadow that lies over the fish; one that does not move soon counts as shade.
    public static float Shade(float pace, float shy) => Mathf.Clamp01(pace / 0.6f) * (1.2f + 1.5f * shy);

    /// Alarm at once from a float that comes down at `speed` m/s.
    public static float Splash(float away, float speed, float shy) => Mathf.Clamp01(1.4f - away / (0.35f + speed * (0.16f + 0.08f * shy)));

    /// Alarm at once from a fly line that falls on the water or drifts over the fish.
    public static float Line(float away, float shy) => Mathf.Clamp01((1 - away / 0.9f) * (1.2f + shy));

    /// Whether a fly that drifts comes down the lane of a fish that looks up the current. `to`: from the fish to the fly.
    public static bool InLane(Vector3 to, Vector3 facing)
    {
        to.y = facing.y = 0;
        float ahead = Vector3.Dot(to, facing.normalized);
        return ahead is > -0.2f and < 3.2f && (to - facing.normalized * ahead).magnitude < 0.9f;
    }

    /// What a fish does about a lure that runs past so many metres away.
    public static Lured ToLure(Habit habit, float taste, float away) =>
        taste <= 0.05f ? away < 2 ? Lured.Flees : Lured.Ignores
        : habit == Habit.Still ? away < 1.6f ? Lured.Darts : Lured.Ignores
        : away < 3 ? Lured.Follows : Lured.Ignores;

    /// The chance that a fish that has noticed a bait swims up to it.
    public static float Comes(float taste, float appetite, float alarm) => alarm > Uneasy ? 0 : Mathf.Clamp(taste * (0.35f + 0.4f * appetite), 0, 0.95f);

    /// How well a fish under the water stands out to an eye above it, 0 lost in the glare to 1 plain to see: what comes up from it against what the surface reflects.
    /// `sunward` points at the sun (zero by night), `sun` is the share of it that gets through the cloud, `rough` 0 glassy to 1 broken by wind or current,
    /// `dark` that the reflected view falls on a bank or trees rather than the sky.
    /// `moon`: moonlight by night, 0 to about 0.2 (a full moon); it shows a fish in clear shallow water faintly, a lamp far better.
    public static float Sight(Vector3 eye, Vector3 fish, float surface, Vector3 sunward, float sun, float rough, bool dark, float lamp = 0, float moon = 0)
    {
        if (eye.y <= surface + 0.05f) return 1;
        var through = eye + (fish - eye) * ((eye.y - surface) / Mathf.Max(eye.y - fish.y, 1e-3f));
        var look = (through - eye).normalized;
        float cosI = Mathf.Clamp(-look.y, 0.02f, 1), mirror = 0.02f + 0.98f * Mathf.Pow(1 - cosI, 5);
        var reflected = new Vector3(look.x, -look.y, look.z);
        // `lamp`: lamplight on the water over the fish, 0 to 1; by night that is all there is to see it by.
        float up = Mathf.Max(0, sunward.y), day = Mathf.Clamp01(up * 4), light = Mathf.Max(Mathf.Max(day * (0.45f + 0.55f * sun), 0.75f * lamp), moon * (1 - day)) + 0.03f;
        float toward = up > 0 ? Mathf.Max(0, Vector3.Dot(reflected, sunward)) : 0;
        float sky = (dark ? 0.12f : 0.55f + 0.45f * toward * sun) * (0.2f + 0.8f * Mathf.Clamp01(day + 0.1f));
        float glint = up > 0 ? sun * Mathf.Pow(toward, 60 - 52 * rough) * (8 - 6 * rough) : 0;
        float sinR = Mathf.Sqrt(1 - cosI * cosI) / 1.33f, path = Mathf.Max(0, surface - fish.y) / Mathf.Sqrt(1 - sinR * sinR);
        float signal = light * Mathf.Exp(-path / 2.5f) * (1 - mirror) * (1 - 0.7f * rough) * 0.5f;
        return signal / (signal + 1.5f * mirror * (sky + glint) + 0.04f);
    }

    // Weather on the fish in sight. Appetite already says how gladly they feed before, in and after rain; these say where they lie and what they see.

    /// 0 to 1: how broken the surface of still water is, by wind (m/s) and rain. Through a broken surface a fish sees little of a walker.
    public static float Ripple(float wind, float rain) => Mathf.Clamp01(wind / 6 + rain * 0.6f);

    /// Times the alarm a walker raises: a rippled surface hides him, brown water after rain hides him more.
    public static float Unseen(float ripple, float spate) => (1 - 0.5f * ripple) * (1 - 0.6f * spate);

    /// 0 to 1: a cold morning after a clear night, before the sun has warmed the shallows. `hour` 0 to 24, `cloud` the low cloud of the night.
    public static float Cold(float hour, float cloud) => Mathf.Clamp01(Mathf.Min((hour - 4) / 1.5f, (9.5f - hour) / 2)) * (1 - cloud);

    /// How big a fish is for its kind, 0 the smallest that is met to 1 the largest.
    public static float Bigness(Species s, float kg)
    {
        float least = float.MaxValue, most = 0;
        foreach (var h in s.haunts) { least = Mathf.Min(least, h.small); most = Mathf.Max(most, h.large); }
        return most > least ? Mathf.Clamp01((kg - least) / (most - least)) : 0;
    }

    // A big fish got big by being careful. Under a high sun (`glare` 0 to 1, Appetite.Glare) it lies deep by its cover, notices a walker sooner
    // and is hard to tempt; at dawn, dusk and by night it comes up and is the boldest of them.

    /// Times the alarm a walker raises in it.
    public static float BigShy(float big, float glare) => 1 + 0.8f * big * (0.4f + 0.6f * glare);

    /// Times the chance that it comes to a fly or a lure and takes it.
    public static float BigTakes(float big, float glare) => Mathf.Lerp(1, 0.55f, big * glare) * (1 + 0.3f * big * (1 - glare));

    /// Share of the depth it keeps further down, and how far it strays from its lie, times the usual.
    public static float BigDeeper(float big, float glare) => 0.35f * big * glare;
    public static float BigStrays(float big, float glare) => 1 - 0.65f * big * (0.3f + 0.7f * glare);

    /// The chance that it takes it once it has looked, and does not turn away.
    public static float Takes(float taste, float appetite, float shy) => Mathf.Clamp(taste * (0.3f + 0.3f * appetite) * (1 - 0.35f * shy), 0, 0.9f);
}
