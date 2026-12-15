using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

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
    }
}
