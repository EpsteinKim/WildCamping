using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// How the fire burns, apart from how it looks. Flame and Coals are 0 (none) to about 1 (three logs' worth).
public class FireSim
{
    [Serializable] public class Log
    {
        /// Caught: 0 not burning to 1 fully alight. Burnt: 0 fresh to 1 gone.
        public float Caught, Burnt;
        /// Rain in the wood, 0 to 1: it smokes, hisses and catches slowly until the fire has dried it.
        public float Wet;
    }

    public const int Most = 6;
    const float LogSeconds = 420, Step = 1 / 30f; // a log burns 7 minutes (72 by the game's clock at 260 s already): two skewers one after the other now finish over flame

    /// How warm one is after so many seconds with the hands held to it. It warms halfway only, and takes nothing away: food, tea and the bath do the rest.
    /// A wall behind the fire (ReflectorWall) throws back what went the other way: twice as quick, and a third further.
    public static float Warms(float level, float seconds, bool walled = false) => Mathf.Max(level, Mathf.Min(walled ? 0.65f : 0.5f, level + seconds / (walled ? 45 : 90)));

    public readonly List<Log> Logs = new();
    public bool Lit { get; private set; }
    /// It burns, but less than half a log is left: three minutes.
    public bool Low { get { float left = 0; foreach (var log in Logs) left += 1 - log.Burnt; return Lit && left < 0.5f; } }
    public float Flame { get; private set; }
    public float Coals { get; private set; }
    /// Seconds since it was lit; one taken up from a save is no longer young.
    public float Age { get; private set; } = 99;
    /// Twigs under the logs: 1 laid, 0 burnt away.
    public float Kindling { get; private set; } = 1;

    /// Rain that falls into it, 0 to 1. A big fire throws most of it back as steam.
    public float Rain;
    /// Share of its heat the rain takes now.
    public float Quenched => Rain * Mathf.Lerp(0.5f, 0.2f, (alight - 1) / 3);

    /// A flat stone lies over the edge of the coals.
    public bool Slab;
    /// Its temperature, and the water on it from 0 to 1. The shore has left it damp.
    public float SlabHeat = Air, SlabWet = Damp;

    const float Air = 15, Damp = 0.3f;

    float left, alight;

    /// All of it, for the save.
    [Serializable] public struct State { public List<Log> logs; public bool lit; public float flame, coals, kindling; public bool slab; public float slabHeat, slabWet; }

    public State Keep() => new() { logs = Logs.Select(l => new Log { Caught = l.Caught, Burnt = l.Burnt, Wet = l.Wet }).ToList(), lit = Lit, flame = Flame, coals = Coals, kindling = Kindling, slab = Slab, slabHeat = SlabHeat, slabWet = SlabWet };

    public void Restore(State s)
    {
        static float Share(float x, float most = 1) => float.IsFinite(x) ? Mathf.Clamp(x, 0, most) : 0;
        Logs.Clear();
        foreach (var l in (s.logs ?? new()).Take(Most)) if (l.Burnt < 1) Logs.Add(new Log { Caught = Share(l.Caught), Burnt = Share(l.Burnt), Wet = Share(l.Wet) });
        Age = 99;
        (Lit, Flame, Coals, Kindling, left) = (s.lit, Share(s.flame, 1.4f), Share(s.coals, 1.2f), Share(s.kindling), 0);
        // A save from before there was a stone has no heat for it.
        bool old = !(s.slabHeat > 0);
        (Slab, SlabHeat, SlabWet) = (s.slab && !old, old ? Air : Mathf.Min(s.slabHeat, 400), old ? Damp : Share(s.slabWet));
    }

    public bool Add()
    {
        if (Logs.Count >= Most) return false;
        Logs.Add(new Log());
        return true;
    }

    public bool Light()
    {
        if (Lit || Logs.Count == 0) return false;
        Lit = true;
        Age = 0;
        Kindling = Mathf.Max(Kindling, 0.35f); // without twigs, what bark and splinters lie around
        return true;
    }

    /// Dry twigs under the logs, before lighting or onto the coals.
    public void Lay() => Kindling = 1;

    public void Tick(float dt)
    {
        for (left += dt; left >= Step; left -= Step) Advance();
    }

    void Advance()
    {
        Warm();
        if (!Lit) return;
        Age += Step;
        if (Kindling > 0) Kindling = Mathf.Max(0, Kindling - Step / 35);
        float flame = 0.45f * Mathf.SmoothStep(0, 1, (1 - Kindling) * 12) * Mathf.SmoothStep(0, 1, Kindling * 4), bed = 0;
        float warmth = Flame + Coals, dry = 1 - Quenched;
        alight = 0;
        for (int i = Logs.Count - 1; i >= 0; i--)
        {
            var log = Logs[i];
            if (warmth > 0.1f)
            {
                log.Caught = Mathf.Min(1, log.Caught + Step / 14 * Mathf.Min(1, warmth * 2) * (0.5f + 0.5f * dry) * (1 - 0.65f * log.Wet));
                log.Wet = Mathf.Max(0, log.Wet - Step / 45 * Mathf.Min(1, warmth * 2));
            }
            alight += log.Caught;
            log.Burnt += log.Caught * Step / LogSeconds;
            flame += log.Caught * (1 - Mathf.SmoothStep(0, 1, (log.Burnt - 0.6f) / 0.4f)) / 3;
            bed += log.Caught * Mathf.SmoothStep(0, 1, log.Burnt * LogSeconds / 91) / 3; // the bed builds in its first minute and a half of burning, however long the log lasts (as at 260 s), so nothing heats slower
            if (log.Burnt >= 1) Logs.RemoveAt(i);
        }
        Flame = Mathf.MoveTowards(Flame, Mathf.Min(flame, 1.4f) * dry, Step / 4);
        // Coals build in half a minute and glow for minutes after the last flame.
        bed = Mathf.Min(bed, 1.2f) * (1 - 0.5f * Quenched);
        Coals += (bed - Coals) * Step / (bed > Coals ? 25 : 150 * dry);
        if (Kindling <= 0 && Flame < 0.01f && Coals < 0.04f) { Lit = false; Flame = Coals = 0; }
    }

    /// The stone takes minutes to get hot and longer to cool, so it cooks on over sunken flames. Water holds it near boiling until it is gone, and rain takes its heat.
    void Warm()
    {
        float to = Air + (Slab && Lit ? 200 * (Flame * 0.5f + Coals * 0.75f) : 0);
        SlabWet = Mathf.Min(1, SlabWet + Rain * Step / 12);
        float boiled = SlabWet < 0.002f && Rain == 0 ? SlabWet : SlabWet * Mathf.InverseLerp(45, 130, SlabHeat) * Step / 4;
        SlabWet -= boiled;
        SlabHeat -= boiled * 30;
        to -= SlabWet * Mathf.Max(0, to - 100) * 0.8f;
        SlabHeat += (to - SlabHeat) * Step / (to > SlabHeat ? 100 : Mathf.Lerp(260, 40, Rain));
    }

    /// Degrees by which the fire would warm a surface held there. `at` is measured from the top of the coals.
    public float HeatAt(Vector3 at, Vector3 normal)
    {
        var to = new Vector3(0, 0.12f, 0) - at;
        float far = to.magnitude, up = Mathf.Max(0, at.y), aside = new Vector2(at.x, at.z).magnitude;
        float glow = (Flame * 0.45f + Coals * 0.8f) * 0.09f / (far * far + 0.04f) * (0.25f + 0.75f * Mathf.Max(0, Vector3.Dot(normal, to / Mathf.Max(far, 0.01f))));
        float spread = 0.16f + 0.25f * up;
        float rising = (Flame + Coals * 0.5f) * Mathf.Exp(-aside * aside / (spread * spread)) / (0.4f + 2.2f * up) * (0.5f + 0.5f * Mathf.Max(0, -normal.y));
        return 135 * glow + 105 * rising;
    }
}
