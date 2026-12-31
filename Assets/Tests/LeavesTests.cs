using NUnit.Framework;

public class LeavesTests
{
    static readonly int[] Parts = { 0, 1, 2, 6, 8, 10 };
    static int Asked(int at, bool on = false, bool back = false, bool part = false, int wheel = 0) => Leaves.Asked(at, 14, Parts, on, back, part, wheel);

    [Test]
    public void EveryLeafIsReachedAndTheWayBackIsTheSame()
    {
        int at = 0;
        for (int i = 0; i < 14; i++) { int on = Asked(at, on: true); Assert.That(Asked(on, back: true), Is.EqualTo(at)); at = on; }
        Assert.That(at, Is.EqualTo(0));
        Assert.That(Asked(3), Is.EqualTo(-1));
    }

    [Test]
    public void TheWheelGoesFromTabToTab()
    {
        Assert.That(Asked(4, wheel: -1), Is.EqualTo(6), "from the middle of a part to the next");
        Assert.That(Asked(4, part: true), Is.EqualTo(6));
        Assert.That(Asked(4, wheel: 1), Is.EqualTo(1));
        Assert.That(Asked(0, wheel: 1), Is.EqualTo(10), "round over the top");
        Assert.That(Asked(13, wheel: -1), Is.EqualTo(0));
    }
}
