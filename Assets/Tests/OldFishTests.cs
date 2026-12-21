using System.Linq;
using NUnit.Framework;

/// The old fish's rule (Wise) with the spate, the return after release and the clues: outside them it is the rule it was.
public class OldFishTests
{
    static bool Before(double clock, double away) => clock >= away && Rises.Hatch(clock); // Wise.About as it stood

    [Test]
    public void WithoutASpateItFeedsWhenItAlwaysDid()
    {
        var r = new System.Random(2);
        for (int i = 0; i < 20000; i++)
        {
            double clock = r.NextDouble() * 24 * 40, away = r.NextDouble() < 0.5 ? 0 : clock + (r.NextDouble() - 0.5) * 60;
            float spate = (float)r.NextDouble() * (Wise.Spate - 0.001f);
            Assert.AreEqual(Before(clock, away), Wise.About(clock, away, spate), $"{clock:0.0} h, away till {away:0.0}, spate {spate:0.00}");
            Assert.AreEqual(Before(clock, away), Wise.About(clock, away), "still water");
        }
    }

    [Test]
    public void ASpateFeedsItAtAnyHourButNotWhenItWasPutDown()
    {
        Assert.IsTrue(Wise.About(24 * 5 + 13, 0, 0.5f), "noon in brown water");
        Assert.IsFalse(Wise.About(24 * 5 + 13, 0, 0.2f), "noon, the brook barely up");
        Assert.IsFalse(Wise.About(24 * 5 + 13, 24 * 5 + 13.5, 0.9f), "frightened half an hour ago");
        // The weather brings such days now and then: the old masu's second chance is real, and not every day.
        var noons = Enumerable.Range(2, 40).Select(d => d * 24 + 13.0).ToList();
        int spates = noons.Count(n => Spate.At(n) >= Wise.Spate);
        Assert.Greater(spates, 1, "no spate at noon in forty days");
        Assert.Less(spates, noons.Count / 2, "the brook up more often than not");
    }

    [Test]
    public void LetGoItComesBackAfterAMonthAndHeavier()
    {
        Assert.IsTrue(Wise.Home(100, -1), "never let go");
        Assert.IsFalse(Wise.Home(100 + 24, 100), "the day after");
        Assert.IsFalse(Wise.Home(100 + Wise.Back * 24 - 1, 100), "an hour short");
        Assert.IsTrue(Wise.Home(100 + Wise.Back * 24, 100), "back");
        Assert.Greater(Wise.Grows, 1);
        Assert.Less(Wise.Grows, 1.3f, "a little heavier, not another fish");
    }

    [Test]
    public void EachClueIsItsOwnBit()
    {
        var all = System.Enum.GetValues(typeof(Wise.Clue)).Cast<int>().ToArray();
        foreach (int a in all) foreach (int b in all) if (a != b) Assert.AreEqual(0, a & b);
    }
}
