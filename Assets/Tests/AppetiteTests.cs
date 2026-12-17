using NUnit.Framework;
using UnityEngine;

public class AppetiteTests
{
    const Waters Lake = Waters.Lake, Bay = Waters.Lake | Waters.Bay;

    /// A day without rain, so that only the hour counts.
    static double DryDay() { for (int d = 1; ; d++) if (!Weather.Of(d - 1).Comes && !Weather.Of(d).Comes && !Weather.Of(d + 1).Comes) return d * 24.0; }

    [Test]
    public void TheHourMovesThemAbout()
    {
        double day = DryDay();
        float ordinary = Appetite.At(Lake, 2, day + 9.5);
        Assert.That(ordinary, Is.EqualTo(1).Within(0.01f));
        Assert.That(Appetite.At(Lake, 2, day + 6), Is.GreaterThan(1.5f * Appetite.At(Lake, 5, day + 6)), "shallow at dawn");
        Assert.That(Appetite.At(Lake, 2, day + 13), Is.LessThan(0.5f), "quiet at bright noon");
        Assert.That(Appetite.At(Lake, 6, day + 13), Is.GreaterThan(Appetite.At(Lake, 2, day + 13)), "deeper at noon");
        Assert.That(Appetite.At(Bay, 3, day + 23), Is.GreaterThan(2 * Appetite.At(Lake, 3, day + 23)), "drowned trees by night");
    }

    [Test]
    public void RainIsFeltBeforeAndAfter()
    {
        var s = Weather.Of(1); // always rain
        float far = Appetite.At(Lake, 4, s.Start - 3.2), near = Appetite.At(Lake, 4, s.Start - 0.5);
        Assert.That(Appetite.Before(s.Start - 0.5), Is.EqualTo(1).Within(0.01f));
        Assert.That(near, Is.GreaterThan(far * 1.2f));
        Assert.That(Appetite.After(s.Start + s.Long + 0.5), Is.EqualTo(1).Within(0.01f));
        Assert.That(Appetite.Before(s.Start + 1) + Appetite.After(s.Start + 1), Is.EqualTo(0));
    }

    [Test]
    public void NeverStopsNorJumps()
    {
        float last = Appetite.At(Lake, 2, 17.7);
        for (double h = 17.7; h < 24 * 40; h += 0.01)
        {
            float now = Appetite.At(Lake, 2, h);
            Assert.That(now, Is.InRange(0.2f, 5), $"{h}");
            Assert.That(Mathf.Abs(now - last), Is.LessThan(0.3f), $"{h}");
            last = now;
        }
    }

    [Test]
    public void TheWaterTellsWhatBites()
    {
        double day = DryDay();
        Assert.That(Appetite.Shows(Appetite.At(Lake, 3, day + 13)), Is.EqualTo(0), "still at bright noon");
        Assert.That(Appetite.Shows(Appetite.At(Lake, 3, day + 23)), Is.EqualTo(0), "open water sleeps");
        Assert.That(Appetite.Shows(Appetite.At(Bay, 3, day + 23)), Is.GreaterThan(0.9f), "drowned trees by night");
        Assert.That(Appetite.Shows(Appetite.At(Lake, 2, day + 6)), Is.GreaterThan(0.9f), "shallows at dawn");
        Assert.That(Appetite.Shows(Appetite.At(Lake, 6, day + 6)), Is.LessThan(0.5f), "the deep at dawn");
        var rain = Weather.Of(1);
        Assert.That(Appetite.Shows(Appetite.At(Lake, 3, rain.Start + rain.Long + 0.5)), Is.GreaterThan(0.9f), "as it clears");
    }

    [Test]
    public void TheTarnHasItsOwn()
    {
        foreach (float hour in new[] { 6f, 13, 18, 23 })
            for (int seed = 0; seed < 200; seed++)
            {
                var dice = new System.Random(seed);
                var who = Species.Choose(new Spot { waters = Waters.Tarn, depth = 6, hour = hour }, () => (float)dice.NextDouble(), _ => false, out float kg, out _);
                Assert.That(who?.model, Is.EqualTo("char"), $"{hour} h");
                Assert.That(kg, Is.InRange(0.1f, 2.7f));
            }
        Assert.That(System.Array.FindAll(Species.Of(Species.Silver).haunts, h => h.waters != Waters.Tarn), Is.Empty);
    }

    [Test]
    public void ARiseDrawsTheCast()
    {
        Appetite.Forget();
        Assert.That(Appetite.Near(Vector3.zero, 10), Is.EqualTo(1));
        Appetite.Rose(Vector3.right, 10);
        Assert.That(Appetite.Near(Vector3.zero, 12), Is.GreaterThan(1.5f));
        Assert.That(Appetite.Near(Vector3.left * 5, 12), Is.EqualTo(1));
        Assert.That(Appetite.Near(Vector3.zero, 60), Is.EqualTo(1));
    }
}
