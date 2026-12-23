using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

/// Tools/unity.sh TackleCheck.Newcomer "NEWCOMER DONE": a newcomer who has read only the hints fishes the lure from the lake shore, the dry fly at
/// the brook and on the lake, and the nymph at the brook, at dawn, noon and dusk, in edit mode with the game's own Angler. Every approach that ends
/// is put down by why it ended (read from the Chase as it went) and whether the game said anything then (Angler.Note). Logs NEW lines and a
/// table NEWSUM per way. Nothing of the game is changed.
public static partial class TackleCheck
{
    public static void Newcomer() => Run("newcomer", 12, () =>
    {
        Object.FindAnyObjectByType<Shallows>()?.Sow();
        var start = player.transform.position;
        // The lake shore: standable places at the water's edge, 60 m apart, facing the deepest of eight ways.
        var lake = new List<(Vector3 at, Vector3 way)>();
        for (float x = -300; x <= 300; x += 10)
            for (float z = -300; z <= 300; z += 10)
            {
                var p = start + new Vector3(x, 0, z);
                float g = Ground(p);
                if (g < 0.02f || g > 0.4f || lake.Any(s => (s.at - p).magnitude < 60)) continue;
                Vector3 best = default; float lowest = 9;
                for (int a = 0; a < 8; a++) { var d = Quaternion.Euler(0, a * 45, 0) * Vector3.forward; float h = Ground(p + d * 6); if (h < lowest) (lowest, best) = (h, d); }
                if (lowest > -0.4f || Ground(p + best * 15) > -0.8f) continue;
                lake.Add((p, best));
                if (lake.Count >= 6) break;
            }
        // The brook: as MendStands, a foot by the bank looking upstream across, and the pool from its outflow.
        var brook = new List<(Vector3 at, Vector3 way)>();
        foreach (var n in global::Brook.Down.Where(k => k.s is > 200 and < 560 && k.deep > 0.4f))
        {
            var up = global::Brook.Down.Where(k => k.s < n.s && (k.at - n.at).magnitude > 12).OrderByDescending(k => k.s).FirstOrDefault();
            if (up.half < 1) continue;
            var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f);
            if (brook.Count < 3 && brook.All(q => (new Vector2(q.at.x, q.at.z) - foot).magnitude > 25)) brook.Add((new Vector3(foot.x, 0, foot.y), new Vector3(up.at.x - foot.x, 0, up.at.y - foot.y)));
        }
        var pool = new Vector2(global::Brook.Pool.x, global::Brook.Pool.z);
        var outflow = global::Brook.Place(5, global::Brook.PoolOut + global::Brook.PoolLong + 0.3f);
        brook.Add((new Vector3(outflow.x, 0, outflow.y), new Vector3(pool.x - outflow.x, 0, pool.y - outflow.y)));
        for (int i = 0; i < lake.Count; i++) lake[i] = (lake[i].at, lake[i].way * 12);
        Debug.Log($"NEW stands: lake {lake.Count}, brook {brook.Count}");

        var inside = BindingFlags.Instance | BindingFlags.NonPublic;
        var chaseOf = typeof(Angler).GetField("chase", inside);
        var nymph = typeof(Angler).GetProperty("Nymph");
        var note = typeof(Angler).GetProperty("Note").GetSetMethod(true);
        var line = Of<FlyLine>(angler, "cast");
        double clock = 0;
        Save.Clock = () => clock;
        var sums = new Dictionary<string, Dictionary<string, int>>();
        var empty = new Dictionary<string, (float fishing, float waiting)>();
        var kinds = new Dictionary<string, Dictionary<string, int[]>>(); // came, hooked, told it followed and turned
        void Tick() { angler.Tick(1 / 60f); clock += 1 / 6000.0; }
        foreach (var (way, where, stands) in new[] { ("lure", "lake", lake), ("lure-pause", "lake", lake), ("lure-twitch", "lake", lake), ("lure-slow", "lake", lake), ("dry", "brook", brook), ("dry", "lake", lake.Take(3).ToList()), ("nymph", "brook", brook) })
            foreach (double hour in new[] { 7.0, 12.5, 19.5 })
            {
                string key = way + " " + where;
                if (!sums.ContainsKey(key)) { sums[key] = new(); empty[key] = (0, 0); }
                var tally = sums[key];
                void Count(string what) => tally[what] = tally.TryGetValue(what, out int n) ? n + 1 : 1;
                if (!kinds.ContainsKey(key)) kinds[key] = new();
                void Kind(string who, int what) { if (!kinds[key].ContainsKey(who)) kinds[key][who] = new int[3]; kinds[key][who][what]++; }
                string kind = "?";
                // The fly at the brook three times over with other seeds: few fish come there, and a handful says little.
                for (int rep = 0, reps = where == "brook" ? 3 : 1; rep < reps; rep++)
                for (int k = 0; k < stands.Count; k++)
                {
                    clock = hour + k * 0.01;
                    UnityEngine.Random.InitState(11 + k + 1000 * rep);
                    angler.TakeUp(way.StartsWith("lure") ? Tackle.Lure : Tackle.Fly, true);
                    if (!way.StartsWith("lure")) nymph.GetSetMethod(true).Invoke(angler, new object[] { way == "nymph" });
                    var (at, ahead) = stands[k];
                    var aim = at + ahead; aim.y = float.IsNaN(global::Brook.Level(aim)) ? 0 : global::Brook.Level(aim);
                    Stand(at, aim + Vector3.up * (way.StartsWith("lure") ? 4f : 0.8f)); // looked at the water where it is to go, as a newcomer does
                    for (int i = 0; i < 60; i++) Tick();
                    float session = 0, sinceCame = 0; // real seconds
                    while (session < 150)
                    {
                        // The cast, as the hint says: the lure held long and let go; the fly back, forward, back, forward.
                        if (way.StartsWith("lure")) { angler.Hold = true; for (int i = 0; i < 60; i++) Tick(); angler.Hold = false; session += 1; }
                        else for (int stroke = 0; stroke < 4; stroke++) { angler.Hold = stroke % 2 == 0; float t = 0; for (; t < 0.45f || t < 1.7f && line.Straight < 0.8f; t += 1 / 60f) Tick(); session += t; }
                        Count("cast");
                        note.Invoke(angler, new object[] { "" });
                        Vector3 landed = default;
                        float out_ = 0, react = -1;
                        bool reeling = false, came = false;
                        Chase seen = null; ChaseState last = ChaseState.Coming; bool refusing = false, struck = false; float dragged = 0, still = 0, timer = 0, gap = 9, apart = 0, lived = 0, speed = 0, off = 0, under = 0; string said = angler.Note;
                        while (out_ < (way.StartsWith("lure") ? 40 : 22))
                        {
                            // The lure counted down three seconds after it lands, then wound in steadily; the fly left to drift.
                            // lure-slow lets it sink to the bed first (the tick), then winds in short pulls to keep it low.
                            if (way.StartsWith("lure") && !reeling && (way == "lure-slow" ? Of<bool>(angler, "bedded") || out_ > 20 : out_ > 4.5f)) reeling = true;
                            // The others as the hint names the ways: wound a second and a half and stopped half a second; or wound on with a jerk of the rod every 0.7 s.
                            angler.Reel = reeling && seen?.State != ChaseState.Taken && way switch { "lure-pause" => out_ % 2.1f < 1.5f, "lure-slow" => out_ % 1.2f < 0.4f, _ => true };
                            if (way == "lure-twitch" && reeling && seen?.State != ChaseState.Taken && react < 0 && out_ % 0.7f < 1 / 60f) { angler.Hold = true; Tick(); angler.Hold = false; }
                            var chase = (Chase)chaseOf.GetValue(angler);
                            if (chase != null && chase != seen) { seen = chase; came = true; Count("came"); kind = Of<Species>(angler, "comer")?.name ?? "?"; Kind(kind, 0); note.Invoke(angler, new object[] { "" }); said = ""; struck = false; lived = 0; }
                            if (chase != null)
                            {
                                last = chase.State;
                                refusing = Of<bool>(chase, "refusing"); dragged = Of<float>(chase, "dragged"); still = Of<float>(chase, "still"); timer = Of<float>(chase, "timer");
                                gap = Of<Vector3>(chase, "bait").y - Ground(chase.At);
                                apart = Vector3.Distance(chase.At, Of<Vector3>(chase, "bait")); lived += 1 / 60f; speed = Of<float>(angler, "moving");
                                off = new Vector2(chase.At.x - at.x, chase.At.z - at.z).magnitude; under = (float.IsNaN(global::Brook.Level(chase.At)) ? 0 : global::Brook.Level(chase.At)) - Of<Vector3>(chase, "bait").y;
                                // Struck as the hint tells it: the lure at the jolt, the dry fly a beat after the rise, the nymph when the tuft stops.
                                if (chase.State == ChaseState.Taken && react < 0) react = way == "dry" ? 0.5f : 0.3f;
                            }
                            if (react >= 0 && (react -= 1 / 60f) < 0) { angler.Hold = true; Tick(); Tick(); angler.Hold = false; struck = true; react = -1; out_ += 2 / 60f; }
                            Tick(); out_ += 1 / 60f; session += 1 / 60f;
                            if (out_ is > 2.95f and < 2.97f) landed = way.StartsWith("lure") ? angler.Sim.FloatPosition : line.Fly;
                            empty[key] = (empty[key].fishing + 1 / 60f, empty[key].waiting + (seen == null || (Chase)chaseOf.GetValue(angler) == null ? 1 / 60f : 0));
                            var now = (Chase)chaseOf.GetValue(angler);
                            if (seen != null && now != seen && angler.Sim.Fish == FishState.None)
                            {
                                bool told = angler.Note != said;
                                string why = struck ? "struck early" : last == ChaseState.Taken ? "late" : angler.Note.Contains("발소리") || angler.Note.Contains("그림자") ? "scared"
                                    : !way.StartsWith("lure") && refusing ? (angler.Note.Contains("날벌레") ? "refused, wrong fly" : "refused, picky")
                                    : !way.StartsWith("lure") && dragged > 0.4f ? "dragged"
                                    : way.StartsWith("lure") && still > 3.4f ? "lure stopped"
                                    : gap < 0.2f ? (last == ChaseState.Coming ? "shallow, coming" : "shallow, following")
                                    : last == ChaseState.Coming && timer < 0.05f ? "never reached it" : "other " + last;
                                Count(why + (told ? " [told]" : " [silent]"));
                                if (angler.Note.Contains("따라오다")) Kind(kind, 2);
                                Debug.Log($"NEW {key} {hour} stand {k}: {why}, told {told} \"{(told ? angler.Note : "")}\" | after {lived:0.0} s, {apart:0.00} m apart, bait {speed:0.00} m/s, {gap:0.00} m over the bed under the fish, {off:0.0} m from the feet, bait {under:0.00} m under the top");
                                seen = null; react = -1;
                            }
                            if (angler.Sim.Fish == FishState.Hooked)
                            {
                                Count("hooked"); Kind(kind, 1);
                                string before = angler.Note;
                                for (float f = 0; f < 90 && angler.Sim.Fish == FishState.Hooked; f += 1 / 60f) { angler.Reel = angler.Sim.Tension < 7; Tick(); session += 1 / 60f; }
                                angler.Reel = false;
                                string end = angler.Sim.Fish == FishState.Landed ? "landed" : angler.Sim.Fish == FishState.Hooked ? "still on after 90 s" : "lost in the fight";
                                Count(end + (end == "lost in the fight" ? angler.Note != before ? " [told]" : " [silent]" : ""));
                                Debug.Log($"NEW {key} {hour} stand {k}: {end} \"{angler.Note}\"");
                                break;
                            }
                            if (way.StartsWith("lure") && reeling && angler.Sim.LineLength < 2.5f && now == null) break; // wound in
                            if (!way.StartsWith("lure") && line.Length < FlyLine.Least + 1 && now == null) break;
                        }
                        if (!came)
                        {
                            float water = float.IsNaN(global::Brook.Level(landed)) ? 0 : global::Brook.Level(landed);
                            string words = angler.Note;
                            Count("nothing came" + (words != "" ? " [told]" : " [silent]"));
                            Debug.Log($"NEW {key} {hour} stand {k}: nothing came in {out_:0} s, {(landed - at).magnitude:0.0} m out, {water - Ground(landed):0.00} m deep, current {(float.IsNaN(global::Brook.Level(landed)) ? 0 : global::Brook.Drift(landed).magnitude):0.00}, said \"{words}\"");
                        }
                        sinceCame += out_;
                        // Reeled in, or the fish dealt with, and again.
                        angler.Hold = false;
                        angler.TakeUp(way.StartsWith("lure") ? Tackle.Lure : Tackle.Fly, true);
                        if (!way.StartsWith("lure")) nymph.GetSetMethod(true).Invoke(angler, new object[] { way == "nymph" });
                        for (int i = 0; i < 30; i++) Tick();
                    }
                }
            }
        foreach (var (key, tally) in sums)
            Debug.Log($"NEWSUM {key}: waiting with nothing near {empty[key].waiting / Mathf.Max(1, empty[key].fishing):0%} of {empty[key].fishing / 60:0} min | " + string.Join(", ", tally.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value}")));
        foreach (var (key, by) in kinds)
            Debug.Log($"NEWKIND {key}: " + string.Join(", ", by.OrderByDescending(p => p.Value[0]).Select(p => $"{p.Key} {p.Value[1]}/{p.Value[0]} hooked ({p.Value[2]} followed)")));
        Debug.Log("NEWCOMER DONE");
    });

    /// Tools/unity.sh TackleCheck.ChaseStyles "STYLES DONE": the Chase alone, a fish starting 5 m behind a lure wound in at 0.96 m/s (the reel's
    /// speed) 2 m over a deep bed, worked in each of the four ways, for a fish that likes the way (Retrieve.Liking 1.8) and one that does not (0.7);
    /// 400 seeds each, the fish seeing it anywhere along a 34 m retrieve: how many come alongside and take it before it is at the feet. No scene.
    public static void ChaseStyles()
    {
        foreach (var style in new[] { Style.Steady, Style.StopGo, Style.Twitch, Style.SlowRoll })
            foreach (float liking in new[] { 1.8f, 0.7f })
            {
                int near = 0, took = 0, still = 0, timedOut = 0, shallow = 0;
                for (int seed = 1; seed <= 400; seed++)
                {
                    var rnd = new System.Random(seed);
                    float bed = -8, over = style == Style.SlowRoll ? 0.4f : 2;
                    var bait = new Vector3(0, bed + over, 6 + 28 * (float)rnd.NextDouble()); // where the lure is when it is seen, out of a 34 m cast
                    var from = bait + Quaternion.Euler(0, (float)rnd.NextDouble() * 360, 0) * Vector3.forward * 5; from.y = bait.y - 1.2f;
                    var chase = new Chase(from, bait, false, seed) { Liking = liking };
                    bool wasNear = false;
                    for (float t = 0; bait.z > 1 && chase.State is not (ChaseState.Gone or ChaseState.Taken); t += 1 / 60f) // at the feet it is lifted out
                    {
                        bool reel = style switch { Style.StopGo => t % 2.1f < 1.5f, Style.SlowRoll => t % 1.2f < 0.4f, _ => true };
                        bool twitch = style == Style.Twitch && t % 0.7f < 1 / 60f;
                        float speed = reel ? (style == Style.SlowRoll ? 0.96f : 0.96f) : 0;
                        bait += Vector3.back * speed / 60;
                        chase.Tick(1 / 60f, bait, speed, bed, twitch);
                        wasNear |= chase.State == ChaseState.Near;
                    }
                    if (wasNear) near++;
                    if (chase.State == ChaseState.Taken) took++;
                }
                Debug.Log($"STYLE {style} liking {liking}: came alongside {near}, took {took} of 400");
            }
        Debug.Log("STYLES DONE");
    }

    /// The swirls of a fish that turns away, at the distance they come in Newcomer: behind a lure near the top 6 m out from the lake shore, and
    /// under a dry fly 4 m up the brook; noon (Swirls) and evening (SwirlsEvening). Pictures swirl-lure-noon.jpg and so on, the ring 0.4 s open, held still.
    public static void Swirls() => Swirls(12.5);
    public static void SwirlsEvening() => Swirls(19.5); // a run of its own: a second scene in one Unity draws the evening without its sky
    static void Swirls(double hour) => Run("swirls-" + (hour < 15 ? "noon" : "evening"), hour, () =>
    {
        string when = hour < 15 ? "noon" : "evening";
        Save.Clock = () => hour;
        angler.enabled = false;
        Call(angler, "Stow", false);
        var rings = life.Get<Rings>();
        void Swirl(Vector3 at, float reach, float force, string name)
        {
            for (int i = 0; i < 30; i++) life.Tick(1 / 60f); // where the feet are
            rings.Drop(at, reach, force);
            for (int i = 0; i < 25; i++) life.Tick(1 / 60f);
            Shot(name, 45, () => life.Tick(0), 4);
        }
        var shore = Shore();
        var out_ = shore + new Vector3(-6, 0, 0);
        Stand(shore + new Vector3(0.8f, 0, 0), out_ + Vector3.down * 0.3f);
        Swirl(new Vector3(out_.x, 0, out_.z), 2.6f, 0.45f, $"swirl-lure-{when}"); // as Angler.Swirl after a follow
        var n = global::Brook.Down.First(k => k.s is > 200 and < 560 && k.deep > 0.4f);
        var foot = n.at + new Vector2(-n.along.y, n.along.x) * (n.half + 0.6f);
        var up = n.at - n.along * 4;
        float level = global::Brook.Level(new Vector3(up.x, 0, up.y));
        Stand(new Vector3(foot.x, 0, foot.y), new Vector3(up.x, level - 0.2f, up.y));
        Swirl(new Vector3(up.x, level, up.y), 1.3f, 0.45f, $"swirl-fly-{when}"); // as Angler.Swirl after a refusal
    });
}
