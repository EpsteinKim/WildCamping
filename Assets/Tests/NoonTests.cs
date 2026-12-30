using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using E = System.Linq.Expressions.Expression;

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

    /// From the ring one is told to throw at, by the brook's own current: whatever the rod, it comes before the fish, and three of four throws that go astray do too: with the fly no more, for the leader is not yet straight as it comes down (Lead.Reach). The brook is reached by its name: the tests do not see the game's own assembly.
    [Test]
    public void WhatIsThrownAtTheMarkDriftsPastTheFish([Values] Lead.Rig rig)
    {
        var brook = System.Type.GetType("Brook, Assembly-CSharp");
        var nodes = (System.Array)brook.GetField("Down").GetValue(null);
        T Of<T>(int i, string f) => (T)nodes.GetValue(i).GetType().GetField(f).GetValue(nodes.GetValue(i));
        var drift = Drift(brook, nodes);
        int calls = 0, most = 0;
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
                    UnityEngine.Vector3 Flow(UnityEngine.Vector3 p) { calls++; return drift(p) * high; }
                    bool fly = rig == Lead.Rig.Fly;
                    all++;
                    calls = 0;
                    (UnityEngine.Vector3 stand, UnityEngine.Vector3 lands)? last = null;
                    foreach (var so in Lead.From(rig, 1, stand, fish, face, fly ? 8 : 5, fly ? Lead.Cast + 0.5f : 14, Lead.Cast, Flow, p => Flow(p) != default ? 1 : 0, _ => 0, (_, _) => true)) last = so;
                    most = System.Math.Max(most, calls);
                    if (last is not { } post) { none++; continue; }
                    var mark = post.lands; stand = post.stand;
                    Assert.That(Lead.Passes(rig, 1, mark, stand, fish, face, Flow, out float nearest), $"{i} {aside} {bank}");
                    Assert.That(nearest, Is.LessThan(fly ? 0.9f : rig == Lead.Rig.Lure ? 3 : 4), $"{i} {aside} {bank}");
                    if (fly) mark = stand + (mark - stand).normalized * Lead.Cast; // it goes as far as a first cast goes, not as far as the ring is
                    for (int k = 0; k < 8; k++) { astray++; if (Lead.Passes(rig, 1, mark + new UnityEngine.Vector3(UnityEngine.Mathf.Cos(k * UnityEngine.Mathf.PI / 4), 0, UnityEngine.Mathf.Sin(k * UnityEngine.Mathf.PI / 4)) * 0.5f, stand, fish, face, Flow, out _)) past++; }
                }
        System.Console.WriteLine($"{rig}: {all} places, {none} without a mark, {past} of {astray} astray by half a metre pass; {most} calls at most");
        Assert.That(most, Is.LessThan(12000), "looks at the current so often: some 1 ms here, several in the game, given out over frames (Guide.Reckon)");
        Assert.That(none, Is.LessThan(all / 5), $"{none} of {all} without a mark");
        Assert.That(past, Is.GreaterThan(astray * 0.75f), $"{past} of {astray}");
    }

    /// Over a straight, even current: from a slope one is sent to flat ground beside it, but not where nobody can stand; and a ring clear of stones comes before one that touches them.
    [Test]
    public void OneStandsOnFlatGroundWhereThatPassesAsWell()
    {
        UnityEngine.Vector3 fish = default, face = UnityEngine.Vector3.forward, stand = new(3, 0, -7.5f);
        ((UnityEngine.Vector3 stand, UnityEngine.Vector3 lands)? last, float level) Best(System.Func<UnityEngine.Vector3, float> open, bool held)
        {
            var beside = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, stand.normalized);
            float Steep(UnityEngine.Vector3 p) => UnityEngine.Vector3.Dot(p - stand, beside) > 0.5f ? 0.05f : 0.29f;
            (UnityEngine.Vector3, UnityEngine.Vector3)? last = null;
            foreach (var so in Lead.From(Lead.Rig.Fly, 1, stand, fish, face, 8, Lead.Cast + 0.5f, Lead.Cast, _ => new(0, 0, -0.5f), open, Steep, (at, _) => !held || Steep(at) > 0.1f)) last = so;
            return (last, last is { } l ? Steep(l.Item1) : 9);
        }
        Assert.That(Best(_ => 1, false).level, Is.LessThan(0.1f));
        Assert.That(Best(_ => 1, true).level, Is.GreaterThan(0.1f).And.LessThan(1));
        var there = Best(_ => 1, false).last.Value.lands;
        Assert.That(Best(p => (p - there).magnitude < 0.3f ? 0.1f : 1, false).last.Value.lands, Is.Not.EqualTo(there));
    }

    /// Brook.Drift as it is, but for Stream.Flow, which only wakes in Unity: whether it is wet there, then the current, each by the nearest node.
    static System.Func<UnityEngine.Vector3, UnityEngine.Vector3> Drift(System.Type brook, System.Array nodes)
    {
        var closest = brook.GetMethod("Closest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var node = nodes.GetType().GetElementType();
        var p = E.Parameter(typeof(UnityEngine.Vector3));
        var k = E.Variable(node); var off = E.Variable(typeof(float)); var at = E.Variable(typeof(UnityEngine.Vector2)); var pace = E.Variable(typeof(float));
        var run = E.Constant(nodes);
        E F(E e, string f) => E.Field(e, f);
        var near = E.Call(closest, run, at, k, off);
        var body = E.Block(new[] { k, off, at, pace },
            E.Assign(at, E.New(typeof(UnityEngine.Vector2).GetConstructor(new[] { typeof(float), typeof(float) }), F(p, "x"), F(p, "z"))),
            near, near,
            E.Assign(pace, E.Condition(E.GreaterThan(off, F(k, "half")), E.Constant(0f), E.Call(brook.GetMethod("Pace"), run, k, off, at))),
            E.New(typeof(UnityEngine.Vector3).GetConstructor(new[] { typeof(float), typeof(float), typeof(float) }),
                E.Multiply(F(F(k, "along"), "x"), pace), E.Constant(0f), E.Multiply(F(F(k, "along"), "y"), pace)));
        return E.Lambda<System.Func<UnityEngine.Vector3, UnityEngine.Vector3>>(body, p).Compile();
    }
}
