using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// The first leaf of the notebook, in the traveller's own words: the last days, what they have come to know from what they saw and landed, and what the evening's signs say about tomorrow.
/// It tells only what was seen (Saw), was landed (the catches), or follows from the two; what a day's weather was is read off the clock.
public static class Diary
{
    /// `what` is the key of the hint that goes with the sight, whether or not the hint was still to be said.
    [Serializable] public struct Sighting { public string what; public double hours; public float x, z; /* where, of a glimpse; 0 when it is not known */ }

    public static List<Sighting> Seen { get; private set; } = new();
    const int Kept = 400;
    static readonly string[] Worth = { "omen ", "crucian ", "ground ", "old ", "hatch", "spate", "pressure", "glimpse ", "cast", "lost ", "away ", "idea ", "wish ", "rumour ", "tried ", "supper ", "made ", "sight ", "shy ", "trap ", "smoked ", "print ", "cloth " };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Seen = new();
    public static void Restore(List<Sighting> list) => (Seen = list ?? new()).RemoveAll(s => s.what == null);

    /// Asked every frame while a sight lasts: once a day is written down.
    public static void Saw(string what, double clock, float x = 0, float z = 0)
    {
        if (!Array.Exists(Worth, w => what.StartsWith(w, StringComparison.Ordinal))) return;
        for (int i = Seen.Count - 1; i >= 0 && Day(Seen[i].hours) == Day(clock); i--) if (Seen[i].what == what) return;
        Seen.Add(new Sighting { what = what, hours = clock, x = x, z = z });
        if (Seen.Count > Kept) Seen.RemoveAt(0);
    }

    static int Day(double clock) => (int)(clock / 24);

    // ---- words shared with the pages of the fish

    static readonly (string name, int from, int to)[] Parts = { ("새벽", 4, 8), ("아침", 8, 11), ("낮", 11, 17), ("저녁", 17, 21), ("밤", 21, 24), ("한밤", 0, 4) };
    public static IEnumerable<string> PartNames => Parts.Select(p => p.name);
    public static string PartOf(double hours) => Parts.First(p => hours % 24 >= p.from && hours % 24 < p.to).name;

    internal static int From(string part) => Array.Find(Parts, p => p.name == part).from;

    public static string Many(int n) => n < 5 ? new[] { "", "한", "두", "세", "네" }[n] + " 마리" : $"{n}마리";

    public static string Sky(double hours)
    {
        var sky = Weather.At(hours);
        return sky.Rain > 0.5f ? "비 오는" : sky.Rain > 0.1f ? "이슬비 내리는" : Appetite.After(hours) > 0.3f ? "비 갠" : sky.Cloud > 0.5f ? "흐린" : sky.Wind > 1.6f ? "바람 부는" : sky.High > 0.5f ? "엷게 흐린" : "맑은";
    }

    /// The fly a catch took, or null when it was no dry fly.
    public static Dressing? Fly(string by)
    {
        var way = by?.Split(':');
        if (way == null || way.Length < 2) return null;
        if (way[0] == "fly") return int.TryParse(way[1], out int i) && i >= 0 && i < Hatches.Patterns.Length ? Hatches.Patterns[i] : null;
        return way[0] == "tied" && way.Length > 2 && float.TryParse(way[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float shade) && float.TryParse(way[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float size) ? new Dressing(shade, size) : null;
    }

    // ---- the last days

    /// Up to `most` of the latest days worth a note, the oldest first: today and yesterday whatever they gave, before them only days on which something happened.
    public static List<string> Days(List<Catch> all, double clock, int most) =>
        all.Select(c => Day(c.hours)).Concat(Seen.Select(s => Day(s.hours))).Distinct().Where(d => d <= Day(clock)).OrderByDescending(d => d).Select(d => Of(d, all, clock)).Where(t => t != null).Take(most).Reverse().ToList();

    /// A day begins with what mattered most in it; an ordinary one is a few words. No two first meetings in a row are told in the same shape.
    static string Of(int day, List<Catch> all, double clock)
    {
        var met = all.Where(c => Day(c.hours) == day).OrderBy(c => c.hours).ToList();
        var seen = Seen.Where(s => Day(s.hours) == day).ToList();
        // The sky only when it was worth a word.
        static string When(Catch c) => (Sky(c.hours) is var sky && sky is "맑은" or "흐린" or "엷게 흐린" ? "" : sky + " ") + PartOf(c.hours);
        static string Where(Catch c, string to = "에서") => string.IsNullOrEmpty(c.where) ? "" : c.where + to;
        static string There(Catch c) => string.IsNullOrEmpty(c.where) ? $"{When(c)}이었다." : $"{When(c)}, {Where(c)}.";
        static string Then(Catch c) => $"{When(c)}{(string.IsNullOrEmpty(c.where) ? "에" : $" {Where(c)}")}";
        static string Count(IEnumerable<Catch> some) => string.Join(", ", some.GroupBy(c => c.kind).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key} {Many(g.Count())}"));
        bool First(Catch c) => !all.Exists(o => o.kind == c.kind && o.hours < c.hours);
        bool Biggest(Catch c) => all.Where(o => o.kind == c.kind && o.hours < c.hours).ToList() is { Count: >= 3 } before && before.TrueForAll(o => o.kg * 1.1f < c.kg);

        var best = met.OrderByDescending(c => c.kg).ToList();
        var text = new List<string>();
        var told = new List<Catch>();
        var firsts = best.Where(First).ToList();
        if (firsts.Count > 0)
        {
            // One that had shown itself before goes first: now it has a name.
            bool Shown(Catch c) => Riddle(c.kind) != null && Seen.Exists(s => s.what == "glimpse " + c.kind && s.hours < c.hours);
            var c = firsts.OrderByDescending(Shown).First();
            int before = all.Where(o => Day(o.hours) < day).Select(o => o.kind).Distinct().Count();
            text.Add(Shown(c) ? $"{Riddle(c.kind)}{(c.kind == "빙어" ? "는" : "은")} {c.kind}였다. {There(c)}"
                : (string.IsNullOrEmpty(c.where) ? 0 : before % 4) switch
                {
                    0 => $"{c.kind}를 처음 만났다. {There(c)}",
                    1 => $"{Where(c, "에")} {c.kind}가 산다. {When(c)}에 낚았다.",
                    2 => $"{Then(c)} 처음 보는 물고기를 낚았다. {c.kind}였다.",
                    _ => $"새 물고기, {c.kind}. {There(c)}",
                });
            told.Add(c);
            var also = firsts.Select(o => o.kind).Where(k => k != c.kind).Distinct().Take(2).ToList();
            if (also.Count > 0) text.Add($"{string.Join(", ", also)}도 만났다.");
            told.AddRange(firsts);
        }
        else if (best.FindIndex(Biggest) is var at and >= 0)
        {
            var big = best[at];
            text.Add((string.IsNullOrEmpty(big.where) ? 0 : day % 3) switch
            {
                0 => $"이제껏 가장 큰 {big.kind}를 낚았다. {There(big)}",
                1 => $"{Then(big)} 낚은 {big.kind}가 이제껏 가장 컸다.",
                _ => $"{Where(big)} 큰 {big.kind}가 나왔다. 전에 낚은 어느 놈보다 컸다.",
            });
            told.Add(big);
        }
        var away = seen.Where(s => Old(s, out _, out bool on) && on).Select(s => Sight(s, all)).FirstOrDefault(t => t != null)
            ?? Returns.Gone(day) ?? (seen.Exists(s => s.what == "lost near") ? "큰 놈을 발밑까지 끌어왔다가 놓쳤다." : seen.Exists(s => s.what == "lost broke") ? "큰 놈이 줄을 끊고 갔다." : seen.Exists(s => s.what == "lost threw") ? "큰 놈이 걸렸다가 바늘을 털고 갔다." : null);
        if (away != null) text.Add(away);
        if (text.Count == 0 && met.GroupBy(c => c.where).OrderByDescending(g => g.Count()).FirstOrDefault() is { } run && run.Count() >= 5)
        {
            text.Add($"{Then(run.ElementAt(run.Count() / 2))} 잇달아 물었다. {Count(run)}.");
            told.AddRange(run);
        }
        // What was seen, unless the days before had it too.
        var signs = seen.Where(s => !s.what.EndsWith(" on") && !s.what.StartsWith("omen ") && !seen.Exists(o => o.what == s.what + " on") && !Seen.Exists(o => o.what == s.what && Day(o.hours) < day && Day(o.hours) >= day - 3))
            .OrderBy(s => s.what.StartsWith("glimpse ") ? 0 : 1).Select(s => Sight(s, all)).Where(t => t != null).Distinct().ToList();
        bool late = day >= Day(clock) - 1, plain = text.Count == 0;
        text.AddRange(signs.Take(plain ? 2 : 1));
        var again = Returns.Again(day, all, told);
        var rest = met.Except(told).Except(again.Select(a => a.met)).ToList();
        if (!plain) { if (rest.Count >= 3) text.Add($"그 밖에 {Many(rest.Count)}."); }
        else if (rest.Count > 0 && late) text.Add((rest.TrueForAll(c => c.where == rest[0].where) && rest[0].where is { Length: > 0 } ? $"{Where(rest[0])} " : "") + Count(rest) + ".");
        else if (met.Count == 0 && day < Day(clock) && seen.FindIndex(s => s.what == "cast") is var i and >= 0) text.Insert(0, Weather.At(seen[i].hours).Rain > 0.1f ? "비만 맞고 돌아왔다." : day % 2 == 0 ? "빈손으로 돌아왔다." : "한 마리도 낚지 못했다.");
        if (text.Count == 0 && met.Count == 0) text.AddRange(seen.Where(s => s.what.StartsWith("omen ")).Select(s => Sight(s, all)).Where(t => t != null).Take(1)); // the evening sky, when the day had nothing else
        foreach (var learnt in Openings.On(day, all)) text.Add(learnt + ".");
        if (FlyBook.On(day, all) is { } fly) text.Add(fly);
        if (Noon.Told(day, all) is { } noon) text.Add(noon);
        if (Made(seen) is { } made) text.Add(made);
        text.AddRange(Favours.On(day));
        if (OldFloat.Found && Day(OldFloat.Keep().found) == day) text.Add("먼저 여기서 낚던 이가 잃은 찌를 물에서 건졌다.");
        if (Trapped(seen) is { } trapped) text.Add(trapped);
        if (Off(seen) is { } off) text.Add(off);
        if (Supper(seen) is { } supper) text.Add(supper);
        if (seen.Find(s => s.what.StartsWith("print ")).what is { } print) text.Add($"{print[6..]}{(Closed(print) ? "을" : "를")} 천에 찍어 천막 곁에 걸었다.");
        if (seen.Find(s => s.what.StartsWith("cloth ")).what is { } cloth) text.Add($"{cloth[6..]}의 새벽과 저녁과 밤을 한 천에 다 찍었다.");
        // What one had set out to do and did; of the rest nothing is said.
        var done = Wishes.Of(day, all).Where(w => w.done && w.wish.back != Noon.Plan && (w.wish.back == null || w.wish.kind == null)).Select(w => w.wish.Words).ToList();
        text.AddRange(again.Select(a => a.text));
        if (done.Count > 0) text.Add($"해 보려던 대로 {string.Join(", ", done)}.");
        return text.Count == 0 ? null : $"{day + 1}일째. {string.Join(" ", text)}";
    }

    /// What was made at the fire that day (Gear.Made).
    static string Made(List<Sighting> seen)
    {
        var things = seen.Where(s => s.what.StartsWith("made ")).Select(s => s.what[5..]).ToList();
        var made = things.Select(t => t switch
        {
            "Hoop" => "버들 고리", "Line" => "낚싯줄", "Reel" => "릴", "Lantern" => "등불", "Float" => "찌", "Oar" => "노", "Cloth" => "주머니", "Rest" => "낚싯대 받침", "Seat" => "털 방석", "Crook" => "등불 걸이", "Grip" => "낚싯대 손잡이", "Trap" => "통발", "Loops" => "주머니 고리", "Rack" => "생선 장대", "Hull" => "배 바닥", "Cradle" => "뱃전 걸이", "Bowlamp" => "뱃머리 등불 장대", "Bell" => "방울 걸이", _ => null,
        }).Where(n => n != null).ToList();
        return made.Count == 0 ? null : $"불가에서 {string.Join(", ", made)}{(Closed(made[^1]) ? "을" : "를")} {(things.TrueForAll(t => t is "Rest" or "Seat" or "Crook" or "Cradle" or "Bowlamp" or "Bell" or "Hoop") ? "만들었다" : "손보았다")}.";
    }

    /// The fish taken off the smoker ("smoked " and the kind).
    static string Off(List<Sighting> seen)
    {
        var kinds = seen.Where(s => s.what.StartsWith("smoked ")).Select(s => s.what[7..]).ToList();
        if (kinds.Count == 0) return null;
        string kind = kinds[^1] == "" ? "작은 물고기" : kinds[^1];
        return kinds.Count == 1 ? $"훈연대에서 {kind}{(Closed(kind) ? "을" : "를")} 내렸다." : $"훈연대에서 물고기 {(kinds.Count == 2 ? "두 마리를" : kinds.Count == 3 ? "세 마리를" : "여러 마리를")} 내렸다.";
    }

    /// The willow trap lifted out of the brook ("trap " and how many were in it).
    static string Trapped(List<Sighting> seen)
    {
        var lifted = seen.Where(s => s.what.StartsWith("trap ")).ToList();
        if (lifted.Count == 0) return null;
        int many = lifted.Sum(s => int.TryParse(s.what[5..], out int n) ? n : 0);
        return $"{PartOf(lifted[^1].hours)}에 통발을 걷었더니 " + (many == 0 ? "비어 있었다." : $"피라미 {(many == 1 ? "한" : many == 2 ? "두" : many == 3 ? "세" : many == 4 ? "네" : many == 5 ? "다섯" : many.ToString())} 마리가 들어 있었다.");
    }

    /// What was eaten and drunk while the rod lay waiting.
    static string Supper(List<Sighting> seen)
    {
        var had = seen.Where(s => s.what.StartsWith("supper ")).ToList();
        if (had.Count == 0) return null;
        static string Of(string what, string sort, string word) => what.StartsWith(sort) ? word + " " + (what.Length == sort.Length ? "생선" : what[sort.Length..]) : null;
        var fish = had.Select(s => Of(s.what, "supper dried ", "말린") ?? Of(s.what, "supper smoked ", "훈제")).Where(s => s != null).ToList();
        string drunk = had.Exists(s => s.what == "supper soup") ? "뜨거운 국" : had.Exists(s => s.what == "supper tea") ? "뜨거운 차" : null;
        string eaten = fish.Count == 0 ? null : $"{string.Join(", ", fish.Take(2))}{(Closed(fish[Math.Min(fish.Count, 2) - 1]) ? "을" : "를")}";
        string sip = drunk == null ? null : drunk + (Closed(drunk) ? "을" : "를");
        string part = PartOf(had[^1].hours) is "밤" or "한밤" ? "밤 물가에서" : "물가에서";
        return $"{part} 방울을 기다리며 " + (eaten == null ? $"{sip} 마셨다." : sip == null ? $"{eaten} 뜯어 먹었다." : $"{eaten} 뜯고 {sip} 마셨다.");
    }
    static bool Closed(string word) => word[^1] is >= '가' and <= '힣' && (word[^1] - '가') % 28 != 0;

    static string Sight(Sighting s, List<Catch> all)
    {
        if (Old(s, out string kind, out bool hooked)) return !hooked ? $"{PartOf(s.hours)}에 큰 {kind}가 구르는 것을 보았다." : Lost(s, kind, all) ? $"큰 {kind}를 걸었다가 놓쳤다." : null;
        if (s.what.StartsWith("glimpse ")) return all.Exists(c => c.kind == s.what[8..]) ? null : Unknown(s.what[8..]);
        return s.what switch
        {
            "crucian spawn" => "갈대밭에서 붕어들이 첨벙거렸다.",
            "crucian hungry" => "붕어들이 얕은 곳에서 허기진 듯 먹었다.",
            "omen rain" => "저녁 하늘에 엷은 구름이 번졌다.",
            "omen mist" => "저녁 물 위에 안개가 앉았다.",
            "spate" => "개울이 불어 흐렸다.",
            "hatch" => Hatches.Now(s.hours, 0) switch { Insect.Midge => "깔따구가 떼로 날았다.", Insect.Mayfly => "하루살이가 떼로 날았다.", _ => null },
            _ => s.what.StartsWith("ground ") && Enum.TryParse(s.what[7..], out Feeding.Ground g) ? $"물고기가 {Ground(g)}에 모여 먹었다." : null,
        };
    }

    /// What a kind not met yet has shown of itself. It never says the name.
    internal static string Unknown(string kind) => kind switch
    {
        Species.Catfish => "밤에 얕은 물에서 무언가 묵직하게 꿀럭였다.",
        Species.Silver => "폭포 밑 찬물에 푸른 등이 가만히 서 있었다.",
        "열목어" => "폭포를 거슬러 큰 물고기가 뛰어올랐다.",
        "잉어" => "죽은 나무 사이에서 넓은 등이 물을 밀고 지나갔다.",
        "쏘가리" => "물속 바위 곁에서 잔고기들이 갑자기 흩어졌다.",
        "빙어" => "섬 둘레에서 잔물고기 떼가 은빛으로 번쩍였다.",
        Species.Taimen => "호수 한가운데에서 무언가 큰 것이 물을 쳤다.",
        _ => null,
    };

    /// For under its empty outline: when it last showed itself.
    public static string Glimpse(string kind) => Unknown(kind) is { } sign && Seen.FindLastIndex(s => s.what == "glimpse " + kind) is var i and >= 0 ? $"{Day(Seen[i].hours) + 1}일째 {PartOf(Seen[i].hours)}, {sign}" : null;

    static string Ground(Feeding.Ground g) => g switch { Feeding.Ground.Mouth => "개울 어귀", Feeding.Ground.Downwind => "남쪽 물굽이", Feeding.Ground.Bay => "북쪽 만", _ => "섬 둘레" };

    /// For the map: the kinds landed at a place it names, those met most first; null when none was. The finer spots of the catches belong to the drawing nearest to them.
    public static string At(string place, List<Catch> all)
    {
        var kinds = all.Where(c => (c.where is { } w && w.StartsWith("폭포") ? "폭포" : c.where is "동쪽 물가" or "쓰러진 전나무 끝" ? "야영지" : c.where) == place).GroupBy(c => c.kind).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        return kinds.Count == 0 ? null : string.Join(", ", kinds.Take(3)) + (kinds.Count > 3 ? " 들" : "");
    }

    /// Beside the map, for the waters without a drawing: which kinds came at which hours of the day, and what was seen there last. Only waters that gave something.
    public static List<(string water, List<string> notes)> Undrawn(List<Catch> all)
    {
        var waters = new List<(string, List<string>)>();
        foreach (var (water, signs) in new[] { ("개울", new[] { "ground Mouth", "spate" }), ("먼 물가", new[] { "ground Downwind" }), ("호수 한가운데", new[] { "glimpse " + Species.Taimen }) })
        {
            var notes = new List<string>();
            var hours = all.Where(c => c.where == water).GroupBy(c => PartOf(c.hours)).OrderBy(g => Array.FindIndex(Parts, p => p.name == g.Key))
                .Select(g => $"{g.Key}에 {string.Join(", ", g.GroupBy(c => c.kind).OrderByDescending(k => k.Count()).Take(2).Select(k => k.Key))}").ToList();
            if (hours.Count > 0) notes.Add(string.Join(", ", hours) + ".");
            if (Seen.FindLast(s => signs.Contains(s.what)) is { what: not null } last && Sight(last, all) is { } sight) notes.Add($"{Day(last.hours) + 1}일째 {PartOf(last.hours)}, {sight.Replace(water + "에서 ", "")}");
            if (notes.Count > 0) waters.Add((water, notes));
        }
        return waters;
    }

    // ---- the old fish

    static bool Old(Sighting s, out string kind, out bool hooked)
    {
        (kind, hooked) = (null, s.what.EndsWith(" on"));
        if (!s.what.StartsWith("old ")) return false;
        kind = hooked ? s.what[4..^3] : s.what[4..];
        return true;
    }

    /// Hooked and not landed: none of its kind too big for an ordinary one came to the hand in the next three hours, five minutes of play.
    static bool Lost(Sighting s, string kind, List<Catch> all) => !all.Exists(c => c.kind == kind && c.hours >= s.hours && c.hours < s.hours + 3 && c.kg > Species.Of(kind).haunts.Max(h => h.large));

    /// Where and when the old one of a kind was seen, the last few times.
    public static string Trail(string kind, string place, List<Catch> all)
    {
        string When(Sighting s) => $"{Day(s.hours) + 1}일째 {PartOf(s.hours)}";
        var seen = Seen.Where(s => s.what == "old " + kind).ToList();
        if (seen.Count == 0) return null;
        var lost = Seen.Where(s => s.what == $"old {kind} on" && Lost(s, kind, all)).ToList();
        return $"{place}의 큰 {kind}. {string.Join(", ", seen.Skip(seen.Count - 3).Select(When))}에 보았다." + (lost.Count > 0 ? $" {When(lost[^1])}에 놓쳤다." : "");
    }

    // ---- what has been learnt

    static bool Midge(List<Catch> all) => Matched(all, Insect.Midge);
    static bool Matched(List<Catch> all, Insect on) => all.Count(c => Fly(c.by) is { } fly && Hatches.Now(c.hours, Weather.At(c.hours).Rain) == on && Hatches.Matches(fly, on)) >= 2;
    /// Three or more fish in that hour of the weather, over at least two days of it: once is chance.
    static bool Often(List<Catch> all, Func<double, float> when) => all.Where(c => when(c.hours) > 0.3f).ToList() is var met && met.Count >= 3 && met.Select(c => Day(c.hours)).Distinct().Count() >= 2;
    static bool Gathered(Feeding.Ground g, Predicate<Weather.Sky> why) => Seen.Count(s => s.what == "ground " + g && why(Weather.At(s.hours))) >= 2;

    /// `told`: the hints a journey from before the diary has had, whose days nobody wrote down.
    public static List<string> Learnt(List<Catch> all, Predicate<string> told)
    {
        bool Known(string what) => Seen.Exists(s => s.what == what) || told(what);
        var lines = new List<string>();
        void If(bool so, string line) { if (so) lines.Add(line); }
        If(Often(all, Appetite.Before), "비가 오기 두어 시간 전에 잘 물었다.");
        If(Often(all, Appetite.After), "비가 막 갠 뒤에 잘 물었다.");
        If(Gathered(Feeding.Ground.Mouth, sky => sky.Wet > 0.5f), "비에 땅이 젖은 날에는 개울 어귀에 모여 먹었다.");
        If(Gathered(Feeding.Ground.Downwind, sky => sky.Wind > 1.15f), "바람 센 때에는 바람 받는 남쪽 물굽이에 모여 먹었다.");
        If(Known("crucian spawn"), "따뜻한 비가 온 다음 날 아침, 붕어는 갈대밭에서 알을 낳느라 물지 않는다." + (Known("crucian hungry") ? " 그 뒤 이틀은 허기진 듯 먹는다." : ""));
        If(Midge(all), "깔따구가 날 때는 작고 검은 파리를 물었다.");
        If(Matched(all, Insect.Mayfly), "하루살이가 날 때는 크고 흰 파리를 물었다.");
        If(Known("spate"), "비 온 뒤 하루쯤은 개울이 불어 흐리다. 물고기는 물살이 느린 가장자리에 있다.");
        If(Known("pressure"), "한자리에서 여러 마리를 낚으면 뜸해진다. 이튿날이면 나아진다.");
        If(told("dried"), "불가 장대에 작은 물고기를 하루 걸어 두면 마른다. 밤 물가에서 기다리며 먹기 좋다.");
        return lines;
    }

    // ---- tomorrow

    /// From this hour the leaf speaks of tomorrow, before it of today.
    public const float Evening = 17;
    public static bool OfTomorrow(double clock) => clock % 24 >= Evening;

    /// What the signs of the evening before say about the day, each with what this angler knows to do about it.
    public static List<string> Ahead(List<Catch> all, double clock, Predicate<string> told)
    {
        bool tomorrow = OfTomorrow(clock);
        int day = Day(clock) + (tomorrow ? 1 : 0);
        string name = tomorrow ? "내일" : "오늘";
        bool Sign(string what) => Seen.Exists(s => s.what == what && Day(s.hours) == day - 1 && s.hours % 24 >= Evening);
        var lines = new List<string>();
        var rain = Weather.Of(day);
        if (Sign("omen spawn") && clock < day * 24 + Spawn.Until) lines.Add($"따뜻한 비가 그쳤으니 {name} 아침 갈대밭이 시끄럽겠다." + (Seen.Exists(s => s.what == "crucian spawn") || told("crucian spawn") ? " 붕어는 점심때가 되어야 물 것이다." : ""));
        if (Sign("omen mist") && clock < day * 24 + 8.5) lines.Add($"{name} 새벽에는 깔따구가 많이 나겠다." + (Midge(all) ? " 작고 검은 파리를 챙길 것." : ""));
        if (Sign("omen rain") && clock < rain.Start) lines.Add($"엷은 구름이 번졌으니 {name}은 비가 오겠다." + (Often(all, Appetite.Before) ? " 비가 오기 전에 나가 있을 것." : "") + (all.Exists(c => c.kind == Species.Eel) ? " 개울이 붇는 밤이면 뱀장어가 올지도 모른다." : ""));
        else if (clock % 24 >= 20 && (Seen.Exists(s => s.what == "omen rain") || told("omen rain")) && !Tomorrow.Rain(clock) && Weather.At(clock) is { Rain: 0, High: < 0.3f, Cloud: < 0.3f }) lines.Add("엷은 구름 없이 저물었다. 내일 비는 없겠다.");
        // Somebody who has had a catfish watches the moon wane.
        if (tomorrow && all.Exists(c => c.kind == Species.Catfish))
        {
            // Told as it comes near, on its first night and on its last.
            bool New(int n) => Moon.Named((day - 1 + n) * 24 + 21) == "그믐";
            if (New(0)) { if (!New(-1)) lines.Add("오늘 밤은 그믐이다. 메기를 노려 볼 만하다."); else if (!New(1)) lines.Add("그믐밤은 오늘이 마지막이다. 메기를 노리려면 오늘 밤이다."); }
            else if (Enumerable.Range(1, 6).FirstOrDefault(New) is var n and (1 or 3 or 6)) lines.Add($"{(n == 1 ? "내일이면" : $"{n}일 뒤면")} 그믐이다. 메기 밤낚시를 갈 것.");
        }
        List<string> back = new(), away = new();
        foreach (var last in Seen.Where(s => s.what.StartsWith("old ") && s.what.EndsWith(" on")).GroupBy(s => s.what).Select(g => g.Last()))
        {
            Old(last, out string kind, out _);
            int returns = Day(last.hours + Wise.Learnt);
            if (!Lost(last, kind, all) || returns < day) continue;
            (returns == day ? back : away).Add("큰 " + kind);
        }
        if (back.Count > 0) lines.Add($"놓친 {string.Join("와 ", back)}가 {name}쯤 제자리로 돌아올 것이다.");
        if (away.Count > 0) lines.Add($"놓친 {string.Join("와 ", away)}는 아직 나오지 않을 것이다.");
        return lines;
    }

    static string Riddle(string kind) => kind switch
    {
        Species.Catfish => "밤에 꿀럭이던 놈",
        Species.Silver => "폭포 밑에 서 있던 푸른 등",
        "열목어" => "폭포를 뛰어오르던 놈",
        "잉어" => "죽은 나무 사이로 지나가던 넓은 등",
        "쏘가리" => "바위 곁에서 잔고기를 흩던 놈",
        "빙어" => "섬 둘레에서 번쩍이던 은빛 떼",
        Species.Taimen => "호수 한가운데에서 물을 치던 놈",
        _ => null,
    };

    /// What one's own catches say of a kind at a place, the most caught first: that a part of the day gave bigger ones there, or else the biggest so far. Of four or more over two days, and only
    /// where bigger ones than the best can still come at that hour (Beats.Largest): chance is not written down as a rule. `part` is when to go again.
    public static List<(string reach, string kind, string part, string text)> Best(List<Catch> all)
    {
        var best = new List<(string, string, string, string)>();
        static string Heavy(float kg) => kg < 0.3f ? $"{kg * 1000:0}g" : $"{kg:0.0}kg";
        foreach (var g in all.Where(c => Species.Of(c.kind) is { single: false, spared: false }).GroupBy(c => (reach: Beats.Of(c), c.kind)).Where(g => g.Key.reach != null && g.Count() >= 4 && g.Select(c => Day(c.hours)).Distinct().Count() >= 2).OrderByDescending(g => g.Count()))
        {
            var top = g.OrderByDescending(c => c.kg).First();
            float Largest(Catch c) => Beats.Largest(Species.Of(c.kind), g.Key.reach, (float)(c.hours % 24));
            if (top.kg < 0.2f || Largest(top) < top.kg * 1.15f) continue;
            string part = PartOf(top.hours), at = Wishes.At(g.Key.reach);
            var (then, else_) = (g.Where(c => PartOf(c.hours) == part).ToList(), g.Where(c => PartOf(c.hours) != part).ToList());
            bool bigger = then.Count >= 2 && else_.Count >= 2 && then.Average(c => c.kg) > 1.25f * else_.Average(c => c.kg) && else_.TrueForAll(c => Largest(c) < Largest(top));
            best.Add((g.Key.reach, g.Key.kind, part == "한밤" ? "밤" : part, bigger
                ? $"{at} 낚은 {g.Key.kind}는 {part}에 온 것이 더 컸다. {Heavy(top.kg)}까지 보았으니 그때 다시 가 볼 것."
                : $"{at} 낚은 {g.Key.kind} {Many(g.Count())} 가운데 {Day(top.hours) + 1}일째 {part}의 {Heavy(top.kg)}짜리가 가장 컸다. 같은 때 더 큰 놈을 노려 볼 것."));
        }
        return best;
    }

    /// One thing still open, for an evening that has no sign to tell: another each day, from this angler's own days. `been` are the waters on their map.
    /// What was written is remembered, so the one longest unwritten comes next; null while there is nothing to go by, or only what was written in the last three days.
    public static string Idea(List<Catch> all, double clock, Predicate<string> told, IEnumerable<string> been)
    {
        if (all.Count == 0) return null;
        int day = Day(clock) + (OfTomorrow(clock) ? 1 : 0);
        var ideas = new List<(string key, string text)>();
        foreach (var (reach, kind, _, text) in Best(all).Take(2)) ideas.Add(($"best {kind}|{reach}", text));
        // What showed itself and was never met, once it stands no more among those to go after.
        var hunted = Quarry.Open(all, clock);
        foreach (var s in Seen.Where(s => s.what.StartsWith("glimpse ") && !hunted.Exists(h => h.Kind == s.what[8..])).GroupBy(s => s.what).Select(g => g.Last()))
            if (Riddle(s.what[8..]) is { } riddle && !all.Exists(c => c.kind == s.what[8..])) ideas.Add((s.what, $"{riddle}, 무엇이었을까. {PartOf(s.hours)}에 보았으니 그때 다시 가 볼 것."));
        foreach (var place in been)
            if (At(place, all) == null) ideas.Add((place, $"{place}에서는 아직 낚은 것이 없다. 하루 잡고 가 볼 것."));
        foreach (var s in Seen.Where(s => Old(s, out _, out bool on) && !on).GroupBy(s => s.what).Select(g => g.Last()))
        {
            Old(s, out string kind, out _);
            bool met = all.Exists(c => c.kind == kind && c.hours >= s.hours && c.kg > Species.Of(kind).haunts.Max(h => h.large)), fled = Seen.Exists(o => o.what == s.what + " on" && o.hours + Wise.Learnt > clock);
            if (!met && !fled) ideas.Add((s.what, $"큰 {kind}가 {PartOf(s.hours)}에 구르던 자리, 멀리서 살며시 던져 볼 것."));
        }
        // The kinds longest not met, where and when they came.
        foreach (var g in all.GroupBy(c => c.kind).Where(g => day - Day(g.Max(c => c.hours)) >= 5 && Species.Of(g.Key) is { single: false }).OrderBy(g => g.Max(c => c.hours)).Take(4))
        {
            var last = g.OrderBy(c => c.hours).Last();
            string there = string.IsNullOrEmpty(last.where) ? "" : $" {last.where}에서";
            ideas.Add((g.Key, day % 2 == 0 ? $"{g.Key}를 본 지 {day - Day(last.hours)}일이 되었다. {PartOf(last.hours)}{(there == "" ? "이었다" : there + "였다")}." : $"{g.Key}가 {day - Day(last.hours)}일째 보이지 않는다. 전에는 {PartOf(last.hours)}{(there == "" ? "에" : there)} 낚았다."));
        }
        if (day >= 4 && !all.Exists(c => PartOf(c.hours) == "새벽")) ideas.Add(("dawn", "새벽에는 아직 낚아 본 적이 없다. 하루는 일찍 일어날 것."));
        if (day >= 4 && !all.Exists(c => PartOf(c.hours) is "밤" or "한밤")) ideas.Add(("night", "밤에는 아직 낚아 본 적이 없다. 하루는 늦도록 앉아 있어 볼 것."));
        // The fly has been cast ("drift") but never took; catches from before the way was noted leave it open.
        if (told("drift") && all.TrueForAll(c => c.by != null && Fly(c.by) == null && c.by != "nymph")) ideas.Add(("fly", "파리로는 아직 한 마리도 못 낚았다. 날벌레 나는 저녁에 다시 해 볼 것."));
        // For which day a thing was last written: an evening writes for the morrow.
        int Written(string key) => Seen.FindLastIndex(s => s.what == "idea " + key) is var i and >= 0 ? Day(Seen[i].hours) + (OfTomorrow(Seen[i].hours) ? 1 : 0) : -9;
        var next = ideas.OrderByDescending(i => Written(i.key) == day).ThenBy(i => Written(i.key)).FirstOrDefault(); // the same all day long
        if (next.key == null || Written(next.key) != day && day - Written(next.key) <= 3) return null;
        Saw("idea " + next.key, clock);
        return next.text;
    }
}
