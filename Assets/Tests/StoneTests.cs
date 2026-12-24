using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class StoneTests
{
    static FireSim Fire(float seconds, int logs = 4)
    {
        var fire = new FireSim { Slab = true };
        for (int i = 0; i < logs; i++) fire.Add();
        fire.Light();
        fire.Tick(seconds);
        return fire;
    }

    [Test]
    public void ItHeatsSlowlyAndStaysHotAfterTheFlames()
    {
        Assert.That(Fire(20).SlabHeat, Is.LessThan(100));
        Assert.That(Fire(150).SlabHeat, Is.InRange(160, 290));
        var fire = Fire(150);
        while (fire.Flame > 0.05f) fire.Tick(1);
        Assert.That(fire.SlabHeat, Is.GreaterThan(150), "the flames are gone, it still cooks");
        fire.Tick(3000);
        Assert.That(fire.SlabHeat, Is.LessThan(20));
    }

    [Test]
    public void WaterHoldsItBackAndRainCoolsIt()
    {
        Assert.That(Fire(0.1f).SlabWet, Is.GreaterThan(0.2f), "damp from the shore");
        Assert.That(Fire(150).SlabWet, Is.Zero);
        var fire = Fire(150);
        float dry = fire.SlabHeat;
        fire.Rain = 1;
        fire.Tick(60);
        Assert.That(fire.SlabWet, Is.GreaterThan(0.1f));
        Assert.That(fire.SlabHeat, Is.LessThan(dry * 0.75f));
    }

    static Platter.Piece Cook(float stone, float first, float second, Platter on = null, Food food = Food.Fish, float kg = 0.15f, float step = 1 / 60f)
    {
        on ??= new Platter();
        var piece = new Platter.Piece { food = food, kg = kg, slot = on.Free(false) };
        on.pieces.Add(piece);
        for (float t = 0; t < first; t += step) on.Tick(step, stone);
        piece.turned = true;
        for (float t = 0; t < second; t += step) on.Tick(step, stone);
        Debug.Log($"{food} {kg} kg on {stone} C, {first} and {second} s: right {piece.right.Cooked:0.00}/{piece.right.Brown:0.00} left {piece.left.Cooked:0.00}/{piece.left.Brown:0.00} {piece.Sim.Is}");
        return piece;
    }

    [Test]
    public void BothSidesNeedTheirTime()
    {
        Assert.That(Cook(220, 60, 60).Sim.Is, Is.EqualTo(Doneness.Right));
        Assert.That(Cook(220, 60, 60, kg: 0.05f, food: Food.Mushroom).Sim.Is, Is.EqualTo(Doneness.Right));
        Assert.That(Cook(220, 60, 2).Sim.Is, Is.EqualTo(Doneness.Raw));
        Assert.That(Cook(220, 160, 60).Sim.Is, Is.EqualTo(Doneness.Burnt));
        Assert.That(Cook(70, 90, 90).Sim.Is, Is.EqualTo(Doneness.Raw), "a lukewarm stone cooks nothing");
        Assert.That(Cook(220, 60, 60, step: 1 / 25f).right.Brown, Is.EqualTo(Cook(220, 60, 60, step: 1 / 120f).right.Brown).Within(0.03f));
    }

    static Platter.Piece Done(string kind, float cooked, float kg = 0.4f) => new()
    {
        food = Food.Fish, kind = kind, kg = kg,
        left = new CookingSim.Side { Wet = 0, Cooked = cooked, Brown = 0.8f, Temperature = 80 },
        right = new CookingSim.Side { Wet = 0, Cooked = cooked, Brown = 0.8f, Temperature = 80 },
    };

    [Test]
    public void HalfRawIsNotEaten()
    {
        Assert.That(Done("쏘가리", 0.6f).Edible, Is.False);
        Assert.That(Done("쏘가리", 0.8f).Edible);
    }

    [Test]
    public void EachKindTastesOfItself()
    {
        Flavour.Tasted.Clear();
        var on = new Platter();
        var carp = Done("잉어", 1.0f);
        on.pieces.Add(carp);
        Assert.That(on.Taste(carp), Does.Contain("흙내"), "a carp cooked only just still tastes of the bottom");
        Assert.That(Flavour.Tasted, Does.Not.Contain("잉어"));
        carp.garlic = true;
        Assert.That(on.Taste(carp), Does.Not.Contain("흙내"), "wild garlic takes it away");
        Assert.That(on.Taste(Done("잉어", 1.5f)), Does.StartWith("잉어는"), "and so does long cooking");
        Assert.That(on.Taste(Done("쏘가리", 1.0f)), Does.StartWith("쏘가리는 살이 희고 달다"));
        Assert.That(Flavour.Tasted, Is.EquivalentTo(new[] { "잉어", "쏘가리" }));
        Assert.That(on.Taste(Done("빙어", 1.0f, 0.02f)), Does.Contain("통째로"));
        Assert.That(on.Warms(Done("메기", 1)), Is.GreaterThan(on.Warms(Done("쏘가리", 1))), "an oily fish keeps one warm longer");
        Assert.That(on.Taste(Done("", 1)), Does.Contain("결대로"), "a kind without a line keeps the old words");
        Flavour.Tasted.Clear();
    }

    [Test]
    public void HerbsGiveTheirTasteToWhatLiesBesideThem()
    {
        var on = new Platter();
        on.pieces.Add(new Platter.Piece { food = Food.Garlic, kg = 0.05f, slot = 5 });
        var fish = Cook(220, 60, 60, on);
        Assert.That(fish.garlic && !fish.berries);
        Assert.That(on.Taste(fish), Does.Contain("비린내가 하나도 없다"));
        for (int i = 0; i < 60; i++) on.Tick(1, 60); // off the heat nothing more happens to the herbs
        Assert.That(on.Taste(fish), Does.Contain("비린내"));
        on.Eat(fish);
        Assert.That(on.pieces, Is.Empty, "the herbs go with the last piece");
    }

    [Test]
    public void AWholeFishTakesARow()
    {
        var on = new Platter();
        on.pieces.Add(new Platter.Piece { slot = 1 });
        Assert.That(on.Free(false), Is.EqualTo(0));
        Assert.That(on.Free(true), Is.EqualTo(2));
        on.pieces.Add(new Platter.Piece { slot = 2, whole = true });
        Assert.That(on.At(3), Is.SameAs(on.At(2)));
        on.pieces.Add(new Platter.Piece { slot = 4 });
        Assert.That(on.Free(true), Is.EqualTo(-1));
        Assert.That(on.Free(false), Is.EqualTo(0));
    }

    [Test]
    public void ASaveBringsItBackAndAnOldOneHasItWaiting()
    {
        var fire = Fire(120);
        var again = new FireSim();
        again.Restore(JsonUtility.FromJson<FireSim.State>(JsonUtility.ToJson(fire.Keep())));
        Assert.That(again.Slab && Mathf.Abs(again.SlabHeat - fire.SlabHeat) < 0.1f);
        again.Restore(new FireSim.State { lit = true, flame = 1 });
        Assert.That(!again.Slab && again.SlabHeat < 20);

        var on = new Platter();
        Cook(220, 40, 10, on);
        var back = JsonUtility.FromJson<Platter>(JsonUtility.ToJson(on));
        Cook(220, 0, 0, back); // a second one beside it
        Assert.That(back.pieces.Count, Is.EqualTo(2));
        Assert.That(back.pieces[0].Sim.Right.Brown, Is.EqualTo(on.pieces[0].right.Brown).Within(1e-3f));
        back.Tick(1, 220);
        Assert.That(back.pieces[0].left.Cooked, Is.GreaterThan(on.pieces[0].left.Cooked), "the loaded piece goes on cooking");
    }
}
