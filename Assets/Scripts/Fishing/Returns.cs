using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// The good ordinary fish that got away, and the plan to go back for them: where, at which part of the day, with what on the line. Kept among what the diary has seen (Diary.Seen), closed by the
/// next one of its kind landed there. It only tells what the angler knows; when and how often fish bite is not touched. The old fish with lies of their own (OldTrout) have their own lines.
public static class Returns
{
    const string Mark = "away ";
    const int Days = 10, Most = 2; // for so long it is worth going back; so many stand in the notebook

    public enum How { Near, Broke, Threw, Rocks }

    public readonly struct Away
    {
        public readonly string kind, reach, way, bait;
        public readonly float kg;
        public readonly How how;
        public readonly bool known; // met before, or seen when it went
        public readonly double hours;
        Away(string[] p, float kg, int how, double hours) => (kind, reach, way, bait, this.kg, this.how, known, this.hours) = (p[0], p[1], p[2], p[3], kg, (How)how, p[6] == "1", hours);

        /// Null for a line that cannot be read, or of a kind or a place there is none of now: the notebook opens without it.
        internal static Away? Read(Diary.Sighting s)
        {
            if (s.what?.StartsWith(Mark, StringComparison.Ordinal) != true) return null;
            var p = s.what[Mark.Length..].Split('|');
            return p.Length >= 7 && Species.Of(p[0]) != null && Array.Exists(Beats.All, b => b.name == p[1]) && s.hours is >= 0 and < 1e9
                && float.TryParse(p[4], NumberStyles.Float, CultureInfo.InvariantCulture, out float kg) && kg is > 0 and < 1000
                && int.TryParse(p[5], NumberStyles.None, CultureInfo.InvariantCulture, out int how) ? new Away(p, kg, how, s.hours) : null;
        }

        public string Name => known ? kind : "이름 모를 놈";
        string Rig => $"{(bait == "" ? "" : bait + " ")}{Beats.With(way)}";
        /// Midnight is the end of the night before for one who plans a day.
        string Part => Diary.PartOf(hours) is var part && part == "한밤" ? "밤" : part;
        /// Whether it comes only to risen water.
        bool Risen { get { float hour = (float)(hours % 24); var (who, at) = (Species.Of(kind), Reach); return !Beats.Lives(who, at, hour, 0) && Beats.Lives(who, at, hour); } }
        Beats.Reach Reach { get { string name = reach; return Array.Find(Beats.All, b => b.name == name); } }

        public Wishes.Wish Wish => new(reach, kind, Array.IndexOf(Reach.ways, way) >= 0 ? way : null, Part, $"{Rig} 놓친 {(known ? kind : "놈")} 다시");
        internal string Went => how switch { How.Near => $"{Name}{(known ? "를" : "을")} 발밑까지 끌어왔다가 놓쳤다.", How.Broke => $"{Name}{(known ? "가" : "이")} 줄을 끊고 갔다.", How.Rocks => $"{Name}{(known ? "가" : "이")} 바위틈에 박혔다.", _ => $"{Name}{(known ? "가" : "이")} 바늘을 털고 갔다." };

        /// For the notebook: what happened, when to go again and with what, and what to do otherwise this time.
        public string Line => $"{(int)(hours / 24) + 1}일째 {Diary.Sky(hours)} {Diary.PartOf(hours)}, {Wishes.At(reach)} {Went} {(Risen ? "비에 개울이 불은 밤에" : "같은 때")} {Rig} 다시 갈 것. "
            + Otherwise(how);
    }
    /// What to do otherwise the next time.
    internal static string Otherwise(How how) => how switch { How.Near => "발밑에서 서두르지 말 것.", How.Broke => "달아날 때는 감지 말 것.", How.Rocks => "걸자마자 세게 감을 것.", _ => "줄을 늦추지 말 것." };

    /// A hooked fish is gone. Written down when it was a good one of its kind or one never met; `reach` is null where the notebook has no place for it.
    public static void Lost(string kind, string reach, string way, string bait, float kg, How how, List<Catch> all, double clock)
    {
        if (Diary.Seen.Exists(s => s.what == $"old {kind} on" && clock - s.hours is >= 0 and < 2)) { Elders.Tried(kind, how.ToString(), clock); return; }
        if (reach == null || Species.Of(kind) is not { single: false, spared: false } who || kg < 0.2f) return;
        bool met = all.Exists(c => c.kind == kind);
        if (met && kg < 1 && kg < 0.55f * who.haunts.Max(h => h.large)) return;
        Diary.Saw(string.Join("|", Mark + kind, reach, way, bait, kg.ToString("0.00", CultureInfo.InvariantCulture), (int)how, met || how is How.Near or How.Rocks ? 1 : 0), clock);
    }

    static IEnumerable<Away> All => Diary.Seen.Select(Away.Read).OfType<Away>();
    static bool Ends(Away a, Catch c) => c.kind == a.kind && Beats.Of(c) == a.reach && c.hours > a.hours && c.hours < a.hours + Days * 24;

    /// Those still to go back for, the heaviest first, one of a kind at a place.
    public static List<Away> Open(List<Catch> all, double clock) =>
        All.Where(a => clock >= a.hours && clock < a.hours + Days * 24 && !all.Exists(c => Ends(a, c))).OrderByDescending(a => a.kg).GroupBy(a => (a.kind, a.reach)).Select(g => g.First()).Take(Most).ToList();

    /// Said with a fish just landed, before it stands among `all`, when it is one that was to be met again; else nothing. Never that it is the very same one: nobody could know.
    public static string Met(string kind, string reach, float kg, List<Catch> all, double clock)
    {
        foreach (var a in Open(all, clock))
            if (a.kind == kind && a.reach == reach) return a.known ? kg > 1.15f * a.kg ? ". 놓친 놈보다 크다" : kg < 0.85f * a.kg ? ". 놓친 놈은 더 컸다" : ". 놓친 놈만 하다" : ". 놓친 놈도 이 물고기였나 보다";
        return Quarry.Named(kind, all) is { Length: > 0 } named ? named : DayCloth.Wanted(reach, clock);
    }

    /// For the note of a day: the best that went, and those met again.
    internal static string Gone(int day) => All.Where(a => (int)(a.hours / 24) == day).OrderByDescending(a => a.kg).Select(a => $"{Wishes.At(a.reach)} {a.Went}").FirstOrDefault();
    /// Each with the catch it is about; `told`: that one has been named already, so it is not named again.
    internal static List<(Catch met, string text)> Again(int day, List<Catch> all, List<Catch> told) =>
        All.SelectMany(a => all.Where(c => Ends(a, c)).OrderBy(c => c.hours).Take(1).Where(c => (int)(c.hours / 24) == day).Select(c => (c, a))).GroupBy(p => p.c).Select(g => g.First())
            .Select(p => (p.c, (told.Contains(p.c) ? "" : $"{Wishes.At(p.a.reach)} ") + (p.a.known ? told.Contains(p.c) ? $"놓쳤던 {p.a.kind}를 이렇게 다시 만났다." : $"놓쳤던 {p.a.kind}를 다시 만나 낚았다." : (told.Contains(p.c) ? "" : $"{p.a.kind}를 낚았다. ") + "놓쳤던 놈도 이것이었나 보다."))).ToList();
}
