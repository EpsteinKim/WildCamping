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
        Assert.That(Diary.Days(None, 8), Is.Empty);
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
        Diary.Saw("crucian spawn", 9 * 24 + 6);
        var days = Diary.Days(met, 8);
        Assert.That(days.Count, Is.EqualTo(4));
        Assert.That(days[0], Does.StartWith("4일째. ").And.Contain("개울에서 산천어 두 마리.").And.Contain("거울 못에서 곤들매기 한 마리. 곤들매기는 처음이었다."));
        Assert.That(days[1], Does.Not.Contain("가장 큰"));
        Assert.That(days[2], Does.Contain("이제껏 가장 큰 산천어였다."));
        Assert.That(days[3], Is.EqualTo("10일째. 갈대밭에서 붕어들이 첨벙거렸다."));
        Assert.That(Diary.Days(met, 2).Count, Is.EqualTo(2));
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
        Assert.That(Diary.Days(None, 8).Single(), Does.Contain("뛰어올랐다"));
        Assert.That(Diary.Days(new() { C("열목어", 1, 4, 7) }, 8)[0], Does.Not.Contain("뛰어올랐다"), "known now");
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
            Assert.That(Diary.Days(catches, 8).Count, Is.EqualTo(2));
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
}
