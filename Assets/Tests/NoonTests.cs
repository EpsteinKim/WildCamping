using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class NoonTests
{
    static int Fine => Enumerable.Range(1, 30).First(Noon.Fine);

    [SetUp] public void Clean() => Diary.Restore(new());
    [TearDown] public void After() => Diary.Restore(new());

    [Test]
    public void OnlyAClearNoonShowsFish()
    {
        double day = Fine * 24;
        Assert.That(Noon.Open(day + 13));
        Assert.That(Noon.Open(day + 9), Is.False);
        Assert.That(Noon.Open(day + 18), Is.False);
    }

    [Test]
    public void ThePlanComesTrueByTheVeryFishThatWasSeen()
    {
        int day = Fine;
        var all = new List<Catch> { new() { kind = "산천어", kg = 0.2f, reach = Beats.Bend, hours = 20, by = "worm" } };
        Assert.That(Wishes.Choose(all, day * 24 + 7));
        Assert.That(Wishes.Of(day, all).Exists(w => w.wish.back == Noon.Plan && !w.done));
        Assert.That(Wishes.Next(Wishes.Of(day, all), day * 24 + 12).Value.Corner(day * 24 + 12), Is.EqualTo("개울 굽이에서 그림자를 먼저 보고 한 마리"));
        Noon.Saw("산천어", 0.262f, 0.226f, day * 24 + 12);
        all.Add(new() { kind = "산천어", kg = 0.1f, reach = Beats.Bend, hours = day * 24 + 12.2, by = "nymph" });
        Assert.That(Noon.Done(day, all), Is.False, "another fish");
        Noon.Scared(Fear.Line, day * 24 + 12.3);
        Assert.That(Noon.Told(day, all), Is.EqualTo("한낮 개울 굽이 바닥에서 그림자를 보았다. 30cm는 되어 보였다. 줄이 머리 위로 지나가자 달아났다."));
        all.Add(new() { kind = "산천어", kg = 0.226f, reach = Beats.Bend, hours = day * 24 + 13, by = "nymph" });
        Assert.That(Wishes.Of(day, all).Exists(w => w.wish.back == Noon.Plan && w.done));
        Assert.That(Noon.Told(day, all), Does.EndWith("낚아서 재어 보니 26cm 산천어였다."));
        Assert.That(Diary.Days(all, day * 24 + 20, 3).Last(), Does.Contain("26cm 산천어"));
    }

    [Test]
    public void EachDayHasItsOwnFish()
    {
        var spot = new Spot { waters = Waters.Stream, depth = 0.7f, hour = 12 };
        var kilos = Enumerable.Range(1, 20).Select(d => { Assert.That(Noon.Pick(d, spot, out float kg, out _), Is.Not.Null); Assert.That(kg, Is.InRange(Noon.Least, 0.4f)); return System.Math.Round(kg, 3); }).ToList();
        Assert.That(kilos.Distinct().Count(), Is.GreaterThan(14), string.Join(" ", kilos));
        Noon.Pick(5, spot, out float again, out _);
        Assert.That(System.Math.Round(again, 3), Is.EqualTo(kilos[4]), "the same all day");
    }

    [Test]
    public void OneIsToldWhatFrightenedItMost()
    {
        var f = new Fright();
        Assert.That(f.Worst, Is.EqualTo(Fear.None));
        f.Add(Fear.Steps, 0.2f); f.Add(Fear.Line, 0.6f); f.Add(Fear.Shadow, 0.3f);
        Assert.That(f.Worst, Is.EqualTo(Fear.Line));
        f.Clear();
        Assert.That(f.Worst, Is.EqualTo(Fear.None));
        Assert.That(Fright.Feet(2.4f, false), Is.EqualTo(Fear.Steps));
        Assert.That(Fright.Feet(6, false), Is.EqualTo(Fear.Run));
        Assert.That(Fright.Feet(1, true), Is.EqualTo(Fear.Wade));
        foreach (Fear why in System.Enum.GetValues(typeof(Fear)))
            if (why != Fear.None) { Assert.That(Fright.Words(why).Length, Is.LessThan(62)); Assert.That(Fright.Note(why), Is.Not.Null); }
    }

    [Test]
    public void TheCornerLeadsToThePoolAndBackToItAfterAFright()
    {
        var s = new Goals.Now { cast = true, fish = 3, ate = true, bait = true, slept = true, lit = true, noon = 1, ground = "섬 둘레" };
        Assert.That(Goals.Next(s).key, Is.EqualTo("noon"));
        s.noon = 2; Assert.That(Goals.Next(s).keys, Does.Contain("가만히"));
        s.noon = 3; Assert.That(Goals.Next(s).keys, Does.Contain("왼쪽 버튼"));
        s.noon = 4; Assert.That(Goals.Next(s).keys, Does.Contain("돌아온다"));
        s.noon = 0; Assert.That(Goals.Next(s).key, Is.Not.EqualTo("noon"));
    }
}
