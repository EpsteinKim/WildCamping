using System.Linq;
using System.Reflection;
using UnityEngine;

/// Tools/unity.sh FightProbe.Run "FIGHT DONE": the float rig's fight in FishingSim alone, as the stage `first` plays it: strike after 0.4 s of
/// the take, then reel whenever the tension is under 7. For every float species at its usual weight, 100 seeds: how often the hook is thrown,
/// and for the first of those a trace every 0.25 s. Nothing of the game is changed.
public static class FightProbe
{
    static readonly Vector3 Tip = new(0, 2.5f, 0);

    public static void Run()
    {
        Once();
        Debug.Log("FIGHT DONE");
    }

    static void Once()
    {
        var slack = typeof(FishingSim).GetField("slackTime", BindingFlags.Instance | BindingFlags.NonPublic);
        var running = typeof(FishingSim).GetField("running", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (var s in Species.All)
            foreach (var h in s.haunts.Where(h => !h.ledger && h.large > 0).Take(1))
            {
                float kg = Mathf.Lerp(h.small, h.large, Mathf.Pow(0.5f, h.rare)), strength = s.might + (h.pull > 0 ? h.pull : s.pull) * kg;
                int landed = 0, threw = 0, broke = 0, other = 0, spat = 0;
                string trace = null;
                for (int seed = 1; seed <= 100; seed++)
                {
                    var sim = new FishingSim(Tip, 0, seed) { Bottom = 3 };
                    sim.Cast(new Vector3(2, 8, 13));
                    float t = 0;
                    void Step(float reel) { sim.Tick(1 / 60f, Tip, 0, reel); t += 1 / 60f; }
                    for (int i = 0; i < 9 * 60; i++) Step(0);
                    if (!sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, s.nature)) { other++; continue; }
                    bool taking = false;
                    for (int i = 0; i < 60 * 60 && !taking; i++) { Step(0); taking = sim.Fish == FishState.Taking; }
                    if (!taking) { other++; continue; }
                    for (int i = 0; i < 24; i++) Step(0);
                    sim.Strike();
                    if (sim.Fish != FishState.Hooked) { spat++; continue; }
                    var log = new System.Text.StringBuilder();
                    float next = 0;
                    for (int i = 0; i < 180 * 60 && sim.Fish == FishState.Hooked; i++)
                    {
                        float reel = sim.Tension < 7 ? Angler.Winding : 0;
                        if (t >= next)
                        {
                            next = t + 0.25f;
                            var gap = sim.FishPosition - Tip;
                            log.Append($"\n  {t:0.00} s tension {sim.Tension:0.0} line {sim.LineLength:0.00} (least 0.5) tip-fish {gap.magnitude:0.00} ({new Vector2(gap.x, gap.z).magnitude:0.00} flat) depth {-sim.FishPosition.y:0.00} stamina {sim.Stamina:0.00} slack {(float)slack.GetValue(sim):0.00} running {running.GetValue(sim)} reel {reel:0.00}");
                        }
                        Step(reel);
                    }
                    var end = sim.Fish;
                    // what happened: Landed, or Leaving after ThrewHook / LineBroke / Snagged
                    if (end == FishState.Landed) landed++;
                    else if (sim.LineBroken) broke++;
                    else { threw++; trace ??= $"seed {seed}:" + log.ToString().Split('\n').Reverse().Take(40).Reverse().Aggregate((a, b) => a + "\n" + b); }
                }
                Debug.Log($"FIGHT {s.name} {kg:0.00} kg, {strength:0} N, {s.nature}: landed {landed}, hook thrown or lost {threw}, broke {broke}, strike missed {spat}, no take {other}" + (trace != null ? "\n" + trace : ""));
            }
    }

    /// Tools/unity.sh FightProbe.Rates "RATES DONE": the same fights with the same dice at 30, 60 and 120 frames a second: landed, the seconds from
    /// the bait's lying there to the take, how long the take may be struck, and the length of the fight.
    public static void Rates()
    {
        // The reel let go with the rod held over the fish: how long the line hangs slack before the hook is out, with the reel touched for a tenth of a second in every second, and wound all the while.
        foreach (float touched in new[] { 0, 0.1f, 1 })
            foreach (int rate in new[] { 30, 60, 120 })
            {
                float sum = 0, longest = 0; int threw = 0;
                for (int seed = 1; seed <= 20; seed++)
                {
                    var sim = new FishingSim(Tip, 0, seed) { Bottom = 3 };
                    sim.Cast(new Vector3(2, 8, 13));
                    for (int i = 0; i < 9 * rate; i++) sim.Tick(1f / rate, Tip, 0, 0);
                    if (!sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), 1.2f, 12)) continue;
                    for (int i = 0; i < 60 * rate && sim.Fish != FishState.Taking; i++) sim.Tick(1f / rate, Tip, 0, 0);
                    for (int i = 0; i < 0.4f * rate; i++) sim.Tick(1f / rate, Tip, 0, 0);
                    sim.Strike();
                    bool off = false;
                    sim.Happened += e => off |= e == FishingEvent.ThrewHook;
                    float t = 0;
                    for (; t < 8 && !off; t += 1f / rate) sim.Tick(1f / rate, sim.FishPosition + Vector3.up * 2, 0, t % 1 >= 1 - touched ? Angler.Winding : 0);
                    if (off) { threw++; sum += t; longest = Mathf.Max(longest, t); }
                }
                Debug.Log($"RATES slack at {rate}{(touched > 0 ? $", wound {touched} s in each second" : "")}: hook out {threw} of 20 after {sum / Mathf.Max(1, threw):0.00} s, at most {longest:0.00} s");
            }
        foreach (var s in Species.All)
            foreach (var h in s.haunts.Where(h => h.large > 0).GroupBy(h => h.ledger).Select(g => g.First()))
            {
                int Seeds = s.name == "산천어" ? 100 : 20; // a fight is thousands of steps of the whole rope: 200 took four minutes a kind; the light quick one is the only one that gets off
                float kg = Mathf.Lerp(h.small, h.large, Mathf.Pow(0.5f, h.rare)), strength = s.might + (h.pull > 0 ? h.pull : s.pull) * kg;
                var line = $"RATES {s.name}{(h.ledger ? " ledger" : "")} {kg:0.00} kg:";
                foreach (int rate in new[] { 30, 60, 120 })
                {
                    int landed = 0, broke = 0, takes = 0;
                    float came = 0, window = 0, fought = 0;
                    for (int seed = 1; seed <= Seeds; seed++)
                    {
                        FishingSim Taken(out float after)
                        {
                            var sim = new FishingSim(Tip, 0, seed, ledger: h.ledger) { Bottom = 3 };
                            if (h.ledger) sim.Floor = -3;
                            sim.Cast(new Vector3(2, 8, 13));
                            for (int i = 0; i < 9 * rate; i++) sim.Tick(1f / rate, Tip, 0, 0);
                            after = 0;
                            if (!sim.SendFish(sim.HookPosition + new Vector3(2, h.ledger ? 0 : -0.5f, 2), kg, strength, s.nature)) return null;
                            for (; after < 60 && sim.Fish != FishState.Taking; after += 1f / rate) sim.Tick(1f / rate, Tip, 0, 0);
                            return sim.Fish == FishState.Taking ? sim : null;
                        }
                        if (Taken(out float wait) is not { } left) continue;
                        takes++;
                        came += wait;
                        while (left.Fish == FishState.Taking) { left.Tick(1f / rate, Tip, 0, 0); window += 1f / rate; }
                        var sim = Taken(out _);
                        for (int i = 0; i < 0.4f * rate; i++) sim.Tick(1f / rate, Tip, 0, 0);
                        sim.Strike();
                        float t = 0;
                        for (; t < 180 && sim.Fish == FishState.Hooked; t += 1f / rate) sim.Tick(1f / rate, Tip, 0, sim.Tension < 7 ? Angler.Winding : 0);
                        if (sim.Fish == FishState.Landed) { landed++; fought += t; } else if (sim.LineBroken) broke++;
                    }
                    line += $"  | {rate}: takes {takes}, landed {landed}, broke {broke}, came {came / Mathf.Max(1, takes):0.00} s, window {window / Mathf.Max(1, takes):0.000} s, fight {fought / Mathf.Max(1, landed):0.0} s";
                }
                Debug.Log(line);
            }
        Debug.Log("RATES DONE");
    }
}
