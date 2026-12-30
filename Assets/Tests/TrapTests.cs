using NUnit.Framework;
using UnityEngine;

public class TrapTests
{
    [Test]
    public void TheDiceAreTheTrapsOwnAndKeepToANight()
    {
        Assert.That(TrapDice.Caught(17, 19, 23.9, true), Is.EqualTo(0), "under five hours nothing");
        Assert.That(TrapDice.Caught(17, 19, 30.5, true), Is.EqualTo(TrapDice.Caught(17, 19, 30.5, true)), "the same night the same");
        int lured = 0, bare = 0, none = 0;
        for (int seed = 1; seed <= 2000; seed++)
        {
            int a = TrapDice.Caught(seed, 19 + seed % 5, 30.5 + seed % 5, true), b = TrapDice.Caught(seed, 19 + seed % 5, 30.5 + seed % 5, false);
            Assert.That(a, Is.InRange(0, 5));
            (lured, bare, none) = (lured + a, bare + b, none + (a == 0 ? 1 : 0));
        }
        Assert.That(lured / 2000f, Is.InRange(2f, 4.2f), "usually two to five with a scrap of fish");
        Assert.That(bare, Is.LessThan(lured), "fewer without");
        Assert.That(none, Is.InRange(100, 500), "now and then none");
    }

    [Test]
    public void ItsStateSurvivesTheSaveAndOneWithout()
    {
        var s = new TrapDice.State { where = 2, at = new Vector3(1040, 2.1f, -48), yaw = 130, laid = 43.25, lured = true, seed = 4711 };
        var back = JsonUtility.FromJson<TrapDice.State>(JsonUtility.ToJson(s));
        Assert.That((back.where, back.laid, back.lured, back.seed), Is.EqualTo((2, 43.25, true, 4711)));
        Assert.That(TrapDice.Caught(back.seed, back.laid, 55, back.lured), Is.EqualTo(TrapDice.Caught(s.seed, s.laid, 55, s.lured)), "reloaded, the same catch");
        var none = JsonUtility.FromJson<TrapDice.State>("{}");
        Assert.That(none.where, Is.EqualTo(0), "a save from before it: by the fire, nothing laid");
    }
}
