using NUnit.Framework;
using UnityEngine;

public class WaryTests
{
    [Test]
    public void WeatherHidesTheAnglerAndColdSlowsTheFish()
    {
        Assert.That(Wary.Ripple(0, 0), Is.Zero, "a glassy lake shows everything");
        Assert.That(Wary.Ripple(6, 0), Is.EqualTo(1), "a fresh breeze breaks it");
        Assert.That(Wary.Ripple(1, 1), Is.GreaterThan(Wary.Ripple(1, 0)), "so does rain");
        Assert.That(Wary.Unseen(0, 0), Is.EqualTo(1));
        Assert.That(Wary.Unseen(1, 0), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(Wary.Unseen(0, 1), Is.LessThan(Wary.Unseen(1, 0)), "brown water hides more than a ripple");
        Assert.That(Wary.Cold(6.5f, 0), Is.EqualTo(1).Within(1e-4f), "dawn after a clear night");
        Assert.That(Wary.Cold(6.5f, 1), Is.Zero, "cloud kept the warmth in");
        Assert.That(Wary.Cold(12, 0), Is.Zero, "the sun has warmed it");
        Assert.That(Wary.Cold(2, 0), Is.Zero, "the night itself is another thing");
    }

    [Test]
    public void FishRememberAPlaceTheRestOfTheDayThenForget()
    {
        Memory.All = new();
        var pool = new Vector3(10, 0, 10);
        Memory.Add(pool, 24 + 9, 1); // hooked and let go at nine in the morning of the second day
        Assert.That(Memory.Wariness(pool, 24 + 8), Is.Zero, "not before it happened");
        Assert.That(Memory.Wariness(pool, 24 + 21), Is.EqualTo(1).Within(0.01f), "the rest of that day");
        Assert.That(Memory.Wariness(pool + new Vector3(40, 0, 0), 24 + 10), Is.Zero, "another place is fresh");
        float nextMorning = Memory.Wariness(pool, 48 + 8), dayAfter = Memory.Wariness(pool, 72 + 8);
        Assert.That(nextMorning, Is.InRange(0.4f, 0.9f), "forgetting slowly");
        Assert.That(dayAfter, Is.LessThan(nextMorning * 0.5f));
        Memory.Add(pool, 24 + 9.5, 0.45f);
        Assert.That(Memory.Wariness(pool, 24 + 10), Is.EqualTo(1), "it adds up, but never past 1");
        Memory.All = new();
    }

    [Test]
    public void ABigFishIsCarefulByDayAndBoldAtDusk()
    {
        var trout = Species.Of("무지개송어");
        float big = Wary.Bigness(trout, 2.2f), small = Wary.Bigness(trout, 0.2f);
        Assert.That(big, Is.GreaterThan(0.8f));
        Assert.That(small, Is.LessThan(0.1f));
        Assert.That(Wary.BigShy(big, 1), Is.GreaterThan(Wary.BigShy(small, 1) + 0.5f), "under a high sun it notices a walker sooner");
        Assert.That(Wary.BigTakes(big, 1), Is.LessThan(0.6f));
        Assert.That(Wary.BigTakes(big, 0), Is.GreaterThan(1.2f), "at dusk the big one is the boldest");
        Assert.That(Wary.BigTakes(small, 1), Is.EqualTo(1).Within(0.05f), "a small one hardly changes");
        Assert.That(Wary.BigDeeper(big, 1), Is.GreaterThan(Wary.BigDeeper(big, 0)));
        Assert.That(Wary.BigStrays(big, 1), Is.LessThan(0.5f), "it keeps to its lie");
    }

    [Test]
    public void ByNightOnlyLamplightShowsAFish()
    {
        var eye = new Vector3(3, 1.7f, 0);
        var fish = new Vector3(0, -0.5f, 0);
        float dark = Wary.Sight(eye, fish, 0, Vector3.zero, 1, 0, false), lit = Wary.Sight(eye, fish, 0, Vector3.zero, 1, 0, false, 1);
        Assert.That(dark, Is.LessThan(0.25f));
        Assert.That(lit, Is.GreaterThan(0.6f));
        Assert.That(Wary.Sight(eye, fish, 0, Vector3.zero, 1, 0, false, 0.3f), Is.InRange(dark, lit));
    }

    [Test]
    public void AFishIsSeenWithTheSunBehindAndLostInItsGlare()
    {
        var sun = new Vector3(1, 0.5f, 0).normalized; // low, to +x
        var fish = new Vector3(0, -0.6f, 0);
        float Seen(Vector3 eye, Vector3 sunward, float share = 1, float rough = 0, bool dark = false) => Wary.Sight(eye, fish, 0, sunward, share, rough, dark);
        Vector3 intoSun = new(-4, 1.8f, 0), sunBehind = new(4, 1.8f, 0);
        Assert.That(Seen(sunBehind, sun), Is.GreaterThan(0.75f));
        Assert.That(Seen(intoSun, sun), Is.LessThan(0.45f));
        Assert.That(Seen(intoSun, sun, dark: true), Is.GreaterThan(Seen(intoSun, sun))); // a dark bank mirrored over it
        Assert.That(Seen(intoSun, sun, 0.1f), Is.GreaterThan(Seen(intoSun, sun))); // cloud takes the glare away
        Assert.That(Seen(sunBehind, sun, rough: 0.7f), Is.LessThan(Seen(sunBehind, sun) - 0.05f)); // wind on the water
        Assert.That(Seen(new Vector3(9, 1.8f, 0), sun), Is.LessThan(Seen(sunBehind, sun))); // far off, the surface is a mirror
        Assert.That(Seen(sunBehind, Vector3.zero), Is.LessThan(0.3f)); // night
        Assert.That(Wary.Sight(sunBehind, new Vector3(0, -2.5f, 0), 0, sun, 1, 0, false), Is.LessThan(Seen(sunBehind, sun))); // deeper
    }

    const float Plain = 0.2f;

    /// Seconds until it bolts, and 99 for never.
    static float Bolts(float away, float pace, float shy) { float rate = Wary.Steps(away, pace, shy); return rate > 0.01f ? 1 / rate : 99; }

    [Test]
    public void SoftStepsComeNearerThanFastOnes()
    {
        Assert.That(Bolts(6, 0, 1), Is.EqualTo(99), "who stands still is a tree");
        Assert.That(Bolts(6, 0.8f, Plain), Is.EqualTo(99), "creeping");
        Assert.That(Bolts(3.5f, 2.4f, Plain), Is.LessThan(3), "walking up to the edge");
        Assert.That(Bolts(8, 6.2f, Plain), Is.LessThan(3), "running");
        Assert.That(Bolts(5.5f, 2.4f, 1), Is.LessThan(Bolts(5.5f, 2.4f, Plain)), "a char before a carp");
    }

    [Test]
    public void ABaitBeyondItDoesNotFrighten()
    {
        Assert.That(Wary.Splash(1, 15, Plain), Is.EqualTo(1), "a hard float on its head");
        Assert.That(Wary.Splash(4.5f, 15, Plain), Is.LessThan(Wary.Uneasy), "the same a few metres further");
        Assert.That(Wary.Splash(1.2f, FishingSim.Flick + 2, Plain), Is.LessThan(1), "a flicked one");
    }

    [Test]
    public void AFrightenedFishDoesNotCome()
    {
        Assert.That(Wary.Comes(1, 2.5f, 0.6f), Is.Zero);
        Assert.That(Wary.Comes(0, 2, 0), Is.Zero, "nor one that does not eat such a thing");
        Assert.That(Wary.Takes(1, 1, 0), Is.InRange(0.4f, 0.8f), "some turn away");
        Assert.That(Wary.Takes(1, 2, 0), Is.GreaterThan(Wary.Takes(1, 0.5f, 0)), "fewer when they feed");
    }

    [Test]
    public void EachKindHasItsWay()
    {
        var lake = Waters.Lake;
        Assert.That(Wary.HabitOf(Species.Of("붕어"), lake), Is.EqualTo(Habit.Nose));
        Assert.That(Wary.HabitOf(Species.Of("쏘가리"), lake | Waters.Rocks), Is.EqualTo(Habit.Still));
        Assert.That(Wary.HabitOf(Species.Of("잉어"), lake | Waters.Bay), Is.EqualTo(Habit.Cruise));
        Assert.That(Wary.HabitOf(Species.Of("산천어"), Waters.Stream), Is.EqualTo(Habit.Current));
        Assert.That(Wary.Suits(Habit.Nose, lake, 0, 1, 1, 1), Is.False, "no crucian without weed");
        Assert.That(Wary.Suits(Habit.Cruise, lake, 0, 0, 0, 0), Is.False, "nobody over bare ground");
        for (float r = 0; r < 1; r += 0.05f)
        {
            Assert.That(Wary.Together(Habit.Nose, r), Is.InRange(2, 4));
            Assert.That(Wary.Together(Habit.Still, r), Is.EqualTo(1));
        }
    }

    [Test]
    public void AFlyComesDownTheLaneOrNotAtAll()
    {
        var up = Vector3.forward;
        Assert.That(Wary.InLane(new Vector3(0.3f, 0.5f, 2), up), "just upstream");
        Assert.That(Wary.InLane(new Vector3(1.4f, 0.5f, 1), up), Is.False, "too far aside");
        Assert.That(Wary.InLane(new Vector3(0, 0.5f, -1), up), Is.False, "already past");
        Assert.That(Wary.Line(0.1f, 1), Is.EqualTo(1), "the line on a trout's back");
        Assert.That(Wary.Line(1, 1), Is.Zero, "a metre off");
    }

    [Test]
    public void EachKindHasItsOwnMindAboutALure()
    {
        var lake = Waters.Lake;
        Lured To(string kind, float away) { var s = Species.Of(kind); return Wary.ToLure(Wary.HabitOf(s, lake), s.Taste(Offer.Lure), away); }
        Assert.That(To("쏘가리", 1), Is.EqualTo(Lured.Darts));
        Assert.That(To("쏘가리", 2.5f), Is.EqualTo(Lured.Ignores));
        Assert.That(To("잉어", 1), Is.EqualTo(Lured.Flees));
        Assert.That(To("잉어", 3), Is.EqualTo(Lured.Ignores));
        Assert.That(To("무지개송어", 2.5f), Is.EqualTo(Lured.Follows));
    }

    [Test]
    public void ABoldOneIsThereBeforeOneKnows()
    {
        float Takes(bool bold)
        {
            var c = new Chase(new Vector3(1.4f, -0.5f, 0), Vector3.zero, false, 2, bold);
            for (float t = 0; t < 20; t += 1 / 60f) { c.Tick(1 / 60f, Vector3.forward * (0.8f * t), 0.8f, -3); if (c.State == ChaseState.Taken) return t; }
            return 99;
        }
        Assert.That(Takes(true), Is.LessThan(1.5f));
        Assert.That(Takes(false), Is.GreaterThan(Takes(true)));
    }

    [Test]
    public void CrucianAndCarpKeepToCoverButNotOnly()
    {
        float Share(string name, Waters waters, float depth, float hour, float weeds, float timber)
        {
            var dice = new System.Random(3);
            int came = 0;
            for (int i = 0; i < 4000; i++) if (Species.Choose(new Spot { waters = waters, depth = depth, hour = hour, weeds = weeds, timber = timber }, () => (float)dice.NextDouble(), _ => false, out _, out _)?.name == name) came++;
            return came / 4000f;
        }
        float open = Share("붕어", Waters.Lake, 1.2f, 6, 0, 0), thick = Share("붕어", Waters.Lake, 1.2f, 6, 1, 0);
        Assert.That(open, Is.GreaterThan(0.3f)); Assert.That(thick, Is.GreaterThan(1.6f * open));
        open = Share("잉어", Waters.Lake | Waters.Bay, 2.5f, 16, 0, 0); thick = Share("잉어", Waters.Lake | Waters.Bay, 2.5f, 16, 0, 1);
        Assert.That(open, Is.GreaterThan(0.2f)); Assert.That(thick, Is.GreaterThan(1.6f * open));
    }
}
