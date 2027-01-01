using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The old float somebody lost, adrift before the camp from the thirteenth day (Adrift): cast beyond it and it comes in on the line. Three fish are cut into it, and the traveller's own are held against them. It changes no fish.
public static class OldFloat
{
    public const double From = 12 * 24; // h
    public static readonly (string kind, float kg)[] Cut = { ("붕어", 0.7f), (Species.Catfish, 1.8f), ("잉어", 4.5f) }; // one in five or six of its kind is as heavy

    /// Where it drifts: x and z; when it was fetched, -1 while it is not.
    [Serializable] public class Kept { public float x, z; public bool placed; public double found = -1; }
    static Kept now = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => now = new();
    public static Kept Keep() => now;
    public static void Restore(Kept kept) => now = kept != null && double.IsFinite(kept.found) && float.IsFinite(kept.x) && float.IsFinite(kept.z) ? kept : new();

    public static bool Found => now.found >= 0;
    public static bool Drifts(double clock) => !Found && clock >= From;
    public static void Fetched(double clock) => now.found = clock;

    static Catch? Mine(List<Catch> all, string kind) { Catch? best = null; foreach (var c in all) if (c.kind == kind && (best is not { } b || c.kg > b.kg)) best = c; return best; }
    public static bool Passed(List<Catch> all, int i) => Mine(all, Cut[i].kind) is { } c && c.kg > Cut[i].kg;
    public static int Passed(List<Catch> all) => Enumerable.Range(0, Cut.Length).Count(i => Passed(all, i));

    static string Kg(float kg) => kg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " kg";
    /// The three for the notebook: what is cut there and the best of one's own.
    public static string Line(List<Catch> all, int i)
    {
        var (kind, kg) = Cut[i];
        if (Mine(all, kind) is not { } mine) return $"{kind} {Kg(kg)}. 나는 아직 못 낚았다.";
        return mine.kg > kg ? $"{kind} {Kg(kg)}. {(int)(mine.hours / 24) + 1}일째에 {Kg(mine.kg)}으로 넘어섰다." : $"{kind} {Kg(kg)}. 내 가장 큰 것은 {mine.kg.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} kg.";
    }

    /// The fish just landed is the first heavier than the one cut there: said once, else null.
    public static string News(List<Catch> all)
    {
        if (!Found || all.Count == 0) return null;
        int i = Array.FindIndex(Cut, c => c.kind == all[^1].kind);
        if (i < 0 || all[^1].kg <= Cut[i].kg || all.Take(all.Count - 1).Any(c => c.kind == Cut[i].kind && c.kg > Cut[i].kg)) return null;
        int n = Passed(all);
        return $"옛 찌에 새겨진 {Cut[i].kind}보다 크다! " + (n == Cut.Length ? "셋을 모두 넘어섰다" : $"{Cut.Length}마리 중 {n}마리를 넘어섰다");
    }
}
