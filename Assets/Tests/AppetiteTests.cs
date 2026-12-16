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
