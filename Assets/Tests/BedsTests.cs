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

    [Test]
    public void TheLeadIsNotedAndALongerLineFindsTheBedThatAShortOneMissed()
    {
        Beds.Restore(null);
        Assert.That(Beds.Sound(0, 0, 12.3f, "", 10, 1));
        Assert.That((Beds.All[0].over, Beds.Figure(Beds.All[0])), Is.EqualTo((true, "10+")));
        Assert.That(Beds.Sound(1, 0, 12.3f, "", 10, 2), Is.False, "the same line, the same place");
        Assert.That(Beds.Sound(1, 0, 12.3f, Beds.Silt, 20, 3));
        Assert.That((Beds.All.Count, Beds.All[0].over, Beds.Figure(Beds.All[0])), Is.EqualTo((1, false, "12.5")));
        Assert.That(Beds.Line(Beds.All), Is.Null, "nothing was seen through the box");
        Assert.That(Beds.Plumbed(Beds.All, false), Is.EqualTo("수심추로 한 군데를 쟀다. 가장 깊은 데는 12.5 m쯤이다. 추에는 주로 앙금이 묻었다. 세 군데를 재면 깊이를 선으로 잇는다."));
        Assert.That(Beds.Note(0, 0, 12, "자갈 바닥", null, 0, 4), "then looked at too");
        Assert.That(Beds.Sounded, Is.EqualTo(1));
        Beds.Restore(null);
    }

    [Test]
    public void APlaceSeenOnlyThroughTheBoxIsNoSoundingAfterASave()
    {
        // As JsonUtility brings them back: it writes "" for null.
        Beds.Restore(new List<Beds.Look> { new() { bed = "물풀", deep = 3, kind = "", foot = "" }, new() { x = 20, bed = "", deep = 10, kind = "", foot = "", over = true }, new() { x = 40, bed = "", deep = 5, kind = "", foot = Beds.Silt } });
        Assert.That(Beds.Sounded, Is.EqualTo(2), "the one where the line was too short is a sounding too");
        Assert.That(Beds.Line(Beds.All), Is.EqualTo("창경으로 바닥을 한 군데 보았다. 가장 깊은 데가 3 m쯤."));
        Assert.That(Beds.Sound(0, 0, 3, Beds.Weed, 10, 5), "and it can still be sounded");
        Assert.That(Beds.Note(0, 0, 3, "물풀", "붕어", 1, 6), "its first fish is still news");
        Beds.Restore(null);
    }

    [Test]
    public void DepthLinesLieWhereTheDepthIsAndNowhereUnsounded()
    {
        // A slope: a metre down for every five outwards, sounded unevenly.
        var at = new List<(UnityEngine.Vector2, float)>();
        for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) { float x = i * 10 + j % 2 * 3, y = j * 10; at.Add((new(x, y), x / 5)); }
        var lines = DepthLines.Between(DepthLines.Sounded(at, 20), 1, 2);
        Assert.That(lines.Count, Is.GreaterThan(20));
        foreach (var (a, b, deep) in lines) foreach (var p in new[] { a, b }) Assert.That(p.x / 5, Is.EqualTo(deep).Within(0.01f));
        Assert.That(DepthLines.Sounded(at, 5), Is.Empty, "too far apart");
        Assert.That(DepthLines.Sounded(at.GetRange(0, 2), 50), Is.Empty);
        // The guess gives way only where it was sounded.
        Assert.That(DepthLines.Holds(DepthLines.Sounded(at, 20), new(25, 25)), Is.True);
        Assert.That(DepthLines.Holds(DepthLines.Sounded(at, 20), new(80, 25)), Is.False);
    }
}
