using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class ElderTests
{
    const string Kind = "무지개송어";
    [SetUp, TearDown] public void Clean() { DayCloth.Read(null); Diary.Seen.Clear(); }

    static Wishes.Wish? Wish(int day, List<Catch> all)
    {
        Wishes.Choose(all, day * 24 + 4.2);
        var today = Wishes.Of(day, all).Select(w => w.wish).ToList();
        Assert.That(today.Count(w => w.Hunt || w.Old), Is.LessThan(2), "never two at once");
        return today.Exists(w => w.Old) ? today.Find(w => w.Old) : null;
    }

    /// Seen, it is a wish the next day and every third after; frightened, wants more distance; lost, waits its two days and says what to do otherwise; let go, a month; kept, never again.
    [Test]
    public void TheOldFishIsAWishNowAndThen()
    {
        var all = new List<Catch> { new() { kind = "피라미", kg = 0.03f, hours = 8, reach = Beats.Bend } };
        Diary.Saw("glimpse 잉어", 30);
        Assert.That(Wish(1, all), Is.Null, "nobody has seen it");
        Diary.Saw("old " + Kind, 24 + 18.5);
        var first = Wish(2, all).Value;
        Assert.That(first.Words, Is.EqualTo("저녁에 쓰러진 전나무 끝에서 루어로 큰 무지개송어 노리기. 살며시 내려놓는다"));
        Assert.That((first.Corner(2 * 24 + 18), first.Rig, first.Plan, Elders.Care(first.Step)), Is.EqualTo(("쓰러진 전나무 끝에서 큰 무지개송어 노리기", "루어로", "저녁에 쓰러진 전나무 끝에서 루어로 큰 무지개송어 노리기", (string)null)));
        Assert.That((Wish(3, all), Wish(4, all)), Is.EqualTo(((Wishes.Wish?)null, (Wishes.Wish?)null)), "not every day");
        Elders.Tried(Kind, Elders.Near, 4 * 24 + 18);
        Assert.That(Wish(5, all)?.Step, Is.EqualTo("열 걸음 떨어져 던진다"));

        string Said(double clock) => Wishes.Next(Wishes.Of(5, all), clock)?.back ?? "";
        Assert.That(Said(5 * 24 + 17.9), Does.Contain("큰 "));
        Diary.Saw($"old {Kind} on", 5 * 24 + 18);
        Assert.That(Said(5 * 24 + 18.2), Does.Not.Contain("큰 "), "gone for today");
        Assert.That((Elders.Over(Kind, 5 * 24 + 18.2), Elders.Over(Kind, 6 * 24 + 5)), Is.EqualTo(("오늘은 놓쳤다", (string)null)));
        Returns.Lost(Kind, Beats.Shore, "lure", "", 2.6f, Returns.How.Broke, all, 5 * 24 + 18.1);
        Assert.That(Returns.Open(all, 5 * 24 + 19), Is.Empty, "it has lines of its own");
        Assert.That(Elders.After(Kind, all, 5 * 24 + 19), Is.EqualTo("한 번 혼난 놈은 이틀은 나오지 않는다. 8일째 저녁에 다시 갈 것. 달아날 때는 감지 말 것."));
        Assert.That(Wish(6, all), Is.Null);
        Assert.That(Elders.Care(Wish(7, all)?.Step), Is.EqualTo("달아나면 손을 뗀다"));
        Assert.That((Wish(7, all) != null, Wishes.Next(Wishes.Of(7, all), 7 * 24 + 18.5)?.Old == true), Is.EqualTo((true, true)), "still the only one, and spoken of again");

        Diary.Saw($"old {Kind} on", 7 * 24 + 18);
        all.Add(new Catch { kind = Kind, kg = 2.6f, hours = 7 * 24 + 18.2, reach = Beats.Shore, released = true });
        Assert.That(Wishes.Of(7, all).Single(w => w.wish.Old).done, Is.True);
        Assert.That(Elders.After(Kind, all, 8 * 24), Does.Contain("한 달"));
        for (int day = 8; day < 37; day++) Assert.That(Wish(day, all), Is.Null, $"day {day}");
        Assert.That(Wish(37, all), Is.Not.Null, "back at its lie");
        Diary.Saw($"old {Kind} on", 37 * 24 + 18);
        all.Add(new Catch { kind = Kind, kg = 2.9f, hours = 37 * 24 + 18.2, reach = Beats.Shore });
        for (int day = 38; day < 80; day++) Assert.That(Wish(day, all), Is.Null, $"kept, day {day}");
        Assert.That(Elders.After(Kind, all, 80 * 24), Is.Null);
    }

    /// After the dawn's named one the next that has a name, not just any fish; before it, and with nothing else, as it was.
    [Test]
    public void AfterItsHourTheNextNamedOneIsSpokenOf()
    {
        Wishes.Wish dawn = new(Beats.Pool, "열목어", "nymph", "새벽", "님프로 뛰어오르던 놈 노리기"), any = new(Beats.Bend, null, null), late = new(Beats.Wood, "붕어", null, "저녁");
        string At(double hour, params Wishes.Wish[] some) => Wishes.Next(some.Select(w => (w, false)).ToList(), hour)?.place;
        Assert.That((At(5, any, late, dawn), At(9, any, late, dawn), At(9, any, late), At(9, any, dawn)), Is.EqualTo((Beats.Pool, Beats.Wood, Beats.Bend, Beats.Bend)));
    }
}
