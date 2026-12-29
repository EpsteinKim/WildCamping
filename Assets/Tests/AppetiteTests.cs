using System.Collections.Generic;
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

    /// A shore that runs north and south, with the bed falling away to the west; `steep` metres a metre. `level` is the height of the water.
    static int Seen(Waters waters, float steep, float level, double clock, int seconds, int seed)
    {
        var dice = new System.Random(seed);
        var feet = new Vector3(2, level + 0.3f, 0);
        int seen = 0;
        for (float t = 0; t < seconds; t += Appetite.Beat)
            if (Appetite.Rises(feet, p => -p.x * steep, _ => waters, clock, () => (float)dice.NextDouble(), out _, out _)) seen++;
        return seen;
    }

    static (string name, Waters waters, float steep, float level)[] Shores => new[] { ("lake", Lake, 0.2f, 0f), ("drowned trees", Bay, 0.12f, 0f), ("tarn", Waters.Tarn, 0.25f, 834f), ("pond", Waters.Pond, 0.3f, 380f) };

    /// Over many watchers the mean follows the appetite, with noon the lowest, at every water.
    [Test]
    public void RingsFollowTheAppetite()
    {
        double day = DryDay();
        var rain = Weather.Of(1);
        var hours = new[] { day + 13, day + 9.5, day + 18.5, day + 23, rain.Start - 0.5, rain.Start + rain.Long + 0.6 };
        foreach (var (name, waters, steep, level) in Shores)
        {
            var found = new System.Collections.Generic.List<(float appetite, float mean)>();
            foreach (double h in hours)
            {
                float sum = 0;
                for (int seed = 0; seed < 400; seed++) sum += Seen(waters, steep, level, h, 30, seed);
                found.Add((Appetite.At(waters, 3, h), sum / 400));
            }
            TestContext.WriteLine($"{name}: " + string.Join(", ", System.Linq.Enumerable.Select(found, f => $"{f.appetite:0.00} {f.mean:0.0}")));
            for (int i = 1; i < found.Count; i++) Assert.That(found[i].mean, Is.GreaterThan(found[0].mean), $"{name}: noon is the lowest");
            found.Sort((a, b) => a.appetite.CompareTo(b.appetite));
            for (int i = 1; i < found.Count; i++)
                if (found[i].appetite > found[i - 1].appetite + 0.15f) Assert.That(found[i].mean, Is.GreaterThan(found[i - 1].mean), $"{name} at {found[i].appetite:0.00}");
        }
    }

    /// Half a minute is enough to tell a dead noon from the hour before rain, for nearly everybody who looks.
    [Test]
    public void HalfAMinuteTells()
    {
        double noon = DryDay() + 13, rain = Weather.Of(1).Start - 0.5;
        foreach (var (name, waters, steep, level) in Shores)
        {
            int told = 0, still = 0;
            for (int seed = 0; seed < 1000; seed++)
            {
                int dead = Seen(waters, steep, level, noon, 30, seed), busy = Seen(waters, steep, level, rain, 30, seed + 5000);
                if (busy >= dead + 2) told++;
                if (dead == 0) still++;
            }
            TestContext.WriteLine($"{name}: told by {told} of 1000, {still} saw nothing at noon");
            Assert.That(told, Is.GreaterThan(930), name);
            Assert.That(still, Is.GreaterThan(700), name);
        }
    }

    [Test]
    public void TheyShowWhereTheyFeed()
    {
        // At dawn in the shallows rather than over the deep.
        double dawn = DryDay() + 6;
        int shallow = 0, deep = 0;
        var dice = new System.Random(1);
        for (int i = 0; i < 40000; i++)
            if (Appetite.Rises(Vector3.zero, p => p.x > 0 ? 2 : 6, _ => Lake, dawn, () => (float)dice.NextDouble(), out _, out float d)) if (d < 3) shallow++; else deep++;
        Assert.That(shallow, Is.GreaterThan(2 * deep));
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
    public void OnTheSmallLandTheCharsLiveUnderTheFall()
    {
        Species common = Species.Of("곤들매기"), silver = Species.Of(Species.Silver);
        var before = (common.haunts, silver.haunts, silver.remark);
        try
        {
            Species.CharsUnderTheFall();
            Species.CharsUnderTheFall(); // twice changes nothing more
            Assert.That(common.haunts.Length + silver.haunts.Length, Is.EqualTo(before.Item1.Length + before.Item2.Length + 3));
            HashSet<string> Met(float hour)
            {
                var met = new HashSet<string>();
                for (int seed = 0; seed < 300; seed++)
                {
                    var dice = new System.Random(seed);
                    met.Add(Species.Choose(new Spot { waters = Waters.Fall, depth = 2.5f, hour = hour }, () => (float)dice.NextDouble(), _ => false, out _, out _)?.name);
                }
                return met;
            }
            Assert.That(Met(6), Is.SupersetOf(new[] { common.name, silver.name, "무지개송어", "열목어" }));
            Assert.That(Met(13), Does.Contain(common.name).And.Contain("무지개송어").And.Not.Contain(silver.name));
        }
        finally { (common.haunts, silver.haunts, silver.remark) = before; }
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

    [Test]
    public void InTheBrookALureWaitsNoLongerThanAFlyAndInTheLakeAsBefore()
    {
        for (float hour = 0.25f; hour < 24; hour += 0.5f)
            for (float depth = 0; depth < 4; depth += 0.1f)
            {
                float before = hour > 8 && hour < 17 ? Mathf.Lerp(0.25f, 1.3f, Mathf.InverseLerp(0.5f, 2.2f, depth)) : Mathf.Lerp(0.9f, 1.2f, depth);
                Assert.That(Appetite.ForLure(hour, depth, false), Is.EqualTo(before));
                Assert.That(Appetite.ForLure(hour, depth, true), Is.EqualTo(Mathf.Max(before, Appetite.ForFly(hour))));
            }
    }
}
