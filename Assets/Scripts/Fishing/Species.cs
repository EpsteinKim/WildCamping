using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Kinds of water, as the angler's surroundings are told to the table. A place can be several at once: the bay is part of the lake.
[Flags]
public enum Waters { Lake = 1, Bay = 2, Pond = 4, Fall = 8, Stream = 16, Island = 32, Middle = 64, Rocks = 128, Tarn = 256, Mouth = 512 }

/// One landed fish as the notebook keeps it. The field names are in every save.
[Serializable]
public struct Catch
{
    public string kind;
    public float kg;
    public double hours; // in-game, since the first midnight
    public string where;
    public bool released;
    public bool weak; // let go after too long out of the water: it wobbled off
    public string reach; // one of Beats.All, null in saves from before and on waters without a line there
    public string by; // "fly:N" the pattern, "bait:N" the Food, "lure", "lure:N" the one carved (Carving), or "float"; null in saves from before

    public float x, z; // where it was hooked, both 0 in saves from before 2026-12-31
    public int lie;    // the Lie read there then

    /// For the save. The last fish may still be in the hands, neither kept nor let go: it is written as let go, for it never came into the bag, and an old fish written as kept would never be met again.
    public static List<Catch> Saved(List<Catch> all, bool inHands)
    {
        if (!inHands || all.Count == 0) return all;
        var last = all[^1];
        last.released = true;
        return all.SkipLast(1).Append(last).ToList();
    }

    /// From a save. Until 2026-12-22 a fish in the hands at quitting was written as kept. It is told by Pressure: half is added at the landing and the other half,
    /// at the same place, when the fish is kept. With only the first half it never came into the bag. A catch older than what Pressure remembers stays as it is.
    public static List<Catch> Loaded(List<Catch> all, List<Pressure.Taken> taken) => all.FindAll(c => c.kg is > 0 and < 1000 && c.hours is >= 0 and < 1e9).ConvertAll(c => // one of no weight or no hour would close the notebook for good: a file anyone can edit
    {
        int at = c.released ? -1 : taken.FindIndex(t => t.released && Math.Abs(t.hours - c.hours) < 1e-6);
        if (at >= 0 && taken.Count(t => t.at == taken[at].at) == 1) c.released = true;
        return c;
    });
}

/// What hangs on the line. Plain is the float as it always was, which every fish takes.
public enum Offer { Plain, Worm, Dough, Caddis, SmallFish, Fly, Lure, Hopper } // taste tables are in this order; a hopper tastes as a caddis, see Taste

/// The moment a bait lies in the water.
public struct Spot
{
    public Waters waters;
    public float depth, hour; // metres; 0 to 24
    public float rain;        // 0 dry, 1 steady rain
    public Offer offer;
    public float weeds, timber; // cover there, 0 to 1, see Shallows.At
    public double clock;        // hours since the first midnight, for Spawn; 0 where it does not matter
    public bool ledger;         // the bait lies on the bed by a lead, not under a float
    public float spate;         // how far running water there is up and coloured (Spate.At); 0 on still water and where it does not matter
}

/// Where and when a kind is met, how often, and how large it is there. Of several, the first that fits counts.
public struct Haunt
{
    public Waters waters;
    public float from, to;       // hours, over midnight if `from` is the later; both 0 is all day
    public float deeper, shallower; // than this many metres; 0 is no limit
    public float chance;         // that it is this kind and none of those further up in the table
    public float rain;           // times the chance in steady rain; 0 means no difference
    public bool weedy, timbered; // keeps to such cover: met twice as often in the thick of it as on open water
    public float inWeeds;        // only where the weeds are at least this thick (Spot.weeds), 0 anywhere
    public float pull;           // in newtons per kilogram, where it differs from the rest of the kind
    public bool ledger;          // takes only a bait on the bed (Spot.ledger): never one under a float
    public float spate;          // only when running water is up at least this much (Spot.spate), 0 any time
    public float small, large, rare; // kilograms, and how strongly the small ones outnumber the large

    float Cover(in Spot s) => weedy ? Mathf.Lerp(0.7f, 1.4f, s.weeds) : timbered ? Mathf.Lerp(0.7f, 1.4f, s.timber) : 1;
    public float Chance(in Spot s) => chance * Cover(s) * (rain > 0 ? Mathf.Lerp(1, rain, s.rain) : 1);

    public bool Fits(in Spot s) => (waters & s.waters) != 0 && s.depth > deeper && (shallower == 0 || s.depth < shallower)
        && s.weeds >= inWeeds && (!ledger || s.ledger) && s.spate >= spate && (from == to || (from < to ? s.hour > from && s.hour < to : s.hour > from || s.hour < to));
}

/// One kind of fish. Adding one is an entry in All and a model of that name in Assets/Art/Fish.
public sealed class Species
{
    public const string Old = "늙은 곤들매기", Catfish = "메기", Taimen = "자치", Silver = "은곤들매기", Eel = "뱀장어";

    public string name, model;
    public Color tint = Color.white; // over the model's own colours
    public float lengthAtKg;      // of the model, metres
    public Haunt[] haunts;
    public float pull, might;     // hardest pull in newtons per kilogram, and newtons that do not depend on its weight
    public Nature nature = Nature.Plain;
    public float shy;             // how little it bears: from 0 to 1, where 1 flees from a step or a shadow
    public bool shoals;           // where one bites the next is not long in coming
    public bool white;            // flesh, in the pot and on the stick
    /// Protected, or too rare to take: it can only be let go.
    public bool spared;
    public bool nocturnal;        // feeds by night and the darker the better: the moon's phase counts (Moonlit)
    public string remark;         // what the traveller writes under its drawing
    /// One alone in all this water. Kept, it is gone for good; let go, it may come again after half a day.
    public bool single;
    /// How gladly it takes each Offer, from 0 to 1, in the order of the enum. What is not listed counts as 1.
    public float[] taste = Array.Empty<float>();

    public float Taste(Offer offer) => offer == Offer.Hopper ? Taste(Offer.Caddis) : (int)offer < taste.Length ? taste[(int)offer] : 1; // both are the insect column

    /// Asked from the last to the first, so the rare ones stand below and the one that comes when no other does on top.
    public static readonly Species[] All =
    {
        new()
        {
            name = "무지개송어", model = "trout", lengthAtKg = 0.44f, pull = 10, taste = new[] { 1, 1, 0.1f, 0.9f, 0.6f, 1, 1 },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Fall, deeper = 1.6f, chance = 1, pull = 12, small = 0.15f, large = 0.8f, rare = 1.6f }, // small and quick, as in any cold brook
                new() { waters = Waters.Lake, from = 4.3f, to = 8, deeper = 1.6f, chance = 1, small = 0.3f, large = 2.4f, rare = 1.7f },
                new() { waters = Waters.Lake, from = 17, to = 20.2f, deeper = 1.6f, chance = 1, small = 0.3f, large = 2.4f, rare = 1.7f },
                new() { waters = Waters.Lake, deeper = 1.6f, chance = 1, small = 0.3f, large = 1.5f, rare = 1.7f },
            },
        },
        new()
        {
            name = "피라미", model = "minnow", lengthAtKg = 0.48f, might = 0.6f, taste = new[] { 1, 0.8f, 0.8f, 1, 0, 0.7f, 0.1f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Lake, from = 4.3f, to = 8, deeper = 1.6f, chance = 0.2f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, from = 17, to = 20.2f, deeper = 1.6f, chance = 0.2f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, from = 7, to = 18, deeper = 1.6f, chance = 0.75f, small = 0.02f, large = 0.11f, rare = 1.5f },
                new() { waters = Waters.Lake, deeper = 1.6f, chance = 0.4f, small = 0.02f, large = 0.11f, rare = 1.5f },
            },
        },
        new()
        {
            name = "곤들매기", model = "char", lengthAtKg = 0.46f, pull = 13, shy = 1, taste = new[] { 1, 1, 0, 0.9f, 0.8f, 0.9f, 0.9f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Pond, deeper = 1.6f, chance = 1, small = 0.2f, large = 0.9f, rare = 2 },
                new() { waters = Waters.Tarn, deeper = 1.6f, chance = 1, small = 0.1f, large = 0.55f, rare = 1.8f }, // little to eat up there
            },
        },
        new()
        {
            name = Catfish, model = "catfish", lengthAtKg = 0.51f, pull = 13, nature = Nature.Digger, nocturnal = true, white = true, taste = new[] { 1, 1, 0.1f, 0.2f, 1, 0, 0.5f },
            haunts = new Haunt[]
            {
                // Where dead trees lie in the water it has its holes; elsewhere it passes by.
                new() { waters = Waters.Bay, from = 20.4f, to = 4, deeper = 1.6f, chance = 0.75f, small = 0.5f, large = 2.6f, rare = 1.6f },
                new() { waters = Waters.Lake, from = 20.4f, to = 4, deeper = 1.6f, chance = 0.5f, small = 0.5f, large = 2.6f, rare = 1.6f },
                // By night it comes up into the shallows and the reeds to hunt.
                new() { waters = Waters.Lake, from = 21, to = 4, deeper = 0.6f, shallower = 1.6f, chance = 0.4f, small = 0.4f, large = 1.8f, rare = 1.8f },
            },
        },
        new()
        {
            name = Old, model = "char", lengthAtKg = 0.46f, might = 34, single = true, taste = new[] { 1, 0.7f, 0, 0.3f, 1, 0.3f, 0.8f },
            haunts = new Haunt[] { new() { waters = Waters.Lake, from = 4.3f, to = 8, deeper = 3, chance = 0.15f, small = 4.4f, large = 5.1f, rare = 1 } },
        },
        new()
        {
            // Crucian carp. It sucks the bait in head down and rights itself, and that lifts the sinker.
            name = "붕어", model = "crucian", lengthAtKg = 0.385f, pull = 11, white = true, taste = new[] { 1, 1, 1, 0.3f, 0, 0.05f, 0 },
            remark = "찌가 잠기지 않고 슬며시 올라왔다.",
            nature = new() { look = new(1.5f, 4), pause = new(0.8f, 2.2f), fewest = 1, most = 3, pluck = new(0.005f, 0.011f), keeps = new(2.4f, 3.6f), takes = 0.02f, lifts = true, runs = new(0.8f, 1.8f), rests = new(0.6f, 1.4f), resting = 0.4f, tires = 11, pace = 0.3f, veers = 105, wriggle = 0.7f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Lake, from = 4.2f, to = 8.3f, deeper = 0.85f, shallower = 1.7f, weedy = true, chance = 0.6f, rain = 0.5f, small = 0.08f, large = 0.95f, rare = 1.9f },
                new() { waters = Waters.Bay, from = 4.2f, to = 9.5f, deeper = 0.85f, shallower = 2.2f, weedy = true, chance = 0.45f, small = 0.1f, large = 1.1f, rare = 1.7f },
                // Through the day it stays among the stems and takes now and then; the open shallows are empty.
                new() { waters = Waters.Lake, from = 8.3f, to = 20.5f, deeper = 0.6f, shallower = 1.7f, inWeeds = 0.4f, chance = 0.3f, small = 0.08f, large = 0.8f, rare = 2.1f },
            },
        },
        new()
        {
            // Common carp. Mouths and spits the bait for minutes, then does not stop.
            name = "잉어", model = "carp", lengthAtKg = 0.43f, pull = 5, might = 8, white = true, taste = new[] { 1, 0.8f, 1, 0.1f, 0, 0.05f, 0 },
            remark = "오래 망설이더니 끝없이 달렸다.",
            nature = new() { look = new(3, 7), pause = new(1.6f, 4.5f), fewest = 4, most = 8, pluck = new(0.006f, 0.022f), keeps = new(2.2f, 3.4f), takes = 0.07f, runs = new(6, 11), rests = new(2, 4), resting = 0.35f, tires = 17, pace = 0.85f, veers = 35, wriggle = 0.5f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Bay, from = 12.5f, to = 20.4f, deeper = 1.2f, timbered = true, chance = 0.4f, rain = 1.3f, small = 1.4f, large = 6.5f, rare = 1.9f },
                new() { waters = Waters.Bay, from = 20.4f, to = 24, deeper = 1.2f, timbered = true, chance = 0.15f, small = 1.4f, large = 6.5f, rare = 1.9f },
            },
        },
        new()
        {
            // Pond smelt, as light as a letter: the float only trembles.
            name = "빙어", model = "smelt", lengthAtKg = 0.54f, might = 0.7f, white = true, shoals = true, taste = new[] { 1, 1, 0.6f, 0.8f, 0, 0.2f, 0 },
            remark = "오이 냄새. 하나가 물면 잇따라 문다.",
            nature = new() { look = new(0.1f, 0.5f), pause = new(0.08f, 0.25f), fewest = 4, most = 10, pluck = new(0.003f, 0.008f), keeps = new(1.6f, 2.6f), takes = 0.06f, runs = new(0.3f, 0.8f), rests = new(0.3f, 0.8f), running = 0.75f, resting = 0.6f, tires = 5, veers = 60 },
            haunts = new Haunt[] { new() { waters = Waters.Island, from = 4.3f, to = 10.5f, deeper = 2.2f, chance = 0.8f, small = 0.006f, large = 0.022f, rare = 1.3f } },
        },
        new()
        {
            // Mandarin fish. Lies in wait between boulders, takes once and hard, and is back in its hole before one knows.
            name = "쏘가리", model = "mandarin", lengthAtKg = 0.42f, pull = 14, white = true, taste = new[] { 1, 0.4f, 0, 0.1f, 1, 0.3f, 1 },
            remark = "단번에 물고 바위틈에 버틴다.",
            nature = new() { look = new(0.1f, 0.4f), fewest = 0, most = 0, keeps = new(0.75f, 1.1f), takes = 0.85f, runs = new(0.7f, 1.6f), rests = new(2, 4.5f), running = 1.15f, resting = 0.3f, tires = 13, level = 0.8f, veers = 110, hugs = true, snags = true, wedges = 0.85f, wriggle = 0.8f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Rocks, from = 17.3f, to = 21.8f, deeper = 1.2f, chance = 0.55f, small = 0.3f, large = 2.3f, rare = 1.8f },
                new() { waters = Waters.Rocks, from = 21.8f, to = 4.6f, deeper = 1.2f, chance = 0.2f, small = 0.3f, large = 2.3f, rare = 1.8f },
            },
        },
        new()
        {
            // The masu salmon that never went to sea. One quick pluck, and it is off at a shadow.
            name = "산천어", model = "masu", lengthAtKg = 0.43f, pull = 15, shy = 1, taste = new[] { 1, 0.9f, 0, 1, 0.3f, 1, 0.5f },
            remark = "발소리와 그림자에 달아난다.",
            nature = new() { look = new(0.05f, 0.3f), pause = new(0.2f, 0.6f), fewest = 0, most = 2, pluck = new(0.015f, 0.03f), keeps = new(0.55f, 0.8f), takes = 0.45f, runs = new(0.4f, 1.1f), rests = new(0.2f, 0.6f), resting = 0.5f, tires = 9, pace = 1.2f, veers = 160, leaps = 0.12f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Stream, from = 4.5f, to = 20.5f, deeper = 0.4f, chance = 1, small = 0.05f, large = 0.38f, rare = 1.7f },
                // After dark the bigger ones leave cover to feed in the tails of the pools.
                new() { waters = Waters.Stream, from = 20.5f, to = 4.5f, deeper = 0.4f, chance = 0.45f, small = 0.12f, large = 0.45f, rare = 1.4f },
                new() { waters = Waters.Fall, from = 4.5f, to = 20.5f, chance = 0.3f, small = 0.08f, large = 0.45f, rare = 1.6f },
                // With a low sun some come down to where the brook runs out into the lake. Only where a trout would bite too: another fish, no sooner.
                new() { waters = Waters.Mouth, from = 4.3f, to = 8, deeper = 1.6f, chance = 0.35f, small = 0.1f, large = 0.45f, rare = 1.6f },
                new() { waters = Waters.Mouth, from = 17, to = 20.2f, deeper = 1.6f, chance = 0.35f, small = 0.1f, large = 0.45f, rare = 1.6f },
            },
        },
        new()
        {
            // Lenok, protected in Korea. Gathers under falls and jumps at them.
            name = "열목어", model = "lenok", lengthAtKg = 0.45f, pull = 12, shy = 0.5f, spared = true, taste = new[] { 1, 0.8f, 0, 1, 0.7f, 0.9f, 0.8f },
            remark = "지켜야 하는 물고기라 보기만 하고 보냈다.",
            nature = new() { look = new(0.5f, 1.5f), pause = new(0.6f, 1.4f), fewest = 1, most = 2, pluck = new(0.018f, 0.03f), keeps = new(0.9f, 1.4f), takes = 0.25f, runs = new(1.6f, 3), rests = new(0.8f, 1.8f), tires = 17, pace = 1.2f, leaps = 0.8f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Fall, from = 4.3f, to = 9.5f, deeper = 1.4f, chance = 0.45f, rain = 1.5f, small = 0.5f, large = 2.4f, rare = 1.7f },
                new() { waters = Waters.Fall, from = 16.5f, to = 20.6f, deeper = 1.4f, chance = 0.45f, rain = 1.5f, small = 0.5f, large = 2.4f, rare = 1.7f },
            },
        },
        new()
        {
            // Korean taimen of the Yalu and the Changjin, of which nobody knows how many are left.
            name = Taimen, model = "taimen", lengthAtKg = 0.47f, might = 42, single = true, spared = true, taste = new[] { 1, 0.3f, 0, 0.1f, 1, 0.2f, 1 },
            remark = "압록강에 산다던 그 물고기. 아직 있었다. 아무에게도 말하지 않고 보냈다.",
            nature = new() { look = new(2, 5), pause = new(2, 4), fewest = 0, most = 1, pluck = new(0.02f, 0.035f), keeps = new(1.6f, 2.4f), takes = 0.1f, runs = new(6, 12), rests = new(3, 6), running = 1, resting = 0.4f, tires = 20, pace = 0.9f, level = 0.85f, veers = 50, leaps = 0.15f, hugs = true, wedges = 0.6f, wriggle = 0.6f },
            haunts = new Haunt[] { new() { waters = Waters.Middle, from = 18.5f, to = 1, deeper = 6, chance = 0.12f, small = 5.5f, large = 7.5f, rare = 1 } },
        },
        new()
        {
            // Lives in the tarn behind the summit and nowhere else. Out in the deep by day; with a low sun it comes in to the stones. Circles the bait, takes it softly, then goes a long way.
            name = Silver, model = "char", tint = new(1.15f, 1.42f, 2), lengthAtKg = 0.49f, pull = 15, might = 3, shy = 0.6f, taste = new[] { 1, 0.7f, 0, 1, 0.6f, 1, 0.7f },
            remark = "정상 너머 찬물에만 산다. 해가 낮을 때 돌 곁으로 온다.",
            nature = new() { look = new(1.5f, 4.5f), pause = new(1, 2.4f), fewest = 0, most = 2, pluck = new(0.008f, 0.016f), keeps = new(1.1f, 1.8f), takes = 0.12f, runs = new(3, 7), rests = new(1, 2), resting = 0.35f, tires = 16, pace = 1.25f, veers = 45, level = 0.9f },
            haunts = new Haunt[]
            {
                new() { waters = Waters.Tarn, from = 4, to = 8.8f, deeper = 1.6f, chance = 0.5f, small = 0.45f, large = 2.7f, rare = 1.8f },
                new() { waters = Waters.Tarn, from = 16.2f, to = 20.6f, deeper = 1.6f, chance = 0.45f, small = 0.45f, large = 2.7f, rare = 1.8f },
                new() { waters = Waters.Tarn, deeper = 5, chance = 0.25f, small = 0.45f, large = 2, rare = 1.8f },
            },
        },
        new()
        {
            // Up the brook from the lake on a dark night after rain, when the water is up and brown: it noses along the bed for worms and takes only what lies there.
            name = Eel, model = "eel", lengthAtKg = 0.85f, pull = 14, nocturnal = true, white = true, taste = new[] { 0.3f, 1, 0.2f, 0.6f, 0.8f, 0, 0.1f },
            remark = "줄이 천천히 끌려갔다. 걸고 나니 바닥으로만 파고들었다.",
            nature = Nature.Eel,
            haunts = new Haunt[]
            {
                new() { waters = Waters.Stream | Waters.Fall, from = 20.5f, to = 4.5f, deeper = 0.35f, ledger = true, spate = 0.3f, chance = 0.55f, small = 0.25f, large = 1.4f, rare = 1.8f },
            },
        },
    };

    /// Every model once. The first four keep their places: play tests reach for them by number.
    public static readonly string[] Models = Array.ConvertAll(All, s => s.model).Distinct().ToArray();

    static bool Any(Func<Haunt, bool> so) => Array.Exists(All, s => Array.Exists(s.haunts, h => so(h)));
    /// Whether anything at all bites there now.
    public static bool Bites(Spot spot) => Any(h => h.Fits(spot));

    /// On the small land, which has no tarn and no pond (Land.Tell): both chars live in the cold pool under the fall, by the hours, depth, size and strength they have up there.
    /// Only the common one comes in a third of the cases instead of always, for it shares this water with the trout.
    public static void CharsUnderTheFall()
    {
        foreach (var s in new[] { Of("곤들매기"), Of(Silver) })
        {
            if (Array.Exists(s.haunts, h => h.waters == Waters.Fall)) continue;
            s.haunts = s.haunts.Concat(s.haunts.Where(h => h.waters == Waters.Tarn && h.deeper < 2).Select(h => { h.waters = Waters.Fall; h.chance = Mathf.Min(h.chance, s.name == Silver ? 1 : 0.35f); return h; })).ToArray();
        }
        Of(Silver).remark = "폭포 밑 찬물에 산다. 해가 낮을 때 돌 곁으로 온다.";
    }

    public static Species Of(string name) => Array.Find(All, s => s.name == name);

    /// Who comes to a bait there, its weight, and its hardest pull in newtons. `roll` gives numbers from 0 to 1; `gone` tells of a single fish that it cannot come now. Null: nobody.
    public static Species Choose(in Spot spot, Func<float> roll, Predicate<Species> gone, out float kg, out float strength, Species[] among = null)
    {
        among ??= All;
        for (int i = among.Length - 1; i >= 0; i--)
        {
            var s = among[i];
            foreach (var h in s.haunts)
            {
                if (!h.Fits(spot)) continue;
                float plain = h.Chance(spot) * s.Taste(spot.offer), timed = plain * BaitHours.Factor(spot.offer, spot) * Moonlit.Bites(s, spot);
                float chance = Spawn.Chance(s.name, spot.clock, timed > plain ? Mathf.Max(plain, Mathf.Min(timed, 0.95f)) : timed); // its hour makes it likelier, never certain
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
