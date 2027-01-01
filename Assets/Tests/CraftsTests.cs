using UnityEngine;
using System.Collections.Generic;
using System.Linq;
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
        Assert.That(Crafts.Next(s).words, Does.Contain("작업대"));
        told.Add("laid float");
        Assert.That(Next(s), Is.Null);
    }

    /// Who strikes well never missed three bites, and never heard of the rest: the second evening tells of it. And noon has the bed.
    [Test]
    public void TheSecondDayTellsOfTheBellAndOfNoon()
    {
        told.Add("gear"); told.Add("craft Rest");
        var s = Now();
        (s.evening, s.fork) = (true, true);
        Assert.That(Crafts.Next(s).words, Does.Contain("방울").And.Contain("F").And.Length.LessThan(62));
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        s.nap = true;
        Assert.That(Crafts.Next(s).words, Does.Contain("침낭").And.Length.LessThan(62));
    }

    /// A seat for the water once one has waited beside a rod; the next step of a thing made, as soon as its stuff is there, once.
    [Test]
    public void TheSeatAndTheNextStepAreTold()
    {
        for (int i = 0; i < 5; i++) all.Add(new Catch { kind = "붕어" + i, kg = 0.3f, hours = 12 });
        foreach (var k in new[] { "gear", "craft Grip", "craft Loops", "craft Sign", "craft Spoon" }) told.Add(k);
        var s = Now();
        s.stool = true;
        Assert.That(Crafts.Next(s).words, Does.Contain("통나무를 보고 F"));
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        Gear.Made(Gear.Thing.Line);
        bag.Add(Food.Scrap);
        Assert.That(Next(s), Is.Null);
        bag.Add(Food.Oil);
        Assert.That(Crafts.Next(s).words, Does.StartWith("줄에 기름 한 번 더 먹이기도 할 수 있습니다").And.Length.LessThan(62));
        told.Add(Next(s));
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
        s.ate = s.whittle = true;
        Assert.That(Next(s), Is.EqualTo("whittle"));
        Assert.That(Crafts.Next(s).words.Length, Is.LessThan(62));
        told.Add("whittle");
        Assert.That(Next(s), Is.EqualTo("gear"));
        s.whittle = false;
        told.Add("gear");
        Assert.That(Next(s), Is.Null, "nothing else learnt");
        bag.Add(Food.Scrap);
        Assert.That(Crafts.Next(s).words, Does.Contain("작업대를 보고 E").And.Not.Contain("Tab"));
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        told.Clear(); Gear.Made(Gear.Thing.Line);
        Assert.That(Next(s), Is.Null, "made: known");
        (s.bag, s.small) = (2, true);
        Assert.That(Next(s), Is.EqualTo("drying"));
    }

    /// What can be made now is told of once a day at most, on later days too for as long as it waits.
    [Test]
    public void WhatCanBeMadeIsToldOnceADay()
    {
        for (int i = 0; i < 2; i++) all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        foreach (var k in new[] { "gear", "craft Grip", "craft Rest", Crafts.Ready(Gear.Thing.Line) }) told.Add(k);
        bag.Add(Food.Scrap);
        var s = Now();
        Assert.That(Next(s), Is.Null, "told today already");
        s.day = 1;
        Assert.That(Crafts.Next(s).words, Does.Contain("줄").And.Contain("작업대").And.Length.LessThan(62));
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        s.day = 2;
        Assert.That(Next(s), Is.EqualTo(Crafts.Today(2)));
    }

    /// Three days of one who makes nothing: silence on the first evening, then one thing named in each part of a day, what is only to be looked at not among them. One who makes what was named hears of the next at once.
    [Test]
    public void OneThingToMakeIsNamedInEachPartOfADay()
    {
        var named = new List<string>();
        for (int i = 2; i < 12; i++) // from the first evening to the fourth day's
        {
            var s = Now();
            (s.day, s.part, s.first) = (i / 3, i % 3, i == 2);
            for (int k = 0; k < 2; k++) all.Add(new Catch { kind = "붕어" + i, kg = 0.5f, hours = s.day * 24 + 7 + 7 * s.part, where = i > 4 ? "호수 한가운데" : "호숫가" });
            int was = named.Count;
            while (Crafts.Next(s).key is { } key) { named.Add(key); told.Add(key); foreach (var mark in Crafts.Marks(key, s.day, s.part)) told.Add(mark); }
            Assert.That(named.Count - was, Is.EqualTo(s.first ? 0 : 1), string.Join(", ", named));
        }
        Assert.That(named[0], Is.EqualTo("gear"));
        Assert.That(named, Has.None.EqualTo("craft Sign").And.None.EqualTo("craft Woodfish").And.Member("craft Lantern"));
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) if (told.Contains(Crafts.Key(t))) Gear.Made(t);
        var next = Now();
        (next.day, next.part) = (3, 2);
        Assert.That(Next(next), Does.StartWith("craft "));
    }

    /// The stuff for the seat's pad says nothing to one who has no seat.
    [Test]
    public void NothingIsReadyForWhatIsNotThereYet()
    {
        all.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 21 });
        bag.AddRange(new[] { Food.Feather, Food.Hair, Food.Hair });
        Assert.That(Next(Now()), Is.Not.EqualTo("ready Seat"));
        told.Add("seat set");
        Assert.That(Next(Now()), Is.EqualTo("ready Seat"));
    }

    /// Mushrooms lead to the pot, three baits by the water to a handful thrown: each once, not without what it takes.
    [Test]
    public void SoupAndChumAreToldOnce()
    {
        for (int i = 0; i < 3; i++) all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        told.Add("gear"); told.Add("craft Grip"); told.Add("craft Spoon");
        var s = Now();
        bag.Add(Food.Mushroom);
        Assert.That(Crafts.Next(s).words, Does.Contain("냄비에 물을 떠"), "the words the guide marks the pot by");
        told.Add(Next(s));
        Assert.That(Next(s), Is.Null);
        bag.AddRange(new[] { Food.Worm, Food.Worm });
        Assert.That(Next(s), Is.Null, "two are kept for the hook");
        bag.Add(Food.Hopper);
        s.shore = false;
        Assert.That(Next(s), Is.Null);
        s.shore = true;
        Assert.That(Next(s), Is.EqualTo("chum how"));
        told.Add("chum how");
        Assert.That(Next(s), Is.Null);
    }

    /// On the first morning drying waits for the trader, who wants the same fish, and the handful of bait for eleven o'clock; whoever never barters hears of both in the evening.
    [Test]
    public void TheFirstMorningIsNotCrowded()
    {
        for (int i = 0; i < 2; i++) all.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 20 });
        told.Add("gear"); told.Add("craft Grip"); told.Add("craft Float");
        bag.AddRange(new[] { Food.Worm, Food.Worm, Food.Worm });
        var s = Now();
        (s.day, s.bag, s.small) = (1, 2, true);
        Assert.That(Next(s), Is.Null);
        s.part = 1; Assert.That(Next(s), Is.Null);
        s.part = 2; Assert.That(Next(s), Is.EqualTo("drying"));
        told.Add("trader");
        s.part = 0; Assert.That(Next(s), Is.EqualTo("drying"));
        told.Add("drying");
        Assert.That(Next(s), Is.Null, "one thing, not two");
        s.part = 1; Assert.That(Next(s), Is.EqualTo("chum how"));
    }

    /// Two short sentences at most, in one voice.
    [Test]
    public void EveryLineIsShortAndPolite()
    {
        for (int i = 0; i < 10; i++) all.Add(new Catch { kind = i % 2 == 0 ? "붕어" : "빙어", kg = 2, hours = 23, where = "호수 한가운데" });
        told.Add("laid float");
        for (int stuffed = 0; stuffed < 2; stuffed++)
        {
            if (stuffed == 1) { told.RemoveWhere(k => k.StartsWith("craft") || k == "gear"); foreach (Food f in System.Enum.GetValues(typeof(Food))) for (int i = 0; i < 3; i++) bag.Add(f); }
            var s = Now();
            (s.full, s.bag, s.small) = (true, 2, true);
            int n = 0;
            for (; Crafts.Next(s) is { key: { } key, words: var words } && n < 30; n++)
            {
                told.Add(key);
                Assert.That(words.Length, Is.LessThan(62), words);
                foreach (var part in words.Split(". ")) Assert.That(part, Does.EndWith("니다").Or.EndWith("세요"), words);
            }
            Assert.That(n, Is.GreaterThan(4).And.LessThan(30));
        }
    }

    /// A full pouch says what goes out of it and how: never feathers while there is anything else.
    [Test]
    public void AFullPouchSaysWhatToDo()
    {
        var full = Enumerable.Repeat(Food.Feather, 7).Concat(Enumerable.Repeat(Food.Twigs, 5)).ToList();
        Assert.That(Crafts.Full(full), Does.Contain("잔가지는 모닥불에"));
        Assert.That(Crafts.Full(full.Take(7).ToList()), Does.Contain("작업대"));
        foreach (Food f in System.Enum.GetValues(typeof(Food))) Assert.That(Crafts.Full(new[] { f }).Length, Is.LessThan(62));
    }

    /// What is said when a thing is made (Making.Finish) parts into two rows, at a space, neither so long that it crosses the screen.
    [Test]
    public void ResultsPartInTwo()
    {
        Gear.Restore(null);
        foreach (var step in Gear.Steps)
        {
            string text = $"{step.done}. {Gear.Gain(step.thing)}";
            int cut = PadMap.Middle(text);
            Assert.AreEqual(' ', text[cut], text);
            Assert.LessOrEqual(Mathf.Max(cut, text.Length - cut - 1), 62, text);
            Gear.Made(step.thing);
        }
        Gear.Restore(null);
    }
}
