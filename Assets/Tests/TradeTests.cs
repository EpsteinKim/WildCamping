using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class TradeTests
{
    [SetUp, TearDown] public void Clean() { Trade.Restore(null); Gear.Restore(null); }

    /// The parts are offered as long as a step to come takes them, lie in the box at the bench once taken, and are no longer offered when nothing needs them.
    [Test] public void ThePartsGoIntoTheBoxAndAreOfferedOnlyWhileOfUse()
    {
        Stuff.Restore(null);
        foreach (Ware w in System.Enum.GetValues(typeof(Ware))) if (Stuff.Of(w) is { } f) Assert.That((Stuff.Bought(f), Gear.Wants(f), Stuff.Name(f)), Is.EqualTo((true, true, Stuff.Name(f))).And.Not.EqualTo((true, true, (string)null)));
        Assert.That(DayWith(Ware.Tar), Is.Not.Null);
        Assert.That((Trade.Take(Of(Ware.Tar)), Stuff.Have(Food.Tar), Trade.Have(Ware.Tar)), Is.EqualTo((true, 1, 0)));
        Assert.That(DayWith(Ware.Tar, 301), Is.Null, "one is all the hull takes");
        for (int i = 0; i < 5; i++) foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) Gear.Made(t);
        Assert.That(DayWith(Ware.Brass, 601), Is.Null);
        Stuff.Restore(null);
    }

    static Trade.Good Of(Ware ware) => Trade.Goods.First(g => g.ware == ware);

    [Test] public void HeComesEverySecondOrThirdDayFirstOnTheSecond()
    {
        var days = Enumerable.Range(0, 60).Where(Visits.Comes).ToList();
        Assert.That(days[0], Is.EqualTo(1));
        for (int i = 1; i < days.Count; i++) Assert.That(days[i] - days[i - 1], Is.InRange(2, 3));
        Assert.That((Visits.Here(24 + 7.9), Visits.Here(24 + 8), Visits.Here(24 + 14.99), Visits.Here(24 + 15), Visits.Here(48 + 9)), Is.EqualTo((false, true, true, false, false)));
        Assert.That(Visits.Ahead(20, true), Is.Not.Null);
        Assert.That(Visits.Ahead(24 + 20, true), Is.Null);
        Assert.That(Visits.Ahead(24 + 16, false), Is.Null, "gone for today");
    }

    [Test] public void TheTableIsInTheOrderOfTheNumbersItIsKeptBy()
    {
        Assert.That(Trade.Goods.Select(g => (int)g.ware).OrderBy(i => i), Is.EqualTo(Enumerable.Range(0, System.Enum.GetValues(typeof(Ware)).Length)));
        Assert.That(System.Enum.GetValues(typeof(Barter)).Length, Is.EqualTo(Trade.Kept().taken.Count));
    }

    /// What a good gives, sold back as it is or made into the dearest thing it can go into with stuff that costs nothing but a walk, brings no more than it cost.
    [Test] public void NothingIsGainedByGoingRoundInACircle()
    {
        int hair = System.Math.Max(Trade.Worth(Barter.Hair), System.Math.Max(Trade.Worth(Barter.Fly), Trade.Worth(Barter.Lure))); // a tail of hair, a hook, a twig: a lure
        Assert.That(2 * hair, Is.LessThanOrEqualTo(Of(Ware.Yarn).price));
        const int asked = 2; // more for each of two flies, when they are asked for (Trade.Wishes)
        Assert.That(2 * (Trade.Worth(Barter.Fly) + asked), Is.LessThanOrEqualTo(Of(Ware.Yarn).price));
        Assert.That(Trade.Worth(Barter.Fly) + asked, Is.LessThan(Of(Ware.Flies).price));
        int most = Enumerable.Range(0, 60).Max(i => Trade.Worth(Barter.Dried) - Trade.Worth(Barter.Fish, i / 40f)); // salt only hurries what the wind does
        Assert.That(3 * most, Is.LessThanOrEqualTo(Of(Ware.Salt).price));
        Assert.That(Trade.Goods.All(g => g.price > 0));
    }

    [Test] public void OneTakesWhatOneCanPayAndNoMore()
    {
        Trade.Moor(1);
        Assert.That(Trade.Take(Of(Ware.Tea)), Is.False);
        int got = Enumerable.Range(0, 5).Sum(_ => Trade.Bring(Barter.Fish, 0.3f));
        Assert.That((got, Trade.Tally), Is.EqualTo((10, 10)));
        Assert.That(Trade.Take(Of(Ware.Tea)), Is.True);
        Assert.That((Trade.Tally, Trade.Have(Ware.Tea)), Is.EqualTo((2, 3)));
        for (int i = 0; i < 9; i++) Trade.Bring(Barter.Fish, 5);
        Assert.That(Trade.Tally, Is.EqualTo(10), "one more fish, eight at most for it");
        Assert.That(Trade.Take(Of(Ware.Tea)), Is.False, "one a visit");
        Trade.Moor(1);
        Assert.That(Trade.Room(Barter.Fish), Is.Zero, "the same visit");
        Trade.Moor(3);
        Assert.That((Trade.Room(Barter.Fish), Trade.Tally, Trade.Aboard(Of(Ware.Tea))), Is.EqualTo((6, 10, true)), "the tally stays");
        Assert.That((Trade.Spend(Ware.Tea), Trade.Spend(Ware.Salt)), Is.EqualTo((true, false)));
    }

    /// Three days' fish in the tally on a day with this aboard; null when it never comes.
    static int? DayWith(Ware ware, int from = 1)
    {
        for (int day = from; day < from + 200; day++)
        {
            if (!Visits.Comes(day)) continue;
            Trade.Moor(day);
            for (int i = 0; i < 6; i++) Trade.Bring(Barter.Fish, 9);
            if (Trade.Aboard(Of(ware))) return day;
        }
        return null;
    }

    [Test] public void AStepOfTheGearIsSoldOnlyWhenItIsTheNextOne()
    {
        Assert.That(DayWith(Ware.Handle), Is.Null, "the reel is not oiled yet");
        Gear.Made(Gear.Thing.Reel); Gear.Made(Gear.Thing.Reel);
        Assert.That(DayWith(Ware.Handle, 201), Is.Not.Null);
        Assert.That((Trade.Take(Of(Ware.Handle)), Gear.Level(Gear.Thing.Reel)), Is.EqualTo((true, 3)));
        Assert.That(DayWith(Ware.Handle, 501), Is.Null, "done");
        Assert.That(DayWith(Ware.Leather, 801), Is.Not.Null);
        Assert.That((Trade.Take(Of(Ware.Leather)), Gear.Level(Gear.Thing.Oar)), Is.EqualTo((true, 1)));
        Assert.That(DayWith(Ware.Leather, 1101), Is.Null, "the next is the long oar");
        Assert.That(DayWith(Ware.Blanket, 1401), Is.Not.Null);
        Assert.That(Trade.Take(Of(Ware.Blanket)), Is.True);
        Assert.That(DayWith(Ware.Blanket, 1701), Is.Null, "one is enough");
    }

    [Test] public void TheGoodsChangeAndSomethingRareComesNowAndThen()
    {
        var seen = new List<string>();
        int rare = 0;
        foreach (int day in Enumerable.Range(0, 60).Where(Visits.Comes))
        {
            Trade.Moor(day);
            var now = Trade.Goods.Where(g => Trade.Aboard(g)).ToList();
            Assert.That(now.Count(g => g.comes == Trade.Comes.Now), Is.EqualTo(3));
            rare += now.Count(g => g.comes == Trade.Comes.Seldom);
            seen.Add(string.Join(",", now.Select(g => g.ware)));
        }
        Assert.That((seen.Count, rare), Is.EqualTo((24, 8)));
        Assert.That(seen.Distinct().Count(), Is.GreaterThan(5));
    }

    [Test] public void WhatWasAskedForPaysMoreOnceAndLeavingItCostsNothing()
    {
        var sorts = new[] { Barter.Dried, Barter.Fish, Barter.Fly };
        Trade.Moor(1);
        Assert.That((Trade.Asks, Trade.Next), Is.EqualTo(((string)null, Trade.Next)).And.Not.EqualTo(((string)null, (string)null)));
        for (int day = 3; day < 40; day++)
        {
            string told = Trade.Next;
            Trade.Restore(Trade.Kept());
            Trade.Moor(day);
            Assert.That(Trade.Asks, Is.EqualTo(told));
            Assert.That(Trade.Next, Is.Not.EqualTo(told));
            var sort = sorts.Single(s => Trade.More(s, 1) > 0);
            int plain = Trade.Worth(sort, 1), more = Trade.More(sort, 1), was = Trade.Tally;
            if (day % 2 == 0) continue; // left alone
            Assert.That((Trade.Bring(sort, 1), Trade.Bring(sort, 1), Trade.Asks, Trade.More(sort, 1)), Is.EqualTo((plain + more, plain + more, (string)null, 0)));
            Assert.That(Trade.Tally, Is.EqualTo(was + 2 * (plain + more)));
        }
    }

    [Test] public void TallyAndStockSurviveTheSaveAndOldSaves()
    {
        Trade.Moor(4);
        for (int i = 0; i < 6; i++) Trade.Bring(Barter.Fish, 1);
        Trade.Take(Of(Ware.Salt));
        Assert.That((Trade.Tell(false), Trade.Tell(false), Trade.Tell(true)), Is.EqualTo((true, false, true)));
        var kept = Trade.Kept();
        Trade.Restore(null);
        Assert.That((Trade.Tally, Trade.Have(Ware.Salt)), Is.EqualTo((0, 0)), "a journey from before he came");
        Trade.Restore(kept);
        Trade.Moor(4);
        Assert.That((Trade.Tally, Trade.Have(Ware.Salt), Trade.Aboard(Of(Ware.Salt)), Trade.Room(Barter.Fish), Trade.Tell(true)), Is.EqualTo((21, 3, false, 0, false)));
        Trade.Restore(new Trade.Book { tally = -5, sold = new List<int> { 1 }, taken = null, have = new List<int> { -2 } });
        Assert.That((Trade.Tally, Trade.Have(Ware.Yarn), Trade.Have(Ware.Tar), Trade.Room(Barter.Hair)), Is.EqualTo((0, 0, 0, 2)));
    }
}
