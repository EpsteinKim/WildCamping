using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class HoopTests
{
    [SetUp, TearDown] public void Clean() { Hoops.Restore(null); OldFloat.Restore(null); }

    static bool Throw(int hits)
    {
        bool any = false;
        for (int i = 0; i < Hoops.Round; i++) { Assert.That(Hoops.Cast(i < hits ? 0.3f : -2, 0.1f, true, out bool tied).Length, Is.LessThan(62)); any |= tied; }
        return any;
    }

    [Test]
    public void ThreeOfFiveSendItFurtherAndNothingIsLost()
    {
        Assert.That(Hoops.Next, Is.EqualTo(0));
        Hoops.Move(0);
        Assert.That(Hoops.Next, Is.EqualTo(-1), "no further out before it is learnt");
        Assert.That((Throw(2), Hoops.Learnt, Hoops.Best(0)), Is.EqualTo((false, 0, 2)));
        Assert.That((Throw(3), Hoops.Learnt, Hoops.Next), Is.EqualTo((true, 1, 1)));
        Assert.That((Throw(1), Hoops.Best(0)), Is.EqualTo((false, 3)), "a worse round takes nothing away, and no second strip");
        Hoops.Move(1); Throw(5); Hoops.Move(2); Assert.That((Throw(4), Hoops.Learnt, Hoops.Ahead), Is.EqualTo((true, 3, (string)null)));
        Assert.That(Hoops.Next, Is.EqualTo(-1)); Hoops.Move(-1); Assert.That(Hoops.Next, Is.EqualTo(0));
        Assert.That(Hoops.Lines().Count(), Is.EqualTo(3));
    }

    [Test]
    public void WhatWentWrongIsSaid()
    {
        Hoops.Move(0);
        Assert.That(Hoops.Cast(-2.1f, 0.4f, true, out _), Does.StartWith("2 m 짧았다. 조금 더 오래 누르세요"));
        Assert.That(Hoops.Cast(1.4f, 0.4f, false, out _), Does.StartWith("1.5 m 길었다. 줄을 조금 감고"));
        Assert.That(Hoops.Cast(0.2f, -1.6f, true, out _), Does.StartWith("왼쪽으로 1.5 m"));
        Assert.That(Hoops.Cast(0.5f, 0.5f, true, out _), Does.StartWith("고리 안이다!"));
        Assert.That(Hoops.Cast(-9.5f, 0, false, out _).Length, Is.LessThan(62));
        Assert.That(Hoops.Thrown, Is.EqualTo(0)); Assert.That(Hoops.Cast(-2, 0, false, out _), Does.Contain("한 번 더 흔들어"));
        Assert.That((Hoops.Aimed(-4, 1), Hoops.Aimed(9, 0), Hoops.Aimed(0, 4)), Is.EqualTo((true, false, false)));
        Hoops.Restore(new Hoops.Kept { at = 2, thrown = 9, hits = 9, best = new[] { 4, 0, 5 } });
        Assert.That((Hoops.At, Hoops.Learnt, Hoops.Thrown), Is.EqualTo((1, 1, 4)), "a file anyone can edit");
    }

    [Test]
    public void TheOldFloatComesOnTheThirteenthDayAndItsFishAreSurpassedOnce()
    {
        Assert.That((OldFloat.Drifts(287), OldFloat.Drifts(288), OldFloat.Drifts(40 * 24)), Is.EqualTo((false, true, true)));
        var all = new List<Catch> { new() { kind = "붕어", kg = 0.8f, hours = 30 } };
        Assert.That(OldFloat.News(all), Is.Null, "not found yet");
        OldFloat.Fetched(290);
        Assert.That((OldFloat.Drifts(300), OldFloat.Passed(all)), Is.EqualTo((false, 1)));
        all.Add(new() { kind = "붕어", kg = 0.9f, hours = 300 }); Assert.That(OldFloat.News(all), Is.Null, "passed before");
        all.Add(new() { kind = "잉어", kg = 4.4f, hours = 301 }); Assert.That(OldFloat.News(all), Is.Null);
        all.Add(new() { kind = "잉어", kg = 5.1f, hours = 302 }); Assert.That(OldFloat.News(all), Does.Contain("3마리 중 2마리"));
        all.Add(new() { kind = Species.Catfish, kg = 2, hours = 303 }); Assert.That(OldFloat.News(all), Does.Contain("모두"));
        foreach (var (kind, kg) in OldFloat.Cut) Assert.That(Species.Of(kind).haunts.Max(h => h.large), Is.GreaterThan(kg * 1.3f), kind + " of that weight is there to be caught");
    }
}
