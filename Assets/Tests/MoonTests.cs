using System.Linq;
using NUnit.Framework;

/// The moon's phase and what it does to fish: exactly nothing at the half moon, and nothing by day.
public class MoonTests
{
    static (string, float, float) Choose(Spot spot, int seed)
    {
        var dice = new System.Random(seed);
        var who = Species.Choose(spot, () => (float)dice.NextDouble(), _ => false, out float kg, out float strength);
        return (who?.name, kg, strength);
    }

    static readonly Waters[] AllWaters = { Waters.Lake, Waters.Lake | Waters.Bay, Waters.Pond, Waters.Fall, Waters.Stream, Waters.Tarn, Waters.Lake | Waters.Rocks, Waters.Lake | Waters.Island, Waters.Middle };

    /// The same bite with no moon to read (clock 0) and at `clock`, for every water, depth, bait and the given hour.
    static int Same(double clock, int seed)
    {
        var r = new System.Random(seed);
        int n = 0;
        foreach (var waters in AllWaters)
            for (int i = 0; i < 300; i++)
            {
                var spot = new Spot { waters = waters, depth = (float)r.NextDouble() * 8, hour = (float)(clock % 24), rain = r.NextDouble() < 0.3 ? 1 : 0, weeds = (float)r.NextDouble(), timber = (float)r.NextDouble(), offer = (Offer)r.Next(8), clock = clock };
                if (Spawn.Now(clock) != Spawn.Phase.None) return n; // the spawn has its own test
                var none = spot; none.clock = 0;
                int dice = r.Next();
                Assert.AreEqual(Choose(none, dice), Choose(spot, dice), $"{clock:0.00} h, lit {Moon.Lit(clock):0.000}, {waters} {spot.depth:0.0} m {spot.offer}");
                n++;
            }
        return n;
    }

    [Test]
    public void TheFirstNightIsAHalfMoonAndTheMonthTurns()
    {
        Assert.AreEqual(0.5f, Moon.Lit(20), 1e-5f, "eight on the first evening");
        Assert.AreEqual(1, Moonlit.Bite(Moon.Lit(24 + 2)), "the whole first night as before");
        var lits = Enumerable.Range(0, 60).Select(d => Moon.Lit(d * 24 + 22)).ToArray();
        Assert.Less(lits.Min(), 0.02f); Assert.Greater(lits.Max(), 0.98f);
        Assert.AreEqual("그믐", Moon.Named(Enumerable.Range(0, 40).Select(d => d * 24 + 20.0).First(c => Moon.Lit(c) < 0.06f)));
        Assert.AreEqual(1, Moon.Light(0.5f), 1e-6f);
        foreach (float lit in new[] { 0.45f, 0.5f, 0.55f }) { Assert.AreEqual(1, Moonlit.Bite(lit), $"{lit}"); Assert.AreEqual(1, Moonlit.Wary(lit, true)); }
        Assert.AreEqual(1, Moonlit.Wary(1, false), "by day");
        Assert.AreEqual(1 + Moonlit.Dark * 0.5f, Moonlit.Bite(0), 1e-6f); Assert.AreEqual(1 - Moonlit.Dark * 0.5f, Moonlit.Bite(1), 1e-6f);
    }

    [Test]
    public void AtTheHalfMoonEveryBiteIsAsBefore()
    {
        int n = 0, nights = 0;
        // Every night hour, in two months, while the moon is within Calm of half.
        for (int day = 0; day < 60; day++)
            for (float hour = 20.75f; hour < 28.5f; hour += 0.5f)
            {
                double clock = day * 24 + hour;
                if (System.Math.Abs(Moon.Lit(clock) - 0.5f) > Moon.Calm) continue;
                if (hour == 20.75f) nights++;
                n += Same(clock, day * 100 + (int)(hour * 4));
            }
        Assert.GreaterOrEqual(nights, 4, "a night or so at each of four half moons");
        Assert.Greater(n, 1000);
    }

    [Test]
    public void ByDayTheMoonChangesNoBite()
    {
        int n = 0;
        for (int day = 1; day < 40; day += 3)
            for (float hour = 4.5f; hour < 20.5f; hour += 1.25f)
                n += Same(day * 24 + hour, day * 100 + (int)hour);
        Assert.Greater(n, 10000);
    }

    [Test]
    public void AFullMoonShowsAShallowFishFaintlyAndALampBetter()
    {
        var eye = new UnityEngine.Vector3(3, 1.7f, 0); var fish = new UnityEngine.Vector3(0, -0.4f, 0); var none = UnityEngine.Vector3.zero; var high = new UnityEngine.Vector3(0, 1, 0);
        float dark = Wary.Sight(eye, fish, 0, none, 1, 0, false), full = Wary.Sight(eye, fish, 0, none, 1, 0, false, 0, 0.1f * Moon.Light(1)), lamp = Wary.Sight(eye, fish, 0, none, 1, 0, false, 1);
        Assert.Greater(full, dark * 1.5f, $"dark {dark:0.000}, full moon {full:0.000}");
        Assert.Greater(lamp, full, "a lamp shows more");
        Assert.AreEqual(Wary.Sight(eye, fish, 0, high, 1, 0, false), Wary.Sight(eye, fish, 0, high, 1, 0, false, 0, 0.2f), 1e-6f, "by day the moon adds nothing");
    }

    [Test]
    public void CatfishFeedOnDarkNightsAndShunTheFull()
    {
        double dark = Enumerable.Range(1, 40).Select(d => d * 24 + 23.0).First(c => Moon.Lit(c) < 0.05f);
        double full = Enumerable.Range(1, 40).Select(d => d * 24 + 23.0).First(c => Moon.Lit(c) > 0.95f);
        int Count(double clock) { var s = new Spot { waters = Waters.Lake | Waters.Bay, depth = 2, hour = 23, offer = Offer.Worm, clock = clock }; var dice = new System.Random(5); return Enumerable.Range(0, 20000).Count(i => Species.Choose(s, () => (float)dice.NextDouble(), _ => false, out float kg, out float pull)?.name == Species.Catfish); }
        int none = Count(0), a = Count(dark), b = Count(full);
        Assert.Greater(a, none * 1.15f, $"half {none}, dark {a}");
        Assert.Less(b, none * 0.85f, $"half {none}, full {b}");
    }
}
