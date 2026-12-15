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
    }

    public const int Most = 6;
    const float LogSeconds = 260, Step = 1 / 30f;

    public readonly List<Log> Logs = new();
    public bool Lit { get; private set; }
    public float Flame { get; private set; }
    public float Coals { get; private set; }
    /// Twigs under the logs: 1 laid, 0 burnt away.
    public float Kindling { get; private set; } = 1;

    /// Rain that falls into it, 0 to 1. A big fire throws most of it back as steam.
    public float Rain;
    /// Share of its heat the rain takes now.
    public float Quenched => Rain * Mathf.Lerp(0.5f, 0.2f, (alight - 1) / 3);

    float left, alight;

    /// All of it, for the save.
    [Serializable] public struct State { public List<Log> logs; public bool lit; public float flame, coals, kindling; }

    public State Keep() => new() { logs = Logs.Select(l => new Log { Caught = l.Caught, Burnt = l.Burnt }).ToList(), lit = Lit, flame = Flame, coals = Coals, kindling = Kindling };

    public void Restore(State s)
    {
        static float Share(float x, float most = 1) => float.IsFinite(x) ? Mathf.Clamp(x, 0, most) : 0;
        Logs.Clear();
        foreach (var l in (s.logs ?? new()).Take(Most)) if (l.Burnt < 1) Logs.Add(new Log { Caught = Share(l.Caught), Burnt = Share(l.Burnt) });
        (Lit, Flame, Coals, Kindling, left) = (s.lit, Share(s.flame, 1.4f), Share(s.coals, 1.2f), Share(s.kindling), 0);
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
        if (!Lit) return;
        if (Kindling > 0) Kindling = Mathf.Max(0, Kindling - Step / 35);
        float flame = 0.45f * Mathf.SmoothStep(0, 1, (1 - Kindling) * 12) * Mathf.SmoothStep(0, 1, Kindling * 4), bed = 0;
        float warmth = Flame + Coals, dry = 1 - Quenched;
        alight = 0;
        for (int i = Logs.Count - 1; i >= 0; i--)
        {
            var log = Logs[i];
            if (warmth > 0.1f) log.Caught = Mathf.Min(1, log.Caught + Step / 14 * Mathf.Min(1, warmth * 2) * (0.5f + 0.5f * dry));
            alight += log.Caught;
            log.Burnt += log.Caught * Step / LogSeconds;
            flame += log.Caught * (1 - Mathf.SmoothStep(0, 1, (log.Burnt - 0.6f) / 0.4f)) / 3;
            bed += log.Caught * Mathf.SmoothStep(0, 1, log.Burnt / 0.35f) / 3;
            if (log.Burnt >= 1) Logs.RemoveAt(i);
        }
        Flame = Mathf.MoveTowards(Flame, Mathf.Min(flame, 1.4f) * dry, Step / 4);
        // Coals build in half a minute and glow for minutes after the last flame.
        bed = Mathf.Min(bed, 1.2f) * (1 - 0.5f * Quenched);
        Coals += (bed - Coals) * Step / (bed > Coals ? 25 : 150 * dry);
        if (Kindling <= 0 && Flame < 0.01f && Coals < 0.04f) { Lit = false; Flame = Coals = 0; }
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
