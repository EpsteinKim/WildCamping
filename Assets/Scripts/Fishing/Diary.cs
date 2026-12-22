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
    [Serializable] public struct Sighting { public string what; public double hours; }

    public static List<Sighting> Seen { get; private set; } = new();
    const int Kept = 400;
    static readonly string[] Worth = { "omen ", "crucian ", "ground ", "old ", "hatch", "spate", "pressure", "glimpse " };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Seen = new();
    public static void Restore(List<Sighting> list) => Seen = list ?? new();

    /// Asked every frame while a sight lasts: once a day is written down.
    public static void Saw(string what, double clock)
    {
        if (!Array.Exists(Worth, w => what.StartsWith(w, StringComparison.Ordinal))) return;
        for (int i = Seen.Count - 1; i >= 0 && Day(Seen[i].hours) == Day(clock); i--) if (Seen[i].what == what) return;
        Seen.Add(new Sighting { what = what, hours = clock });
        if (Seen.Count > Kept) Seen.RemoveAt(0);
    }

    static int Day(double clock) => (int)(clock / 24);

    // ---- words shared with the pages of the fish

    static readonly (string name, int from, int to)[] Parts = { ("새벽", 4, 8), ("아침", 8, 11), ("낮", 11, 17), ("저녁", 17, 21), ("밤", 21, 24), ("한밤", 0, 4) };
    public static IEnumerable<string> PartNames => Parts.Select(p => p.name);
    public static string PartOf(double hours) => Parts.First(p => hours % 24 >= p.from && hours % 24 < p.to).name;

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

    /// Up to `most` of the latest days on which something was landed or seen, the oldest first.
    public static List<string> Days(List<Catch> all, int most) =>
        all.Select(c => Day(c.hours)).Concat(Seen.Select(s => Day(s.hours))).Distinct().OrderByDescending(d => d).Select(d => Of(d, all)).Where(t => t != null).Take(most).Reverse().ToList();

    static string Of(int day, List<Catch> all)
    {
        var text = new List<string>();
        var met = all.Where(c => Day(c.hours) == day).ToList();
        // The two places that gave most, or the biggest fish; as the day went.
        var places = met.GroupBy(c => c.where).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Max(c => c.kg)).Take(2).OrderBy(g => g.First().hours).ToList();
        string sky = null; // said again only when it changed
        foreach (var place in places)
        {
            double when = place.ElementAt(place.Count() / 2).hours;
            var kinds = place.GroupBy(c => c.kind).OrderByDescending(g => g.Count()).Take(3).Select(g => $"{g.Key} {Many(g.Count())}");
            text.Add($"{(Sky(when) == sky ? "" : Sky(when) + " ")}{PartOf(when)}{(string.IsNullOrEmpty(place.Key) ? "" : $" {place.Key}에서")} {string.Join(", ", kinds)}.");
            sky = Sky(when);
        }
        // One word on the best of them: the first of its kind, or bigger than all before it.
        foreach (var c in places.SelectMany(g => g).OrderByDescending(c => c.kg))
        {
            var before = all.Where(o => o.kind == c.kind && o.hours < c.hours).ToList();
            if (before.Count is > 0 and < 3 || before.Any(o => o.kg >= c.kg)) continue;
            text.Add(before.Count == 0 ? $"{c.kind}는 처음이었다." : $"이제껏 가장 큰 {c.kind}였다.");
            break;
        }
        text.AddRange(Seen.Where(s => Day(s.hours) == day).OrderBy(s => s.what.EndsWith(" on") ? 0 : s.what.StartsWith("glimpse ") ? 2 : 1).Select(s => Sight(s, all)).Where(t => t != null).Distinct().Take(met.Count > 0 ? 2 : 3));
        return text.Count == 0 ? null : $"{day + 1}일째. {string.Join(" ", text)}";
    }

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
    static string Unknown(string kind) => kind switch
    {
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
            for (int n = 0; n <= 6; n++)
                if (Moon.Named((day - 1 + n) * 24 + 21) == "그믐") { lines.Add(n == 0 ? "오늘 밤은 그믐이다. 메기를 노려 볼 만하다." : $"{(n == 1 ? "내일이면" : n == 2 ? "모레면" : $"{n}일 뒤면")} 그믐이다. 메기 밤낚시를 갈 것."); break; }
        foreach (var last in Seen.Where(s => s.what.StartsWith("old ") && s.what.EndsWith(" on")).GroupBy(s => s.what).Select(g => g.Last()))
        {
            Old(last, out string kind, out _);
            int back = Day(last.hours + Wise.Learnt);
            if (!Lost(last, kind, all) || back < day) continue;
            lines.Add(back == day ? $"놓친 큰 {kind}가 {name}쯤 제자리로 돌아올 것이다." : $"놓친 큰 {kind}는 아직 나오지 않을 것이다.");
        }
        return lines;
    }
}
