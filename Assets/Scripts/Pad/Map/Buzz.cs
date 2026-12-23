using UnityEngine;

/// Something felt once through the pad.
public enum Kick { Nibble, Soft, Tick, Bottom, Taut, Take, Knock, Bump, Strike, Leap, Snag, Freed, Snap, Landed, Oar, Split, Wedged, Missed, Grab, Hammer, Slip, Knocked, Fall, Death }

/// The shapes of the rumble, as motor speeds from 0 to 1: low is the heavy motor, high the fine one. No devices here.
public static class Buzz
{
    /// How strong each motor starts, for how long, and whether it stops dead instead of fading.
    public static (float low, float high, float seconds, bool hard) Of(Kick k) => k switch
    {
        Kick.Nibble => (0, 0.2f, 0.06f, false),     // the float is touched
        Kick.Soft => (0.12f, 0.45f, 0.1f, false),   // a soft take: more than a nudge, far less than a knock
        Kick.Tick => (0, 0.9f, 0.04f, true),        // a jig taken on the drop: sharp and short
        Kick.Bottom => (0.45f, 0.1f, 0.12f, false), // the anchor stone on the ground
        Kick.Taut => (0.55f, 0.05f, 0.3f, false),   // its rope comes tight and the boat swings to it
        Kick.Take => (0.35f, 0.3f, 0.2f, false),    // it goes under
        Kick.Knock => (0.6f, 0.5f, 0.15f, false),   // a fish hits the lure
        Kick.Bump => (0.1f, 0.3f, 0.07f, false),    // a fish nudges it
        Kick.Strike => (0.8f, 0.5f, 0.25f, false),  // the hook goes home
        Kick.Leap => (0.2f, 0.55f, 0.2f, false),
        Kick.Snag => (1, 0.25f, 0.14f, true),       // a dead stop
        Kick.Freed => (0, 0.7f, 0.07f, false),      // a pop
        Kick.Snap => (0.9f, 1, 0.09f, true),
        Kick.Landed => (0.3f, 0.15f, 0.4f, false),
        Kick.Oar => (0.35f, 0.05f, 0.35f, false),
        Kick.Split => (0.8f, 0.6f, 0.16f, false),
        Kick.Wedged => (0.5f, 0.3f, 0.12f, true),
        Kick.Missed => (0.15f, 0.1f, 0.1f, false),
        Kick.Grab => (0.12f, 0.35f, 0.07f, false),  // a hand closes on rock
        Kick.Hammer => (0.2f, 0.6f, 0.06f, true),
        Kick.Slip => (0.4f, 0.7f, 0.25f, false),
        Kick.Knocked => (0.6f, 0.3f, 0.15f, false), // the body hits rock
        Kick.Fall => (1, 0.6f, 0.35f, false),
        Kick.Death => (1, 1, 0.5f, false),
        _ => (0, 0, 0, false),
    };

    /// 1 at the start of a kick, 0 at its end.
    public static float Fade(float age, float seconds, bool hard) => age >= seconds || age < 0 ? 0 : hard ? 1 : (1 - age / seconds) * (1 - age / seconds);

    /// A fish on the line. `load` is the tension over the breaking load; the kind is in its weight and how it fights:
    /// a heavy fish pulls slowly on the low motor, a small one buzzes finely, one that keeps to the ground shakes its head hard and short.
    /// `nod`, from Angler.Nod, when there is one: the slow pull goes with the nods the rod's tip shows instead of a beat of its own.
    public static Vector2 Fight(float load, float time, float kg, float wriggle, bool hugs, float pace, float nod = float.NaN)
    {
        load = Mathf.Clamp01(load);
        float heavy = Mathf.Clamp01(kg / 4), size = Mathf.Lerp(0.3f, 1, Mathf.Clamp01(kg / 0.6f));
        float low = load * (0.15f + 0.7f * heavy) * (float.IsNaN(nod) ? 0.75f + 0.25f * Mathf.Sin(time * Mathf.PI * 2 * 0.4f * pace) : 0.7f + 0.45f * nod);
        float rate = Mathf.Lerp(16, 5, Mathf.Clamp01(kg / 2));
        float beat = Mathf.Repeat(time * rate, 1) < 0.35f ? 1 : 0.25f;
        float bursts = hugs ? Mathf.Repeat(time * 0.8f, 1) < 0.4f ? 1 : 0.15f : 1;
        float high = wriggle * (hugs ? 1.5f : 1) * size * (1 - 0.7f * heavy) * (0.3f + 0.7f * load) * beat * bursts;
        return new Vector2(Mathf.Clamp01(low), Mathf.Clamp01(high));
    }

    /// The drag giving line, `speed` in m/s: a light, even buzz on the fine motor, as the spool's clicks run together.
    public static Vector2 Drag(float speed) => new(0, 0.16f * Mathf.Clamp01(speed / 0.3f));

    /// The line shudders when it is about to go.
    public static Vector2 Warning(float load, float time)
    {
        float near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.8f, 1, load));
        return new Vector2(0.5f * near, near * (Mathf.Repeat(time * 12, 1) < 0.5f ? 1 : 0.3f));
    }

    /// The line slicing through the water as a fish tears it along, `speed` in m/s: a faint hiss on the fine motor, under the fight.
    public static Vector2 Cut(float speed) => new(0, 0.12f * Mathf.Clamp01((speed - 0.6f) / 3));

    /// Whether a rope is tight: it must sag half a metre before it counts as slack again, so the waves do not kick it over and over.
    public static bool Taut(bool was, float slack) => slack < (was ? 0.5f : 0.1f);

    /// What the motors get: the stronger of all, times the player's setting.
    public static Vector2 Mix(Vector2 a, Vector2 b) => Vector2.Max(a, b);
}
