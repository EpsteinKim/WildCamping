using NUnit.Framework;
using UnityEngine;

public class SmokeTests
{
    [Test]
    public void ItIsDoneInAnEveningAndNeverLost()
    {
        Assert.That(Smoke.At(Smoke.From(18, double.NaN), 30), Is.EqualTo(0), "no fire, no smoke");
        double from = Smoke.From(18, 18.5);
        Assert.That(from, Is.EqualTo(18.5));
        Assert.That(Smoke.From(19, 18.5), Is.EqualTo(19), "hung into a fire already laid");
        Assert.That(Smoke.At(from, from + 2), Is.InRange(0.4f, 0.6f));
        Assert.That(Smoke.At(from, from + Smoke.Hours), Is.EqualTo(1));
        Assert.That(Smoke.Hours, Is.LessThan(DryFish.Hours / 3), "an evening, not a day");
        Assert.That(Smoke.Past(from, from + Smoke.Hours), Is.EqualTo(0));
        Assert.That(Smoke.Past(from, from + 1000), Is.EqualTo(1), "forgotten: dark, and still there");
    }

    [Test]
    public void OneLookTellsHowFarItIs()
    {
        float Bright(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color silver = Smoke.Tint(0, 0), gold = Smoke.Tint(0.55f, 0), brown = Smoke.Tint(1, 0), dark = Smoke.Tint(1, 1);
        Assert.That(silver.b - silver.r, Is.GreaterThan(gold.b - gold.r - 0.01f) , "silver to gold: blue goes first");
        Assert.That(gold.r - gold.b, Is.GreaterThan(0.35f));
        Assert.That(Bright(silver), Is.GreaterThan(Bright(gold)));
        Assert.That(Bright(gold), Is.GreaterThan(Bright(brown) * 1.4f));
        Assert.That(Bright(brown), Is.GreaterThan(Bright(dark) * 1.4f));
        string[] said = { Smoke.Words(0, 0, false), Smoke.Words(0.1f, 0, true), Smoke.Words(0.5f, 0, true), Smoke.Words(0.9f, 0, true), Smoke.Words(1, 0, true), Smoke.Words(1, 1, true) };
        Assert.That(said, Is.Unique);
        foreach (var s in said) Assert.That(s.Contains("\u00b7"), Is.False);
    }
}
