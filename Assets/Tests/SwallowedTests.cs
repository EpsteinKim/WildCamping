using System.Linq;
using NUnit.Framework;

public class SwallowedTests
{
    static Catch At(double hours, string by = "bait:6", float kg = 0.2f, string kind = "붕어") => new() { hours = hours, by = by, kg = kg, kind = kind };

    [Test]
    public void OneBaitFishInFourHasItDeepAndNeverOnTheFirstDayOrOnAFly()
    {
        int deep = Enumerable.Range(0, 4000).Count(i => Swallowed.Deep(At(24 + i * 0.37)));
        Assert.That(deep, Is.InRange(880, 1120));
        foreach (int i in Enumerable.Range(0, 400))
        {
            double h = 24 + i * 0.37;
            Assert.That(Swallowed.Deep(At(i * 0.05)) || Swallowed.Deep(At(h, "fly:1")) || Swallowed.Deep(At(h, "lure")) || Swallowed.Deep(At(h, null)) || Swallowed.Deep(At(h, kg: 0.5f)) || Swallowed.Deep(At(h, kind: Species.Eel)), Is.False);
        }
    }
}
