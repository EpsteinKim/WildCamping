using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SpreadTests
{
    // The first land, and one drawn together to about half of it.
    static readonly Vector2[] Places = { new(1033, 60), new(985, 900), new(1200, 1100), new(-366, 1811), new(1020, -1166), new(-700, 300), new(-100, 250) };

    [TestCase(1f)]
    [TestCase(0.56f)]
    public void EveryPlaceLiesOnAPageAndOffTheFold(float share)
    {
        var land = Places.Select(p => p * share).ToArray();
        var (scale, corner) = Spread.Of(land, 1024, 1453);
        foreach (var p in land)
        {
            var dot = (p - corner) / scale;
            Assert.That(dot.x, Is.InRange(129f, 2048 - 129f), $"{p}");
            Assert.That(dot.y, Is.InRange(129f, 1453 - 129f), $"{p}");
            Assert.That(Mathf.Abs(dot.x - 1024), Is.GreaterThan(40), $"{p}");
        }
    }

    [Test]
    public void ASmallerLandIsDrawnLarger() =>
        Assert.That(Spread.Of(Places.Select(p => p * 0.56f).ToArray(), 1024, 1453).scale, Is.EqualTo(Spread.Of(Places, 1024, 1453).scale * 0.56f).Within(0.02f));
}
