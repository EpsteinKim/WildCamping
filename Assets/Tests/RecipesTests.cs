using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class RecipesTests
{
    readonly List<Food> bag = new();
    readonly List<Catch> all = new();
    Recipes.Now Now() => new() { have = f => bag.Count(b => b == f), all = all, whittles = true };
    [SetUp] public void Clean() { Gear.Restore(null); bag.Clear(); all.Clear(); }
    [TearDown] public void Leave() => Gear.Restore(null);

    /// Before the first fish, with the two twigs that lie there: one thing can be made, and the next stands below it.
    [Test]
    public void WhoeverComesFirstCanMakeOneThing()
    {
        bag.AddRange(new[] { Food.Twigs, Food.Twigs });
        var board = new Recipes.Board(Now());
        Assert.That((board.group, board.Picked.step.thing, board.Picked.can), Is.EqualTo((Recipes.Group.Tackle, Gear.Thing.Rest, true)));
        Assert.That(board.rows.Skip(1).All(r => !r.learnt && r.hint != ""), Is.True, "greyed, and each says how it is learnt");
        board.Step(-1);
        Assert.That(board.at, Is.EqualTo(board.rows.Count - 1), "round and round");
    }

    /// The first print asks for charcoal alone, the next for cloth too; without a fish of 25 cm it says so and asks for nothing.
    [Test]
    public void ThePrintSaysWhatIsMissing()
    {
        FishPrint.Read(null);
        Recipes.Recipe Row() => Recipes.Of(Recipes.Group.Camp, Now()).Find(r => r.key == "Print");
        Assert.That((Row().can, Row().lacks, Row().hint != ""), Is.EqualTo((false, (Food?)null, true)));
        all.Add(new Catch { kind = "잉어", kg = 5, hours = 30 });
        Assert.That((Row().can, Row().lacks), Is.EqualTo((false, (Food?)Food.Coal)));
        bag.Add(Food.Coal);
        Assert.That(Row().can, Is.True);
        FishPrint.Hang(all[0], Recipes.Prints);
        Assert.That((Row().can, Row().hint != ""), Is.EqualTo((false, true)), "the same fish is not printed twice");
        all.Add(new Catch { kind = "잉어", kg = 6, hours = 31 });
        Assert.That(Row().lacks, Is.EqualTo((Food?)Food.Sheet));
        FishPrint.Read(null);
    }

    /// Every thing with a step stands on exactly one page, and no page is longer than the paper.
    [Test]
    public void EveryThingStandsOnce()
    {
        var keys = Recipes.Groups.Select((_, g) => Recipes.Of((Recipes.Group)g, Now())).ToList();
        Assert.That(keys.All(k => k.Count is > 0 and <= 10), Is.True);
        var flat = keys.SelectMany(k => k).Select(r => r.key).ToList();
        Assert.That(flat, Is.Unique);
        foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) if (Gear.Most(t) > 0) Assert.That(flat, Does.Contain(t.ToString()));
    }

    /// What lacks stuff names it; what is as good as it gets goes to the foot and says what it does.
    [Test]
    public void WhatLacksSaysWhat()
    {
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        var line = Recipes.Of(Recipes.Group.Tackle, Now()).Find(r => r.key == "Line");
        Assert.That((line.can, line.learnt, line.lacks), Is.EqualTo((false, true, (Food?)Food.Scrap)));
        while (Gear.Next(Gear.Thing.Line) != null) Gear.Made(Gear.Thing.Line);
        var last = Recipes.Of(Recipes.Group.Tackle, Now())[^1];
        Assert.That((last.key, last.Finished, last.gain), Is.EqualTo(("Line", true, Gear.Now(Gear.Thing.Line))));
    }

    /// A thing that lacks cord leads to the cord; two are twisted at a time, the second time the hands know it, and what is in them comes back with a save.
    [Test]
    public void StuffIsMadeForTheThings()
    {
        Stuff.Restore(null);
        for (int i = 0; i < 3; i++) all.Add(new Catch { kind = "붕어", kg = 0.3f, hours = 12 });
        bag.AddRange(new[] { Food.Twigs, Food.Twigs, Food.Hair, Food.Hair });
        Recipes.Now now = new() { have = f => Stuff.Is(f) ? Stuff.Have(f) : bag.Count(b => b == f), all = all, ash = false };
        var bell = Recipes.Of(Recipes.Group.Tackle, now).Find(r => r.key == "Bell");
        Assert.That((bell.can, bell.lacks), Is.EqualTo((false, (Food?)Food.Cord)));
        var board = new Recipes.Board(now);
        board.Show(Food.Cord, now);
        Assert.That((board.Picked.key, board.Picked.can), Is.EqualTo(("Cord", true)));
        Assert.That(board.rows.Find(r => r.key == "Coal").can, Is.False, "no ashes yet");
        Stuff.Made(Food.Cord, board.Picked.step.many);
        Assert.That((Stuff.Have(Food.Cord), Stuff.Times(Food.Cord), Stuff.Spend(Food.Oil)), Is.EqualTo((3, 1, false)));
        Assert.That(Recipes.Of(Recipes.Group.Tackle, now).Find(r => r.key == "Bell").can, Is.True);
        Stuff.Spend(Food.Cord);
        Stuff.Restore(Stuff.Kept(new[] { Food.Cord, Food.Twigs }));
        Assert.That(Stuff.Have(Food.Cord), Is.EqualTo(3));
        Stuff.Restore(null);
        board.Show(Food.Leather, now);
        Assert.That((board.Picked.learnt, board.Picked.hint), Is.EqualTo((false, "1 kg이 넘는 물고기를 낚으면 가죽을 뜰 만한 껍질이 나온다")));
        all.Add(new Catch { kind = "잉어", kg = 1.4f, hours = 13 });
        bag.AddRange(new[] { Food.Scrap, Food.Scrap }); Stuff.Put(Food.Oil);
        board.Show(Food.Leather, now);
        Assert.That((board.Picked.can, board.Picked.name), Is.EqualTo((true, "생선 가죽")));
        bag.AddRange(new[] { Food.Twigs, Food.Twigs });
        foreach (bool lit in new[] { false, true })
        {
            now.fire = lit;
            var resin = Recipes.Of(Recipes.Group.Stuff, now).Find(r => r.key == "Resin");
            Assert.That((resin.can, resin.hint != ""), Is.EqualTo((lit, !lit)), "melted by a burning fire, and says so");
        }
        // Marks only when there is a whittled lure, and on the one that is tied on.
        Assert.That(Recipes.Of(Recipes.Group.Bait, now).Exists(r => r.key == "Marks"), Is.False);
        (now.lures, now.line) = (1, null); Stuff.Put(Food.Coal);
        var marks = Recipes.Of(Recipes.Group.Bait, now).Find(r => r.key == "Marks");
        Assert.That((marks.can, marks.hint != ""), Is.EqualTo((false, true)));
        now.line = Carving.Cut.Slim;
        Assert.That(Recipes.Of(Recipes.Group.Bait, now).Find(r => r.key == "Marks").can, Is.True);
        now.line = Carving.Cut.Dark;
        Assert.That(Recipes.Of(Recipes.Group.Bait, now).Find(r => r.key == "Marks").lacks, Is.EqualTo((Food?)Food.Resin));
        Stuff.Restore(null);
        foreach (var s in Gear.Stuffs) Assert.That(Gear.Steps.Count(g => g.needs.Contains(s.gives.Value)), Is.GreaterThanOrEqualTo(2), s.does);
    }
}
