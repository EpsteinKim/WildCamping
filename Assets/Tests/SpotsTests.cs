using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class SpotsTests
{
    static double Hour(bool wet, double part, int skip = 0) => Enumerable.Range(0, 400).Select(d => d * 24 + part).Where(h => Weather.At(h).Rain > 0.1f == wet).ElementAt(skip);
    static Catch Fish(float x, double hours, Lie lie = Lie.Stone, string kind = "산천어", string by = "fly:1") => new() { kind = kind, kg = 0.3f, hours = hours, by = by, x = x, z = 5, lie = (int)lie };

    [Test]
    public void OnlyThoseThatLieTogetherAreAGathering()
    {
        double dry = Hour(false, 18);
        var all = new List<Catch> { Fish(0, dry), Fish(1, dry), Fish(2, dry), Fish(30, dry), Fish(31, dry), new() { kind = "붕어", hours = 9 }, new() { kind = "붕어", hours = 9 }, new() { kind = "붕어", hours = 9 } };
        var groups = Spots.Gathered(all, 4);
        Assert.That(groups.Count, Is.EqualTo(1), "two are none, and those without a spot on record lie nowhere");
        Assert.That(groups[0].Count, Is.EqualTo(3));
        for (int i = 0; i < 4; i++) all.Add(Fish(32, dry));
        Assert.That(Spots.Gathered(all, 4).Select(g => g.Count), Is.EqualTo(new[] { 6, 3 }));
    }

    [Test]
    public void ItsLineSaysOnlyWhatTheyShare()
    {
        var wet = Enumerable.Range(0, 3).Select(i => Fish(i, Hour(true, 18, i))).ToList();
        Assert.That(Spots.Line(wet), Is.EqualTo("바위 곁에서 파리로 산천어 세 마리. 모두 비 오는 저녁이었다."));
        var dry = Enumerable.Range(0, 3).Select(i => Fish(i, Hour(false, 18, i), i == 0 ? Lie.None : Lie.Weed, i == 0 ? "붕어" : "잉어", i == 0 ? "lure" : "bait:6")).ToList();
        Assert.That(Spots.Line(dry), Is.EqualTo("물풀 가장자리에서 세 마리. 모두 저녁이었다."));
        var mixed = new[] { 5.0, 9, 13, 18 }.Select((h, i) => Fish(i, Hour(false, h), (Lie)(i + 1))).ToList();
        Assert.That(Spots.Line(mixed), Is.EqualTo("이 둘레에서 파리로 산천어 네 마리. 때는 저마다 달랐다."));
        mixed[0] = Fish(0, Hour(false, 18)); mixed[1] = Fish(0, Hour(false, 18, 1));
        Assert.That(Spots.Line(mixed), Does.EndWith("세 마리는 저녁이었다."));
    }
}
