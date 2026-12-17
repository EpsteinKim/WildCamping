using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class ChartTests
{
    static Chart Walked(float from, float to, double hours = 18)
    {
        var chart = new Chart();
        for (float x = from; x <= to; x += 2) { chart.See(x, 0, 100, new()); chart.Walk(x, 0, hours += 0.001); }
        return chart;
    }

    [Test]
    public void LandAppearsOnceAndOnlyAroundTheWay()
    {
        var chart = new Chart();
        var fresh = new List<int>();
        Assert.That(chart.Empty);
        chart.See(500, -300, 130, fresh);
        Assert.That(fresh.Count, Is.InRange(45, 60), "a circle of 130 m");
        Assert.That(chart.Land, Is.EquivalentTo(fresh));
        fresh.Clear();
        chart.See(500, -300, 130, fresh);
        Assert.That(fresh, Is.Empty);
        chart.See(5000, 5000, 100, fresh); // off the map
        chart.See(-2047, 2047, 100, fresh);
        Assert.That(fresh, Is.Not.Empty);
    }

    [Test]
    public void TheWayStopsShortAndFadesAfterADay()
    {
        var chart = Walked(0, 600);
        var trail = chart.Trail().ToList();
        Assert.That(trail.Max(s => s.to.x), Is.InRange(450, 520), "never up to the traveller");
        chart.Walk(900, 0, 20); // carried there, not walked
        chart.Walk(915, 0, 20.1);
        Assert.That(chart.Trail(0).Any(s => s.to.x > 600 && s.from.x < 610), Is.False);
        chart.Walk(2000, 0, 60);
        Assert.That(chart.Way, Has.Count.EqualTo(1));
    }

    [Test]
    public void AVisitReplacesTheSketchFromAfar()
    {
        var chart = new Chart();
        Assert.That(chart.Note("폭포", false));
        Assert.That(chart.Note("폭포", false), Is.False);
        Assert.That(chart.Visited("폭포"), Is.False);
        Assert.That(chart.Note("폭포", true, "2일째 낮, 맑음"));
        Assert.That(chart.Note("폭포", true, "3일째"), Is.False, "the first visit counts");
        Assert.That(chart.Places.Single().words, Is.EqualTo("2일째 낮, 맑음"));
    }

    [Test]
    public void ComesBackFromAFileAndSurvivesADamagedOne()
    {
        var chart = Walked(0, 600);
        chart.Note("야영지", true, "1일째 저녁, 맑음");
        var again = new Chart();
        again.Restore(JsonUtility.FromJson<Chart.Kept>(JsonUtility.ToJson(chart.Keep())));
        Assert.That(again.Land, Is.EquivalentTo(chart.Land));
        Assert.That(again.Trail().Count(), Is.EqualTo(chart.Trail().Count()));
        Assert.That(again.Visited("야영지"));
        again.Restore(new Chart.Kept { land = "not base64 !", way = new() { new() { x = float.NaN } } });
        Assert.That(again.Empty && again.Way.Count == 0 && again.Places.Count == 0);
        again.Restore(new Chart.Kept { land = "AAAA" });
        again.Restore(default); // a save from before there was a map
        Assert.That(again.Empty);
    }
}
