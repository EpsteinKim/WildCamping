using System.Collections.Generic;
using NUnit.Framework;

public class GearTests
{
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
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 2, 2, 1, 1, 1 }));
        Assert.That(Gear.Room, Is.EqualTo(16));
        Gear.Restore(new List<int> { 9, 1 });
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 1, 0, 0, 0, 0 }), "a save from before the later things");
    }
}
