// SmokeTests' asserts in plain C#, run outside Unity with Unity's own dotnet (Tools/AGENT_RULES.md: sums that need no scene).
using System;
using UnityEngine;
static class DryFish { public const float Hours = 22; }
static class Run
{
    static int bad;
    static void That(bool ok, string what) { Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) bad++; }
    static int Main()
    {
        That(Smoke.At(Smoke.From(18, double.NaN), 30) == 0, "no fire, no smoke");
        double from = Smoke.From(18, 18.5);
        That(from == 18.5, "from the fire");
        That(Smoke.From(19, 18.5) == 19, "hung into a fire already laid");
        float half = Smoke.At(from, from + 2); That(half >= 0.4f && half <= 0.6f, $"half way at 2 h: {half}");
        That(Smoke.At(from, from + Smoke.Hours) == 1, "done at Hours");
        That(Smoke.Hours < DryFish.Hours / 3, "an evening, not a day");
        That(Smoke.Past(from, from + Smoke.Hours) == 0, "not past at done");
        That(Smoke.Past(from, from + 1000) == 1, "forgotten: dark, and still there");
        float Bright(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        Color silver = Smoke.Tint(0, 0), gold = Smoke.Tint(0.55f, 0), brown = Smoke.Tint(1, 0), dark = Smoke.Tint(1, 1);
        That(silver.b - silver.r > gold.b - gold.r - 0.01f, "silver to gold: blue goes first");
        That(gold.r - gold.b > 0.35f, $"gold is warm: {gold.r - gold.b}");
        That(Bright(silver) > Bright(gold), "silver brighter than gold");
        That(Bright(gold) > Bright(brown) * 1.4f, $"gold to brown {Bright(gold) / Bright(brown):0.00}");
        That(Bright(brown) > Bright(dark) * 1.4f, $"brown to dark {Bright(brown) / Bright(dark):0.00}");
        string[] said = { Smoke.Words(0, 0, false), Smoke.Words(0.1f, 0, true), Smoke.Words(0.5f, 0, true), Smoke.Words(0.9f, 0, true), Smoke.Words(1, 0, true), Smoke.Words(1, 1, true) };
        That(new System.Collections.Generic.HashSet<string>(said).Count == said.Length, "six different words");
        foreach (var s in said) That(!s.Contains("\u00b7"), "no middle dot: " + s);
        Console.WriteLine(bad == 0 ? "SMOKETESTS PASSED" : $"SMOKETESTS {bad} FAILED");
        return bad;
    }
}
