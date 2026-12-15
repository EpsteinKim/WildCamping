using NUnit.Framework;
using UnityEngine;

public class WeatherTests
{
    [Test]
    public void FirstEveningIsClear()
    {
        for (double h = 17.7; h < 30; h += 0.1)
        {
            var s = Weather.At(h);
            Assert.That(s.Rain + s.Cloud + s.High + s.Wet, Is.EqualTo(0), h.ToString());
        }
    }

    [Test]
    public void ComesAndGoesWithoutJumps()
    {
        float rain = 0, dry = 0, most = 0, count = 0;
        var last = Weather.At(17.7);
        for (double h = 17.7; h < 24 * 60; h += 0.01, count++)
        {
            var s = Weather.At(h);
            foreach (var (a, b) in new[] { (s.Rain, last.Rain), (s.Cloud, last.Cloud), (s.High, last.High), (s.Wet, last.Wet), (s.Puddles, last.Puddles), (s.Drip, last.Drip), (s.Steam, last.Steam), (s.Wind, last.Wind) })
                most = Mathf.Max(most, Mathf.Abs(a - b));
            if (s.Rain > 0.1f) { rain++; Assert.That(s.Cloud, Is.GreaterThan(0.3f), $"rain from a clear sky at {h}"); }
            if (s.Cloud < 0.1f) dry++;
            last = s;
        }
        Debug.Log($"rain {rain / count:P0}, open sky {dry / count:P0}, largest step {most:0.000}");
        Assert.That(most, Is.LessThan(0.15f));
        Assert.That(rain / count, Is.InRange(0.06f, 0.2f));
        Assert.That(dry / count, Is.GreaterThan(0.6f));
    }

    [Test]
    public void SameHourSameWeatherAndLaterDownwind()
    {
        Assert.That(Weather.At(38.2), Is.EqualTo(Weather.At(38.2)));
        Assert.That(Weather.At(39, 0.5f), Is.EqualTo(Weather.At(38.5)));
    }
}
