using System;
using System.Collections.Generic;
using System.Linq;

/// When a thing one can make or improve is first spoken of: once each, at the moment it would help, one at a time (Guide.Crafting asks). What it takes stands in the notebook (Gear.Line).
public static class Crafts
{
    public struct Now
    {
        public List<Catch> all;
        public Func<Food, int> have;
        public Func<string, bool> told;
        public int late;      // bites struck at too late since the last fish
        public bool floats;   // the float rod is in the hand
        public bool fork;     // a forked stick stands in the bank near by
        public int rests;     // peeled ones carried
        public bool ate, shore, rack; // eaten before; on foot by water one can cast into; there is a pole to dry fish on
        public int bag;       // fish kept
        public bool small;    // one of them dries in a day
        public bool full;     // the pouch
        public bool vigil;    // this night one is to sit at the water for a fish, and one is still in the camp with an empty thermos
        public bool evening;  // of a later day, and no rod was ever laid down: the seat, the pad and the night's meal all begin with that
        public bool nap;      // noon, by the bed
        public bool stool;    // by the block with a round to spare, a rod has been laid down before, and there is no seat of one's own yet
        public int day;       // of the journey, the first 0
        public int part;      // of that day, as PartOf has them
        public bool first;    // the evening of the arrival, before the first sleep: supper, lantern and bed are enough
        public FloatBook.Band band; // to be painted now
        public bool whittle;  // the lure rod is carried, no lure carved yet, and all it takes is there
    }

    static readonly (Gear.Thing thing, Func<Now, bool> when, string words)[] things =
    {
        // In the order in which they help: what one meets on the first days before what the boat and the nights ask for, what is only to be looked at last.
        (Gear.Thing.Line, _ => true, "줄에 기름을 먹이면 더 멀리 던집니다"),
        (Gear.Thing.Cloth, s => s.full, "주머니에 천을 이으면 네 개를 더 담습니다"),
        (Gear.Thing.Rest, s => s.told("laid float"), "받침을 깎으면 다른 물가에서도 낚싯대를 걸칩니다"),
        (Gear.Thing.Lantern, _ => true, "등불 유리를 재로 닦으면 밤에 더 멀리 보입니다"),
        (Gear.Thing.Trap, _ => true, "통발을 엮어 저녁에 담그면 아침에 피라미가 듭니다"),
        (Gear.Thing.Bell, s => s.told("laid float"), "받침에 방울을 달면 더 멀리서도 들립니다"),
        (Gear.Thing.Seat, s => s.told("seat set"), "통나무에 털 방석을 깔면 밤 물가에서 덜 춥습니다"),
        (Gear.Thing.Crook, s => s.told("seat set"), "자리 곁에 등불을 높이 걸면 낚싯대 끝이 보입니다"),
        (Gear.Thing.Grip, _ => true, "손잡이에 끈을 감으면 빈 찌를 빨리 거둡니다"),
        (Gear.Thing.Rack, s => s.told("drying"), "가로대를 묶으면 생선을 여섯 마리 말립니다"),
        (Gear.Thing.Hull, _ => true, "배 바닥에 송진을 먹이면 배가 훨씬 빨리 나갑니다"),
        (Gear.Thing.Cradle, _ => true, "뱃전에 걸이를 묶으면 배에서도 낚싯대를 걸쳐 둡니다"),
        (Gear.Thing.Reel, _ => true, "릴에 기름을 치면 빈 찌를 더 빨리 거둡니다"),
        (Gear.Thing.Oar, _ => true, "노에 가죽끈을 감으면 배가 더 빨리 나갑니다"),
        (Gear.Thing.Loops, _ => true, "주머니에 고리를 달면 미끼를 빨리 꿥니다"),
        (Gear.Thing.Smoker, _ => true, "훈연대를 세우면 상인이 값을 더 치는 생선이 됩니다"),
        (Gear.Thing.Wall, _ => true, "불 뒤에 통나무 벽을 세우면 몸이 더 빨리 녹습니다"),
        (Gear.Thing.Bowlamp, _ => true, "뱃머리 장대에 등불을 걸면 밤 뱃길이 밝습니다"),
        (Gear.Thing.Float, _ => true, "깃대로 가늘고 가벼운 찌를 손수 만들 수 있습니다"),
        (Gear.Thing.Spoon, s => s.told("soup"), "국을 떠먹을 숟가락을 새로 깎을 수 있습니다"),
        (Gear.Thing.Sign, _ => true, "손잡이에 숯으로 물고기를 새겨 둘 수 있습니다"),
        (Gear.Thing.Woodfish, _ => true, "작업대에 세울 나무 물고기를 깎을 수 있습니다"),
        (Gear.Thing.Hoop, _ => true, "버들로 고리를 엮으면 물에 띄우고 던지기를 익힙니다"),
        (Gear.Thing.Window, _ => true, "바닥에 유리를 댄 창경을 짜면 배에서 물속이 보입니다"),
        (Gear.Thing.Disgorger, _ => true, "깊이 걸린 바늘을 빼 줄 바늘빼기를 깎을 수 있습니다"),
        (Gear.Thing.Plumb, _ => true, "수심추를 부으면 창경이 닿지 않는 데도 깊이를 잽니다"),
        (Gear.Thing.Rings, _ => true, "물의 하루나 늙은 놈을 낚싯대에 실 고리로 남깁니다"),
    };

    /// Under which it is kept that a thing has been spoken of. The line has the key it always had.
    public static string Key(Gear.Thing thing) => thing == Gear.Thing.Line ? "gear" : "craft " + thing;
    public static string Ready(Gear.Thing thing) => "ready " + thing;
    /// Under which it is kept that something to be made now has been spoken of that day: once is enough, the notebook shows all of it.
    public static string Today(int day) => "ready day " + day;
    /// Morning, midday, evening: in each one new thing is named.
    public static int PartOf(float hour) => hour < 11 ? 0 : hour < 17 ? 1 : 2;
    static string Named(int day, int part) => $"new day {day} {part}";
    /// What to keep besides the key itself once a line has been told.
    public static IEnumerable<string> Marks(string key, int day, int part)
    {
        if (key.StartsWith("ready ") || key is "float page" or "water page") yield return Today(day);
        if (key.StartsWith("ready ") || key.StartsWith("craft ") || key is "gear" or "day cloth") yield return Named(day, part);
    }

    /// The first morning has the bait, the trader and the brook's rod; and a fish hung up to dry is not there to barter. What can wait does, till the trader has had one or evening comes.
    static bool Errands(Now s) => s.day == 1 && s.part < 2 && !s.told("trader");

    /// What is worth a line now, or a null key.
    public static (string key, string words) Next(Now s)
    {
        if (s.late >= 3 && s.floats && !s.told("laid float") && !s.told("bell"))
        {
            const string Why = "입질을 자꾸 놓치면 방울에 맡기세요. ";
            if (s.fork) return ("bell", Why + "찌를 던지고, 물가에 꽂힌 받침 곁에서 F를 누르세요");
            if (s.rests > 0) return ("bell", Why + "찌를 던지고 F를 누르면 받침에 걸칩니다");
            if (s.all.Count > 0) return ("bell", Why + "마른 잔가지 두 개로 불가의 작업대에서 받침을 만드세요");
        }
        if (s.evening && s.floats && s.fork && !s.told("bell"))
            return ("bell", "저녁에는 방울에 맡기고 쉬어도 됩니다. 찌를 던지고, 물가에 꽂힌 받침 곁에서 F를 누르세요");
        if (s.nap && !s.told("nap"))
            return ("nap", "한낮에는 입질이 뜸합니다. 침낭을 보고 E를 누르면 저녁까지 쉴 수 있습니다");
        if (s.vigil && !s.told("vigil"))
            return ("vigil", "밤 물가는 쌀쌀합니다. 국이나 차를 끓여 T로 보온병에 담아 가면 기다리며 마십니다");
        if (s.stool && !s.told("stool"))
            return ("stool", "물가에 앉아서 방울을 기다릴 수 있습니다. 도끼 곁의 통나무를 보고 F로 드세요");
        if (s.first) return default;
        if (!Errands(s) && s.rack && s.ate && s.bag > 1 && s.small && !s.told("drying"))
            return ("drying", "작은 물고기를 말리면 밤 물가에서 먹기 좋습니다. 모닥불 옆 장대를 보고 E로 거세요");
        // Not before the first meal, or a few fish let go: until then the corner leads from one thing to the next.
        if (!s.ate && s.all.Count < 3) return default;
        if (s.whittle && !s.told("whittle")) return ("whittle", "잔가지로 루어를 깎을 수 있습니다. 불가의 작업대를 보고 E를 누르세요");
        bool quiet = s.told(Today(s.day));
        // All it takes is in the pouch: which key.
        if (!quiet) foreach (var (thing, when, words) in things)
            if (Gear.Next(thing) is { } step && Gear.Level(thing) == 0 && !s.told(Ready(thing)) && (when(s) || thing is Gear.Thing.Rest or Gear.Thing.Cloth)) // no pad for a seat one does not have
                foreach (var food in step.needs) // the first that leads to this one and not to another it is good for
                    if (Gear.With(food, s.have, s.all) is { } made && made.thing == thing)
                        return (Ready(thing), words + ". " + How);
        // The next step of what is made already, once its stuff is there too. The second and third rest say nothing new.
        if (!quiet) foreach (var (thing, _, _) in things)
            if (thing != Gear.Thing.Rest && Gear.Level(thing) > 0 && Gear.Next(thing) is { } more && !s.told(Ready(thing) + Gear.Level(thing)))
                foreach (var food in more.needs)
                    if (Gear.With(food, s.have, s.all) is { } made && made.thing == thing)
                        return (Ready(thing) + Gear.Level(thing), more.does + "도 할 수 있습니다. " + How);
        // All that was told once and never made: once a day from the second on.
        if (!quiet && s.day > 0 && Gear.Can(s.have, s.all) is { Count: > 0 } can)
            return (Today(s.day), $"지금 {Gear.Name(can[0].thing)} 손보기를 할 수 있습니다. 작업대를 보고 E를 누르세요");
        // From the third day there is something to go after for days on end.
        if (!quiet && !s.told("day cloth") && DayCloth.All.Count == 0 && DayCloth.Next(s.all) is { } begins)
            return ("day cloth", $"{Beats.Of(begins)}의 새벽, 저녁, 밤을 한 천에 찍어 걸 수 있습니다. 불가의 작업대를 보고 E를 누르세요");
        // One at a time: fourteen were named within forty minutes of the second day, and none after. The next comes when all that was named is made, else in the next part of the day.
        bool waits = s.told(Named(s.day, s.part)) && Array.Exists(things, t => Gear.Level(t.thing) == 0 && (s.told(Key(t.thing)) || s.told(Ready(t.thing))));
        if (!waits) foreach (var (thing, when, words) in things)
            if (Gear.Next(thing) is { } step && Gear.Level(thing) == 0 && step.Learnt(s.all) && !s.told(Key(thing)) && !s.told(Ready(thing)) && when(s))
                return (Key(thing), words + ". 필요한 것은 N을 눌러 수첩에서 보세요");
        // The evening's own work, on every day that showed something: when all else is made this is what is left to do by the fire.
        if (!quiet && s.part == 2 && s.day > 1 && s.have(Food.Feather) > 0 && s.have(Food.Hair) > 0 && FlyBook.Fresh(s.all, s.day * 24 + 23.99) is { } fresh)
            return (Today(s.day), $"{FlyBook.Eaten(fresh)}를 닮은 파리를 불가의 작업대에서 맬 수 있습니다");
        if (!quiet && s.part == 2 && s.band is { } band && Gear.Level(Gear.Thing.Float) > 0 && s.have(FloatBook.Brown(band) ? Food.Resin : Food.Coal) > 0 && (!FloatBook.Full || s.have(Food.Feather) > 0))
            return (Today(s.day), $"{band.kind}의 띠를 깃대 찌에 두를 수 있습니다. 불가의 작업대를 보고 E를 누르세요");
        // The page that shows what the float said, once, on an evening after such a fish.
        if (!quiet && s.part == 2 && !s.told("float page") && FloatBook.Told(s.all).Count > 0)
            return ("float page", "낚을 때 찌가 어떻게 움직였는지 수첩에 그려 두었습니다. N을 눌러 넘겨 보세요");
        // The places drawn from above, once, when three fish of one place lie on its page.
        if (!quiet && s.part == 2 && !s.told("water page") && s.all.FindAll(Spots.Noted).GroupBy(Beats.Of).Any(g => g.Key != null && g.Count() > 2))
            return ("water page", "낚은 자리마다 수첩의 물가 그림에 물고기를 그려 두었습니다. N을 눌러 넘겨 보세요");
        // What the rest is bound with is made at the bench too.
        if (!s.told("cord") && s.all.Count > 1 && s.have(Food.Hair) > 1 && s.have(Food.Cord) == 0 && Stuff.Times(Food.Cord) == 0)
            return ("cord", "사슴 털로 노끈을 꼬면 쓸 데가 많습니다. 불가의 작업대를 보고 E를 누르세요");
        if (!s.told("soup") && s.have(Food.Mushroom) + s.have(Food.Garlic) > 0)
            return ("soup", "버섯과 산마늘은 국거리입니다. 냄비에 물을 떠 불에 걸고, Tab으로 골라 E로 넣으세요");
        if (!Errands(s) && !(s.day == 1 && s.part == 0) && s.shore && s.floats && !s.told("chum") && !s.told("chum how") && s.have(Food.Worm) + s.have(Food.Caddis) + s.have(Food.Hopper) + s.have(Food.Scrap) >= 3)
            return ("chum how", "미끼를 뿌리면 물고기가 모입니다. 물을 보며 Tab으로 미끼를 골라 F를 누르세요");
        if (!s.told("print") && s.have(Food.Coal) > 0 && FishPrint.Hung.Count == 0 && FishPrint.Next(s.all) != null)
            return ("print", "큰 물고기는 숯으로 천에 찍어 걸어 둘 수 있습니다. 불가의 작업대를 보고 E를 누르세요");
        return default;
    }

    const string How = "불가의 작업대를 보고 E를 누르세요";

    /// The pouch is full: what there is most of that can be got rid of, and how. Feather and hair go into the box at the bench, a walk away, so they are named last.
    public static string Full(IReadOnlyList<Food> bag)
    {
        const string Is = "주머니가 가득 찼습니다. ";
        int Many(Food food) { int n = 0; foreach (var f in bag) if (f == food) n++; return n; }
        var most = Food.Feather;
        int many = 0;
        foreach (var f in bag) if (f is not (Food.Feather or Food.Hair) && Many(f) is var n && n > many) (most, many) = (f, n);
        if (many == 0) return Is + "깃털과 사슴 털은 작업대를 보고 상자에 넣을 수 있습니다";
        return Is + most switch
        {
            Food.Twigs => "잔가지는 모닥불에 넣어 덜 수 있습니다", Food.Mushroom or Food.Garlic => "국거리는 냄비에 넣어 덜 수 있습니다",
            Food.Berries or Food.Dried or Food.Smoked => "먹을 것은 Tab으로 펴 E로 드세요", _ => "미끼는 물을 보며 F로 던져 덜 수 있습니다",
        };
    }

    /// Why something cannot be taken up yet, and which key helps.
    public static string First(string down) => down == null ? "먼저 하던 일을 마치세요" : $"먼저 손에 든 것을 {down} 내려놓으세요";

    /// The bell of the rod on its rest: first what frees the hands, for the take lasts a second or two.
    /// `now`: it has the bait already, and will let go of it in a few seconds; the catfish gives no warning before. `near`: the rod is within reach.
    public static string Bells(string side, string down, bool now = false, bool near = false) =>
        now ? $"{(down == null ? "" : down + " 내려놓고 ")}{side}의 낚싯대로! 방울이 세게 울린다. {(near ? "지금 왼쪽 버튼으로" : "뛰어가 왼쪽 버튼으로")} 챕니다"
        : down == null ? side + "에서 방울이 톡톡 울린다. " + (near ? "" : "낚싯대로 돌아가, ") + "세게 울리면 왼쪽 버튼으로 챕니다"
        : $"{down} 내려놓고 {side}의 낚싯대로! 방울이 세게 울리면 왼쪽 버튼으로 챕니다";
}
