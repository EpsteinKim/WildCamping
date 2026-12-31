using System;
using System.Collections.Generic;
using System.Linq;

/// What the trader asks for in person: something that takes knowing the waters. One at a time and never by a day: what was not found is laid aside at a later visit and comes round again.
/// Whether it is found is read off the catches, the bag and the prints; what was given for it is not for sale. It changes nothing about when, where or how fish bite.
public static class Favours
{
    /// A fish out of the bag; smoked or dried, of its kind; a print on the line by the tent, which stays there; the tale of a catch.
    public enum Sort { Fresh, Smoked, Dried, Print, Tale }
    public enum Gift { Story, Yellow, Jade, Ochre, Seeds }

    public class Favour
    {
        public string key, place, kind, part, want, asks, heard, thanks, story;
        public Sort sort;
        public int many = 1;
        public Gift gift;
        /// Of water risen by rain.
        public bool risen;

        /// A catch such as is meant; of a kind from anywhere, or else any fish of that water.
        public bool Of(Catch c) => risen ? c.hours >= 0 && Beats.Of(c) is Beats.Run or Beats.Bend or Beats.Pool && Spate.At(c.hours) >= Wise.Spate
            : kind != null ? c.kind == kind : Beats.Of(c) == place && (part == null || Diary.PartOf(c.hours) is var p && (p == part || part == "밤" && p == "한밤"));
    }

    static readonly Favour[] all =
    {
        new() { key = "wood", sort = Sort.Fresh, place = Beats.Wood, gift = Gift.Story, want = "잠긴 나무에서 낚은 물고기 한 마리",
            asks = "저 잠긴 나무 곁에서 낚시를 배웠습니다. 거기 사는 물고기를 한 마리만 다시 볼 수 있을까요.", heard = "줄기 사이에서 문 놈이면 무엇이든 좋다고 한다.",
            thanks = "그래요, 이 냄새입니다. 줄기 사이에 찌를 세우던 때가 생각나는군요. 그 이야기를 해 드리지요.",
            story = "상인은 어릴 적 잠긴 나무에서 낚시를 배웠다. 찌를 줄기에 걸어 잃을 때마다 하나씩 새로 깎았고, 지금 찌를 파는 것도 그 때문이라고 한다." },
        new() { key = "smelt", sort = Sort.Fresh, place = Beats.Isle, kind = "빙어", part = "아침", many = 2, gift = Gift.Ochre, want = "빙어 두 마리",
            asks = "섬을 지날 때마다 물속에서 은빛이 번쩍입니다. 빙어라던데, 두 마리만 구해 주시겠습니까.", heard = "아침에 섬 둘레 깊은 데서 떼로 돈다고 한다.",
            thanks = "정말 오이 냄새가 나는군요. 이 황토 물감을 받으세요. 찌의 배에 칠하면 물에 오래 있어도 벗겨지지 않습니다." },
        new() { key = "journey", sort = Sort.Smoked, place = Beats.Pool, kind = "곤들매기", gift = Gift.Seeds, want = "훈제한 곤들매기 하나",
            asks = "산 너머까지 먼 길을 갑니다. 훈제한 곤들매기가 하나 있으면 든든하겠습니다.", heard = "폭포 밑 찬물에 산다고 한다.",
            thanks = "기름이 잘 배었군요. 길에서 아껴 먹겠습니다. 이 들깨를 받으세요. 국에 뿌리면 고소합니다." },
        new() { key = "lenok", sort = Sort.Print, place = Beats.Pool, kind = "열목어", part = "저녁", gift = Gift.Yellow, want = "열목어의 탁본",
            asks = "열목어는 말로만 들었습니다. 지켜야 하는 물고기이니 놓아주시고, 탁본만 한 장 보여 주시겠습니까.", heard = "아침저녁으로 폭포를 거슬러 뛴다고 한다.",
            thanks = "이렇게 생긴 물고기였군요. 눈에 담아 갑니다. 이 노란 실을 받으세요. 낚싯대에 고리로 감아 두면 좋겠습니다." },
        new() { key = "winter", sort = Sort.Dried, place = Beats.Bend, kind = "산천어", many = 2, gift = Gift.Story, want = "말린 산천어 둘",
            asks = "겨울에 먹을 것을 모으는 중입니다. 말린 산천어를 둘 구할 수 있을까요. 맛이 담백해서 오래 가지요.", heard = "개울에 산다고 한다.",
            thanks = "잘 말랐습니다. 눈이 오면 하나씩 꺼내겠습니다. 저 개울 이야기를 하나 해 드리지요.",
            story = "상인은 겨울에도 개울 굽이의 물소리를 들은 적이 있다. 얼음 밑에서 나는 그 소리로 물이 쉬는 자리를 찾았다고 한다." },
        new() { key = "deep", sort = Sort.Tale, place = Beats.Drop, part = "밤", gift = Gift.Story, want = "밤에 배 위 깊은 물에서 낚은 이야기",
            asks = "밤에 깊은 물을 건널 때면 배 밑이 궁금합니다. 거기서 밤에 한 마리 낚으면 이야기를 들려주시겠습니까.", heard = "등불을 켜고 배로 나가 보라고 한다.",
            thanks = "그런 것이 배 밑에 있었군요. 이제 노를 저을 때 덜 무섭겠습니다. 저도 하나 들려 드리지요.",
            story = "상인은 안개 낀 밤 깊은 물에서 길을 잃은 적이 있다. 종을 울리고 메아리가 먼저 돌아오는 쪽으로 저어 물가를 찾았고, 그 뒤로 배에 종을 달고 다닌다." },
        new() { key = "risen", sort = Sort.Tale, place = Beats.Bend, risen = true, gift = Gift.Jade, want = "비에 불은 개울에서 낚은 이야기",
            asks = "비가 와서 개울이 불으면 다들 줄을 걷습니다. 그런 물에서도 무는지, 낚아 보고 이야기해 주시겠습니까.", heard = "비가 넉넉히 온 뒤 개울이 불었을 때 가야 한다.",
            thanks = "그 물에서도 물었군요. 다음에 만나는 사람에게도 전하겠습니다. 이 옥빛 실을 받으세요. 낚싯대에 감아 두세요." },
        new() { key = "whiskers", sort = Sort.Print, place = Beats.Wood, kind = Species.Catfish, part = "밤", gift = Gift.Story, want = "메기의 탁본",
            asks = "메기 머리가 얼마나 넓은지 친구와 내기를 했습니다. 탁본을 한 장 보여 주시겠습니까.", heard = "밤에 잠긴 나무 사이에서 움직인다고 한다.",
            thanks = "이렇게 넓다니, 제가 졌습니다. 내기에 진 이야기나 하나 해 드리지요.",
            story = "상인은 호숫가에서 친구와 밤새 누가 먼저 낚나 겨룬 적이 있다. 둘 다 빈손으로 해를 보았고, 그 아침이 가장 좋았다고 한다." },
    };
    /// The water a story is about, where that is not where the fish was asked from.
    static string About(Favour f) => f.key == "whiskers" ? Beats.Shore : f.place;
    public static IReadOnlyList<Favour> All => all;

    // ---- what is kept

    [Serializable] public class Given { public string key; public double hours; }
    [Serializable] public class Book { public string open = ""; public double asked; public int day = -1, seeds; public List<Given> given = new(); public List<string> aside = new(); }
    static Book book = new();
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Restore(null);

    public static Book Kept() => new() { open = book.open, asked = book.asked, day = book.day, seeds = book.seeds, given = book.given.Select(g => new Given { key = g.key, hours = g.hours }).ToList(), aside = new(book.aside) };
    /// Also a save from before the requests (null), and a file anyone can edit.
    public static void Restore(Book kept)
    {
        kept ??= new();
        book = new() { asked = kept.asked, day = kept.day, seeds = Math.Clamp(kept.seeds, 0, Handful) };
        book.given = (kept.given ?? new()).Where(g => g != null && Named(g.key) != null && g.hours is >= 0 and < 1e9).GroupBy(g => g.key).Select(g => new Given { key = g.Key, hours = g.First().hours }).ToList();
        book.aside = (kept.aside ?? new()).Where(k => Named(k) != null).Distinct().ToList();
        book.open = Named(kept.open) != null && !Done(kept.open) ? kept.open : "";
    }

    static Favour Named(string key) => Array.Find(all, f => f.key == key);
    static bool Done(string key) => book.given.Exists(g => g.key == key);
    public static Favour Open => Named(book.open);
    public static List<Given> Thanked => book.given;

    // ---- asking

    /// The first visit has enough of its own.
    const int From = 3;
    static int Day(double clock) => (int)(clock / 24);

    /// What the traveller has to give or to show.
    public class Held { public List<(float kg, string kind)> fish = new(); public List<string> smoked = new(), dried = new(), prints = new(); }

    /// Something new is to be asked: none is open, and none was thanked for on this visit.
    public static bool Due(double clock, bool smoker) => Open == null && Day(clock) >= From && book.day != Day(clock) && Next(clock, smoker, null) != null;
    /// Asked at an earlier visit: only then is there another in its place.
    public static bool Old(double clock) => Open != null && Day(book.asked) < Day(clock);

    /// Those never asked for before those laid aside, the longest laid aside first; the first of a journey is the easiest. What the notes could answer at once waits, while there is another.
    static Favour Next(double clock, bool smoker, List<Catch> caught)
    {
        var may = all.Where(f => f.key != book.open && !Done(f.key) && (f.sort != Sort.Smoked || smoker)).ToList();
        if (book.given.Count + book.aside.Count == 0) return may.FirstOrDefault();
        var dice = new Random(Day(clock) * 7919 + 53);
        return may.Select(f => (f, turn: dice.Next())).OrderBy(f => f.f.sort == Sort.Tale && caught != null && caught.Exists(f.f.Of)).ThenBy(f => book.aside.IndexOf(f.f.key)).ThenBy(f => f.turn).FirstOrDefault().f;
    }
    /// Another one could be asked for instead.
    public static bool Other(double clock, bool smoker) => Old(clock) && Next(clock, smoker, null) != null;

    /// Asks for the next one, and lays aside the one that is open. It is a wish of this very day, if it can still be had.
    public static Favour Ask(double clock, bool smoker, List<Catch> caught)
    {
        if (Next(clock, smoker, caught) is not { } next) return Open;
        if (Open != null) { book.aside.Remove(book.open); book.aside.Add(book.open); Wishes.Drop(clock, caught); }
        (book.open, book.asked) = (next.key, clock);
        if (Wish(caught, clock).Where(w => Wishes.Able(w, clock)).Take(1).ToList() is { Count: 1 } today) Diary.Saw(today[0].Key, clock);
        return next;
    }

    // ---- finding

    /// The one asked for is there: to be handed over, shown or told.
    public static bool Ready(Held held, List<Catch> caught) => Open is { } f && f.sort switch
    {
        Sort.Fresh => Fish(f, held, caught).Count >= f.many,
        Sort.Smoked => held.smoked.Count(k => k == f.kind) >= f.many,
        Sort.Dried => held.dried.Count(k => k == f.kind) >= f.many,
        Sort.Print => held.prints.Contains(f.kind),
        _ => caught.Exists(f.Of),
    };
    /// Those in the bag that go with it, the smallest first. Where a fish came from the catch of its kind and weight tells.
    public static List<(float kg, string kind)> Fish(Favour f, Held held, List<Catch> caught) =>
        held.fish.Where(h => f.kind != null ? h.kind == f.kind : caught.Exists(c => c.kind == h.kind && Math.Abs(c.kg - h.kg) < 1e-3f && f.Of(c))).OrderBy(h => h.kg).Take(f.many).ToList();

    /// Given: thanked for, with what belongs to it. The caller has taken the things.
    public static void Thank(double clock, List<Catch> caught)
    {
        if (Open is not { } f) return;
        book.given.Add(new() { key = f.key, hours = clock });
        book.aside.Remove(f.key);
        if (f.gift == Gift.Seeds) book.seeds = Handful;
        Wishes.Drop(clock, caught);
        (book.open, book.day) = ("", Day(clock));
    }

    // ---- what one goes by

    public const string Sought = "상인이 찾는 ";
    /// For the day's wishes (Wishes), while a fish is still wanted: where one's own notes have it, else where the trader has heard of it.
    public static IEnumerable<Wishes.Wish> Wish(List<Catch> caught, double clock)
    {
        if (Open is not { } f || caught.Count(c => f.Of(c) && (f.sort is Sort.Print or Sort.Tale || !c.released && c.hours >= book.asked)) >= f.many || f.risen && Spate.At(clock) < Wise.Spate) yield break;
        string back = Sought + (f.kind == null ? "한 마리 낚기" : f.kind + " 낚기");
        if (f.kind != null && caught.FindLast(c => c.kind == f.kind && Beats.Of(c) != null) is { kind: not null } last) yield return new(Beats.Of(last), f.kind, null, Diary.PartOf(last.hours) is "한밤" ? "밤" : Diary.PartOf(last.hours), back);
        yield return new(f.place, f.kind, null, f.part, back);
        if (f.sort != Sort.Tale) yield return new(f.place, f.kind, null, null, back);
    }

    /// For the notebook: what was asked for; then that it is there, or where such a one was met and what is to be done with it.
    public static List<string> Lines(Held held, List<Catch> caught, double clock)
    {
        if (Open is not { } f) return new();
        string when = Visits.Here(clock) ? "상인이 와 있다." : $"상인은 {Coming(clock) + 1}일째 아침에 다시 온다.";
        if (Ready(held, caught)) return new() { $"{f.want}. {(f.sort == Sort.Print ? "보여 줄" : f.sort == Sort.Tale ? "들려줄" : "건넬")} 것이 있다. {when}" };
        string known = caught.FindLast(f.Of) is { kind: not null } c && Beats.Of(c) is { } reach
            ? $"{(f.kind == null ? "" : f.kind + "는 ")}{Day(c.hours) + 1}일째 {Diary.PartOf(c.hours)}에 {Wishes.At(reach)} {Beats.With(Beats.Way(c.by))} 낚았다." : f.heard;
        string then = f.sort switch { Sort.Fresh => "챙겨 둘 것.", Sort.Smoked => "낚으면 훈연대에 걸 것.", Sort.Dried => "낚으면 장대에 걸어 말릴 것.", Sort.Print => "낚으면 작업대에서 탁본을 뜰 것.", _ => "" };
        return new() { $"{f.want}. {known} {then}".TrimEnd() + " " + when };
    }
    static int Coming(double clock) { int day = Day(clock); if (clock % 24 >= Visits.From) day++; while (!Visits.Comes(day)) day++; return day; }

    /// For the day's note.
    public static IEnumerable<string> On(int day) => book.given.Where(g => Day(g.hours) == day).Select(g => Named(g.key)).Select(f => f.sort switch
    {
        Sort.Print => $"상인에게 {f.want}을 보여 주었다.", Sort.Tale => $"상인에게 {f.want}를 들려주었다.",
        _ => $"상인에게 {f.want}{(f.want.EndsWith("둘") ? "을" : "를")} 건넸다.",
    });

    // ---- what one has of it

    static bool Got(Gift gift) => book.given.Exists(g => Named(g.key).gift == gift);
    /// The belly of the float is painted with ochre: under the waterline, nothing of what is read off the tip changes.
    public static bool Ochre => Got(Gift.Ochre);
    /// What the trader has told of a water, null for nothing.
    public static string Story(string reach) => book.given.Select(g => Named(g.key)).FirstOrDefault(f => f.gift == Gift.Story && About(f) == reach)?.story;
    /// The kind of which a print is to be shown.
    public static string Printed => Open is { sort: Sort.Print } f ? f.kind : null;

    const int Handful = 3; // bowls
    public static int Seeds => book.seeds;
    /// A bowl of soup is served: with seeds on it, as long as there are any. Only its taste is another.
    public static string Season(string taste)
    {
        if (book.seeds == 0) return taste;
        book.seeds--;
        return $"{taste}. 들깨를 뿌리니 고소하다{(book.seeds == 0 ? ". 들깨는 이것이 마지막이다" : "")}";
    }
}
