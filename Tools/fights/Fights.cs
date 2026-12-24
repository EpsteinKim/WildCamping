// Fights by the game's own FishingSim, so that what the screen advises is what works: Tools/fights/run.sh. With "tests" it runs FishingTests instead.
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
static class Fights
{
    const int Seeds = 15;

    static void Tests()
    {
        foreach (var test in typeof(FishingTests).GetMethods().Where(m => m.IsDefined(typeof(NUnit.Framework.TestAttribute))))
        {
            var cases = new[] { new object[0] }.AsEnumerable();
            foreach (var p in test.GetParameters())
            {
                var values = p.GetCustomAttribute<NUnit.Framework.ValuesAttribute>();
                var given = p.ParameterType == typeof(bool) ? new object[] { false, true } : (object[])typeof(NUnit.Framework.ValuesAttribute).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(values);
                cases = cases.SelectMany(c => given.Select(v => c.Append(p.ParameterType.IsEnum ? v : Convert.ChangeType(v, p.ParameterType)).ToArray())).ToArray();
            }
            foreach (var c in cases)
                try { test.Invoke(new FishingTests(), c); Console.WriteLine($"ok   {test.Name}({string.Join(", ", c)})"); }
                catch (Exception e) { Console.WriteLine($"FAIL {test.Name}({string.Join(", ", c)}) {(e.InnerException ?? e).Message.Replace('\n', ' ')}"); }
        }
    }

    static void Main(string[] args)
    {
        if (args.Length > 0) { Tests(); return; }
        var tip = new Vector3(0, 2.5f, 0);
        // Given the seconds the drag has been slipping, the seconds since it last did, and what the line shows (0 to 1, near breaking).
        var ways = new (string, Func<float, float, float, bool>)[]
        {
            ("always winds", (_, _, _) => true),
            ("lets go 0.7 s into a run, winds 0.7 s after it", (hard, soft, _) => hard < 0.7f && soft > 0.7f),
            ("lets go only when the line sings, for a second", (_, soft, load) => load < 0.77f && soft > 0),
            ("never winds", (_, _, _) => false),
            ("does what the words say (Bout), 0.6 s late", (_, _, _) => false),
        };
        Console.WriteLine($"{"",48} kg: landed / line broke / hook out / not over, of {Seeds}; seconds");
        foreach (var (kind, nature, pull) in new[] { ("trout, 10 N/kg", Nature.Plain, 10f), ("catfish, 13 N/kg", Nature.Digger, 13f) })
            foreach (var (name, winds) in ways)
            {
                Console.Write($"{kind,-17} {name,-47}");
                foreach (float kg in new[] { 0.4f, 0.8f, 1.2f, 3 })
                {
                    int landed = 0, broke = 0, threw = 0, all = 0;
                    float took = 0;
                    for (int seed = 1; seed <= Seeds; seed++)
                    {
                        var sim = new FishingSim(tip, 0, seed) { Bottom = 3 };
                        string end = "";
                        sim.Happened += e => { if (e is FishingEvent.Landed or FishingEvent.ThrewHook or FishingEvent.LineBroke) end = e.ToString(); };
                        if (!sim.Hook(new Vector3(1, -0.6f, 15), kg, kg * pull, nature)) continue;
                        all++;
                        float t = 0, hard = 0, soft = 9, freed = 0, late = 0;
                        bool words = name.Contains("Bout"), hand = false;
                        var bout = new Bout();
                        for (; t < 240 && end == ""; t += 1 / 60f)
                        {
                            (hard, soft) = sim.Tension > 7.8f ? (hard + 1 / 60f, 0f) : (0f, soft + 1 / 60f);
                            float load = sim.Tension / sim.BreakingLoad;
                            if (load > 0.8f) freed = 1.2f;
                            freed -= 1 / 60f;
                            bool sings = name.Contains("sings");
                            // One who has never fished: before the words nothing, and then what they say until they say something else.
                            var act = bout.Tick(1 / 60f, true, sim.Tension >= sim.Drag * 0.98f, hand, sim.Tension < 0.2f, sim.Stamina < 0.3f && sim.LineLength < 6, true, sim.Worn);
                            bool? asks = act switch { Bout.Act.None => null, Bout.Act.Let or Bout.Act.Stay or Bout.Act.Break => false, _ => true };
                            late = asks == null || asks == hand ? 0 : late + 1 / 60f;
                            if (late > 0.6f) hand = !hand;
                            sim.Tick(1 / 60f, tip, 0, (words ? hand : sings ? freed <= 0 : winds(hard, soft, load)) ? 0.95f : 0);
                        }
                        if (end == "Landed") { landed++; took += t; } else if (end == "LineBroke") broke++; else if (end == "ThrewHook") threw++;
                    }
                    Console.Write($"  {kg}: {landed}/{broke}/{threw}/{all - landed - broke - threw} {took / MathF.Max(1, landed):0} s");
                }
                Console.WriteLine();
            }
    }
}
