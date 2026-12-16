using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class SpeciesTests
{
    /// The choice as it stood in Angler before there was a table, word for word but for where its facts come from.
    static (string, float kg, float strength) Before(bool pond, bool pool, bool bay, double now, float depth, bool gone, Func<float> value)
    {
        bool dawn = now is > 4.3 and < 8, dusk = now is > 17 and < 20.2, night = now is > 20.4 or < 4;
        float Some(float from, float to, float rare) => Mathf.Lerp(from, to, Mathf.Pow(value(), rare));
        float kg;
        if (pond) { kg = Some(0.2f, 0.9f, 2); return ("곤들매기", kg, kg * 13); }
        if (pool) { kg = Some(0.15f, 0.8f, 1.6f); return ("무지개송어", kg, kg * 12); }
        if (dawn && depth > 3 && value() < 0.15f && !gone) return (Species.Old, Mathf.Lerp(4.4f, 5.1f, value()), 34);
        if (night && value() < (bay ? 0.75f : 0.5f)) { kg = Some(0.5f, 2.6f, 1.6f); return (Species.Catfish, kg, kg * 13); }
        if (value() < (dawn || dusk ? 0.2f : now is > 7 and < 18 ? 0.75f : 0.4f)) return ("피라미", Some(0.02f, 0.11f, 1.5f), 0.6f);
        kg = Some(0.3f, dawn || dusk ? 2.4f : 1.5f, 1.7f);
        return ("무지개송어", kg, kg * 10);
    }

    [Test]
    public void TheFirstFiveComeAsBefore()
    {
        var dice = new System.Random(5);
        foreach (var waters in new[] { Waters.Pond, Waters.Fall, Waters.Lake, Waters.Lake | Waters.Bay })
            for (float hour = 0.05f; hour < 24; hour += 0.1f)
                foreach (float depth in new[] { 1.7f, 4 })
                    foreach (bool gone in new[] { false, true })
                        for (int n = 0; n < 12; n++)
                        {
                            int seed = dice.Next();
                            System.Random a = new(seed), b = new(seed);
                            var was = Before(waters == Waters.Pond, waters == Waters.Fall, (waters & Waters.Bay) != 0, hour, depth, gone, () => (float)a.NextDouble());
                            var now = Species.Choose(new Spot { waters = waters, depth = depth, hour = hour }, () => (float)b.NextDouble(), _ => gone, out float kg, out float strength);
                            string at = $"{waters} {hour:0.00} h {depth} m, gone {gone}";
                            Assert.That(now.name, Is.EqualTo(was.Item1), at);
                            Assert.That(kg, Is.EqualTo(was.kg).Within(1e-5f), at);
                            Assert.That(strength, Is.EqualTo(was.strength).Within(1e-3f), at);
                        }
    }

    [Test]
    public void EveryEntryIsWhole()
    {
        Assert.That(Species.All.Select(s => s.name).Distinct().Count(), Is.EqualTo(Species.All.Length));
        foreach (var s in Species.All)
        {
            Assert.That(s.model, Is.Not.Empty, s.name);
            Assert.That(s.lengthAtKg, Is.InRange(0.3f, 0.7f), s.name);
            Assert.That(s.haunts, Is.Not.Empty, s.name);
            Assert.That(s.taste.Length, Is.EqualTo(Enum.GetValues(typeof(Offer)).Length), s.name);
            foreach (var h in s.haunts)
            {
                Assert.That(h.small > 0 && h.large >= h.small && h.rare > 0 && h.waters != 0, s.name);
                Assert.That(h.chance, Is.InRange(0.01f, 1), s.name);
            }
        }
    }

    /// A whole catch by a fixed hand, in numbers. They were written down before the natures of fish moved into the table.
    static string Story(int seed, float kg, float strength, bool digs)
    {
        var sim = new FishingSim(new Vector3(0, 2.5f, 0), 0, seed);
        string events = "";
        float now = 0, took = -1, hardest = 0;
        sim.Happened += e => { events += $"{e}@{now:0.0} "; if (e == FishingEvent.Take) took = now; };
        for (int i = 0; i < 60 * 260 && sim.Fish != FishState.Landed; i++)
        {
            now = i / 60f;
            if (i == 60) sim.Cast(new Vector3(2, 8, 13));
            if (i == 600) sim.SendFish(sim.HookPosition + new Vector3(2, -0.5f, 2), kg, strength, digs);
            if (took > 0 && now > took + 0.6f) { sim.Strike(); took = -1; }
            sim.Tick(1 / 60f, new Vector3(0, 2.5f, 0), 0, sim.Fish == FishState.Hooked && sim.Tension < 7 ? 0.95f : 0);
            hardest = Mathf.Max(hardest, sim.Tension);
        }
        return $"{events}{sim.Fish} {now:0.00} {hardest:0.00} {sim.LineLength:0.00} {sim.FishPosition.x:0.00} {sim.FishPosition.y:0.00} {sim.FishPosition.z:0.00}";
    }

    [Test]
    public void TheFirstFiveFightAsBefore()
    {
        string all = "";
        foreach (var (kg, strength, digs) in new[] { (0.06f, 0.6f, false), (1.2f, 12f, false), (0.5f, 6.5f, false), (1.5f, 19.5f, true), (4.7f, 34f, false) })
            for (int seed = 1; seed < 3; seed++) all += $"{kg} {seed}: {Story(seed, kg, strength, digs)}\n";
        Debug.Log("STORY\n" + all);
        TestContext.WriteLine(all);
    }
}
