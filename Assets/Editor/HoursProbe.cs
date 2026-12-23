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
    static float chum = 1;

    /// Groundbait: Landed again with the float and the lead fished in the best a cloud gives (Chum.Most), against the rest.
    public static void Chummed()
    {
        chum = Chum.Most;
        Debug.Log("LANDED with groundbait at its best, float and lead times " + Chum.Most);
        Landed();
        chum = 1;
    }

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
        if (w is Way.Float or Way.Ledger) pace *= chum; // groundbait on the float's water (Chum.Factor)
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

    /// Fish LANDED an hour by an ordinary player, the things left out of Run put in: for fly and lure each fish that comes is run through the
    /// game's own Chase (its shyness, and for the dry fly the wrong fly: a player who does not know the hatch ties any of the box, one who
    /// does the right one; the drag as measured at the brook and on still water), the time of casting (fly 13 s a cast and 20 s of drift,
    /// lure 3 s and 20 s of retrieve, the float and the lead cast once a fish), the fish's coming (float 8 s of nibbles) and 30 s to fight and
    /// land each. The strike is taken as made in time.
    public static void Landed()
    {
        var places = new[] { Places[0], Places[1], Places[2], Places[3], Places[5] };
        places[0].depth = 1.85f; // the camp shore cast 12 m out (DeadWater)
        var sb = new StringBuilder("LANDED an hour: place | time | float | ledger | lure (not knowing / knowing the way) | dry (not knowing / knowing the hatch) | nymph\n");
        var lead = new List<float>(); var floatLead = new List<float>(); var lureLead = new List<float>(); var lureBlind = new List<float>(); var nymphs = new List<float>();
        foreach (var (time, hour) in new[] { ("dawn", 5.5f), ("noon", 12f), ("evening", 19f), ("night", 23f) })
        {
            double clock = Clock(hour, false);
            bool hatch = Hatches.Now(clock, 0) != Insect.None;
            foreach (var p in places)
            {
                float Of(Way w, bool knows)
                {
                    var (rate, kinds) = Hour(p, w, clock);
                    if (rate <= 0) return 0;
                    if (w == Way.Dry && hatch && !knows) rate /= 1.8f; // the wrong fly is not the one they look up for
                    int all = Mathf.Max(1, (int)kinds.Sum(k => k.Value.n));
                    float took = 0, chased = 0; int runs = 0;
                    var rnd = new System.Random(3);
                    foreach (var (name, v) in kinds)
                        for (int i = 0; i < Mathf.Max(1, (int)(60f * v.n / all)); i++)
                        {
                            if (w is Way.Float or Way.Ledger) { took += v.n / all / Mathf.Max(1, (int)(60f * v.n / all)); chased += 8 * v.n / all / Mathf.Max(1, (int)(60f * v.n / all)); continue; }
                            var s = Species.Of(name);
                            bool wrong = w == Way.Dry && hatch && (!knows && rnd.Next(3) != 0);
                            float picky = 0.35f * s.shy + (wrong ? 0.8f : 0);
                            bool fly = w != Way.Lure;
                            var bait = Vector3.zero;
                            var from = bait + Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0) * Vector3.forward * (fly ? 1.8f : 5) + Vector3.down * 1.2f;
                            // The lure wound at the reel's 0.96 m/s, seen anywhere along a 34 m retrieve, in one of the four ways: the one the kind
                            // likes for a player who knows it (Retrieve.Liking 1.8), any of the four for one who does not (0.7 unless it is the one).
                            var style = fly ? Style.None : (Style)(1 + rnd.Next(4)); // nothing drawn for a fly: its numbers as before
                            bool liked = !fly && (knows || rnd.Next(4) == 0);
                            float left = fly ? 0 : 6 + 28 * (float)rnd.NextDouble();
                            if (!fly && style == Style.SlowRoll) from.y = -2.5f + 0.06f;
                            var c = new Chase(from, fly ? bait : bait + Vector3.down * (style == Style.SlowRoll ? 2.1f : 0), fly, rnd.Next(1, int.MaxValue), false, picky, false) { Liking = fly ? 1 : liked ? 1.8f : 0.7f };
                            if (!fly && style == Style.SlowRoll) bait += Vector3.down * 2.1f;
                            float drag = p.stream ? 0.15f : 0.04f, t = 0;
                            for (; t < 25 && (fly || left > 0) && c.State is not (ChaseState.Taken or ChaseState.Gone); t += 1 / 60f)
                            {
                                bool reel = style switch { Style.StopGo => t % 2.1f < 1.5f, Style.SlowRoll => t % 1.2f < 0.4f, _ => true };
                                float speed = fly ? drag * 0.6f : reel ? 0.96f : 0;
                                if (!fly) { bait += Vector3.back * (speed / 60); left -= speed / 60; }
                                c.Tick(1 / 60f, bait, speed, -2.5f, !fly && style == Style.Twitch && t % 0.7f < 1 / 60f);
                            }
                            float share = v.n / all / Mathf.Max(1, (int)(60f * v.n / all));
                            if (c.State == ChaseState.Taken) took += share;
                            chased += t * share;
                            runs++;
                        }
                    float fishing = w is Way.Dry or Way.Nymph ? 20f / 33 : w == Way.Lure ? 20f / 23 : 1;
                    float perSecond = rate / 3600 * fishing * Mathf.Max(took, 1e-4f);
                    return took <= 0 ? 0 : 3600 / (1 / perSecond + chased / took + 30);
                }
                float fl = Of(Way.Float, true), le = Of(Way.Ledger, true), lu0 = Of(Way.Lure, false), lu = Of(Way.Lure, true), d0 = Of(Way.Dry, false), d1 = Of(Way.Dry, true), ny = Of(Way.Nymph, true);
                sb.AppendLine($"  {p.name} | {time} | {fl:0.0} | {le:0.0} | {lu0:0.0} / {lu:0.0} | {d0:0.0} / {d1:0.0} | {ny:0.0}");
                float other = Mathf.Max(fl, Mathf.Max(le, lu));
                if (other > 0) lead.Add(d0 / other);
                float rest = Mathf.Max(lu, Mathf.Max(d1, ny));
                if (rest > 0) floatLead.Add(Mathf.Max(fl, le) / rest);
                float others = Mathf.Max(Mathf.Max(fl, le), Mathf.Max(d1, ny));
                if (others > 0) { lureLead.Add(lu / others); lureBlind.Add(lu0 / others); }
                if (ny > 0) nymphs.Add(ny);
            }
        }
        Debug.Log(sb.ToString());
        Debug.Log($"LANDED the dry fly (not knowing the hatch) against the best of float, ledger and lure: median {lead.OrderBy(x => x).ElementAt(lead.Count / 2):0.00} times, above 1.5 times in {lead.Count(x => x > 1.5f)} of {lead.Count}");
        Debug.Log($"LANDED float against the best of lure, dry fly (knowing) and nymph: median {floatLead.OrderBy(x => x).ElementAt(floatLead.Count / 2):0.00} times, most {floatLead.Max():0.00}, above 1.3 in {floatLead.Count(x => x > 1.3f)} of {floatLead.Count}");
        Debug.Log($"LANDED lure against the best of float, ledger, dry fly (knowing) and nymph: knowing the way median {lureLead.OrderBy(x => x).ElementAt(lureLead.Count / 2):0.00} times, most {lureLead.Max():0.00}; not knowing median {lureBlind.OrderBy(x => x).ElementAt(lureBlind.Count / 2):0.00}");
        Debug.Log($"LANDED nymph: {nymphs.Count} places and times, mean {nymphs.Average():0.00} an hour");
        Debug.Log("LANDED DONE");
    }

}
