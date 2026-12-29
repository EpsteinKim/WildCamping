using System.Collections.Generic;
using NUnit.Framework;

public class GearTests
{
    /// Nothing caught, only the brown fly; a fish in a hatch shows that insect and no other, a night fish on a fly the moth. What a hatch asks for is as it was: neither new fly passes for one.
    [Test]
    public void AFishShowsWhichFlyToTie()
    {
        Assert.That(FlyBox.Known(new()), Is.EqualTo(new[] { Hatches.Patterns[0] }));
        foreach (var (on, name) in new[] { (Insect.Midge, "깔따구 파리"), (Insect.Mayfly, "하루살이 파리") })
        {
            double clock = 19;
            while (Hatches.Now(clock, Weather.At(clock).Rain) != on) clock += 24;
            var known = FlyBox.Known(new() { new Catch { kind = "붕어", hours = clock, released = true, by = "float" } });
            Assert.That(known.ConvertAll(d => FlyBox.Name(d)), Is.EqualTo(new[] { null, name }));
            Assert.That(Hatches.Matches(known[1], on), Is.True, name);
        }
        var moth = FlyBox.Known(new() { new Catch { kind = "붕어", hours = 22.5, by = "fly:0" } })[1];
        Assert.That(Hatches.Name(moth), Is.EqualTo("손수 맨 나방 파리"));
        Assert.That(Hatches.Matches(moth, Insect.None) && !Hatches.Matches(moth, Insect.Midge) && !Hatches.Matches(moth, Insect.Mayfly), Is.True, "as the brown fly");
        foreach (float size in Hatches.Sizes) foreach (float shade in new[] { Hatches.Moth, Hatches.Caddis })
            Assert.That(Hatches.Seen(new Dressing(shade, size), 1), Is.EqualTo(Hatches.Seen(new Dressing(0.35f, size), 1)), "in dull water as the brown fly of its size");
        Assert.That(Hatches.Name(new Dressing(0, 1.3f)), Is.EqualTo("손수 맨 검은 큰 파리"), "an old one keeps its name");
    }

    [TearDown] public void Clean() => Gear.Restore(null);

    /// The first fish and a strip of it: the line can be greased, once; the next step asks for more. All steps made, nothing is left, and a kept journey finds them again.
    [Test]
    public void AStepAsksForItsStuffAndWhatWasLearnt()
    {
        Gear.Restore(null);
        var bag = new List<Food> { Food.Scrap };
        int Have(Food f) => bag.FindAll(x => x == f).Count;
        var all = new List<Catch> { };
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "nothing caught, nothing learnt");
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        Assert.That(Gear.With(Food.Scrap, Have, all)?.thing, Is.EqualTo(Gear.Thing.Line));
        Assert.That(Gear.Line(Gear.Thing.Line, _ => 0, all), Does.Contain("챙긴 물고기에서 생선 조각"));
        Gear.Made(Gear.Thing.Line);
        Assert.That((Gear.Throw(0.3f), Gear.Throw(1.5f)), Is.EqualTo((1f, 1f)), "the near throws stay as the hand knows them");
        Assert.That(Gear.Throw(1.6f), Is.EqualTo(1.045f).Within(1e-4f));
        Assert.That((Gear.Turns(0.7f), Gear.Turns(3.8f)), Is.EqualTo((1f, 4.3f)));
        bag.Add(Food.Scrap);
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "five kinds for the second");
        for (int i = 0; i < 9; i++) foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) Gear.Made(t);
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 2, 2, 1, 1, 1, 3 }));
        Assert.That(Gear.Room, Is.EqualTo(16));
        Gear.Restore(new List<int> { 9, 1 });
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 1, 0, 0, 0, 0, 0 }), "a save from before the later things");
    }
}
