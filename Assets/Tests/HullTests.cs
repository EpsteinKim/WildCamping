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
}
