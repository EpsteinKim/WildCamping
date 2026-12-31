using System;
using System.Collections.Generic;
using System.Linq;

/// Where one's own fish took, for the drawings of the places in the notebook (WaterPage): which of them lie together, and what those have in common. Only what is on record; nothing here is asked by a fish.
public static class Spots
{
    const int Few = 3, Most = 2; // fish that make a gathering, gatherings told of on a page

    /// Whether its spot is on record: noted since 2026-12-31.
    public static bool Noted(Catch c) => c.x != 0 || c.z != 0;

    /// The thickest gatherings, the thickest first: three fish or more within `near` metres of one of them. None is in two.
    public static List<List<Catch>> Gathered(IEnumerable<Catch> all, float near)
    {
        var left = all.Where(Noted).ToList();
        var found = new List<List<Catch>>();
        while (found.Count < Most)
        {
            var best = new List<Catch>();
            foreach (var a in left)
            {
                var round = left.Where(b => (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z) <= near * near).ToList();
                if (round.Count > best.Count) best = round;
            }
            if (best.Count < Few) break;
            found.Add(best);
            left.RemoveAll(best.Contains);
        }
        return found;
    }

    static string Place(Lie lie) => lie switch
    {
        Lie.Seam => "빠른 물과 느린 물 사이에서", Lie.Drop => "바닥이 깊어지는 턱에서", Lie.Shade => "나무 그늘에서", Lie.Wood => "잠긴 나무 곁에서", Lie.Weed => "물풀 가장자리에서",
        Lie.Stone => "바위 곁에서", Lie.Inlet => "물이 흘러드는 곳에서", Lie.Lamp => "등불 빛 가장자리에서", Lie.Foam => "거품 줄에서", _ => "이 둘레에서",
    };

    static (T what, int many) Top<T>(IEnumerable<T> some) => some.GroupBy(s => s).OrderByDescending(g => g.Count()).Select(g => (g.Key, g.Count())).First();

    /// What a gathering has in common. A thing is named when two in three share it, and with their number unless all do.
    public static string Line(List<Catch> some)
    {
        int n = some.Count;
        bool Shared(int many) => many * 3 >= n * 2;
        var lie = Top(some.Select(c => c.lie));
        var (kind, kinds) = Top(some.Select(c => c.kind));
        var ways = some.Select(c => Beats.Way(c.by)).Distinct().ToList();
        string first = $"{Place(Shared(lie.many) ? (Lie)lie.what : Lie.None)} {(ways.Count == 1 ? Beats.With(ways[0]) + " " : "")}{(kinds == n ? kind + " " : "")}{Diary.Many(n)}.";

        var (part, same) = Top(some.Select(c => Diary.PartOf(c.hours)));
        int wet = some.Count(c => Weather.At(c.hours).Rain > 0.1f);
        if (same == n && wet == n) return $"{first} 모두 비 오는 {part}이었다.";
        string Of(int many) => many == n ? "모두" : Diary.Many(many) + "는";
        var told = new List<string>();
        if (Shared(same)) told.Add($"{Of(same)} {part}");
        if (Shared(wet)) told.Add($"{Of(wet)} 비 올 때");
        return told.Count == 0 ? first + " 때는 저마다 달랐다." : $"{first} {string.Join(", ", told)}{(Shared(wet) ? "였다" : "이었다")}.";
    }
}
