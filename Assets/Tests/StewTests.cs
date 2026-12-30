using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class StewTests
{
    static FireSim Fire()
    {
        var fire = new FireSim();
        for (int i = 0; i < 4; i++) fire.Add();
        fire.Light();
        fire.Tick(90);
        return fire;
    }

    /// A full pot hanging with its bottom `up` metres above the coals.
    static StewSim Hang(float up, float seconds, params Food[] foods)
    {
        var pot = new StewSim();
        pot.Fill();
        foreach (var f in foods) Assert.That(pot.Add(f));
        pot.Tick(seconds, Fire().HeatAt(Vector3.up * up, Vector3.down));
        Debug.Log($"{up} m {seconds} s: {pot.temperature:0} C, boil {pot.Boil:0.00}, water {pot.water:0.00}, {pot.Colour}, {pot.Taste()}");
        return pot;
    }

    /// Into the thermos goes tea, or a soup that is done; not one with raw fish in it.
    [Test]
    public void SoupGoesIntoTheThermosOnceItIsDone()
    {
        var pot = new StewSim();
        pot.Fill();
        pot.Add(Food.Fish, "붕어");
        for (int i = 0; i < 2000 && pot.temperature < 80; i++) pot.Tick(1, 200);
        Assert.That((pot.Edible, pot.Pours), Is.EqualTo((false, false)));
        for (int i = 0; i < 300 && !pot.Edible; i++) pot.Tick(1, 200);
        Assert.That((pot.Tea, pot.Pours), Is.EqualTo((false, true)));
    }

    [Test]
    public void AHalfRoastedFishGoesOnInThePot()
    {
        StewSim After(float was)
        {
            var pot = new StewSim();
            pot.Fill();
            Assert.That(pot.Add(Food.Fish, "", was));
            pot.Tick(40, Fire().HeatAt(Vector3.up * 0.45f, Vector3.down));
            return pot;
        }
        float raw = After(0).pieces[0].cooked, half = After(0.6f).pieces[0].cooked;
        Assert.That(half, Is.GreaterThan(raw + 0.5f), $"raw {raw:0.00}, from half roasted {half:0.00}");
    }

    [Test]
    public void TheStewTastesOfTheFishInIt()
    {
        StewSim With(float seconds, params (Food food, string kind)[] what)
        {
            var pot = new StewSim();
            pot.Fill();
            foreach (var (food, kind) in what) Assert.That(pot.Add(food, kind));
            pot.Tick(seconds, Fire().HeatAt(Vector3.up * 0.45f, Vector3.down));
            Debug.Log($"{seconds} s, fish cooked {pot.pieces.Where(p => p.food == Food.Fish).Select(p => p.cooked).DefaultIfEmpty().Max():0.00}: {pot.Taste()}");
            return pot;
        }
        var carp = With(150, (Food.Fish, "잉어"));
        Assert.That(carp.pieces[0].cooked, Is.InRange(0.8f, 1.6f));
        Assert.That(carp.Taste(), Does.Contain("흙내"));
        Assert.That(With(150, (Food.Fish, "잉어"), (Food.Garlic, "")).Taste(), Does.Not.Contain("흙내"));
        var simmered = With(195, (Food.Fish, "잉어"));
        Assert.That(simmered.pieces[0].cooked, Is.InRange(1.6f, 2.2f));
        Assert.That(simmered.Taste(), Does.Not.Contain("흙내"));
        Assert.That(With(150, (Food.Fish, "곤들매기")).Taste(), Does.StartWith("곤들매기가 기름을 내어"));
        Assert.That(With(150, (Food.Fish, "쏘가리"), (Food.Fish, "산천어")).Taste(), Does.StartWith("쏘가리와 산천어가"));
        Assert.That(With(150, (Food.Fish, "")).Taste(), Does.Contain("호수 냄새"), "a fish of no known kind tastes as before");
    }

    [Test] public void LowBoilsHard() => Assert.That(Hang(0.3f, 150).Boil, Is.GreaterThan(0.6f));
    [Test] public void MiddleSimmers() => Assert.That(Hang(0.6f, 400).Boil, Is.InRange(0.15f, 0.6f));
    [Test] public void HighKeepsWarm() { var p = Hang(0.95f, 600); Assert.That(p.Boil, Is.LessThan(0.2f)); Assert.That(p.Hot); }

    [Test]
    public void BerriesTurnItPurpleAndMushroomsBrown()
    {
        var purple = Hang(0.4f, 200, Food.Berries).Colour;
        Assert.That(purple.b, Is.GreaterThan(purple.g * 2));
        var brown = Hang(0.4f, 200, Food.Mushroom).Colour;
        Assert.That(brown.r, Is.GreaterThan(brown.g));
        Assert.That(brown.g, Is.GreaterThan(brown.b));
        Assert.That(Hang(0.4f, 200).Colour.a, Is.EqualTo(0));
    }

    [Test]
    public void BowlsEmptyThePot()
    {
        var pot = Hang(0.45f, 260, Food.Fish, Food.Mushroom, Food.Garlic);
        Assert.That(pot.Edible);
        int bowls = 0, pieces = 0;
        while (pot.water > 0 && bowls < 10) { pieces += pot.Ladle().Count; bowls++; }
        Assert.That(bowls, Is.InRange(3, 4));
        Assert.That(pieces, Is.EqualTo(3));
        Assert.That(pot.Plain);
    }

    [Test]
    public void StirringKeepsItFromSticking()
    {
        var left = Hang(0.3f, 500, Food.Fish, Food.Mushroom);
        var stirred = new StewSim();
        stirred.Fill(); stirred.Add(Food.Fish); stirred.Add(Food.Mushroom);
        float heat = Fire().HeatAt(Vector3.up * 0.3f, Vector3.down);
        for (int i = 0; i < 50; i++) { stirred.Tick(10, heat); stirred.Stir(2); }
        Assert.That(left.stuck, Is.GreaterThan(0.4f));
        Assert.That(stirred.stuck, Is.LessThan(0.1f));
    }

    [Test]
    public void SavesItself()
    {
        var pot = Hang(0.45f, 100, Food.Fish);
        var back = JsonUtility.FromJson<StewSim>(JsonUtility.ToJson(pot));
        Assert.That(back.pieces.Single().cooked, Is.EqualTo(pot.pieces[0].cooked).Within(1e-4f));
        Assert.That(back.water, Is.EqualTo(pot.water).Within(1e-4f));
        Assert.That(back.Colour.a, Is.EqualTo(pot.Colour.a).Within(1e-3f));
    }

    [Test]
    public void TwigsGiveMoreThanScraps()
    {
        var fire = new FireSim();
        fire.Add(); fire.Light();
        Assert.That(fire.Kindling, Is.EqualTo(1));
        fire.Tick(2000);
        fire.Add(); fire.Light();
        Assert.That(fire.Kindling, Is.LessThan(0.5f));
        fire.Lay();
        Assert.That(fire.Kindling, Is.EqualTo(1));
    }
}
