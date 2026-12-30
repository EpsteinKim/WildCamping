using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class TradeTests
{
    [SetUp, TearDown] public void Clean() { Trade.Restore(null); Gear.Restore(null); }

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
        Assert.That(Trade.Worth(Barter.Fly), Is.LessThan(Of(Ware.Flies).price));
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

    [Test] public void AStepOfTheGearIsGivenAndNotOfferedWhenThereIsNoneLeft()
    {
        for (int day = 1; day < 40; day++)
        {
            Trade.Moor(day);
            for (int i = 0; i < 6; i++) Trade.Bring(Barter.Fish, 9);
            var handle = Of(Ware.Handle);
            int was = Gear.Level(Gear.Thing.Reel);
            bool left = Gear.Next(Gear.Thing.Reel) != null;
            Assert.That(Trade.Aboard(handle), Is.EqualTo(left));
            Assert.That(Trade.Take(handle), Is.EqualTo(left));
            Assert.That(Gear.Level(Gear.Thing.Reel), Is.EqualTo(was + (left ? 1 : 0)));
        }
        Assert.That(Trade.Take(Of(Ware.Blanket)), Is.True);
        Trade.Moor(99);
        Assert.That(Trade.Aboard(Of(Ware.Blanket)), Is.False, "one is enough");
        Assert.That((Trade.Take(Of(Ware.Tar)), Gear.Level(Gear.Thing.Hull)), Is.EqualTo((true, 1)));
        Trade.Moor(101);
        Assert.That(Trade.Aboard(Of(Ware.Tar)), Is.False, "the hull is done");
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
