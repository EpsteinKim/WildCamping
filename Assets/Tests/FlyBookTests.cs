using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class FlyBookTests
{
    [SetUp, TearDown] public void Clean() { FlyBook.Restore(null); Diary.Restore(null); }

    /// A fish that eats insects, caught in a hatch, shows its fly for a day; tied, it is named by that day, knows its catches, and the rules still read the fly under it.
    [Test]
    public void AFlyIsTiedAfterAFishAndKnowsItsCatches()
    {
        double dusk = Enumerable.Range(10, 60).Select(d => d * 24 + 18.5).First(h => Hatches.Now(h, Weather.At(h).Rain) == Insect.Midge);
        var all = new List<Catch> { new() { kind = "붕어", kg = 1, hours = dusk, reach = Beats.Shore, by = "float" } };
        Assert.That(FlyBook.Fresh(all, dusk + 1), Is.Null, "a crucian eats no midges");
        all.Add(new() { kind = "산천어", kg = 0.3f, hours = dusk + 0.2, reach = Beats.Bend, by = "fly:1", released = true });
        Assert.That(FlyBook.Fresh(all, dusk + 30), Is.Null, "too long ago");
        var note = FlyBook.Fresh(all, dusk + 1);
        Assert.That(note.key, Is.EqualTo(Openings.Midge));
        Assert.That(FlyBook.Ahead(all, dusk + 1), Does.Contain("산천어가 먹던"));
        FlyBook.All.Add(note);
        Assert.That(FlyBook.Fresh(all, dusk + 1), Is.Null, "one a day of each insect");
        Assert.That(FlyBook.Ahead(all, dusk + 1), Does.Contain(FlyBook.Name(note)));
        Assert.That(FlyBook.Story(Openings.Midge, all), Does.Contain("아직"));

        string by = "tied:0:0.7" + FlyBook.By(0);
        Assert.That(Hatches.Matches(Diary.Fly(by).Value, Insect.Midge) && Beats.Way(by) == "fly" && FlyBook.Plain(by) == "tied:0:0.7");
        all.Add(new() { kind = "산천어", kg = 0.8f, hours = dusk + 24, by = by });
        all.Add(new() { kind = "산천어", kg = 0.4f, hours = dusk + 24.2, by = "tied:0:0.7" });
        Assert.That(FlyBook.Of(0, all).Count, Is.EqualTo(1), "one of no day is not counted");
        Assert.That(FlyBook.Story(Openings.Midge, all), Does.Contain("산천어 한 마리, 가장 큰 놈 0.8 kg"));
        Assert.That(FlyBook.On((int)(dusk / 24) + 1, all), Does.Contain("처음 물었다"));

        FlyBook.Restore(new() { new() { key = "nothing" }, note, null });
        Assert.That(FlyBook.At(0) == null && FlyBook.At(1) == note && FlyBook.All.Count == 3, "a spoilt line keeps its place");
        Assert.That(FlyBook.Story(Openings.Midge, all) != null && FlyBook.On(3, all) == null);
    }
}
