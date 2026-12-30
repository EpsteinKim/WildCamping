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
        public string Corner(double clock) => $"{(part == null || part == Diary.PartOf(clock) ? "" : part + "에 ")}{At(place)} {(back == null ? Tail : back[Rig.Length..].TrimStart())}";
        public string Rig => back == null || back.IndexOf(Hunt ? Sought : "놓친", StringComparison.Ordinal) is not (> 0 and var at) ? "" : back[..at].TrimEnd();
        const string Sought = " 그 ";
        /// After one that was only seen: wherever it is met.
        public bool Hunt => kind != null && back?.Contains(Sought) == true;
        string Tail => $"{(way == null ? "" : Beats.With(way) + " ")}{kind ?? ""}{(kind == null ? "" : " ")}한 마리";
        public bool Fits(Catch c) { var (p, k, w, h) = (place, kind, way, part); return Hunt ? c.kind == k : Beats.Of(c) == p && back != null && k != null ? c.kind == k : Beats.Of(c) == p && (h == null || Diary.PartOf(c.hours) == h) && (k == null || c.kind == k) && (w == null || Beats.Way(c.by) == w); }
    }

    public static string At(string place) => place == Beats.Drop ? "배를 타고 깊은 물에서" : place + "에서";

    /// The one to speak of at this hour among those still open: first what is had only now, then what is had at any hour, then what the day still brings.
    public static Wish? Next(List<(Wish wish, bool done)> some, double clock)
    {
        Wish? best = null;
        int least = int.MaxValue, now = Order(Diary.PartOf(clock));
        foreach (var (w, done) in some)
        {
            if (done) continue;
            int rank = w.part == null ? 1 : Order(w.part) is var at && at == now ? w.Hunt ? -1 : 0 : at > now ? 2 : 3;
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
        if (open.Count == 0 || Of(Day(clock), all).Exists(w => w.wish.Hunt && !w.done)) return false;
        foreach (var one in open)
            if ((boat || one.Wish.place != Beats.Isle) && Able(one.Wish, clock))
            {
                Diary.Seen.RemoveAll(s => Is(s) && Day(s.hours) == Day(clock) && Wish.Of(s.what) is { kind: null, back: not null }); // to look out for one has come true
                Diary.Saw(one.Wish.Key, clock);
                return true;
            }
        return false;
    }

    /// Whether it can be had before the day is out: an ordinary fish of the place, in its hours, that takes what hangs on such a line.
    public static bool Able(Wish w, double clock, float until = 24)
    {
        var r = Array.Find(Beats.All, b => b.name == w.place);
        if (w.way != null && Array.IndexOf(r.ways, w.way) < 0) return false;
        var by = w.way switch { "fly" or "nymph" => Offer.Fly, "lure" => Offer.Lure, _ => Offer.Worm };
        for (float hour = (float)(clock % 24) + 0.5f; hour < until; hour += 0.5f)
            foreach (var who in w.part != null && Diary.PartOf(hour) != w.part ? Array.Empty<Species>() : Species.All)
                if ((w.Hunt || !who.single && !who.spared) && (w.kind == null || who.name == w.kind) && (w.way == null || w.back != null || who.Taste(by) >= 0.5f) && Beats.Lives(who, r, hour, Spate.At(Day(clock) * 24 + hour), w.way is null or "ledger")) return true;
        return false;
    }

    /// Only to be had once it is dark.
    public static bool Late(Wish w, double clock) => !Able(w, clock, 21);

    static List<Wish> Pick(List<Catch> all, double clock, bool boat)
    {
        int day = Day(clock);
        var dice = new Random(day * 7919 + 17);
        var before = Diary.Seen.Where(s => Is(s) && Day(s.hours) >= day - 1).Select(s => Wish.Of(s.what)).ToList();
        var chosen = new List<Wish>();
        // The first that can be done, at a place not yet chosen today; none of yesterday's, and one at most for the night.
        void First(IEnumerable<Wish> some)
        {
            var able = some.Where(w => !chosen.Exists(c => c.place == w.place) && (w.Hunt || !before.Exists(b => b.Key == w.Key)) && (boat || w.place is not (Beats.Drop or Beats.Isle)) && Able(w, clock) && !(Late(w, clock) && chosen.Exists(c => Late(c, clock)))).ToList();
            if (able.Count > 0) chosen.Add(able[0]);
        }
        IEnumerable<T> Mixed<T>(IEnumerable<T> some) => some.ToList().OrderBy(_ => dice.Next()).ToList();

        // One that got away, where and when it was hooked: the day waits for the weather that brings its kind.
        First(Returns.Open(all, clock).Select(a => a.Wish));

        // One that has shown itself, day after day until it is met; while none is known, where and when the next may be seen.
        var hunted = Quarry.Open(all, clock);
        First(hunted.Where(h => !chosen.Exists(c => c.kind == h.Kind)).Select(h => h.Wish));
        if (hunted.Count == 0) First(Quarry.Leads(all, day));

        // What only this day's weather brings, before the easy one while there is something to go after anyway.
        var today = new List<Wish>();
        bool Rain(double from, double to) { for (double t = from; t < to; t += 0.5) if (Weather.At(t).Wet > 0.5f) return true; return false; }
        if (Spate.At(day * 24 + 21.5) > 0.3f) today.Add(new(Beats.Bend, null, "ledger", "밤"));
        if (Rain(clock, clock + 6)) today.Add(new(Beats.Mouth, null, null));
        if (hunted.Count > 0) First(today);

        // Easy: any fish at a place that has given some, or from the bank by the camp.
        var known = Beats.All.Select(b => b.name).Where(n => n is Beats.Shore or Beats.Bend || all.Exists(c => Beats.Of(c) == n)).ToList();
        First(Mixed(known).Select(n => new Wish(n, null, null)));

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
