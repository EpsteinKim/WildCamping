using System;
using System.Collections.Generic;
using System.Linq;

/// The two old fish with lies of their own (OldTrout), as the angler knows them: once one was seen it is a wish now and then, each time with the step that the last try has taught.
/// All is read off the diary and the catches; when they feed and what frightens them stands in Wise and OldTrout and is not touched.
public static class Elders
{
    const string Try = "tried ";
    /// What a try has taught, besides Returns.How: one waded near or threw on its head; it was tried in the bright hours.
    public const string Near = "scared", Hour = "hour";
    const int Every = 3; // days from one wish for it to the next

    // `place` as OldTrout has it in the scene (PolishPlay "old" compares them).
    static readonly (string kind, string place, string way, bool brook)[] all = { ("무지개송어", "쓰러진 전나무 끝", "lure", false), ("산천어", "폭포 턱 밑", "fly", true) };

    public static IEnumerable<string> Kinds => all.Select(o => o.kind);
    public static bool Is(string kind) => Array.Exists(all, o => o.kind == kind);
    public static string Place(string kind) => Array.Find(all, o => o.kind == kind).place;
    static string Tail(string kind) => $"큰 {kind} 노리기";
    internal static bool Named(string kind, string back) => kind != null && back?.Contains(Tail(kind), StringComparison.Ordinal) == true; // the step stands after it
    const string Gentle = "살며시 내려놓는다", Far = "열 걸음 떨어져 던진다";
    /// The step of a wish when a loss has taught it, else null: it stays before the eyes while one casts.
    public static string Care(string step) => step is Gentle or Far ? null : step;

    static List<double> Times(string what) => Diary.Seen.Where(s => s.what == what).Select(s => s.hours).ToList();
    /// The catch that a strike of it came to, or none: it got away.
    static Catch? Landed(string kind, double on, List<Catch> catches)
    {
        float large = Species.Of(kind).haunts.Max(h => h.large);
        int i = catches.FindIndex(c => c.kind == kind && c.kg > large && c.hours >= on && c.hours < on + 3);
        return i < 0 ? null : catches[i];
    }
    /// This catch is the old one, not a big one of its kind.
    public static bool Caught(Catch c, string kind) => c.kind == kind && Times($"old {kind} on").Exists(on => c.hours >= on && c.hours < on + 3) && c.kg > Species.Of(kind).haunts.Max(h => h.large);

    /// Written down by OldTrout and Returns as it happens.
    public static void Tried(string kind, string what, double clock) => Diary.Saw($"{Try}{kind}|{what}", clock);
    static string Last(string kind, double clock) => Diary.Seen.FindLast(s => s.hours <= clock && s.what.StartsWith($"{Try}{kind}|", StringComparison.Ordinal) && !s.what.EndsWith("|" + Hour)).what?[(Try.Length + kind.Length + 1)..];

    /// The same, by what happened today: nobody is sent there again. From an earlier day it is a wish only when it will be back in its hour.
    public static bool Gone(string kind, double clock) => Down(kind, clock) && Diary.Seen.Exists(s => (int)(s.hours / 24) == (int)(clock / 24) && s.hours <= clock && (s.what == $"old {kind} on" || s.what == $"{Try}{kind}|{Near}"));
    /// What the page writes after the wish when it is over for now, else null.
    public static string Over(string kind, double clock) => !Gone(kind, clock) ? null : Times($"old {kind} on").Exists(t => (int)(t / 24) == (int)(clock / 24)) ? "오늘은 놓쳤다" : "지금은 놀라 숨었다";
    /// It was hooked or frightened and does not feed yet.
    public static bool Down(string kind, double clock) => Diary.Seen.Exists(s => clock >= s.hours && (s.what == $"old {kind} on" && clock < s.hours + Wise.Learnt || s.what == $"{Try}{kind}|{Near}" && clock < s.hours + Wise.Down));

    /// The next hour from `from` on at which it feeds for an hour yet, in the half of the day where it was last seen when that comes within the same day.
    static double Feeds(string kind, double from, bool evening)
    {
        double first = -1;
        for (double t = from; t < from + 48; t += 0.25)
        {
            if (first >= 0 && (int)(t / 24) > (int)(first / 24)) break;
            if (!Rises.Hatch(t) || !Rises.Hatch(t + 1)) continue;
            if (first < 0) first = t;
            if (t % 24 > 12 == evening) return t;
        }
        return first;
    }

    /// From when on it can be tried, or null: never seen, or kept.
    static double? Back(string kind, List<Catch> catches, double clock)
    {
        var seen = Times("old " + kind).FindAll(t => t <= clock);
        if (seen.Count == 0) return null;
        bool evening = seen[^1] % 24 > 12;
        var on = Times($"old {kind} on").FindAll(t => t <= clock);
        if (on.Count == 0) return Feeds(kind, ((int)(seen[0] / 24) + 1) * 24, evening);
        if (Landed(kind, on[^1], catches) is not { } c) return Feeds(kind, on[^1] + Wise.Learnt, evening);
        return c.released ? Feeds(kind, c.hours + Wise.Back * 24, evening) : null;
    }

    /// The one whose turn this day is, with the step to take now; null on most days.
    public static Wishes.Wish? Today(List<Catch> catches, double clock)
    {
        int day = (int)(clock / 24);
        var due = new List<Wishes.Wish>();
        foreach (var (kind, place, way, brook) in all)
        {
            if (Back(kind, catches, clock) is not { } back || day < (int)(back / 24) || (day - (int)(back / 24)) % Every != 0) continue;
            double t = Feeds(kind, Math.Max(clock, back), Times("old " + kind).Last(s => s <= clock) % 24 > 12);
            // Risen water at noon, once the bright hours have been tried in vain and the notebook says so.
            bool risen = brook && clock % 24 < 13 && Spate.At(day * 24 + 13) >= Wise.Spate && Diary.Seen.Exists(s => s.what == $"{Try}{kind}|{Hour}");
            if (!risen && (int)(t / 24) != day) continue;
            string step = Last(kind, clock) switch { Near => Far, "Near" => "발밑에서 서두르지 않는다", "Broke" => "달아나면 손을 뗀다", "Rocks" => "걸자마자 세게 감는다", "Threw" => "줄을 늦추지 않는다", _ => Gentle };
            due.Add(new(place, kind, way, risen ? "낮" : t % 24 < 12 ? "새벽" : "저녁", $"{Beats.With(way)} {Tail(kind)}. {step}"));
        }
        return due.Count == 0 ? null : due[day / Every % due.Count];
    }

    /// For the notebook, after it was hooked: when it may be tried again and what to do otherwise. Null when there is nothing to say.
    public static string After(string kind, List<Catch> catches, double clock)
    {
        var on = Times($"old {kind} on").FindAll(t => t <= clock);
        if (on.Count == 0 || Back(kind, catches, clock) is not { } back) return null;
        if (Landed(kind, on[^1], catches) is { } c) return clock < back ? $"{(int)(c.hours / 24) + 1}일째에 놓아주었다. 한 달쯤 지나면 제자리로 돌아올 것이다." : "놓아준 지 한 달이 지났다. 제자리로 돌아왔을 것이다.";
        string how = Enum.TryParse(Last(kind, clock), out Returns.How why) ? " " + Returns.Otherwise(why) : "";
        return (clock < back ? $"한 번 혼난 놈은 이틀은 나오지 않는다. {(int)(back / 24) + 1}일째 {(back % 24 < 12 ? "새벽" : "저녁")}에 다시 갈 것." : "놓친 지 이틀이 지났다. 해 뜰 녘과 해 질 녘에 다시 갈 것.") + how;
    }
}
