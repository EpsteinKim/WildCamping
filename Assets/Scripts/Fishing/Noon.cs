using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// Noon at the brook: the sun stands high over clear water, and one looks for a fish first and throws to it afterwards. The guide knows the pool (Lie), Holding puts the fish there and tells how it goes;
/// what was seen and what came of it stands in the diary. When a fish takes is not touched.
public static class Noon
{
    public const string Plan = "그림자를 먼저 보고 한 마리";
    public const float From = 11, Until = 15.5f;
    /// The smallest whose shadow is made out from the bank, eight metres off: some 25 cm long.
    public const float Least = 0.2f;
    const string Sight = "sight ", Shy = "shy ";

    /// The pool is looked over by the guide: where the fish stands, in the water's middle, and which way it faces. Null until then.
    public static Vector3? Lie;
    public static Vector3 Face;
    /// The fish of the day: there now; the player has had it before the eyes; it has bolted and is not back yet.
    public static bool Here, Spotted, Fled;

    /// How shy the fish of the day is, as Holding frightens it; until it is there, the shyest there is.
    public static float Timid = 1;
    /// The guide shows where to throw to it, and one stands there: its own mark makes way.
    public static bool Marked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { Lie = null; Here = Spotted = Fled = Marked = false; Timid = 1; }

    /// Sun on clear water. Under cloud or rain nothing is to be seen from the bank.
    public static bool Open(double clock) => clock % 24 is >= From and < Until && Weather.At(clock) is { Rain: < 0.1f, Cloud: < 0.5f } && Spate.At(clock) < 0.25f;
    /// A day whose noon is worth a plan.
    public static bool Fine(int day) => Open(day * 24 + 11.5) && Open(day * 24 + 13) && Open(day * 24 + 14.5);

    /// The fish of a day, off the table of the place and the hour as every other: the first of them that is large enough to be made out.
    public static Species Pick(int day, Spot spot, out float kg, out float strength)
    {
        var dice = new System.Random(unchecked(day * 73856093 ^ 19349663));
        for (int i = 0; i < 40; i++)
            if (Species.Choose(spot, () => (float)dice.NextDouble(), _ => true, out kg, out strength) is { shoals: false } who && who.model != "minnow" && kg >= Least) return who;
        kg = strength = 0;
        return null;
    }

    static int Day(double clock) => (int)(clock / 24);

    public static void Saw(string kind, float metres, float kg, double clock) => Diary.Saw(FormattableString.Invariant($"{Sight}{kind}|{metres * 100:0}|{kg:0.000}"), clock);
    public static void Scared(Fear why, double clock) { if (why != Fear.None) Diary.Saw(Shy + why, clock); }

    static (string kind, float cm, float kg) Of(Diary.Sighting s)
    {
        var p = (s.what[Sight.Length..] + "||").Split('|');
        float N(string n) => float.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0;
        return (p[0], N(p[1]), N(p[2]));
    }

    static bool Same(Diary.Sighting s, Catch c) => s.what.StartsWith(Sight, StringComparison.Ordinal) && Day(s.hours) == Day(c.hours) && s.hours <= c.hours && Of(s) is var f && f.kind == c.kind && Math.Abs(f.kg - c.kg) < 0.001f;
    /// That very fish, seen first and landed afterwards.
    public static bool Is(Catch c) => Diary.Seen.Exists(s => Same(s, c));
    public static bool Done(int day, List<Catch> all) => all.Exists(c => Day(c.hours) == day && Is(c));

    /// Through water and beside its shadow a fish looks longer than it is: the next five centimetres above a seventh more.
    public static int Looks(float cm) => (int)Math.Ceiling(cm * 1.15f / 5) * 5;

    /// For the day's note: the pool, the hour, the fish as seen and as landed, or what drove it off.
    public static string Told(int day, List<Catch> all)
    {
        var seen = Diary.Seen.Where(s => Day(s.hours) == day && s.what.StartsWith(Sight, StringComparison.Ordinal)).ToList();
        if (seen.Count == 0) return null;
        int at = seen.FindIndex(s => all.Exists(c => Same(s, c)));
        var (kind, cm, _) = Of(seen[Math.Max(at, 0)]);
        string where = $"한낮 {Beats.Bend} 바닥에서 그림자를 보았다. {Looks(cm)}cm는 되어 보였다.";
        if (at >= 0) return $"{where} 낚아서 재어 보니 {cm:0}cm {kind}였다.";
        var last = Diary.Seen.FindLast(s => Day(s.hours) == day && s.what.StartsWith(Shy, StringComparison.Ordinal));
        return last.what != null && Enum.TryParse(last.what[Shy.Length..], out Fear why) && Fright.Note(why) is { } note ? $"{where} {note}" : where;
    }
}
