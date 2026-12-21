using System.Linq;
using NUnit.Framework;

/// The eel takes only a bait on the bed, in running water, by night, when the brook is up: under a float, and anywhere else, everything bites as before.
public class EelTests
{
    static readonly Species[] WithoutEel = Species.All.Where(s => s.name != Species.Eel).ToArray();
    static readonly Waters[] AllWaters = { Waters.Lake, Waters.Lake | Waters.Bay, Waters.Pond, Waters.Fall, Waters.Stream, Waters.Tarn, Waters.Lake | Waters.Rocks, Waters.Lake | Waters.Island, Waters.Middle };

    static (string, float, float) Choose(Spot spot, int seed, Species[] among = null)
    {
        var dice = new System.Random(seed);
        var who = Species.Choose(spot, () => (float)dice.NextDouble(), _ => false, out float kg, out float strength, among);
        return (who?.name, kg, strength);
    }

    static int Same(bool ledger, System.Func<Spot, bool> skip, int seed)
    {
        var r = new System.Random(seed);
        int n = 0;
        foreach (var waters in AllWaters)
            for (float hour = 0.1f; hour < 24; hour += 0.25f)
                for (int i = 0; i < 12; i++)
                {
                    var spot = new Spot { waters = waters, depth = (float)r.NextDouble() * 6, hour = hour, rain = r.NextDouble() < 0.3 ? 1 : 0, weeds = (float)r.NextDouble(), timber = (float)r.NextDouble(), offer = (Offer)r.Next(8), ledger = ledger, spate = (float)r.NextDouble() };
                    if (skip(spot)) continue;
                    int dice = r.Next();
                    Assert.AreEqual(Choose(spot, dice, WithoutEel), Choose(spot, dice), $"{waters} {hour:0.0} h {spot.depth:0.0} m spate {spot.spate:0.00} ledger {ledger}");
                    n++;
                }
        return n;
    }

    [Test]
    public void UnderAFloatEveryBiteIsAsBefore() => Assert.Greater(Same(false, s => false, 1), 5000);

    [Test]
    public void OnTheBedElsewhereEveryBiteIsAsBefore()
    {
        bool EelsTime(Spot s) => (s.waters & (Waters.Stream | Waters.Fall)) != 0 && (s.hour >= 20.5f || s.hour < 4.5f) && s.spate >= 0.3f && s.depth > 0.35f;
        Assert.Greater(Same(true, EelsTime, 2), 5000);
    }

    [Test]
    public void OnARisenBrookAtNightTheEelTakesTheWormOnTheBed()
    {
        var spot = new Spot { waters = Waters.Stream, depth = 0.8f, hour = 23, offer = Offer.Worm, ledger = true, spate = 0.6f };
        int Count(Spot s) { var dice = new System.Random(3); return Enumerable.Range(0, 10000).Count(i => Species.Choose(s, () => (float)dice.NextDouble(), _ => false, out float kg, out float pull)?.name == Species.Eel); }
        int eels = Count(spot);
        Assert.Greater(eels, 2000);
        var floated = spot; floated.ledger = false;
        Assert.AreEqual(0, Count(floated), "under a float");
        var clear = spot; clear.spate = 0.1f;
        Assert.AreEqual(0, Count(clear), "in clear water");
        var day = spot; day.hour = 14;
        Assert.AreEqual(0, Count(day), "by day");
    }
}
