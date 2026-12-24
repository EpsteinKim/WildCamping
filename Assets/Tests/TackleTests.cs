using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class TackleTests
{
    static Vector3 Tip(float swing, float _)
    {
        float up = (38 - swing) * Mathf.Deg2Rad;
        return new Vector3(0.18f, 1.4f, 0.4f + swing / 75 * 0.15f) + FlyLine.Lean(swing) * new Vector3(0, Mathf.Sin(up), Mathf.Cos(up)) * 2.7f;
    }

    /// Back and forward strokes of the same length, then nothing. `each` sees the line after every frame.
    static FlyLine Cast(int fps, float stroke, int strokes, Action<FlyLine, float> each = null, Vector3 where = default, Vector3 aim = default)
    {
        Vector3 There(float swing, float t) => where + Tip(swing, t);
        var line = new FlyLine(There(0, 1)) { Aim = aim };
        for (int f = 0; f < 10 * fps; f++)
        {
            float t = f / (float)fps - 0.5f;
            int n = Mathf.FloorToInt((t + 1e-4f) / stroke);
            for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i]) = (0, -2);
            line.Tick(1f / fps, There, t >= -1e-4f && n < strokes && n % 2 == 0, 0);
            each?.Invoke(line, t);
        }
        return line;
    }

    /// FishingSounds lets the line hiss out through the rings as fast as Length grows during a cast: a loaded cast has to shoot line at a speed one hears.
    [Test]
    public void ALoadedCastShootsLineQuicklyEnoughToBeHeard()
    {
        float was = 0, fastest = 0, shot = 0;
        Cast(60, 1, 4, (l, t) =>
        {
            float paid = l.Casting && was > 0 ? (l.Length - was) * 60 : 0;
            (fastest, shot, was) = (Mathf.Max(fastest, paid), shot + Mathf.Max(0, paid) / 60, l.Length);
        });
        TestContext.WriteLine($"fastest {fastest:0.0} m/s, shot {shot:0.0} m");
        Assert.That(fastest, Is.GreaterThan(2), "the shooting sound starts at 0.5 m/s and is full at 12");
        Assert.That(shot, Is.GreaterThan(1));
    }

    [Test]
    public void GoodTimingCarriesTheFlyFarAndBadTimingShort()
    {
        float good = Cast(60, 1, 4).Fly.z, hurried = Cast(60, 0.4f, 4).Fly.z;
        TestContext.WriteLine($"good {good}, hurried {hurried}");
        Assert.That(good, Is.InRange(10, 16));
        Assert.That(hurried, Is.LessThan(good * 0.6f));
    }

    /// How many pixels of a 1440p picture lie between the two legs of the loop, as the caster sees it, at its widest during the last forward cast.
    static float Open(out string seen, out Vector3 fly)
    {
        var text = new System.Text.StringBuilder();
        float most = 0;
        var line = Cast(60, 1, 4, (l, t) =>
        {
            if (t is < 3.2f or > 4.1f) return;
            float gap = 0, where = 0;
            for (int i = 0; i < l.Count; i++)
                for (int k = i + 4; k < l.Count; k++)
                {
                    Vector3 p = l.Points[i] - new Vector3(0, 1.65f, 0), q = l.Points[k] - new Vector3(0, 1.65f, 0);
                    if (p.z < 1.5f || Mathf.Abs(p.z - q.z) > 0.15f || p.y / p.z > 0.64f || q.y / q.z > 0.64f) continue;
                    float apart = Mathf.Abs(p.x / p.z - q.x / q.z) * 1130;
                    if (apart > gap) (gap, where) = (apart, p.z);
                }
            if (Mathf.RoundToInt((t - 3.2f) * 60) % 4 == 0) text.Append($" {t - 3:0.00}s {gap:0}px@{where:0.0}m");
            most = Mathf.Max(most, gap);
        });
        seen = text.ToString();
        fly = line.Fly;
        return most;
    }

    [Test]
    public void TheLoopIsSeenAndGoesStraightAhead()
    {
        float gap = Open(out string seen, out var fly);
        TestContext.WriteLine($"{gap} px, fly {fly}:{seen}");
        Assert.That(gap, Is.GreaterThan(250));
        Assert.That(Mathf.Abs(fly.x), Is.LessThan(1));
    }

    [Test]
    public void TheCastIsTheSameFarFromTheMiddleOfTheMap()
    {
        var where = new Vector3(1031, 0, -1466);
        Assert.That(Vector3.Distance(Cast(60, 1, 4, null, where).Fly - where, Cast(60, 1, 4).Fly), Is.LessThan(0.3f));
    }

    /// A fish that took the fly or the lure is fought where the angler stands, a kilometre off as well as at nought.
    [Test]
    public void AHookedFishStaysWhereItTook()
    {
        foreach (var where in new[] { Vector3.zero, new Vector3(1031, 0, 230) })
        {
            var sim = new FishingSim(where + Rod, 0, 1, true);
            var at = where + new Vector3(0.5f, -0.5f, 9);
            sim.Carry(at, where + Rod, 0);
            Assert.That(sim.Hook(at, 0.5f, 6));
            sim.Tick(1 / 60f, where + Rod, 0, 0);
            Assert.That(Vector3.Distance(sim.FishPosition, at), Is.LessThan(0.1f));
            Assert.That(Vector3.Distance(sim.Line[0], where + Rod), Is.LessThan(0.01f));
        }
    }

    /// In a stream the bait drifts on, and the fish with it, so that it still gets there.
    [Test]
    public void AFishReachesABaitThatDrifts()
    {
        var sim = new FishingSim(Rod, 0, 1);
        sim.Cast(new Vector3(0, 6, 10));
        for (int f = 0; f < 240; f++) sim.Tick(1 / 60f, Rod, 0, 0);
        sim.Current = Vector3.forward * 0.4f;
        for (int f = 0; f < 60; f++) sim.Tick(1 / 60f, Rod, 0, -0.5f);
        Assert.That(sim.SendFish(sim.HookPosition + new Vector3(2, 0, 2), 0.3f, 4));
        for (int f = 0; f < 900 && sim.Fish == FishState.Approaching; f++) sim.Tick(1 / 60f, Rod, 0, -0.5f);
        Assert.That(sim.Fish, Is.EqualTo(FishState.Nibbling));
    }

    /// Hauled in with the hand on the spool a stuck lure costs the line, after long enough to think better of it; with the drag on it costs nothing.
    [Test]
    public void AStuckLureBreaksTheLineOnlyWhenHauled([Values(30, 120)] int fps)
    {
        float Lasts(float drag)
        {
            var sim = new FishingSim(Rod, 0, 1, true) { Floor = -2 };
            sim.Cast(new Vector3(0, 9, 16));
            for (int f = 0; f < 6 * fps; f++) sim.Tick(1f / fps, Rod, 0, 0);
            (sim.Stuck, sim.Drag) = (true, drag);
            for (int f = 0; f < 20 * fps; f++) { sim.Tick(1f / fps, Rod, 0, 0.95f); if (sim.LineBroken) return f / (float)fps; }
            return 99;
        }
        TestContext.WriteLine($"breaks after {Lasts(30)} s");
        Assert.That(Lasts(30), Is.InRange(1.5f, 8));
        Assert.That(Lasts(8), Is.EqualTo(99));
    }

    [Test]
    public void AFishRunsUnderTheHullAndIsNotLiftedThroughIt()
    {
        int under = 0;
        for (int seed = 1; seed < 16; seed++)
        {
            var sim = new FishingSim(Rod, 0, seed, true);
            var at = new Vector3(0, -0.5f, 3.5f);
            sim.Carry(at, Rod, 0);
            sim.Hook(at, 0.8f, 9);
            sim.Bottom = 9;
            (sim.Shelter, sim.Barred) = (new Vector3(0, 0, -0.5f), true);
            float near = 9;
            for (int f = 0; f < 60 * 60 && sim.Fish == FishState.Hooked; f++) { sim.Tick(1 / 60f, Rod, 0, sim.Tension < 6 ? 0.95f : 0); near = Mathf.Min(near, sim.FishPosition.z); }
            Assert.That(sim.Fish, Is.Not.EqualTo(FishState.Landed));
            if (near < -0.5f) under++;
        }
        TestContext.WriteLine($"{under} of 15 went under");
        Assert.That(under, Is.GreaterThan(5));
    }

    [Test]
    public void AStuckHookComesOutFromTheOtherSideWhenPulled()
    {
        var caught = new Vector3(0, 0, 20);
        Vector3 Round(float degrees) => Quaternion.Euler(0, degrees, 0) * caught;
        Assert.That(Snag.Slips(Round(30), caught, 1.5f, 6, false), Is.False);
        Assert.That(Snag.Slips(Round(60), caught, 1.5f, 6, false), Is.True);
        Assert.That(Snag.Slips(Round(60), caught, 1.5f, 6, true), Is.False, "wood holds from more sides");
        Assert.That(Snag.Slips(Round(80), caught, 1.5f, 6, true), Is.True);
        Assert.That(Snag.Slips(Round(80), caught, 1.5f, 0.3f, true), Is.False, "slack");
        Assert.That(Snag.Slips(new Vector3(0, 0, 1), caught, 3, 6, true), Is.True, "from right above");
    }

    [Test]
    public void FishHoldWhereTheWaterChanges()
    {
        // A run of 1.2 m/s with slack water beside it from x = 0 on.
        float Run(Vector3 p) => p.x < 0 ? 1.2f : 0.15f;
        Assert.That(Lies.Seam(Run, new Vector3(0.4f, 0, 0)), Is.GreaterThan(0.9f), "on the slow side of the seam");
        Assert.That(Lies.Seam(Run, new Vector3(-0.4f, 0, 0)), Is.InRange(0.4f, 0.7f), "on the quick side");
        Assert.That(Lies.Seam(Run, new Vector3(-5, 0, 0)), Is.Zero, "in the middle of the run");
        Assert.That(Lies.Seam(Run, new Vector3(5, 0, 0)), Is.Zero, "in the slack");
        float Banked(Vector3 p) => p.x > 0 ? float.NaN : 1.2f;
        Assert.That(Lies.Seam(Banked, new Vector3(-0.4f, 0, 0)), Is.Zero, "the bank is no seam");
        float Bank(Vector3 p) => p.x > 0 ? 0.5f : -1.5f;
        Assert.That(Lies.Drop(Bank, new Vector3(-0.5f, 0, 0), 1.5f, 0), Is.Zero, "nor a drop-off");
        float Bowl(Vector3 p) => -0.6f * p.z;
        Assert.That(Lies.Drop(Bowl, new Vector3(0, 0, 4), 2.4f, 0), Is.Zero, "an even slope has no lip");

        // A shelf at 0.8 m that falls to 3 m from z = 10 on.
        float Shelf(Vector3 p) => p.z < 10 ? -0.8f : -0.8f - Mathf.Min(2.2f, (p.z - 10) * 1.5f);
        Assert.That(Lies.Drop(Shelf, new Vector3(0, 0, 10), 0.8f, 0), Is.GreaterThan(0.9f), "on the lip");
        Assert.That(Lies.Drop(Shelf, new Vector3(0, 0, 3), 0.8f, 0), Is.Zero, "on the flat shelf");
        Assert.That(Lies.Drop(Shelf, new Vector3(0, 0, 30), 3, 0), Is.Zero, "out in the deep");
        Assert.That(Lies.Drop(Shelf, new Vector3(0, 0, 10), 0.2f, 0), Is.Zero, "too shallow to hold one");

        Assert.That(Lies.Shade(2, 1), Is.EqualTo(1));
        Assert.That(Lies.Shade(3, 0), Is.Zero, "no shade at night");
        Assert.That(Lies.Inlet(5), Is.EqualTo(1));
        Assert.That(Lies.Inlet(40), Is.Zero);

        var open = new Reading();
        var seam = new Reading { seam = 1 };
        var all = new Reading { seam = 1, drop = 1, shade = 1, wood = 1, inlet = 1 };
        Assert.That(open.Bites, Is.EqualTo(1));
        Assert.That(open.Best.lie, Is.EqualTo(Lie.None));
        Assert.That(seam.Bites, Is.InRange(1.9f, 2.2f));
        Assert.That(seam.Best.lie, Is.EqualTo(Lie.Seam));
        Assert.That(all.Bites, Is.EqualTo(2.4f), "a ceiling, so one place is never the whole game");
        Assert.That(new Reading { drop = 0.5f, wood = 0.8f }.Best.lie, Is.EqualTo(Lie.Wood));
    }

    /// The rod leans out to the side as it casts; aimed, the fly still lands where the caster looks, here straight ahead.
    [Test]
    public void AnAimedFlyLandsWhereOneLooks([Values(30, 120)] int fps)
    {
        float Off(FlyLine line) => Vector2.SignedAngle(Vector2.up, new Vector2(line.Fly.x, line.Fly.z));
        // As Angler sets it: from the tip, held off to the side, to the point 13 m ahead of the caster.
        var from = Tip(0, 0);
        var aimed = Cast(fps, 0.9f, 4, aim: Vector3.ProjectOnPlane(new Vector3(0, 0, 13) - from, Vector3.up).normalized);
        TestContext.WriteLine($"aimed {Off(aimed):0.0} degrees, {aimed.Fly.z:0.0} m out; left to the stroke {Off(Cast(fps, 0.9f, 4)):0.0} degrees");
        Assert.That(aimed.Fly.z, Is.GreaterThan(6));
        Assert.That(Mathf.Abs(Off(aimed)), Is.LessThan(6)); // this bare rod swings unlike the held one: TackleCheck.Aim measures the game (under 3 degrees)
    }

    [Test]
    public void TheOldTroutFeedsAtTheHatchAndIsEasilyPutDown()
    {
        Assert.That(Wise.About(19, 0), Is.True, "an evening");
        Assert.That(Wise.About(13, 0), Is.False, "deep at noon");
        Assert.That(Wise.About(19, 19.5), Is.False, "frightened half an hour ago");
        Assert.That(Wise.About(24 + 19, 19 + Wise.Learnt), Is.False, "hooked yesterday evening");
        Assert.That(Wise.About(48 + 19.5, 19 + Wise.Learnt), Is.True, "two days on");
        Assert.That(Wise.Frightened(0.4f, 20), Is.True, "the fly on its head");
        Assert.That(Wise.Frightened(1.2f, 20), Is.False, "a fly just beside it");
        Assert.That(Wise.Frightened(9, 4), Is.True, "wading over to it");
    }

    [Test]
    public void TheFishFeedSomewhereElseFromDayToDay()
    {
        Assert.That(Feeding.Today(3, 0.6f, 1), Is.EqualTo(Feeding.Ground.Mouth), "after rain, where the brook brings food in");
        Assert.That(Feeding.Today(3, 0, 1.3f), Is.EqualTo(Feeding.Ground.Downwind), "a strong wind");
        var days = System.Linq.Enumerable.Range(0, 12).Select(d => Feeding.Today(d, 0, 1)).ToList();
        TestContext.WriteLine(string.Join(" ", days));
        Assert.That(days.Distinct().Count(), Is.GreaterThanOrEqualTo(3), "ordinary days differ");
        Assert.That(System.Linq.Enumerable.Range(0, 11).Count(d => days[d] == days[d + 1]), Is.LessThan(5), "and seldom twice running");
        Assert.That(Feeding.Today(0, 0, 1), Is.EqualTo(Feeding.Ground.Downwind), "the first day by the camp");
        Assert.That(Feeding.Near(10), Is.EqualTo(1));
        Assert.That(Feeding.Near(60), Is.Zero);
    }

    [Test]
    public void AHatchWantsAFlyLikeIt()
    {
        Assert.That(Hatches.Now(13, 0), Is.EqualTo(Insect.None), "noon");
        Assert.That(Hatches.Now(19, 0.5f), Is.EqualTo(Insect.None), "rain");
        var evenings = System.Linq.Enumerable.Range(0, 10).Select(d => Hatches.Now(d * 24 + 19, 0)).ToList();
        TestContext.WriteLine(string.Join(" ", evenings));
        Assert.That(evenings, Has.Member(Insect.Midge).And.Member(Insect.Mayfly));
        Assert.That(Hatches.Now(3 * 24 + 6, 0), Is.EqualTo(Hatches.Now(3 * 24 + 19, 0)), "one kind all day");
        Assert.That(Hatches.Matches(1, Insect.Midge) && Hatches.Matches(2, Insect.Mayfly), Is.True);
        Assert.That(Hatches.Matches(0, Insect.Midge) || Hatches.Matches(2, Insect.Midge) || Hatches.Matches(0, Insect.Mayfly), Is.False);
        Assert.That(Hatches.Matches(0, Insect.None), Is.True, "out of a hatch the brown fly does");
    }

    /// A lure lifted half a metre and let fall back to the bed, over and over: the jigging fish takes it on a fall; a cast lure moved like that near the bed is left.
    [Test]
    public void AJiggedLureIsTakenOnTheFall([Values(30, 120)] int fps)
    {
        Vector3 Lure(float t) { float k = t % 1.6f; return new Vector3(0, 0.05f + (k < 0.3f ? k / 0.3f : Mathf.Max(0, 1 - (k - 0.3f) / 1.1f)) * 0.5f, 0); }
        (ChaseState state, bool falling, float when) Run(bool jig, int seed)
        {
            var c = new Chase(new Vector3(1.5f, 0.3f, 0), Lure(0), false, seed, false, 0, jig);
            bool falling = false;
            for (int f = 0; f < 40 * fps && c.State is not (ChaseState.Taken or ChaseState.Gone); f++)
            {
                float t = f / (float)fps;
                falling = Lure(t + 1f / fps).y < Lure(t).y;
                c.Tick(1f / fps, Lure(t + 1f / fps), (Lure(t + 1f / fps) - Lure(t)).magnitude * fps, 0);
                if (c.State is ChaseState.Taken or ChaseState.Gone) return (c.State, falling, t);
            }
            return (c.State, falling, 40);
        }
        int taken = 0, onFall = 0, plain = 0;
        for (int seed = 1; seed <= 10; seed++)
        {
            var (state, falling, _) = Run(true, seed);
            if (state == ChaseState.Taken) { taken++; if (falling) onFall++; }
            if (Run(false, seed).state == ChaseState.Taken) plain++;
        }
        TestContext.WriteLine($"jigged: {taken} of 10 taken, {onFall} on the fall; cast and worked near the bed: {plain} of 10");
        Assert.That(taken, Is.GreaterThanOrEqualTo(7));
        Assert.That(onFall, Is.EqualTo(taken));
        Assert.That(plain, Is.LessThanOrEqualTo(2));
    }

    [Test]
    public void TheEdgeOfALanternsLightIsALie()
    {
        Assert.That(Lies.LampEdge(0.5f), Is.Zero, "under the lantern, where everything sees the angler");
        Assert.That(Lies.LampEdge(4), Is.EqualTo(1), "the edge of the light");
        Assert.That(Lies.LampEdge(10), Is.Zero, "out in the dark");
        Assert.That(new Reading { lamp = 1, drop = 0.4f }.Best.lie, Is.EqualTo(Lie.Lamp));
        Assert.That(new Reading { foam = 0.8f, weed = 0.5f }.Best.lie, Is.EqualTo(Lie.Foam));
    }

    [Test]
    public void TheBrookRisesBrownAfterRainAndClearsInADayAndAHalf()
    {
        float Long(double t) => Spate.Of(t, 5, 1);
        Assert.That(Long(-1), Is.Zero, "before it");
        Assert.That(Long(1), Is.LessThan(Long(4)), "rising while it rains");
        Assert.That(Long(5), Is.GreaterThan(0.85f), "full at the end of a long rain");
        Assert.That(Long(5 + 12), Is.InRange(0.25f, 0.6f), "half a day on, still coloured");
        Assert.That(Long(5 + Spate.Clears), Is.LessThan(0.02f), "clear a day and a half on");
        Assert.That(Spate.Of(1, 0.5f, 0.4f), Is.LessThan(0.1f), "a shower hardly stirs it");
        Assert.That(Spate.Of(3, 5, 0), Is.Zero, "a dry spell");
    }

    [Test]
    public void ASpotFishedHardGrowsWaryAndRecovers()
    {
        Pressure.All.Clear();
        var spot = new Vector3(10, 0, 10);
        const double day = 24;
        Assert.That(Pressure.Factor(spot, day + 20), Is.EqualTo(1));
        Pressure.Add(spot, 19); Pressure.Add(spot, 19.5);
        Assert.That(Pressure.Factor(spot, 20), Is.EqualTo(1), "the first day is free");
        Pressure.All.Clear();
        for (int i = 0; i < 4; i++) Pressure.Add(spot + Vector3.right * i, day + 19 + i * 0.2);
        float evening = Pressure.Factor(spot, day + 20), aside = Pressure.Factor(spot + Vector3.forward * 60, day + 20), morning = Pressure.Factor(spot, day + 20 + 12), later = Pressure.Factor(spot, day + 20 + 48);
        TestContext.WriteLine($"after four fish {evening:0.00}, 60 m away {aside:0.00}, next morning {morning:0.00}, two days on {later:0.00}");
        Assert.That(evening, Is.InRange(0.5f, 0.55f), "never below a half");
        Pressure.All.Clear();
        for (int i = 0; i < 2; i++) Pressure.Add(spot, day + 19, true);
        float released = Pressure.Factor(spot, day + 19);
        Pressure.All.Clear();
        Pressure.Add(spot, day + 19);
        Assert.That(released, Is.EqualTo(Pressure.Factor(spot, day + 19)).Within(0.01f), "two let go as one kept");
        Pressure.All.Clear();
        for (int i = 0; i < 4; i++) Pressure.Add(spot + Vector3.right * i, day + 19 + i * 0.2);
        Assert.That(aside, Is.EqualTo(1));
        Assert.That(morning, Is.GreaterThan(evening + 0.1f));
        Assert.That(later, Is.GreaterThan(0.95f));
        Pressure.All.Clear();
    }

    /// The evening signs say what tomorrow brings, and only then.
    [Test]
    public void TheEveningTellsTomorrow()
    {
        int rainy = 0, dry = 0, wrong = 0, misty = 0, midge = 0;
        for (int d = 1; d < 40; d++)
        {
            double evening = d * 24 + 20.5;
            bool rain = Tomorrow.Rain(evening), haze = Weather.At(evening).High > 0.4f;
            if (rain) rainy++; else dry++;
            if (!rain && haze && !Weather.Of(d).Comes) wrong++; // a haze with no rain coming
            if (rain && !haze) wrong++;
            if (Tomorrow.Mist(evening + 0.5) > 0.3f) { misty++; if (Tomorrow.Hatch(evening) != Insect.Midge) wrong++; }
            if (Tomorrow.Hatch(evening) == Insect.Midge) midge++;
        }
        TestContext.WriteLine($"39 evenings: {rainy} before rain, {dry} before a dry day, {misty} misty, {midge} before a midge dawn, {wrong} wrong");
        Assert.That(wrong, Is.Zero);
        Assert.That(rainy, Is.GreaterThan(0));
        Assert.That(misty, Is.EqualTo(midge));
        Assert.That(Tomorrow.Mist(5 * 24 + 23.9), Is.LessThan(0.05f), "gone before midnight");
    }

    /// The camp's beach shelves 9 cm a metre: a lantern set a step up from the water's edge is by the water, and its lit water is found where it is deep enough.
    [Test]
    public void ALanternAtTheCampsEdgeLightsWaterDeepEnough()
    {
        float Beach(Vector3 p) => -0.09f * p.x; // water to -x, the edge at x = 0
        var lamp = new Vector3(0.5f, 0, 0);
        Assert.That(Lies.LampWater(Beach, lamp, out var toward, out var spot), Is.True, "half a metre up the beach");
        TestContext.WriteLine($"toward {toward}, lit water {spot}, {Beach(spot):0.00} m deep");
        Assert.That(Vector3.Angle(toward, Vector3.left), Is.LessThan(35));
        Assert.That(Beach(spot), Is.GreaterThanOrEqualTo(0.6f));
        Assert.That(Vector3.Distance(spot, lamp), Is.LessThanOrEqualTo(8));
        Assert.That(Lies.LampLit(lamp, spot, spot), Is.EqualTo(1), "the fish are where the light reaches the deep enough water");
        Assert.That(Lies.LampWater(Beach, new Vector3(3, 0, 0), out _, out _), Is.False, "three metres up the beach is not by the water");
    }

    /// Across a current the line bellies downstream and drags the fly; a mend upstream buys seconds of free drift.
    [Test]
    public void AMendUpstreamTakesTheDragOff([Values(30, 120)] int fps)
    {
        var current = new Vector3(0.9f, 0, 0);
        float[] Drift(bool mend)
        {
            var line = Cast(fps, 0.9f, 4);
            var slip = new float[12]; var n = new int[12];
            for (int f = 0; f < 12 * fps; f++)
            {
                float t = f / (float)fps;
                for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i], line.Flow[i]) = (0, -2, current);
                if (mend && f == 4 * fps) line.Mend(-current, 1.5f);
                line.Tick(1f / fps, (swing, _) => Tip(swing, 0), false, 0);
                slip[(int)t] += new Vector2(line.FlySpeed.x - current.x, line.FlySpeed.z - current.z).magnitude; n[(int)t]++;
            }
            for (int i = 0; i < 12; i++) slip[i] /= n[i];
            return slip;
        }
        var plain = Drift(false); var mended = Drift(true);
        TestContext.WriteLine("drag each second, plain:  " + string.Join(" ", plain.Select(v => v.ToString("0.00"))));
        TestContext.WriteLine("drag each second, mended: " + string.Join(" ", mended.Select(v => v.ToString("0.00"))));
        float Mean(float[] a) => (a[5] + a[6] + a[7] + a[8]) / 4;
        Assert.That(Mean(mended), Is.LessThan(Mean(plain) * 0.8f));
        // The mend itself moves the line, not the fly (FlyLine.Mend): in the second it is made the fly goes no faster than the drag it had.
        Assert.That(mended[4], Is.LessThanOrEqualTo(plain[4] + 0.15f), $"the fly dragged by the mend: {mended[4]:0.00} m/s against {plain[4]:0.00} unmended");
    }

    /// A mend keeps the line's length: at any angle of the current to the line it moves the fly less than 0.2 m beyond where the current alone
    /// would have taken it, and the drag after it is no more than without (review measured 0.9 m at 90 degrees, 1.8 m at 135, before).
    [Test]
    public void AMendDoesNotSnatchTheFly([Values(0, 15, 30, 45, 75, 90, 135, 165, 180)] int angle)
    {
        const int fps = 60;
        (Vector3 fly, float drag) Drift(bool mend)
        {
            var line = Cast(fps, 0.9f, 4);
            var up = Vector3.ProjectOnPlane(line.Points[line.Count - 1] - line.Fly, Vector3.up).normalized; // 0 degrees: the current runs down the line to the angler
            var current = Quaternion.Euler(0, angle, 0) * up * 0.9f;
            Vector3 at = default;
            float drag = 0;
            int n = 0;
            for (int f = 0; f < 10 * fps; f++)
            {
                for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i], line.Flow[i]) = (0, -2, current);
                // Along the current (within some 30 degrees) a mend is refused with its reason: there it did not lessen the drag (296ce08c).
                if (f == 4 * fps && mend) Assert.That(line.Mend(-current, 1.5f) || angle is <= 15 or >= 165 && line.MendRefused == 1, $"mended, or refused along the current: {line.MendRefused}");
                line.Tick(1f / fps, (swing, _) => Tip(swing, 0), false, 0);
                if (f == 5 * fps) at = line.Fly;
                if (f > 5 * fps) { drag += new Vector2(line.FlySpeed.x - current.x, line.FlySpeed.z - current.z).magnitude; n++; }
            }
            return (at, drag / n);
        }
        var plain = Drift(false);
        var mended = Drift(true);
        float moved = Vector3.Distance(mended.fly, plain.fly);
        TestContext.WriteLine($"{angle} degrees: the fly {moved:0.00} m off the plain drift a second after; drag {plain.drag:0.00} plain, {mended.drag:0.00} mended");
        Assert.That(moved, Is.LessThan(0.2f), $"{angle} degrees: the mend moved the fly {moved:0.00} m");
        Assert.That(mended.drag, Is.LessThanOrEqualTo(plain.drag + 0.02f), $"{angle} degrees: drag {mended.drag:0.00} mended against {plain.drag:0.00}");
    }

    /// A part of the line lies on a stone (Water NaN there, as Angler gives it): a mend leaves those pieces where they lie, and the fly too;
    /// only the floating run between the leader and the stone is laid over (review: grounded pieces were moved up to 1.5 m and drew the fly).
    [Test]
    public void AMendLeavesWhatLiesOnAStone()
    {
        var line = Cast(60, 0.9f, 4);
        var up = Vector3.ProjectOnPlane(line.Points[line.Count - 1] - line.Fly, Vector3.up).normalized;
        var current = Quaternion.Euler(0, 90, 0) * up * 0.9f;
        int stone = line.Count / 2;
        for (int f = 0; f < 120; f++)
        {
            for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i], line.Flow[i]) = i >= stone ? (float.NaN, line.Points[i].y - 0.01f, Vector3.zero) : (0f, -2f, current);
            line.Tick(1 / 60f, (swing, _) => Tip(swing, 0), false, 0);
        }
        var was = line.Points.Take(line.Count).ToArray();
        bool did = line.Mend(-current, 1.5f);
        line.Tick(1 / 600f, (swing, _) => Tip(swing, 0), false, 0); // Points are what was drawn: one short step shows where the pieces now are
        TestContext.WriteLine($"mended {did}, refused {line.MendRefused}, stone from piece {stone} of {line.Count}");
        for (int i = stone; i < line.Count; i++) Assert.That(Vector3.Distance(line.Points[i], was[i]), Is.LessThan(0.02f), $"piece {i} on the stone");
        Assert.That(Vector3.Distance(line.Fly, was[0]), Is.LessThan(0.02f), "the fly");
        float most = Enumerable.Range(1, stone - 1).Max(i => Vector3.Distance(line.Points[i], was[i]));
        Assert.That(did, Is.True, $"mended: refused {line.MendRefused}");
        Assert.That(most, Is.GreaterThan(0.05f), "the floating run laid over");
    }

    /// The dry fly drifting without a mend, to the last digit: the mend was made anew around it, this must not move.
    [Test]
    public void TheDryFlyPathWithoutAMendIsUnchanged()
    {
        double sum = 0;
        foreach (float stroke in new[] { 1f, 0.7f })
        {
            var line = Cast(60, stroke, 4, (l, t) => { for (int i = 0; i < l.Count; i++) l.Flow[i] = new Vector3(0.6f, 0, -0.2f); });
            for (int i = 0; i < line.Count; i++) sum += line.Points[i].x * 1.7 + line.Points[i].y * 3.1 + line.Points[i].z * 0.7;
            sum += line.Length + line.Tension + line.Count;
        }
        // 779.93237481663539 until the strokes were made after real footage (2026-12-23) and each joint of the line turned 90 degrees at most (FlyLine.Bend, 2026-12-24).
        Assert.That(sum, Is.EqualTo(822.05214778287291).Within(1e-6), $"{sum:R}");
    }

    [Test]
    public void SoftTakesComeFromWaryFishInColdWaterOnASlowBait()
    {
        float bold = SoftTakes.Chance(0.2f, false, 13, Waters.Lake, 0.8f), wary = SoftTakes.Chance(1, false, 6, Waters.Lake, 0.1f), tarn = SoftTakes.Chance(0.6f, false, 13, Waters.Tarn, 0.4f), carp = SoftTakes.Chance(0.3f, true, 14, Waters.Lake, 0.2f);
        TestContext.WriteLine($"bold fish at noon on a quick lure {bold:0.00}, wary at dawn on a dead drift {wary:0.00}, the tarn {tarn:0.00}, a ground fish on a slow bait {carp:0.00}");
        Assert.That(bold, Is.LessThan(0.2f));
        Assert.That(wary, Is.EqualTo(0.8f), "capped: some still take hard");
        Assert.That(tarn, Is.GreaterThan(bold + 0.25f));
        Assert.That(carp, Is.GreaterThan(bold + 0.2f));
        float noon = SoftTakes.Chance(0.5f, false, 13, Waters.Stream, 0.2f), night = SoftTakes.Chance(0.5f, false, 23, Waters.Stream, 0.2f);
        Assert.That(night, Is.GreaterThan(noon), "cold water takes softly");
    }

    [Test]
    public void EachFishHasItsRetrieve()
    {
        Assert.That(Retrieve.Of(0.95f, 0, 0, 2), Is.EqualTo(Style.Steady));
        // A stop every 2.5 s, half of the time reeling, is stop and go from the fourth stop on and not steady in between.
        float starts = 0;
        for (int i = 0; i < 1200; i++)
        {
            starts = Retrieve.Starts(starts, i % 150 == 0, 1 / 60f);
            if (i >= 450) Assert.That(Retrieve.Of(0.5f, UnityEngine.Mathf.RoundToInt(starts), 0, 2), Is.EqualTo(Style.StopGo), $"{i / 60f:0.0} s");
        }
        Assert.That(Retrieve.Of(0.95f, 0, 0, 0.3f), Is.EqualTo(Style.SlowRoll));
        Assert.That(Retrieve.Of(0.5f, 3, 0, 1.5f), Is.EqualTo(Style.StopGo));
        Assert.That(Retrieve.Of(0.7f, 1, 3, 1.5f), Is.EqualTo(Style.Twitch));
        Assert.That(Retrieve.Of(0.05f, 0, 0, 1), Is.EqualTo(Style.None), "not worked at all");
        Assert.That(Retrieve.Liked("쏘가리", false), Is.EqualTo(Style.SlowRoll));
        Assert.That(Retrieve.Liked("무지개송어", false), Is.Not.EqualTo(Retrieve.Liked("무지개송어", true)), "the water's warmth changes it");
        Assert.That(Retrieve.Liking("산천어", false, Style.Twitch), Is.GreaterThan(Retrieve.Liking("산천어", false, Style.Steady)));
        Assert.That(Retrieve.Liking("산천어", false, Style.None), Is.EqualTo(1));
    }

    /// A fish following a lure worked the way it likes takes it sooner and more often than one worked the way it does not.
    [Test]
    public void ALikedRetrieveIsTakenSooner()
    {
        (int taken, float seconds) Follow(float liking)
        {
            int taken = 0; float total = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var c = new Chase(new Vector3(0, -1, -3), new Vector3(0, -1, 0), false, seed) { Liking = liking };
                float t = 0;
                for (; t < 20 && c.State is not (ChaseState.Taken or ChaseState.Gone); t += 1 / 60f)
                {
                    var bait = new Vector3(0, -1, t * 0.5f);
                    c.Tick(1 / 60f, bait, 0.5f, -3);
                }
                if (c.State == ChaseState.Taken) { taken++; total += t; }
            }
            return (taken, taken > 0 ? total / taken : 99);
        }
        var liked = Follow(1.8f); var disliked = Follow(0.7f);
        TestContext.WriteLine($"liked: {liked.taken} of 12 in {liked.seconds:0.0} s; disliked: {disliked.taken} of 12 in {disliked.seconds:0.0} s");
        Assert.That(liked.taken, Is.GreaterThanOrEqualTo(disliked.taken));
        Assert.That(liked.seconds, Is.LessThan(disliked.seconds));
    }

    [Test]
    public void TheMinnowForLowLightTheSpoonForBright()
    {
        Assert.That(Retrieve.LureLiking("무지개송어", true, 19.5, 0), Is.GreaterThan(Retrieve.LureLiking("무지개송어", false, 19.5, 0)), "a trout at dusk: the minnow");
        Assert.That(Retrieve.LureLiking("무지개송어", false, 13, 0), Is.GreaterThan(Retrieve.LureLiking("무지개송어", true, 13, 0)), "at noon: the spoon");
        Assert.That(Retrieve.LureLiking("무지개송어", true, 13, 0.8f), Is.GreaterThan(1), "under heavy cloud the minnow again");
        Assert.That(Retrieve.LureLiking("쏘가리", false, 19.5, 0), Is.GreaterThan(Retrieve.LureLiking("쏘가리", true, 19.5, 0)), "a fish of the bed: the spoon");
        Retrieve.Learnt.Clear();
        Retrieve.Took("무지개송어", Style.StopGo, true); Retrieve.Took("무지개송어", Style.StopGo, true); Retrieve.Took("무지개송어", Style.Steady);
        Assert.That(Retrieve.Note("무지개송어"), Is.EqualTo("나무 루어로 멈췄다 감기에 물었다 (2번)."));
        Retrieve.Learnt.Clear();
    }

    [Test]
    public void TheRiseTellsWhatIsEaten()
    {
        Rise How(string kind, float kg, double hour) => Rises.Of(Species.Of(kind), kg, hour);
        Assert.That(How("무지개송어", 0.3f, 19), Is.EqualTo(Rise.Sip));
        Assert.That(How("무지개송어", 1.4f, 19), Is.EqualTo(Rise.Roll));
        Assert.That(How("무지개송어", 1.4f, 13), Is.EqualTo(Rise.Splash));
        Assert.That(How("산천어", 0.15f, 12), Is.EqualTo(Rise.Sip));
        Assert.That(How("피라미", 0.06f, 12), Is.EqualTo(Rise.Pop));
        Assert.That(How("빙어", 0.015f, 7), Is.EqualTo(Rise.Pop));
        Assert.That(How("쏘가리", 0.8f, 19), Is.EqualTo(Rise.Splash));
        Assert.That(How("잉어", 3, 14), Is.EqualTo(Rise.Back));
        Assert.That(How(Species.Catfish, 1.5f, 22), Is.EqualTo(Rise.Swirl));
        Assert.That(How(Species.Taimen, 7, 20), Is.EqualTo(Rise.Slap));
    }

    [Test]
    public void ABranchSpoilsTheCast()
    {
        bool touched = false;
        var line = Cast(60, 1, 4, (l, t) => { if (!touched && t > 3.3f) { touched = true; l.Spoil(); } });
        Assert.That(line.Fly.z, Is.LessThan(7));
    }

    [Test]
    public void FlyCastIsTheSameAt30And120Fps([Values(0.6f, 0.8f, 1)] float stroke)
    {
        FlyLine slow = Cast(30, stroke, 4), fast = Cast(120, stroke, 4);
        Assert.That(Vector3.Distance(slow.Fly, fast.Fly), Is.LessThan(0.1f));
        Assert.That(slow.Length, Is.EqualTo(fast.Length).Within(0.05f));
    }

    [Test]
    public void ALoopTravelsAlongTheLine()
    {
        // In the last forward cast the fly trails behind while the front of the line, the loop, runs ahead of it and outwards.
        float widest = 0, first = 0, end = 0;
        Cast(60, 1, 4, (line, t) =>
        {
            if (t is < 3.4f or > 4) return;
            float front = Enumerable.Range(0, line.Count).Max(i => line.Points[i].z);
            widest = Mathf.Max(widest, front - line.Fly.z);
            if (first == 0) first = front;
            end = front;
        });
        TestContext.WriteLine($"fly trails by {widest} m, loop from {first} to {end} m");
        Assert.That(widest, Is.GreaterThan(3));
        Assert.That(end, Is.GreaterThan(first + 5));
    }

    [Test]
    public void FlyLineKeepsItsLength() => Cast(30, 0.7f, 6, (line, _) =>
    {
        for (int i = 1; i < line.Count; i++) Assert.That(Vector3.Distance(line.Points[i - 1], line.Points[i]), Is.LessThan(FlyLine.Piece * 1.1f));
        Assert.That(line.Fly.magnitude, Is.LessThan(30));
    });

    /// Reeled in as far as it goes the fly still touches the water at the feet, so Wet alone cannot tell a cast line (the wheel mends) from one in the hand (the wheel changes the fly).
    [Test]
    public void AFlyReeledInAtTheWaterStillTouchesIt()
    {
        var line = Cast(60, 1, 2);
        for (int f = 0; f < 60 * 20; f++)
        {
            for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i]) = (0, -2);
            line.Tick(1 / 60f, (swing, t) => Tip(swing, t), false, 1);
        }
        Assert.That(line.Length, Is.LessThan(FlyLine.Least + 0.8f), "short enough for the wheel to change the fly");
        Assert.That(line.Wet, "and yet on the water");
    }

    [Test]
    public void TheFlyDriftsAndTheHandBringsItBack()
    {
        var line = Cast(60, 1, 2);
        var lay = line.Fly;
        for (int f = 0; f < 120; f++)
        {
            for (int i = 0; i < line.Count; i++) (line.Water[i], line.Ground[i], line.Flow[i]) = (0, -2, Vector3.right * 0.4f);
            line.Tick(1 / 60f, Tip, false, 0);
        }
        Assert.That(line.Fly.x - lay.x, Is.InRange(0.5f, 0.9f));
        Assert.That(line.Wet);
        float length = line.Length;
        for (int f = 0; f < 60; f++) line.Tick(1 / 60f, Tip, false, 1);
        Assert.That(line.Length, Is.EqualTo(length - 1).Within(0.02f));
    }

    static Chase Follow(int fps, int seed, bool fly, Func<float, Vector3> bait, Func<float, float> moving, Func<Chase, float, bool> until, out float when)
    {
        var fish = new Chase(new Vector3(2, -1.5f, 2), bait(0), fly, seed);
        for (int f = 1; f < 40 * fps; f++)
        {
            when = f / (float)fps;
            fish.Tick(1f / fps, bait(when), moving(when), -5);
            if (until(fish, when)) return fish;
        }
        when = 99;
        return fish;
    }

    [Test]
    public void AFishRisesToAFreeFlyAndLeavesADraggedOne([Values(30, 120)] int fps)
    {
        for (int seed = 1; seed < 6; seed++)
        {
            Follow(fps, seed, true, t => Vector3.right * (0.3f * t), _ => 0, (c, _) => c.State == ChaseState.Taken, out float took);
            Assert.That(took, Is.InRange(1, 12));
            var shy = Follow(fps, seed, true, t => Vector3.right * (0.3f * t), _ => 0.5f, (c, _) => c.State is ChaseState.Taken or ChaseState.Gone, out _);
            Assert.That(shy.State, Is.EqualTo(ChaseState.Gone));
        }
    }

    [Test]
    public void APickyFishLooksAtTheFlyAndGoesDownAgain()
    {
        for (int seed = 1; seed < 6; seed++)
        {
            var fish = new Chase(new Vector3(2, -1.5f, 2), Vector3.zero, true, seed, picky: 1);
            float closest = 9;
            for (float t = 0; t < 20 && fish.State != ChaseState.Gone; t += 1 / 60f)
            {
                var fly = Vector3.right * (0.3f * t);
                fish.Tick(1 / 60f, fly, 0, -5);
                Assert.That(fish.State, Is.Not.EqualTo(ChaseState.Taken));
                closest = Mathf.Min(closest, (fish.At - fly).magnitude);
            }
            Assert.That(fish.State, Is.EqualTo(ChaseState.Gone));
            Assert.That(closest, Is.LessThan(0.15f)); // it came right up to it first
        }
    }

    [Test]
    public void AFollowerSheersOffWhereTheWaterGetsShallow()
    {
        // A lure drawn in towards the bank; the ground rises under it to the surface.
        var fish = new Chase(new Vector3(0, -1, -1), Vector3.zero, false, 3);
        float gone = 99;
        for (float t = 0; t < 12; t += 1 / 60f)
        {
            var lure = new Vector3(0, -0.1f, 0.5f * t);
            fish.Tick(1 / 60f, lure, 0.5f, -1.5f + 0.25f * t);
            if (fish.State == ChaseState.Taken) break;
            if (fish.State == ChaseState.Gone) { gone = t; break; }
        }
        Assert.That(fish.State, Is.EqualTo(ChaseState.Gone));
        Assert.That(gone, Is.InRange(4.5f, 6)); // where under 0.18 m is left
    }

    [Test]
    public void TheStrikeComesABreathAfterTheRise()
    {
        Chase Rise(float wait) { float since = 0; return Follow(60, 3, true, _ => Vector3.zero, _ => 0, (c, _) => c.State == ChaseState.Taken && (since += 1 / 60f) > wait, out _); }
        Assert.That(Rise(0).Strike(), Is.False);
        Assert.That(Rise(0.4f).Strike(), Is.True);
        Assert.That(Rise(2.5f).Strike(), Is.False);
    }

    [Test]
    public void APausedLureIsTakenAndADeadOneIsLeft([Values(30, 120)] int fps)
    {
        for (int seed = 1; seed < 6; seed++)
        {
            // Two seconds of reeling, one of rest.
            float Way(float t) => Mathf.Floor(t / 3) * 2 + Mathf.Min(t % 3, 2);
            Follow(fps, seed, false, t => new Vector3(0, -1, -Way(t) * 0.8f), t => t % 3 < 2 ? 0.8f : 0.05f, (c, _) => c.State == ChaseState.Taken, out float took);
            Assert.That(took, Is.LessThan(20));
            var dead = Follow(fps, seed, false, _ => Vector3.down, _ => 0, (c, _) => c.State is ChaseState.Taken or ChaseState.Gone, out _);
            Assert.That(dead.State, Is.EqualTo(ChaseState.Gone));
        }
    }

    static readonly Vector3 Rod = new(0, 2.5f, 0);

    static FishingSim Thrown(int fps, float sink)
    {
        var sim = new FishingSim(Rod, 0, 1, true) { Floor = -8 };
        sim.Cast(new Vector3(0, 9, 18));
        bool down = false;
        sim.Happened += e => { if (e == FishingEvent.Splash) down = sim.Spooling = true; };
        for (int f = 0; f < 6 * fps && !down; f++) sim.Tick(1f / fps, Rod, 0, 0);
        Assert.That(down);
        for (int f = 0; f < sink * fps; f++) sim.Tick(1f / fps, Rod, 0, 0);
        return sim;
    }

    [Test]
    public void TheLureSinksByCountAndRisesWhenReeled([Values(30, 120)] int fps)
    {
        float four = Thrown(fps, 4).FloatPosition.y;
        var sim = Thrown(fps, 8);
        float eight = sim.FloatPosition.y, far = sim.FloatPosition.z;
        TestContext.WriteLine($"{far} m out; 4 s {four}, 8 s {eight}");
        Assert.That(far, Is.GreaterThan(20));
        Assert.That(four, Is.InRange(-3, -1.5f));
        Assert.That(eight, Is.InRange(-5.5f, -3));
        for (int f = 0; f < 10 * fps; f++) sim.Tick(1f / fps, Rod, 0, 0.95f);
        Assert.That(sim.FloatPosition.y, Is.GreaterThan(eight + 0.4f));
        Assert.That(sim.FloatPosition.z, Is.LessThan(far - 6));
    }

    /// It swims down while it is drawn, no deeper than its lip takes it, and comes up again when it is left alone.
    [Test]
    public void TheMinnowDivesWhenReeledAndFloatsUp([Values(30, 120)] int fps)
    {
        var sim = new FishingSim(Rod, 0, 1, true, true) { Floor = -8 };
        sim.Cast(new Vector3(0, 9, 18));
        for (int f = 0; f < 8 * fps; f++) sim.Tick(1f / fps, Rod, 0, 0);
        Assert.That(sim.FloatPosition.y, Is.GreaterThan(-0.1f), "floats");
        for (int f = 0; f < 6 * fps; f++) sim.Tick(1f / fps, Rod, 0, 0.95f);
        float deep = sim.FloatPosition.y;
        for (int f = 0; f < 2 * fps; f++) sim.Tick(1f / fps, Rod, 0, 0);
        TestContext.WriteLine($"reeled {deep}, rested {sim.FloatPosition.y}");
        Assert.That(deep, Is.InRange(-2, -0.7f));
        Assert.That(sim.FloatPosition.y, Is.GreaterThan(deep + 0.15f));
    }

    [Test]
    public void AStuckLureBendsTheRodButNeverBreaksTheLine()
    {
        var sim = Thrown(60, 20);
        Assert.That(sim.FloatPosition.y, Is.EqualTo(-8).Within(0.05f));
        sim.Stuck = true;
        var at = sim.FloatPosition;
        for (int f = 0; f < 600; f++) sim.Tick(1 / 60f, Rod, 0, 0.95f);
        Assert.That(sim.Tension, Is.GreaterThan(6));
        Assert.That(sim.LineBroken, Is.False);
        Assert.That(Vector3.Distance(sim.FloatPosition, at), Is.LessThan(0.01f));
    }

    [Test]
    public void AFishHookedOnAFlyCanBeLanded([Values(30, 120)] int fps)
    {
        var sim = new FishingSim(Rod, 0, 2) { Bottom = 1 };
        Assert.That(sim.Hook(new Vector3(1, -0.3f, 9), 0.4f, 5));
        for (int f = 0; f < 120 * fps && sim.Fish == FishState.Hooked; f++)
        {
            sim.Tick(1f / fps, Rod, 0, sim.Tension < 6 ? 0.95f : 0);
            Assert.That(sim.FishPosition.y, Is.GreaterThan(-1.1f));
        }
        Assert.That(sim.Fish, Is.EqualTo(FishState.Landed));
    }

    /// The box's three flies match hatches exactly as they did when flies were numbers: the black one a midge hatch, the pale one a mayfly hatch,
    /// any out of a hatch; a fly tied at camp is judged by its shade and size.
    [Test]
    public void TheThreeFliesMatchAsBefore()
    {
        bool Before(int fly, Insect on) => on switch { Insect.Midge => fly == 1, Insect.Mayfly => fly == 2, _ => true }; // the old rule
        foreach (Insect on in System.Enum.GetValues(typeof(Insect)))
            for (int fly = -1; fly < 5; fly++)
            {
                Assert.That(Hatches.Matches(fly, on), Is.EqualTo(Before(fly, on)), $"fly {fly} in {on}");
                if (fly is >= 0 and < 3) Assert.That(Hatches.Matches(Hatches.Patterns[fly], on), Is.EqualTo(Before(fly, on)), $"dressed {fly} in {on}");
            }
        Assert.That(Hatches.Matches(new Dressing(0, 0.7f), Insect.Midge) && !Hatches.Matches(new Dressing(0, 1.3f), Insect.Midge), "a midge is small and dark");
        Assert.That(Hatches.Matches(new Dressing(1, 1.3f), Insect.Mayfly) && !Hatches.Matches(new Dressing(1, 0.7f), Insect.Mayfly), "a mayfly is large and pale");
        Assert.That(Hatches.Name(new Dressing(1, 0.7f)), Is.EqualTo("손수 맨 흰 작은 파리"));
        Assert.That(Hatches.Name(new Dressing(0.35f, 1)), Is.EqualTo("손수 맨 갈색 파리"));
    }

    /// The dry fly to the last digit: four strokes, the line laid on moving water and drifting with a mend, with fixed numbers. The nymph was added
    /// beside it; these numbers were taken from the code before it and must not move.
    [Test]
    public void TheDryFlyPathIsUnchanged()
    {
        double sum = 0;
        foreach (float stroke in new[] { 1f, 0.7f })
        {
            var line = Cast(60, stroke, 4, (l, t) =>
            {
                for (int i = 0; i < l.Count; i++) l.Flow[i] = new Vector3(0.6f, 0, -0.2f);
                if (Mathf.Abs(t - 5) < 1e-3f) l.Mend(Vector3.left, 1.5f);
            });
            for (int i = 0; i < line.Count; i++) sum += line.Points[i].x * 1.7 + line.Points[i].y * 3.1 + line.Points[i].z * 0.7;
            sum += line.Length + line.Tension + line.Count;
        }
        // 783.81730562448843 until the mend kept the line's length (it is made at t = 5 here); without a mend: TheDryFlyPathWithoutAMendIsUnchanged.
        // 784.54881304214655 with the mend laid over in one go; since it is laid only as far as the slack allows, this taut line is not mended
        // at all (the same number as TheDryFlyPathWithoutAMendIsUnchanged).
        // 779.93237481663539 until the strokes were made after real footage (2026-12-23) and each joint of the line turned 90 degrees at most
        // (FlyLine.Bend, 2026-12-24); since then the line lies slacker and is mended a little, so the two numbers differ.
        Assert.That(sum, Is.EqualTo(817.90932475684667).Within(1e-6), $"{sum:R}");
    }

    /// A nymph hangs some 60 cm down while the indicator rides the surface; held by a fish, the fly goes where the mouth goes and drags the indicator after it.
    [Test]
    public void TheNymphHangsUnderTheIndicator()
    {
        FlyLine nymph = null;
        Cast(60, 1, 4, (l, t) => { nymph = l; l.Sinks = 0.6f; for (int i = 0; i < l.Count; i++) l.Flow[i] = new Vector3(0.4f, 0, 0); });
        int k = nymph.Indicator;
        TestContext.WriteLine($"fly {nymph.Fly.y:0.00}, indicator piece {k} at {nymph.Points[k].y:0.00}");
        Assert.That(k, Is.InRange(2, 5));
        Assert.That(nymph.Fly.y, Is.InRange(-0.75f, -0.4f), "the nymph down in the water");
        Assert.That(nymph.Points[k].y, Is.InRange(-0.05f, 0.05f), "the indicator on the surface");
        var before = nymph.Points[k];
        var mouth = nymph.Fly + new Vector3(0, -0.3f, 0);
        for (int f = 0; f < 60; f++)
        {
            for (int i = 0; i < nymph.Count; i++) (nymph.Water[i], nymph.Ground[i]) = (0, -2);
            nymph.Mouth = mouth;
            nymph.Tick(1 / 60f, (s, t) => Tip(s, t), false, 0);
        }
        Assert.That(Vector3.Distance(nymph.Fly, mouth), Is.LessThan(0.01f), "the fish has it");
        Assert.That(nymph.Points[k].y, Is.LessThan(before.y - 0.02f), "and the indicator dips");
    }

    /// The narrow run the nymph was first tried in (TackleCheck.Nymph): a pocket 2.6 m across and 3.4 m long, 0.8 m deep in the middle, between
    /// shallow riffles, at 0.3 m/s. In the brook itself the dry fly's rule (from 1.2 to 2.4 m round it, out of water 0.3 m deep) found no place there;
    /// how often it does in this smoothed model is only written out. Along the drift line close by, a nymph anywhere in the deep middle is come to.
    [Test]
    public void ANymphInANarrowRunIsComeTo()
    {
        const float half = 1.3f, length = 1.7f, deep = 0.8f;
        float Bed(Vector3 p) => -Mathf.Max(0.12f * (1 - Mathf.Min(1, (p.x / half) * (p.x / half))), deep * (1 - Mathf.Min(1, (p.x / half) * (p.x / half))) * (1 - Mathf.Min(1, (p.z / length) * (p.z / length)))) + Mathf.Max(0, Mathf.Abs(p.x) - half) * 0.5f;
        var flow = new Vector3(0, 0, -0.3f);
        var rng = new System.Random(5);
        float R() => (float)rng.NextDouble();
        int nymph = 0, dry = 0, tries = 0;
        for (float x = -0.6f; x <= 0.61f; x += 0.1f)
            for (int k = 0; k < 10; k++, tries++)
            {
                var at = new Vector3(x, 0, -0.6f + k * 0.13f); // the nymph drifting through the deep middle
                var bait = new Vector3(x, Mathf.Max(Bed(at) + 0.05f, -0.6f), at.z);
                if (Approach.Nymph(bait, 0, flow, Bed, R) is { } from)
                {
                    nymph++;
                    Assert.That(Vector3.Distance(new Vector3(from.x, 0, from.z), new Vector3(bait.x, 0, bait.z)), Is.LessThan(0.9f), "close by");
                    Assert.That(from.y, Is.GreaterThan(Bed(from)) & Is.LessThan(0), "in the water, off the bed");
                }
                // The dry fly's rule, as Angler.Come has it.
                for (int i = 0; i < 16; i++)
                {
                    var p = bait + Quaternion.Euler(0, R() * 360, 0) * Vector3.forward * Mathf.Lerp(1.2f, 2.4f, R());
                    if (Bed(p) > -0.3f) continue;
                    dry++;
                    break;
                }
            }
        TestContext.WriteLine($"nymph {nymph}/{tries}, dry rule {dry}/{tries}");
        Assert.That(nymph, Is.EqualTo(tries), "a nymph anywhere in the run is come to");
    }

    /// The wire is one unbroken curve, and a bait drawn onto it keeps its length and lies on it from the hole to the point.
    [Test]
    public void BaitIsThreadedOnTheHook()
    {
        foreach (float size in new[] { 0.012f, 0.026f })
        {
            for (float s = 0; s < 1.6f * size; s += 0.0002f)
                Assert.That(Vector3.Distance(BaitLine.Wire(size, s).at + BaitLine.Wire(size, s).way * 0.0002f, BaitLine.Wire(size, s + 0.0002f).at), Is.LessThan(0.00002f), $"at {s}");
            foreach (float length in new[] { 0.019f, 0.036f, 0.068f })
                for (float part = 0; part <= 1; part += 0.25f)
                {
                    var line = new Vector3[BaitLine.Points];
                    float step = length / (BaitLine.Points - 1), drawn = BaitLine.Room(size, length) * part;
                    BaitLine.OnHook(line, size, length, drawn, Vector3.back, 1, 0.7f);
                    for (int k = 1; k < line.Length; k++) Assert.That(Vector3.Distance(line[k - 1], line[k]), Is.InRange(step * 0.6f, step * 1.05f), $"{size} {length} {part} {k}");
                    var point = BaitLine.Wire(size, 0).at;
                    if (drawn <= (1 - BaitLine.In) * length) Assert.That(line.Min(p => Vector3.Distance(p, point)), Is.LessThan(step), "the point is in the bait");
                }
        }
    }

    /// A grasshopper stays straight and as long as it is, and the wire goes through its neck wherever it has got to.
    [Test]
    public void AGrasshopperIsPiercedNotBent()
    {
        const float size = 0.026f, length = 0.038f;
        var line = new Vector3[BaitLine.Points];
        for (float part = 0; part <= 1; part += 0.25f)
        {
            float s = BaitLine.Seat(size) * part;
            BaitLine.Skewer(line, size, length, s);
            Assert.That(Vector3.Distance(line[0], line[^1]), Is.EqualTo(length).Within(1e-5f));
            Assert.That(Vector3.Distance(Vector3.Lerp(line[0], line[^1], BaitLine.Collar), BaitLine.Wire(size, s).at), Is.LessThan(1e-5f));
            Assert.That(Mathf.Abs(Vector3.Dot((line[^1] - line[0]).normalized, BaitLine.Wire(size, s).way)), Is.LessThan(1e-4f));
        }
        Assert.That((line[^1] - line[0]).normalized.z, Is.GreaterThan(0.99f), "its head to the eye of the hook, its tail hanging");
    }

    /// The landing net reaches the water from a flat shore and from a rock or bank up to 0.8 m over it (the angler bends); not from higher.
    [Test]
    public void TheNetReachesFromARockOrBank([Values(0f, 0.3f, 0.6f, 0.8f, 1.2f)] float above)
    {
        var grip = new Vector3(0, above + 1.65f - 0.32f, 0); // the hand under an eye at standing height on ground `above` the water
        var hoop = NetReach.Hoop(grip, 0.015f, Vector3.forward, 1.699f, out float bend); // the pole of make_tackle.py, grip to hoop
        if (above > 1) { Assert.That(hoop, Is.Null, "too high: no offer"); return; }
        Assert.That(hoop, Is.Not.Null, $"{above} m over the water");
        Assert.That(hoop.Value.z, Is.GreaterThan(0.35f), "out from the feet");
        Assert.That(bend, Is.InRange(0, 0.55f));
        TestContext.WriteLine($"{above} m: hoop {hoop.Value.z:0.00} m out, bent {bend:0.00} m");
    }

    /// Standing in the lake the hand takes the pole further down, so that the hoop, bent 35 degrees to it, still lies on the water and not on its edge.
    [Test]
    public void TheHoopLiesOnTheWaterForOneWhoStandsInIt([Values(0.2f, 0.5f, 0.9f)] float deep)
    {
        var grip = Vector3.up * (1.65f - deep + NetReach.Hand.y);
        var hoop = NetReach.Hoop(grip, 0.015f, Vector3.forward, 1.699f, out float bend);
        Assert.That(hoop, Is.Not.Null, $"{deep} m deep");
        Assert.That(hoop.Value.z, Is.GreaterThan(0.6f), "out from the body");
        Assert.That(Mathf.Atan2(grip.y - bend - 0.015f, hoop.Value.z) * Mathf.Rad2Deg, Is.GreaterThan(24), "the slope of the pole");
    }

    /// No cast ends with a rig that can never be wound in: what neither flies nor swims for two seconds has come down. The top of a flight is no rest.
    [Test]
    public void ARigThatHangsStillHasComeDown()
    {
        float held = 0, flown = 0;
        for (int i = 0; i < 180; i++) held = Snag.Still(held, 0, 1 / 60f);
        for (int i = 0; i < 180; i++) flown = Snag.Still(flown, Mathf.Abs(9.8f * (i - 90) / 60f) / 60f, 1 / 60f);
        Assert.That(held, Is.GreaterThan(2));
        Assert.That(flown, Is.LessThan(0.1f));
    }
}
