using System.Collections.Generic;
using NUnit.Framework;

public class CraftsTests
{
    readonly HashSet<string> told = new();
    readonly List<Food> bag = new();
    readonly List<Catch> all = new();
    Crafts.Now Now() => new() { all = all, have = f => bag.FindAll(b => b == f).Count, told = told.Contains, floats = true, ate = true, rack = true, shore = true };
    string Next(Crafts.Now s) => Crafts.Next(s).key;

    [SetUp] public void Clean() { Gear.Restore(null); told.Clear(); bag.Clear(); all.Clear(); }
    [TearDown] public void Leave() => Gear.Restore(null);

    /// Three bites missed: the bell, by what is at hand; not after two, nor to one who has laid a rod down before.
    [Test]
    public void MissedBitesLeadToTheBell()
    {
        var s = Now();
        (s.ate, s.late, s.fork) = (false, 2, true);
        Assert.That(Next(s), Is.Null);
        s.late = 3;
        Assert.That(Crafts.Next(s).words, Does.Contain("꽂힌 받침"));
        s.fork = false;
        Assert.That(Next(s), Is.Null, "nothing caught: no stick can be peeled yet");
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        Assert.That(Crafts.Next(s).words, Does.Contain("모닥불"));
        told.Add("laid float");
        Assert.That(Next(s), Is.Null);
    }

    /// Before the first meal nothing distracts; then each once: what it takes, and with that in the pouch the keys. One made is not spoken of again.
    [Test]
    public void EachIsToldOnceWhenItHelps()
    {
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        var s = Now();
        s.ate = false;
        Assert.That(Next(s), Is.Null);
        s.ate = true;
        Assert.That(Next(s), Is.EqualTo("gear"));
        told.Add("gear");
        Assert.That(Next(s), Is.Null, "nothing else learnt");
        bag.Add(Food.Scrap);
        Assert.That(Crafts.Next(s).words, Does.Contain("Tab").And.Contain("생선 조각을 골라 F"));
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        told.Clear(); Gear.Made(Gear.Thing.Line);
        Assert.That(Next(s), Is.Null, "made: known");
        (s.bag, s.small) = (2, true);
        Assert.That(Next(s), Is.EqualTo("drying"));
    }
}
