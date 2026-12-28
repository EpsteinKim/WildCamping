using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SpeciesTests
{
    /// The seconds left to strike once "now" has been said, for every fish at its smallest and largest.
    [Test]
    public void NowLeavesTimeToStrike()
    {
        foreach (var who in Species.All)
            foreach (bool large in new[] { false, true })
            {
                float kg = large ? who.haunts.Max(h => h.large) : who.haunts.Min(h => h.small), latest = 0; bool said = false;
                string log = "";
                for (int seed = 1; seed <= 6; seed++)
                {
                    var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed);
                    void Run(float seconds, System.Func<bool> until) { for (float t = 0; t < seconds && !until(); t += 1 / 60f) sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, 0); }
                    Run(1, () => false); sim.Cast(new Vector3(2, 8, 13)); Run(8, () => false);
                    Assert.That(sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, who.might + who.pull * kg, who.nature));
                    float sat = 0;
                    Run(90, () => { if (sim.Fish != FishState.Taking) sat = sim.FloatPosition.y; return sim.Fish == FishState.Taking; });
                    float since = 0, at = -1; string when = "";
                    float[] marks = { 0.04f, 0.05f, 0.06f, 0.09f }; int next = 0;
                    for (; since < 1.5f && sim.Fish == FishState.Taking; since += 1 / 60f)
                    {
                        while (next < 4 && sat - sim.FloatPosition.y > marks[next]) { when += $" {since:0.00}"; next++; }
                        if (at < 0 && Bout.Gone(false, sim.Raised, sat - sim.FloatPosition.y, since)) at = since;
                        sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, 0);
                    }
                    if (seed == 1) // struck too soon by the words, a tenth of a second after the bite, it hooks all the same
                    {
                        var soon = new FishingSim(new Vector3(0, 2.5f, 0), 0, 1);
                        void On(float seconds, System.Func<bool> until) { for (float t = 0; t < seconds && !until(); t += 1 / 60f) soon.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, 0); }
                        On(1, () => false); soon.Cast(new Vector3(2, 8, 13)); On(8, () => false); soon.SendFish(soon.HookPosition + new Vector3(2, -0.5f, 2), kg, who.might + who.pull * kg, who.nature);
                        On(90, () => soon.Fish == FishState.Taking); float y = soon.FloatPosition.y; On(0.1f, () => false);
                        said |= Bout.Gone(false, soon.Raised, y - soon.FloatPosition.y, 0.1f); soon.Strike(); Assert.That(soon.Fish, Is.EqualTo(FishState.Hooked), who.name);
                    }
                    latest = Mathf.Max(latest, at < 0 ? 99 : at);
                    if (seed == 1) log = when;
                }
                Debug.Log($"NOW {who.name} {kg:0.00} kg: 4 5 6 9 cm at{log}; said after {latest:0.00} s, left {who.nature.keeps.x - latest:0.00} at least, {(who.nature.keeps.x + who.nature.keeps.y) / 2 - latest:0.00} usually; hooked by a strike after 0.1 s, {(said ? "said by then" : "not said yet")}");
                Assert.That(latest, Is.LessThan(who.nature.keeps.x), who.name);
            }
    }

    /// The choice as it stood in Angler before there was a table, word for word but for where its facts come from.
    static (string, float kg, float strength) Before(bool pond, bool pool, bool bay, double now, float depth, bool gone, Func<float> value)
    {
        bool dawn = now is > 4.3 and < 8, dusk = now is > 17 and < 20.2, night = now is > 20.4 or < 4;
        float Some(float from, float to, float rare) => Mathf.Lerp(from, to, Mathf.Pow(value(), rare));
        float kg;
        if (pond) { kg = Some(0.2f, 0.9f, 2); return ("곤들매기", kg, kg * 13); }
        if (pool) { kg = Some(0.15f, 0.8f, 1.6f); return ("무지개송어", kg, kg * 12); }
        if (dawn && depth > 3 && value() < 0.15f && !gone) return (Species.Old, Mathf.Lerp(4.4f, 5.1f, value()), 34);
        if (night && value() < (bay ? 0.75f : 0.5f)) { kg = Some(0.5f, 2.6f, 1.6f); return (Species.Catfish, kg, kg * 13); }
        if (value() < (dawn || dusk ? 0.2f : now is > 7 and < 18 ? 0.75f : 0.4f)) return ("피라미", Some(0.02f, 0.11f, 1.5f), 0.6f);
        kg = Some(0.3f, dawn || dusk ? 2.4f : 1.5f, 1.7f);
        return ("무지개송어", kg, kg * 10);
    }

    [Test]
    public void TheFirstFiveComeAsBefore()
    {
        var dice = new System.Random(5);
        var firstFive = Species.All.Take(5).ToArray();
        foreach (var waters in new[] { Waters.Pond, Waters.Fall, Waters.Lake, Waters.Lake | Waters.Bay })
            for (float hour = 0.05f; hour < 24; hour += 0.1f)
                foreach (float depth in new[] { 1.7f, 4 })
                    foreach (bool gone in new[] { false, true })
                        for (int n = 0; n < 12; n++)
                        {
                            int seed = dice.Next();
                            System.Random a = new(seed), b = new(seed);
                            var was = Before(waters == Waters.Pond, waters == Waters.Fall, (waters & Waters.Bay) != 0, hour, depth, gone, () => (float)a.NextDouble());
                            var now = Species.Choose(new Spot { waters = waters, depth = depth, hour = hour }, () => (float)b.NextDouble(), _ => gone, out float kg, out float strength, firstFive);
                            string at = $"{waters} {hour:0.00} h {depth} m, gone {gone}";
                            Assert.That(now.name, Is.EqualTo(was.Item1), at);
                            Assert.That(kg, Is.EqualTo(was.kg).Within(1e-5f), at);
                            Assert.That(strength, Is.EqualTo(was.strength).Within(1e-3f), at);
                        }
    }

    /// Told apart with the eyes on the float and the rod alone: each new kind has something no other has.
    [Test]
    public void EachNewKindHasItsOwnWay()
    {
        var wrong = new System.Collections.Generic.List<string>();
        foreach (var s in Species.All.Skip(5)) Try(s);
        Assert.That(wrong, Is.Empty);

        void Try(Species s)
        {
            var h = s.haunts[0];
            float kg = (h.small + h.large) / 2, strength = s.might + (h.pull > 0 ? h.pull : s.pull) * kg, longest = 0;
            int landed = 0, leaps = 0, plucks = 0;
            float highest = -1, fight = 0;
            for (int seed = 1; seed < 6; seed++)
            {
                var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed) { Bottom = 3 };
                float now = 0, took = -1, hooked = 0;
                sim.Happened += e => { if (e == FishingEvent.Take) took = now; if (e == FishingEvent.Hooked) hooked = now; if (e == FishingEvent.Leapt) leaps++; if (e == FishingEvent.Nibble) plucks++; };
                for (int i = 0; i < 60 * 400 && sim.Fish != FishState.Landed; i++)
                {
                    now = i / 60f;
                    if (i == 60) sim.Cast(new Vector3(2, 8, 13));
                    if (i == 600) sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, s.nature);
                    if (sim.Fish == FishState.Taking) highest = Mathf.Max(highest, sim.FloatPosition.y);
                    if (took > 0 && now > took + Mathf.Min(1.4f, s.nature.keeps.x * 0.8f)) { sim.Strike(); took = -1; }
                    sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, sim.Fish == FishState.Hooked && sim.Tension < 7 ? 0.95f : 0);
                    if (sim.Fish == FishState.Hooked) longest = Mathf.Max(longest, sim.LineLength);
                }
                if (sim.Fish == FishState.Landed) { landed++; fight += now - hooked; }
            }
            Debug.Log($"{s.name} {kg:0.00} kg {strength:0.0} N: landed {landed} of 5, {fight / Mathf.Max(1, landed):0} s each, {plucks / 5f} plucks, {leaps / 5f} leaps, line out to {longest:0} m, float up to {highest:0.000}");
            if (landed < 4) wrong.Add($"{s.name} landed {landed} of 5");
            else if (fight / landed is < 4 or > 170) wrong.Add($"{s.name} fights {fight / landed} s");
            if (s.nature.leaps >= 0.5f && leaps < 5) wrong.Add($"{s.name} leaps {leaps} times in 5 fights");
            if (s.nature.lifts && highest < 0.01f) wrong.Add($"{s.name} does not raise the float");
        }
    }

    [Test]
    public void EveryFishThatCanBeKeptCooksOnTheStone()
    {
        foreach (var s in Species.All.Where(s => !s.spared))
            foreach (float kg in new[] { s.haunts.Min(h => h.small), s.haunts.Max(h => h.large) })
            {
                // HotStone takes only a fish that lies on it whole; a longer one goes on the stick (its own tests).
                if (kg > Platter.Whole) continue;
                bool whole = true;
                var on = new Platter();
                var piece = new Platter.Piece { food = Food.Fish, kind = s.name, whole = whole, kg = whole ? kg : Mathf.Clamp(kg * 0.3f, 0.09f, 0.17f), slot = on.Free(whole) };
                on.pieces.Add(piece);
                int right = 0;
                for (int second = 1; second <= 2 * 120; second++) { if (second == 45) piece.turned = true; on.Tick(1, 220); if (piece.Sim.Is == Doneness.Right) right++; }
                Assert.That(right, Is.GreaterThan(8), $"{s.name} {kg} kg stays good for {right} s");
            }
    }

    [Test]
    public void AFishReachesABaitThatRidesOnWaves()
    {
        var slow = new System.Collections.Generic.List<string>();
        // Out where the camp lies, a kilometre from the middle of the map, floats are coarse.
        foreach (var at in new[] { Vector3.zero, new Vector3(1031, 0, 230), new Vector3(-1900, 0, 1500) })
        foreach (var (high, current) in new (float, float)[] { (0, 0), (0.03f, 0), (0.08f, 0), (0, 0.1f), (0, 0.25f) })
            for (int seed = 1; seed < 16; seed++)
            {
                var tip = at + new Vector3(0, 2.5f, 0);
                var sim = new FishingSim(tip, 0, seed) { Current = new Vector3(0.4f, 0, -0.9f) * current };
                float took = 0;
                sim.Happened += e => { if (e == FishingEvent.Take && took == 0) took = 1; };
                int i = 0;
                for (; i < 60 * 60 && took == 0; i++)
                {
                    if (i == 60) sim.Cast(new Vector3(2, 6, 9));
                    if (i == 600) sim.SendFish(sim.FloatPosition + Quaternion.Euler(0, seed * 24, 0) * new Vector3(0, -1.2f, 6), 1, 14, Species.Of("쏘가리").nature);
                    float t = i / 60f;
                    // The rod is never quite still in the hand; see Angler.PoseRod.
                    var sway = new Vector3(Mathf.PerlinNoise(t * 0.45f, 4) - 0.5f, Mathf.PerlinNoise(t * 0.45f, 3) - 0.5f) * 0.08f;
                    sim.Tick(1 / 60f, tip + sway, high * (Mathf.Sin(t * 2.1f) + 0.4f * Mathf.Sin(t * 3.7f + seed)), 0);
                }
                if (i > 600 + 60 * 30) slow.Add($"at {at} waves {high} current {current} seed {seed}: {sim.Fish}, {(sim.FishPosition - sim.HookPosition).magnitude:0.000} m");
            }
        Assert.That(slow, Is.Empty);
    }

    [Test]
    public void ItFishesTheSameEverywhere()
    {
        Vector3 Landing(Vector3 start, Vector3 at)
        {
            var sim = new FishingSim(start + Vector3.up * 2.5f, 0, 1);
            for (int i = 0; i < 3600; i++) sim.Tick(1 / 60f, Vector3.Lerp(start, at, i / 3599f) + Vector3.up * 2.5f, 0, 4); // carried there with the line wound in
            for (int i = 0; i < 60; i++) sim.Tick(1 / 60f, at + Vector3.up * 2.5f, 0, 4);
            Assert.That(sim.Cast(new Vector3(2, 8, 13)));
            for (int i = 0; i < 300; i++) sim.Tick(1 / 60f, at + Vector3.up * 2.5f, 0, 0);
            Assert.That((sim.Line[^1] - sim.FloatPosition).magnitude, Is.LessThan(0.05f));
            return sim.FloatPosition - at;
        }
        var here = Landing(Vector3.zero, Vector3.zero);
        Assert.That((Landing(new Vector3(1031, 0, 230), new Vector3(1031, 0, 230)) - here).magnitude, Is.LessThan(0.05f));
        // After a walk the float swings under the tip for minutes, and where it lands hangs on that swing: so against the same walk in the middle of the map.
        Vector3 far = Landing(new Vector3(1031, 0, 230), new Vector3(900, 0, 100)), near = Landing(new Vector3(131, 0, 130), Vector3.zero);
        Assert.That((far - near).magnitude, Is.LessThan(0.05f), "after a walk along the shore");
        Assert.That((far - here).magnitude, Is.LessThan(1.5f), "after a walk, against none");
    }

    [Test]
    public void AFlickLandsAFewMetresOff()
    {
        var tip = new Vector3(0, 2.9f, 0);
        var sim = new FishingSim(tip, 0, 1);
        bool splashed = false;
        sim.Happened += e => splashed |= e == FishingEvent.Splash;
        for (int i = 0; i < 60; i++) sim.Tick(1 / 60f, tip, 0, 0);
        Assert.That(sim.Cast(new Vector3(0, 0.65f, 1).normalized * FishingSim.Flick));
        for (int i = 0; i < 180; i++) sim.Tick(1 / 60f, tip, 0, 0);
        Debug.Log($"flick {sim.FloatPosition.z} m from the tip");
        Assert.That(splashed);
        Assert.That(sim.FloatPosition.z, Is.InRange(1.5f, 4.5f));
    }

    /// How far the spoon flies for a load held so long (FishingSim.Pace), from a tip 3.5 m over the water: a click a metre or two, 0.6 s
    /// some 5 (a brook's pool is reached over about a second), 1.15 s some 8, 1.35 s some 12, the full load at 1.6 s past 30. In play the tip
    /// lets go 2 m ahead of the angler (TackleCheck.RodCastCurve measures it there).
    [Test]
    public void TheThrowGrowsWithTheLoad()
    {
        float Flies(float load)
        {
            var tip = new Vector3(0, 3.5f, 0);
            var sim = new FishingSim(tip, 0, 1);
            for (int i = 0; i < 60; i++) sim.Tick(1 / 60f, tip, 0, 0);
            Assert.That(sim.Cast(new Vector3(0, 0.65f, 1).normalized * FishingSim.Pace(load, true)));
            for (int i = 0; i < 600 && sim.FloatPosition.y > 0.02f; i++) sim.Tick(1 / 60f, tip, 0, 0);
            return sim.FloatPosition.z;
        }
        float click = Flies(0.05f), pool = Flies(0.6f), far = Flies(1.15f), more = Flies(1.35f), full = Flies(1.6f);
        TestContext.WriteLine($"click {click:0.0}, 0.6 s {pool:0.0}, 1.15 s {far:0.0}, 1.35 s {more:0.0}, full {full:0.0} m from the tip");
        Assert.That(click, Is.InRange(0.5f, 3.5f));
        Assert.That(pool, Is.InRange(3.5f, 7));
        Assert.That(far, Is.InRange(6, 10));
        Assert.That(more, Is.InRange(9, 15));
        Assert.That(full, Is.GreaterThan(30));
    }

    [Test]
    public void EachKindComesWhereAndWhenItShould()
    {
        var dice = new System.Random(1);
        float Share(string name, Waters waters, float depth, float hour)
        {
            int came = 0;
            for (int i = 0; i < 2000; i++) if (Species.Choose(new Spot { waters = waters, depth = depth, hour = hour }, () => (float)dice.NextDouble(), _ => false, out _, out _)?.name == name) came++;
            return came / 2000f;
        }
        Assert.That(Share("산천어", Waters.Stream, 0.6f, 12), Is.EqualTo(1));
        Assert.That(Share("열목어", Waters.Fall, 2, 6), Is.InRange(0.3f, 0.6f));
        Assert.That(Share("열목어", Waters.Fall, 2, 13), Is.Zero);
        Assert.That(Share("쏘가리", Waters.Lake | Waters.Rocks, 2, 19), Is.InRange(0.4f, 0.7f));
        Assert.That(Share("쏘가리", Waters.Lake, 2, 19), Is.Zero);
        Assert.That(Share("잉어", Waters.Lake | Waters.Bay, 2.5f, 16), Is.InRange(0.2f, 0.6f));
        Assert.That(Share("붕어", Waters.Lake, 1.2f, 6), Is.GreaterThan(0.4f));
        Assert.That(Share("붕어", Waters.Lake, 4, 6), Is.Zero);
        Assert.That(Share("빙어", Waters.Lake | Waters.Island, 4, 7), Is.GreaterThan(0.6f));
        Assert.That(Share("자치", Waters.Lake | Waters.Middle, 12, 22), Is.InRange(0.05f, 0.2f));
        Assert.That(Species.Bites(new Spot { waters = Waters.Lake, depth = 1.2f, hour = 13 }), Is.False);
        Assert.That(Species.Bites(new Spot { waters = Waters.Lake, depth = 1.2f, hour = 6 }));
        Assert.That(Species.Bites(new Spot { waters = Waters.Lake, depth = 1.7f, hour = 13 }));
    }

    [Test]
    public void EveryKindThatCanBeKeptHasATaste()
    {
        foreach (var s in Species.All.Where(s => !s.spared)) Assert.That(Flavour.For(s.name).line, Is.Not.Null, s.name + " has no taste written");
    }

    /// The waters of the map as the table knows them, at a depth one would fish there.
    static readonly (string name, Waters waters, float depth)[] Places =
    {
        ("lake shore", Waters.Lake, 1.2f), ("lake drop-off", Waters.Lake, 3), ("reeds", Waters.Lake, 1.1f), ("bay of drowned trees", Waters.Lake | Waters.Bay, 2.5f),
        ("boulders", Waters.Lake | Waters.Rocks, 2), ("off the island", Waters.Lake | Waters.Island, 4), ("middle", Waters.Lake | Waters.Middle, 12),
        ("brook pool", Waters.Stream, 0.6f), ("plunge pool", Waters.Fall, 2), ("pond", Waters.Pond, 2), ("tarn", Waters.Tarn, 2.5f),
    };
    static readonly (string name, float hour)[] Parts = { ("dawn", 6), ("morning", 9.5f), ("noon", 14), ("evening", 19), ("night", 22.5f), ("deep night", 2) };

    /// Who comes where and when, as shares of 3000 bites: written to the log as a table, and every water has somebody at every part of the day.
    [Test]
    public void EveryWaterHasFishAtEveryHour()
    {
        var empty = new System.Collections.Generic.List<string>();
        var table = new System.Text.StringBuilder("WHO");
        foreach (var (place, waters, depth) in Places)
            foreach (var (part, hour) in Parts)
            {
                var dice = new System.Random(7);
                var got = new System.Collections.Generic.Dictionary<string, int>();
                int none = 0;
                for (int i = 0; i < 3000; i++)
                {
                    var who = Species.Choose(new Spot { waters = waters, depth = depth, hour = hour, weeds = place == "reeds" ? 1 : 0 }, () => (float)dice.NextDouble(), _ => false, out _, out _);
                    if (who == null) none++; else got[who.name] = got.TryGetValue(who.name, out int n) ? n + 1 : 1;
                }
                table.Append($"\n{place} {part}: " + string.Join(", ", got.OrderByDescending(g => g.Value).Select(g => $"{g.Key} {g.Value * 100 / 3000}%")) + (none > 0 ? $" (none {none * 100 / 3000}%)" : ""));
                if (got.Count == 0) empty.Add($"{place} {part}");
            }
        Debug.Log(table);
        // The open shallows by day are meant to be empty: one casts further, or into the reeds.
        Assert.That(empty, Is.EquivalentTo(new[] { "lake shore morning", "lake shore noon", "lake shore evening" }));
    }

    [Test]
    public void AFishLongOutOfTheWaterNeedsLongerInIt()
    {
        Assert.That(Revival.Tired(5, false), Is.Zero, "landed and let go at once");
        Assert.That(Revival.Tired(30, false), Is.GreaterThan(Revival.Tired(30, true)), "a big fish lasts longer in the air");
        Assert.That(Revival.Holding(Revival.Tired(40, false), false), Is.GreaterThan(Revival.Holding(Revival.Tired(20, false), false)));
        Assert.That(Revival.Holding(0.5f, true), Is.LessThan(Revival.Holding(0.5f, false)), "running water revives it sooner");
        Assert.That(Revival.Weak(Revival.Tired(25, false)), Is.False);
        Assert.That(Revival.Weak(Revival.Tired(60, false)), Is.True, "a minute in the hands is too long for a small trout");
    }

    [Test]
    public void EveryEntryIsWhole()
    {
        Assert.That(Species.All.Select(s => s.name).Distinct().Count(), Is.EqualTo(Species.All.Length));
        foreach (var s in Species.All)
        {
            Assert.That(s.model, Is.Not.Empty, s.name);
            Assert.That(s.lengthAtKg, Is.InRange(0.3f, s.name == Species.Eel ? 0.95f : 0.7f), s.name); // an eel is long for its weight
            Assert.That(s.haunts, Is.Not.Empty, s.name);
            Assert.That(s.taste.Length, Is.EqualTo(Enum.GetValues(typeof(Offer)).Length - 1), s.name); // the hopper reads the caddis column
            foreach (var h in s.haunts)
            {
                Assert.That(h.small > 0 && h.large >= h.small && h.rare > 0 && h.waters != 0, s.name);
                Assert.That(h.chance, Is.InRange(0.01f, 1), s.name);
            }
        }
    }

    /// From the strike on: what happened, how deep it kept on average, and how it ended. `reel` is how hard the hand winds, given the line's tension.
    static (string events, float deep, FishState end) Fought(Nature nature, float kg, float strength, int seed, Func<float, float> reel, float bottom = 6)
    {
        var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed) { Bottom = bottom };
        string events = "";
        float now = 0, took = -1, deep = 0;
        int hooked = 0;
        sim.Happened += e => { events += $"{e} "; if (e == FishingEvent.Take) took = now; };
        for (int i = 0; i < 60 * 200 && sim.Fish is not (FishState.Landed or FishState.Leaving) && !sim.LineBroken; i++)
        {
            now = i / 60f;
            if (i == 60) sim.Cast(new Vector3(2, 8, 13));
            if (i == 600) sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, nature);
            if (took > 0 && now > took + 0.6f) { sim.Strike(); took = -1; }
            bool on = sim.Fish == FishState.Hooked;
            sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, on ? reel(sim.Tension) : 0);
            if (on) { deep += -sim.FishPosition.y; hooked++; }
        }
        return (events, deep / Mathf.Max(1, hooked), sim.Fish);
    }

    [Test]
    public void AMandarinLeftAmongStonesIsLostThere()
    {
        var mandarin = Species.Of("쏘가리").nature;
        int lostSoft = 0, lostHard = 0;
        for (int seed = 1; seed < 7; seed++)
        {
            // A hand that only takes in what the fish gives.
            if (Fought(mandarin, 0.8f, 14, seed, t => t < 1.5f ? 0.6f : 0, 2.5f).events.Contains("Snagged")) lostSoft++;
            // One that hauls whenever it does not run.
            if (Fought(mandarin, 0.8f, 14, seed, t => t < 7.5f ? 1 : 0, 2.5f).events.Contains("Snagged")) lostHard++;
        }
        Assert.That(lostSoft, Is.GreaterThanOrEqualTo(3));
        Assert.That(lostHard, Is.LessThan(lostSoft));
        Assert.That(Fought(Nature.Plain, 0.8f, 14, 1, t => t < 1.5f ? 0.6f : 0, 2.5f).events, Does.Not.Contain("Snagged"));
    }

    /// A whole catch by a fixed hand, in numbers. They were written down before the natures of fish moved into the table.
    static string Story(int seed, float kg, float strength, Nature nature)
    {
        var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed);
        string events = "";
        float now = 0, took = -1, hardest = 0;
        sim.Happened += e => { events += $"{e}@{now:0.0} "; if (e == FishingEvent.Take) took = now; };
        for (int i = 0; i < 60 * 260 && sim.Fish != FishState.Landed; i++)
        {
            now = i / 60f;
            if (i == 60) sim.Cast(new Vector3(2, 8, 13));
            if (i == 600) sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, nature);
            if (took > 0 && now > took + 0.6f) { sim.Strike(); took = -1; }
            sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, sim.Fish == FishState.Hooked && sim.Tension < 7 ? 0.95f : 0);
            hardest = Mathf.Max(hardest, sim.Tension);
        }
        return $"{events}{sim.Fish} {now:0.00} {hardest:0.00} {sim.LineLength:0.00} {sim.FishPosition.x:0.00} {sim.FishPosition.y:0.00} {sim.FishPosition.z:0.00}";
    }

    static readonly string[] Known =
    {
        "0.06 1: Splash@2.8 Nibble@15.8 Nibble@17.4 Take@18.6 Hooked@19.2 Landed@40.2 Landed 40.23 2.01 1.27 -0.18 0.56 -0.75",
        "0.06 2: Splash@2.8 Nibble@16.0 Nibble@17.9 Nibble@18.9 Nibble@20.2 Nibble@20.9 Take@21.6 Hooked@22.2 Landed@43.4 Landed 43.37 1.97 1.14 -0.90 0.81 -0.39",
        "1.2 1: Splash@2.8 Nibble@15.8 Nibble@17.4 Take@18.6 Hooked@19.2 Landed@47.0 Landed 47.03 8.00 2.98 0.75 -0.03 2.89",
        "1.2 2: Splash@2.8 Nibble@16.0 Nibble@17.9 Nibble@18.9 Nibble@20.2 Nibble@20.9 Take@21.6 Hooked@22.2 Landed@48.5 Landed 48.45 8.00 2.99 2.34 -0.01 1.86",
        "0.5 1: Splash@2.8 Nibble@15.8 Nibble@17.4 Take@18.6 Hooked@19.2 Landed@39.1 Landed 39.13 7.56 3.01 0.58 0.00 2.92",
        "0.5 2: Splash@2.8 Nibble@16.0 Nibble@17.9 Nibble@18.9 Nibble@20.2 Nibble@20.9 Take@21.6 Hooked@22.2 Landed@41.9 Landed 41.92 7.22 3.03 2.23 -0.01 1.97",
        "1.5 1: Splash@2.8 Take@16.8 Hooked@17.4 Landed@55.3 Landed 55.28 8.00 2.99 1.19 -0.49 2.36",
        "1.5 2: Splash@2.8 Take@17.5 Hooked@18.1 Landed@58.6 Landed 58.55 7.83 3.19 -1.10 -0.45 2.78",
        "4.7 1: Splash@2.8 Nibble@15.8 Nibble@17.4 Take@18.6 Hooked@19.2 Landed@99.8 Landed 99.75 8.00 2.92 -0.62 -0.03 2.93",
        "4.7 2: Splash@2.8 Nibble@16.0 Nibble@17.9 Nibble@18.9 Nibble@20.2 Nibble@20.9 Take@21.6 Hooked@22.2 Landed@94.6 Landed 94.57 8.00 2.93 1.66 -0.06 2.48",
    };

    [Test]
    public void TheFirstFiveFightAsBefore()
    {
        string all = "";
        foreach (var (kg, strength, digs) in new[] { (0.06f, 0.6f, false), (1.2f, 12f, false), (0.5f, 6.5f, false), (1.5f, 19.5f, true), (4.7f, 34f, false) })
            for (int seed = 1; seed < 3; seed++) all += $"{kg} {seed}: {Story(seed, kg, strength, digs ? Nature.Digger : Nature.Plain)}\n";
        Assert.That(all.Trim().Split('\n'), Is.EqualTo(Known));
    }
}
