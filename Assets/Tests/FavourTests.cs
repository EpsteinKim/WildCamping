using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class FavourTests
{
    [SetUp, TearDown] public void Clean() { Favours.Restore(null); Diary.Seen.Clear(); Deeds.Restore(null); }

    const double Third = 3 * 24 + 9, Next = 6 * 24 + 9;
    static Favours.Held Bag(params (float, string)[] fish) => new() { fish = fish.ToList() };
    static void Opened(string key) => Favours.Restore(new() { open = key, asked = Third });
    static Catch Fish(string kind, float kg, double hours, string reach) => new() { kind = kind, kg = kg, hours = hours, reach = reach, by = "float" };

    /// Asked from the second visit on, one at a time; another only at a later visit, and what was laid aside comes round again after all the rest.
    [Test] public void OneAtATimeAndNoneIsLost()
    {
        var all = new List<Catch>();
        Assert.That(Favours.Due(24 + 9, true), Is.False);
        Assert.That(Favours.Due(Third, true));
        var first = Favours.Ask(Third, true, all);
        Assert.That((Favours.Due(Third, true), Favours.Other(Third + 1, true), Favours.Other(Next, true)), Is.EqualTo((false, false, true)));
        var met = new List<string> { first.key };
        for (int i = 1; i < Favours.All.Count; i++) met.Add(Favours.Ask(Next + i * 48, true, all).key);
        Assert.That(met.Distinct().Count(), Is.EqualTo(Favours.All.Count), "each before any comes again");
        Assert.That(Favours.Ask(Next + 480, true, all).key, Is.EqualTo(first.key));
        Favours.Thank(Next + 481, all);
        Assert.That((Favours.Open, Favours.Due(Next + 482, true), Favours.Due(Next + 528, true)), Is.EqualTo(((Favours.Favour)null, false, true)));
        Favours.Restore(null);
        for (int i = 0; i < 20; i++) Assert.That(Favours.Ask(Third + i * 48, false, all).sort, Is.Not.EqualTo(Favours.Sort.Smoked), "not before there is a smoker");
    }

    /// Every one of them can be had somewhere, and what it is seen by is what was asked for.
    [Test] public void EachIsReadOffWhatOneHas()
    {
        var all = new List<Catch> { Fish("붕어", 0.3f, 80, Beats.Shore), Fish("붕어", 0.4f, 81, Beats.Wood) };
        Opened("wood");
        Assert.That((Favours.Ready(Bag((0.3f, "붕어")), all), Favours.Ready(Bag((0.3f, "붕어"), (0.4f, "붕어")), all)), Is.EqualTo((false, true)), "of that water");
        Assert.That(Favours.Fish(Favours.Open, Bag((0.3f, "붕어"), (0.4f, "붕어")), all).Single().kg, Is.EqualTo(0.4f));
        Opened("smelt");
        Assert.That((Favours.Ready(Bag((0.01f, "빙어")), all), Favours.Ready(Bag((0.01f, "빙어"), (0.02f, "빙어")), all)), Is.EqualTo((false, true)));
        Opened("journey");
        Assert.That((Favours.Ready(new() { smoked = { "붕어" }, dried = { "곤들매기" } }, all), Favours.Ready(new() { smoked = { "붕어", "곤들매기" } }, all)), Is.EqualTo((false, true)));
        Opened("lenok");
        Assert.That((Favours.Ready(new(), all), Favours.Ready(new() { prints = { "열목어" } }, all)), Is.EqualTo((false, true)));
        Opened("deep");
        Assert.That(Favours.Ready(new(), all), Is.False);
        all.Add(Fish("무지개송어", 1, 96 + 1, Beats.Drop)); // after midnight is night too
        Assert.That(Favours.Ready(new(), all));
        foreach (var f in Favours.All)
        {
            Opened(f.key);
            double dawn = Enumerable.Range(4, 200).Select(d => d * 24 + 4.5).First(t => !f.risen || Spate.At(t) >= Wise.Spate);
            // The chars come under the fall only on the small land (Species.CharsUnderTheFall).
            if (f.kind != "곤들매기") Assert.That(Favours.Wish(new(), dawn).Any(w => Wishes.Able(w, dawn)), f.key);
            Assert.That(f.gift == Favours.Gift.Story, Is.EqualTo(f.story != null), f.key);
            Assert.That(new[] { f.asks, f.thanks, f.want, f.heard, f.story ?? "" }.All(s => !s.Contains('\u00b7')));
        }
    }

    /// It is a wish of the day it was asked on, goes with it, and is no more once such a fish is caught; the notes say where one was met.
    [Test] public void TheDayNamesItAndTheNotesHelp()
    {
        var all = new List<Catch>();
        Favours.Ask(Third, true, all);
        Assert.That(Wishes.Of(3, all).Single().wish.Words, Is.EqualTo("잠긴 나무에서 상인이 찾는 한 마리 낚기"));
        Assert.That(Favours.Lines(new(), all, Third).Single(), Does.Contain("줄기 사이").And.Contain("상인이 와 있다"));
        all.Add(Fish("붕어", 0.4f, Third + 9, Beats.Wood));
        Assert.That(Wishes.Of(3, all).Single().done);
        Assert.That(Favours.Wish(all, Third + 24), Is.Empty);
        Assert.That(Favours.Lines(new(), all, Third + 10).Single(), Does.Contain("4일째 저녁에 잠긴 나무에서 찌로 낚았다").And.Contain("상인은 7일째 아침에 다시 온다"));
        Favours.Ask(Next, true, all);
        Assert.That(Wishes.Of(6, all).Count(w => w.wish.Asked), Is.LessThanOrEqualTo(1));
        Favours.Thank(Next + 1, all);
        Assert.That(Wishes.Of(6, all).Any(w => w.wish.Asked), Is.False);
    }

    /// What is given stays: thread for a ring, seeds for three bowls, a story on its water's page. A save from before, or a spoilt one, opens.
    [Test] public void WhatIsGivenIsKept()
    {
        var all = new List<Catch>();
        foreach (var key in new[] { "lenok", "journey", "whiskers", "smelt" })
        {
            var book = Favours.Kept(); (book.open, book.asked) = (key, Third); Favours.Restore(book);
            Favours.Thank(Third, all);
        }
        Favours.Restore(Favours.Kept());
        Assert.That((Deeds.Next(all), Deeds.Of("gift lenok"), Favours.Ochre, Favours.Story(Beats.Shore) != null, Favours.Story(Beats.Wood)), Is.EqualTo(("gift lenok", Deeds.Dye.Yellow, true, true, (string)null)));
        Assert.That(new[] { 1, 2, 3, 4 }.Select(_ => Favours.Season("맛")).Count(s => s.Contains("들깨")), Is.EqualTo(3));
        Assert.That(Favours.On(3).Count(), Is.EqualTo(4));
        Favours.Restore(new() { open = "nobody", seeds = 99, given = new() { null, new() { key = "x" } }, aside = null });
        Assert.That((Favours.Open, Favours.Seeds, Favours.Thanked.Count, Favours.Ochre), Is.EqualTo(((Favours.Favour)null, 3, 0, false)));
    }

    /// The kind asked for is printed before a longer fish.
    [Test] public void ThePrintAskedForComesFirst()
    {
        FishPrint.Read(null);
        var all = new List<Catch> { Fish("잉어", 5, 80, Beats.Wood), Fish(Species.Catfish, 0.6f, 81, Beats.Wood) };
        Assert.That(FishPrint.Next(all)?.kind, Is.EqualTo("잉어"));
        Opened("whiskers");
        Assert.That(FishPrint.Next(all)?.kind, Is.EqualTo(Species.Catfish));
        FishPrint.Hang(all[1]);
        Assert.That(FishPrint.Next(all)?.kind, Is.EqualTo("잉어"));
        FishPrint.Read(null);
    }
}
