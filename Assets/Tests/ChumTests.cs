using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ChumTests
{
    [SetUp] public void Clean() => Chum.Clear();
    [TearDown] public void Done() => Chum.Clear();

    static readonly Vector3 Here = new(10, 0, 20);

    [Test]
    public void NothingThrownChangesNothing()
    {
        for (double c = 0; c < 48; c += 0.37) Assert.That(Chum.Factor(Here, c), Is.EqualTo(1f));
        Chum.Throw(Here + new Vector3(200, 0, 0), 5);
        Assert.That(Chum.Factor(Here, 6), Is.EqualTo(1f).Within(1e-4f), "far away, nothing");
    }

    [Test]
    public void AHandfulSinksDrawsAndFades()
    {
        Chum.Throw(Here, 10);
        float at0 = Chum.Factor(Here, 10), sunk = Chum.Factor(Here, 10.3), later = Chum.Factor(Here, 12), gone = Chum.Factor(Here, 13.9);
        TestContext.WriteLine($"thrown {at0:0.00}, sunk {sunk:0.00}, 2 h {later:0.00}, 3.9 h {gone:0.00}");
        Assert.That(at0, Is.EqualTo(1).Within(0.01f), "on the top it draws nothing yet");
        Assert.That(sunk, Is.GreaterThan(1.15f));
        Assert.That(later, Is.InRange(1.01f, sunk));
        Assert.That(gone, Is.LessThan(1.05f));
        Assert.That(Chum.Factor(Here + new Vector3(12, 0, 0), 10.3), Is.LessThan(1.01f), "twelve metres off, hardly");
    }

    [Test]
    public void ALittleAndOftenWorksTooMuchFeedsThemFull()
    {
        for (int i = 0; i < 3; i++) Chum.Throw(Here, 10 + i * 0.4);
        float often = Chum.Factor(Here, 11.2);
        Assert.That(often, Is.InRange(1.3f, Chum.Most), "three handfuls, a little apart");
        Chum.Clear();
        for (int i = 0; i < 10; i++) Chum.Throw(Here, 10);
        float flooded = Chum.Factor(Here, 11.2);
        TestContext.WriteLine($"three handfuls {often:0.00}, ten at once {flooded:0.00}");
        Assert.That(flooded, Is.LessThan(1), "fed full: slower than clean water");
        for (int i = 0; i < 50; i++) Chum.Throw(Here, 10);
        Assert.That(Chum.Factor(Here, 10.5), Is.InRange(0.5f, 1), "never below a half");
    }

    [Test]
    public void ItDriftsAndIsForgotten()
    {
        Chum.Throw(Here, 10);
        for (int i = 0; i < 600; i++) Chum.Drift(0.1f, 10.2, _ => new Vector2(0.2f, 0)); // a minute at 0.2 m/s
        Assert.That(Chum.Factor(Here + new Vector3(12, 0, 0), 10.3), Is.GreaterThan(Chum.Factor(Here, 10.3)), "carried downstream");
        Chum.Drift(0.1f, 15, _ => Vector2.zero);
        Assert.That(Chum.Count, Is.Zero, "gone after four hours");
    }

    [Test]
    public void ALaterPatchFromAJourneyLeftBehindIsDropped()
    {
        Chum.Throw(Here, 30);
        Assert.That(Chum.Factor(Here, 12), Is.EqualTo(1).Within(1e-5f), "not yet thrown at this clock");
        Chum.Drift(0.1f, 12, _ => Vector2.zero);
        Assert.That(Chum.Count, Is.Zero, "dropped, so it does not wake when the clock gets to 30");
        Assert.That(Chum.Factor(Here, 30.3), Is.EqualTo(1f));
    }

    [Test]
    public void TakingUpOrBeginningAJourneyFindsCleanWater()
    {
        string folder = Save.Folder = Path.Combine(Path.GetTempPath(), "wildcamping-test-" + Guid.NewGuid());
        Directory.CreateDirectory(folder);
        try
        {
            Save.Close();
            Chum.Register();
            Chum.Throw(Here, 10);
            Save.Restart();
            Assert.That(Chum.Count, Is.Zero, "a new journey");
            Chum.Throw(Here, 10);
            Assert.That(Save.Write());
            Chum.Throw(Here, 11);
            Assert.That(Save.Continue());
            Assert.That(Chum.Count, Is.Zero, "the save taken up again");
        }
        finally
        {
            Save.Close();
            Save.Folder = null;
            Directory.Delete(folder, true);
        }
    }
}
