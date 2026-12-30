using System;
using System.Collections.Generic;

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
    }

    static readonly (Gear.Thing thing, Func<Now, bool> when, string words)[] things =
    {
        (Gear.Thing.Line, _ => true, "생선 조각으로 줄에 기름을 먹이면 찌와 루어가 더 멀리 날아간다"),
        (Gear.Thing.Reel, _ => true, "깃털로 릴에 기름을 치면 빈 찌를 더 빨리 거둔다"),
        (Gear.Thing.Lantern, _ => true, "마른 잔가지를 태운 재로 등불 유리를 닦으면 밤에 더 멀리 보인다"),
        (Gear.Thing.Float, _ => true, "새 깃대로 가늘고 가벼운 찌를 손수 만들 수 있다"),
        (Gear.Thing.Oar, _ => true, "노에 기름 먹인 가죽끈을 감으면 손이 미끄러지지 않아 배가 더 빨리 나간다"),
        (Gear.Thing.Cloth, s => s.full, "주머니에 천을 한 폭 이으면 네 개를 더 담는다"),
        (Gear.Thing.Rest, s => s.told("laid float"), "마른 잔가지 두 개로 받침을 깎아 두면 다른 물가에서도 낚싯대를 걸쳐 둔다"),
    };

    /// Under which it is kept that a thing has been spoken of. The line has the key it always had.
    public static string Key(Gear.Thing thing) => thing == Gear.Thing.Line ? "gear" : "craft " + thing;
    public static string Ready(Gear.Thing thing) => "ready " + thing;

    /// What is worth a line now, or a null key.
    public static (string key, string words) Next(Now s)
    {
        if (s.late >= 3 && s.floats && !s.told("laid float") && !s.told("bell"))
        {
            const string Why = "입질을 자꾸 놓친다면 방울에 맡겨 보세요. ";
            if (s.fork) return ("bell", Why + "찌를 던진 뒤, 물가에 꽂힌 받침 곁에서 F  낚싯대 걸치기");
            if (s.rests > 0) return ("bell", Why + "찌를 던진 뒤 F  받침 꽂고 낚싯대 걸치기");
            if (s.all.Count > 0) return ("bell", Why + "마른 잔가지 두 개면 모닥불 곁에서 낚싯대를 걸칠 받침을 깎습니다");
        }
        if (s.rack && s.ate && s.bag > 1 && s.small && !s.told("drying"))
            return ("drying", "물고기가 남는다. 작은 것은 모닥불 옆 장대를 보고 E로 걸어 하루 말리면, 불 없이 어디서든 먹습니다");
        // Not before the first meal, or a few fish let go: until then the corner leads from one thing to the next.
        if (!s.ate && s.all.Count < 3) return default;
        // All it takes is in the pouch: which key.
        foreach (var (thing, _, words) in things)
            if (Gear.Next(thing) is { } step && Gear.Level(thing) == 0 && !s.told(Ready(thing)))
                foreach (var food in step.needs) // the first that leads to this one and not to another it is good for
                    if (Gear.With(food, s.have, s.all) is { } made && made.thing == thing)
                        return (Ready(thing), words + $". 모닥불 곁에서 Tab  주머니를 펴고, 휠로 {Called(food)} 골라 F");
        foreach (var (thing, when, words) in things)
            if (Gear.Next(thing) is { } step && Gear.Level(thing) == 0 && step.Learnt(s.all) && !s.told(Key(thing)) && !s.told(Ready(thing)) && when(s))
                return (Key(thing), words + ".   N  수첩에 드는 것");
        if (!s.told("soup") && s.have(Food.Mushroom) + s.have(Food.Garlic) > 0)
            return ("soup", "버섯과 산마늘은 국거리다. 냄비에 물을 떠 모닥불에 걸고, 냄비를 보며 Tab  주머니에서 골라 E로 넣으세요");
        if (s.shore && s.floats && !s.told("chum") && !s.told("chum how") && s.have(Food.Worm) + s.have(Food.Caddis) + s.have(Food.Hopper) + s.have(Food.Scrap) >= 3)
            return ("chum how", "미끼가 넉넉하다. 물을 보며 Tab  주머니에서 미끼를 골라 F로 한 줌 뿌리면 물고기가 모입니다");
        return default;
    }

    static string Called(Food food) => food switch { Food.Scrap => "생선 조각을", Food.Feather => "새 깃털을", Food.Hair => "사슴 털을", _ => "마른 잔가지를" };
}
