using System.Collections.Generic;
using NUnit.Framework;

public class BedsTests
{
    [Test]
    public void APlaceIsNotedOnceAndAFishSeenThereLaterIsNews()
    {
        Beds.Restore(null);
        Assert.That(Beds.Line(Beds.All), Is.Null);
        Assert.That(Beds.Note(0, 0, 2.4f, "물풀", null, 0, 10));
        Assert.That(Beds.Note(3, 3, 2.6f, "물풀", null, 0, 11), Is.False, "the same place");
        Assert.That(Beds.Note(3, 3, 2.6f, "물풀", "붕어", 2, 12), "its first fish");
        Assert.That(Beds.Note(0, 1, 2.6f, "물풀", "붕어", 2, 13), Is.False);
        Assert.That(Beds.Note(0, 1, 2.6f, "물풀", "붕어", 3, 13), Is.False, "more of them is kept, but no news");
        Assert.That(Beds.All[0].many, Is.EqualTo(3));
        Assert.That(Beds.Note(20, 0, 3.8f, "자갈 바닥", null, 0, 14));
        Assert.That(Beds.Line(Beds.All), Is.EqualTo("창경으로 바닥을 두 군데 보았다. 가장 깊은 데가 4 m쯤. 속이 빈 물고기는 물속에서 본 것: 붕어."));
        Beds.Restore(new List<Beds.Look> { null, new() { x = float.NaN, bed = "물풀" }, new() { x = 1, bed = "물풀", deep = 2 } });
        Assert.That(Beds.All.Count, Is.EqualTo(1), "a file anyone can edit");
        Beds.Restore(null);
    }
}
