using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// What the float told of each kind (read off its Nature, so that it is what the game plays), and the bands on one's own quill float, one for a day that had a float fish. It changes nothing about fish, float or bite.
public static class FloatBook
{
    // ---- how a kind takes, as it is seen on the float

    public enum Touch { None, Faint, Light, Taps, Shiver, Long } // before the take
    public enum Take { Under, Slow, Gone, Lifts }

    public static (Touch touch, Take take) Of(Nature n) =>
        (n.most == 0 ? Touch.None : n.fewest >= 4 ? n.look.x < 1 ? Touch.Shiver : Touch.Long : n.fewest == 0 ? Touch.Faint : n.pluck.y < 0.012f ? Touch.Light : Touch.Taps,
         n.lifts ? Take.Lifts : n.takes < 0.03f ? Take.Slow : n.takes > 0.8f ? Take.Gone : Take.Under);

    public static string Words((Touch touch, Take take) how) => how.touch switch
    {
        Touch.None => "건드리는 기색도 없이", Touch.Faint => "건드리는 듯 마는 듯하더니", Touch.Light => "살짝 건드리더니", Touch.Shiver => "잘게 파르르 떨다가", Touch.Long => "오래 톡톡 건드리다가", _ => "톡톡 흔들리더니",
    } + " " + how.take switch { Take.Lifts => "솟아 옆으로 기울었다", Take.Slow => "천천히 가라앉았다", Take.Gone => "단번에 사라졌다", _ => "쑥 잠겼다" };

    /// Caught on the float for certain: not on the lead, and not in a save from before that was written down.
    static bool Floated(Catch c) => c.by != null && (c.by == "float" || c.by.StartsWith("bait:")) && Species.Of(c.kind) != null;

    /// One line for each way the float has told of a fish that was landed, with the kinds that tell so, in the order they were met.
    public static List<((Touch touch, Take take) how, List<string> kinds)> Told(List<Catch> all) =>
        all.Where(Floated).Select(c => c.kind).Distinct().GroupBy(k => Of(Species.Of(k).nature)).Select(g => (g.Key, g.ToList())).ToList();

    // ---- the bands

    public const int Most = 5; // on one float

    [Serializable] public class Band { public string kind; public double hours, made; } // the fish, when it was caught, and when the band was painted
    /// In the order they were painted, five to a float: the last float is the one on the line.
    public static readonly List<Band> All = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => All.Clear();
    public static void Restore(List<Band> kept) { All.Clear(); if (kept != null) All.AddRange(kept.Where(b => b != null && Species.Of(b.kind) != null && b.hours is >= 0 and < 1e9 && b.made is >= 0 and < 1e9)); }

    static int Day(double hours) => (int)(hours / 24);
    public static int Floats => (All.Count + Most - 1) / Most;
    public static List<Band> On(int n) => All.Skip(n * Most).Take(Most).ToList();
    /// Those on the line's float.
    public static List<Band> Now => Floats == 0 ? new() : On(Floats - 1);
    /// The next one goes on a new float.
    public static bool Full => All.Count > 0 && All.Count % Most == 0;

    /// The biggest float fish of the last day, of which there is no band yet; null when there is none, or one was painted today.
    public static Band Fresh(List<Catch> all, double clock)
    {
        if (All.Exists(b => Day(b.made) == Day(clock))) return null;
        var some = all.Where(c => Floated(c) && c.hours <= clock && clock - c.hours < 24 && !All.Exists(b => Day(b.hours) == Day(c.hours))).ToList();
        if (some.Count == 0) return null;
        var fish = some.OrderByDescending(c => c.kg).First();
        return new() { kind = fish.kind, hours = fish.hours };
    }
    public static void Paint(Band band, double clock) { band.made = clock; All.Add(band); }

    /// Resin for a float that rose, charcoal for one that went under.
    public static bool Brown(Band b) => Of(Species.Of(b.kind).nature).take == Take.Lifts;
    public static string Line(Band b) => $"{Day(b.hours) + 1}일째 {b.kind}, {Words(Of(Species.Of(b.kind).nature))}.";
    /// The days of a float laid by.
    public static string Days(int n) { var on = On(n); return $"{Day(on[0].hours) + 1}~{Day(on[^1].hours) + 1}일째"; }
}
