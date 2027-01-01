using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// The trader's boat on the camp's shore (Visits says when) and the list on it. The trader sits in the stern, breathes, looks up at whoever comes near and nods at a bargain; no more.
/// The sums and the stock are Trade's; this shows the boat, rings its bell, and gives and takes the things.
public class Trader : Chore
{
    /// The boat with all that lies in it; stands in its place from the start, off until he comes.
    public Transform boat;
    /// The strip of cloth on its pole.
    public Transform flag;
    /// The bell at its stem.
    public AudioClip[] bell = new AudioClip[0];

    Pouch pouch;
    Angler angler;
    /// The trader's bones, at rest looking a little down.
    public Transform chest, head;
    Quaternion chestRest, headRest;
    float yaw, lift, nod = 9;
    Pose lies;
    Quaternion hangs;
    bool begun;
    float rings = -1, called;
    int again;
    float turning = -1; // seconds until the list opens, while the eye turns

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (pouch, angler) = (GetComponent<Pouch>(), GetComponent<Angler>());
        if (!boat) return;
        lies = new Pose(boat.position, boat.rotation);
        if (flag) hangs = flag.localRotation;
        if (head) (chestRest, headRest) = (chest.localRotation, head.localRotation);
        FoamLane.Keep(boat);
        boat.gameObject.SetActive(false);
    }

    void Start()
    {
        Save.Part("trade", Trade.Kept, kept => { Trade.Restore(kept); Glasses.Worn = Trade.Worn; begun = false; });
        Save.Part("favours", Favours.Kept, kept => { Favours.Restore(kept); if (angler) angler.ShowBands(); });
    }

    /// The glasses, on and off: whatever the hands hold, for a real pair hangs at the neck.
    void Update()
    {
        if (Trade.Have(Ware.Glasses) == 0 || Time.timeScale == 0 || UnityEngine.Cursor.lockState != CursorLockMode.Locked || !Controls.Pressed(Key.G)) return;
        Wear();
    }

    public void Wear()
    {
        Glasses.Worn = Trade.Worn = !Trade.Worn;
        Hint.Done("glasses");
        if (!angler || !angler.Engaged) Hint.Say(!Trade.Worn ? "편광 안경을 벗었습니다" : Day.IsNight ? "편광 안경을 썼습니다. 밤에는 벗어야 더 잘 보입니다" : "편광 안경을 썼습니다");
    }

    public override string Offer(CampSpot spot) => Meant(spot) ? "E  상인의 배에서 물건 바꾸기" : "";
    public override void Use(CampSpot spot) { if (Meant(spot)) turning = 0.45f; }

    /// The boat within arm's reach, or from the water's edge a look at any part of it: whoever stands before the trader looks at the face, four metres off, and not down at the bow.
    bool Meant(CampSpot spot)
    {
        if (spot || !boat || !boat.gameObject.activeSelf || Rower.Under || angler && angler.Thrown) return Is(spot, CampSpot.Kind.Trade);
        for (float z = -1.5f; z <= 2; z += 0.5f)
        {
            var to = boat.TransformPoint(0, z < 0 ? 0.8f : 0.3f, z) - eye.position;
            if (to.sqrMagnitude < 5 * 5 && Vector3.Angle(eye.forward, to) < 9) return (lies.position - eye.position).sqrMagnitude < 4.2f * 4.2f;
        }
        return false;
    }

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
            // A light air that comes and goes: never the same swing twice.
            if (flag) flag.localRotation = Quaternion.Euler(0, 70 * (Mathf.PerlinNoise(t * 0.45f, 3) - 0.5f) + 14 * (Mathf.PerlinNoise(t * 2.1f, 7) - 0.5f), 0) * hangs;
        }
        if (here)
        {
            Trade.Moor((int)(clock / 24), Useful, Angler.Catches, angler && angler.Tied.Count > 0);
            if (Hint.Clear && !(angler && angler.Engaged))
            {
                if (Trade.Tell(false)) Say(Visits.Going(clock) ? "종소리. 상인의 배가 곧 떠난다" : Favours.Ready(Has(gameObject), Angler.Catches) ? "호수에서 종소리가 난다. 상인의 배가 닿았다. 부탁받은 일을 마칠 수 있다" : "호수에서 종소리가 난다. 상인의 배가 야영지 물가에 닿았다. 물고기를 가져가면 물건과 바꿀 수 있다", clock);
                else if (Visits.Going(clock) && Trade.Tell(true)) Say("물가에서 종소리가 난다. 상인의 배가 한 시간 뒤면 떠난다", clock);
            }
        }
        // The boat to the right of the paper, for as long as the list lies open.
        if (turning > 0)
        {
            walker.Toward(Quaternion.Euler(0, -30, 0) * (lies.position + Vector3.up * 0.4f - eye.position), 1 - Mathf.Exp(-dt * 10));
            if ((turning -= dt) <= 0) Open(Gives().Count > 0 || Trade.Tally == 0); // with empty hands and nothing in the book: what to bring
        }
        if ((called -= dt) > 0 && boat.gameObject.activeSelf) Glow.Note("상인의 배", lies.position + Vector3.up * 0.3f, 1.4f, 0.5f, 0, Mathf.Clamp01(called)); // where the bell rang
        if (rings >= 0 && (rings -= dt) < 0)
        {
            Voices.Play(bell, lies.position + Vector3.up, 0.8f, 14);
            if (--again > 0) rings = 0.75f;
        }
    }

    /// Of itself, for time stands still while the list lies open and that is when the trader nods.
    void LateUpdate()
    {
        // The other device was taken up while the list lies open: its words name that one's keys.
        if (!Frame.Laid) redraw = null;
        else if (redraw != null && padded != Controls.PadLast) redraw();
        if (!eye || !head || !boat.gameObject.activeSelf || // no eye before Begin
             Time.timeScale == 0 && !Frame.Laid) return;
        Look(Time.unscaledTime, Mathf.Min(Time.unscaledDeltaTime, 0.1f));
    }

    void Look(float t, float dt)
    {
        Vector3 to = boat.InverseTransformDirection(eye.position - head.position);
        float side = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        bool looks = to.sqrMagnitude < 7 * 7 && Mathf.Abs(side) < 115;
        // Else at the tally, and now and then a little aside.
        float wantYaw = looks ? Mathf.Clamp(side, -62, 62) : 26 * (Mathf.PerlinNoise(t * 0.07f, 1) - 0.5f), wantLift = looks ? 3 + Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -10, 22) * 0.6f : 5 * (Mathf.PerlinNoise(t * 0.09f, 5) - 0.5f);
        float share = 1 - Mathf.Exp(-dt * 2.4f);
        (yaw, lift) = (Mathf.Lerp(yaw, wantYaw, share), Mathf.Lerp(lift, wantLift, share));
        nod += dt;
        float bow = nod < 1.1f ? 12 * Mathf.Sin(Mathf.PI * Mathf.Pow(nod / 1.1f, 0.7f)) : 0; // down quickly, up slowly
        float breath = Mathf.Sin(t * 1.45f + 0.8f * Mathf.PerlinNoise(t * 0.2f, 9));
        chest.rotation = boat.rotation * Quaternion.Euler(-0.9f * breath, 0.12f * yaw, 0) * Quaternion.Inverse(boat.rotation) * chest.parent.rotation * chestRest;
        head.rotation = boat.rotation * Quaternion.Euler(0, 0.88f * yaw, 0) * Quaternion.Euler(bow - lift + 0.5f * breath, 0, 0) * Quaternion.Inverse(boat.rotation) * head.parent.rotation * headRest;
    }

    void Say(string text, double clock)
    {
        if (Visits.Going(clock)) Trade.Tell(true); // not twice in a row
        Hint.Explain(text);
        (rings, again, called) = (0, 3, 25);
    }

    // --- the list

    /// One line of what the traveller has to hand over: how many, what the next is worth, and how it leaves them.
    struct Gift { public Barter sort; public string name; public int many; public float kg; public string kind; public System.Action gone; }

    List<Gift> Gives()
    {
        var all = new List<Gift>();
        void Add(Barter sort, string name, int many, System.Action gone, float kg = 0, string kind = "") { if (many > 0) all.Add(new Gift { sort = sort, name = name, many = many, kg = kg, kind = kind, gone = gone }); }
        static string Fish((float kg, string kind) f) => $"{(f.kind == "" ? "물고기" : f.kind)} {Heavy(f.kg)}";
        // The one that was asked for, though others lie above it.
        var wanted = camper.Bag.Where(f => Trade.More(Barter.Fish, f.kg, f.kind) > 0).Take(1).ToList();
        foreach (var f in wanted) Add(Barter.Fish, Fish(f), 1, () => camper.TakeFish(f), f.kg, f.kind);
        if (camper.FishInBag > 0 && !wanted.Contains(camper.NextFish)) Add(Barter.Fish, Fish(camper.NextFish), camper.FishInBag, () => camper.TakeFish(), camper.NextFish.kg, camper.NextFish.kind);
        Add(Barter.Dried, Trade.Name(Barter.Dried), pouch.Count(Food.Dried), () => { pouch.Spend(Food.Dried); if (Drying.Of(gameObject, false) is { } rack) rack.Eat(); }); // its kind goes with it; the pole, not the smoker
        Add(Barter.Smoked, Trade.Name(Barter.Smoked), pouch.Count(Food.Smoked), () => { pouch.Spend(Food.Smoked); if (Drying.Of(gameObject, true) is { } smoker) smoker.Eat(); });
        int lure = Enumerable.Range(0, Carving.All.Count).Where(i => Carving.There(i) && i != angler.Carved).DefaultIfEmpty(-1).Last();
        Add(Barter.Lure, Trade.Name(Barter.Lure), Enumerable.Range(0, Carving.All.Count).Count(i => Carving.There(i) && i != angler.Carved), () => Carving.Sell(lure));
        // Not the one on the line: those behind it move up by one.
        int fly = angler.Tied.Count - 1;
        if (3 + fly == angler.Pattern) fly--;
        Add(Barter.Fly, Trade.Name(Barter.Fly), angler.Tied.Count - (angler.Pattern >= 3 ? 1 : 0), () => angler.Part(fly));
        Add(Barter.Feather, Trade.Name(Barter.Feather), pouch.Count(Food.Feather), () => pouch.Spend(Food.Feather));
        Add(Barter.Hair, Trade.Name(Barter.Hair), pouch.Count(Food.Hair), () => pouch.Spend(Food.Hair));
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
        string gain = good.Does, name = good.Name; // before the step is made
        if (Bars(good) != null || !Trade.Take(good)) return null;
        nod = 0;
        switch (good.ware)
        {
            case Ware.Yarn: pouch.Put(Food.Hair); pouch.Put(Food.Hair); return "털실을 주머니에 넣었다. 사슴 털처럼 쓴다";
            case Ware.Tea: return "찻잎을 챙겼다. 끓인 맹물을 T로 보온병에 담으면 차가 된다";
            case Ware.Salt: return "소금을 챙겼다. 다음에 장대에 거는 생선 셋이 반나절이면 마른다";
            case Ware.Blanket: return "털 담요를 챙겼다. 앉으면 무릎에 덮는다";
            case Ware.Glasses:
                Hint.Once("glasses", "G  편광 안경 쓰고 벗기.  낮에 가까운 물속이 더 또렷합니다");
                return "편광 안경을 챙겼다. 낮에 4~5 m 앞 돌과 물고기가 더 또렷하고, 눈앞은 조금 어둡다.\n먼 물과 시내는 거의 그대로이고, 흐린 날에는 덜하다";
            case Ware.Flies when NewFly is { } fly: angler.Tied.Add(new Vector2(fly.dress.shade, fly.dress.size)); return $"{fly.name}를 상자에 넣었다. {fly.does.Split(". ")[0]}";
            case Ware.Rumour: return Quarry.Read(Angler.Catches, Save.Clock()).LastOrDefault() + " 수첩(N)에 옮겨 적었다";
            default: return good.step != null ? $"{name}{(Closed(name) ? "을" : "를")} 바로 손보았다. {gain}" : $"{name}{(Closed(name) ? "을" : "를")} 챙겼다. {gain}";
        }
    }

    // --- what the trader asks for (Favours)

    /// What of the traveller's could be what was asked for.
    public static Favours.Held Has(GameObject player)
    {
        var held = new Favours.Held();
        if (player.TryGetComponent<Camper>(out var camper)) held.fish = camper.Bag.ToList();
        if (player.TryGetComponent<Pouch>(out var pouch))
        {
            // Never more than lie in the pouch.
            if (Drying.Of(player, true) is { } smoker) held.smoked = smoker.Kinds.Take(pouch.Count(Food.Smoked)).ToList();
            if (Drying.Of(player, false) is { } rack) held.dried = rack.Kinds.Take(pouch.Count(Food.Dried)).ToList();
        }
        held.prints = FishPrint.Hung.Concat(DayCloth.All.SelectMany(c => c.fish)).Select(c => c.kind).Distinct().ToList();
        return held;
    }

    static bool Smoker => Gear.Level(Gear.Thing.Smoker) > 0;

    /// The row for it in the list, null when there is nothing to speak of.
    Page.Line Row()
    {
        double clock = Save.Clock();
        if (Favours.Due(clock, Smoker)) return new() { name = "부탁 듣기", gap = true, value = () => "상인이 찾는 것이 있음", choose = () => { Favours.Ask(clock, Smoker, Angler.Catches); nod = 0; Speak(Favours.Open.asks + "\n급할 것 없다고 합니다. 수첩(N)에 적어 두었습니다"); } };
        if (Favours.Open is not { } f) return null;
        bool ready = Favours.Ready(Has(gameObject), Angler.Catches);
        string want = f.want;
        return new() { name = !ready ? "부탁 다시 듣기" : f.sort == Favours.Sort.Print ? "부탁한 것 보여 주기" : f.sort == Favours.Sort.Tale ? "부탁한 이야기 들려주기" : "부탁한 것 건네기", gap = true, value = () => want, choose = () => { if (ready) Fulfil(); else Speak(f.asks); } };
    }

    /// Hands over what was asked for and has the thanks said; a print stays on its line.
    public void Fulfil()
    {
        var (f, held) = (Favours.Open, Has(gameObject));
        if (f == null || !Favours.Ready(held, Angler.Catches)) return;
        if (f.sort == Favours.Sort.Fresh) foreach (var fish in Favours.Fish(f, held, Angler.Catches)) camper.TakeFish(fish);
        if (f.sort is Favours.Sort.Smoked or Favours.Sort.Dried)
            for (int i = 0; i < f.many; i++) { pouch.Spend(f.sort == Favours.Sort.Smoked ? Food.Smoked : Food.Dried); Drying.Of(gameObject, f.sort == Favours.Sort.Smoked).Give(f.kind); }
        Favours.Thank(Save.Clock(), Angler.Catches);
        Hint.First("trader"); // that was a barter too
        angler.ShowBands();
        nod = 0;
        Speak(f.thanks + "\n" + f.gift switch
        {
            Favours.Gift.Story => "들은 이야기는 수첩(N)의 물가 쪽에 적었습니다",
            Favours.Gift.Ochre => "찌 밑동을 황토빛으로 칠했습니다. 물에 잠기는 자리라 보는 법은 그대로입니다",
            Favours.Gift.Seeds => "들깨를 챙겼습니다. 다음 국 세 그릇에 뿌립니다",
            _ => "실을 챙겼습니다. 작업대에서 낚싯대에 실 고리를 감을 때 씁니다",
        });
    }

    void Speak(string words) => Frame.Lay(root => Talk(root, words));

    /// The trader's own words, and what one can say to them.
    public Page Talk(VisualElement root, string words)
    {
        (padded, redraw) = (Controls.PadLast, () => Speak(words));
        // The first part is spoken, a sentence to a line, or it runs into the boat; what follows is told.
        var parts = words.Split('\n', 2);
        string said = $"“{parts[0].Replace(". ", ".\n")}”" + (parts.Length > 1 ? "\n\n" + parts[1] : "") + "\n";
        var lines = new List<Page.Line>();
        double clock = Save.Clock();
        if (Favours.Other(clock, Smoker) && !Favours.Ready(Has(gameObject), Angler.Catches))
        {
            lines.Add(new() { name = "더 찾아보기", choose = () => Open(false) });
            lines.Add(new() { name = "다른 부탁 듣기", choose = () => { Favours.Ask(clock, Smoker, Angler.Catches); nod = 0; Speak("괜찮습니다. 그럼 이번에는 다른 것을 부탁드리지요. " + Favours.Open.asks); } });
        }
        else lines.Add(new() { name = "물건 보기", choose = () => Open(false) });
        lines.Add(new() { name = "장부 덮기", choose = Frame.Lift });
        return new Page(root, "상인의 말", lines, Frame.Lift, "trade", Controls.Words(said + "\nW S 고르기, Enter 정하기, Esc 덮기"));
    }

    System.Action redraw;
    bool padded;

    /// Under which it is kept that one came with nothing to hand over: the corner is quiet till the next visit.
    public static string Empty(int day) => "trader empty " + day;

    static bool Closed(string word) => (word[^1] - '가') % 28 != 0;

    /// `giving`: what one has brought, else what lies in the boat. `news`: what has just been done, in the place of the word on how it goes.
    public void Open(bool giving, string news = null, int at = 0) => Frame.Lay(root => Draw(root, giving, news, at));

    public Page Draw(VisualElement root, bool giving, string news = null, int at = 0)
    {
        padded = Controls.PadLast;
        if (Gives().Count == 0) Hint.First(Empty((int)(Save.Clock() / 24)));
        Page page = null;
        redraw = () => Open(giving, news, page.At);
        var lines = new List<Page.Line>();
        void Turn() => Open(!giving);
        if (giving)
            foreach (var g in Gives())
            {
                int room = Trade.Room(g.sort), more = Trade.More(g.sort, g.kg, g.kind), worth = Trade.Worth(g.sort, g.kg) + more;
                lines.Add(new() { name = g.name, off = room <= 0, value = () => room <= 0 ? "오늘은 더 받지 않음" : $"+{worth}푼{(more > 0 ? " (부탁한 것)" : "")}, {Mathf.Min(g.many, room)}{(g.sort == Barter.Fish ? "마리" : "개")} 넘길 수 있음", choose = () =>
                {
                    int got = Trade.Bring(g.sort, g.kg, g.kind);
                    if (got > 0) { g.gone(); nod = 0; Hint.First("trader"); } // the corner sends nobody here again (Goals)
                    Open(true, $"{g.name}{(Closed(g.name) ? "을" : "를")} 넘기고 {got}푼을 적었다", page.At);
                } });
            }
        else
        {
            int last = 0;
            foreach (var (one, rank) in Trade.Goods.Where(g => Trade.Aboard(g) && Useful(g)).Select(g => (g, Trade.Rank(g, Bars(g) == null, Angler.Catches))).OrderBy(g => g.Item2))
            {
                string bars = Bars(one), what = rank == 1 || rank == 0 && Trade.Wanted(one, Angler.Catches) ? "작업대에서 찾는 것" : one.ware == Ware.Flies ? NewFly?.name : one.Does;
                // What is out of reach and not looked for is a name and a price: ten lines of what each is good for were too much to read. But for the glasses, which are saved up for.
                string shown = rank == 2 && one.price > Trade.Tally && one.ware != Ware.Glasses ? $"{one.price}푼" : $"{one.price}푼{(bars == null ? "" : $" ({bars})")}, {what}";
                lines.Add(new() { name = one.Name, off = bars != null, gap = rank > last && lines.Count > 0, value = () => shown, choose = () => Open(false, Take(one), page.At) });
                last = rank;
            }
        }
        bool none = lines.Count == 0;
        // What was asked for comes first when it is there: the same fish stands among those to be sold.
        bool found = Favours.Ready(Has(gameObject), Angler.Catches);
        if (Row() is { } favour) { if (found && lines.Count > 0) (lines[0].gap, favour.gap) = (true, false); lines.Insert(found ? 0 : lines.Count, favour); }
        lines.Add(new() { name = giving ? "물건 보기" : "가져온 것 넘기기", gap = true, choose = Turn });
        lines.Add(new() { name = "장부 덮기", choose = Frame.Lift });
        string how = none ? giving ? "넘길 것이 없습니다. 오후 세 시 전에 물고기를 챙겨 오면 푼으로 적어 줍니다" : "오늘은 더 바꿀 물건이 없습니다"
            : giving ? "가져온 것을 넘기면 푼이 오릅니다. 그 푼으로 배의 물건을 가져갑니다" : $"푼으로 가져갑니다. {Trade.Usual * 1000:0} g쯤 되는 물고기 한 마리가 {Trade.Worth(Barter.Fish, Trade.Usual)}푼이고, 클수록 더 받습니다";
        if (giving && Trade.Asks is { } asks) how = (none ? how + "\n" : "") + $"오늘은 {asks}{(Closed(asks) ? "을" : "를")} 찾습니다. 그것은 값을 두 배로 적습니다";
        else if (!giving && Trade.Next is { } next) how += $"\n다음에 올 때는 {next}{(Closed(next) ? "을" : "를")} 찾는다고, 값을 두 배로 쳐 준다고 적혀 있습니다";
        if (found && news == null) how = "부탁받은 것을 이제 마칠 수 있습니다. 맨 위의 줄을 고르세요";
        else if (Favours.Due(Save.Clock(), Smoker)) how += "\n상인이 부탁할 것이 하나 있다고 합니다. 아래의 '부탁 듣기'를 고르세요";
        return page = new Page(root, $"장부   {Trade.Tally}푼", lines, Frame.Lift, "trade", Controls.Words((news ?? how) + "\nW S 고르기, Enter 넘기거나 가져가기, Esc 덮기"), null, at);
    }
}
