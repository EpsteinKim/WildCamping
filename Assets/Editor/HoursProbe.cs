using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

/// Tools/unity.sh HoursProbe.Run "HOURS DONE": what comes to each way of fishing at each main place, hour and weather, from the game's own
/// numbers only (Species.Choose with its haunts, tastes, BaitHours, Moonlit, Spawn; Appetite.At; Hatches; Spate; the waits of Angler.Send and
/// of AnglerTackle's fly and lure patience). An hour of fishing, 40 times, as arrivals at the bait an hour (a fish that comes and looks; how
/// many of those take is the hand's). Not modelled: Pressure, Grounds, the lies of Reading (all 1), the angler's own time per fish.
/// Nothing of the game is changed.
public static class HoursProbe
{
    enum Way { Float, Ledger, Lure, Dry, Nymph }

    struct Place { public string name; public Waters waters; public float depth, weeds, timber; public bool stream; }

    static readonly Place[] Places =
    {
        new() { name = "camp shore", waters = Waters.Lake, depth = 1.5f, weeds = 0.3f },
        new() { name = "drowned wood", waters = Waters.Lake | Waters.Bay, depth = 2.2f, timber = 0.8f },
        new() { name = "inflow (pool)", waters = Waters.Fall, depth = 1.8f, stream = true },
        new() { name = "brook run", waters = Waters.Stream, depth = 0.7f, stream = true },
        new() { name = "island rocks", waters = Waters.Lake | Waters.Island | Waters.Rocks, depth = 2.5f },
        new() { name = "deep, by boat", waters = Waters.Lake | Waters.Middle, depth = 8 },
    };

    public static void Run()
    {
        var sb = new StringBuilder("HOURS table: place | way | time weather | arrivals an hour | kinds (share, mean kg)\n");
        var best = new Dictionary<(string, string), (Way, float)>();
        var everBest = new Dictionary<Way, int>();
        var kindsSeen = new Dictionary<string, float>(); // kind -> best arrivals an hour of it anywhere
        foreach (var (time, hour) in new[] { ("dawn", 5.5f), ("noon", 12f), ("evening", 19f), ("night", 23f) })
            foreach (bool wet in new[] { false, true })
            {
                double clock = Clock(hour, wet);
                if (clock < 0) { sb.AppendLine($"  no {(wet ? "rainy" : "clear")} {time} found in 120 days"); continue; }
                foreach (var p in Places)
                {
                    Way top = Way.Float; float topRate = -1;
                    foreach (Way w in System.Enum.GetValues(typeof(Way)))
                    {
                        if (w == Way.Nymph && !p.stream && false) continue;
                        var (rate, kinds) = Hour(p, w, clock);
                        sb.AppendLine($"  {p.name} | {w} | {time} {(wet ? "rain" : "clear")} | {rate:0.0} | " + string.Join(", ", kinds.OrderByDescending(k => k.Value.n).Select(k => $"{k.Key} {k.Value.n / Mathf.Max(1, kinds.Sum(q => q.Value.n)):0%} {k.Value.kg / k.Value.n:0.00}kg")));
                        if (rate > topRate) (top, topRate) = (w, rate);
                        foreach (var k in kinds) kindsSeen[k.Key] = Mathf.Max(kindsSeen.TryGetValue(k.Key, out var v) ? v : 0, rate * k.Value.n / Mathf.Max(1, kinds.Sum(q => q.Value.n)));
                    }
                    everBest[top] = everBest.TryGetValue(top, out var c) ? c + 1 : 1;
                    best[(p.name, $"{time} {(wet ? "rain" : "clear")}")] = (top, topRate);
                }
            }
        Debug.Log(sb.ToString());
        Debug.Log("HOURS best way per place and time: " + string.Join("; ", best.Select(b => $"{b.Key.Item1}, {b.Key.Item2}: {b.Value.Item1} {b.Value.Item2:0.0}")));
        Debug.Log("HOURS times each way is the best: " + string.Join(", ", System.Enum.GetValues(typeof(Way)).Cast<Way>().Select(w => $"{w} {(everBest.TryGetValue(w, out var n) ? n : 0)}")));
        Debug.Log("HOURS each kind, most arrivals an hour of it anywhere: " + string.Join(", ", Species.All.Select(s => $"{s.name} {(kindsSeen.TryGetValue(s.name, out var r) ? r : 0):0.00}")));
        Debug.Log("HOURS DONE");
    }

    static double Clock(float hour, bool wet)
    {
        for (int day = 3; day < 120; day++)
        {
            double c = day * 24 + hour;
            float rain = Weather.At(c).Rain;
            if (wet ? rain > 0.5f : rain < 0.05f) return c;
        }
        return -1;
    }

    static (float rate, Dictionary<string, (float n, float kg)> kinds) Hour(Place p, Way w, double clock)
    {
        var kinds = new Dictionary<string, (float n, float kg)>();
        var rnd = new System.Random(5);
        float hour = (float)(clock % 24), rain = Weather.At(clock).Rain, spate = p.stream ? Spate.At(clock) : 0;
        float hunger = Appetite.At(p.waters, p.depth, clock);
        var offer = w switch { Way.Lure => Offer.Lure, Way.Dry or Way.Nymph => Offer.Fly, _ => Offer.Worm };
        var spot = new Spot { waters = p.waters, depth = w == Way.Lure ? p.depth : p.depth, hour = hour, clock = clock, ledger = w == Way.Ledger, spate = spate, rain = rain, offer = offer, weeds = p.weeds, timber = p.timber };
        // How fast the next one is looked for, in s⁻¹ at the given hunger (Angler.Send / AnglerTackle's patience).
        float pace;
        switch (w)
        {
            case Way.Float: pace = hunger * 1.7f / 10.5f; break;                                  // a worm on: 1.7, wait 5 to 16 s
            case Way.Ledger: pace = hunger * 1.7f * (hour is > 20 or < 5 ? 1.6f : 0.8f) / 10.5f; break;
            case Way.Lure:
                float d = p.depth * 0.7f, good = hour is > 8 and < 17 ? Mathf.Lerp(0.25f, 1.3f, Mathf.InverseLerp(0.5f, 2.2f, d)) : Mathf.Lerp(0.9f, 1.2f, d);
                pace = good * hunger / 4; break;                                                    // patience 4
            default:
                float looking = hour is > 16.5f and < 21 or > 4.3f and < 8.5f ? 1.4f : hour is > 21 or < 4.3f ? 0.6f : 1;
                if (w == Way.Nymph) looking *= p.stream ? (hour is > 8.5f and < 17 ? 1.7f : 1.1f) : 0.8f;
                else if (Hatches.Now(clock, rain) != Insect.None) looking *= 1.8f; // the matching fly tied on
                pace = looking * hunger / 4; break;
        }
        float arrivals = 0;
        const int Hours = 40;
        for (int run = 0; run < Hours; run++)
            for (float t = 0, next = -1; t < 3600;)
            {
                bool bait = w == Way.Float || w == Way.Ledger;
                // A bait: wait 5 to 16 s at its pace, after nobody 3 s (Angler.Send). Fly and lure: patience 4 every time.
                float wait = bait ? (next > 0 ? next : (float)(5 + rnd.NextDouble() * 11)) : 4;
                t += wait / Mathf.Max(pace * (bait ? 10.5f : 4), 1e-3f);
                var who = Species.Choose(spot, () => (float)rnd.NextDouble(), _ => false, out float kg, out _);
                next = who == null ? 3 : -1;
                if (who == null) continue;
                arrivals++;
                var k = kinds.TryGetValue(who.name, out var v) ? v : (0, 0);
                kinds[who.name] = (k.n + 1, k.kg + kg);
            }
        return (arrivals / Hours, kinds);
    }
}
