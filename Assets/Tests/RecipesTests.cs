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
}
