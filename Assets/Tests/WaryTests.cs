using NUnit.Framework;
using UnityEngine;

public class WaryTests
{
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
}
