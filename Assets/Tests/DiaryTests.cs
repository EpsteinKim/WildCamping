using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

/// The first leaf of the notebook tells what was seen and landed, and nothing else. The days: rain on day index 1 from 12.9 to 17.1 h, a warm rain on day 8, crucians spawning on day 9.
public class DiaryTests
{
    static readonly System.Predicate<string> Nothing = _ => false;
    static readonly List<Catch> None = new();

    [SetUp] public void SetUp() => Diary.Restore(null);
    [TearDown] public void TearDown() => Diary.Restore(null);

    static Catch C(string kind, float kg, int day, double hour, string where = "개울", string by = null) => new() { kind = kind, kg = kg, hours = day * 24 + hour, where = where, by = by };

    [Test]
    public void AnEmptyBookSaysNothing()
    {
        Assert.That(Diary.Days(None, 200, 8), Is.Empty);
        Assert.That(Diary.Learnt(None, Nothing), Is.Empty);
        for (double clock = 17; clock < 40 * 24; clock += 0.5) Assert.That(Diary.Ahead(None, clock, Nothing), Is.Empty, $"{clock}: nothing was seen, so nothing is foretold");
        Assert.That(Diary.Trail("무지개송어", "쓰러진 전나무 끝", None), Is.Null);
    }

    [Test]
    public void ASightIsWrittenOnceADay()
    {
        for (double clock = 24 + 19.1; clock < 24 + 23; clock += 0.01) { Diary.Saw("omen rain", clock); Diary.Saw("crucian hungry", clock); }
        Diary.Saw("walk", 45);
        Assert.That(Diary.Seen.Select(s => s.what), Is.EqualTo(new[] { "omen rain", "crucian hungry" }));
        Diary.Saw("omen rain", 3 * 24 + 20);
        Assert.That(Diary.Seen.Count, Is.EqualTo(3));
    }

    [Test]
    public void TheEveningSkyIsReadThatEveningAndTheMorningAfter()
    {
        int wet = Enumerable.Range(2, 30).First(d => Tomorrow.Rain((d - 1) * 24 + 20) && Weather.Of(d).Start > d * 24 + 9);
        Diary.Saw("omen rain", (wet - 1) * 24 + 20);
        Assert.That(Diary.Ahead(None, (wet - 1) * 24 + 21, Nothing).Single(), Is.EqualTo("엷은 구름이 번졌으니 내일은 비가 오겠다."));
        Assert.That(Diary.Ahead(None, wet * 24 + 7, Nothing).Single(), Does.Contain("오늘은 비가 오겠다"));
        Assert.That(Diary.Ahead(None, Weather.Of(wet).Start + 0.1, Nothing), Is.Empty, "it rains: nothing left to foretell");
        // Once the sign is known, an evening without it says something too, and always the truth.
        int clear = 0;
        for (int d = wet + 1; d < 60; d++)
            if (Diary.Ahead(None, d * 24 + 21.5, Nothing).Contains("엷은 구름 없이 저물었다. 내일 비는 없겠다.")) { clear++; Assert.That(Tomorrow.Rain(d * 24 + 21.5), Is.False); }
        Assert.That(clear, Is.GreaterThan(5));
    }

    [Test]
    public void WhatIsKnownJoinsTheSign()
    {
        Diary.Saw("omen spawn", 8 * 24 + 18);
        Assert.That(Diary.Ahead(None, 8 * 24 + 19, Nothing).Single(), Does.Not.Contain("붕어는"));
        Assert.That(Diary.Ahead(None, 8 * 24 + 19, k => k == "crucian spawn").Single(), Does.Contain("붕어는"), "told in a journey from before the diary");
        Assert.That(Diary.Ahead(None, 9 * 24 + 12, Nothing), Is.Empty, "past");
    }

    [Test]
    public void APatternNeedsTwoDays()
    {
        const string line = "비가 오기 두어 시간 전에 잘 물었다.";
        double Before(int day) => Weather.Of(day).Start - 0.8 - day * 24;
        var days = Enumerable.Range(1, 30).Where(d => Weather.Of(d) is { Comes: true, Strength: > 0 } && Appetite.Before(Weather.Of(d).Start - 0.8) > 0.3f && Before(d) > 0).Take(2).ToArray();
        var one = Enumerable.Range(0, 5).Select(i => C("산천어", 0.2f, days[0], Before(days[0]))).ToList();
        Assert.That(Diary.Learnt(one, Nothing), Does.Not.Contain(line), "five on one day are luck");
        one.Add(C("산천어", 0.2f, days[1], Before(days[1])));
        Assert.That(Diary.Learnt(one, Nothing), Does.Contain(line));
    }

    [Test]
    public void TheFlyThatMatchedIsLearntAndTakenAlong()
    {
        int day = Enumerable.Range(3, 30).First(d => Hatches.Now(d * 24 + 6, Weather.At(d * 24 + 6).Rain) == Insect.Midge);
        Catch On(string by) => C("산천어", 0.2f, day, 6, by: by);
        Assert.That(Diary.Learnt(new() { On("fly:0"), On("fly:0"), On("fly:x"), On("fly"), On(null) }, Nothing), Is.Empty);
        var met = new List<Catch> { On("fly:1"), On("tied:0:0.7") };
        Assert.That(Diary.Learnt(met, Nothing).Single(), Does.StartWith("깔따구가"));
        Diary.Saw("omen mist", 40 * 24 + 21);
        Assert.That(Diary.Ahead(met, 40 * 24 + 21, Nothing), Has.Some.Contain("검은 파리를 챙길 것"));
    }

    [Test]
    public void DaysAreShortNotes()
    {
        var met = new List<Catch> { C("산천어", 0.2f, 3, 9), C("산천어", 0.3f, 3, 9.5), C("곤들매기", 0.4f, 3, 18, "거울 못"), C("산천어", 0.1f, 5, 9), C("산천어", 0.35f, 6, 9) };
        met.Add(C("산천어", 0.36f, 6, 18)); met.Add(C("산천어", 0.2f, 7, 9)); // the 8th day gave nothing special
        Diary.Saw("crucian spawn", 9 * 24 + 6); Diary.Saw("cast", 9 * 24 + 7); Diary.Saw("cast", 10 * 24 + 7);
        Diary.Saw("lost near", 5 * 24 + 10);
        double now = 11 * 24 + 8;
        var days = Diary.Days(met, now, 8);
        Assert.That(days.Count, Is.EqualTo(5), string.Join(" / ", days));
        Assert.That(days[0], Does.StartWith("4일째. ").And.Contain("곤들매기를 처음 만났다.").And.EndWith("산천어도 만났다. 하루살이 떼 밑에서 한 마리 낚고 닮은 파리 매는 법을 알았다."));
        Assert.That(days[1], Does.EndWith("발밑까지 끌어왔다가 놓쳤다."));
        Assert.That(days[2], Does.Contain("이제껏 가장 큰 산천어를 낚았다."));
        Assert.That(days[3], Is.EqualTo("10일째. 비만 맞고 돌아왔다. 갈대밭에서 붕어들이 첨벙거렸다."));
        Assert.That(days[4], Is.EqualTo("11일째. 비만 맞고 돌아왔다."));
        Assert.That(Diary.Days(met, 8 * 24 + 8, 8)[^1], Is.EqualTo("8일째. 개울에서 산천어 한 마리."), "yesterday is told though ordinary");
        Assert.That(Diary.Days(met, now, 2).Count, Is.EqualTo(2));
    }

    /// Twenty days of one journey. The log shows each day as it reads the same night, and what is left of them on the last.
    [Test]
    public void AJourneyOfTwentyDaysReadsLikeADiary()
    {
        var all = new List<Catch>
        {
            C("무지개송어", 0.4f, 0, 18.5, "동쪽 물가"), C("산천어", 0.2f, 1, 9), C("피라미", 0.03f, 1, 13), C("무지개송어", 0.5f, 2, 18, "동쪽 물가"), C("빙어", 0.02f, 3, 6, "섬"), C("빙어", 0.02f, 3, 6.2, "섬"), C("곤들매기", 0.6f, 3, 7, "섬"),
            C("붕어", 0.3f, 4, 5.5, "잠긴 나무"), C("잉어", 4.2f, 5, 14.5, "잠긴 나무"), C("붕어", 0.3f, 5, 6, "잠긴 나무"), C("산천어", 0.2f, 7, 9), C("무지개송어", 0.4f, 7, 18, "동쪽 물가"), C("열목어", 1.6f, 9, 7.5, "폭포 밑"),
            C("무지개송어", 0.9f, 11, 18.5, "동쪽 물가"), C("산천어", 0.2f, 12, 9), C("쏘가리", 0.7f, 13, 19.4, "먼 물가"), C("메기", 1.8f, 17, 22, "잠긴 나무"), C("산천어", 0.2f, 18, 9.5), C("피라미", 0.03f, 18, 13), C("산천어", 0.4f, 19, 9),
        };
        for (int i = 0; i < 6; i++) all.Add(C(i % 3 == 0 ? "산천어" : "피라미", 0.05f, 14, 12 + i * 0.2));
        all = all.OrderBy(c => c.hours).ToList();
        foreach (var (what, day, hour) in new[] { ("spate", 1, 18.0), ("glimpse 잉어", 3, 15.0), ("old 무지개송어", 4, 18.4), ("glimpse 열목어", 6, 7.0), ("lost near", 7, 18.0), ("old 무지개송어", 7, 18.4), ("ground Mouth", 8, 20.0), ("crucian spawn", 9, 6.0), ("glimpse 쏘가리", 10, 19.0), ("lost broke", 15, 10.0), ("glimpse 자치", 16, 20.0), ("ground Downwind", 16, 12.0) }) Diary.Saw(what, day * 24 + hour);
        for (int day = 0; day < 20; day++) Diary.Saw("cast", day * 24 + (day == 10 ? 9 : 14));
        var nights = Enumerable.Range(0, 20).Select(d => Diary.Days(all, d * 24 + 23.9, 1).SingleOrDefault() ?? $"{d + 1}일째 (아무것도 적지 않음)").ToList();
        foreach (var n in nights) TestContext.WriteLine("NIGHT " + n);
        var left = Diary.Days(all, 20 * 24 + 21, 30);
        foreach (var d in left) TestContext.WriteLine("LEFT " + d);
        foreach (var (water, notes) in Diary.Undrawn(all)) TestContext.WriteLine($"WATER {water}: {string.Join(" / ", notes)}");
        Assert.That(left, Has.None.StartsWith("13일째"), "an ordinary day is left out");
        Assert.That(left.Single(d => d.StartsWith("6일째")), Does.Contain("넓은 등은 잉어였다."), "seen first, then met");
        Assert.That(left.Count(d => d.Contains("처음")), Is.LessThanOrEqualTo(3));
        var waters = Diary.Undrawn(all);
        Assert.That(waters.Select(w => w.water), Is.EqualTo(new[] { "개울", "먼 물가", "호수 한가운데" }));
        Assert.That(waters[2].notes.Single(), Does.StartWith("17일째 저녁, ").And.Not.Contain("자치"));
        Diary.Restore(null);
        Assert.That(Diary.Undrawn(None), Is.Empty);
    }

    /// A made-up season: a little fishing every day, the signs of the weather seen on most evenings. From the eleventh evening to the fortieth the leaf has something new to suggest. The log shows it.
    [Test]
    public void TheEveningsUpToTheFortiethAreNotAlike()
    {
        var dice = new System.Random(4);
        var all = new List<Catch>();
        string[] kinds = { "무지개송어", "산천어", "피라미", "붕어", "곤들매기", "메기", "쏘가리" }, places = { "동쪽 물가", "개울", "동쪽 물가", "잠긴 나무", "거울 못", "잠긴 나무", "먼 물가" };
        double[] hours = { 18, 9, 13, 6, 10, 22, 19 };
        Diary.Saw("old 무지개송어", 4 * 24 + 18); Diary.Saw("glimpse 열목어", 6 * 24 + 7); Diary.Saw("glimpse 잉어", 8 * 24 + 15);
        var ideas = new List<string>();
        for (int day = 0; day < 40; day++)
        {
            Diary.Saw("cast", day * 24 + 8);
            if (day == 22) all.Add(C("열목어", 1.5f, day, 7, "폭포 밑"));
            if (day == 24) Diary.Saw("glimpse 빙어", day * 24 + 7);
            if (day == 27) Diary.Saw("lost broke", day * 24 + 18);
            if (day == 30) Diary.Saw("glimpse 자치", day * 24 + 19);
            if (day == 33) { Diary.Saw("old 산천어", day * 24 + 6); Diary.Saw("old 산천어 on", day * 24 + 7); Diary.Saw("old 무지개송어 on", day * 24 + 18); }
            if (day > 0 && Spawn.Tomorrow(day * 24 - 4)) Diary.Saw("crucian spawn", day * 24 + 6);
            for (int i = 0; i < 1 + day % 3; i++) { int k = dice.Next(System.Math.Min(kinds.Length, 2 + day / 2)); all.Add(C(kinds[k], (float)(0.1 + dice.NextDouble()), day, hours[k], places[k], "float")); }
            if (Tomorrow.Rain(day * 24 + 20)) Diary.Saw("omen rain", day * 24 + 20);
            if (Tomorrow.Mist(day * 24 + 21) > 0.3f) Diary.Saw("omen mist", day * 24 + 21);
            if (Spawn.Tomorrow(day * 24 + 20)) Diary.Saw("omen spawn", day * 24 + 20);
            if (day < 10) continue;
            double now = day * 24 + 21.5;
            var ahead = Diary.Ahead(all, now, Nothing);
            var idea = Diary.Idea(all, now, k => k == "drift", new[] { "섬", "거울 못", "잠긴 나무" });
            TestContext.WriteLine($"DIARY {day + 1}: {string.Join(" ", ahead)} | {idea}");
            ideas.Add(idea);
            Assert.That(Diary.Idea(all, now + 0.5, k => k == "drift", new[] { "섬", "거울 못", "잠긴 나무" }), Is.EqualTo(idea), "the same when opened again");
            if (day is 19 or 39) foreach (var d in Diary.Days(all, now, 20)) TestContext.WriteLine("DIARY " + d);
            if (day == 33) Assert.That(ahead, Has.Some.EqualTo("놓친 큰 산천어와 큰 무지개송어는 아직 나오지 않을 것이다."));
        }
        var said = ideas.Where(i => i != null).ToList();
        Assert.That(said.Count, Is.GreaterThanOrEqualTo(26), "hardly an evening without");
        for (int i = 0; i < ideas.Count; i++) if (ideas[i] != null) Assert.That(ideas.Skip(i + 1).Take(3), Has.None.EqualTo(ideas[i]));
        Assert.That(Diary.Idea(None, 300, Nothing, new[] { "섬" }), Is.Null, "nothing landed yet: nothing to go by");
    }

    [Test]
    public void AnOldFishLeavesATrail()
    {
        Diary.Saw("old 무지개송어", 2 * 24 + 18); Diary.Saw("old 무지개송어", 4 * 24 + 6); Diary.Saw("old 무지개송어 on", 4 * 24 + 6.2);
        string Line(List<Catch> all) => Diary.Trail("무지개송어", "쓰러진 전나무 끝", all);
        Assert.That(Line(None), Is.EqualTo("쓰러진 전나무 끝의 큰 무지개송어. 3일째 저녁, 5일째 새벽에 보았다. 5일째 새벽에 놓쳤다."));
        Assert.That(Diary.Ahead(None, 4 * 24 + 18, Nothing).Single(), Does.Contain("아직"));
        Assert.That(Diary.Ahead(None, 5 * 24 + 18, Nothing).Single(), Does.Contain("내일쯤"));
        Assert.That(Diary.Ahead(None, 7 * 24 + 18, Nothing), Is.Empty);
        // A small one straight after is not the old one; the old one landed was not lost.
        Assert.That(Line(new() { C("무지개송어", 0.4f, 4, 7) }), Does.Contain("놓쳤다"));
        Assert.That(Line(new() { C("무지개송어", 2.6f, 4, 7) }), Does.Not.Contain("놓쳤다"));
    }

    [Test]
    public void TheMapKnowsWhatWasLandedWhere()
    {
        var met = new List<Catch> { C("열목어", 1, 2, 7, "폭포 밑"), C("산천어", 0.2f, 2, 8, "폭포 턱 밑"), C("산천어", 0.2f, 3, 8, "폭포 밑"), C("피라미", 0.02f, 3, 8, null), C("무지개송어", 1, 3, 8, "동쪽 물가") };
        Assert.That(Diary.At("폭포", met), Is.EqualTo("산천어, 열목어"));
        Assert.That(Diary.At("야영지", met), Is.EqualTo("무지개송어"));
        Assert.That(Diary.At("섬", met), Is.Null);
    }

    [Test]
    public void AGlimpseNamesNobody()
    {
        Assert.That(Diary.Glimpse("열목어"), Is.Null);
        foreach (var s in Species.All) Diary.Saw("glimpse " + s.name, 2 * 24 + 7);
        foreach (var s in Species.All) if (Diary.Glimpse(s.name) is { } line) Assert.That(line, Does.StartWith("3일째 새벽, ").And.Not.Contain(s.name));
        Assert.That(Diary.Glimpse("열목어"), Is.Not.Null);
        Diary.Restore(null);
        Diary.Saw("glimpse 열목어", 2 * 24 + 7);
        Assert.That(Diary.Days(None, 2 * 24 + 9, 8).Single(), Does.Contain("뛰어올랐다"));
        Assert.That(Diary.Days(new() { C("열목어", 1, 4, 7) }, 4 * 24 + 9, 8)[0], Does.Not.Contain("뛰어올랐다"), "known now");
    }

    /// As the game wrote it before there was a diary: fish without `by`, the hints that were told, no "diary".
    const string Before = @"{""version"":1,""parts"":[
        {""name"":""catches"",""data"":""{\""value\"":[{\""kind\"":\""무지개송어\"",\""kg\"":1.5,\""hours\"":18.25,\""where\"":\""동쪽 물가\"",\""released\"":false},{\""kind\"":\""붕어\"",\""kg\"":0.4,\""hours\"":101.5,\""where\"":\""잠긴 나무\"",\""released\"":true}]}""},
        {""name"":""hints"",""data"":""{\""value\"":[\""float\"",\""omen rain\"",\""spate\""]}""}]}";

    [Test]
    public void AJourneyFromBeforeTheDiaryOpensOnItsOwnDays()
    {
        string folder = Save.Folder = Path.Combine(Path.GetTempPath(), "wildcamping-test-" + System.Guid.NewGuid());
        try
        {
            Directory.CreateDirectory(folder);
            Save.Close();
            List<Catch> catches = new();
            List<string> told = new();
            Save.Part("catches", () => catches, list => catches = list);
            Save.Part("hints", () => told, list => told = list);
            Save.Part("diary", () => Diary.Seen, Diary.Restore);
            File.WriteAllText(Path.Combine(folder, "save.json"), Before);
            Assert.That(Save.Continue());
            Assert.That(Diary.Seen, Is.Empty);
            Assert.That(Diary.Days(catches, 5 * 24, 8).Count, Is.EqualTo(2));
            Assert.That(Diary.Learnt(catches, told.Contains).Single(), Does.StartWith("비 온 뒤"));
            Diary.Saw("spate", 130);
            Assert.That(Save.Write());
            Diary.Restore(null);
            Assert.That(Save.Continue());
            Assert.That(Diary.Seen.Single().what, Is.EqualTo("spate"));
            Assert.That(Diary.Seen[0].hours, Is.EqualTo(130));
        }
        finally { Save.Close(); Save.Folder = null; Directory.Delete(folder, true); }
    }

    /// Every place has fish of the table, a line that only wonders before the first one, and names nobody who was not landed there.
    [Test]
    public void APlaceTellsOnlyWhatWasFoundOut()
    {
        foreach (var r in Beats.All)
        {
            string blank = Beats.Line(r, None);
            foreach (var kind in Species.All) Assert.That(blank, Does.Not.Contain(kind.name), r.name);
            Assert.That(Species.All.Count(k => Enumerable.Range(0, 24).Any(h => Beats.Lives(k, r, h + 0.5f))), Is.GreaterThan(0), r.name + " has fish");
        }
        var bend = Beats.All.First(r => r.name == Beats.Bend);
        var one = C("산천어", 0.2f, 1, 18.5, by: "fly:0"); one.reach = Beats.Bend;
        var all = new List<Catch> { one, C("붕어", 0.3f, 1, 7, "잠긴 나무", "bait:6"), C("산천어", 0.2f, 1, 9) };
        Assert.That(Beats.Line(bend, all), Is.EqualTo("산천어 저녁에 파리로. 하나는 아직 못 만났다."), "the eel is not named");
        Assert.That(Beats.Line(Beats.All.First(r => r.name == Beats.Wood), all), Does.StartWith("붕어 새벽에 찌로."), "a catch from before is found by its place on the map");
        Assert.That(Beats.Line(Beats.All.First(r => r.name == Beats.Run), all), Does.StartWith("빠른 물속"), "of an old one in the brook nobody knows where");
    }

    /// Two hundred days, with the boat and without, of somebody who does the first wish of each day: two or three every morning, at places apart, all to be had that day, and what was done stands in the diary.
    [Test]
    public void EachMorningBringsSomethingToTry()
    {
        Assert.That(Wishes.Choose(None, 30), Is.False, "first a fish");
        var all = new List<Catch> { C("무지개송어", 0.4f, 0, 18.5, "동쪽 물가") };
        var words = new HashSet<string>();
        var yesterday = new List<string>();
        for (int day = 1; day < 200; day++)
        {
            Assert.That(Wishes.Choose(all, day * 24 + 2), Is.False);
            Assert.That(Wishes.Choose(all, day * 24 + 5, day % 3 != 0), Is.True, $"day {day}");
            Assert.That(Wishes.Choose(all, day * 24 + 9), Is.False, "once a day");
            var today = Wishes.Of(day, all);
            Assert.That(today.Count, Is.InRange(2, 3));
            Assert.That(today.Select(w => w.wish.place).Distinct().Count(), Is.EqualTo(today.Count));
            Assert.That(today.Select(w => w.wish.Words).Intersect(yesterday), Is.Empty, "not two days running");
            yesterday = today.Select(w => w.wish.Words).ToList();
            Assert.That(today.Count(w => Wishes.Late(w.wish, day * 24 + 5)), Is.LessThan(2), "one for the night at most");
            if (day % 3 == 0) Assert.That(today.Exists(w => w.wish.place is Beats.Drop or Beats.Isle), Is.False, "no boat");
            foreach (var (w, done) in today) { Assert.That(Wishes.Able(w, day * 24 + 5), w.Words); Assert.That(done, Is.False); words.Add(w.Words); }
            if (System.Environment.GetEnvironmentVariable("SAY") != null) System.Console.WriteLine($"{day + 1}: {string.Join(" / ", today.Select(w => w.wish.Words))}");
            var first = today[day % today.Count].wish;
            string by = first.way switch { "fly" => "fly:0", "ledger" => "ledger:6", null => "bait:6", var way => way };
            if (first.back == Noon.Plan) Noon.Saw("산천어", 0.25f, 0.2f, day * 24 + 11.9);
            all.Add(new Catch { kind = first.kind ?? "산천어", kg = 0.2f, hours = day * 24 + (first.part switch { "새벽" => 6, "아침" => 9, "저녁" => 19, "밤" => 22, _ => 12 }), where = "개울", reach = first.place, by = by });
            Assert.That(Wishes.Of(day, all)[day % today.Count].done, first.Words);
            Assert.That(Diary.Days(all, day * 24 + 23, 1)[0], first.back == Noon.Plan ? Does.Contain("25cm 산천어였다") : Does.Contain("해 보려던 대로 ").And.Contain(first.Words));
        }
        Assert.That(words.Count, Is.GreaterThan(15), "not the same every day");
    }

    /// A carp breaks the line at the drowned wood in the evening: the notebook says when and with what to go back, a morning later it is the first wish, and the next carp there ends it.
    [Test]
    public void WhatGotAwayIsGoneBackFor()
    {
        void Lose(string kind, string reach, float kg, double clock, string way = "float", string bait = "지렁이", Returns.How how = Returns.How.Broke, List<Catch> all = null) => Returns.Lost(kind, reach, way, bait, kg, how, all ?? None, clock);
        var met = new List<Catch> { C("산천어", 0.2f, 1, 9), C("잉어", 1.5f, 1, 18, "잠긴 나무") };
        Lose("산천어", Beats.Bend, 0.1f, 3 * 24 + 10, all: met); Lose("열목어", Beats.Pool, 2, 3 * 24 + 18); Lose(Species.Taimen, Beats.Drop, 7, 3 * 24 + 20); Lose("잉어", null, 4, 3 * 24 + 18);
        Assert.That(Returns.Open(met, 3 * 24 + 21), Is.Empty, "a small one, a protected one, the only one, no place");
        Lose("잉어", Beats.Wood, 3.4f, 3 * 24 + 18.5, all: met);
        Diary.Restore(Diary.Seen.ToList()); // as a save gives it back
        Assert.That(Returns.Open(met, 3 * 24 + 19).Single().Line, Does.StartWith("4일째 ").And.Contain("저녁, 잠긴 나무에서 잉어가 줄을 끊고 갔다. 같은 때 지렁이 찌로 다시 갈 것."));
        Assert.That(Diary.Days(met, 3 * 24 + 23, 1)[0], Does.Contain("잠긴 나무에서 잉어가 줄을 끊고 갔다."));
        Assert.That(Wishes.Choose(met, 4 * 24 + 6), Is.True);
        var today = Wishes.Of(4, met);
        Assert.That(today[0].wish.Words, Is.EqualTo("저녁에 잠긴 나무에서 지렁이 찌로 놓친 잉어 다시"));
        Assert.That((today[0].wish.Corner(4 * 24 + 18), today[0].wish.Corner(4 * 24 + 9), today[0].wish.Rig, today[1].wish.Rig), Is.EqualTo(("잠긴 나무에서 놓친 잉어 다시", "저녁에 잠긴 나무에서 놓친 잉어 다시", "지렁이 찌로", "")));
        Assert.That(today.Count, Is.InRange(2, 3));
        Assert.That(Wishes.Next(today, 4 * 24 + 9)?.Words, Is.Not.EqualTo(today[0].wish.Words), "not while its hour is far");
        Assert.That(Wishes.Next(today, 4 * 24 + 18)?.Words, Is.EqualTo(today[0].wish.Words));
        Assert.That(Returns.Met("잉어", Beats.Wood, 4.6f, met, 4 * 24 + 18), Is.EqualTo(". 놓친 놈보다 크다"));
        met.Add(new Catch { kind = "잉어", kg = 4.6f, hours = 4 * 24 + 18, where = "잠긴 나무", reach = Beats.Wood, by = "bait:6" });
        Assert.That(Returns.Open(met, 4 * 24 + 19), Is.Empty);
        Assert.That(Wishes.Of(4, met)[0].done, Is.True);
        Assert.That(Diary.Days(met, 4 * 24 + 23, 1)[0], Does.EndWith("잠긴 나무에서 놓쳤던 잉어를 다시 만나 낚았다.").And.Not.Contain("잉어 한 마리"), "the same fish once");

        // One never met keeps its name to itself, waits for the water it came with, and is let be after ten days.
        double night = Enumerable.Range(5, 60).Select(d => d * 24 + 22.0).First(t => Spate.At(t) > 0.35f);
        Lose(Species.Eel, Beats.Bend, 0.8f, night, "ledger", how: Returns.How.Threw, all: met);
        Assert.That(Returns.Open(met, night + 1).Single().Line, Does.Contain("이름 모를 놈이 바늘을 털고 갔다. 비에 개울이 불은 밤에 지렁이 봉돌로").And.Not.Contain(Species.Eel));
        for (int d = (int)(night / 24) + 1; d < night / 24 + 10; d++)
        {
            Wishes.Choose(met, d * 24 + 6);
            foreach (var (w, _) in Wishes.Of(d, met)) if (w.back != null && w.kind != null) { Assert.That(Spate.At(d * 24 + 22.5), Is.GreaterThan(0.25f), "only when the brook is up"); Assert.That(w.Words, Does.Not.Contain(Species.Eel)); }
        }
        Assert.That(Returns.Open(met, night + 241), Is.Empty);
    }

    /// The sixth of those that showed themselves met, the notebook goes on: larger ones that do come there, or a way not tried with that kind; only a heavier fish makes the first come true.
    [Test]
    public void AfterTheSixthComeLargerOnesAndOtherWays()
    {
        var met = new List<Catch>();
        foreach (var kind in new[] { "쏘가리", "잉어", "열목어", Species.Catfish, "빙어" }) met.Add(C(kind, 0.5f, 1, 9));
        Assert.That(Quarry.AllMet(met), Is.False);
        Assert.That(Quarry.AllMet(met, Species.Silver), Is.True);
        met.Add(C(Species.Silver, 0.3f, 2, 6));
        int larger = 0, other = 0;
        for (int day = 5; day < 25; day++)
        {
            Assert.That(Wishes.Choose(met, day * 24 + 5), Is.True);
            foreach (var (w, done) in Wishes.Of(day, met))
            {
                Assert.That(done, Is.False);
                if (w.kind != null && w.way != null) other++;
                if (w.Over == 0) continue;
                larger++;
                float best = met.Where(c => c.kind == w.kind).Max(c => c.kg);
                Assert.That(w.Words, Does.Contain(" kg 넘는 " + w.kind).And.Length.LessThan(40));
                Assert.That(w.Over, Is.GreaterThan(best));
                Assert.That(w.Corner(day * 24 + 1), Does.Contain(w.Words[^8..]));
                Catch Now(float kg) => new() { kind = w.kind, kg = kg, hours = day * 24 + 20, reach = w.place, by = "float" };
                Assert.That((w.Fits(Now(w.Over)), w.Fits(Now(w.Over + 0.05f)), w.Hunt), Is.EqualTo((false, true, false)));
            }
        }
        Assert.That(larger, Is.GreaterThan(5));
        Assert.That(other, Is.GreaterThan(5));
    }

    /// What was eaten by the waiting rod and made at the fire stands in the day's note.
    [Test]
    public void TheNightsMealIsWrittenDown()
    {
        Diary.Restore(null);
        Diary.Saw("made Seat", 42);
        Diary.Saw("supper dried 붕어", 46);
        Assert.That(Diary.Days(new(), 47, 3), Is.EqualTo(new[] { "2일째. 불가에서 털 방석을 만들었다. 밤 물가에서 방울을 기다리며 말린 붕어를 뜯어 먹었다." }));
        Diary.Saw("supper soup", 46.5);
        Assert.That(Diary.Days(new(), 47, 3)[0], Does.EndWith("말린 붕어를 뜯고 뜨거운 국을 마셨다."));
        Diary.Restore(null);
        Diary.Saw("trap 3", 24 + 9);
        Assert.That(Diary.Days(new(), 47, 3)[0], Is.EqualTo("2일째. 아침에 통발을 걷었더니 피라미 세 마리가 들어 있었다."));
        Diary.Restore(null);
        Diary.Saw("smoked 붕어", 24 + 15);
        Diary.Saw("supper smoked 붕어", 46);
        Assert.That(Diary.Days(new(), 47, 3)[0], Is.EqualTo("2일째. 훈연대에서 붕어를 내렸다. 밤 물가에서 방울을 기다리며 훈제 붕어를 뜯어 먹었다."));
        Diary.Restore(null);
        Diary.Saw("trap 0", 24 + 9);
        Assert.That(Diary.Days(new(), 47, 3)[0], Does.EndWith("걷었더니 비어 있었다."));
    }

    /// A broad back seen in the evening: from the next morning it is the thing to go after, with worms to dig and bait to throw before its hour, day after day until the first carp gives it a name.
    [Test]
    public void WhatShowedItselfIsGoneAfter()
    {
        var met = new List<Catch> { C("산천어", 0.2f, 1, 9) };
        Assert.That(Quarry.Open(met, 40), Is.Empty);
        Assert.That(Wishes.Choose(met, 2 * 24 + 5), Is.True);
        Assert.That(Wishes.Of(2, met)[0].wish.Words, Is.EqualTo("저녁에 잠긴 나무에서 물을 지켜보며 한 마리"), "where to look for the first");
        Diary.Saw("glimpse 잉어", 2 * 24 + 15, 12, -30);
        Assert.That(Wishes.Choose(met, 2 * 24 + 15), Is.True, "the same day, while its hour lasts");
        Assert.That(Wishes.Choose(met, 2 * 24 + 15.5), Is.False);
        Assert.That(Wishes.Of(2, met).Count(w => w.wish.back != null), Is.EqualTo(1), "in the place of looking out for one");
        Diary.Saw("glimpse 잉어", 3 * 24 + 18, 14, -31);
        Assert.That(Quarry.Where("잉어", out float x, out float z) && x == 14 && z == -31);
        Assert.That(Quarry.Where("열목어", out _, out _), Is.False);
        for (int day = 4; day < 7; day++)
        {
            Assert.That(Wishes.Choose(met, day * 24 + 5), Is.True);
            var today = Wishes.Of(day, met);
            var hunt = today.Single(w => w.wish.Hunt).wish;
            Assert.That((hunt.Words, hunt.Corner(day * 24 + 18), hunt.Rig), Is.EqualTo(("저녁에 잠긴 나무에서 지렁이 찌로 넓은 등 노리기", "잠긴 나무에서 넓은 등 노리기", "지렁이 찌로")));
            Assert.That(Quarry.Ready(today, day * 24 + 9, 0, false), Is.Null, "too early");
            Assert.That(Quarry.Ready(today, day * 24 + 14, 1, false)?.words, Is.EqualTo("저녁에 넓은 등을 노릴 지렁이  1 / 2"));
            Assert.That(Quarry.Ready(today, day * 24 + 14, 2, false), Is.Null);
            Assert.That(Quarry.Ready(today, day * 24 + 16, 2, false)?.feed, Is.True);
            Assert.That(Quarry.Ready(today, day * 24 + 16, 1, true), Is.Null, "fed, and one for the hook");
            Assert.That(Quarry.Ready(today, day * 24 + 19, 0, false), Is.Null, "its hour has begun: the line first");
        }
        Assert.That(Quarry.Open(met, 6 * 24).Single().Lines(6 * 24).Single(), Does.StartWith("4일째 저녁, 죽은 나무 사이에서 넓은 등이").And.Not.Contain("잉어"));
        Assert.That(Quarry.Named("잉어", met), Is.EqualTo(". 넓은 등이 이것이었다"));
        Assert.That(Quarry.Named("붕어", met), Is.Empty);
        met.Add(new Catch { kind = "잉어", kg = 2, hours = 6 * 24 + 18, reach = Beats.Shore, by = "bait:6" });
        Assert.That(Wishes.Of(6, met).Single(w => w.wish.Hunt).done, Is.True, "wherever it was met");
        Diary.Saw("glimpse 쏘가리", 6 * 24 + 18.2);
        Assert.That(Wishes.Choose(met, 6 * 24 + 18.3), Is.True, "and the next one, the same evening");
        Assert.That(Wishes.Next(Wishes.Of(6, met), 6 * 24 + 18.4)?.Words, Is.EqualTo("저녁에 호숫가에서 루어로 잔고기 쫓던 놈 노리기"));
        Diary.Seen.RemoveAll(s => s.what == "glimpse 쏘가리");
        Assert.That(Quarry.Open(met, 6 * 24 + 19), Is.Empty);
        // Each of them can be had where and when one is sent for it, the protected one too, and one that has not been seen for ten days comes to mind only every other day.
        Species.CharsUnderTheFall();
        foreach (var (kind, hour) in new[] { ("쏘가리", 18.0), ("열목어", 7.0), (Species.Catfish, 1.0), ("빙어", 7.0), (Species.Silver, 7.0) })
        {
            Diary.Restore(null);
            Diary.Saw("glimpse " + kind, 10 * 24 + hour);
            var one = Quarry.Open(met, 10 * 24 + hour + 1).Single();
            Assert.That(Wishes.Able(one.Wish, 11 * 24 + 4), kind);
            Assert.That(string.Join("", one.Lines(11 * 24)) + one.Wish.Words + Quarry.Told(kind, met), Does.Not.Contain(kind));
            Assert.That(Quarry.Told(kind, met).Length, Is.LessThan(62));
            Assert.That(Quarry.Open(met, 21 * 24), Is.Empty);
            Assert.That(Quarry.Open(met, 22 * 24).Single().Kind, Is.EqualTo(kind));
        }
    }

    /// The second and third week of one who saw them all in the first days and met none, and of one who met all but the one seen: no day without a wish that names a fish, or an hour to be at the water.
    [Test]
    public void NoDayOfTheSecondWeekIsWithoutANamedWish()
    {
        var signs = new[] { ("쏘가리", 18.0, Beats.Shore), ("잉어", 18.0, Beats.Wood), ("열목어", 7.0, Beats.Pool), (Species.Catfish, 22.0, Beats.Shore), ("빙어", 7.0, Beats.Isle), (Species.Silver, 7.0, Beats.Pool) };
        foreach (bool met in new[] { false, true })
        {
            Diary.Restore(null);
            var all = new List<Catch>();
            for (int day = 0; day < 21; day++)
            {
                if (day is > 0 and < 7 && signs[day - 1] is var (kind, hour, reach))
                    if (met && day > 1) all.Add(new Catch { kind = kind, kg = 0.8f, hours = day * 24 + hour, reach = reach, by = "float" });
                    else Diary.Saw("glimpse " + kind, day * 24 + hour);
                all.Add(new Catch { kind = "산천어", kg = 0.3f, hours = day * 24 + 9.5, where = "개울", reach = Beats.Bend, by = "fly:0" });
                Wishes.Choose(all, (day + 1) * 24 + 4.2);
                Assert.That(Wishes.Of(day + 1, all).Exists(w => w.wish.kind != null || w.wish.part != null && w.wish.back != Noon.Plan), Is.True, $"met {met}, day {day + 2}: " + string.Join(" / ", Wishes.Of(day + 1, all).Select(w => w.wish.Words)));
            }
        }
        Diary.Restore(null);
    }

    /// After an evening in vain one line more, of what was amiss by the fish's own rules; three at most, the last one all there is to do.
    [Test]
    public void TheGuessGrows()
    {
        Spot At(float depth, Offer offer = Offer.Worm, double clock = 3 * 24 + 18, Waters waters = Waters.Lake | Waters.Bay) => new() { waters = waters, depth = depth, hour = (float)(clock % 24), clock = clock, offer = offer };
        Assert.That(Quarry.Missing("잉어", At(2, Offer.Plain), true, true), Is.EqualTo("bare"));
        Assert.That(Quarry.Missing("잉어", At(2, Offer.Lure), false, true), Is.EqualTo("bait"));
        Assert.That(Quarry.Missing("잉어", At(0.7f), false, true), Is.EqualTo("shallow"));
        Assert.That(Quarry.Missing("잉어", At(2), false, false), Is.EqualTo("feed"));
        Assert.That(Quarry.Missing("잉어", At(2), false, true), Is.Empty);
        Assert.That(Quarry.Missing("잉어", At(2, clock: 3 * 24 + 9), false, true), Is.Null, "not its hour: nothing to learn");
        Assert.That(Quarry.Missing("쏘가리", At(2, Offer.Lure), false, false), Is.EqualTo("rocks"));
        Assert.That(Quarry.Missing("쏘가리", At(2, Offer.Lure, waters: Waters.Lake | Waters.Rocks), false, false), Is.Empty);
        double full = Enumerable.Range(3, 40).Select(d => d * 24 + 22.0).First(t => Moon.Lit(t) > 0.9f), dark = Enumerable.Range(3, 40).Select(d => d * 24 + 22.0).First(t => Moon.Lit(t) < 0.1f);
        Assert.That(Quarry.Missing(Species.Catfish, At(2, clock: full), false, true), Is.EqualTo("moon"));
        Assert.That(Quarry.Missing(Species.Catfish, At(2, clock: dark), false, true), Is.Empty);

        Diary.Saw("glimpse 잉어", 2 * 24 + 18);
        List<string> Lines(double clock) => Quarry.Open(None, clock).Single().Lines(clock);
        Quarry.Tried("잉어", "bare", 3 * 24 + 18); Quarry.Tried("잉어", "feed", 3 * 24 + 19);
        Assert.That(Lines(3 * 24 + 19.5).Count, Is.EqualTo(1), "the evening is not over");
        Assert.That(Lines(3 * 24 + 21.5)[1], Is.EqualTo("4일째 저녁, 미리 뿌려 둔 것이 없었다. 한 시간쯤 앞서 지렁이를 뿌려 볼 것."), "one a day, the latest");
        Quarry.Tried("잉어", "feed", 4 * 24 + 18);
        Assert.That(Lines(5 * 24).Count, Is.EqualTo(2), "the same thing once");
        Quarry.Tried("잉어", "", 5 * 24 + 18);
        Assert.That(Lines(6 * 24).Count, Is.EqualTo(4));
        Assert.That(Lines(6 * 24)[3], Does.StartWith("네 시쯤 지렁이 한 줌"));
        Quarry.Tried("잉어", "shallow", 6 * 24 + 18);
        Assert.That(Lines(7 * 24).Count, Is.EqualTo(4), "three beside the first guess, never more");
    }

    /// The sheet on the island tells of the first one not yet seen, of the same until it is met, then of another; and it opens the hunt.
    [Test]
    public void TheIslandsSheetTellsOfOne()
    {
        Diary.Saw("glimpse 쏘가리", 24 + 18);
        var met = new List<Catch> { C("산천어", 0.2f, 1, 9), C("쏘가리", 0.5f, 1, 19) };
        Assert.That(Quarry.Read(met, 2 * 24 + 5).Single(), Does.StartWith("7월 14일. 저녁. 잠긴 나무"));
        Assert.That(Quarry.Read(met, 2 * 24 + 9).Count, Is.EqualTo(1), "the same again");
        Assert.That(Wishes.Choose(met, 2 * 24 + 9), Is.True);
        Assert.That(Wishes.Of(2, met).Single(w => w.wish.Hunt).wish.Words, Is.EqualTo("저녁에 잠긴 나무에서 지렁이 찌로 넓은 등 노리기"));
        Assert.That(Quarry.Open(met, 2 * 24 + 9).Single().Lines(2 * 24 + 9)[0], Does.StartWith("섬 쪽지에 적혀 있던 넓은 등. "));
        met.Add(C("잉어", 2, 2, 18));
        Assert.That(Quarry.Read(met, 3 * 24 + 9).Last(), Does.StartWith("5월 20일"));
        foreach (var kind in new[] { "열목어", Species.Catfish, "빙어", Species.Silver }) { met.Add(C(kind, 1, 4, 9)); Assert.That(Quarry.Read(met, 5 * 24).Count, Is.EqualTo(2)); }
        Assert.That(string.Join("", Quarry.Read(met, 5 * 24)), Does.Not.Contain("곤들매기").And.Not.Contain("메기"));
    }

    /// Lines no version wrote, or of a place or a kind that is gone, are passed over; the good one among them stays.
    [Test]
    public void ABrokenLineDoesNotStopTheNotebook()
    {
        var hours = 3 * 24 + 18.5;
        Diary.Restore(new[] { null, "away ", "away 잉어", "away 잉어|잠긴 나무|float|지렁이|x|1|1", "away 잉어|잠긴 나무|float|지렁이|3.4|?|1", "away 잉어|산정 호수|float||3.4|1|1", "away 용|잠긴 나무|float||3.4|1|1", "away 잉어|잠긴 나무|||3.4|9|0", "wish ", "wish 없는 곳|용|lure|밤|뭔가" }
            .Select(w => new Diary.Sighting { what = w, hours = hours }).ToList());
        var met = new List<Catch> { C("산천어", 0.2f, 1, 9) };
        Assert.That(Returns.Open(met, hours + 1).Single().Line, Does.Contain("이름 모를 놈"), "a way or an end not known is told as the plainest one");
        Diary.Days(met, hours + 1, 8); Diary.Ahead(met, hours + 1, Nothing); Diary.Learnt(met, Nothing); Wishes.Of(3, met); Returns.Met("잉어", Beats.Wood, 1, met, hours + 1);
        Assert.That(Wishes.Choose(met, 4 * 24 + 6), Is.True);
    }

    /// One who loses nothing is led on by the own catches, and never by chance alone.
    [Test]
    public void OnesOwnBestLeadsOn()
    {
        Catch Trout(float kg, int day, double hour) => new() { kind = "무지개송어", kg = kg, hours = day * 24 + hour, reach = Beats.Shore, by = "bait:6" };
        var all = new List<Catch> { Trout(0.5f, 1, 12), Trout(0.6f, 2, 13), Trout(1.1f, 2, 18) };
        Assert.That(Diary.Best(all), Is.Empty, "three are too few");
        all.Add(Trout(1.4f, 3, 18.5));
        Assert.That(Diary.Best(all).Single().text, Is.EqualTo("호숫가에서 낚은 무지개송어는 저녁에 온 것이 더 컸다. 1.4kg까지 보았으니 그때 다시 가 볼 것."));
        Assert.That(Diary.Idea(all, 4 * 24 + 8, Nothing, new[] { "섬" }), Is.EqualTo(Diary.Best(all).Single().text));
        all[0] = Trout(0.5f, 1, 18);
        Assert.That(Diary.Best(all).Single().text, Is.EqualTo("호숫가에서 낚은 무지개송어 네 마리 가운데 4일째 저녁의 1.4kg짜리가 가장 컸다. 같은 때 더 큰 놈을 노려 볼 것."));
        all.Add(Trout(2.3f, 3, 19));
        Assert.That(Diary.Best(all), Is.Empty, "none much bigger comes there");
        // By day as big ones come as at noon: that the morning's were bigger is luck and not told as a rule.
        Assert.That(Diary.Best(new() { Trout(0.4f, 1, 12), Trout(0.4f, 2, 13), Trout(0.9f, 1, 9), Trout(1, 2, 10) }).Single().text, Does.Contain("가장 컸다"));
    }

    [Test]
    public void AFishShowsWhatToTie()
    {
        Catch On(string kind, double hour, string reach, bool released = false, string by = "float") => new() { kind = kind, kg = 0.3f, hours = 24 + hour, reach = reach, released = released, by = by, where = "개울" };
        string Opened(Catch c) => string.Join(" ", Openings.All.Where(o => Openings.Open(o.key, new() { c })).Select(o => o.key));
        Assert.That(Opened(On("산천어", 9, Beats.Run)), Is.EqualTo("larva"));
        Assert.That(Opened(On("산천어", 9, Beats.Run, true)), Is.EqualTo(""), "let go, nobody saw its stomach");
        Assert.That(Opened(On("메기", 22, Beats.Shore, true)), Is.EqualTo("dark"));
        Assert.That(Opened(On("피라미", 9, Beats.Shore, true)), Is.EqualTo("silver"));
        var all = new List<Catch> { On("피라미", 9, Beats.Shore, true), On("피라미", 33, Beats.Shore, true) };
        Assert.That((Openings.On(1, all).Count(), Openings.On(2, all).Count()), Is.EqualTo((1, 0)), "learnt once");
        Assert.That(Hatches.Matches(new Dressing(Hatches.Hopper, 1.3f), Insect.Mayfly), Is.False);
        Assert.That(Hatches.Name(new Dressing(Hatches.Larva, 1)), Is.EqualTo("손수 맨 날도래 님프"));
        Assert.That((Retrieve.LureLiking("메기", false, 23, 0, true), Retrieve.LureLiking("무지개송어", false, 13, 0, true), Retrieve.LureLiking("무지개송어", true, 13, 0, true)), Is.EqualTo((1.3f, 0.85f, 1.3f)));
    }
}
