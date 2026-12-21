using System.Linq;
using NUnit.Framework;

/// Caddis and grasshoppers apart, each with its hours (BaitHours); every other bait bites as it did.
public class BaitHoursTests
{
    /// Species.Choose as it stood before the bait's hours, word for word: the taste read straight off the table, a hopper and a caddis both the insect column.
    static (string, float, float) Before(Spot spot, System.Func<float> roll)
    {
        var among = Species.All;
        for (int i = among.Length - 1; i >= 0; i--)
        {
            var s = among[i];
            foreach (var h in s.haunts)
            {
                if (!h.Fits(spot)) continue;
                int column = spot.offer == Offer.Hopper ? (int)Offer.Caddis : (int)spot.offer;
                float chance = h.Chance(spot) * (column < s.taste.Length ? s.taste[column] : 1);
                if (chance < 1 && roll() >= chance || s.single && false) break;
                float kg = UnityEngine.Mathf.Lerp(h.small, h.large, UnityEngine.Mathf.Pow(roll(), h.rare));
                return (s.name, kg, s.might + (h.pull > 0 ? h.pull : s.pull) * kg);
            }
        }
        return (null, 0, 0);
    }

    static (string, float, float) Now(Spot spot, System.Func<float> roll) { var who = Species.Choose(spot, roll, _ => false, out float kg, out float strength); return (who?.name, kg, strength); }

    static readonly Waters[] AllWaters = { Waters.Lake, Waters.Lake | Waters.Bay, Waters.Pond, Waters.Fall, Waters.Stream, Waters.Tarn, Waters.Lake | Waters.Rocks, Waters.Lake | Waters.Island };

    static void Same(Offer offer, System.Func<float, Waters, bool> when, int seed)
    {
        var r = new System.Random(seed);
        int compared = 0;
        foreach (var waters in AllWaters)
            for (int i = 0; i < 3000; i++)
            {
                var spot = new Spot { waters = waters, depth = (float)r.NextDouble() * 6, hour = (float)r.NextDouble() * 24, rain = r.NextDouble() < 0.3 ? 1 : 0, weeds = (float)r.NextDouble(), timber = (float)r.NextDouble(), offer = offer };
                if (!when(spot.hour, waters)) continue;
                int dice = r.Next();
                var a = new System.Random(dice); var b = new System.Random(dice);
                Assert.AreEqual(Before(spot, () => (float)a.NextDouble()), Now(spot, () => (float)b.NextDouble()), $"{offer} {waters} {spot.hour:0.0} h {spot.depth:0.0} m");
                compared++;
            }
        Assert.Greater(compared, 1000);
    }

    [Test]
    public void WormAndPlainAndTheRestBiteAsBefore()
    {
        foreach (var offer in new[] { Offer.Plain, Offer.Worm, Offer.Dough, Offer.SmallFish, Offer.Fly, Offer.Lure })
            Same(offer, (h, w) => true, 11 + (int)offer);
    }

    [Test]
    public void OutsideTheirHoursCaddisAndHoppersBiteAsTheInsectDid()
    {
        Same(Offer.Caddis, (h, w) => !BaitHours.InItsHour(Offer.Caddis, w, h), 21);
        Same(Offer.Hopper, (h, w) => h is >= 8 and < 14, 22);
    }

    static int Count(Spot spot, string kind) { var dice = new System.Random(7); return Enumerable.Range(0, 20000).Count(i => Species.Choose(spot, () => (float)dice.NextDouble(), _ => false, out float kg, out float pull)?.name == kind); }

    [Test]
    public void InTheirHoursTheyAreTakenMore()
    {
        var lake = new Spot { waters = Waters.Lake, depth = 2.5f, offer = Offer.Hopper };
        var noon = lake; noon.hour = 11; var evening = lake; evening.hour = 18; var night = lake; night.hour = 23;
        int a = Count(noon, "무지개송어"), b = Count(evening, "무지개송어"), c = Count(night, "무지개송어");
        Assert.Greater(b, a * 1.2f, $"trout on a hopper: {a} at 11, {b} at 18");
        Assert.Less(c, Count(new Spot { waters = Waters.Lake, depth = 2.5f, offer = Offer.Caddis, hour = 23 }, "무지개송어") + 1, "no hoppers on the water at night");
        // In the brook the masu is the only fish and comes to anything it is offered, so there the hour shows in its factor alone.
        var brook = new Spot { waters = Waters.Stream, depth = 0.8f, offer = Offer.Caddis };
        var day = brook; day.hour = 14; var dusk = brook; dusk.hour = 19.5f;
        Assert.AreEqual(1, BaitHours.Factor(Offer.Caddis, day));
        Assert.AreEqual(BaitHours.Caddis, BaitHours.Factor(Offer.Caddis, dusk));
        var lakeDusk = dusk; lakeDusk.waters = Waters.Lake;
        Assert.AreEqual(1, BaitHours.Factor(Offer.Caddis, lakeDusk), "caddis hatch off running water");
    }
}
