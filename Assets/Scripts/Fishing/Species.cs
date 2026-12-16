using System;
using UnityEngine;

/// Kinds of water, as the angler's surroundings are told to the table. A place can be several at once: the bay is part of the lake.
[Flags]
public enum Waters { Lake = 1, Bay = 2, Pond = 4, Fall = 8 }

/// What hangs on the line. Plain is the float as it always was, which every fish takes.
public enum Offer { Plain, Worm, Dough, Insect, SmallFish, Fly, Lure }

/// The moment a bait lies in the water.
public struct Spot
{
    public Waters waters;
    public float depth, hour; // metres; 0 to 24
    public float rain;        // 0 dry, 1 steady rain
    public Offer offer;
}

/// Where and when a kind is met, how often, and how large it is there. Of several, the first that fits counts.
public struct Haunt
{
    public Waters waters;
    public float from, to;       // hours, over midnight if `from` is the later; both 0 is all day
    public float deeper;         // than this many metres
    public float chance;         // that it is this kind and none of those further up in the table
    public float rain;           // times the chance in steady rain; 0 means no difference
    public float pull;           // in newtons per kilogram, where it differs from the rest of the kind
    public float small, large, rare; // kilograms, and how strongly the small ones outnumber the large

    public bool Fits(in Spot s) => (waters & s.waters) != 0 && s.depth > deeper
        && (from == to || (from < to ? s.hour > from && s.hour < to : s.hour > from || s.hour < to));
}

/// One kind of fish. Adding one is an entry in All and a model of that name in Assets/Art/Fish.
public sealed class Species
{
    public const string Old = "늙은 곤들매기", Catfish = "메기";

    public string name, model;
    public float lengthAtKg;      // of the model, metres
    public Haunt[] haunts;
    public float pull, might;     // hardest pull in newtons per kilogram, and newtons that do not depend on its weight
    public bool digs;             // slow and heavy, keeps to the ground
    /// One alone in all this water. Kept, it is gone for good; let go, it may come again after half a day.
    public bool single;
    /// How gladly it takes each Offer, from 0 to 1, in the order of the enum. What is not listed counts as 1.
    public float[] taste = Array.Empty<float>();

    public float Taste(Offer offer) => (int)offer < taste.Length ? taste[(int)offer] : 1;

    /// Asked from the last to the first, so the rare ones stand below and the one that comes when no other does on top.
    public static readonly Species[] All =
    {
        new()
        {
            name = "무지개송어", model = "trout", lengthAtKg = 0.44f, pull = 10, taste = new[] { 1, 1, 0.1f, 0.9f, 0.6f, 1, 1 },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Fall, chance = 1, pull = 12, small = 0.15f, large = 0.8f, rare = 1.6f }, // small and quick, as in any cold brook
                new() { waters = Waters.Lake, from = 4.3f, to = 8, chance = 1, small = 0.3f, large = 2.4f, rare = 1.7f },
                new() { waters = Waters.Lake, from = 17, to = 20.2f, chance = 1, small = 0.3f, large = 2.4f, rare = 1.7f },
                new() { waters = Waters.Lake, chance = 1, small = 0.3f, large = 1.5f, rare = 1.7f },
            },
        },
        new()
        {
            name = "피라미", model = "minnow", lengthAtKg = 0.48f, might = 0.6f, taste = new[] { 1, 0.8f, 0.8f, 1, 0, 0.7f, 0.1f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Lake, from = 4.3f, to = 8, chance = 0.2f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, from = 17, to = 20.2f, chance = 0.2f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, from = 7, to = 18, chance = 0.75f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, chance = 0.4f, small = 0.02f, large = 0.11f, rare = 1.5f },
            },
        },
        new()
        {
            name = "곤들매기", model = "char", lengthAtKg = 0.46f, pull = 13, taste = new[] { 1, 1, 0, 0.9f, 0.8f, 0.9f, 0.9f },
            haunts = new Haunt[] { new() { waters = Waters.Pond, chance = 1, small = 0.2f, large = 0.9f, rare = 2 } },
        },
        new()
        {
            name = Catfish, model = "catfish", lengthAtKg = 0.51f, pull = 13, digs = true, taste = new[] { 1, 1, 0.1f, 0.2f, 1, 0, 0.5f },
            haunts = new Haunt[]
            {
                // Where dead trees lie in the water it has its holes; elsewhere it passes by.
                new() { waters = Waters.Bay, from = 20.4f, to = 4, chance = 0.75f, small = 0.5f, large = 2.6f, rare = 1.6f },
                new() { waters = Waters.Lake, from = 20.4f, to = 4, chance = 0.5f, small = 0.5f, large = 2.6f, rare = 1.6f },
            },
        },
        new()
        {
            name = Old, model = "char", lengthAtKg = 0.46f, might = 34, single = true, taste = new[] { 1, 0.7f, 0, 0.3f, 1, 0.3f, 0.8f },
            haunts = new Haunt[] { new() { waters = Waters.Lake, from = 4.3f, to = 8, deeper = 3, chance = 0.15f, small = 4.4f, large = 5.1f, rare = 1 } },
        },
    };

    public static Species Of(string name) => Array.Find(All, s => s.name == name);

    /// Who comes to a bait there, its weight, and its hardest pull in newtons. `roll` gives numbers from 0 to 1; `gone` tells of a single fish that it cannot come now. Null: nobody.
    public static Species Choose(in Spot spot, Func<float> roll, Predicate<Species> gone, out float kg, out float strength)
    {
        for (int i = All.Length - 1; i >= 0; i--)
        {
            var s = All[i];
            foreach (var h in s.haunts)
            {
                if (!h.Fits(spot)) continue;
                float chance = h.chance * s.Taste(spot.offer) * (h.rain > 0 ? Mathf.Lerp(1, h.rain, spot.rain) : 1);
                if (chance < 1 && roll() >= chance || s.single && gone(s)) break;
                kg = Mathf.Lerp(h.small, h.large, Mathf.Pow(roll(), h.rare));
                strength = s.might + (h.pull > 0 ? h.pull : s.pull) * kg;
                return s;
            }
        }
        kg = strength = 0;
        return null;
    }
}
