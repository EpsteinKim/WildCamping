using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class NoonTests
{
    static int Fine => Enumerable.Range(1, 30).First(Noon.Fine);

    [SetUp] public void Clean() => Diary.Restore(new());
    [TearDown] public void After() => Diary.Restore(new());

    [Test]
    public void OnlyAClearNoonShowsFish()
    {
        double day = Fine * 24;
        Assert.That(Noon.Open(day + 13));
        Assert.That(Noon.Open(day + 9), Is.False);
        Assert.That(Noon.Open(day + 18), Is.False);
    }

    [Test]
    public void ThePlanComesTrueByTheVeryFishThatWasSeen()
    {
        int day = Fine;
        var all = new List<Catch> { new() { kind = "산천어", kg = 0.2f, reach = Beats.Bend, hours = 20, by = "worm" } };
        Assert.That(Wishes.Choose(all, day * 24 + 7));
        Assert.That(Wishes.Of(day, all).Exists(w => w.wish.back == Noon.Plan && !w.done));
        Assert.That(Wishes.Next(Wishes.Of(day, all), day * 24 + 12).Value.Corner(day * 24 + 12), Is.EqualTo("개울 굽이에서 그림자를 먼저 보고 한 마리"));
        Noon.Saw("산천어", 0.262f, 0.226f, day * 24 + 12);
        all.Add(new() { kind = "산천어", kg = 0.1f, reach = Beats.Bend, hours = day * 24 + 12.2, by = "nymph" });
        Assert.That(Noon.Done(day, all), Is.False, "another fish");
        Noon.Scared(Fear.Line, day * 24 + 12.3);
        Assert.That(Noon.Told(day, all), Is.EqualTo("한낮 개울 굽이 바닥에서 그림자를 보았다. 30cm는 되어 보였다. 줄이 머리 위로 지나가자 달아났다."));
        all.Add(new() { kind = "산천어", kg = 0.226f, reach = Beats.Bend, hours = day * 24 + 13, by = "nymph" });
        Assert.That(Wishes.Of(day, all).Exists(w => w.wish.back == Noon.Plan && w.done));
        Assert.That(Noon.Told(day, all), Does.EndWith("낚아서 재어 보니 26cm 산천어였다."));
        Assert.That(Diary.Days(all, day * 24 + 20, 3).Last(), Does.Contain("26cm 산천어"));
    }

    [Test]
    public void EachDayHasItsOwnFish()
    {
        var spot = new Spot { waters = Waters.Stream, depth = 0.7f, hour = 12 };
        var kilos = Enumerable.Range(1, 20).Select(d => { Assert.That(Noon.Pick(d, spot, out float kg, out _), Is.Not.Null); Assert.That(kg, Is.InRange(Noon.Least, 0.4f)); return System.Math.Round(kg, 3); }).ToList();
        Assert.That(kilos.Distinct().Count(), Is.GreaterThan(14), string.Join(" ", kilos));
        Noon.Pick(5, spot, out float again, out _);
        Assert.That(System.Math.Round(again, 3), Is.EqualTo(kilos[4]), "the same all day");
    }

    [Test]
    public void OneIsToldWhatFrightenedItMost()
    {
        var f = new Fright();
        Assert.That(f.Worst, Is.EqualTo(Fear.None));
        f.Add(Fear.Steps, 0.2f); f.Add(Fear.Line, 0.6f); f.Add(Fear.Shadow, 0.3f);
        Assert.That(f.Worst, Is.EqualTo(Fear.Line));
        f.Clear();
        Assert.That(f.Worst, Is.EqualTo(Fear.None));
        Assert.That(Fright.Feet(2.4f, false), Is.EqualTo(Fear.Steps));
        Assert.That(Fright.Feet(6, false), Is.EqualTo(Fear.Run));
        Assert.That(Fright.Feet(1, true), Is.EqualTo(Fear.Wade));
        foreach (Fear why in System.Enum.GetValues(typeof(Fear)))
            if (why != Fear.None) { Assert.That(Fright.Words(why).Length, Is.LessThan(62)); Assert.That(Fright.Note(why), Is.Not.Null); }
    }

    [Test]
    public void TheCornerLeadsToThePoolAndBackToItAfterAFright()
    {
        var s = new Goals.Now { cast = true, fish = 3, ate = true, bait = true, slept = true, lit = true, noon = 1, ground = "섬 둘레" };
        Assert.That(Goals.Next(s).key, Is.EqualTo("noon"));
        s.noon = 2; Assert.That(Goals.Next(s).keys, Does.Contain("가만히"));
        s.noon = 3; Assert.That(Goals.Next(s).keys, Does.Contain("왼쪽 버튼"));
        s.noon = 4; Assert.That(Goals.Next(s).keys, Does.Contain("돌아온다"));
        s.noon = 0; Assert.That(Goals.Next(s).key, Is.Not.EqualTo("noon"));
    }

    /// From the ring one is told to throw at, by the brook's own current: whatever the rod, it comes before the fish, and four of five throws that go astray do too. The brook is reached by its name: the tests do not see the game's own assembly.
    [Test]
    public void WhatIsThrownAtTheMarkDriftsPastTheFish([Values] Lead.Rig rig)
    {
        var brook = System.Type.GetType("Brook, Assembly-CSharp");
        var closest = brook.GetMethod("Closest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static); // what Brook.Drift is made of: that asks Stream too, which only wakes in Unity
        var pace = brook.GetMethod("Pace");
        var nodes = (System.Array)brook.GetField("Down").GetValue(null);
        T Of<T>(int i, string f) => (T)nodes.GetValue(i).GetType().GetField(f).GetValue(nodes.GetValue(i));
        int all = 0, none = 0, astray = 0, past = 0;
        foreach (float high in new[] { 0.85f, 1.25f, 1.8f }) // low water, after rain, in spate (Stream.Flow)
        for (int i = 156; i <= 168; i += 3) // the last pool, 78 to 84 m below the fall
            for (float aside = -0.6f; aside < 0.7f; aside += 0.3f)
                for (int bank = -1; bank < 2; bank += 2)
                {
                    UnityEngine.Vector2 at = Of<UnityEngine.Vector2>(i, "at"), along = Of<UnityEngine.Vector2>(i, "along"), side = new(-along.y, along.x);
                    float top = Of<float>(i, "level");
                    UnityEngine.Vector3 On(UnityEngine.Vector2 p) => new(p.x, top, p.y);
                    UnityEngine.Vector3 fish = On(at + side * aside), face = -On(along); face.y = 0;
                    int j = i + 14; // some 7 m below it, a step from the water
                    UnityEngine.Vector2 low = Of<UnityEngine.Vector2>(j, "along");
                    var stand = On(Of<UnityEngine.Vector2>(j, "at") + new UnityEngine.Vector2(-low.y, low.x) * (bank * (Of<float>(j, "half") + 0.4f)));
                    UnityEngine.Vector3 Flow(UnityEngine.Vector3 p)
                    {
                        var by = new object[] { nodes, new UnityEngine.Vector2(p.x, p.z), null, null };
                        closest.Invoke(null, by);
                        var type = by[2].GetType();
                        if ((float)by[3] > (float)type.GetField("half").GetValue(by[2])) return default; // the bank
                        return On((UnityEngine.Vector2)type.GetField("along").GetValue(by[2])) is var way ? new UnityEngine.Vector3(way.x, 0, way.z) * ((float)pace.Invoke(null, new[] { nodes, by[2], by[3], by[1] }) * high) : default;
                    }
                    bool fly = rig == Lead.Rig.Fly;
                    all++;
                    if (Lead.From(rig, stand, fish, face, fly ? 8 : 5, fly ? 9.9f : 14, 9.3f, Flow, p => Flow(p) != default, (_, _) => true) is not { } post) { none++; continue; }
                    var mark = post.lands; stand = post.stand;
                    Assert.That(Lead.Passes(rig, mark, stand, fish, face, Flow, out float nearest), $"{i} {aside} {bank}");
                    Assert.That(nearest, Is.LessThan(fly ? 0.9f : rig == Lead.Rig.Lure ? 3 : 4), $"{i} {aside} {bank}");
                    if (fly) mark = stand + (mark - stand).normalized * 9.3f; // it goes as far as a first cast goes, not as far as the ring is
                    for (int k = 0; k < 8; k++) { astray++; if (Lead.Passes(rig, mark + new UnityEngine.Vector3(UnityEngine.Mathf.Cos(k * UnityEngine.Mathf.PI / 4), 0, UnityEngine.Mathf.Sin(k * UnityEngine.Mathf.PI / 4)) * 0.5f, stand, fish, face, Flow, out _)) past++; }
                }
        System.Console.WriteLine($"{rig}: {all} places, {none} without a mark, {past} of {astray} astray by half a metre pass");
        Assert.That(none, Is.LessThan(all / 5), $"{none} of {all} without a mark");
        Assert.That(past, Is.GreaterThan(astray * 0.8f), $"{past} of {astray}");
    }
}
