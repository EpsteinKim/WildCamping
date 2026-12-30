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

    readonly struct Sign
    {
        public readonly string kind, place, part, way, name, guess;
        public readonly bool worm, feeds; // on a worm; comes to bait thrown beforehand
        public Sign(string kind, string place, string part, string way, bool worm, bool feeds, string name, string guess) => (this.kind, this.place, this.part, this.way, this.worm, this.feeds, this.name, this.guess) = (kind, place, part, way, worm, feeds, name, guess);
    }

    // In the order in which one is sent to look for them.
    static readonly Sign[] signs =
    {
        new("쏘가리", Beats.Shore, "저녁", "lure", false, false, "잔고기 흩던 놈", "숨어 있다 덮치는 놈 같다. 루어를 그 바위 곁으로 지나가게 할 것."),
        new("잉어", Beats.Wood, "저녁", "float", true, true, "넓은 등의 놈", "바닥을 뒤지는 큰 놈 같다. 해가 기울기 전에 지렁이를 한 줌 뿌려 두고 찌로 기다릴 것."),
        new("열목어", Beats.Pool, "새벽", "nymph", false, false, "폭포 뛰던 놈", "흘러오는 벌레를 먹을 것이다. 님프를 거품 밑으로 흘려보낼 것."),
        new(Species.Catfish, Beats.Shore, "밤", "ledger", true, true, "꿀럭이던 놈", "어두운 바닥을 더듬는 놈 같다. 지렁이를 뿌려 두고 봉돌로 바닥에 놓을 것."),
        new("빙어", Beats.Isle, "새벽", "float", true, false, "은빛 떼", "입이 작은 것들이다. 배에서 지렁이 찌로 깊이 내릴 것."),
        new(Species.Silver, Beats.Pool, "새벽", "nymph", false, false, "푸른 등의 놈", "찬 바닥에 붙어 선다. 님프를 돌 곁으로 흘려보낼 것."),
    };
    static Sign Of(string kind) => Array.Find(signs, s => s.kind == kind);

    public readonly struct One
    {
        readonly Sign sign;
        readonly Diary.Sighting last;
        internal One(Diary.Sighting last) => (this.last, sign) = (last, Of(last.what[Mark.Length..]));
        public string Kind => sign.kind;
        /// Its own hour when it was seen in full daylight, else the one at which it was seen; midnight is the end of the night before for one who plans a day.
        string Part => Diary.PartOf(last.hours) switch { "한밤" => "밤", "아침" or "낮" => sign.part, var part => part };
        public Wishes.Wish Wish => new(sign.place, sign.kind, sign.way, Part, $"{(sign.worm ? "지렁이 " : "")}{Beats.With(sign.way)} 그 {sign.name} 노리기");
        public string Line => $"{Diary.Glimpse(sign.kind)} {sign.guess}";
    }

    static bool Met(string kind, List<Catch> all) => all.Exists(c => c.kind == kind);

    /// Those one could go after now, the one longest known first: it stays the same from day to day.
    public static List<One> Open(List<Catch> all, double clock) =>
        Diary.Seen.Where(s => s.what.StartsWith(Mark, StringComparison.Ordinal) && s.hours <= clock && clock < s.hours + Days * 24).GroupBy(s => s.what[Mark.Length..])
            .Where(g => Of(g.Key).kind != null && !Met(g.Key, all)).OrderBy(g => g.First().hours).Select(g => new One(g.Last())).ToList();

    /// Where to look for the next one while none is known, another first each day.
    public static IEnumerable<Wishes.Wish> Leads(List<Catch> all, int day) =>
        signs.Select((_, i) => signs[(i + Math.Max(0, day - 1)) % signs.Length]).Where(s => !Met(s.kind, all) && !Diary.Seen.Exists(g => g.what == Mark + s.kind)).Select(s => new Wishes.Wish(s.place, null, null, s.part, "물을 지켜보며 한 마리"));

    public static string Place(string kind) => Of(kind).place;

    /// Where it showed itself last; false for one from before that was written down.
    public static bool Where(string kind, out float x, out float z)
    {
        var last = Diary.Seen.FindLast(s => s.what == Mark + kind);
        (x, z) = (last.x, last.z);
        return x != 0 || z != 0;
    }

    /// Said once when it first shows itself, or null for one that is not told of.
    public static string Told(string kind, List<Catch> all) => Of(kind).kind == null || Met(kind, all) ? null : $"{Diary.Unknown(kind)} 언제 무엇으로 노릴지 N을 눌러 수첩에서 보세요";

    /// With the first of its kind just landed, before it stands among `all`: that this was the one, else nothing.
    public static string Named(string kind, List<Catch> all) =>
        Of(kind).name is { } name && !Met(kind, all) && Diary.Seen.Exists(s => s.what == Mark + kind) ? $". {name}{(name.EndsWith("떼") ? "가" : "이")} 이것이었다" : "";

    /// What to have ready for today's one before its hour comes: worms from four hours before, bait on the water from an hour and a half before. `fed`: some lies there. Null when there is nothing to do.
    public static (string words, string keys, bool feed)? Ready(List<(Wishes.Wish wish, bool done)> today, double clock, int worms, bool fed)
    {
        foreach (var (w, done) in today)
        {
            if (done || !w.Hunt || w.part == null) continue;
            var sign = Of(w.kind);
            double left = Diary.From(w.part) - clock % 24;
            int need = sign.feeds && !fed ? 2 : 1; // one to throw, one for the hook
            if (sign.worm && worms < need && left is > 0 and <= 4) return ($"{w.part}의 {sign.name}에게 쓸 지렁이  {worms} / {need}", "썩은 나무토막을 보고 E로 들추기", false);
            if (sign.feeds && !fed && worms > 1 && left is > -1 and <= 1.5) return ($"{w.place}에 미리 지렁이 한 줌 뿌리기", "물을 보며 Tab으로 지렁이를 골라 F   M  지도 보기", true);
        }
        return null;
    }
}
