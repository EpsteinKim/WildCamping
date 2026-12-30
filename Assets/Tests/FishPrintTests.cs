using System.Collections.Generic;
using NUnit.Framework;

public class FishPrintTests
{
    static Catch Of(string kind, float kg, bool released = false) => new() { kind = kind, kg = kg, hours = 100, released = released };

    [Test]
    public void TheLargestOfEachKindIsPrintedAndALargerOneTakesItsPlace()
    {
        FishPrint.Read(null);
        var all = new List<Catch> { Of("피라미", 0.05f), Of("붕어", 0.5f), Of("잉어", 3, true), Of("잉어", 2) };
        Assert.That(FishPrint.Next(all)?.kg, Is.EqualTo(3), "the longest, though it was let go");
        FishPrint.Hang(all[2]);
        Assert.That(FishPrint.Next(all)?.kind, Is.EqualTo("붕어"), "a smaller carp has no place beside the larger");
        FishPrint.Hang(all[1]);
        Assert.That(FishPrint.Next(all), Is.Null, "a minnow fills no sheet");
        all.Add(Of("잉어", 5));
        FishPrint.Hang(FishPrint.Next(all).Value);
        Assert.That(FishPrint.Hung.Count, Is.EqualTo(2));
        Assert.That(FishPrint.Hung[0].kg, Is.EqualTo(5));
        // On a full line only what is longer than the shortest.
        Assert.That(FishPrint.Next(new[] { Of("메기", 0.2f) }, 2), Is.Null);
        FishPrint.Hang(FishPrint.Next(new[] { Of("메기", 2) }, 2).Value, 2);
        Assert.That(FishPrint.Hung.ConvertAll(c => c.kind), Is.EqualTo(new[] { "잉어", "메기" }));
        FishPrint.Read(new() { Of("없는 것", 2), Of("잉어", float.NaN), Of("잉어", 4), Of("잉어", 6) });
        Assert.That(FishPrint.Hung.Count, Is.EqualTo(1), "a spoilt save");
        FishPrint.Read(null);
    }
}
