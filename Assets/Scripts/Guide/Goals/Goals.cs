using System;

/// What to do next, one thing at a time, worked out from the state of the journey alone. What the moment asks for (a fish to cook, a night to fish) goes before what is still new.
public static class Goals
{
    /// The state of the journey.
    public struct Now
    {
        public bool cast, bag, roasting, log, lit, ate, bait, night, slept, rod, boat; // bag: a fish to cook, also the one over the fire; log: in the hands or on the fire; rod: another than the float rod was taken
        public int fish, kinds, stream, dark; // caught: all, of how many kinds, in running water, by night
        public string ground; // where the fish gather today
    }

    public struct Goal { public string key, words, where; }

    /// How many kinds the notebook has a page for.
    public const int Kinds = 14;
    /// Names the guide finds a place for.
    public const string Bank = "물가", Fire = "모닥불", Pile = "장작더미", Bed = "침낭", Rest = "낚싯대 받침", Stream = "개울", Boat = "배", Bait = "미끼", Ground = "오늘의 자리";

    static readonly (string key, string where, Func<Now, bool> fits, Func<Now, bool> done, Func<Now, string> words)[] all =
    {
        ("cast", Bank, _ => true, s => s.cast || s.fish > 0, _ => "물가에 서서 찌를 던지기"),
        ("first", Bank, _ => true, s => s.fish > 0, _ => "첫 물고기 낚기"),
        ("log", Pile, s => s.bag && !s.ate && !s.lit, s => s.log || s.lit, _ => "장작더미에서 장작 가져오기"),
        ("fire", Fire, s => s.bag && !s.ate, s => s.lit, _ => "모닥불에 불 피우기"),
        ("cook", Fire, s => s.bag, s => s.ate, s => s.roasting ? "꼬치를 돌려 굽고, 노릇해지면 불에서 고개를 돌려 먹기" : "모닥불에서 물고기 굽기"),
        ("dark", Bank, s => s.night, s => s.dark > 0, _ => "물가에 등불을 내려놓고 밤낚시 하기"),
        ("sleep", Bed, s => s.night, s => s.slept, _ => "침낭에서 자기"),
        ("bait", Bait, _ => true, s => s.bait, _ => "돌이나 나무토막을 들춰 미끼 찾기"),
        ("rod", Rest, s => s.stream == 0, s => s.rod, _ => "낚싯대 받침에서 루어 낚싯대 들기"),
        ("stream", Stream, _ => true, s => s.stream > 0, _ => "개울에서 물고기 낚기"),
        ("boat", Boat, _ => true, s => s.boat, _ => "배를 타고 호수로 나가기"),
        ("kinds", Ground, _ => true, s => s.kinds >= Kinds, s => $"새 물고기 찾기  {s.kinds} / {Kinds}   오늘은 {s.ground}에 모인다"),
        ("ground", Ground, _ => true, _ => false, s => $"오늘 물고기는 {s.ground}에 모인다"),
    };

    public static Goal Next(Now s)
    {
        foreach (var (key, where, fits, done, words) in all) if (fits(s) && !done(s)) return new Goal { key = key, where = where, words = words(s) };
        return default; // the last one always fits
    }

    /// Whether what `key` asks for has been done: the line is ticked off, and not only changed for something more pressing.
    public static bool Done(string key, Now s) => Array.Find(all, g => g.key == key) is { done: { } done } && done(s);

    static readonly (string word, string place)[] named =
    {
        ("개울 어귀", Stream), ("개울", Stream), ("폭포", "폭포"), ("거울 못", "거울 못"), ("연못", "거울 못"), ("산정 호수", "산정 호수"), ("섬", "섬"), ("북쪽 만", "잠긴 나무"), ("잠긴 나무", "잠긴 나무"),
        ("온천", "산속 온천"), ("대피소", "대피소"), ("낚싯대 받침", Rest), ("야영지 받침", Rest), ("야영지", "야영지"), ("모닥불", Fire), ("장작", Pile), ("침낭", Bed), ("배를", Boat), ("배에", Boat),
    };

    /// The place that words on screen speak of, or null. Of several the one that stands first in the table: the rod rest in the camp, not the camp.
    public static string Named(string text)
    {
        foreach (var (word, place) in named)
        {
            int i = text.IndexOf(word, StringComparison.Ordinal);
            if (i == 0 || i > 0 && !char.IsLetter(text[i - 1])) return place; // only where a word begins: no 섬 in 어섬푸레
        }
        return null;
    }
}
