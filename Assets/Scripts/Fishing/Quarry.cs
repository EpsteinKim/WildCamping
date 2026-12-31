using System;
using System.Collections.Generic;
using System.Linq;

/// The one to go after: a fish that has shown itself and was never met. What the angler guesses from the sign, where, when and with what to try it, and what to have ready before its hour, so that
/// the empty middle of the day has a purpose. Read off the diary's glimpses and closed by the first of its kind; when and how often fish bite is not touched.
public static class Quarry
{
    const string Mark = "glimpse ";
    const int Days = 10; // for so long after it was last seen
    /// The name under which the guide finds where it showed itself.
    public const string Spot = "본 자리";

    /// Read on the island's sheet, and an evening after it in vain: "tried <kind>|<what was amiss>".
    const string Rumour = "rumour ", Try = "tried ";

    readonly struct Sign
    {
        public readonly string kind, place, part, way, name, guess, rumour, plain;
        public readonly bool worm, feeds; // on a worm; comes to bait thrown beforehand
        public Sign(string kind, string place, string part, string way, bool worm, bool feeds, string name, string guess, string rumour, string plain) =>
            (this.kind, this.place, this.part, this.way, this.worm, this.feeds, this.name, this.guess, this.rumour, this.plain) = (kind, place, part, way, worm, feeds, name, guess, rumour, plain);
    }

    // In the order in which one is sent to look for them. `rumour` is what somebody wrote on the island, `plain` what is left to say when guessing has not helped.
    static readonly Sign[] signs =
    {
        new("쏘가리", Beats.Shore, "저녁", "lure", false, false, "잔고기 쫓던 놈", "숨어 있다 덮치는 놈 같다. 루어를 그 바위 곁으로 지나가게 할 것.",
            "9월 3일. 해 질 녘 물가 바위 밑에서 잔고기가 사방으로 흩어짐. 무언가 있음.", "해 질 녘 큰 바위 너머로 루어를 던지고, 바위 곁을 지나도록 천천히 감는다. 물면 바로 세게 감는다."),
        new("잉어", Beats.Wood, "저녁", "float", true, true, "넓은 등", "바닥을 뒤지는 큰 놈 같다. 해가 기울기 전에 지렁이를 한 줌 뿌려 두고 찌로 기다릴 것.",
            "7월 14일. 저녁. 잠긴 나무 사이로 넓은 등이 지나감. 끝내 못 낚음.", "네 시쯤 지렁이 한 줌을 물에 뿌리고, 바로 그 자리에 지렁이를 꿴 찌를 던진다. 찌가 쑥 잠길 때까지 그대로 둔다."),
        new("열목어", Beats.Pool, "새벽", "nymph", false, false, "뛰어오르던 놈", "흘러오는 벌레를 먹을 것이다. 님프를 거품 밑으로 흘려보낼 것.",
            "5월 20일. 새벽. 폭포를 거슬러 팔뚝만 한 것이 뜀. 세 번 봄.", "동틀 무렵 플라이 낚싯대에 휠로 님프를 달고, 거품이 이는 곳에 던져 흘려보낸다. 털뭉치가 멈칫하면 챈다."),
        new(Species.Catfish, Beats.Shore, "밤", "ledger", true, true, "꿀럭이던 놈", "어두운 바닥을 더듬는 놈 같다. 지렁이를 뿌려 두고 봉돌로 바닥에 놓을 것.",
            "8월 2일. 달 없음. 밤새 물가에서 무언가 꿀럭임. 잠을 설침.", "밤 아홉 시가 넘어 휠로 봉돌을 달고 지렁이를 꿴다. 소리가 나던 쪽에 던져 두고 대 끝이 휘기를 기다린다."),
        new("빙어", Beats.Isle, "새벽", "float", true, false, "은빛 떼", "입이 작은 것들이다. 배에서 지렁이 찌로 깊이 내릴 것.",
            "11월 9일. 새벽. 이 섬 둘레 물속이 은빛으로 번쩍임. 잔 것들이 떼로.", "아침 열 시 전에 섬 가까이 닻을 내리고 지렁이를 꿴 찌를 던진다. 찌가 떨리기만 해도 챈다."),
        new(Species.Silver, Beats.Pool, "새벽", "nymph", false, false, "푸른 등", "찬 바닥에 붙어 선다. 님프를 돌 곁으로 흘려보낼 것.",
            "6월 1일. 새벽. 폭포 밑 찬물에 푸른 등 하나. 가만히 서 있기만 함.", "동틀 무렵 플라이 낚싯대에 휠로 님프를 달고, 폭포 밑 깊은 곳에 던져 흘려보낸다. 털뭉치가 멈칫하면 챈다."),
    };
    static string With(string noun, string closed, string open) => noun + ((noun[^1] - '가') % 28 != 0 ? closed : open);
    static Sign Of(string kind) => Array.Find(signs, s => s.kind == kind);

    public readonly struct One
    {
        readonly Sign sign;
        readonly Diary.Sighting last;
        internal One(Diary.Sighting last) => (this.last, sign) = (last, Of(Kinds(last)));
        public string Kind => sign.kind;
        /// Its own hour when it was only read of or seen in full daylight, else the one at which it was seen; midnight is the end of the night before for one who plans a day.
        string Part => last.what.StartsWith(Rumour) ? sign.part : Diary.PartOf(last.hours) switch { "한밤" => "밤", "아침" or "낮" => sign.part, var part => part };
        public Wishes.Wish Wish => new(sign.place, sign.kind, sign.way, Part, $"{(sign.worm ? "지렁이 " : "")}{Beats.With(sign.way)} {sign.name} 노리기");
        /// What is known of it, then what each time in vain has taught: three lines at most, and the third says it all.
        public List<string> Lines(double clock)
        {
            var (who, at) = (Try + sign.kind + "|", sign);
            var lines = new List<string> { (last.what.StartsWith(Rumour) ? $"섬 쪽지에 적혀 있던 {sign.name}." : Diary.Glimpse(sign.kind)) + " " + sign.guess };
            var tries = Diary.Seen.Where(s => s.what.StartsWith(who) && ((int)(s.hours / 24) != (int)(clock / 24) || Diary.PartOf(s.hours) != Diary.PartOf(clock))).ToList(); // the one still going on is not over
            lines.AddRange(tries.GroupBy(s => s.what[who.Length..]).Select(g => g.Last()).OrderBy(s => s.hours).TakeLast(2).Select(s => $"{(int)(s.hours / 24) + 1}일째 {Diary.PartOf(s.hours)}, {Amiss(s.what[who.Length..], at)}"));
            if (tries.Count > 2) lines.Add(sign.plain);
            return lines;
        }
    }

    /// Of which kind a sighting tells that it is about, or null.
    static string Kinds(Diary.Sighting s) => s.what.StartsWith(Mark, StringComparison.Ordinal) ? s.what[Mark.Length..] : s.what.StartsWith(Rumour, StringComparison.Ordinal) ? s.what[Rumour.Length..] : null;

    static string Amiss(string what, Sign sign) => what switch
    {
        "bare" => "바늘이 비어 있었다. 지렁이부터 꿸 것.",
        "bait" => $"미끼가 입에 맞지 않은 듯하다. {(sign.worm ? "지렁이를 꿰어" : sign.way == "lure" ? "루어를 달아" : "님프를 달아")} 볼 것.",
        "rocks" => "던진 데가 바위에서 멀었다. 바위 바로 곁을 지나가게 할 것.",
        "shallow" => "줄이 닿은 물이 얕았다. 조금 더 깊은 데로 던질 것.",
        "deep" => "줄이 닿은 물이 너무 깊었다. 물가 쪽으로 던질 것.",
        "feed" => "미리 뿌려 둔 것이 없었다. 한 시간쯤 앞서 지렁이를 뿌려 볼 것.",
        "moon" => "달이 밝았다. 달이 여윈 밤에 더 잘 나올 것이다.",
        _ => "할 것은 다 해 보았다. 물고기도 쉬는 날이 있으니 또 가 볼 것.",
    };

    /// What is amiss with a line lying in its place and its hour, the plainest first; by the rules the fish go by. "" when nothing is, null when they are not at home at all.
    public static string Missing(string kind, Spot spot, bool bare, bool fed)
    {
        var (sign, who) = (Of(kind), Species.Of(kind));
        bool Home(Spot s) => Array.Exists(who.haunts, h => h.Fits(s));
        Spot At(float depth) { var s = spot; s.depth = depth; return s; }
        if (bare && sign.worm) return "bare";
        if (who.Taste(spot.offer) < 0.5f) return "bait";
        if (!Home(spot))
        {
            var beside = spot; beside.waters |= Waters.Rocks;
            if (kind == "쏘가리" && Home(beside)) return "rocks";
            if (Home(At(spot.depth + 1)) || Home(At(spot.depth + 2))) return "shallow";
            return Home(At(spot.depth - 1)) || Home(At(spot.depth - 2)) ? "deep" : null;
        }
        return sign.feeds && !fed ? "feed" : who.nocturnal && Moon.Lit(spot.clock) > 0.6f ? "moon" : "";
    }

    /// Two minutes and more were spent after it: what was amiss most of that time. One a day, the latest.
    public static void Tried(string kind, string what, double clock)
    {
        Diary.Seen.RemoveAll(s => s.what.StartsWith(Try + kind + "|") && (int)(s.hours / 24) == (int)(clock / 24));
        Diary.Saw($"{Try}{kind}|{what}", clock);
    }

    /// What stands on the island's sheet below the old lines: one more fish at a time, the first not yet seen; the next only when that one has been met. Reading it opens the hunt as a sign does.
    public static List<string> Read(List<Catch> all, double clock)
    {
        List<string> Told() => Diary.Seen.Select(s => s.what).Where(w => w.StartsWith(Rumour)).Select(w => w[Rumour.Length..]).Where(k => Of(k).kind != null).Distinct().ToList();
        var kind = Told().Find(k => !Met(k, all)) ?? Array.Find(signs, s => !Met(s.kind, all) && !Diary.Seen.Exists(g => Kinds(g) == s.kind)).kind;
        if (kind != null) Diary.Saw(Rumour + kind, clock);
        return Told().TakeLast(2).Select(k => Of(k).rumour).ToList();
    }

    /// None is left to look for: the days go on with larger ones and other ways (Wishes.Further). `now`: one just landed, not among `all` yet.
    public static bool AllMet(List<Catch> all, string now = null) => Array.TrueForAll(signs, s => s.kind == now || Met(s.kind, all));

    static bool Met(string kind, List<Catch> all) => all.Exists(c => c.kind == kind);

    /// Those one could go after now, the one longest known first: it stays the same from day to day. When all were seen too long ago, every other day one of them comes to mind again, each in its turn:
    /// neither open nor new to look for (Leads), they were never spoken of again, and with them the days had nothing to go out for.
    public static List<One> Open(List<Catch> all, double clock)
    {
        var known = Diary.Seen.Where(s => Kinds(s) != null && s.hours <= clock).GroupBy(Kinds).Where(g => Of(g.Key).kind != null && !Met(g.Key, all)).OrderBy(g => g.First().hours).ToList();
        var fresh = known.Where(g => clock < g.Last().hours + Days * 24).ToList();
        int day = (int)(clock / 24);
        if (fresh.Count == 0 && known.Count > 0 && day % 2 == 0) fresh.Add(known[day / 2 % known.Count]);
        return fresh.Select(g => new One(g.Last())).ToList();
    }

    /// Where to look for the next one while none is known, another first each day.
    public static IEnumerable<Wishes.Wish> Leads(List<Catch> all, int day) =>
        signs.Select((_, i) => signs[(i + Math.Max(0, day - 1)) % signs.Length]).Where(s => !Met(s.kind, all) && !Diary.Seen.Exists(g => Kinds(g) == s.kind)).Select(s => new Wishes.Wish(s.place, null, null, s.part, "물을 지켜보며 한 마리"));

    /// It is known of, not yet caught, and this is its hour.
    public static bool Hunted(string kind, List<Catch> all, double clock) => Of(kind).part == Diary.PartOf(clock) && Open(all, clock).Exists(o => o.Kind == kind);

    public static bool Nightly(string kind) => Of(kind).part == "밤";
    public static string Name(string kind) => Of(kind).name;
    public static string Place(string kind) => Of(kind).place;

    /// Where it showed itself last; false for one from before that was written down.
    public static bool Where(string kind, out float x, out float z)
    {
        var last = Diary.Seen.FindLast(s => s.what == Mark + kind);
        (x, z) = (last.x, last.z);
        return x != 0 || z != 0;
    }

    /// Said once when it first shows itself, or null for one that is not told of.
    public static string Told(string kind, List<Catch> all) => Of(kind).kind == null || Met(kind, all) ? null : Diary.Unknown(kind);

    /// With the first of its kind just landed, before it stands among `all`: that this was the one, else nothing.
    public static string Named(string kind, List<Catch> all) =>
        Of(kind).name is { } name && !Met(kind, all) && Diary.Seen.Exists(s => Kinds(s) == kind) ? $". {With(name, "이", "가")} 이것이었다{(AllMet(all, kind) ? ". 이제 더 큰 놈을 노릴 차례다" : "")}" : "";

    /// What to have ready for today's one before its hour comes: worms from four hours before, bait on the water from an hour and a half before. `fed`: some lies there. Null when there is nothing to do.
    public static (string words, string keys, bool feed)? Ready(List<(Wishes.Wish wish, bool done)> today, double clock, int worms, bool fed)
    {
        foreach (var (w, done) in today)
        {
            if (done || !w.Hunt || w.part == null) continue;
            var sign = Of(w.kind);
            double left = Diary.From(w.part) - clock % 24;
            int need = sign.feeds && !fed ? 2 : 1; // one to throw, one for the hook
            if (sign.worm && worms < need && left is > 0 and <= 4) return ($"{w.part}에 {With(sign.name, "을", "를")} 노릴 지렁이  {worms} / {need}", "썩은 나무토막을 보고 E로 들추기", false);
            if (sign.feeds && !fed && worms > 1 && left is > -1 and <= 1.5) return ($"{w.place}에 미리 지렁이 한 줌 뿌리기", "물을 보며 Tab으로 지렁이를 골라 F   M  지도 보기", true);
        }
        return null;
    }
}
