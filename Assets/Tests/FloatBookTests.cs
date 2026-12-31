using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class FloatBookTests
{
    [SetUp, TearDown] public void Clean() { FloatBook.Restore(null); Gear.Restore(null); }

    static Catch Fish(string kind, double hours, float kg = 0.4f, string by = "bait:6") => new() { kind = kind, kg = kg, hours = hours, by = by };

    /// As measured on the game's own FishingSim (2026-12-31): plucks, how deep they go, when the tip is under.
    [Test]
    public void EachKindIsToldAsTheGamePlaysIt()
    {
        string Said(string kind) => FloatBook.Words(FloatBook.Of(Species.Of(kind).nature));
        Assert.That(Said("붕어"), Is.EqualTo("살짝 건드리더니 솟아 옆으로 기울었다"));
        Assert.That(Said("잉어"), Is.EqualTo("오래 톡톡 건드리다가 쑥 잠겼다"));
        Assert.That(Said("빙어"), Is.EqualTo("잘게 파르르 떨다가 쑥 잠겼다"));
        Assert.That(Said(Species.Catfish), Is.EqualTo("건드리는 기색도 없이 천천히 가라앉았다"));
        Assert.That(Said("쏘가리"), Is.EqualTo("건드리는 기색도 없이 단번에 사라졌다"));
        foreach (var k in new[] { "무지개송어", "피라미", "곤들매기", "열목어", Species.Old }) Assert.That(Said(k), Is.EqualTo("톡톡 흔들리더니 쑥 잠겼다"), k);
        foreach (var k in new[] { "산천어", Species.Silver, Species.Taimen }) Assert.That(Said(k), Is.EqualTo("건드리는 듯 마는 듯하더니 쑥 잠겼다"), k);
    }

    [Test]
    public void OnlyFishOfTheFloatAreToldAndOneBandADay()
    {
        var all = new List<Catch> { Fish("산천어", 30, by: "fly:1"), Fish(Species.Catfish, 31, by: "ledger:6"), Fish("붕어", 32, by: null) };
        Assert.That(FloatBook.Told(all), Is.Empty);
        Assert.That(FloatBook.Fresh(all, 33), Is.Null);
        all.Add(Fish("붕어", 34)); all.Add(Fish("피라미", 35, 0.05f)); all.Add(Fish("무지개송어", 36, 0.3f, "float"));
        Assert.That(FloatBook.Told(all).Select(t => string.Join(" ", t.kinds)), Is.EqualTo(new[] { "붕어", "피라미 무지개송어" }));
        var band = FloatBook.Fresh(all, 44);
        Assert.That(band.kind, Is.EqualTo("붕어"), "the biggest");
        Assert.That(FloatBook.Brown(band));
        FloatBook.Paint(band, 44);
        Assert.That(FloatBook.Fresh(all, 45), Is.Null);
        Assert.That(FloatBook.Fresh(all, 49), Is.Null, "nor another of the same day after midnight");
        all.Add(Fish("잉어", 50));
        Assert.That(FloatBook.Fresh(all, 51).kind, Is.EqualTo("잉어"));
        Assert.That(FloatBook.Line(band), Is.EqualTo("2일째 붕어, 살짝 건드리더니 솟아 옆으로 기울었다."));
    }

    [Test]
    public void AfterFiveANewFloatIsBegunAndASaveKeepsBoth()
    {
        var all = new List<Catch>();
        for (int d = 1; d <= 6; d++)
        {
            all.Add(Fish("붕어", d * 24 + 8));
            Assert.That(FloatBook.Full, Is.EqualTo(d == 6));
            FloatBook.Paint(FloatBook.Fresh(all, d * 24 + 20), d * 24 + 20);
        }
        Assert.That((FloatBook.Floats, FloatBook.Now.Count, FloatBook.On(0).Count), Is.EqualTo((2, 1, 5)));
        Assert.That(FloatBook.Days(0), Is.EqualTo("2~6일째"));
        var kept = FloatBook.All.ToList(); kept.Add(null); kept.Add(new() { kind = "nothing", hours = 3 });
        FloatBook.Restore(kept);
        Assert.That(FloatBook.All.Count, Is.EqualTo(6));
        FloatBook.Restore(null);
        Assert.That(FloatBook.Now, Is.Empty);
    }

    /// The bench: nothing before the quill float, charcoal or resin with it, a new quill for the sixth.
    [Test]
    public void TheBenchAsksForWhatTheFireGives()
    {
        var stuff = new Dictionary<Food, int>();
        var all = new List<Catch> { Fish("붕어", 32) };
        Recipes.Recipe Row() => Recipes.Of(Recipes.Group.Tackle, new() { all = all, have = f => stuff.GetValueOrDefault(f), band = FloatBook.Fresh(all, 44) }).Find(r => r.key == "Band");
        Assert.That(Row().learnt, Is.False);
        Gear.Made(Gear.Thing.Float);
        Assert.That(Row().can, Is.False);
        Assert.That(Row().lacks, Is.EqualTo(Food.Resin));
        stuff[Food.Resin] = 1;
        Assert.That(Row().can);
        for (int i = 0; i < 5; i++) FloatBook.All.Add(new() { kind = "잉어", hours = 0, made = 1 });
        Assert.That(Row().can, Is.False);
        Assert.That(Row().lacks, Is.EqualTo(Food.Feather));
        FloatBook.Paint(FloatBook.Fresh(all, 44), 44);
        Assert.That(Row().needs, Is.Empty);
        Assert.That(Row().Finished, Is.False);
    }
}
