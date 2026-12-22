using NUnit.Framework;

public class CloserTests
{
    const float Dt = 1 / 60f;

    static float Run(Closer c, bool fine, float head, float seconds)
    {
        float width = 1;
        for (float t = 0; t < seconds; t += Dt) width = c.Tick(fine, head, Dt);
        return width;
    }

    [Test]
    public void NarrowsAsFarAsTheSettingAllows()
    {
        Assert.AreEqual(0.64f, Run(new(), true, 1, 1), 1e-4f);
        Assert.AreEqual(0.82f, Run(new(), true, 0.5f, 1), 1e-4f);
    }

    [Test]
    public void StaysStillWithHeadMovementOff()
    {
        var c = new Closer();
        for (int i = 0; i < 200; i++) Assert.AreEqual(1, c.Tick(i < 100, 0, Dt));
    }

    [Test]
    public void AlwaysComesBackToExactlyTheWholeView([Values(0.1f, 0.35f, 0.69f, 5)] float workedFor)
    {
        var c = new Closer();
        Run(c, true, 1, workedFor);
        Assert.AreEqual(1, Run(c, false, 1, 1));
        Assert.IsFalse(c.On);
    }

    [Test]
    public void TurnedOffMeanwhileItOpensAtOnce()
    {
        var c = new Closer();
        Run(c, true, 1, 1);
        Assert.AreEqual(1, c.Tick(true, 0, Dt));
    }

    [Test]
    public void DroppedItStartsFromTheWholeView()
    {
        var c = new Closer();
        Run(c, true, 1, 1);
        c.Drop();
        Assert.IsFalse(c.On);
        Assert.Greater(c.Tick(true, 1, Dt), 0.99f);
    }
}
