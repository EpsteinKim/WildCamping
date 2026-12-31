using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class DeedTests
{
    [SetUp, TearDown] public void Clean() { DayCloth.Read(null); Diary.Seen.Clear(); Deeds.Restore(null); Gear.Restore(null); }

    static void Cloth(List<Catch> all, string reach, int day)
    {
        foreach (int hour in new[] { 5, 18, 22 }) { all.Add(new Catch { kind = "산천어", kg = 0.3f, hours = day * 24 + hour, reach = reach }); DayCloth.Print(DayCloth.Next(all).Value); }
    }

    /// Not in the first week; then a ring for each thing done, once, in its colour and in the order they were wound; a kept journey finds them again, one from before has none.
    [Test]
    public void EachDeedHasOneRing()
    {
        var all = new List<Catch>();
        int dry = Enumerable.Range(2, 60).First(d => Enumerable.Range(0, 4 * 24).All(h => Weather.At(d * 24 + h).Rain <= 0.3f && Spate.At(d * 24 + h) < Wise.Spate)); // nothing of the weather among them
        bool Open() => Gear.Next(Gear.Thing.Rings) is { } s && s.Learnt(all);
        void Make() { Assert.That(Open()); Deeds.Wind(all); Gear.Made(Gear.Thing.Rings); }
        all.Add(new Catch { kind = "붕어", kg = 0.3f, hours = dry * 24 + 1, reach = Beats.Shore });
        Assert.That(Open(), Is.False, "nothing done yet");
        Cloth(all, Beats.Bend, dry);
        Assert.That(Open(), Is.EqualTo(dry >= 5));
        all.Add(new Catch { kind = "붕어", kg = 0.3f, hours = System.Math.Max(120, dry * 24 + 23), reach = Beats.Shore });
        Make();
        Assert.That(Open(), Is.False, "each once");
        Diary.Saw("old 무지개송어 on", (dry + 1) * 24 + 18);
        all.Add(new Catch { kind = "무지개송어", kg = 2.6f, hours = (dry + 1) * 24 + 18.2, reach = Beats.Shore, released = true });
        Make();
        Diary.Seen.Clear(); // the diary keeps only so much
        Assert.That(Gear.Now(Gear.Thing.Rings), Is.EqualTo("개울 굽이, 큰 무지개송어"));
        Assert.That(Deeds.Wound.Select(Deeds.Of), Is.EqualTo(new[] { Deeds.Dye.Plain, Deeds.Dye.Red }));
        var kept = Deeds.Wound.ToList();
        kept.Add("water 없는 물"); kept.Add(null);
        Deeds.Restore(kept);
        Assert.That(Deeds.Wound.Count, Is.EqualTo(2), "a spoilt line is left out");
        Deeds.Restore(null);
        Assert.That(Deeds.Wound, Is.Empty);
    }

    /// There are more things to do than rings.
    [Test]
    public void ThereIsEnoughToRemember() => Assert.That(Beats.All.Length + Elders.Kinds.Count() + 1, Is.GreaterThan(Gear.Most(Gear.Thing.Rings)));
}
