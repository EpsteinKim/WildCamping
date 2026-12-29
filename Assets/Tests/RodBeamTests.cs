using NUnit.Framework;
using UnityEngine;

public class RodBeamTests
{
    static readonly (string name, RodBeam.Taper taper)[] Rods = { ("float", RodBeam.Taper.Float(3.7f)), ("lure", RodBeam.Taper.Lure(2.2f)), ("fly", RodBeam.Taper.Fly(2.75f)) };

    /// Guides as rods have them, closer towards the tip.
    static float[] Guides(RodBeam.Taper t, int n)
    {
        var g = new float[n];
        for (int i = 0; i < n; i++) g[i] = Mathf.Lerp(t.free + 0.35f, t.length - 0.12f, Mathf.Pow((i + 1f) / n, 0.8f));
        return g;
    }

    static float Angle(RodBeam b) // of the last piece, degrees below level
    {
        var d = b.Points[RodBeam.Nodes - 1] - b.Points[RodBeam.Nodes - 2];
        return Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
    }

    [Test]
    public void TheTestCurveWeightTurnsTheTipDown()
    {
        foreach (var (name, taper) in Rods)
        {
            var b = new RodBeam(taper, Guides(taper, 8));
            b.Reset(Vector3.zero, Quaternion.identity); // level, along +Z
            // Where it bends, under a third of the test weight: the share of the blank from the grip at which half of the turn has been made.
            b.Load = Vector3.down * (RodBeam.TestCurve(taper) * 9.81f / 3);
            for (int i = 0; i < 600; i++) { b.Hold(Vector3.zero, Quaternion.identity); b.Tick(1 / 60f); }
            float third = Angle(b), half = 0; var prev = Vector3.forward; float turned = 0;
            for (int i = 2; i < RodBeam.Nodes; i++) { var d = (b.Points[i] - b.Points[i - 1]).normalized; turned += Vector3.Angle(prev, d); prev = d; if (half == 0 && turned > third / 2) half = (b.Arc[i] - taper.free) / (taper.length - taper.free); }
            b.Load = Vector3.down * (RodBeam.TestCurve(taper) * 9.81f);
            for (int i = 0; i < 600; i++) { b.Hold(Vector3.zero, Quaternion.identity); b.Tick(1 / 60f); }
            float at = Angle(b);
            // The same weight on the line through the guides, as it is tested: the line also presses the blank together.
            b.Load = Vector3.zero;
            b.Line(RodBeam.TestCurve(taper) * 9.81f, Vector3.down);
            for (int i = 0; i < 600; i++) { b.Hold(Vector3.zero, Quaternion.identity); b.Tick(1 / 60f); }
            float lined = Angle(b);
            TestContext.WriteLine($"{name}: test curve {RodBeam.TestCurve(taper):0.00} kg turns the tip {at:0} degrees down; a third of it {third:0} degrees, half of that turn made by {half:0%} of the blank; through the guides {lined:0} degrees; first swing {taper.hz:0.0} Hz, tip {b.Tip.z:0.00} m out and {b.Tip.y:0.00} m down");
            Assert.That(at, Is.InRange(75f, 105f), name);
        }
    }

    [Test]
    public void AFloatRodInItsRestNodsDownAndNeverUp()
    {
        var taper = RodBeam.Taper.Float(3.7f);
        var lies = new Quaternion(-0.2164f, 0, 0, 0.9763f); // 25 degrees up
        foreach (bool taken in new[] { false, true })
        {
            var b = new RodBeam(taper, Guides(taper, 8));
            b.Reset(Vector3.zero, lies);
            for (int i = 0; i < 300; i++) { b.Hold(Vector3.zero, lies); b.Tick(1 / 60f); }
            float still = b.Tip.y, low = 9, high = -9;
            for (int i = 0; i < 300; i++) { b.Line(RodBeam.Nod(taken, i / 60f), Vector3.down); b.Hold(Vector3.zero, lies); b.Tick(1 / 60f); low = Mathf.Min(low, b.Tip.y - still); high = Mathf.Max(high, b.Tip.y - still); }
            Assert.That(low, Is.InRange(-0.4f, -0.02f), $"seen, taken {taken}");
            Assert.That(high, Is.LessThan(0.03f), $"the line is never drawn tight, taken {taken}");
        }
    }

    [Test]
    public void ItKeepsItsLengthUnderAHeavyPull()
    {
        foreach (var (name, taper) in Rods)
        {
            var b = new RodBeam(taper, Guides(taper, 8));
            b.Reset(Vector3.zero, Quaternion.Euler(-40, 0, 0));
            b.Line(20, new Vector3(0, -0.3f, 1));
            for (int i = 0; i < 300; i++) { b.Hold(Vector3.zero, Quaternion.Euler(-40, 0, 0)); b.Tick(1 / 60f); }
            float length = 0;
            for (int i = 1; i < RodBeam.Nodes; i++) length += Vector3.Distance(b.Points[i], b.Points[i - 1]);
            Assert.That(length, Is.EqualTo(taper.length - b.Arc[0]).Within(0.01f * taper.length), name);
        }
    }

    [Test]
    public void ThirtySixtyAndAHundredAndTwentyFramesAgree()
    {
        float worst = 0;
        foreach (var (name, taper) in Rods)
        {
            Vector3 Run(int fps)
            {
                var b = new RodBeam(taper, Guides(taper, 8));
                b.Reset(Vector3.zero, Quaternion.Euler(-20, 0, 0));
                float t = 0;
                for (int f = 0; f < fps * 1.2f; f++)
                {
                    t += 1f / fps;
                    // Back over the shoulder in half a second, then forward fast to a stop: a cast.
                    float angle = t < 0.5f ? -20 - 50 * Mathf.SmoothStep(0, 1, t / 0.5f) : -70 + 80 * Mathf.SmoothStep(0, 1, (t - 0.5f) / 0.18f);
                    b.Hold(new Vector3(0, 0.1f, 0) * Mathf.Sin(t * 3), Quaternion.Euler(angle, 0, 0));
                    b.Line(0.6f, Vector3.back);
                    b.Tick(1f / fps);
                }
                return b.Tip;
            }
            Vector3 a = Run(30), b60 = Run(60), c = Run(120);
            TestContext.WriteLine($"{name}: tip at 1.2 s, 30 / 60 / 120 fps {a} {b60} {c}");
            worst = Mathf.Max(worst, Vector3.Distance(a, b60) / taper.length, Vector3.Distance(c, b60) / taper.length);
        }
        Assert.That(worst, Is.LessThan(0.02f), "the tips of 30 and 120 frames a second against 60, in rod lengths");
    }

    [Test]
    public void LetGoTheTipSwingsBackOnceOrTwiceAndSettles()
    {
        foreach (var (name, taper) in Rods)
        {
            var b = new RodBeam(taper, Guides(taper, 8));
            b.Reset(Vector3.zero, Quaternion.Euler(-30, 0, 0));
            for (int i = 0; i < 300; i++) { b.Hold(Vector3.zero, Quaternion.Euler(-30, 0, 0)); b.Line(0, Vector3.zero); b.Tick(1 / 60f); }
            float rest = b.Tip.y;
            b.Line(RodBeam.TestCurve(taper) * 9.81f * 0.5f, Vector3.down);
            for (int i = 0; i < 300; i++) { b.Hold(Vector3.zero, Quaternion.Euler(-30, 0, 0)); b.Tick(1 / 60f); }
            float pulled = rest - b.Tip.y;
            b.Line(0, Vector3.zero);
            int swings = 0; float last = b.Tip.y - rest, after = 0;
            for (int i = 0; i < 240; i++)
            {
                b.Hold(Vector3.zero, Quaternion.Euler(-30, 0, 0)); b.Tick(1 / 60f);
                float y = b.Tip.y - rest;
                if (i > 0 && (y - last) * (last - after) < 0 && Mathf.Abs(y) > 0.03f * pulled) swings++; // a turning point 3 % of the pull out or more: past straight once, a little
                (after, last) = (last, y);
            }
            float left = Mathf.Abs(b.Tip.y - rest);
            TestContext.WriteLine($"{name}: pulled {pulled:0.00} m down; let go, {swings} turns over 3 % of that; after 4 s {left * 1000:0} mm off");
            Assert.That(swings, Is.InRange(1, 4), name);
            Assert.That(left, Is.LessThan(0.02f * pulled + 0.005f), name);
        }
    }
}
