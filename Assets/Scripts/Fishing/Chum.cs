using System;
using System.Collections.Generic;
using UnityEngine;

/// Groundbait (밑밥): handfuls of bait thrown on the water. Each sinks over a quarter of an hour into a cloud that draws fish to it for some
/// hours of the game's clock (a few real minutes), and drifts with the wind or the current. It changes only how soon fish come there, by the
/// route of Grounds, Appetite and Pressure: Factor is 1 wherever none lies, and at most Most. A little and often works; too much feeds them
/// full and they come slower than to clean water. Not saved: what lies in the water is gone when the journey is taken up again.
public static class Chum
{
    /// The most it speeds fish up, many handfuls or not.
    public const float Most = 1.45f;
    const float Sinks = 0.25f, Lasts = 1.5f, Gone = 4, Reach = 4, Fills = 2, FillReach = 6, Full = 3; // game hours, metres, handfuls

    struct Patch { public Vector2 at; public double from; public float amount; }
    static readonly List<Patch> patches = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Clear() => patches.Clear();

    public static int Count => patches.Count;

    /// Taking up a journey, or beginning one, finds clean water: it goes by the save's path as Pressure and Hint do, though nothing of it is kept.
    public static void Register() => Save.Part("chum", () => false, _ => Clear());

    /// A handful lands at `at` (the world) at the game's `clock`.
    public static void Throw(Vector3 at, double clock, float amount = 1) => patches.Add(new Patch { at = new Vector2(at.x, at.z), from = clock, amount = amount });

    /// Carried off: `flow(at)` in m/s at the water's top there, over `dt` real seconds. Old clouds are forgotten.
    public static void Drift(float dt, double clock, Func<Vector2, Vector2> flow)
    {
        for (int i = patches.Count - 1; i >= 0; i--)
        {
            var p = patches[i];
            if (clock - p.from > Gone || clock < p.from) { patches.RemoveAt(i); continue; } // from a later clock: a journey left behind
            p.at += flow(p.at) * dt;
            patches[i] = p;
        }
    }

    /// How strong the cloud is at a place, 0 for none: rising while it sinks, then fading.
    public static float Cloud(Vector3 at, double clock)
    {
        float s = 0;
        foreach (var p in patches)
        {
            float age = (float)(clock - p.from);
            if (age < 0 || age > Gone) continue;
            float d = Vector2.Distance(p.at, new Vector2(at.x, at.z));
            s += p.amount * Mathf.SmoothStep(0, 1, age / Sinks) * Mathf.Exp(-age / Lasts) * Mathf.Exp(-(d / Reach) * (d / Reach));
        }
        return s;
    }

    /// The strongest cloud within `within` metres of `near` (the place of its middle), and how strong it is there; false for none.
    public static bool Strongest(Vector3 near, float within, double clock, out Vector3 at, out float strength)
    {
        (at, strength) = (default, 0);
        foreach (var p in patches)
        {
            var here = new Vector3(p.at.x, 0, p.at.y);
            if (Vector2.Distance(p.at, new Vector2(near.x, near.z)) > within) continue;
            float s = Cloud(here, clock);
            if (s > strength) (at, strength) = (here, s);
        }
        return strength > 0;
    }

    /// How full the fish there are of it: what was thrown lately, sunk or not.
    public static float Fed(Vector3 at, double clock)
    {
        float f = 0;
        foreach (var p in patches)
        {
            float age = (float)(clock - p.from);
            if (age < 0 || age > Gone) continue;
            float d = Vector2.Distance(p.at, new Vector2(at.x, at.z));
            f += p.amount * Mathf.Exp(-age / Fills) * Mathf.Exp(-(d / FillReach) * (d / FillReach));
        }
        return f;
    }

    /// Times how soon fish come to a bait at `at`: 1 where none lies, up to Most in a good cloud, under 1 (down to a half) where they are fed full.
    public static float Factor(Vector3 at, double clock)
    {
        if (patches.Count == 0) return 1;
        float drawn = 1 + (Most - 1) * (1 - Mathf.Exp(-Cloud(at, clock))), fed = Fed(at, clock);
        return drawn * (fed <= Full ? 1 : Mathf.Max(0.5f, 1 - 0.15f * (fed - Full)));
    }
}
