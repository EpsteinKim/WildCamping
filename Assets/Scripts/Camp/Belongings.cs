using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

/// All one has, on one sheet (I; the cross held down on a pad): what is in the pouch, the tackle, what lies in camp, and the gear that was made. E takes what is picked out into the hand where that can be done at once.
/// It only shows what others keep and holds nothing itself, so there is nothing to save.
public class Belongings : HeldPage
{
    public enum Group { Pouch, Tackle, Camp, Gear }
    public static readonly string[] Groups = { "주머니", "낚시", "살림", "장비" };

    public class Thing
    {
        public string key, name, many, says, does; // the drawing; how many; what it is for; what E does, null for nothing
        public int level, most; // steps of the gear
        public Action act;
    }

    Pouch pouch;
    Angler angler;
    Rods rods;
    Action begun; // done when the sheet is away

    public Group At { get; private set; }
    public int Row { get; private set; }
    public List<Thing> Rows { get; private set; } = new();
    public Thing Picked => Row < Rows.Count ? Rows[Row] : null;
    /// Under the rows: how full the pouch is, where the rest lies.
    public string Note { get; private set; } = "";

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler, rods) = (GetComponent<Pouch>(), GetComponent<Angler>(), GetComponent<Rods>());
    }

    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }
    public override void Tick(float dt, Press press)
    {
        if (!Open && notebook && pouch && Cursor.lockState == CursorLockMode.Locked && Controls.Pressed(Key.I) && GetComponent<Journal>().Free()) Look(At);
    }

    public void Look(Group group)
    {
        begun = null;
        Hint.Done("belongings");
        Fill(group);
        Raise();
    }

    public void Fill(Group group)
    {
        (At, Row) = (group, 0);
        Rows = (group switch { Group.Pouch => InPouch(), Group.Tackle => OfTackle(), Group.Camp => InCamp(), _ => OfGear() }).ToList();
        Note = group switch
        {
            Group.Pouch => $"{Gear.Room}칸 가운데 {Gear.Room - pouch.Free}칸이 찼다",
            Group.Camp => "작업대 곁 상자와 짐 속에 있다" + (Trade.Tally > 0 ? $". 상인 장부에 {Trade.Tally}푼" : ""),
            Group.Gear => "작업대에서 더 손볼 수 있다",
            _ => "",
        };
    }

    IEnumerable<Thing> InPouch()
    {
        for (var f = Food.Mushroom; f <= Food.Smoked; f++)
        {
            var food = f;
            int n = pouch.Carried(food);
            if (n > 0) yield return new() { key = $"{food}", name = Pouch.Name(food), many = $"{n}", says = For(food), does = "주머니 펴서 꺼내기", act = () => pouch.Show(food) };
        }
        foreach (var kind in camper.Bag.GroupBy(f => f.kind))
            yield return new() { key = "Kept", name = string.IsNullOrEmpty(kind.Key) ? "물고기" : kind.Key, many = $"{kind.Count()}마리", says = $"챙긴 물고기다. 가장 큰 것은 {Angler.Weight(kind.Max(f => f.kg))}. 모닥불에서 굽거나 상인에게 넘긴다. 칸은 차지하지 않는다." };
    }

    IEnumerable<Thing> OfTackle()
    {
        string[] names = { "찌낚싯대", "플라이 낚싯대", "루어 낚싯대" }, says = { "찌와 미끼를 띄우고 입질을 기다린다.", "가벼운 플라이를 물 위에 살며시 얹는다.", "루어를 던지고 감아서 물고기를 부른다." }; // as in Tackle
        int hand = (int)angler.Way;
        yield return new() { key = Drawing(hand), name = names[hand], many = "손에", says = says[hand] };
        if (rods && rods.Slung >= 0) yield return new() { key = Drawing(rods.Slung), name = names[rods.Slung], many = "등에", says = says[rods.Slung], does = "바꿔 들기", act = () => StartCoroutine(Change()) };
        yield return new() { key = "Lure", name = "여벌 루어", many = $"{angler.Spares}", says = angler.Spares > 0 ? "루어를 잃으면 휠을 굴려 새로 단다." : "다 썼다. 야영지의 낚싯대 받침에서 채운다." };
        for (int i = 0; i < Carving.All.Count; i++)
            if (Carving.There(i)) yield return new() { key = "Lure", name = "깎은 루어", many = angler.Carved == i ? "줄에" : "", says = Carving.Line(i, Angler.Catches) };
        for (int i = 0; i < angler.Tied.Count; i++)
        {
            int fly = i;
            yield return new() { key = "Fly", name = angler.TiedName(i), many = angler.Pattern == 3 + i ? "줄에" : "", says = "손수 맨 플라이다. 플라이 낚싯대에 단다.", does = "주머니 펴서 꺼내기", act = () => pouch.ShowFly(fly) };
        }
        if (TryGetComponent<Rests>(out var rests) && rests.Carried > 0) yield return new() { key = "Rest", name = "낚싯대 받침", many = $"{rests.Carried}", says = "찌를 던져 놓고 F로 낚싯대를 걸쳐 둔다." };
        if (Trade.Have(Ware.Glasses) > 0) yield return new() { key = "Glasses", name = "편광 안경", many = Trade.Worn ? "씀" : "", says = "낮에 물속이 더 또렷이 보인다. 길에서는 G로 쓰고 벗는다.", does = Trade.Worn ? "벗기" : "쓰기", act = GetComponent<Trader>().Wear };
    }

    IEnumerable<Thing> InCamp()
    {
        foreach (Food food in Enum.GetValues(typeof(Food)))
            if ((Stuff.Is(food) || Stuff.Takes(food)) && Stuff.Have(food) is > 0 and var n) yield return new() { key = $"{food}", name = Pouch.Name(food), many = $"{n}", says = For(food) };
        foreach (var good in Trade.Goods)
            if (good.ware is Ware.Tea or Ware.Salt or Ware.Blanket && Trade.Have(good.ware) is > 0 and var n) yield return new() { key = $"{good.ware}", name = good.Name, many = good.ware == Ware.Blanket ? "" : $"{n}번", says = Does(good.ware) };
        if (TryGetComponent<Flask>(out var flask) && flask.Left > 0) yield return new() { key = "Flask", name = "보온병", many = $"{flask.Left}잔", says = (flask.Soup ? "국이" : "차가") + " 들어 있다. T로 따라 마시면 몸이 녹는다." };
    }

    static string Drawing(int rod) => rod == (int)Tackle.Fly ? "FlyRod" : "Rod";

    /// The rod comes back into the hand a moment after the sheet is away; before that Rods.Swap says that the line is out.
    IEnumerator Change()
    {
        for (float t = 0; !angler.isActiveAndEnabled && t < 2; t += Time.deltaTime) yield return null;
        rods.Swap();
    }

    static string Does(Ware ware) => ware switch { Ware.Tea => "물을 끓이면 차가 된다.", Ware.Salt => "장대에 거는 생선이 반나절에 마른다.", _ => "앉으면 무릎에 덮는다. 몸이 천천히 식는다." };

    IEnumerable<Thing> OfGear()
    {
        foreach (Gear.Thing thing in Enum.GetValues(typeof(Gear.Thing)))
            if (Gear.Level(thing) is > 0 and var level)
                yield return new() { key = $"{thing}", name = Gear.Name(thing), many = "", level = level, most = Gear.Most(thing), says = Gear.Next(thing) == null ? Gear.Now(thing) + "." : $"{level}번 손보았다. 한 번 더 손보면: {Gear.Gain(thing)}." };
    }

    /// What a thing is good for, and what of the next steps of the gear asks for it.
    string For(Food food)
    {
        string use = food switch
        {
            Food.Mushroom or Food.Garlic or Food.Fish => "냄비나 돌판에 넣어 익힌다.", Food.Berries => "그대로 먹거나 냄비에 넣는다.", Food.Twigs => "장작 밑에 넣으면 불이 산다. 루어도 깎는다.",
            Food.Caddis or Food.Worm or Food.Hopper or Food.Scrap => "미끼다. 바늘에 꿰거나 한 줌 던진다.", Food.Feather or Food.Hair => "깃털과 사슴 털로 모닥불 곁에서 플라이를 맨다.",
            Food.Dried or Food.Smoked => "밤 물가에서 뜯어 먹으면 몸이 천천히 식는다.", 
            // What the stuff itself is good for, true before any step is known: the steps that are learnt are named after it, the others not.
            Food.Cord => "가늘고 질겨서 묶고 감는 데 쓴다.", Food.Oil => "나무에 먹이면 물이 덜 배고, 쇠에 바르면 녹이 덜 슨다.", Food.Coal => "가루를 내어 검은 무늬를 그리고 물고기를 천에 찍는다.",
            Food.Resin => "녹여 바르면 굳어서 물을 막고 실을 붙든다.", Food.Leather => "질기고 덜 미끄러워 손이 닿는 데에 감거나 댄다.", Food.Tar => "나무 틈에 발라 물이 새지 않게 한다.",
            Food.Brass => "녹이 잘 슬지 않아 물가에서 쓰는 것에 끼우거나 단다.", Food.Nails => "나무에 박아 단단히 붙든다.", Food.Thread => "낚싯대에 고리로 감거나 천을 꿰맨다.",
            Food.Sheet => "물고기를 찍어 걸거나 천에 덧대어 꿰맨다.", Food.Wick => "등불 심지가 낡으면 갈아 끼운다.", Food.Glass => "등불 유리가 흐려지면 갈아 끼운다.",
            Food.Pane => "납작하고 맑아 나무 틀에 끼워 쓴다.", Food.Lead => "무거워 물에 잘 가라앉고, 불에 쉽게 녹는다.", _ => "만들 때 쓰는 재료다.",
        };
        var steps = ((Gear.Thing[])Enum.GetValues(typeof(Gear.Thing))).Where(t => Gear.Next(t) is { } s && s.Learnt(Angler.Catches) && s.needs.Contains(food)).Select(Gear.Name).Take(3).ToList();
        return use + (steps.Count > 0 ? $" 지금 들어갈 데: {string.Join(", ", steps)}." : "");
    }

    protected override void Write(LastPage paper, VisualElement root) => WorkbenchPage.Draw(paper, root, this);

    protected override void Keys() => Read(Controls.Step, Controls.LeftPressed || Controls.Pressed(Key.F), Controls.Pressed(Key.E), Controls.Pressed(Key.I) || Controls.Pressed(Key.Tab) || Controls.Pressed(Key.N));

    /// One frame of the keys, as at the bench.
    public void Read(int wheel, bool next, bool use, bool away)
    {
        if (away) shut = true;
        else if (next || wheel != 0 && Rows.Count > 1)
        {
            if (next) Fill((Group)(((int)At + 1) % Groups.Length)); else Row = ((Row - wheel) % Rows.Count + Rows.Count) % Rows.Count;
            Rustle();
            Print();
        }
        else if (use && Picked?.act is { } act) (begun, shut) = (act, true);
    }

    protected override void Closed()
    {
        var act = begun;
        begun = null;
        act?.Invoke();
    }
}
