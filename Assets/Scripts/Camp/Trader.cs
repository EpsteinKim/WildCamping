using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// The trader's boat on the camp's shore (Visits says when) and the list on it. He leaves boat and tally board to whoever comes and is off along the shore himself.
/// The sums and the stock are Trade's; this shows the boat, rings its bell, and gives and takes the things.
public class Trader : Chore
{
    /// The boat with all that lies in it; stands in its place from the start, off until he comes.
    public Transform boat;
    /// The bell at its stem.
    public AudioClip[] bell = new AudioClip[0];

    Pouch pouch;
    Angler angler;
    Pose lies;
    bool begun;
    float rings = -1, called;
    int again;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler) = (GetComponent<Pouch>(), GetComponent<Angler>());
        if (!boat) return;
        lies = new Pose(boat.position, boat.rotation);
        boat.gameObject.SetActive(false);
    }

    void Start() => Save.Part("trade", Trade.Kept, kept => { Trade.Restore(kept); begun = false; });

    public override string Offer(CampSpot spot) => Is(spot, CampSpot.Kind.Trade) ? "E  상인의 배에서 물건 바꾸기" : "";
    public override void Use(CampSpot spot) { if (Is(spot, CampSpot.Kind.Trade)) Open(Gives().Count > 0); }

    public override void Tick(float dt, Press press)
    {
        Warmth.Wrapped = walker.Seated && !Rower.Under && Trade.Have(Ware.Blanket) > 0;
        if (!boat) return;
        double clock = Save.Clock();
        bool here = Visits.Here(clock);
        // Nobody sees it come and go: only while the eye is turned away or it is far, and at the start.
        var to = lies.position - eye.position;
        if (boat.gameObject.activeSelf != here && (!begun || to.sqrMagnitude > 90 * 90 || Vector3.Angle(eye.forward, to) > 70)) boat.gameObject.SetActive(here);
        begun = true;
        if (boat.gameObject.activeSelf && to.sqrMagnitude < 60 * 60)
        {
            float t = Time.time;
            boat.SetPositionAndRotation(lies.position + Vector3.up * (0.012f * Mathf.Sin(t * 0.9f)), lies.rotation * Quaternion.Euler(0.5f * Mathf.Sin(t * 0.7f), 0.4f * Mathf.Sin(t * 0.23f), 0.9f * Mathf.Sin(t * 1.1f + 1)));
        }
        if (here)
        {
            Trade.Moor((int)(clock / 24), Useful);
            if (Hint.Clear && !(angler && angler.Engaged))
            {
                if (Trade.Tell(false)) Say(Visits.Going(clock) ? "종소리. 상인의 배가 곧 떠난다" : "호수에서 종소리가 난다. 상인의 배가 야영지 물가에 닿았다. 물고기를 가져가면 물건과 바꿀 수 있다", clock);
                else if (Visits.Going(clock) && Trade.Tell(true)) Say("물가에서 종소리가 난다. 상인의 배가 한 시간 뒤면 떠난다", clock);
            }
        }
        if ((called -= dt) > 0 && boat.gameObject.activeSelf) Glow.Note("상인의 배", lies.position + Vector3.up * 0.3f, 1.4f, 0.5f, 0, Mathf.Clamp01(called)); // where the bell rang
        if (rings >= 0 && (rings -= dt) < 0)
        {
            Voices.Play(bell, lies.position + Vector3.up, 0.8f, 14);
            if (--again > 0) rings = 0.75f;
        }
    }

    void Say(string text, double clock)
    {
        if (Visits.Going(clock)) Trade.Tell(true); // not twice in a row
        Hint.Explain(text);
        (rings, again, called) = (0, 3, 25);
    }

    // --- the list

    /// One line of what the traveller has to hand over: how many, what the next is worth, and how it leaves them.
    struct Gift { public Barter sort; public string name; public int many; public float kg; public System.Action gone; }

    List<Gift> Gives()
    {
        var all = new List<Gift>();
        void Add(Barter sort, string name, int many, System.Action gone, float kg = 0) { if (many > 0) all.Add(new Gift { sort = sort, name = name, many = many, kg = kg, gone = gone }); }
        if (camper.FishInBag > 0) Add(Barter.Fish, $"{(camper.NextFish.kind == "" ? "물고기" : camper.NextFish.kind)} {Heavy(camper.NextFish.kg)}", camper.FishInBag, () => camper.TakeFish(), camper.NextFish.kg);
        Add(Barter.Dried, "말린 생선", pouch.Count(Food.Dried), () => { pouch.Spend(Food.Dried); if (Drying.Of(gameObject, false) is { } rack) rack.Eat(); }); // its kind goes with it; the pole, not the smoker
        int lure = Enumerable.Range(0, Carving.All.Count).Where(i => Carving.There(i) && i != angler.Carved).DefaultIfEmpty(-1).Last();
        Add(Barter.Lure, "깎은 루어", Enumerable.Range(0, Carving.All.Count).Count(i => Carving.There(i) && i != angler.Carved), () => Carving.Sell(lure));
        // Not the one on the line: those behind it move up by one.
        int fly = angler.Tied.Count - 1;
        if (3 + fly == angler.Pattern) fly--;
        Add(Barter.Fly, "손수 맨 플라이", angler.Tied.Count - (angler.Pattern >= 3 ? 1 : 0), () => { angler.Tied.RemoveAt(fly); if (angler.Pattern > 3 + fly) angler.Tie(angler.Pattern - 1); });
        Add(Barter.Feather, "새 깃털", pouch.Count(Food.Feather), () => pouch.Spend(Food.Feather));
        Add(Barter.Hair, "사슴 털", pouch.Count(Food.Hair), () => pouch.Spend(Food.Hair));
        return all;
    }

    static string Heavy(float kg) => kg < 1 ? $"{kg * 1000:0} g" : $"{kg:0.0} kg";

    /// The first of the box's flies the traveller has not tied yet.
    FlyBox.Fly? NewFly { get { foreach (var f in FlyBox.All) if (!angler.Tied.Exists(t => Mathf.Abs(t.x - f.dress.shade) < 0.01f && Mathf.Abs(t.y - f.dress.size) < 0.01f)) return f; return null; } }
    /// A sheet he sold before stays the one to go by until that fish is met.
    static bool Rumours => Quarry.Leads(Angler.Catches, 0).Any() && !Diary.Seen.Exists(s => s.what.StartsWith("rumour ") && !Angler.Catches.Exists(c => c.kind == s.what["rumour ".Length..]));

    bool Useful(Trade.Good good) => (good.ware != Ware.Flies || NewFly != null) && (good.ware != Ware.Rumour || Rumours);
    /// Why it cannot be taken now, or null.
    string Bars(in Trade.Good good) => good.price > Trade.Tally ? $"{good.price - Trade.Tally}푼 모자람" : good.ware == Ware.Yarn && pouch.Free < 2 ? "주머니에 두 자리가 있어야 함" : null;

    string Take(in Trade.Good good)
    {
        string gain = Gain(good); // before the step is made
        if (Bars(good) != null || !Trade.Take(good)) return null;
        switch (good.ware)
        {
            case Ware.Yarn: pouch.Put(Food.Hair); pouch.Put(Food.Hair); return "털실을 주머니에 넣었다. 사슴 털처럼 쓴다";
            case Ware.Tea: return "찻잎을 챙겼다. 끓인 맹물을 T로 보온병에 담으면 차가 된다";
            case Ware.Salt: return "소금을 챙겼다. 다음에 장대에 거는 생선 셋이 반나절이면 마른다";
            case Ware.Blanket: return "털 담요를 챙겼다. 앉으면 무릎에 덮는다";
            case Ware.Flies when NewFly is { } fly: angler.Tied.Add(new Vector2(fly.dress.shade, fly.dress.size)); return $"{fly.name}를 상자에 넣었다. {fly.does.Split(". ")[0]}";
            case Ware.Rumour: return Quarry.Read(Angler.Catches, Save.Clock()).LastOrDefault() + " 수첩(N)에 옮겨 적었다";
            default: return good.name + (good.step != null ? $"{(Closed(good.name) ? "을" : "를")} 바로 달았다. {gain}" : $"{(Closed(good.name) ? "을" : "를")} 챙겼다. {good.does}");
        }
    }

    /// What it is good for; of a step of the gear, in figures.
    static string Gain(in Trade.Good good) => good.step is { } thing ? Gear.Gain(thing) : good.does;

    static bool Closed(string word) => (word[^1] - '가') % 28 != 0;

    /// `giving`: what one has brought, else what lies in the boat. `news`: what has just been done, in the place of the word on how it goes.
    public void Open(bool giving, string news = null, int at = 0) => Frame.Lay(root => Draw(root, giving, news, at));

    public Page Draw(VisualElement root, bool giving, string news = null, int at = 0)
    {
        Page page = null;
        var lines = new List<Page.Line>();
        void Turn() => Open(!giving);
        if (giving)
            foreach (var g in Gives())
            {
                int room = Trade.Room(g.sort), more = Trade.More(g.sort, g.kg), worth = Trade.Worth(g.sort, g.kg) + more;
                lines.Add(new() { name = g.name, off = room <= 0, value = () => room <= 0 ? "오늘은 더 받지 않음" : $"+{worth}푼{(more > 0 ? " (부탁한 것)" : "")}     {g.many}개 가운데 {Mathf.Min(g.many, room)}개까지", choose = () =>
                {
                    int got = Trade.Bring(g.sort, g.kg);
                    if (got > 0) g.gone();
                    Open(true, $"{g.name}{(Closed(g.name) ? "을" : "를")} 넘기고 {got}푼을 적었다", page.At);
                } });
            }
        else
            foreach (var good in Trade.Goods.Where(g => Trade.Aboard(g) && Useful(g)))
            {
                var one = good;
                string bars = Bars(one);
                lines.Add(new() { name = one.name, off = bars != null, value = () => $"{one.price}푼     {bars ?? (one.ware == Ware.Flies ? NewFly?.name : Gain(one))}", choose = () => Open(false, Take(one), page.At) });
            }
        bool none = lines.Count == 0;
        lines.Add(new() { name = giving ? "물건 보기" : "가져온 것 넘기기", gap = true, choose = Turn });
        lines.Add(new() { name = "장부 덮기", choose = Frame.Lift });
        string how = none ? giving ? "지금은 넘길 것이 없습니다. 물고기를 낚아 챙겨 오면 푼으로 적어 줍니다" : "오늘은 더 바꿀 물건이 없습니다"
            : giving ? "가져온 것을 넘기면 푼이 오릅니다. 그 푼으로 배의 물건을 가져갑니다" : "푼으로 가져갑니다. 모자라면 물고기를 넘겨 푼을 올리세요";
        if (giving && Trade.Asks is { } asks) how = $"오늘은 {asks}{(Closed(asks) ? "을" : "를")} 부탁받았습니다. 그만큼 값을 더 쳐 줍니다";
        else if (!giving && Trade.Next is { } next) how += $"\n다음에 올 때는 {next}이면 값을 더 쳐 준다고 적혀 있습니다";
        return page = new Page(root, $"장부   {Trade.Tally}푼", lines, Frame.Lift, "trade", (news ?? how) + "\n" + Controls.Words("W S  고르기     Enter  넘기거나 가져가기     Esc  덮기"), null, at);
    }
}
