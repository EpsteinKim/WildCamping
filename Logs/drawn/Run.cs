// The drawn small fish, outside Unity: what the sim says of its stamina, depth and distance over the last seconds, for seeds 1..6. Read only: nothing is changed.
using System;
using UnityEngine;
static class Run
{
    static int Main()
    {
        try { return Go(); } catch (Exception e) { Console.WriteLine(e.GetType().Name + ": " + e.Message); var st = new System.Diagnostics.StackTrace(e); foreach (var f in st.GetFrames()) Console.WriteLine("  at " + f.GetMethod()?.DeclaringType?.Name + "." + f.GetMethod()?.Name); return 1; }
    }
    static int Go()
    {
        float kg = 0.082f, strength = 11 * kg; // Species: 붕어, might 0, pull 11, Nature.Plain
        Console.WriteLine($"crucian {kg} kg, strength {strength:0.00}");
        // The far cast (20 m) and one like the build's (7 m of line): for how long the drawn fish is shown at the top, by the old rule and the new.
        foreach (var (name, cast) in new[] { ("20 m", new Vector3(2, 8, 13)), ("7 m", new Vector3(1, 6, 4)) })
            for (int seed = 1; seed <= 6; seed++)
            {
                var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed);
                float now = 0, took = -1, hooked = -1, oldTop = 0, newTop = 0, oldSeen = 0, newSeen = 0, firstNew = -1;
                sim.Happened += e => { if (e == FishingEvent.Take) took = now; if (e == FishingEvent.Hooked) hooked = now; };
                for (int i = 0; i < 60 * 200 && sim.Fish != FishState.Landed; i++)
                {
                    now = i / 60f; float dt = 1 / 60f;
                    if (i == 60) sim.Cast(cast);
                    if (i == 600) sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, Nature.Plain);
                    if (took > 0 && now > took + 0.6f) { sim.Strike(); took = -1; }
                    sim.Tick(dt, new Vector3(0, 2.5f, 0), 0, sim.Fish == FishState.Hooked && sim.Tension < 7 ? 0.95f : 0);
                    if (sim.Fish != FishState.Hooked) continue;
                    var p = sim.FishPosition; float flat = new Vector2(p.x, p.z).magnitude, deep = -p.y;
                    // Angler: beaten, as it was, and as it is now (the same lines)
                    oldTop = Mathf.MoveTowards(oldTop, sim.Stamina <= 0.2f && deep < 1.2f && flat < 10 ? 1 : 0, dt / 1.5f);
                    float small = Mathf.Clamp01((0.3f - kg) / 0.2f);
                    bool spent = sim.Stamina <= 0.2f || small > 0 && flat < 3 * small;
                    newTop = Mathf.MoveTowards(newTop, spent && deep < Mathf.Lerp(1.2f, 1.8f, small) && flat < 10 ? 1 : 0, dt / Mathf.Lerp(1.5f, 0.8f, small));
                    if (oldTop > 0.9f) oldSeen += dt;
                    if (newTop > 0.9f) { newSeen += dt; if (firstNew < 0) firstNew = flat; }
                }
                Console.WriteLine($"{name} seed {seed}: {sim.Fish} after {now - hooked:0.0} s; at the top before: {oldSeen:0.0} s, now: {newSeen:0.0} s, from {firstNew:0.0} m off");
            }
        return 0;
    }
}
