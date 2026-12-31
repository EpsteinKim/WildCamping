using System;
using System.Collections.Generic;
using System.Linq;

/// The day of a water on one cloth: a fish of its dawn, one of its evening and one of its night, each printed at the bench as it is caught (Making, PrintLine). The first one printed says which water it is;
/// what is still empty is among the day's wishes (Wishes), so that one goes back to that water at that hour. It reads the catches and changes nothing about them.
public static class DayCloth
{
    [Serializable] public class Cloth { public string reach; public List<Catch> fish = new(); }

    public static readonly string[] Parts = { "새벽", "저녁", "밤" };
    /// What a wish for an empty place says.
    public const string Plan = "천에 찍을 한 마리";
    /// Hours into the journey from which the bench knows of it: the first two days have enough of their own.
    const int From = 48;

    /// In the order they were begun: at most the last one still has empty places.
    public static readonly List<Cloth> All = new();
    public static Cloth Open => All.Count > 0 && All[^1].fish.Count < Parts.Length ? All[^1] : null;
    public static bool Known(List<Catch> all) => All.Count > 0 || all.Exists(c => c.hours >= From);
    public static bool Done(string reach) => All.Exists(c => c.reach == reach && c.fish.Count == Parts.Length);

    /// The place on a cloth a catch belongs to, null for the hours between.
    public static string Part(double hours) => Diary.PartOf(hours) is "한밤" ? "밤" : Array.Find(Parts, p => p == Diary.PartOf(hours));
    public static Catch? In(Cloth cloth, string part) => cloth.fish.Exists(c => Part(c.hours) == part) ? cloth.fish.Find(c => Part(c.hours) == part) : null;
    public static List<string> Empty(Cloth cloth) => Parts.Where(p => In(cloth, p) == null).ToList();
    /// "저녁과 밤"
    public static string Words(List<string> parts) => string.Join("과 ", parts);

    /// What can be printed now: on the open cloth the largest fish of that water caught since it was begun, in an hour still empty; else the latest catch of a water without a cloth, which begins one.
    public static Catch? Next(List<Catch> all)
    {
        if (!Known(all)) return null;
        if (Open is not { } open) return all.FindLastIndex(c => Part(c.hours) != null && Species.Of(c.kind) != null && Beats.Of(c) is { } reach && !Done(reach)) is >= 0 and var at ? all[at] : null;
        Catch? best = null;
        foreach (var c in all) if (Fits(open, Beats.Of(c), c.hours) && Species.Of(c.kind) != null && !(best?.kg >= c.kg)) best = c;
        return best;
    }
    static bool Fits(Cloth open, string reach, double hours) => reach == open.reach && hours > open.fish[0].hours && Part(hours) is { } part && In(open, part) == null;

    /// Prints it, and says what the cloth still wants.
    public static string Print(Catch c)
    {
        var cloth = Open;
        if (cloth == null) All.Add(cloth = new() { reach = Beats.Of(c) });
        cloth.fish.Add(c);
        return Empty(cloth) is { Count: > 0 } empty ? $"{cloth.reach}의 {Part(c.hours)}을 찍어 줄에 걸었습니다. {Words(empty)}에도 거기서 한 마리{(empty.Count > 1 ? "씩" : "")} 낚아 오세요"
            : $"{cloth.reach}의 하루가 다 찼습니다. 이제 다른 물의 하루를 시작할 수 있습니다";
    }

    /// With a fish just landed: that it is one the cloth waits for.
    public static string Wanted(string reach, double clock) => Open is { } open && Fits(open, reach, clock) ? $". 천의 빈 {Part(clock)} 칸에 찍을 수 있다" : "";

    /// From a save, a file anyone can edit.
    public static void Read(List<Cloth> saved)
    {
        All.Clear();
        foreach (var c in saved ?? new())
        {
            if (c?.fish == null || !Array.Exists(Beats.All, b => b.name == c.reach) || All.Exists(a => a.reach == c.reach) || Open != null) continue;
            var fish = c.fish.Where(f => f.kg is > 0 and < 1000 && f.hours is >= 0 and < 1e9 && Species.Of(f.kind) != null && Part(f.hours) != null).GroupBy(f => Part(f.hours)).Select(g => g.First()).OrderBy(f => f.hours).ToList();
            if (fish.Count > 0) All.Add(new() { reach = c.reach, fish = fish });
        }
    }
}
