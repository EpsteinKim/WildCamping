using NUnit.Framework;
using UnityEngine;

/// What the weather leaves at the camp (Showers), and wood that got wet.
public class ShowersTests
{
    const double Dry = 30, Rains = 36.9, Over = 41.1; // the second day's rain, which every journey has

    [Test]
    public void WormsLieThereOnTheMorningAfterRainOnly()
    {
        Assert.That(Showers.Worms(48 + 6), "the morning after");
        Assert.That(Showers.Worms(Dry), Is.False, "the morning before");
        Assert.That(Showers.Worms(Over + 1), Is.False, "the evening of the rain");
        Assert.That(Showers.Worms(48 + 11), Is.False, "noon");
    }

    [Test]
    public void RainWetsOpenWoodAndTheNextDayDriesIt()
    {
        Assert.That(Showers.Soak(0, Dry, Over, false), Is.Zero, "under the cover");
        float wet = Showers.Soak(0, Dry, Over, true);
        Assert.That(wet, Is.GreaterThan(0.8f));
        float inSteps = 0;
        for (double h = Dry; h < Over; h += 0.03) inSteps = Showers.Soak(inSteps, h, System.Math.Min(h + 0.03, Over), true);
        Assert.That(inSteps, Is.EqualTo(wet).Within(0.05f), "slept through or sat out");
        for (int day = 2; day < 40; day++) // a dry day
            if (!Weather.Of(day).Comes && !Weather.Of(day - 1).Comes) { Assert.That(Showers.Soak(1, day * 24 + 8, day * 24 + 19, true), Is.Zero); break; }
    }

    [Test]
    public void TheGustComesOnceAheadOfTheFirstRainAndThePotFillsPartly()
    {
        Assert.That(Showers.Gust(Dry, Over), Is.EqualTo(Rains - 0.6).Within(0.01));
        Assert.That(Showers.Gust(Rains, Over), Is.Null);
        Assert.That(Showers.Gust(18, Dry), Is.Null, "the first evening is still");
        Assert.That(Showers.Caught(Dry, Over), Is.InRange(0.15f, 0.65f));
        Assert.That(Showers.Caught(Over, Over + 8), Is.LessThan(0.01f));
    }

    static FireSim Fire(float wet, bool twigs, float seconds)
    {
        var fire = new FireSim();
        for (int i = 0; i < 3; i++) { fire.Add(); fire.Logs[i].Wet = wet; }
        if (!twigs) fire.Restore(new FireSim.State { logs = fire.Keep().logs });
        fire.Light();
        fire.Tick(seconds);
        return fire;
    }

    [Test]
    public void WetWoodCatchesSlowlyButAlwaysDoes()
    {
        Assert.That(Fire(1, true, 15).Logs[0].Caught, Is.LessThan(0.7f * Fire(0, true, 15).Logs[0].Caught));
        foreach (bool twigs in new[] { true, false })
        {
            var fire = Fire(1, twigs, 120);
            Assert.That(fire.Lit, $"twigs {twigs}");
            Assert.That(fire.Logs[0].Caught, Is.GreaterThan(0.95f), $"twigs {twigs}");
            Assert.That(fire.Logs[0].Wet, Is.Zero);
        }
    }

    [Test]
    public void AnOldSavesLogsAreDry()
    {
        var fire = new FireSim();
        fire.Restore(JsonUtility.FromJson<FireSim.State>("{\"logs\":[{\"Caught\":0.5,\"Burnt\":0.2}],\"lit\":true,\"flame\":0.5}"));
        Assert.That(fire.Logs[0].Wet, Is.Zero);
    }

    [Test]
    public void RainInThePotCoolsAndNeverTakesWaterAway()
    {
        var pot = new StewSim { water = 0.3f, temperature = 90 };
        pot.Fill(0.6f);
        Assert.That((pot.water, pot.temperature), Is.EqualTo((0.6f, 51f)));
        pot.Fill(0.2f);
        Assert.That(pot.water, Is.EqualTo(0.6f));
    }
}
