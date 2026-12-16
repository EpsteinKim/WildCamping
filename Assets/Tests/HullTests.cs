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
        Assert.That(a.Speed, Is.InRange(0.8f, 2.2f), "a rower's pace");
        a.Row(0, 0);
        Run(a, 15, 30);
        Assert.That(a.Speed, Is.InRange(0.05f, 0.8f), "it glides and loses way");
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
        Assert.That(s.Speed, Is.InRange(0.5f, 2.2f));
    }
}
