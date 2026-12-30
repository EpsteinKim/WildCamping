using NUnit.Framework;
using UnityEngine;

public class HullTests
{
    static HullSim Afloat() { var s = new HullSim { Crew = true }; s.Put(Vector3.zero, 0); return s; }
    static void Run(HullSim s, float seconds, int rate) { for (int i = 0; i < seconds * rate; i++) s.Tick(1f / rate); }

    [Test]
    public void TheSameStrokesAt30And120Frames()
    {
        var (a, b) = (Afloat(), Afloat());
        a.Row(1, 1); b.Row(1, 1);
        Run(a, 20, 30); Run(b, 20, 120);
        Assert.That(a.At.z, Is.EqualTo(b.At.z).Within(0.05f));
        Assert.That(a.Speed, Is.InRange(2.5f, 4), "a quick pace");
        a.Row(0, 0);
        Run(a, 15, 30);
        Assert.That(a.Speed, Is.InRange(0.05f, 0.8f), "it glides and loses way");
    }

    /// What the player waits for (2026-12-30): the nearest deep water within half a minute, the island within 100 s with the bare boat, and a boat that stops where one wants it.
    [Test]
    public void NoWayOnTheLakeIsLong()
    {
        float Way(float metres, bool hurry)
        {
            var s = Afloat();
            s.Row(1, 1);
            float t = 0;
            for (; s.At.z < metres && t < 200; t += 1 / 60f) { s.Pace(1, 0, hurry, 1 / 60f); s.Tick(1 / 60f); }
            if (metres < 300) return t;
            float from = s.At.z;
            s.Row(-1, -1);
            for (float u = 0; u < 5 && s.Speed > 0.1f; u += 1 / 60f) { s.Pace(-1, 0, false, 1 / 60f); s.Tick(1 / 60f); }
            Assert.That(s.Speed, Is.LessThan(0.2f), "the oars against it stop it");
            Assert.That(s.At.z - from, Is.LessThan(16));
            return t;
        }
        Assert.That(Way(82, false), Is.LessThan(30));
        Assert.That(Way(387, false), Is.LessThan(100));
        Assert.That(Way(387, true), Is.LessThan(Way(387, false) - 4));
    }

    /// The seconds the notebook tells are those one then rows, and every step is felt whichever comes first.
    [Test]
    public void TheNotebooksSecondsAreRowed()
    {
        for (int hull = 0; hull < 3; hull++)
            for (int oar = 0; oar < 3; oar++)
            {
                var s = Afloat();
                (s.Firm, s.Rough) = (Gear.Firm(oar), Gear.Rough(hull));
                s.Row(1, 1);
                float deep = 0, t = 0;
                for (; s.At.z < 387 && t < 200; t += 1 / 60f) { s.Pace(1, 0, false, 1 / 60f); s.Tick(1 / 60f); if (s.At.z < 82) deep = t; }
                var told = Gear.Trip(oar, hull);
                Assert.That(told.island, Is.EqualTo(t).Within(0.6f), $"oars {oar}, hull {hull}");
                Assert.That(told.deep, Is.EqualTo(deep).Within(0.6f), $"oars {oar}, hull {hull}");
                if (oar > 0) Assert.That(Gear.Trip(oar - 1, hull).island - told.island, Is.GreaterThan(3));
                if (hull > 0) Assert.That(Gear.Trip(oar, hull - 1).island - told.island, Is.GreaterThan(3));
            }
    }

    /// Onto a stone as fast as the best boat goes, square and aslant, the oars still pulling: it stops at it, is not thrown back and does not go in.
    [Test]
    public void AStoneStopsItAndDoesNotThrowIt([Values(30, 60, 120)] int rate, [Values(0, 45)] int slant)
    {
        float deepest = 0, back = 0, fastest = 0, jump = 0;
        for (float off = 0; off < 0.2f; off += 0.03f) // where in its step it meets the stone
        {
            var s = Afloat();
            (s.Firm, s.Rough) = (Gear.Firm(2), Gear.Rough(2));
            s.Row(1, 1);
            var way = Quaternion.Euler(0, slant, 0) * Vector3.back; // out of the stone
            var face = new Vector3(0, 0, 122 + off);
            for (int i = 0; i < 45 * rate; i++)
            {
                s.Pace(1, 0, true, 1f / rate);
                s.Tick(1f / rate);
                fastest = Mathf.Max(fastest, s.Speed);
                float deep = -Vector3.Dot(s.At + s.Turn * new Vector3(0, 0, 2) - face, way);
                if (deep <= 0) continue;
                var was = s.At;
                s.Strike(way, deep);
                deepest = Mathf.Max(deepest, deep); back = Mathf.Max(back, Vector3.Dot(s.Velocity, way)); jump = Mathf.Max(jump, (s.At - was).magnitude);
            }
        }
        TestContext.WriteLine($"{rate} fps, {slant} deg: {fastest:0.0} m/s, {deepest:0.00} m in, back at {back:0.00} m/s, moved {jump:0.00} m at once");
        Assert.That(fastest, Is.GreaterThan(5.5f));
        Assert.That(deepest, Is.InRange(0.001f, 0.35f));
        Assert.That(back, Is.LessThan(0.4f));
        Assert.That(jump, Is.LessThan(0.06f));
    }

    [Test]
    public void HandsThatDoNotSlideRowFaster()
    {
        var (bare, wound) = (Afloat(), Afloat());
        wound.Firm = 1.07f;
        bare.Row(1, 1); wound.Row(1, 1);
        Run(bare, 20, 60); Run(wound, 20, 60);
        Assert.That(wound.At.z / bare.At.z, Is.InRange(1.04f, 1.1f));
    }

    [Test]
    public void TurnsTheWayTheOarsSay()
    {
        var s = Afloat();
        s.Row(-0.8f, 0.8f);
        Run(s, 6, 60);
        Assert.That(s.Yaw, Is.LessThan(-15));
        Assert.That(new Vector2(s.At.x, s.At.z).magnitude, Is.LessThan(1.5f));
    }

    [Test]
    public void RunsAshoreStopsStillAndGetsOffAgain()
    {
        var s = new HullSim { Crew = true, Ground = p => (p.z - 12) * 0.12f };
        s.Put(Vector3.zero, 0);
        s.Row(1, 1);
        Run(s, 40, 60);
        Assert.That(s.Aground, Is.InRange(0.001f, 0.35f));
        s.Still();
        Run(s, 5, 60);
        var lies = s.At;
        Run(s, 3, 60);
        Assert.That((s.At - lies).magnitude, Is.LessThan(0.002f), "no trembling on the stones");
        s.Row(-1, -1);
        Run(s, 25, 60);
        Assert.That(s.Aground, Is.LessThan(-0.1f), "oars alone bring it off");
    }

    [Test]
    public void DrawnUpByTheSternItsBowGoesDown()
    {
        var s = new HullSim { Held = true, Ground = p => -p.z * 0.09f - 0.19f };
        s.Put(Vector3.zero, 0);
        var afloat = new HullSim { Held = true };
        afloat.Put(Vector3.zero, 0);
        Assert.That(s.Aground, Is.InRange(0.05f, 0.2f));
        Assert.That(s.Bow.y, Is.InRange(afloat.Bow.y - 0.08f, afloat.Bow.y - 0.02f));
    }

    [Test]
    public void UnwrittenMemoryIsNotWater()
    {
        // What the engine hands out after the pipeline was rebuilt: it says it found the surface, at any number.
        foreach (float read in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 65504, -40 })
            Assert.That(WaterReading.Sound(true, read, 0.5f), Is.EqualTo(0.5f), read.ToString());
        Assert.That(WaterReading.Sound(false, 0.1f, 0.5f), Is.EqualTo(0.5f));
        Assert.That(WaterReading.Sound(true, 0.62f, 0.5f), Is.EqualTo(0.62f));
        // Such numbers can look like a wave too, so for a moment none is read.
        Assert.That(WaterReading.Settled(0, 0), Is.False);
        Assert.That(WaterReading.Settled(5, 3), Is.False, "a few very slow frames");
        Assert.That(WaterReading.Settled(60, 1), Is.True);
    }

    [Test]
    public void AStepWithoutANumberIsNotTaken()
    {
        foreach (var spoil in new System.Action<HullSim>[] { s => s.Water[1] = float.NaN, s => s.Pull = Vector3.one * float.NaN, s => s.Wind = Vector3.right * float.PositiveInfinity })
        {
            var s = Afloat();
            s.Row(1, 1);
            Run(s, 5, 60);
            var last = s.At;
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("not finite"));
            spoil(s);
            Run(s, 1, 60);
            Assert.That((s.At - last).magnitude, Is.LessThan(0.1f));
            s.Water[1] = 0; s.Pull = s.Wind = Vector3.zero;
            Run(s, 8, 60);
            Assert.That(s.Speed, Is.GreaterThan(0.5f), "it rows on");
        }
    }

    [Test]
    public void NoTimeAndAVeryLongFrame()
    {
        var s = Afloat();
        s.Row(1, 1);
        Run(s, 5, 60);
        var last = s.At;
        s.Tick(0); s.Tick(0);
        Assert.That((s.At - last).magnitude, Is.LessThan(0.02f));
        s.Tick(2);
        Assert.That((s.At - last).magnitude, Is.LessThan(0.5f));
        Run(s, 5, 60);
        Assert.That(s.Speed, Is.InRange(1, 4.5f));
    }

    /// A stone on the bed holds the bow: across the wind at first, the boat swings stern downwind and lies there; without it the wind takes it off.
    [Test]
    public void AnAnchorHoldsTheBowIntoTheWind([Values(30, 120)] int rate)
    {
        HullSim Windy(bool anchored)
        {
            var s = new HullSim { Crew = true, Ground = _ => -4, Wind = new Vector3(6, 0, 0) };
            s.Put(Vector3.zero, 0); // bow to +z, across the wind
            if (anchored) (s.Anchor, s.Rope) = (s.Bow + new Vector3(0, -4 - s.Bow.y, 0), 7);
            Run(s, 120, rate);
            return s;
        }
        var held = Windy(true);
        var stone = held.Anchor.Value;
        float reach = Mathf.Sqrt(7 * 7 - Mathf.Pow(held.Bow.y - stone.y, 2));
        float far = new Vector2(held.Bow.x - stone.x, held.Bow.z - stone.z).magnitude;
        var heading = held.Turn * Vector3.forward;
        TestContext.WriteLine($"bow {far:0.00} m from the stone along the bed (rope reaches {reach:0.00}), heading {heading}, speed {held.Velocity.magnitude:0.000}");
        Assert.That(far, Is.InRange(reach - 1.5f, reach + 0.4f), "the rope drawn out, not stretched");
        Assert.That(Vector3.Angle(heading, Vector3.left), Is.LessThan(15), "bow into the wind");
        Assert.That(held.Velocity.magnitude, Is.LessThan(0.15f), "lying still");
        Assert.That(Windy(false).At.x, Is.GreaterThan(held.At.x + 6), "loose, the wind takes it on");
    }
}
