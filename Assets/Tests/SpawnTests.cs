using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class SpawnTests
{
    static readonly Waters[] AllWaters = { Waters.Lake, Waters.Lake | Waters.Bay, Waters.Pond, Waters.Fall, Waters.Stream, Waters.Tarn, Waters.Lake | Waters.Rocks, Waters.Lake | Waters.Island };

    /// The same choice with the same dice, once as before the spawn existed (clock 0) and once at `clock`.
    static (Species, float, float) Choose(Spot spot, int seed)
    {
        var dice = new System.Random(seed);
        var who = Species.Choose(spot, () => (float)dice.NextDouble(), _ => false, out float kg, out float strength);
        return (who, kg, strength);
    }

    static IEnumerable<Spot> Spots(System.Random r)
    {
        foreach (var waters in AllWaters)
            for (int i = 0; i < 60; i++)
                yield return new Spot { waters = waters, depth = (float)r.NextDouble() * 6, hour = (float)r.NextDouble() * 24, rain = r.NextDouble() < 0.3 ? 1 : 0, weeds = (float)r.NextDouble(), timber = (float)r.NextDouble(), offer = (Offer)r.Next(7) };
    }

    [Test]
    public void OutsideTheSpawnEveryBiteIsAsBefore()
    {
        var r = new System.Random(3);
        int checkedTimes = 0;
        for (double clock = 30; clock < 24 * 60; clock += 7.3)
        {
            if (Spawn.Now(clock) != Spawn.Phase.None) continue;
            if (Moonlit.Night((float)(clock % 24)) && Moonlit.Bite(Moon.Lit(clock)) != 1) continue; // the moon's nights have their own test
            checkedTimes++;
            foreach (var spot in Spots(r).Take(40))
            {
                var at = spot; at.clock = clock; at.hour = (float)(clock % 24);
                var before = at; before.clock = 0;
                int seed = r.Next();
                Assert.AreEqual(Choose(before, seed), Choose(at, seed), $"clock {clock:0.0}, {at.waters} {at.depth:0.0} m");
            }
        }
        Assert.Greater(checkedTimes, 100);
    }

    [Test]
    public void SpawningCruciansTakeNothingAndNothingElseChanges()
    {
        var r = new System.Random(4);
        var mornings = Enumerable.Range(2, 60).Select(d => d * 24.0 + 7).Where(c => Spawn.Now(c) == Spawn.Phase.Spawning).ToList();
        Assert.IsNotEmpty(mornings, "no spawn in sixty days");
        int crucians = 0;
        foreach (var clock in mornings)
            for (int i = 0; i < 4000; i++)
            {
                var spot = new Spot { waters = r.Next(2) == 0 ? Waters.Lake : Waters.Lake | Waters.Bay, depth = 0.9f + (float)r.NextDouble() * 0.7f, hour = 7, weeds = (float)r.NextDouble(), clock = clock, offer = Offer.Worm };
                var before = spot; before.clock = 0;
                int seed = r.Next();
                var (was, _, _) = Choose(before, seed);
                var now = Choose(spot, seed);
                Assert.AreNotEqual(Spawn.Kind, now.Item1?.name);
                if (was?.name == Spawn.Kind) crucians++;
                else Assert.AreEqual(Choose(before, seed), now); // the crucian's die is still thrown, so the rest fall as they would
            }
        Assert.Greater(crucians, 100, "the test spot should hold crucians at all");
    }

    [Test]
    public void SpentCruciansFeedHarder()
    {
        double hungry = Enumerable.Range(2, 60).Select(d => d * 24.0 + 17).First(c => Spawn.Now(c) == Spawn.Phase.Hungry);
        var spot = new Spot { waters = Waters.Lake, depth = 1.2f, hour = 17, weeds = 0.8f, offer = Offer.Worm };
        int Count(double clock) { var s = spot; s.clock = clock; var dice = new System.Random(9); return Enumerable.Range(0, 20000).Count(i => Species.Choose(s, () => (float)dice.NextDouble(), x => false, out float kg, out float pull)?.name == Spawn.Kind); }
        int usual = Count(0), after = Count(hungry);
        Assert.Greater(after, usual * 1.4f, $"{usual} usually, {after} after the spawn");
    }

    [Test]
    public void TheSpawnFollowsAWarmRainAndNotTooOften()
    {
        var days = Enumerable.Range(1, 120).Where(d => Spawn.Last(d + 1) == d).ToList();
        Assert.Greater(days.Count, 3);
        Assert.Greater(days[0], 2, "the first day's rain is not the warm one");
        foreach (int d in days) Assert.IsTrue(Spawn.WarmRain(d - 1), $"day {d}");
        for (int i = 1; i < days.Count; i++) Assert.GreaterOrEqual(days[i] - days[i - 1], 6);
        Assert.Less(days[0], 30, $"the first spawn on day {days[0]}");
        Assert.IsTrue(Spawn.Tomorrow((days[0] - 1) * 24.0 + 20));
    }
}
