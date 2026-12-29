using NUnit.Framework;
using UnityEngine;

public class DryFishTests
{
    /// Hung at any hour of the first forty days it is done a day later, by as much more as it rained, and never before the dry hours are over; rain holds it up and takes nothing away.
    [Test]
    public void ADayDriesItAndRainOnlyWaits()
    {
        bool waited = false;
        for (double from = 17.7; from < 40 * 24; from += 3.1)
        {
            double done = DryFish.Done(from);
            Assert.That(done - from, Is.InRange(DryFish.Hours - 0.01, 33), $"hung at {from}");
            Assert.That(DryFish.At(from, done), Is.EqualTo(1).Within(1e-3));
            waited |= done - from > DryFish.Hours + 2;
            float last = 0;
            for (double h = from; h <= done; h += 1.3) { float now = DryFish.At(from, h); Assert.That(now, Is.InRange(last - 1e-4f, 1)); last = now; }
            Assert.That(DryFish.At(from, from + 500), Is.EqualTo(1), "slept over");
        }
        Assert.That(waited, "some rain fell on one");
    }

    /// Along any line from the backbone out to the skin nothing changes places: the belly cannot come through the body.
    [Test]
    public void NoPartPassesThroughAnother()
    {
        var round = new float[210];
        for (int cut = 0; cut <= 20; cut++) for (int a = 1; a < 10; a++) round[cut * 10 + a] = 0.02f + 0.08f * Mathf.Sin(cut / 20f * Mathf.PI);
        for (float s = 0.05f; s < 0.95f; s += 0.05f)
            for (float y = -0.09f; y < 0.09f; y += 0.01f)
            {
                float x = -1, down = 1;
                for (float out_ = 0; out_ < 0.06f; out_ += 0.005f) { var v = DryFish.Shrunk(new Vector3(out_, y, -s), round, 1); Assert.That(v.x, Is.GreaterThan(x)); x = v.x; }
                down = DryFish.Shrunk(new Vector3(0.01f, y, -s), round, 1).y;
                Assert.That(DryFish.Shrunk(new Vector3(0.01f, y + 0.01f, -s), round, 1).y, Is.GreaterThan(down));
            }
    }
}
