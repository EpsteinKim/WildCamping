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

    [Test] public void FoamPartsRoundTheWholeHull()
    {
        UnityEngine.Vector3 at = new(5, 0, 5), ahead = new(0, 0.1f, 2);
        Assert.That(HullSim.Beside(new(5, 1, 6.2f), at, ahead), Is.EqualTo(0).Within(1e-4f), "over the bow");
        Assert.That(HullSim.Beside(new(6, 0, 4), at, ahead), Is.EqualTo(1).Within(1e-4f), "beside it");
        Assert.That(HullSim.Beside(new(5, 0, 8.4f), at, ahead), Is.EqualTo(2).Within(1e-4f), "before it");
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

    /// What can be had comes first, then the part a step one has learnt of is short of, then the rest.
    [Test] public void TheListBeginsWithWhatCanBeHad()
    {
        Stuff.Restore(null);
        var none = new List<Catch>();
        var many = Enumerable.Range(0, 20).Select(i => new Catch { kind = "산천어", kg = 1.2f, hours = 80 + i, where = "호수 한가운데" }).ToList();
        for (int i = 0; i < 4; i++) foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) if (Gear.Next(t) is { } s && !s.needs.Any(Stuff.Bought)) Gear.Made(t);
        Assert.That((Trade.Rank(Of(Ware.Tea), true, none), Trade.Rank(Of(Ware.Tea), false, many)), Is.EqualTo((0, 2)));
        Assert.That((Trade.Rank(Of(Ware.Tar), false, none), Trade.Rank(Of(Ware.Tar), false, many)), Is.EqualTo((2, 1)), "wanted once one knows what for");
        Stuff.Put(Food.Tar, 1);
        Assert.That(Trade.Rank(Of(Ware.Tar), false, many), Is.EqualTo(2), "one lies in the box");
        Stuff.Restore(null);
    }

    /// Bought once and never offered again; worn only by whoever has them; both are kept, and a journey from before them has neither.
    [Test] public void TheGlassesAreKeptAndSoIsWhetherTheyAreWorn()
    {
        Trade.Worn = true;
        Assert.That(Trade.Worn, Is.False, "not bought yet");
        Assert.That(DayWith(Ware.Glasses), Is.Not.Null);
        Assert.That(Trade.Take(Of(Ware.Glasses)), Is.True);
        Assert.That((Trade.Worn, DayWith(Ware.Glasses, 301)), Is.EqualTo((false, (int?)null)));
        Trade.Worn = true;
        var kept = Trade.Kept();
        Trade.Restore(null);
        Assert.That((Trade.Have(Ware.Glasses), Trade.Worn), Is.EqualTo((0, false)), "a new journey");
        Trade.Restore(kept);
        Assert.That((Trade.Have(Ware.Glasses), Trade.Worn), Is.EqualTo((1, true)));
        kept.have.RemoveRange((int)Ware.Glasses, kept.have.Count - (int)Ware.Glasses);
        Trade.Restore(kept);
        Assert.That((Trade.Have(Ware.Glasses), Trade.Worn), Is.EqualTo((0, false)), "a list from before them");
    }

    /// What a good gives, sold back as it is or made into the dearest thing it can go into with stuff that costs nothing but a walk, brings no more than it cost.
    [Test] public void NothingIsGainedByGoingRoundInACircle()
    {
        int hair = System.Math.Max(Trade.Worth(Barter.Hair), System.Math.Max(Trade.Worth(Barter.Fly), Trade.Worth(Barter.Lure))); // a tail of hair, a hook, a twig: a lure
        Assert.That(2 * hair, Is.LessThanOrEqualTo(Of(Ware.Yarn).price));
        Assert.That(2 * 2 * Trade.Worth(Barter.Fly), Is.LessThanOrEqualTo(Of(Ware.Yarn).price), "two flies when they are asked for");
        Assert.That(2 * Trade.Worth(Barter.Fly), Is.LessThan(Of(Ware.Flies).price));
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

    [Test] public void AStepOfTheGearIsCalledWhatItIsAndSoldUntilNoneIsLeft()
    {
        foreach (var good in Trade.Goods) Assert.That((good.Name, good.Does), Has.No.Null.And.No.EqualTo(""), good.ware.ToString());
        for (int step = 0, from = 1; step < 3; step++, from += 300)
        {
            Assert.That(DayWith(Ware.Handle, from), Is.Not.Null);
            var good = Of(Ware.Handle);
            Assert.That((good.Name, good.Does), Is.EqualTo((Gear.Name(Gear.Thing.Reel), Gear.Gain(Gear.Thing.Reel))));
            Assert.That((Trade.Take(good), Gear.Level(Gear.Thing.Reel)), Is.EqualTo((true, step + 1)));
        }
        Assert.That(DayWith(Ware.Handle, 1001), Is.Null, "done");
        Assert.That(DayWith(Ware.Keel, 1301), Is.Not.Null);
        Assert.That((Trade.Take(Of(Ware.Keel)), Gear.Level(Gear.Thing.Hull)), Is.EqualTo((true, 1)));
        Assert.That(DayWith(Ware.Blanket, 1601), Is.Not.Null);
        Assert.That(Trade.Take(Of(Ware.Blanket)), Is.True);
        Assert.That(DayWith(Ware.Blanket, 1901), Is.Null, "one is enough");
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

    [Test] public void WhatWasAskedForPaysDoubleOnceAndCanBeHad()
    {
        var asked = new HashSet<string>();
        for (int day = 1; day < 80; day++)
        {
            string told = Trade.Next;
            Trade.Restore(Trade.Kept());
            Trade.Moor(day, null, new() { new() { kind = "산천어", kg = 0.4f, hours = (day - 1) * 24 }, new() { kind = "강꼬치고기", kg = 4, hours = (day - 6) * 24 } }, day > 40);
            Assert.That(Trade.Asks, Is.EqualTo(told));
            asked.Add(Trade.Next);
            if (told == null || day % 2 == 0) continue; // left alone
            var (sort, kind, many) = told.Contains("산천어") ? (Barter.Fish, "산천어", 1) : told.Contains("플라이") ? (Barter.Fly, "", 2) : (Barter.Dried, "", 2);
            if (sort == Barter.Fish) Assert.That((Trade.More(sort, 0.2f, kind), Trade.More(sort, 0.4f, "붕어")), Is.EqualTo((0, 0)), "too small, another kind");
            int plain = Trade.Worth(sort, 0.4f), was = Trade.Tally;
            for (int i = 0; i < many; i++) Assert.That(Trade.Bring(sort, 0.4f, kind), Is.EqualTo(2 * plain));
            Assert.That((Trade.Asks, Trade.More(sort, 0.4f, kind), Trade.Tally), Is.EqualTo(((string)null, 0, was + 2 * plain * many)));
        }
        Assert.That(asked, Is.EquivalentTo(new[] { "말린 생선 둘", "손수 맨 플라이 둘", "300 g 넘는 산천어 하나" }), "none of a kind not met in the last days");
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
