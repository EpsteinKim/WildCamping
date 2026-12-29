using System.Collections.Generic;
using NUnit.Framework;

public class GearTests
{
    [TearDown] public void Clean() => Gear.Restore(null);

    /// Three fish and a strip of one: the line can be greased, once; the next step asks for more. All steps made, nothing is left, and a kept journey finds them again.
    [Test]
    public void AStepAsksForItsStuffAndWhatWasLearnt()
    {
        Gear.Restore(null);
        var bag = new List<Food> { Food.Scrap };
        int Have(Food f) => bag.FindAll(x => x == f).Count;
        var all = new List<Catch> { new() { kind = "무지개송어", kg = 0.3f, hours = 10 }, new() { kind = "무지개송어", kg = 0.3f, hours = 11 } };
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "two fish are not enough");
        all.Add(new Catch { kind = "쏘가리", kg = 0.3f, hours = 12 });
        Assert.That(Gear.With(Food.Scrap, Have, all)?.thing, Is.EqualTo(Gear.Thing.Line));
        Assert.That(Gear.Line(Gear.Thing.Line, _ => 0, all), Does.Contain("챙긴 물고기에서 생선 조각"));
        Gear.Made(Gear.Thing.Line);
        Assert.That(Gear.Throw, Is.EqualTo(1.03f).Within(1e-4f));
        bag.Add(Food.Scrap);
        Assert.That(Gear.With(Food.Scrap, Have, all), Is.Null, "five kinds for the second");
        for (int i = 0; i < 9; i++) foreach (Gear.Thing t in System.Enum.GetValues(typeof(Gear.Thing))) Gear.Made(t);
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 2, 2, 1 }));
        Gear.Restore(new List<int> { 9, 1 });
        Assert.That(Gear.Kept(), Is.EqualTo(new[] { 2, 1, 0, 0 }), "a save from before the later things");
    }
}
