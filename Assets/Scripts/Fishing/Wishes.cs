using System;
using System.Collections.Generic;
using System.Linq;

/// Two or three things the traveller would like to do that day, chosen once each morning: an easy one, one with a way of fishing long not used, and one that the weather or a
/// fish not met yet brings. They stand among what the diary has seen, so nothing else is kept; what came of them is read off the day's catches. One left undone is never spoken of again.
public static class Wishes
{
    const string Mark = "wish ";
    public const float Morning = 4;

    /// `place` is one of Beats.All, `kind` a fish and `way` one of Beats.Way, `part` of the day one of Diary.PartNames; null for any.
        /// `back`: what is said instead of way and kind when it is to go back for one that got away (Returns), after one that was only seen (Quarry), or to look out for such a one (then without a kind).
    public readonly struct Wish
    {
        public readonly string place, kind, way, part, back;
        public Wish(string place, string kind, string way, string part = null, string back = null) => (this.place, this.kind, this.way, this.part, this.back) = (place, kind == "" ? null : kind, way == "" ? null : way, part == "" ? null : part, back == "" ? null : back);
        internal string Key => $"{Mark}{place}|{kind}|{way}|{part}" + (back == null ? "" : "|" + back);
        internal static Wish Of(string key) { var p = (key[Mark.Length..] + "||||").Split('|'); return new(p[0], p[1], p[2], p[3], p[4]); }

        public string Words => $"{(part == null ? "" : part + "에 ")}{At(place)} {back ?? Tail}";
        /// For the corner of the screen, which is narrow: in its own hour the part of the day need not be said, and what to go back with (Rig) stands in the line under it.
        public string Corner(double clock) => $"{(part == null || part == Diary.PartOf(clock) ? "" : part + "에 ")}{At(place)} {(back == null ? Tail : back[Rig.Length..^(Step is { } step ? step.Length + 2 : 0)].TrimStart())}";
        public string Rig => back == null || back.IndexOf(Hunt || Old ? "로 " : "놓친", StringComparison.Ordinal) is not (> 0 and var at) ? "" : back[..(Hunt || Old ? at + 1 : at)].TrimEnd();
        /// After one that was only seen: wherever it is met.
        public bool Hunt => kind != null && back?.EndsWith("노리기") == true && !Old;
        /// What the trader asked for (Favours).
        public bool Asked => back?.StartsWith(Favours.Sought) == true;
        /// After one of the two old fish (Elders), at its own lie.
        public bool Old => Elders.Named(kind, back);
        /// Of such a one, what the last try has taught: the sentence after the plan. Null for any other.
        public string Step => Old && back.IndexOf(". ", StringComparison.Ordinal) is > 0 and var at ? back[(at + 2)..] : null;
        /// The words without it.
        public string Plan => Step is { } step ? Words[..^(step.Length + 2)] : Words;
        /// One heavier than so much: the words begin with it, for nothing else is kept. 0 for any.
        public float Over => back != null && back.IndexOf(Heavier, StringComparison.Ordinal) is > 0 and var at && float.TryParse(back[..at], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float kg) ? kg : 0;
        string Tail => $"{(way == null ? "" : Beats.With(way) + " ")}{kind ?? ""}{(kind == null ? "" : " ")}한 마리";
        public bool Fits(Catch c) { var (p, k, w, h) = (place, kind, way, part); if (back == Noon.Plan) return Noon.Is(c); if (Old) return Elders.Caught(c, k); return Hunt ? c.kind == k : Beats.Of(c) == p && back != null && k != null ? c.kind == k && c.kg > Over : Beats.Of(c) == p && (h == null || Diary.PartOf(c.hours) == h) && (k == null || c.kind == k) && (w == null || Beats.Way(c.by) == w); }
    }

    public static string At(string place) => place == Beats.Drop ? "배를 타고 깊은 물에서" : place + "에서";

    /// The one to speak of at this hour among those still open: first what is had only now, then what is had at any hour, then what the day still brings.
    public static Wish? Next(List<(Wish wish, bool done)> some, double clock)
    {
        Wish? best = null;
        int least = int.MaxValue, now = Order(Diary.PartOf(clock));
        // The day's named one is over: then one that is still to come goes before just any fish.
        bool over = some.Exists(s => (s.wish.kind ?? s.wish.back) != null && Order(s.wish.part) is >= 0 and var at && at < now);
        foreach (var (w, done) in some)
        {
            if (done || w.Old && Elders.Gone(w.kind, clock)) continue;
            int rank = w.part == null ? over && w.kind == null && w.back == null ? 6 : 1 : Order(w.part) is var at && at == now ? w.Hunt || w.Old ? -1 : 0 : at > now ? 1 + at - now : 9;
            if (rank < least) (best, least) = (w, rank);
        }
        return best;
    }
    static int Order(string part) => part switch { "새벽" => 0, "아침" => 1, "낮" => 2, "저녁" => 3, "밤" => 4, _ => -1 };

    static int Day(double clock) => (int)(clock / 24);
    static bool Is(Diary.Sighting s) => s.what.StartsWith(Mark, StringComparison.Ordinal);

    /// Those of a day, each with whether it came true: by a fish landed that day after it was wished for.
    public static List<(Wish wish, bool done)> Of(int day, List<Catch> all) =>
        Diary.Seen.Where(s => Is(s) && Day(s.hours) == day).Select(s => (w: Wish.Of(s.what), s.hours)).Select(s => (s.w, all.Exists(c => Day(c.hours) == day && c.hours >= s.hours && s.w.Fits(c)))).ToList();

    /// Chooses the day's, once, after the first fish and not before the morning. True when it has just been done. `boat`: there is one to row.
    public static bool Choose(List<Catch> all, double clock, bool boat = true)
    {
        if (all.Count == 0 || clock % 24 < Morning) return false;
        int day = Day(clock);
        for (int i = Diary.Seen.Count - 1; i >= 0 && Day(Diary.Seen[i].hours) == day; i--) if (Is(Diary.Seen[i])) return Add(all, clock, boat);
        var some = Pick(all, clock, boat);
        // What came to nothing days ago makes room for what was seen: the diary keeps only so much.
        Diary.Seen.RemoveAll(s => Is(s) && Day(s.hours) < day - 3 && !all.Exists(c => Day(c.hours) == Day(s.hours) && c.hours >= s.hours && Wish.Of(s.what).Fits(c)));
        foreach (var w in some) Diary.Saw(w.Key, clock);
        return some.Count > 0;
    }

    /// One that shows itself later in the day is gone after the same day, if its hour is still to come and no other is.
    static bool Add(List<Catch> all, double clock, bool boat)
    {
        var open = Quarry.Open(all, clock);
        if (open.Count == 0 || Of(Day(clock), all).Exists(w => !w.done && (w.wish.Hunt || w.wish.Old && !Elders.Gone(w.wish.kind, clock) && Order(w.wish.part) >= Order(Diary.PartOf(clock))))) return false; // never two at once
        foreach (var one in open)
            if ((boat || one.Wish.place != Beats.Isle) && Able(one.Wish, clock))
            {
                Diary.Seen.RemoveAll(s => Is(s) && Day(s.hours) == Day(clock) && Wish.Of(s.what) is { kind: null, back: not null and not Noon.Plan and not DayCloth.Plan } w && !w.Asked); // to look out for one has come true
                Diary.Saw(one.Wish.Key, clock);
                return true;
            }
        return false;
    }

    /// The trader asks for something else, or has been given it: that wish of the day goes, unless it has come true.
    public static void Drop(double clock, List<Catch> all) => Diary.Seen.RemoveAll(s => Is(s) && Day(s.hours) == Day(clock) && Wish.Of(s.what) is { Asked: true } w && !all.Exists(c => Day(c.hours) == Day(clock) && c.hours >= s.hours && w.Fits(c)));

    /// Whether it can be had before the day is out: an ordinary fish of the place, in its hours, that takes what hangs on such a line.
    public static bool Able(Wish w, double clock, float until = 24)
    {
        var r = Array.Find(Beats.All, b => b.name == w.place);
        if (r.ways == null) return false; // no reach of that name: nothing to be had, rather than a morning that never comes
        if (w.way != null && Array.IndexOf(r.ways, w.way) < 0) return false;
        var by = w.way switch { "fly" or "nymph" => Offer.Fly, "lure" => Offer.Lure, _ => Offer.Worm };
        for (float hour = (float)(clock % 24) + 0.5f; hour < until; hour += 0.5f)
            foreach (var who in w.part != null && Diary.PartOf(hour) != w.part ? Array.Empty<Species>() : Species.All)
                if ((w.Hunt || w.Asked && w.kind != null || !who.single && !who.spared) && (w.kind == null || who.name == w.kind) && (w.way == null || w.back != null || who.Taste(by) >= 0.5f) && Beats.Lives(who, r, hour, Spate.At(Day(clock) * 24 + hour), w.way is null or "ledger")) return true;
        return false;
    }

    /// Only to be had once it is dark.
    public static bool Late(Wish w, double clock) => !w.Old && !Able(w, clock, 21); // an old fish stands at a place of its own, none of Beats.All, and rises at dawn, noon or dusk

    const string Heavier = " kg 넘는 ";
    /// When there is none to look for: one day a larger one of a kind one knows, where and when such come, the next a kind in a way it was never caught in.
    static IEnumerable<Wish> Further(List<Catch> all, int day, Func<IEnumerable<Wish>, IEnumerable<Wish>> mixed)
    {
        var known = all.GroupBy(c => c.kind).Where(g => Species.Of(g.Key) is { single: false, spared: false }).ToList();
        IEnumerable<Wish> larger = known.SelectMany(g =>
        {
            var (who, best) = (Species.Of(g.Key), g.Max(c => c.kg));
            float over = (float)Math.Ceiling(best * 11) / 10; // a tenth more than the best, in the tenths the notebook writes; within what comes there now and then
            return Beats.All.SelectMany(b => Hours.Where(h => over < 0.8f * Beats.Largest(who, b.name, h.hour) && best >= 0.2f)
                .Select(h => new Wish(b.name, g.Key, null, h.part, FormattableString.Invariant($"{over:0.0}{Heavier}") + $"{g.Key} 낚기")));
        });
        IEnumerable<Wish> other = known.SelectMany(g => Beats.All.SelectMany(b => b.ways.Where(way => !g.Any(c => Beats.Way(c.by) == way)).Select(way => new Wish(b.name, g.Key, way))));
        return day % 2 == 0 ? mixed(larger).Concat(mixed(other)) : mixed(other).Concat(mixed(larger));
    }
    static readonly (string part, float hour)[] Hours = { ("새벽", 5.5f), ("아침", 8.5f), ("낮", 13), ("저녁", 18), ("밤", 22) };

    static List<Wish> Pick(List<Catch> all, double clock, bool boat)
    {
        int day = Day(clock);
        var dice = new Random(day * 7919 + 17);
        var before = Diary.Seen.Where(s => Is(s) && Day(s.hours) >= day - 1).Select(s => Wish.Of(s.what)).ToList();
        var chosen = new List<Wish>();
        // The first that can be done, at a place not yet chosen today; none of yesterday's, and one at most for the night.
        void First(IEnumerable<Wish> some)
        {
            var able = some.Where(w => !chosen.Exists(c => c.place == w.place) && (w.Hunt || w.back == DayCloth.Plan || w.Asked || !before.Exists(b => b.Key == w.Key)) && (boat || w.place is not (Beats.Drop or Beats.Isle)) && Able(w, clock) && !(Late(w, clock) && chosen.Exists(c => Late(c, clock)))).ToList();
            if (able.Count > 0) chosen.Add(able[0]);
        }
        IEnumerable<T> Mixed<T>(IEnumerable<T> some) => some.ToList().OrderBy(_ => dice.Next()).ToList();

        // On the day of an old fish that is the one, and the first to be named in the morning.
        if (Elders.Today(all, clock) is { } old) chosen.Add(old);

        // What the trader has asked for, until such a fish is caught.
        First(Favours.Wish(all, clock));

        // One that got away, where and when it was hooked: the day waits for the weather that brings its kind.
        First(Returns.Open(all, clock).Select(a => a.Wish));

        // One that has shown itself, day after day until it is met; while none is known, where and when the next may be seen.
        var hunted = Quarry.Open(all, clock);
        if (!chosen.Exists(c => c.Old)) First(hunted.Where(h => !chosen.Exists(c => c.kind == h.Kind)).Select(h => h.Wish));
        if (!chosen.Exists(c => c.Hunt || c.Old)) First(Quarry.Leads(all, day).Concat(Further(all, day, Mixed))); // yesterday's lead is left out: with one or none to look for the day still names a fish

        // What the cloth begun still wants of its water: every day until it is full.
        if (DayCloth.Open is { } cloth) First(DayCloth.Empty(cloth).Select(p => new Wish(cloth.reach, null, null, p, DayCloth.Plan)));

        // A clear noon at the brook: at the first chance until it has come true once, then every third day.
        if (Noon.Fine(day) && (day % 3 == 0 || !all.Exists(Noon.Is))) First(new[] { new Wish(Beats.Bend, null, null, "낮", Noon.Plan) });

        // What only this day's weather brings, before the easy one while there is something to go after anyway.
        var today = new List<Wish>();
        bool Rain(double from, double to) { for (double t = from; t < to; t += 0.5) if (Weather.At(t).Wet > 0.5f) return true; return false; }
        if (Spate.At(day * 24 + 21.5) > 0.3f) today.Add(new(Beats.Bend, null, "ledger", "밤"));
        if (Rain(clock, clock + 6)) today.Add(new(Beats.Mouth, null, null));
        if (hunted.Count > 0 && chosen.Count < 4) First(today);

        // Easy: any fish at a place that has given some, or from the bank by the camp.
        var known = Beats.All.Select(b => b.name).Where(n => n is Beats.Shore or Beats.Bend || all.Exists(c => Beats.Of(c) == n)).ToList();
        if (chosen.Count < 3) First(Mixed(known).Select(n => new Wish(n, null, null)));

        // The way of fishing not used for the longest, never used first.
        double Last(string way) => all.Where(c => Beats.Way(c.by) == way).Select(c => c.hours).DefaultIfEmpty(-1).Max();
        if (chosen.Count < 3) First(Mixed(Beats.All.SelectMany(b => b.ways.Select(way => new Wish(b.name, null, way)))).OrderBy(w => Last(w.way)));

        // What the day itself brings; on two days of three also without that, a place never fished or a fish known to live there.
        if (chosen.Count < 3 && (today.Count > 0 || dice.Next(3) > 0))
        {
            today.AddRange(Mixed(Beats.All.Where(b => !all.Exists(c => Beats.Of(c) == b.name)).Select(b => new Wish(b.name, null, null))));
            // Where and when one's own best came.
            today.AddRange(Diary.Best(all).Take(2).Select(b => new Wish(b.reach, b.kind, null, b.part)));
            // A fish one knows, where or when one has not met it.
            today.AddRange(Mixed(Beats.All.SelectMany(b => all.Select(c => c.kind).Distinct().SelectMany(k => Diary.PartNames.Where(p => p != "한밤").Select(p => new Wish(b.name, k, null, p))))).OrderBy(w => all.Exists(w.Fits)));
            First(today);
        }
        return chosen;
    }
}
