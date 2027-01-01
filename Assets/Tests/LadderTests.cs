using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

/// The whole ladder of the gear on paper: a traveller who fishes in an ordinary way, picks up what lies on the way, goes to the bench every evening and sells to the trader for 11 a day.
/// What is found in a day is a guess, not counted in the world.
public class LadderTests
{
    static (string kind, float kg, string where)[] Fish(int day) => day switch
    {
        0 => new[] { ("피라미", 0.05f, "야영지 물가"), ("붕어", 0.25f, "야영지 물가") },
        1 => new[] { ("붕어", 0.3f, "야영지 물가"), ("피라미", 0.06f, "개울 여울"), ("산천어", 0.2f, "개울 여울"), ("붕어", 0.4f, "야영지 물가") },
        2 => new[] { ("붕어", 0.3f, "호수 한가운데"), ("빙어", 0.05f, "호수 한가운데"), ("산천어", 0.3f, "개울 여울"), ("붕어", 0.6f, "야영지 물가") },
        3 => new[] { ("쏘가리", 0.7f, "호수 한가운데"), ("붕어", 0.3f, "야영지 물가"), ("산천어", 0.3f, "개울 여울"), ("붕어", 1.1f, "야영지 물가") },
        5 => new[] { ("잉어", 1.6f, "야영지 물가"), ("붕어", 0.3f, "야영지 물가"), ("산천어", 0.3f, "개울 여울"), ("붕어", 0.5f, "야영지 물가") },
        _ => new[] { ("붕어", 0.3f, "야영지 물가"), ("산천어", 0.3f, "개울 여울"), ("쏘가리", 0.4f, "호수 한가운데"), ("붕어", 0.8f, "야영지 물가") },
    };

    /// Each step with the evening it opened, the evening it was made and what it waited for; `free`: evenings with nothing made.
    static (List<(string does, int opened, int made, string wanted)> steps, List<int> free) Play(int twigs, int hair, int feathers, int scraps, int days)
    {
        Gear.Restore(null); Stuff.Restore(null); Trade.Restore(null); Beds.Restore(null);
        var pouch = new Dictionary<Food, int> { [Food.Twigs] = 2, [Food.Hair] = 0, [Food.Feather] = 0, [Food.Scrap] = 0 }; // two twigs lie at the bench
        int Have(Food f) => Stuff.Is(f) ? Stuff.Have(f) : pouch.GetValueOrDefault(f);
        void Spend(IEnumerable<Food> needs) { foreach (var f in needs) if (!Stuff.Is(f)) pouch[f]--; else Stuff.Spend(f); }
        var all = new List<Catch>();
        var (opened, wanted, steps, free) = (new Dictionary<string, int>(), new Dictionary<string, SortedSet<string>>(), new List<(string, int, int, string)>(), new List<int>());
        var things = ((Gear.Thing[])Enum.GetValues(typeof(Gear.Thing))).Where(t => t != Gear.Thing.Rings).ToArray(); // those wait for what was done, not for stuff (DeedTests)
        for (int day = 0; day < days; day++)
        {
            if (Visits.Comes(day))
            {
                var book = Trade.Kept(); book.tally += 11 * (day % 5 == 1 ? day == 1 ? 1 : 3 : 2); Trade.Restore(book); Trade.Moor(day);
                foreach (var good in Trade.Goods.Where(g => Stuff.Of(g.ware) != null).OrderBy(g => things.Any(t => Gear.Next(t) is { } s && s.Learnt(all) && s.needs.Contains(Stuff.Of(g.ware).Value)) ? 0 : 1)) while (Trade.Take(good)) { }
            }
            var fish = Fish(day);
            for (int i = 0; i < fish.Length; i++) all.Add(new Catch { kind = fish[i].kind, kg = fish[i].kg, where = fish[i].where, released = i == 0, by = i == 0 ? "bait:6" : "float", hours = day * 24 + (day == 0 ? 18.5f + i * 2.5f : 9 + i * 4.2f) }); // the last one by night
            foreach (var (food, many) in new[] { (Food.Twigs, twigs), (Food.Hair, hair), (Food.Feather, feathers), (Food.Scrap, scraps) })
                for (int i = 0; i < (day == 0 ? (many + 1) / 2 : many) && pouch.Values.Sum() < Gear.Room; i++) if (pouch[food] < (food is Food.Scrap or Food.Feather ? 3 : 6)) pouch[food]++; // no strip is cut beyond three, no fourth feather picked up (five and five twigs left no room for the hair), and nobody fills the pouch with twigs
            Stuff.Ash = day > 0;
            if (Gear.Level(Gear.Thing.Window) > 0) Beds.Note(day * 20, 0, 3, "자갈 바닥", null, 0, day * 24); // one bed a day is looked at
            if (Gear.Level(Gear.Thing.Plumb) > 0) for (int i = 0; i < 2; i++) Beds.Sound(day * 20, 50 + 20 * i, 7, Beds.Silt, 10, day * 24);
            int before = steps.Count;
            for (bool busy = true; busy;)
            {
                busy = false;
                var open = things.Where(t => Gear.Next(t) is { } s && s.Learnt(all)).Select(t => Gear.Next(t).Value).ToList();
                foreach (var s in open) opened.TryAdd(s.does, day);
                // What has waited longest comes first, and before the next thing whatever it lacks for the box, and what that is made of in turn.
                foreach (var s in open.OrderBy(s => opened[s.does]).ThenByDescending(s => s.needs.Length))
                {
                    var lacks = Gear.Missing(s.needs, Have).Select(m => m.food).ToHashSet();
                    if (lacks.Count == 0)
                    {
                        Spend(s.needs); Gear.Made(s.thing); busy = true;
                        steps.Add((s.does, opened[s.does], day, wanted.TryGetValue(s.does, out var w) ? string.Join(", ", w) : ""));
                        break;
                    }
                    foreach (var b in Gear.Stuffs.Where(b => lacks.Contains(b.gives.Value)).ToList()) foreach (var m in Gear.Missing(b.needs, Have)) lacks.Add(m.food);
                    foreach (var b in Gear.Stuffs)
                        if (!busy && lacks.Contains(b.gives.Value) && b.Learnt(all) && Gear.Missing(b.needs, Have).Count == 0 && (b.gives != Food.Coal || Stuff.Ash)) { Spend(b.needs); Stuff.Made(b.gives.Value, b.many); busy = true; }
                    if (busy) break;
                }
                if (busy) continue;
                foreach (var s in open)
                    foreach (var m in Gear.Missing(s.needs, Have))
                    {
                        if (!wanted.TryGetValue(s.does, out var w)) wanted[s.does] = w = new();
                        w.Add(Stuff.Name(m.food) ?? m.food.ToString());
                    }
            }
            if (steps.Count == before) free.Add(day);
        }
        foreach (var t in things) for (var s = Gear.Next(t); s != null; Gear.Made(t), s = Gear.Next(t)) steps.Add((s.Value.does, opened.GetValueOrDefault(s.Value.does, -1), -1, wanted.TryGetValue(s.Value.does, out var w) ? string.Join(", ", w) : ""));
        Gear.Restore(null); Stuff.Restore(null); Trade.Restore(null); Beds.Restore(null);
        return (steps, free);
    }

    [Test]
    public void NoDayOfTheFirstSixIsWithoutSomethingNewAndNothingIsAWall()
    {
        foreach (var (name, twigs, hair, feathers, scraps) in new[] { ("usual", 4, 2, 2, 3), ("lean", 2, 1, 1, 2) })
        {
            var (steps, free) = Play(twigs, hair, feathers, scraps, 27);
            Console.WriteLine($"{name}: evenings with nothing made {string.Join(" ", free.Select(d => d + 1))}");
            foreach (var s in steps) Console.WriteLine($"  open {s.opened + 1} made {s.made + 1} waited {s.made - s.opened} {s.does} [{s.wanted}]");
            if (name != "usual") continue;
            Assert.That(free.Where(d => d < 6), Is.Empty, "evenings with nothing new");
            var box = Gear.Steps.Where(s => s.thing == Gear.Thing.Window).Select(s => s.does).ToList();
            Assert.That(steps.Where(s => box.Contains(s.does)).Select(s => s.made + 1), Is.All.InRange(14, 21), "the box with the glass is for the third week, when the rest is made");
            var lead = Gear.Steps.Where(s => s.thing == Gear.Thing.Plumb).Select(s => s.does).ToList();
            Assert.That(steps.Where(s => lead.Contains(s.does)).Select(s => s.made + 1), Is.All.InRange(20, 30), "the sounding lead is for the fourth week");
            box.AddRange(lead);
            Assert.That(steps.Where(s => !box.Contains(s.does)).Max(s => s.made), Is.LessThan(14)); // most waits are only a queue: ten things or so stand open at a time
            Assert.That(steps.Where(s => s.made < 0), Is.Empty);
            // What one thing takes from nothing, with what is made for it at the bench.
            foreach (var s in Gear.Steps)
            {
                var raw = new List<Food>();
                void Take(IEnumerable<Food> needs)
                {
                    foreach (var g in needs.GroupBy(f => f))
                        if (!Stuff.Is(g.Key)) raw.AddRange(g);
                        else if (!Stuff.Bought(g.Key)) { var b = Gear.Stuffs.First(b => b.gives == g.Key); for (int i = 0; i < g.Count(); i += b.many) Take(b.needs); }
                }
                Take(s.needs);
                foreach (var g in raw.GroupBy(f => f))
                    Assert.That(g.Count() / (float)(g.Key switch { Food.Twigs => twigs, Food.Hair => hair, Food.Feather => feathers, _ => scraps }), Is.LessThanOrEqualTo(3), $"days of {g.Key} for {s.does}");
            }
        }
    }
}
