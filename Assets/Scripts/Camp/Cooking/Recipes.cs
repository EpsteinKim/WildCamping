using System;
using System.Collections.Generic;
using System.Linq;

/// The one table of all that hands can make, as the bench by the fire shows it (Workbench, WorkbenchPage). What is made better a step at a time comes from Gear.Steps: a line there stands here by itself, in the group Gear.In gives it.
public static class Recipes
{
    public enum Group { Tackle, Bait, Camp, Boat, Food, Stuff }
    public static readonly string[] Groups = { "낚시 도구", "미끼와 루어", "야영지", "배", "음식", "재료" };
    /// How it is begun: a step of the gear, a fly, a lure; or it is done elsewhere in the camp, at `where`.
    public enum Way { Gear, Fly, Lure, Marks, Elsewhere, Stuff, Print, Cloth, Band }

    public class Recipe
    {
        public Group group;
        public Way way;
        public string key, name, gain = "", hint = "", where; // key: of the drawing; hint: how it is learnt, or why it cannot be made though the stuff is there; where: a name of the guide's (Goals)
        public Food[] needs = Array.Empty<Food>();
        public int level, most;
        public bool learnt = true, can;
        public Food? lacks; // the first stuff there is too little of
        public Gear.Step step;
        public bool Finished => most > 0 && level == most;
    }

    public struct Now { public Func<Food, int> have; public List<Catch> all; public bool whittles; public int lures, flies; public bool ash, fire; public Carving.Cut? line; public string eaten; public FloatBook.Band band; } // whittles: there is a spare lure to take the hooks from; line: the whittled lure on the rod

    /// What can be made now first, then what lacks stuff, then what is not learnt yet, last what is as good as it gets.
    public static List<Recipe> Of(Group group, Now now) =>
        All(now).Where(r => r.group == group).OrderBy(r => r.can ? 0 : r.Finished ? 3 : r.learnt ? 1 : 2).ToList();

    static IEnumerable<Recipe> All(Now now)
    {
        foreach (var r in Lines(now))
        {
            if (Gear.Missing(r.needs, now.have) is { Count: > 0 } lacks) r.lacks = lacks[0].food;
            yield return r;
        }
    }

    static IEnumerable<Recipe> Lines(Now now)
    {
        bool Has(Food[] needs) => Gear.Missing(needs, now.have).Count == 0;
        foreach (Gear.Thing t in Enum.GetValues(typeof(Gear.Thing)))
        {
            if (Gear.Most(t) == 0) continue;
            var r = new Recipe { group = Gear.In(t), way = Way.Gear, key = t.ToString(), name = Gear.Name(t).Replace("배: ", ""), level = Gear.Level(t), most = Gear.Most(t) };
            if (Gear.Next(t) is { } step) (r.step, r.gain, r.needs, r.learnt, r.hint, r.can) = (step, Gear.Gain(t), step.needs, step.Learnt(now.all), step.wonder, step.Learnt(now.all) && Has(step.needs));
            else r.gain = Gear.Now(t);
            if (t == Gear.Thing.Rings && r.learnt && !r.Finished && Deeds.Next(now.all) is { } deed) r.gain = $"{Deeds.Words(deed)}, {Deeds.Thread(Deeds.Of(deed))} 실로 감는다. {r.gain}";
            yield return r;
        }
        var fly = new[] { Food.Feather, Food.Hair };
        yield return new() { group = Group.Bait, way = Way.Fly, key = "Fly", name = "플라이", gain = now.eaten != null ? $"{now.eaten}를 닮은 파리. 무엇을 낚았는지 수첩에 남는다" : $"물 위의 벌레를 닮은 파리 한 마리. 지금 {now.flies}마리", needs = fly, can = Has(fly) };
        var lure = new[] { Food.Twigs, now.have(Food.Feather) > 0 || now.have(Food.Hair) == 0 ? Food.Feather : Food.Hair };
        yield return new() { group = Group.Bait, way = Way.Lure, key = "Lure", name = "나무 루어", gain = $"빛깔과 모양을 골라 깎는 루어. 지금 {now.lures}개", needs = lure, can = Has(lure) && now.whittles, hint = now.whittles ? "" : "바늘을 쓸 여벌 루어가 둘 있어야 한다. 낚싯대 받침에서 루어를 새로 달면 채워진다" };
        if (now.lures > 0)
        {
            bool scratched = now.line is { } on && Carving.Scratched(on);
            var marks = new[] { scratched ? Food.Resin : Food.Coal };
            yield return new() { group = Group.Bait, way = Way.Marks, key = "Marks", name = "루어 무늬", needs = marks, can = Has(marks) && now.line != null, hint = now.line != null ? "" : "무늬를 넣을 깎은 루어를 먼저 낚싯대에 달아야 한다. 물가에서 휠로 바꿔 단다",
                gain = (scratched ? "검은 칠을 긁어 무늬를 내고 송진을 바른다" : "낚싯대에 단 깎은 루어에 숯으로 무늬를 그린다") + ". 보기 좋을 뿐 입질은 그대로다" };
        }
        // The first on what the tent's patching left over, the later ones on the trader's cloth.
        var fish = FishPrint.Next(now.all, Prints);
        bool hangs = FishPrint.Hung.Count > 0;
        var ink = fish == null ? Array.Empty<Food>() : hangs ? new[] { Food.Coal, Food.Sheet } : new[] { Food.Coal };
        yield return new() { group = Group.Camp, way = Way.Print, key = "Print", name = "물고기 탁본", needs = ink, can = fish != null && Has(ink),
            gain = fish is { } c ? $"{c.kind} {FishPrint.Long(c) * 100:0} cm를 {(hangs ? "" : "천막 깁고 남은 ")}천에 숯먹으로 찍어 천막 곁에 건다" : "낚은 물고기를 천에 숯먹으로 찍어 천막 곁에 건다",
            hint = fish != null ? "" : hangs ? "걸린 것보다 큰 물고기를 낚으면 다시 찍을 수 있다" : "25 cm가 넘는 물고기를 낚으면 찍을 수 있다. 놓아준 물고기도 된다" };
        var strip = DayCloth.Next(now.all);
        var open = DayCloth.Open;
        ink = strip == null ? Array.Empty<Food>() : open == null ? new[] { Food.Coal, Food.Cord } : new[] { Food.Coal }; // the cord to hang it by
        yield return new() { group = Group.Camp, way = Way.Cloth, key = "DayCloth", name = "물의 하루", level = open?.fish.Count ?? 0, most = DayCloth.Parts.Length, needs = ink, learnt = DayCloth.Known(now.all), can = strip != null && Has(ink),
            gain = strip is { } f ? $"{Beats.Of(f)}의 {DayCloth.Part(f.hours)} 칸에 {f.kind} {FishPrint.Long(f) * 100:0} cm를 찍는다. 한 물의 새벽, 저녁, 밤이 한 천에 모인다" : "한 물에서 새벽, 저녁, 밤에 낚은 물고기를 한 천에 모아 찍는다",
            hint = !DayCloth.Known(now.all) ? "사흘쯤 지내 보면 한 물의 하루를 천에 담고 싶을 것이다" : strip != null ? "" : open != null ? $"{open.reach}에서 {DayCloth.Words(DayCloth.Empty(open))}에 낚아 오면 빈 칸을 찍을 수 있다" : "새 물에서 새벽이나 저녁, 밤에 한 마리 낚으면 시작할 수 있다" };
        // One's own quill float: a band for the day's fish, five to a float.
        bool own = Gear.Level(Gear.Thing.Float) > 0;
        var paint = now.band == null || !own ? Array.Empty<Food>() : new[] { FloatBook.Brown(now.band) ? Food.Resin : Food.Coal };
        if (paint.Length > 0 && FloatBook.Full) paint = paint.Prepend(Food.Feather).ToArray(); // the quill of the new one
        yield return new() { group = Group.Tackle, way = Way.Band, key = "Band", name = "찌의 띠", level = FloatBook.Full && now.band != null ? 0 : FloatBook.Now.Count, most = FloatBook.Most, needs = paint, learnt = own, can = paint.Length > 0 && Has(paint),
            gain = now.band is { } b ? $"{(FloatBook.Full ? "다섯 줄이 찼으니 새 깃대 찌에 첫 띠를 두른다. " : "")}{b.kind}의 띠를 {(FloatBook.Brown(b) ? "송진" : "숯")}으로 두른다. 찌는 그대로 물에 선다" : "찌로 낚은 날마다 깃대 찌에 띠를 하나 두른다",
            hint = !own ? "깃대로 찌를 먼저 만들면 찌로 낚은 날마다 띠를 하나 두를 수 있다" : now.band != null ? "" : "찌로 한 마리 낚은 날 저녁에 띠를 하나 두를 수 있다" };
        foreach (var s in Gear.Stuffs)
        {
            var food = s.gives.Value;
            bool coal = food == Food.Coal, melts = food is Food.Oil or Food.Resin; // that is done at the edge of the fire (Melting)
            yield return new() { group = Group.Stuff, way = Way.Stuff, key = food.ToString(), name = Stuff.Name(food), step = s, needs = s.needs, learnt = s.Learnt(now.all), can = s.Learnt(now.all) && (coal ? now.ash : Has(s.needs) && (now.fire || !melts)),
                gain = $"{Uses(food)}에 든다. 지금 {now.have(food)}개, 한 번에 {s.many}개", hint = s.wonder != "" ? s.wonder : coal && !now.ash ? "모닥불이 다 타고 꺼지면 재 속에 숯이 남는다" : melts && !now.fire ? "불가에서 녹인다. 모닥불을 먼저 피울 것" : "" };
        }
        yield return new() { group = Group.Food, way = Way.Elsewhere, key = "Roast", name = "물고기 구이", gain = "언 몸이 바로 녹는다", hint = "타는 모닥불을 보고 E로 챙긴 물고기 굽기", where = "모닥불" };
        yield return new() { group = Group.Food, way = Way.Elsewhere, key = "Soup", name = "따뜻한 국", gain = "보온병에 담아 밤 물가에서 마신다", hint = "냄비에 물을 떠 불에 걸고, Tab으로 버섯을 골라 E로 넣기", where = "냄비" };
        yield return new() { group = Group.Food, way = Way.Elsewhere, key = "Dried", name = "말린 생선", gain = "밤 물가에서 먹으면 몸이 천천히 식는다", hint = "장대를 보고 E로 작은 물고기를 걸고, 하루 뒤에 걷기", where = "말리는 장대" };
        if (Gear.Level(Gear.Thing.Smoker) > 0) yield return new() { group = Group.Food, way = Way.Elsewhere, key = "Smoked", name = "훈제 생선", gain = "말린 생선보다 몸이 더 따뜻해지고, 상인도 더 쳐준다", hint = "훈연대를 보고 E로 작은 물고기를 걸고, E를 길게 눌러 불을 깔기", where = "훈연대" };
    }

    /// How many prints hang on the line.
    public const int Prints = 3;

    /// What a stuff goes into, of the things that still have a step to come.
    static string Uses(Food food) => string.Join(", ", Gear.Steps.Where(s => Array.IndexOf(s.needs, food) >= 0).Select(s => Gear.Name(s.thing).Replace("배: ", "")).Distinct().Take(4));

    /// Which page of the bench is open and what on it is picked out.
    public class Board
    {
        public Group group;
        public int at;
        public List<Recipe> rows = new();
        public string note; // stands on the sheet as long as it is open
        public Recipe Picked => rows.Count > 0 ? rows[at] : null;

        /// Opened at the first group with something to be made now.
        public Board(Now now)
        {
            foreach (Group g in Enum.GetValues(typeof(Group))) if (Of(g, now).Exists(r => r.can)) { group = g; break; }
            rows = Of(group, now);
        }
        public void Step(int by) { if (rows.Count > 0) at = ((at + by) % rows.Count + rows.Count) % rows.Count; }
        /// Opened where this stuff is made.
        public void Show(Food stuff, Now now) { (group, rows) = (Group.Stuff, Of(Group.Stuff, now)); at = Math.Max(0, rows.FindIndex(r => r.key == stuff.ToString())); }
        public void Turn(Now now) { group = (Group)(((int)group + 1) % Groups.Length); (at, rows) = (0, Of(group, now)); }
    }
}
