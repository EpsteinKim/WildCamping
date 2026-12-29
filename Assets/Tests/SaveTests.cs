using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SaveTests
{
    [Serializable] struct Fish { public float kg; public double hours; }

    string folder;
    List<Fish> caught;
    Vector3 at;
    string Slot => Path.Combine(folder, "save.json");

    [SetUp]
    public void SetUp()
    {
        folder = Save.Folder = Path.Combine(Path.GetTempPath(), "wildcamping-test-" + Guid.NewGuid());
        Directory.CreateDirectory(folder);
        Save.Close();
        (caught, at) = (new(), Vector3.zero);
        Save.Part("test-fish", () => caught, list => caught = list);
        Save.Part("test-place", () => at, p => at = p);
    }

    [TearDown]
    public void TearDown()
    {
        Save.Close();
        Save.Folder = null;
        Directory.Delete(folder, true);
    }

    void Play(float kg)
    {
        Save.Restart();
        caught.Add(new Fish { kg = kg, hours = 29.5 });
        at = new Vector3(1, 2, 3);
        Assert.That(Save.Write());
    }

    void Forget() { Save.Close(); (caught, at) = (new(), Vector3.zero); }

    /// As the game wrote it before the seven new fish, the map and the hot stone.
    const string Before = @"{""version"":1,""parts"":[
        {""name"":""catches"",""data"":""{\""value\"":[{\""kind\"":\""무지개송어\"",\""kg\"":1.5,\""hours\"":18.25,\""where\"":\""동쪽 물가\"",\""released\"":false},{\""kind\"":\""늙은 곤들매기\"",\""kg\"":4.8,\""hours\"":29.93,\""where\"":\""호수 한가운데\"",\""released\"":true}]}""},
        {""name"":""bag"",""data"":""{\""value\"":[1.5]}""},
        {""name"":""fire"",""data"":""{\""value\"":{\""logs\"":[],\""lit\"":true,\""flame\"":0.5,\""coals\"":0.1,\""kindling\"":0}}""}]}";

    [Test]
    public void ASaveFromBeforeTheNewFishTheMapAndTheStone()
    {
        List<Catch> catches = new();
        var chart = new Chart();
        var stone = new Platter();
        var fire = new FireSim();
        Save.Part("catches", () => catches, list => catches = list);
        Save.Part("map", chart.Keep, chart.Restore);
        Save.Part("stone", () => stone, p => stone = p);
        Save.Part("fire", fire.Keep, fire.Restore);
        stone.pieces.Add(new Platter.Piece { food = Food.Fish, kg = 1 }); // left from another journey
        File.WriteAllText(Slot, Before);

        Assert.That(Save.Continue());
        Assert.That(catches.Count, Is.EqualTo(2));
        Assert.That((catches[0].kind, catches[0].kg, catches[0].where, catches[0].released), Is.EqualTo(("무지개송어", 1.5f, "동쪽 물가", false)));
        Assert.That(catches[1].released && catches[1].hours == 29.93);
        Assert.That(catches.TrueForAll(c => Species.Of(c.kind) != null), "every kind of then is still known");
        Assert.That(chart.Empty && chart.Places.Count == 0, "an empty map");
        Assert.That(stone.pieces, Is.Empty, "nothing on the stone");
        Assert.That(fire.Lit && !fire.Slab, "the stone waits beside the fire");

        // Played on with the new things, written and read again.
        catches.Add(new Catch { kind = "쏘가리", kg = 1.1f, hours = 42, where = "먼 물가" });
        stone.pieces.Add(new Platter.Piece { food = Food.Fish, kg = 0.15f, kind = "쏘가리" });
        Assert.That(Save.Write());
        (catches, stone) = (new(), new());
        Assert.That(Save.Continue());
        Assert.That(catches.ConvertAll(c => c.kind), Is.EqualTo(new[] { "무지개송어", "늙은 곤들매기", "쏘가리" }));
        Assert.That(stone.pieces[0].kind, Is.EqualTo("쏘가리"));
        Assert.That(File.ReadAllText(Slot), Does.Contain("bag"), "parts nobody asked for stay");
    }

    [Test]
    public void RoundTrip()
    {
        Assert.That(Save.Exists, Is.False);
        Assert.That(Save.Write(), Is.False, "nothing is written before a journey is open");
        Play(1.25f);
        Forget();
        Assert.That(Save.Continue());
        Assert.That(caught[0].kg, Is.EqualTo(1.25f));
        Assert.That(caught[0].hours, Is.EqualTo(29.5));
        Assert.That(at, Is.EqualTo(new Vector3(1, 2, 3)));

        Save.Restart();
        Assert.That(caught, Is.Empty);
        Assert.That(File.Exists(Path.Combine(folder, "save-previous.json")), "a new journey keeps the old one aside");
    }

    [TestCase("")]
    [TestCase("{\"version\":1,\"parts\":[{\"na")]
    [TestCase("\0\0\0\0")]
    public void DamagedFileFallsBackToTheOneBefore(string rubbish)
    {
        Play(1);
        caught.Add(new Fish { kg = 2 });
        Save.Write();
        File.WriteAllText(Slot, rubbish);
        Forget();
        Assert.That(Save.Continue());
        Assert.That(caught, Has.Count.EqualTo(1));
        Assert.That(Directory.GetFiles(folder, "save-damaged-*"), Is.Not.Empty);
        Assert.That(Save.Harmed, "and the player is told");
        Save.Write();
        Assert.That(Save.Continue() && !Save.Harmed, "once");

        // And when the copy is gone as well, the game still starts.
        File.WriteAllText(Slot, rubbish);
        File.WriteAllText(Slot + ".bak", rubbish);
        Forget();
        Assert.That(Save.Continue(), Is.False);
        Assert.That(Save.Open, Is.False);
        // A write after a damaged pair must not take the place of a good copy with rubbish for ever.
        Play(3);
        Forget();
        Assert.That(Save.Continue());
        Assert.That(caught[0].kg, Is.EqualTo(3));
    }

    /// The disk is full, or something stands in the way of the copy: the new journey begins all the same, and the old one is still there.
    [Test]
    public void ANewJourneyBeginsEvenWhenTheOldOneCannotBePutAside()
    {
        Play(1);
        Directory.CreateDirectory(Path.Combine(folder, "save-previous.json", "in the way"));
        LogAssert.ignoreFailingMessages = true;
        Assert.DoesNotThrow(Save.Restart);
        Assert.That(Save.Open && caught.Count == 0);
        Assert.That(File.ReadAllText(Slot), Does.Contain("test-fish"));
    }

    [Test]
    public void ANewJourneyPutsAsideTheCopyThatCanBeRead()
    {
        Play(1);
        Save.Write();
        File.WriteAllText(Slot, "{\"version\":1,\"par");
        Save.Restart();
        File.Copy(Path.Combine(folder, "save-previous.json"), Slot);
        Forget();
        Assert.That(Save.Continue());
        Assert.That(caught, Has.Count.EqualTo(1));
    }

    [Test]
    public void ASaveOfANewerGameIsNotWrittenOver()
    {
        Play(1);
        string newer = File.ReadAllText(Slot).Replace("\"version\": 1", "\"version\": 2");
        File.WriteAllText(Slot, newer);
        Forget();
        if (Save.Continue()) { Save.Write(); Save.Write(); }
        Assert.That(Directory.GetFiles(folder), Has.Some.Matches<string>(f => File.ReadAllText(f) == newer));
    }

    /// An old copy of the game left open in the background, quit after the new one was played.
    [Test]
    public void AnotherCopyOfTheGameDoesNotLoseThisJourney()
    {
        Play(1);
        string elsewhere = File.ReadAllText(Slot).Replace("29.5", "77.5");
        File.WriteAllText(Slot, elsewhere);
        File.SetLastWriteTimeUtc(Slot, DateTime.UtcNow.AddMinutes(1));
        Save.Write();
        Save.Write();
        Assert.That(Directory.GetFiles(folder), Has.Some.Matches<string>(f => File.ReadAllText(f) == elsewhere));
    }

    /// The game's own saving, on another thread: what is written after it stands, and another copy's journey stays.
    [Test]
    public void WrittenAside()
    {
        Save.WriteAside();
        Save.Restart();
        Assert.That(Save.Exists, Is.False, "nothing is written before a journey is open");
        caught.Add(new Fish { kg = 1 });
        Save.WriteAside();
        caught[0] = new Fish { kg = 2 }; // must not reach the file any more
        Forget();
        Assert.That(Save.Continue());
        Assert.That(caught[0].kg, Is.EqualTo(1));

        for (int i = 3; i < 23; i++)
        {
            caught[0] = new Fish { kg = i };
            Save.WriteAside();
            caught[0] = new Fish { kg = i + 0.5f };
            Assert.That(Save.Write());
            Assert.That(File.ReadAllText(Slot), Does.Contain($"{i}.5"), "the older state came last");
        }

        // A list handed over as a copy, whose JSON the other thread makes.
        Save.Part("test-fish", () => new List<Fish>(caught), list => caught = list, copy: true);
        caught.Clear();
        for (int i = 0; i < 20000; i++) caught.Add(new Fish { kg = 1 });
        Save.WriteAside();
        for (int i = 0; i < 20000; i++) caught[i] = new Fish { kg = 2 };
        Assert.That(Save.Continue());
        Assert.That(caught.Count == 20000 && caught.TrueForAll(f => f.kg == 1));
        caught = new() { new Fish { kg = 22.5f } };
        Assert.That(Save.Write());

        string elsewhere = File.ReadAllText(Slot).Replace("22.5", "77.5");
        File.WriteAllText(Slot, elsewhere);
        File.SetLastWriteTimeUtc(Slot, DateTime.UtcNow.AddMinutes(1));
        Save.WriteAside();
        Save.Close();
        Assert.That(Save.Continue());
        Assert.That(File.ReadAllText(Slot), Is.EqualTo(elsewhere));
    }

    [Test]
    public void OlderFileKeepsWhatItHasAndLosesNothingUnknown()
    {
        // Written before there were places, with a fish that had no time yet, and with a part of a feature not in this game.
        File.WriteAllText(Slot, "{\"version\":1,\"parts\":[{\"name\":\"test-fish\",\"data\":\"{\\\"value\\\":[{\\\"kg\\\":0.5}]}\"},{\"name\":\"test-elsewhere\",\"data\":\"{\\\"value\\\":7}\"}]}");
        at = Vector3.one;
        Assert.That(Save.Continue());
        Assert.That(caught[0].kg, Is.EqualTo(0.5f));
        Assert.That(at, Is.EqualTo(Vector3.zero));
        Save.Write();
        int seven = 0;
        Save.Continue();
        Save.Part("test-elsewhere", () => seven, v => seven = v);
        Assert.That(seven, Is.EqualTo(7));
        Assert.That(Save.Harmed, Is.False, "an older file is not a damaged one");
    }

    /// Quitting with a fish in the hands: in the file it was let go, in the running game nothing is decided yet.
    [Test]
    public void AFishInTheHandsInASaveFromBeforeComesBackAsLetGo()
    {
        Pressure.Taken Half(float x, double hours, bool released = true) => new() { at = new Vector3(x, 0, 0), hours = hours, released = released };
        Catch Old(double hours) => new() { kind = Species.Old, kg = 4.8f, hours = hours };
        bool Free(Catch c, params Pressure.Taken[] taken) => Catch.Loaded(new() { c }, new(taken))[0].released;
        Assert.That(Free(Old(30), Half(1, 30)), "landed and never kept");
        Assert.That(Free(Old(30), Half(1, 30), Half(1, 30.02)), Is.False, "landed and kept");
        Assert.That(Free(Old(30), Half(2, 29), Half(1, 30), Half(1, 30.02), Half(3, 31)), Is.False, "kept, among others");
        Assert.That(Free(Old(30)), Is.False, "from before Pressure, or long forgotten by it");
        Assert.That(Free(Old(30), Half(1, 30, false)), Is.False, "from the days when a kept fish was one whole entry");
        var c = Old(30); c.released = true;
        Assert.That(Free(c, Half(1, 30)), "let go stays let go");
    }

    [Test]
    public void ACatchTheNotebookCannotDrawIsLeftOut()
    {
        Catch Of(float kg, double hours) => new() { kind = Species.Old, kg = kg, hours = hours };
        var all = Catch.Loaded(new() { Of(1, 30), Of(float.PositiveInfinity, 30), Of(float.NaN, 30), Of(1, double.NaN), Of(1, -1), Of(2, 0) }, new());
        Assert.That(all.ConvertAll(c => c.kg), Is.EqualTo(new[] { 1f, 2f }));
    }

    [Test]
    public void AFishStillInTheHandsIsSavedAsLetGo()
    {
        var all = new System.Collections.Generic.List<Catch> { new() { kind = "잉어", kg = 2 }, new() { kind = "산천어", kg = 0.6f } };
        var file = Catch.Saved(all, true);
        Assert.That(file.ConvertAll(c => c.released), Is.EqualTo(new[] { false, true }));
        Assert.That(file[1].kg, Is.EqualTo(0.6f));
        Assert.That(all[1].released, Is.False);
        Assert.That(Catch.Saved(all, false), Is.SameAs(all));
        Assert.That(Catch.Saved(new(), true), Is.Empty);
    }

    /// Since 2026-12-23 the land is smaller: a journey from before is moved once, and only once.
    [Test]
    public void PlacesOnTheFirstLandAreMovedOnce()
    {
        Vector3 stands = new(5, 5, 5), left = default;
        void Own() => Save.Part("test-stand", () => stands, p => stands = p, p => p + Vector3.right * 100);
        Own();
        Save.Restart();
        Assert.That(stands, Is.EqualTo(new Vector3(5, 5, 5)), "a new journey begins where it begins");

        File.WriteAllText(Slot, @"{""version"":1,""parts"":[{""name"":""test-stand"",""data"":""{\""value\"":{\""x\"":1,\""y\"":2,\""z\"":3}}""},{""name"":""test-late"",""data"":""{\""value\"":{\""x\"":1,\""y\"":2,\""z\"":3}}""}]}");
        Assert.That(Save.Continue());
        Assert.That(stands, Is.EqualTo(new Vector3(101, 2, 3)));
        Assert.That(Save.Write());
        Assert.That(Save.Continue());
        Assert.That(stands, Is.EqualTo(new Vector3(101, 2, 3)), "not again");
        Save.Part("test-late", () => left, p => left = p, p => p + Vector3.right * 100);
        Assert.That(left, Is.EqualTo(new Vector3(101, 2, 3)), "a part nobody had asked for is still from the first land");
    }

    /// The small land takes up the journey of the larger one once, into a file of its own; the old files stay byte for byte as they were.
    [Test]
    public void TheSmallLandNeverWritesTheOldJourney()
    {
        Save.Part("test-place", () => at, p => at = p, p => p + Vector3.one * 100);
        Play(1.5f);
        Assert.That(Save.Write());
        var old = Array.ConvertAll(new[] { Slot, Slot + ".bak" }, File.ReadAllBytes);
        string small = Path.Combine(folder, "save-small.json");
        try
        {
            Forget();
            (Save.Land, Save.Name) = (2, "save-small");
            Assert.That(Save.Exists && Save.Continue());
            Assert.That(caught[0].kg == 1.5f && at == new Vector3(101, 102, 103), "moved once");
            Assert.That(File.Exists(small), Is.False, "nothing is written by reading");
            Assert.That(Save.Write() && File.Exists(small));
            Forget();
            Assert.That(Save.Continue() && at == new Vector3(101, 102, 103), "and not again");
            Save.Restart();
            caught.Add(new Fish { kg = 9 });
            Assert.That(Save.Write() && Save.Write());
            Assert.That(File.Exists(Path.Combine(folder, "save-small-previous.json")) && !File.Exists(Path.Combine(folder, "save-previous.json")));
            // Begun anew before anything was taken over.
            foreach (var file in Directory.GetFiles(folder, "save-small*")) File.Delete(file);
            Save.Close();
            Save.Restart();
            Assert.That(Save.Write());
        }
        finally { Forget(); (Save.Land, Save.Name) = (1, "save"); }
        Assert.That(File.ReadAllBytes(Slot), Is.EqualTo(old[0]));
        Assert.That(File.ReadAllBytes(Slot + ".bak"), Is.EqualTo(old[1]));
        Assert.That(Save.Continue() && caught[0].kg == 1.5f && at == new Vector3(1, 2, 3), "the larger land goes on where it was");
    }
}
