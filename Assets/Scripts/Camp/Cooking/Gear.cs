using System;
using System.Collections.Generic;
using System.Linq;

/// The traveller's own gear made better by hand at the fire, a step at a time, from what fishing and the land give. A step once made stays; none makes a fish weaker, bite sooner or easier to strike.
public static class Gear
{
    public enum Thing { Line, Reel, Lantern, Float, Oar, Cloth, Rest, Seat, Crook, Hull, Cradle, Bowlamp }

    public readonly struct Step
    {
        public readonly Thing thing;
        public readonly string does, done, wonder; // on the key; when it is made; in the notebook while what it takes is not learnt
        public readonly Food[] needs;
        internal readonly Predicate<List<Catch>> learnt;
        internal Step(Thing thing, string does, string done, string wonder, Predicate<List<Catch>> learnt, params Food[] needs) =>
            (this.thing, this.does, this.done, this.wonder, this.learnt, this.needs) = (thing, does, done, wonder, learnt, needs);
        public bool Learnt(List<Catch> all) => learnt(all);
    }

    /// Those of one thing stand in the order they are made in.
    public static readonly Step[] Steps =
    {
        new(Thing.Line, "줄에 생선 기름 먹이기", "줄이 매끄러워졌다. 찌와 루어가 조금 더 멀리 날아간다", "한 마리 낚아 보면 줄 다루는 법이 보일 것이다", all => all.Count >= 1, Food.Scrap),
        new(Thing.Line, "줄에 기름 한 번 더 먹이기", "줄이 손가락에서 미끄러진다. 찌와 루어가 더 멀리 날아간다", "여러 물고기를 만나 보면 줄을 더 잘 알게 될 것이다", all => all.Select(c => c.kind).Distinct().Count() >= 5, Food.Scrap, Food.Scrap),
        new(Thing.Reel, "깃털로 릴에 기름칠하기", "릴이 가볍게 돈다. 빈 찌를 더 빨리 거둔다", "묵직한 물고기가 릴을 울려 보아야 안다", all => all.Exists(c => c.kg >= 0.5f), Food.Scrap, Food.Feather),
        new(Thing.Reel, "릴 속까지 기름칠하기", "릴이 소리 없이 돈다. 빈 찌를 훨씬 빨리 거둔다", "더 큰 물고기가 릴 속까지 울려 보아야 안다", all => all.Exists(c => c.kg >= 1.5f), Food.Scrap, Food.Scrap, Food.Feather),
        new(Thing.Lantern, "등불 유리를 재로 닦기", "그을음이 닦였다. 등불이 더 밝다", "밤낚시를 해 보면 등불이 아쉬울 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Twigs, Food.Twigs),
        new(Thing.Lantern, "등불 유리를 털로 윤내기", "유리가 없는 듯 맑다. 등불이 훨씬 밝다", "밤에 몇 번 더 낚아 보면 안다", all => all.Count(c => Openings.Night(c.hours)) >= 3, Food.Twigs, Food.Twigs, Food.Hair),
        new(Thing.Float, "깃대로 찌 만들기", "깃대로 찌를 만들었다. 가늘고 가벼운 찌다", "입이 작은 물고기를 만나 보면 안다", all => all.Exists(c => c.kind is "피라미" or "빙어" or "붕어"), Food.Feather, Food.Feather, Food.Hair),
        new(Thing.Oar, "노에 감을 가죽끈에 기름 먹이기", "가죽끈이 부드러워졌다. 노 손잡이에 감아 두면 손이 미끄러지지 않아 배가 더 빨리 나간다", "배를 저어 호수 한가운데서 낚아 보면 손잡이가 아쉬울 것이다", all => all.Exists(c => c.where == "호수 한가운데"), Food.Hair, Food.Scrap),
        new(Thing.Oar, "노를 길게 잇고 노받이 자리에 가죽 감기", "노가 길어졌다. 노받이에 닿는 자리에도 가죽을 감아, 한 번 저을 때마다 배가 더 멀리 나간다", "배에서 두 마리쯤 낚고 나면 노가 짧게 느껴질 것이다", all => all.Count(Afloat) >= 2, Food.Twigs, Food.Twigs, Food.Hair, Food.Scrap),
        new(Thing.Cloth, "주머니에 천 한 폭 잇기", "털실로 천을 이어 붙였다. 주머니에 네 개를 더 담는다", "열 마리쯤 낚고 나면 주머니가 좁을 것이다", all => all.Count >= 10, Food.Hair, Food.Hair, Food.Feather),
        // Three alike: as many as are made can stand at three waters (Rests).
        new(Thing.Rest, "다른 물가에서도 찌낚싯대를 걸쳐 둘 받침 만들기", "낚싯대 받침을 만들었다. 물가에서 줄을 던져 놓고 F를 누르면 받침을 꽂고 낚싯대를 걸쳐 둡니다", "한 마리 낚아 보면 다른 물가에서도 찌낚싯대를 걸쳐 두고 싶을 것이다", all => all.Count >= 1, Food.Twigs, Food.Twigs),
        new(Thing.Rest, "두 번째 낚싯대 받침 만들기", "받침이 하나 더 생겼다. 다른 물가에도 꽂아 둘 수 있다", "", all => all.Count >= 1, Food.Twigs, Food.Twigs),
        new(Thing.Rest, "세 번째 낚싯대 받침 만들기", "받침이 셋이 되었다. 이만하면 넉넉하다", "", all => all.Count >= 1, Food.Twigs, Food.Twigs),
        // Both belong to the seat one carries to the water (Stool).
        new(Thing.Seat, "통나무 자리에 깔 털 방석 만들기", "털 방석을 만들었다. 물가의 통나무에 깔고 앉으면 밤에도 몸이 천천히 식는다", "밤 물가에서 낚아 보면 통나무가 차고 딱딱할 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Hair, Food.Hair, Food.Hair),
        new(Thing.Crook, "통나무 자리 곁에 세울 등불 걸이 만들기", "등불 걸이를 만들었다. 물가 자리 곁에 서 있으니, 등불을 들고 다가가 E로 거세요", "밤 물가에서 낚아 보면 낚싯대 끝이 어두울 것이다", all => all.Exists(c => Openings.Night(c.hours)), Food.Twigs, Food.Twigs, Food.Hair),
        // On the boat, and seen there (Boat.Dress).
        new(Thing.Hull, "배 바닥 긁고 송진과 기름 먹이기", "배 바닥을 긁어 내고 송진과 기름을 먹였다. 물이 덜 붙어 배가 훨씬 빨리 나간다", "배에서 낚아 보면 바닥에 낀 물때가 배를 붙드는 것을 알게 된다", all => all.Exists(Afloat), Food.Twigs, Food.Twigs, Food.Twigs, Food.Scrap),
        new(Thing.Cradle, "뱃전에 묶을 낚싯대 걸이 만들기", "낚싯대 걸이를 만들어 뱃머리 오른쪽에 묶었다. 배에서 찌를 던져 놓고 F를 누르면 낚싯대를 걸쳐 둡니다", "배에서 낚아 보면 낚싯대를 내려놓을 데가 아쉬울 것이다", all => all.Exists(Afloat), Food.Twigs, Food.Twigs),
        new(Thing.Bowlamp, "뱃머리에 세울 등불 장대 만들기", "등불 장대를 만들어 뱃머리에 세웠다. 등불을 들고 배에 타면 장대에 걸립니다", "배에서 낚아 보고 밤 물가에도 서 보면 뱃머리가 어두울 것이다", all => all.Exists(Afloat) && all.Exists(c => Openings.Night(c.hours)), Food.Twigs, Food.Twigs, Food.Hair),
    };
    static bool Afloat(Catch c) => c.where is "호수 한가운데" or "섬";

    static int[] levels = new int[Enum.GetValues(typeof(Thing)).Length];
    public static event Action Changed;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => (levels, Changed) = (new int[levels.Length], null);

    public static List<int> Kept() => levels.ToList();
    public static void Restore(List<int> list)
    {
        for (int i = 0; i < levels.Length; i++) levels[i] = list != null && i < list.Count ? Math.Clamp(list[i], 0, Steps.Count(s => (int)s.thing == i)) : 0;
        Changed?.Invoke();
    }

    public static int Level(Thing thing) => levels[(int)thing];
    /// The next step of a thing, null when it is as good as it gets.
    public static Step? Next(Thing thing) { foreach (var s in Steps.Where(s => s.thing == thing).Skip(Level(thing))) return s; return null; }
    public static void Made(Thing thing) { if (Next(thing) != null) { levels[(int)thing]++; Changed?.Invoke(); } }

    /// What can be made now with this in it, null for nothing.
    public static Step? With(Food food, Func<Food, int> have, List<Catch> all)
    {
        // Those of the seat first: they take more of the same stuff, and the simpler things would use it up for ever.
        foreach (Thing t in Enum.GetValues(typeof(Thing)).Cast<Thing>().OrderByDescending(t => t >= Thing.Seat)) if (Next(t) is { } s && Array.IndexOf(s.needs, food) >= 0 && s.Learnt(all) && Missing(s.needs, have).Count == 0) return s;
        return null;
    }

    public static List<(Food food, int many)> Missing(Food[] needs, Func<Food, int> have) =>
        needs.GroupBy(f => f).Select(g => (g.Key, g.Count() - have(g.Key))).Where(m => m.Item2 > 0).ToList();

    /// Speed of the longest throw, for a reach 6 and 12 in a hundred further. Up to a load of 1.5 s nothing changes, so that the hand need not learn the near throws anew.
    public static float Throw(float load) => 1 + 0.045f * Level(Thing.Line) * Math.Clamp((load - 1.5f) / 0.1f, 0, 1);
    /// Metres a second an empty float is wound home at.
    public static float Home => 2.8f + 0.5f * Level(Thing.Reel);
    /// Turns of the crank a second for a line coming in so fast: 70 cm a turn, more of it once the hand cannot go round quicker.
    public static float Turns(float speed) => Math.Min(speed / 0.7f, 4.3f);
    /// Times the lantern's strength. The nearby ground stays as bright and the ring of light grows with the cube root, 14 and 26 in a hundred wider (Lantern.Slope):
    /// merely brighter, the eye took it back at once and nothing was seen of it.
    public static float Light => 1 + 0.5f * Level(Thing.Lantern);

    /// Times the slip of the blades in a stroke (HullSim.Firm): hands that do not slide pull harder, and the boat goes some 5 in a hundred faster; on oars a hand longer 12.
    public static float Row => Level(Thing.Oar) switch { 0 => 1, 1 => 1.07f, _ => 1.17f };
    /// The share of the water's drag left on the hull (HullSim.Rough): scraped and tarred it goes 15 in a hundred faster.
    public static float Drag => Level(Thing.Hull) > 0 ? 0.7f : 1;
    /// How many things the pouch's cloth holds.
    public static int Room => 12 + 4 * Level(Thing.Cloth);

    static string Where(Food food) => food switch { Food.Scrap => "챙긴 물고기에서 생선 조각", Food.Feather => "물가에서 새 깃털", Food.Hair => "숲의 낮은 가지에서 사슴 털", _ => "숲에서 마른 잔가지" };

    /// The notebook's line: what it is, and that it can be made now or what is missing and where that lies.
    public static string Says(string does, Food[] needs, Func<Food, int> have) => Missing(needs, have) is { Count: > 0 } lacks
        ? $"{does}. 모자란 것: {string.Join(", ", lacks.Select(m => $"{Where(m.food)}{(m.many > 1 ? $" {m.many}개" : "")}"))}."
        : $"{does}. 모닥불 곁에서 지금 할 수 있다.";

    public static string Line(Thing thing, Func<Food, int> have, List<Catch> all) => Next(thing) is not { } s ? "더 손볼 데가 없다." : s.Learnt(all) ? Says(s.does, s.needs, have) : s.wonder + ".";
}
