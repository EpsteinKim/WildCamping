using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

/// Shows the player what to do next, where it is and which things can be used: a line in the corner (Goals), a compass strip, marks over places, outlines (Glow) and marks on the hand-drawn map.
/// V held shows and names everything useful around, H hides it all, M opens the map. How much: Settings.Now.guide. It draws back while a line is in the water.
public partial class Guide : MonoBehaviour
{
    public Terrain ground;
    public CustomPassVolume glow;
    public Shader ink;
    /// The middles of the trodden paths (GuideBuilder).
    [Serializable] public class Trail { public Vector2[] at; }
    public Trail[] trails = Array.Empty<Trail>();

    [Serializable] class Kept { public List<string> heard = new(); public bool slept, boat, bait, rod, ate, cast, marked, fall; public float x, z; public Bout bout = new(); public Stroke stroke = new(); }
    Kept kept = new();

    class Spot { public string name; public Vector3 at; public bool goal, own, aside; public Led led; public float turn; }
    /// The way to a place along the paths. Its mark goes before the walker, at `now` on the way to where it belongs, `to`.
    class Led { public Trails.Way way; public int from; public float metres; public Vector3 to, now; }
    readonly Dictionary<string, Led> ways = new();
    Trails net;
    readonly List<Spot> spots = new();
    readonly Stack<Spot> spare = new();

    /// Metres: nearer than this a thing is outlined and needs no mark, usable things are outlined within, looking round reaches.
    const float Near = 7, Hand = 6, Far = 40, Wide = 14, Arm = 2.7f, ReadOut = 3, Lasts = 0.2f, Behind = 0.3f; // seconds a glow is asked for, twice as long as until it is asked again; how strongly hidden parts show while looking round

    Transform eye;
    Camera cam;
    Walker walker;
    Angler angler;
    Camper camper;
    Climber climber;
    Forage forage;
    Journal journal;
    Notebook notebook;
    Lantern lantern;
    Pouch pouch;
    Rods rods;
    Rests rests;
    CampSpot[] things = Array.Empty<CampSpot>();
    Vector3 camp;
    Vector3? bank, goalAt;
    Vector3 lands; // where a throw from that bank comes down among fish
    (string whole, string brief) today;
    readonly HashSet<string> kinds = new();
    Goals.Goal goal;
    string ticked, called, wish, wishAt, rig, hunted, old, care; // old: the kind of the old fish whose hour it is
    bool beside; // within a cast of its lie
    (string words, string keys, bool feed)? ready;
    bool back, wormless; // see Goals.Now
    bool sent; // the words send one to the brook, line out or not
    float tickAge = 99, calledAge = 99, stood, calm, others = 1, look, wait, search, listed, seen, played;
    Vector2 pen;
    bool mapped;
    Vector3 drawnAt;
    readonly RaycastHit[] hits = new RaycastHit[8];

    int before = 2; // the level H brings back
    static int Level => Settings.Now.guide;

    void Awake() { Ink.Paint = ink; useGUILayout = false; } // nothing here is laid out: half the calls and none of their garbage
    void OnDestroy() => Hint.Shown -= Listen;

    void Start()
    {
        Begin();
        Hint.Shown += Listen;
        if (TryGetComponent<Sleeper>(out var sleeper)) { sleeper.FellAsleep += () => kept.slept = true; sleeper.Woke += Risen; }
        camper.Ate += _ => Fed();
        if (TryGetComponent<Kettle>(out var kettle)) kettle.Ate += _ => Fed();
        if (TryGetComponent<HotStone>(out var stone)) stone.Ate += _ => Fed();
        Save.Part("guide", () => kept, k => { kept = k ?? new(); goal = default; }, k =>
        {
            if (k is { marked: true }) { var at = Land.At(new Vector3(k.x, 0, k.z), out _); (k.x, k.z) = (at.x, at.z); }
            return k;
        });
    }

    /// The first meal is the end of what was asked for one after the other: what now is said once, and how as well where no goal stands in the corner.
    void Fed()
    {
        kept.ate = true;
        if (Hint.Told("fed")) return;
        Think();
        if (goal.key == "dark") Hint.Done("night"); // the same said again
        Hint.Once("fed", $"배를 채웠다. 다음은 {goal.words}{(Level == 0 ? "   " + goal.keys : "")}");
    }

    /// The first morning: what the hour is good for, and what now.
    void Risen()
    {
        Hint.Forgo();
        Think();
        if (Hint.Told("woke") || Day.Hour is < 4 or > 9)
        {
            var today = Wishes.Of((int)(Save.Clock() / 24), Angler.Catches).Where(w => !w.done).ToList();
            if (today.Count > 0) Hint.Explain($"오늘 해 볼 것: {today[0].wish.Words}" + (today.Count > 1 ? $".   N  수첩에 {(today.Count == 2 ? "하나" : "둘")} 더" : ""));
            return;
        }
        Hint.Once("woke", $"날이 밝아 온다. 새벽에는 물고기가 얕은 데로 나와 잘 문다. 다음은 {goal.words}{(Level == 0 ? "   " + goal.keys : "")}");
    }

    public void Begin()
    {
        Ink.Paint = ink;
        Glow.Ground = ground;
        cam = GetComponentInChildren<Camera>();
        eye = cam.transform;
        (flask, lantern, climber, rods, pouch, rests) = (GetComponent<Flask>(), GetComponent<Lantern>(), GetComponent<Climber>(), GetComponent<Rods>(), GetComponent<Pouch>(), GetComponent<Rests>());
        (walker, angler, camper, forage, journal, notebook) = (GetComponent<Walker>(), GetComponent<Angler>(), GetComponent<Camper>(), GetComponent<Forage>(), GetComponent<Journal>(), GetComponent<Notebook>());
        things = FindObjectsByType<CampSpot>(FindObjectsInactive.Include);
        camp = FindAnyObjectByType<Places>().spots.First(s => s.place == Place.Camp).at;
        net = new Trails(trails.Select(t => t.at), Barred, Shows);
        ways.Clear();
    }

    /// Water over the ankles (at 0.35 m the mark still cut a corner of the bay, 11 m beside the path), or a slope one does not walk up: to the hut it led past the path's bends, straight up 58 degrees.
    bool Barred(Vector2 p)
    {
        if (ground.terrainData.GetSteepness(p.x / Landscape.Size + 0.5f, p.y / Landscape.Size + 0.5f) > 30) return true;
        var at = new Vector3(p.x, 0, p.y);
        at.y = Height(at);
        return WaterLevel.Still(at) - at.y > 0.15f;
    }

    /// No hump of the ground hides a mark there.
    bool Shows(Vector2 p)
    {
        Vector3 from = eye.position, to = On(p) + Vector3.up * 1.6f;
        float far = (to - from).magnitude;
        for (float d = 4; d < far - 4; d += 4) if (Vector3.Lerp(from, to, d / far) is var q && Height(q) > q.y) return false;
        return true;
    }

    /// Where to walk to get there, or null when the place itself is the mark: near by, from the boat, and where no path leads.
    Led Along(string name, Vector3 place)
    {
        Vector2 here = Flat(transform.position), there = Flat(place);
        if (Rower.Under || (there - here).sqrMagnitude < 30 * 30) return null;
        if (!ways.TryGetValue(name, out var led)) ways[name] = led = new();
        if (led.way == null || (led.way.goal - there).sqrMagnitude > 8 * 8) led.way = net.To(there);
        if (net.From(led.way, here) is not { } from) return Above(place) && name != Wall && Where(Wall) is { } foot ? Along(Wall, foot) : null;
        if (from < 0) return null;
        (led.from, led.metres, led.to) = (from, net.Metres(led.way, from, here), On(net.Ahead(led.way, from, here)));
        if ((led.now - led.to).sqrMagnitude > 60 * 60) led.now = led.to;
        return led;
    }

    /// The summit and the tarn behind it are reached by the wall only: from below the way leads to its foot. The mark of the tarn stood straight over the lake.
    const string Wall = "북벽";
    bool Above(Vector3 place) => Where(Wall) is { } foot && place.y > foot.y + 40 && transform.position.y < foot.y + 40;

    /// Words on screen that speak of a place put a mark there: bright for a while, and it stays among the known ones.
    void Listen(string words)
    {
        if (Goals.Named(words) is { } name) Hear(name);
        if (words.Contains("큰 돌 바로 아래") || words.Contains("바위 바로 아래")) slackAge = 0;
        if (words.Contains("필요한 것은 N")) notebook.Mention();
    }

    /// The first good fish that got away: that it can be gone back for, and where that stands.
    void Lost()
    {
        if (Hint.Told("got away") || Busy || !camper.HandsFree || !Hint.Clear || walker.Gazing) return;
        if (Returns.Open(Angler.Catches, Save.Clock()) is { Count: > 0 } open)
            Hint.Once("got away", $"놓친 {(open[0].known ? open[0].kind + "는" : "놈은")} 다시 노릴 수 있습니다. 언제 무엇으로 갈지 N을 눌러 수첩에서 보세요");
    }

    Stool stool;
    float crafted = 99;
    /// What one can make is told of when it would help, with the line in and the hands free, three minutes apart; five on the first morning, which has the bait, the trader and the brook besides.
    void Crafting(bool away)
    {
        int today = (int)(Save.Clock() / 24);
        if ((crafted += 0.25f) < (today == 1 ? 300 : 180) || !Hint.Rested || Busy || !pouch || pouch.Open || !camper.HandsFree || Rower.Under || !Hint.Clear || walker.Gazing) return;
        bool evening = kept.slept && Day.Hour is > 17 and < 23 && !Hint.Told("laid float") && !Hint.Told("laid");
        var (key, words) = Crafts.Next(new()
        {
            day = today, part = Crafts.PartOf(Day.Hour), first = today == 0 && !kept.slept,
            all = Angler.Catches, have = have ??= pouch.Count, told = toldOf ??= Hint.Told, late = angler.Late, floats = angler.Way == Tackle.Float,
            fork = (angler.Late > 2 || evening) && Where(Goals.Fork) != null, rests = rests ? rests.Carried : 0, ate = kept.ate, shore = !away,
            rack = Where(Goals.Rack) != null, bag = camper.FishInBag, small = camper.FishInBag > 1 && camper.RawFish(DryFish.Most) != null, full = pouch.Full,
            evening = evening, nap = kept.slept && Day.Hour is > 11.1f and < 15.5f && Weather.Now.Rain < 0.1f && Thing(CampSpot.Kind.Bed) is { } bed && Flat(bed.transform.position - transform.position).sqrMagnitude < 15 * 15,
            vigil = kept.slept && flask && flask.Left == 0 && (hunted is { } kind && Quarry.Nightly(kind) || stool && stool.There) && Day.Hour is > 17.5f and < 21 && Flat(camper.fire.transform.position - transform.position).sqrMagnitude < 12 * 12,
            stool = Hint.Told("laid") || Hint.Told("laid float") ? camper.TryGetComponent<Stool>(out var own) && !own.There && TryGetComponent<Chopper>(out var chopper) && chopper.Spare && Thing(CampSpot.Kind.Block) is { } by && Flat(by.transform.position - transform.position).sqrMagnitude < 12 * 12 : false,
            band = FloatBook.Fresh(Angler.Catches, Save.Clock()),
            whittle = Carving.All.Count == 0 && pouch.CanWhittle && (angler.Way == Tackle.Lure || rods && rods.Slung == (int)Tackle.Lure),
        });
        if (key == null) return;
        crafted = 0;
        Hint.Once(key, words);
        if (Hint.Told(key)) foreach (var mark in Crafts.Marks(key, today, Crafts.PartOf(Day.Hour))) Hint.First(mark);
    }
    Func<Food, int> have;
    Func<string, bool> toldOf;

    string next;
    Making making;
    /// Just made, and not yet walked up to.
    bool Fresh => calledAge < Shown && called != null && Goals.Made(called);
    const float Shown = 25; // s that a place told of is marked

    /// The one that had to wait, once what was made has been seen from two steps off or its time is over.
    void Next()
    {
        if (next == null || Fresh && Where(called) is { } made && Flat(made - transform.position).sqrMagnitude > 2.5f * 2.5f) return;
        string name = next;
        (next, calledAge) = (null, 99);
        if (Where(name) != null) Hear(name);
    }

    /// Told of a place: marked for a while, and known from now on.
    public void Hear(string name)
    {
        // What was just made goes before the trader's bell or any other word; that place is shown after it.
        if (Fresh && !Goals.Made(name)) { next = name; return; }
        (called, calledAge) = (name, 0);
        if ((!Goals.Made(name) || name is Goals.Trap or Goals.Hoop) && name is not (Goals.Reeds or Goals.Fork or Goals.Twigs or Goals.Feather or Goals.Hair) && !kept.heard.Contains(name)) kept.heard.Add(name); // reeds stand everywhere: the nearest are shown for the moment only
    }

    // --- places

    float Height(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    Vector3 On(Vector2 p) { var at = new Vector3(p.x, 0, p.y); at.y = Mathf.Max(Height(at), 0); return at; }
    CampSpot Thing(CampSpot.Kind kind)
    {
        CampSpot best = null;
        float near = float.MaxValue;
        foreach (var t in things) if (t && t.kind == kind && (t.transform.position - transform.position).sqrMagnitude is var d && d < near) (near, best) = (d, t);
        return best;
    }

    /// The nearest of the brook's deep still pools; from the camp the one PlacesBuilder.Stands leads the path to. Its mouth lies 80 m nearer, but the water there is 0.2 m deep and nothing bites.
    Vector3 Brookside()
    {
        var here = Flat(transform.position);
        int best = -1;
        for (int i = 0; i < Brook.Down.Length; i++) if (Brook.Down[i].deep > 0.7f && (best < 0 || (Brook.Down[i].at - here).sqrMagnitude < (Brook.Down[best].at - here).sqrMagnitude)) best = i;
        // Its lower end: trout stand facing the current, and a cast from below goes up the pool and comes back through it. From its middle the lure flew over its head among the stones.
        while (best < Brook.Down.Length - 1 && Brook.Down[best].deep > 0.55f) best++;
        return On(Brook.Down[best].at);
    }

    bool atBrook, away;
    Flask flask;
    /// Beside the brook, at whatever place of it.
    bool Beside()
    {
        var here = Flat(transform.position);
        for (int i = 0; i < Brook.Down.Length; i += 8) if ((Brook.Down[i].at - here).sqrMagnitude < 12 * 12) return true; // every four metres
        return false;
    }

    /// The nearest of what lies about, among the pieces of land around.
    Vector3? Nearest(Food food)
    {
        Vector3? best = null;
        foreach (var f in finds) if (f.food == food && !f.lid && (best is not { } b || (f.at - transform.position).sqrMagnitude < (b - transform.position).sqrMagnitude)) best = f.at;
        return best;
    }

    /// Something to be turned over for bait.
    Vector3? Lid()
    {
        Vector3? best = null;
        foreach (var f in finds) if (f.lid && f.food >= 0 && (best is not { } b || (f.at - transform.position).sqrMagnitude < (b - transform.position).sqrMagnitude)) best = f.at;
        return best;
    }

    static Vector3? Lair(string name) { foreach (var o in OldTrout.All) if (o && o.place == name) return o.transform.position; return null; }

    /// By the pool under the fall: the path ends 20 m from its middle, the water's nearest other places to fish lie 29 m off and more. The map's own round is 45 m wide and has the bend in it, where most catch their first trout.
    public static bool AtFall(Vector3 p) => Flat(p - Brook.Pool).sqrMagnitude < 22 * 22;

    static bool Unseen(string name) => SketchMap.Where(name) != null && !SketchMap.Known.Exists(p => p.name == name && p.visited);

    Boat Afloat => Thing(CampSpot.Kind.Boat) is { } spot ? spot.GetComponentInParent<Boat>() : null;

    /// Where a name leads now, or null.
    public Vector3? Where(string name) => name switch
    {
        null or "" => null,
        "야영지" => camp,
        Goals.Fire => camper.fire.transform.position,
        Goals.Pile => camper.woodpile.position,
        Goals.Block => Thing(CampSpot.Kind.Block)?.transform.position,
        Goals.Bed => Thing(CampSpot.Kind.Bed)?.transform.position,
        Goals.Rest => Thing(CampSpot.Kind.Rod)?.transform.parent.position,
        Goals.Boat => Thing(CampSpot.Kind.Boat)?.transform.position,
        Goals.Stream => NearestPost() ?? Brookside(),
        Goals.Bank => bank,
        Goals.Sunny => Sunny?.stand ?? Where(Beats.Bend),
        Goals.Lamp => lantern ? lantern.lantern.position : null,
        Goals.Bait => Lid(),
        Goals.Fork => rests ? rests.Left(transform.position, Far) : null,
        Goals.Rack => Thing(CampSpot.Kind.Dry)?.transform.position,
        Goals.Pot => Thing(CampSpot.Kind.Pot)?.transform.position,
        Goals.Bench => Thing(CampSpot.Kind.Bench)?.transform.position,
        Goals.Trader => Thing(CampSpot.Kind.Trade) is { isActiveAndEnabled: true } boat ? boat.transform.position : null,
        Goals.Trap => trap ? trap.Set ? trap.State.at : trap.Busy ? Where(Beats.Bend) : trap.At : null,
        Goals.Smoker => Thing(CampSpot.Kind.Smoke)?.transform.position,
        Goals.Cradle => Afloat?.Cradle?.position,
        Goals.Pole => Afloat?.Pole?.position,
        Goals.Crook => (stool ? stool.Crook : null) ?? (TryGetComponent<Shelf>(out var shelf) ? shelf.Crook : null),
        Goals.LogWall => TryGetComponent<ReflectorWall>(out var logs) ? logs.At : null,
        Goals.Bell => rests ? rests.Standing(transform.position) : null,
        Goals.Hoop => TryGetComponent<HoopAfloat>(out var hoop) ? hoop.Stake : null,
        Goals.OldFloat => TryGetComponent<Adrift>(out var adrift) ? adrift.At : null,
        Goals.Twigs => Nearest(Food.Twigs),
        Goals.Feather => Nearest(Food.Feather),
        Goals.Hair => Nearest(Food.Hair),
        Goals.Reeds => Reeds(),
        Goals.Ground => On(Grounds.Where(Grounds.Now)),
        Beats.Shore => bank ??= Bank(),
        Quarry.Spot => hunted != null && Quarry.Where(hunted, out float x, out float z) ? On(new Vector2(x, z)) : null,
        Beats.Pool => SketchMap.Where("폭포"),
        Beats.Run or Beats.Bend => NearestPost(name == Beats.Bend) ?? Where(Goals.Stream),
        Beats.Mouth => On(Grounds.Where(Feeding.Ground.Mouth)),
        Beats.Drop or Beats.Isle => Rower.Under ? name == Beats.Isle ? SketchMap.Where("섬") : null : Where(Goals.Boat),
        _ => SketchMap.Where(name) ?? Lair(name),
    };

    /// The very stones beside which it showed itself, on foot; the other waters have a name and a path of their own.
    static string Goes(string kind) => kind is "쏘가리" or Species.Catfish ? Quarry.Where(kind, out _, out _) ? Quarry.Spot : Beats.Shore : Quarry.Place(kind);

    static Vector2 Flat(Vector3 p) => new(p.x, p.z);

    /// The bank nearest to the tent (to the player, when far from it) from where a cast of about a second lands among fish, by the same rule as the float asks: Species.Bites.
    /// Loaded for a second the 3.7 m float rod lays its float 29 m out (FishingSim.Pace; the ring shows it): Fishable asks from 23 to 31. Before the tent fish come from about 22 m on; where half a cast is enough the bank lies 44 m away.
    Vector3? Bank()
    {
        const float Second = 30; // metres: what the words ask for, a press of about a second
        var from = Flat(camp - transform.position).magnitude < 150 ? camp : transform.position;
        for (float r = 0; r < 160; r += 2)
            for (int i = 0; i < 32; i++)
            {
                var p = from + Quaternion.Euler(0, i * 11.25f, 0) * Vector3.forward * r;
                float h = Height(p);
                if (h < 0.03f || h > 0.8f) continue; // dry feet, as PlacesBuilder.Stands
                for (int k = 0; k < 16; k++)
                {
                    var over = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward;
                    if (!Fishable(p, over)) continue;
                    lands = new Vector3(p.x, WaterLevel.Still(p), p.z) + over * Second;
                    return new Vector3(p.x, Mathf.Max(h, 0), p.z);
                }
            }
        return null;
    }

    /// Deep enough under the boat for something to bite now.
    bool Over(Vector3 p) => Species.Bites(new global::Spot { waters = Waters.Lake, depth = -Height(p), hour = Day.Hour, clock = Save.Clock() });

    /// No water four metres off on any side, as Fishable asks of a bank.
    bool Inland()
    {
        for (int i = 0; i < 16; i++) { var p = transform.position + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * 4; if (Height(p) < WaterLevel.Still(p) - 0.1f) return false; }
        return true;
    }

    bool Fishable(Vector3 p, Vector3 over)
    {
        if (Height(p + over * 4) > -0.1f) return false;
        for (int turn = -20; turn <= 20; turn += 20) // nobody casts quite straight
            for (float far = 23; far <= 31; far += 4)
                if (!Species.Bites(new global::Spot { waters = Waters.Lake, depth = -Height(p + Quaternion.Euler(0, turn, 0) * over * far), hour = Day.Hour, clock = Save.Clock() })) return false;
        return Open(new Vector3(p.x, Mathf.Max(Height(p), 0) + 1.5f, p.z), over);
    }

    /// No rock or tree in the way of a cast, nor close at the side of it.
    static bool Open(Vector3 from, Vector3 way)
    {
        for (int turn = -60; turn <= 60; turn += 30) if (Physics.Raycast(from, Quaternion.Euler(0, turn, 0) * way, Mathf.Abs(turn) > 30 ? 3 : 14)) return false;
        return true;
    }

    Vector3? reeds;
    Vector3 reedsFrom = Vector3.one * 1e6f;
    /// The nearest thick reeds in water a crucian feeds in, looked for again after some steps.
    Vector3? Reeds()
    {
        if ((transform.position - reedsFrom).sqrMagnitude < 20 * 20) return reeds;
        reedsFrom = transform.position;
        reeds = null;
        for (float r = 4; r < 120; r += 4)
            for (int i = 0; i < 24; i++)
            {
                var p = transform.position + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * r;
                if (Height(p) is < -0.6f and > -1.7f && Shallows.At(p).weeds > 0.6f) return reeds = new Vector3(p.x, 0, p.z);
            }
        return null;
    }

    /// The last two words of a ground's name.
    string Brief(string ground)
    {
        if (today.whole == ground) return today.brief;
        var w = ground.Split(' ');
        today = (ground, w.Length > 2 ? string.Join(' ', w[^2..]) : ground);
        return today.brief;
    }

    bool Baited => angler.Way == Tackle.Float && angler.Bait != Angler.None;
    bool thrown; // with bait on the hook, when `caught` fish had been
    int caught;
    float soaked; // seconds a line has been out since
    const float Patience = 300; // so long without a fish: the brook may be worth a try

    Goals.Now Look()
    {
        Nearest();
        var all = Angler.Catches;
        var sim = camper.fire.Sim;
        int stream = 0, dark = 0;
        float far = Flat(Brookside() - transform.position).magnitude;
        if (!thrown && Baited && angler.InWater) (thrown, caught, soaked) = (true, all.Count, 0);
        kinds.Clear();
        atBrook = Beside();
        kept.fall |= AtFall(transform.position);
        foreach (var c in all)
        {
            kinds.Add(c.kind);
            kept.fall |= Beats.Of(c) == Beats.Pool; // a journey from before this was kept
            if (c.where == "개울" || Beats.Of(c) is Beats.Pool or Beats.Run or Beats.Bend) stream++; // by its place in the notebook: one from above the fall was not counted, and an old journey sent there again
            if (c.hours % 24 is > 19.5 or < 5) dark++;
        }
        // The fly at the rod's tip touches the water where one stands by it, and floats there as if thrown: at the pool the corner changed every two seconds between "throw" and "let it drift".
        // In a riffle it is off the water for a second now and then (dry): still the same cast.
        string match = angler.Pursuit is not { State: ChaseState.Taken } ? Match : null;
        Midges.Sought = match != null;
        bool cast = (angler.LineOut || angler.Way == Tackle.Fly && dry < 2.5f && !flying) && (angler.Way != Tackle.Fly || angler.Loop is { } loop && loop.Out > FlyLine.Least + 0.8f);
        return new Goals.Now
        {
            fight = angler.Sim?.Fish == FishState.Hooked, held = angler.Holding, way = (int)angler.Way, lost = angler.Way == Tackle.Lure && angler.Bare, spares = angler.Spares, nymph = angler.Nymph, match = match, soft = angler.SoftTake, took = angler.Way == Tackle.Lure && angler.Pursuit is { State: ChaseState.Taken } || angler.Sim?.Fish is FishState.Nibbling or FishState.Taking, cast = kept.cast |= cast && (angler.Way == Tackle.Fly || angler.InWater), afloat = cast && !angler.Aground && home <= 1 && !spoilt, shallow = angler.TooShallow || cast && angler.Thin, marked = Throwing, stuck = angler.Sim is { Stuck: true, LineBroken: false }, weed = angler.SnagInWeed, casts = midcast, post = Learning && !there && !midcast, /* thrown from elsewhere: "walk to your place" stood over "let go now" */ away = away = !Rower.Under && !atBrook && Inland(), dry = angler.Aground, bag = camper.FishInBag > 0 || camper.Cooking != null, roasting = camper.Cooking != null, log = camper.HasLog || sim.Logs.Count > 0, laid = sim.Logs.Count > 0 && !camper.HasLog, bare = camper.Bare, lit = sim.Lit,
            trap = Trapping(), trader = !Fresh && !Hint.Told("trader") && !Hint.Told(global::Trader.Empty((int)(Save.Clock() / 24))) && Where(Goals.Trader) != null, falls = !kept.fall, wood = Day.Hour > 17 && Unseen("잠긴 나무"), bench = !Hint.Told("bench") && Thing(CampSpot.Kind.Bench), ate = kept.ate, bait = kept.bait |= thrown && !cast && (all.Count > caught || soaked > Patience) || angler.Way != Tackle.Float && cast, baited = Baited, empty = angler.Way == Tackle.Float && angler.Bait == Angler.None && (thrown || kept.bait), rain = Weather.Now.Rain > 0.1f, worm = pouch && (pouch.Has(Food.Worm) || pouch.Has(Food.Caddis) || pouch.Has(Food.Hopper) || pouch.Has(Food.Scrap)), slept = kept.slept,
            rod = kept.rod |= angler.Way != Tackle.Float, boat = kept.boat |= Rower.Under && cast, aboard = Rower.Under, rowing = Rower.Under && Rower.Under.Stowed < 1, moored = Rower.Under && Rower.Under.Sim.Anchor != null, over = Rower.Under && Over(Rower.Under.Sim.At), lamp = lantern && lantern.Busy ? 1 : Lamplight.Set ? 2 : 0, night = Day.Hour is > 19.5f or < 4.5f, brook = far < 25 || post != null, riffle = far >= 25 && post == null && atBrook, nearing = far is > 130 and < 200, hearth = Flat(camper.fire.transform.position - transform.position).sqrMagnitude < 6 * 6, camp = Flat(camper.fire.transform.position - transform.position).sqrMagnitude < 40 * 40, slung = rods && rods.Slung > 0, floats = rods && rods.Slung == 0,
            fish = all.Count, kinds = kinds.Count, stream = stream, dark = dark,
            ground = Brief(Grounds.Name(Grounds.Now)), wish = wish, wishAt = wishAt, rig = rig, back = back, old = old != null, care = care, wormless = wormless, noon = noon,
            ledger = angler.Way == Tackle.Float && angler.Ledger, waits = angler.Laid && angler.Thrown, beside = angler.Laid && angler.Thrown && !angler.Far, // in the boat's cradle it may lie with nothing out
             rings = angler.Rung, tea = flask ? flask.Left : 0, soup = flask && flask.Soup, dried = pouch && Warmth.Fed < 0.3f && pouch.Has(Food.Dried) && Warmth.ColdAt(eye.position.y) > 0.1f, seat = (stool || TryGetComponent(out stool)) && (stool.Sat || stool.Near(5)) ? stool.Sat ? 2 : 1 : 0,
            lead = rig?.Contains("봉돌") == true && !angler.Ledger, onWorm = rig?.StartsWith(Pouch.Name(Food.Worm)) == true, there = !away && Where(wishAt) is { } water && Flat(water - transform.position).magnitude < 35,
            ready = ready?.words, readyKeys = ready?.keys, readyAt = ready is { feed: true } ? Goes(hunted) : Goals.Bait,
        };
    }

    readonly Dictionary<string, int> amiss = new();
    (string kind, int day) after;
    int looks;
    /// Every two seconds that a line lies out for the fish one is after, at its place and hour: what is amiss with it (Quarry.Missing). After two minutes the notebook knows it.
    void Vain(double clock)
    {
        if (after != (hunted, (int)(clock / 24))) { after = (hunted, (int)(clock / 24)); amiss.Clear(); looks = 0; }
        if (!angler.LineOut || !angler.InWater && angler.Way != Tackle.Fly || angler.Sim.Fish == FishState.Hooked || ++looks % 8 != 0) return;
        var at = angler.Sim.FloatPosition;
        if (angler.Reach() != Quarry.Place(hunted) && !(Quarry.Where(hunted, out float x, out float z) && Flat(at - new Vector3(x, 0, z)).magnitude < 30)) return;
        if (Quarry.Missing(hunted, angler.Under, angler.Way == Tackle.Float && angler.Bait == Angler.None, Chum.Cloud(at, clock) > 0.05f) is not { } what) return;
        amiss[what] = amiss.GetValueOrDefault(what) + 1;
        if (amiss.Values.Sum() is var many && many >= 60 && many % 15 == 0 && Save.Open) Quarry.Tried(hunted, amiss.OrderByDescending(a => a.Value).First().Key, clock);
    }

    /// The goal and the list of places, a few times a second.
    public void Think()
    {
        if (forage) forage.Gather(finds);
        double clock = Save.Clock();
        Wishes.Choose(Angler.Catches, clock, Rower.Under || Thing(CampSpot.Kind.Boat));
        (wish, wishAt, rig, back, wormless) = (null, null, null, false, false);
        var today = Wishes.Of((int)(clock / 24), Angler.Catches);
        noon = Sighting(today.Exists(t => !t.done && t.wish.back == Noon.Plan), clock);
        if (noon == 0 && Diary.PartOf(clock) == "낮") today.RemoveAll(t => t.wish.back == Noon.Plan); // under cloud, or late in the afternoon
        var first = Wishes.Next(today, clock);
        if (first is { } w) (wish, wishAt, rig, back, wormless) = (w.Corner(clock), w.Hunt ? Goes(w.kind) : w.back == Noon.Plan ? Goals.Sunny : w.place, w.Rig, kept.slept && w.back != null && w.kind != null && w.part == Diary.PartOf(clock), w.back?.StartsWith(Pouch.Name(Food.Worm)) == true && pouch && !pouch.Has(Food.Worm) && !Baited);
        old = back && first?.Old == true ? first?.kind : null;
        care = old == null ? null : Elders.Care(first?.Step);
        // Come within a cast of its lie: there it is, ringed once; the mark over it has its name and how far it is.
        bool by = old != null && Where(wishAt) is { } lie && Flat(lie - transform.position).magnitude < 35;
        if (by && !beside && Level > 0) Glow.Note(null, Where(wishAt).Value, 0.8f, 10, 0, 1);
        beside = by;
        var hunt = today.Find(t => !t.done && t.wish.Hunt).wish;
        hunted = hunt.kind;
        if (hunted != null && hunt.part == Diary.PartOf(clock)) Vain(clock);
        ready = hunted == null || Rower.Under ? null : Quarry.Ready(today, clock, (pouch ? pouch.Count(Food.Worm) : 0) + (Baited ? 1 : 0), Chum.Count > 0);
        var now = Look();
        var next = Goals.Next(now);
        if (goal.key != null && (next.key != goal.key && Goals.Done(goal.key, now) || goal.key == "noon" && next.key != "noon" && Noon.Done((int)(clock / 24), Angler.Catches) || goal.key is "wish" or "back" && next.words != goal.words && today.Exists(t => t.done && t.wish.Corner(clock) == goal.words))) (ticked, tickAge) = (goal.words, 0);
        if (next.key != goal.key) stood = 0;
        goal = next;
        if (goal.where == Goals.Bank && (bank == null || (search -= 0.25f) < 0)) { search = 3; if (bank is not { } b || (b - transform.position).magnitude > 60) bank = Bank(); }
        goalAt = Where(goal.where);
        if (now.roasting) Hint.Drop("가방에 물고기가 있다"); // it lay over what the fish does
        if (now.lit || now.log && !now.laid) Hint.Drop("물고기를 구우려면"); // done, it came back under the words of the fire
        if (!now.away) Hint.Done("to water");
        if (now.way != 2 && Hint.Told("float 개울")) Hint.Done("float 개울"); // the rod has been changed
        if (!walker.Gazing && Goals.Beside(now, goal.key, Level == 0) is { key: { } key } here) Hint.While(key, here.words);
        if (Goals.Hook(now) is { key: { } bare } hook && !Hint.Told(bare) && Hint.Clear && Hint.First(bare)) Hint.Explain(hook.words);
        if (Goals.Wet(now) is { key: { } falls } wet) Hint.While(falls, wet.words);
        if ((kept.ate || now.fish > 1) && camper.HandsFree && !Busy && !walker.Gazing) Hint.While("notebook", Notebook.Told); // not when the first fish is kept: there the fire is next
        Crafting(now.away);
        Lost();
        // Near by a place has no mark: what was just spoken of is ringed and named there.
        if (Level > 0 && calledAge < 15 && !((making || TryGetComponent(out making)) && making.Busy) && called is Goals.Fork or Goals.Rack or Goals.Pot or Goals.Bench or Goals.Twigs or Goals.Feather or Goals.Hair or Goals.Smoker or Goals.Cradle or Goals.Pole or Goals.Crook or Goals.LogWall or Goals.Bell && Where(called) is { } said && (said - eye.position).sqrMagnitude < 12 * 12)
            Glow.Note(called, said + Vector3.up * (called == Goals.Rack ? 1.1f : called == Goals.Smoker ? 0.7f : called == Goals.LogWall ? 0.4f : 0), called is Goals.Rack or Goals.Smoker or Goals.LogWall ? 0.5f : 0.25f, 0.6f, 0, Mathf.Clamp01(15 - calledAge));
        // Nobody looks for resin on a trunk by himself: from the path it is ringed and named, close by the bark's own outline is enough.
        if (Level > 0 && forage && !forage.Busy)
            foreach (var f in finds)
                if (f.food == Food.Resin && (f.at - eye.position).magnitude is > 2.2f and < 10 and var off && Vector3.Dot(eye.position - f.at, f.bark.outward) > 0.3f * off)
                    Glow.Note(Name(f.food), f.at, 0.17f, 0.6f, 0.08f, Mathf.InverseLerp(10, 8.5f, off));
        Slack();

        foreach (var s in spots) spare.Push(s);
        spots.Clear();
        void New(string name, Vector3 at, bool goal, bool own)
        {
            foreach (var s in spots) if (s.name == name) return;
            if (!spare.TryPop(out var spot)) spot = new Spot();
            (spot.name, spot.at, spot.goal, spot.own) = (name, at, goal, own);
            spot.led = name is not (Lands or Post) && (goal || own || name == called) ? Along(name, at) : null; // the others show where places lie, not how one gets there
            spots.Add(spot);
        }
        void Add(string name, string as_ = null, bool goal = false)
        {
            if (name == Goals.Trap && trap && trap.Busy && !goal) return; // in the arms it needs no mark
            if (Where(name) is { } at) New(as_ ?? name, at, goal, false);
        }
        angler.Brookward = goal.key == "stream" && Goals.ToBrook(now);
        if (Level == 0) return;
        // On the bank the mark moves out to where to throw. On the first evening the sun and its glitter stood straight before whoever came from the tent, and there one looked for the float; fish are 34 degrees to the left.
        if (Learning && !there) New(Post, post.Value.stand, true, false);
        if (Throwing || Learning && noon < 2) New(Lands, Eyed, true, false); // at noon not before one stands, as its ring (Outline)
        else if (!Learning) Add(goal.where, goal.where == Goals.Ground ? now.ground : beside && goal.where == wishAt ? "큰 " + old : null, true);
        if (kept.marked) New("표시", On(new Vector2(kept.x, kept.z)), false, true);
        // Sent to the brook with the line still out, one who had never been there saw no way to it: the marks rest while a line is in the water.
        sent = now.afloat && (angler.Brookward || now.shallow && now.way == 1 && !now.brook);
        if (sent) Hear(Goals.Stream);
        if (called != null && calledAge < Shown) Add(called);
        if (Level < 2) return;
        Add("야영지");
        foreach (var name in kept.heard) if (!InCamp(name)) Add(name);
        foreach (var place in SketchMap.Known) Add(place.name);
        Add(Goals.Boat);
        foreach (var s in spots) s.turn = s.goal ? -2 : s.own || s.name == called ? -1 : Vector3.Angle(Flat(eye.forward), Flat((s.led?.now ?? s.at) - transform.position));
        spots.Sort(ByTurn);
    }

    static readonly Comparison<Spot> ByTurn = (a, b) => a.turn.CompareTo(b.turn);

    const string Lands = "던질 곳";
    bool Throwing => Learning ? there : goal.where == Goals.Bank && bank is { } stand && Flat(stand - transform.position).magnitude < 6;
    Vector3 Ring => Learning ? post.Value.lands : lands;

    Trap trap;
    /// Until one has lifted it once: after that one knows how.
    int Trapping()
    {
        if (Gear.Level(Gear.Thing.Trap) == 0 || !trap && !TryGetComponent(out trap) || Diary.Seen.Exists(s => s.what.StartsWith("trap "))) return 0;
        return trap.Set ? trap.Ready ? 3 : 0 : trap.Busy ? 2 : Day.Hour is > 15.5f and < 19 ? 1 : 0;
    }

    /// Things that stand in the camp have no place among the far marks: the camp has.
    static bool InCamp(string name) => name is Goals.Fire or Goals.Pile or Goals.Block or Goals.Bed or Goals.Rest or Goals.Lamp or Goals.Rack or Goals.Pot;

    /// Neither a new goal nor an explanation for a while: time for what can as well be told later.
    public bool Settled => stood >= Pace.Pause && Hint.Rested;

    // --- every frame

    bool Quiet => Time.timeScale == 0 || !Save.Open || walker.Gazing || Peering.Below || walker.HandsFull && !journal.Map;
    /// The fly lies out on the water: not in the air, nor hanging from the tip into it.
    bool Floats => angler.Way == Tackle.Fly && !flying && angler.Loop is { } line && line.Wet && line.Out > FlyLine.Least + 0.8f;
    /// Something is going on that wants the eyes: a line in the water, a fish, food over the fire.
    // Not with the float in thin water: told to throw farther, one looked for the place to throw at, and its mark was gone.
    /// A fish is at the bait or on the hook: until it is landed or lost only the marks of the strike and the fight (LineSign) show. Not for a rod left far behind, where the way back to it is what is asked for.
    bool Bitten => angler && angler.isActiveAndEnabled && !angler.Far && (angler.Fighting || !angler.Laid && angler.Sim is { Fish: FishState.Nibbling });
    bool Busy => angler && angler.isActiveAndEnabled && (angler.Engaged || Floats || angler.Sim is { LineLength: > 3 } && !angler.Laid) && !(Throwing && angler.TooShallow) || camper.Cooking != null || camper.AtWork;

    /// What a frame thinks, without keys or outlines: the checks call it themselves.
    public void Step(float dt)
    {
        (tickAge, calledAge, stood) = (tickAge + dt, calledAge + dt, stood + dt);
        Hint.Pass(dt);
        if (thrown && angler.LineOut) soaked += dt;
        Reckon();
        if ((wait -= dt) < 0) { wait = 0.25f; Next(); Think(); Noon.Marked = noon == 3 && there; }
        foreach (var led in ways.Values) led.now = Vector3.Lerp(led.now, led.to, 1 - Mathf.Exp(-3 * dt));
        Read(dt);
        Casts(dt);
    }

    void Update()
    {
        if (Time.timeScale == 0 || !Save.Open) return;
        float dt = Time.deltaTime;
        if (Controls.Pressed(Key.H) && UnityEngine.Cursor.lockState == CursorLockMode.Locked)
        {
            (before, Settings.Now.guide) = Level == 0 ? (before, before) : (Level, 0);
            Settings.Remember();
            Hint.Say(Level == 0 ? "안내를 숨겼습니다.  H  다시 보기" : "안내를 다시 보여 줍니다");
        }
        Step(dt);
        if ((listed -= dt) < 0) { listed = 10; things = FindObjectsByType<CampSpot>(FindObjectsInactive.Include); }
        bool all = Level > 0 && !Quiet && !journal.Map && Controls.Held(Key.V);
        calm = Mathf.MoveTowards(calm, Busy && !all ? 0 : 1, dt * 1.5f);
        others = Mathf.MoveTowards(others, Bitten && !all ? 0 : 1, dt * (Bitten ? 5 : 1.5f)); // gone before the strike is over
        look = Mathf.MoveTowards(look, all ? 1 : 0, dt * 5);
        Glow.Through = look * Behind;
        if (Level > 0 && !Quiet && !journal.Map)
        {
            if ((seen -= dt) < 0) { seen = 0.1f; Outline(all); }
            Aim();
            if ((played += dt) > 25 && !Busy) Hint.While("look round", "V 누르고 있기  둘레에서 쓸 수 있는 것과 갈 곳 보기");
            float away = played > 60 && !Busy && goalAt is { } to ? Flat(to - transform.position).magnitude : 0;
            if (Rower.Under) away = 0; // neither paths nor running out there
            if (away > 60) Hint.While("map", "M  지도에 내 자리와 갈 곳이 보입니다. 갈림길에는 푯말이 있습니다");
            if (away > 100 && Hint.Told("map")) Hint.While("run", "갈 곳이 멉니다   Shift  달리기");
        }
        Pencil();
    }

    void LateUpdate() { if (glow) glow.enabled = Glow.Tick(Time.deltaTime); }

    Glow.Shape aim, target, standing;
    float met; // how strongly the ring one throws at answers the other lying in it
    /// Where the float or the lure comes down if the button is let go now: how far a longer press goes is seen, not learnt by casts over the brook into the wood.
    /// It stays until it is down there. Not the fly's, whose line lays it. Paler than the ring one throws at; red and in pieces where there is no water, and seen through the wood it falls into.
    public void Aim()
    {
        met = Mathf.MoveTowards(met, 0, Time.deltaTime * 0.8f);
        if (Level == 0 || angler.Lands is not { } at) { aim = null; return; }
        if (Throwing && Flat(at - Ring).magnitude < (!Learning ? 1.5f : angler.Way == Tackle.Fly ? Mathf.Min(Round, Spread / 2) : Round)) Target(met = 1);
        bool dry = WaterLevel.Still(at) - Height(at) < 0.05f;
        aim = Glow.At(at + Vector3.up * 0.1f, 0.5f + 0.03f * Flat(at - eye.position).magnitude, dry ? new Color(1, 0.3f, 0.16f) : new Color(0.4f, 0.8f, 1), 1.2f, dry ? -2 : -1, aim);
    }

    /// The ring one throws at, filled; it lights up while the throw would come down in it.
    void Target(float bright, float form = -1.25f) => target = Glow.At(Ring + Vector3.up * 0.1f, Learning ? Round : 2, Color.Lerp(Glow.Warm, new Color(1, 0.9f, 0.6f, 1), bright), Lasts, form, target);

    /// What can be used, near by; everything useful while looking round.
    public void Outline(bool all)
    {
        Glow.Eye = eye.position;
        if (all)
        {
            Useful(Far, true);
            foreach (var u in useful) Light(u, Glow.Bright, false);
            foreach (var n in Glow.Noted) if ((n.at - eye.position).sqrMagnitude < Far * Far) Glow.At(n.at, n.radius, Glow.Water, Lasts, n.tall);
            return;
        }
        if (Bitten) return;
        foreach (var n in Glow.Noted) if (n.called > 0) Glow.At(n.at, n.radius, new Color(1, 0.72f, 0.25f, 0.8f * n.called * others), Lasts, n.tall);
        // Come down, the fly is seen in the ring it was thrown at, a moment before that goes.
        if (Throwing && Floats && fresh < 1) Target(Flat(angler.Loop.Fly - Ring).magnitude < Round ? 1 : 0, -1.3f); // its edge only: the fill lay over the fly and paled it
        if (Busy || stool && stool.Busy) return; // both arms round the log: nothing here can be used
        // What the task is about, from farther off: its mark fades as one comes near, and the thing itself takes over.
        // Thrown from elsewhere, neither shows: "now!" stood over a ring no throw from there reaches, and a place to walk to first.
        // At noon one thing at a time: first where to stand.
        if (Throwing || Learning && !midcast && noon < 2) Target(met);
        if (Learning && !there && !midcast) standing = Glow.At(post.Value.stand + Vector3.up * 0.1f, 0.6f, Glow.Bright, Lasts, -1.4f, standing);
        if (Wanted is { } thing) Glow.Hum(thing, Glow.Warm, Lasts);
        // The wood it hides under too: at dusk it was one dark lump more.
        if (goal.where == Goals.Bait) foreach (var f in finds) if (f.lid && f.body && f.at == goalAt && (f.at - eye.position).sqrMagnitude < Wide * Wide) Glow.Hum(f.body, Glow.Warm, Lasts);
        Useful(Hand);
        if (Under() is { } spot) Glow.Show(spot, Glow.Bright, Lasts);
        else
        {
            int best = -1;
            float most = 0.97f;
            for (int i = 0; i < useful.Count && useful[i].far < 2.2f; i++) if (Ahead(useful[i]) is var a && a > most) (most, best) = (a, i);
            if (best >= 0) Light(useful[best], Glow.Bright, false);
        }
        if (Level < 2 || camper.Seated && angler.Laid) return; // one who waits by the bell looks at the water: only what is looked at lights up
        int n6 = 0;
        foreach (var u in useful)
        {
            if (Ahead(u) < 0.7f) continue;
            if (n6++ > 5) break;
            Light(u, new Color(Glow.Warm.r, Glow.Warm.g, Glow.Warm.b, Glow.Warm.a * Mathf.InverseLerp(Hand, Hand - 2, u.far)), true);
        }
    }

    /// There to be used, and not in the hand already: the carried lantern had a golden line round it all the way.
    bool Stands(CampSpot t) => t && t.isActiveAndEnabled && !(t.kind == CampSpot.Kind.Lantern && lantern && lantern.Busy);

    /// The thing the task is about, when it stands in sight of here.
    CampSpot Wanted
    {
        get
        {
            if (goalAt is not { } at || (at - eye.position).sqrMagnitude > Wide * Wide) return null;
            foreach (var t in things) if (Stands(t) && (t.transform.position - at).sqrMagnitude < 0.5f) return t;
            return null;
        }
    }

    float Ahead(in Use u) => Vector3.Dot((u.at - eye.position).normalized, eye.forward);

    static void Light(in Use u, Color colour, bool hum)
    {
        if (u.parts == null) One(u.body);
        else foreach (var b in u.parts) One(b);
        void One(Component b) { if (hum) Glow.Hum(b, colour, Lasts); else Glow.Show(b, colour, Lasts); }
    }

    CampSpot Under()
    {
        int n = Physics.SphereCastNonAlloc(eye.position, 0.07f, eye.forward, hits, Arm, ~0, QueryTriggerInteraction.Ignore);
        CampSpot best = null;
        float near = float.MaxValue;
        for (int i = 0; i < n; i++)
            if (hits[i].distance < near && !hits[i].collider.transform.IsChildOf(transform)) (near, best) = (hits[i].distance, hits[i].collider.GetComponentInParent<CampSpot>());
        return best;
    }

    struct Use { public Component body; public Transform[] parts; public string name; public Vector3 at; public float far, rank, named; } // named: from how near it has its name
    readonly List<Use> useful = new();
    readonly List<Forage.Find> finds = new();

    /// Fills `useful` with what lies within so many metres, the nearest first; looking round, what is in the middle of the view before what is as near beside it.
    void Useful(float within, bool round = false)
    {
        useful.Clear();
        foreach (var t in things) if (Stands(t)) Add(t, null, Name(t), t.transform.position, Loose(t) || t.kind is CampSpot.Kind.Lantern or CampSpot.Kind.Pot or CampSpot.Kind.Block or CampSpot.Kind.Flask or CampSpot.Kind.Cup or CampSpot.Kind.Rod or CampSpot.Kind.Lure or CampSpot.Kind.Rest or CampSpot.Kind.Dry or CampSpot.Kind.Bench or CampSpot.Kind.Smoke ? 5 : Wide);
        foreach (var f in finds) if (f.food >= 0 && f.body) Add(f.body, f.lid || f.gone.Length == 0 || f.food == Food.Resin ? null : f.gone, f.food == Food.Worm && !f.lid ? "지렁이" : Name(f.food), f.at, Wide);
        void Add(Component body, Transform[] parts, string name, Vector3 at, float named)
        {
            float far = (at - eye.position).magnitude, rank = round ? Rank(at) : far;
            if (far > within) return;
            int i = useful.Count;
            while (i > 0 && useful[i - 1].rank > rank) i--;
            useful.Insert(i, new Use { body = body, parts = parts, name = name, at = at, far = far, rank = rank, named = named });
        }
    }

    /// How far, and twice that and more beside the view.
    float Rank(Vector3 at) => (at - eye.position).magnitude * 3 - 2 * Vector3.Dot(at - eye.position, eye.forward);
    /// Of several with one name only one has it written.
    bool Foremost(List<(string name, Vector3 at, float radius, float until, float tall, float called)> noted, string name, float rank) { foreach (var o in noted) if (o.name == name && Rank(o.at) < rank) return false; return true; }

    /// A split piece lying by the block, not the stack: the stack is only a parent of its logs and has no collider of its own.
    static bool Loose(CampSpot t) => t.kind == CampSpot.Kind.Wood && t.TryGetComponent<Collider>(out _);
    static string Name(CampSpot t) => t.kind switch
    {
        CampSpot.Kind.Fire => "모닥불", CampSpot.Kind.Wood => Loose(t) ? "장작" : "장작더미", CampSpot.Kind.Seat => "앉을 자리", CampSpot.Kind.Lantern => "등불", CampSpot.Kind.Pot => "냄비", CampSpot.Kind.Bed => "침낭",
        CampSpot.Kind.Block => "도끼", CampSpot.Kind.Flask => "보온병", CampSpot.Kind.Cup => "잔", CampSpot.Kind.Boat => "배", CampSpot.Kind.Trade => "상인의 배", CampSpot.Kind.Bath => "온천", CampSpot.Kind.Rod => "낚싯대", CampSpot.Kind.Lure => "루어", CampSpot.Kind.Rest => "받침", CampSpot.Kind.Dry => "생선 말리는 장대", CampSpot.Kind.Smoke => "훈연대", CampSpot.Kind.Bench => "작업대", _ => "",
    };

    static string Name(Food f) => f switch { Food.Caddis => "돌 밑 물벌레", Food.Worm => "나무 밑 지렁이", _ => Pouch.Name(f) };

    // --- the map

    /// With the map open the mouse and the right stick move a pencil over it; the left button puts a mark there or takes it away.
    void Pencil()
    {
        if (!journal.Map) { mapped = false; return; }
        if (!mapped) { mapped = true; pen = SketchMap.Dot(transform.position); drawnAt = transform.position; }
        pen += Controls.Pen(Settings.Now.sensitivity, Settings.Now.padSensitivity) * 26;
        pen = new Vector2(Mathf.Clamp(pen.x, 0, SketchMap.Size.x), Mathf.Clamp(pen.y, 0, SketchMap.Size.y));
        bool put = Controls.LeftPressed;
        if (put)
        {
            var land = SketchMap.At(pen);
            kept.marked = !kept.marked || (SketchMap.Dot(new Vector3(kept.x, 0, kept.z)) - pen).magnitude > 40;
            if (kept.marked) (kept.x, kept.z) = (land.x, land.z);
            Think();
        }
        if (put || (transform.position - drawnAt).magnitude > 6) { drawnAt = transform.position; notebook.Open(Notebook.MapAt); }
    }

    public static readonly Color Red = new(0.72f, 0.13f, 0.08f);

    /// Dots within which two things are one drawing on the map.
    public const float Together = 40;
    public Vector3? GoalAt => goalAt;
    /// Where the mark of a place stands now: on the way there, when a path leads to it. For the checks, which walk after it.
    public Vector3? Mark(string name) => spots.Find(s => s.name == name) is { } s ? s.led?.now ?? s.at : null;

    /// Red pencil on the page: the way to the goal, here, the goal, the boat, places heard of and one's own mark; then the key to these signs. `turn` in degrees, clockwise.
    public IEnumerable<(Ink.Icon icon, Vector2 dot, float size, string words, float turn)> OnMap()
    {
        var here = SketchMap.Dot(transform.position);
        bool close = false;
        foreach (var s in spots)
        {
            var dot = SketchMap.Dot(s.at);
            if (!s.goal || !SketchMap.Inside(dot)) continue;
            // Along the path, or straight there where none leads.
            float far = (dot - here).magnitude, at = 44;
            var last = here;
            foreach (var next in s.led != null ? net.Points(s.led.way, s.led.from).Select(p => SketchMap.Dot(new Vector3(p.x, 0, p.y))) : new[] { dot })
            {
                float step = (next - last).magnitude, turn = 90 - Mathf.Atan2(next.y - last.y, next.x - last.x) * Mathf.Rad2Deg;
                for (; at < step; at += 26) if (Vector2.Lerp(last, next, at / step) is var p && SketchMap.Inside(p) && (p - dot).magnitude > 40) yield return (Ink.Icon.Dash, p, 20, null, turn);
                (at, last) = (at - step, next);
            }
            yield return (Ink.Icon.Ring, dot, 64, SketchMap.Known.Exists(p => p.name == s.name && p.visited) ? null : s.name, 0); // its name in ink is enough
            close = far < 160; // its ring is enough of a word
        }
        // Places heard of and not yet drawn, and the boat when it was left somewhere.
        foreach (var name in kept.heard) if (name != goal.where && name != Goals.Boat && !InCamp(name) && !SketchMap.Known.Exists(p => p.name == name) && Where(name) is { } at && SketchMap.Inside(SketchMap.Dot(at))) yield return (Ink.Icon.Diamond, SketchMap.Dot(at), 34, name, 0);
        if (goal.where != Goals.Boat && Where(Goals.Boat) is { } boat && SketchMap.Dot(boat) is var moored && (moored - SketchMap.Dot(camp)).magnitude > Together && SketchMap.Inside(moored)) yield return (Ink.Icon.Diamond, moored, 34, Goals.Boat, 0);
        if (kept.marked) yield return (Ink.Icon.Cross, SketchMap.Dot(new Vector3(kept.x, 0, kept.z)), 52, null, 0);
        if (SketchMap.Inside(here)) yield return (Ink.Icon.Arrow, here, 48, close ? null : "여기", transform.eulerAngles.y);

        var key = SketchMap.Key;
        Vector2 Row(int i) => new(key.x + 34, key.yMax - 34 - i * 55);
        yield return (Ink.Icon.Arrow, Row(0) + new Vector2(key.width - 90, 0), Small, "북", 0);
        yield return (Ink.Icon.Arrow, Row(0), Small, "여기, 보는 쪽", 45);
        yield return (Ink.Icon.Ring, Row(1), Small, "지금 할 일이 있는 곳", 0);
        yield return (Ink.Icon.Diamond, Row(2), Small, "말로 들은 곳, 배", 0);
        yield return (Ink.Icon.Cross, Row(3), Small, "내 표시", 0);
        yield return (Ink.Icon.Tick, Row(4), Small, Controls.Words("왼쪽 버튼  표시하고 지우기"), 0);
    }

    /// The size of a sign in the key: its words are smaller too.
    const float Small = 30;
    public static int Letters(float size) => size == Small ? 42 : 52;

    public static void Mark(VisualElement page, LastPage paper, IEnumerable<(Ink.Icon icon, Vector2 dot, float size, string words, float turn)> marks)
    {
        foreach (var (icon, dot, size, words, turn) in marks)
        {
            float y = SketchMap.Size.y - dot.y;
            var box = LastPage.Box(page, dot.x - size / 2, y - size / 2, size, size);
            box.style.backgroundImage = Ink.Picture(icon);
            box.style.unityBackgroundImageTintColor = Red;
            box.style.rotate = new Rotate(turn);
            if (words == null) continue;
            int n = page.childCount, letters = Letters(size);
            paper.Write(page, dot.x + size * 0.6f + 6, y - letters * 0.65f, 700, words, letters);
            for (; n < page.childCount; n++) page[n].Query<Label>().ForEach(l => l.style.color = Red);
        }
    }

    // --- on the screen

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Level == 0 || Quiet && !(OnRock && Time.timeScale != 0)) return;
        Ink.Begin(Screen.width, Screen.height);
        if (journal.Map) DrawPen(Screen.height);
        else Draw(Screen.width, Screen.height);
        Ink.End();
    }

    void DrawPen(float high)
    {
        var p = cam.WorldToScreenPoint(notebook.On(pen / SketchMap.Size));
        Ink.Mark(Ink.Icon.Cross, new Vector2(p.x, high - p.y), high / 40, new Color(1, 0.45f, 0.3f));
    }

    /// For the pictures of the editor checks: as if it had been there for a while.
    public void Settle(bool all) { held = 1; calm = Busy && !all ? 0 : 1; others = Bitten && !all ? 0 : 1; look = all ? 1 : 0; Glow.Through = look * Behind; }

    bool OnRock => climber && climber.Climbing;
    float held;
    /// On the rock nothing but the hold the eyes rest on, for a hand: a ring round it, dim when it is out of reach.
    void DrawHold(float wide, float high)
    {
        held = Mathf.MoveTowards(held, climber.Aim.Found ? 1 : 0, 0.12f);
        if (!climber.Aim.Found || OnScreen(climber.Aim.Point, wide, high) is not { } p) return;
        float far = Vector3.Distance(eye.position, climber.Aim.Point), size = Mathf.Clamp(0.11f / far * high / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2), high / 24, high / 9);
        Ink.Mark(Ink.Icon.Ring, p, size, Fade(climber.AimFar ? Ink.White : Ink.Warm, held * (climber.AimFar ? 0.4f : 0.95f)));
    }

    /// Everything but the outlines, between Ink.Begin and Ink.End.
    public void Draw(float wide, float high)
    {
        if (OnRock) { DrawHold(wide, high); return; }
        float text = high / 40;
        // What to do next, in the corner; what has just been done is struck off there first.
        float quiet = Mathf.Lerp(Angler.Catches.Count < Learnt ? 0.95f : 0.55f, 1, calm), was = Mathf.Clamp01((ReadOut - tickAge) * 2), y = high * 0.055f, x = high * 0.045f;
        string words = was > 0 ? ticked : goal.words;
        float fresh = was > 0 ? was : Mathf.Clamp01((tickAge - ReadOut) * 2);
        if (words != null)
        {
            float w = Ink.Wide(words, text);
            Ink.Back(new Vector2(x + (w + text) / 2, y), w + text * 1.4f, text * 1.7f, Ink.Behind * quiet * fresh);
            Ink.Mark(was > 0 ? Ink.Icon.Tick : Ink.Icon.Diamond, new Vector2(x + text * 0.2f, y), text * (was > 0 ? 0.8f : 0.62f), Fade(Ink.Warm, quiet * fresh));
            Ink.Text(words, new Vector2(x + text, y), text, Fade(Ink.White, quiet * fresh * (was > 0 ? 0.75f : 1)));
            // And with which key, a little smaller, and below the shade of the compass.
            if (was <= 0 && Controls.Signs(goal.keys) is { Length: > 0 } keys)
            {
                float small = text * 0.86f, under = y + text * 2.1f, w2 = Ink.LineWide(keys, small);
                Ink.Back(new Vector2(x + text + w2 / 2, under), w2, small * 1.7f, Ink.Behind * quiet * fresh);
                Ink.Line(keys, new Vector2(x + text, under), small, Fade(Ink.Warm, quiet * fresh));
            }
        }
        if (Level > 1) Strip(wide, high, calm);
        // What stands there always: the task, the directions, and the line of the hints.
        taken.Clear();
        placed.Clear();
        taken.Add(new Rect(0, 0, high * 0.84f, high * 0.14f));
        taken.Add(new Rect(wide / 2 - high * 0.4f, 0, high * 0.8f, high * 0.075f));
        taken.Add(new Rect(0, high * (Hint.Line - 0.03f), wide, high * 0.06f));
        DrawLine(wide, high);
        foreach (var s in spots) Place_(s, wide, high);
        Names(wide, high);
    }

    static Color Fade(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

    static readonly string[] Winds = { "북", "동", "남", "서" };

    /// The directions at the top, and where along them the places lie; narrower where the task in the corner would run into them.
    void Strip(float wide, float high, float alpha)
    {
        if (alpha <= 0) return;
        float text = high / 54, y = high * 0.042f, half = Mathf.Clamp(wide / 2 - high * 0.56f, high * 0.2f, high * 0.36f), facing = eye.eulerAngles.y;
        var middle = new Vector2(wide / 2, y);
        Ink.Back(middle, half * 2, text * 1.9f, 0.4f * alpha);
        float X(float bearing) => wide / 2 + Mathf.DeltaAngle(facing, bearing) / 75 * half;
        float Edge(float px) => alpha * Mathf.Clamp01((half - Mathf.Abs(px - wide / 2)) / (half * 0.15f));
        for (int i = 0; i < 8; i++)
            Ink.Text(i % 2 == 0 ? Winds[i / 2] : "|", new Vector2(X(i * 45), y), i % 2 == 0 ? text : text * 0.6f, Fade(Ink.White, Edge(X(i * 45)) * (i % 2 == 0 ? 1 : 0.5f)), 0.5f);
        foreach (var s in spots)
        {
            var to = (s.led?.now ?? s.at) - transform.position;
            if (Flat(to).magnitude < (s.goal ? InCamp(s.name) ? 0.5f : 4 : s.own ? Near : 25)) continue;
            float px = X(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            if (s.goal || s.own) px = Mathf.Clamp(px, wide / 2 - half, wide / 2 + half);
            Ink.Mark(s.own ? Ink.Icon.Cross : Ink.Icon.Diamond, new Vector2(px, y + text * 1.05f), text * (s.goal ? 0.62f : 0.45f), Fade(s.goal ? Ink.Warm : Ink.White, s.goal || s.own ? alpha : Edge(px) * 0.8f));
        }
    }

    /// Room for words that wide about a middle: there, or moved up or down by some rows when others stand there already; null when it is all taken.
    Vector2? Room(Vector2 middle, float wide, float text)
    {
        for (int i = 0; i < 9; i++)
        {
            float off = (i + 1) / 2 * (i % 2 == 1 ? -1 : 1) * text * 1.9f;
            var box = new Rect(middle.x - wide / 2 - text * 0.6f, middle.y + off - text * 0.9f, wide + text * 1.2f, text * 1.8f);
            bool free = true;
            foreach (var t in taken) free &= !t.Overlaps(box);
            if (!free) continue;
            taken.Add(box);
            return new Vector2(middle.x, middle.y + off);
        }
        return null;
    }

    /// Where across the screen the rod in the hand passes a sign about p, its leftmost; infinite when it does not. `aside`: the sign has moved already, and a sway of the rod does not send it back.
    float RodAt(Vector2 p, float half, float tall, float wide, float high, bool aside)
    {
        if (!angler || !angler.Rod.gameObject.activeInHierarchy || OnScreen(angler.Rod.position, wide, high) is not { } butt || OnScreen(angler.Tip, wide, high) is not { } tip) return float.PositiveInfinity;
        float top = Mathf.Max(p.y - tall, Mathf.Min(butt.y, tip.y)), low = Mathf.Min(p.y + tall, Mathf.Max(butt.y, tip.y));
        if (top > low || Mathf.Abs(butt.y - tip.y) < 1) return float.PositiveInfinity;
        float X(float y) => Mathf.Lerp(tip.x, butt.x, (y - tip.y) / (butt.y - tip.y));
        float left = Mathf.Min(X(top), X(low)), right = Mathf.Max(X(top), X(low)), room = tall * (aside ? 1.4f : 0.6f);
        return p.x + half + room < left || p.x - half - room > right ? float.PositiveInfinity : left;
    }

    /// A mark over a place, with its name and how far it is; the goal and one's own mark at the edge of the screen when they lie elsewhere.
    void Place_(Spot s, float wide, float high)
    {
        var mark = s.led?.now ?? s.at;
        float off = Flat(mark - transform.position).magnitude, far = s.led?.metres ?? off;
        bool now = s.name == called && calledAge < 12, first = s.goal || s.own || now;
        float text = high / 50, rim = high * 0.07f;
        var v = cam.worldToCameraMatrix.MultiplyPoint(mark + Vector3.up * (s.name is Lands or Post ? 0.2f : s.name == Goals.Bait ? 0.5f : off < 16 ? Mathf.Lerp(0.6f, 1.6f, (off - 4) / 12) : Mathf.Lerp(1.6f, 4, off / 200)));
        float scale = high / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2), ahead = -v.z;
        var p = new Vector2(wide / 2 + v.x / Mathf.Max(ahead, 0.01f) * scale, high / 2 - v.y / Mathf.Max(ahead, 0.01f) * scale);
        bool seen = ahead > 0.5f && p.x > rim && p.x < wide - rim && p.y > rim && p.y < high * 0.72f;
        // The camp and the boat are seen as soon as one is near them. A thing that is wanted has its outline then, but not behind one's back: two steps from the fire nothing said where the lantern stood.
        float alpha = (s.goal ? !seen && InCamp(s.name) && Vector3.Angle(eye.forward, mark - eye.position) > 35 ? 1 : s.name == Post ? Mathf.InverseLerp(1, 2, far) : Mathf.InverseLerp(3, 5, far) : first ? Mathf.InverseLerp(Near, Near + 4, far) : Mathf.InverseLerp(25, 40, far)) * (sent && s.name == Goals.Stream ? others : Mathf.Min(calm, others)), shade = alpha;
        // The others are faint until one looks at them; the shade behind them is not, or on grass at noon they could not be read.
        if (!first) alpha *= Mathf.Lerp(0.5f, 1, Mathf.Max(look, Mathf.InverseLerp(14, 10, Vector3.Angle(Vector3.back, v))));
        if (alpha <= 0 || !first && look > 0 && placed.Count >= 3) return; // room for two things that lie nearer
        var colour = s.goal ? Ink.Warm : Ink.White;
        string metres = Metres(far);
        float gap = text * 0.6f, named = Ink.Wide(s.name, text), span = named + gap + Ink.Wide(metres, text);
        if (!seen)
        {
            if (!first && look <= 0 || s.name == Lands && !Throwing) return; // first to where one stands
            if (!first) alpha *= look;
            // Round the edge towards it, left or right rather than up and down: the way to turn.
            float turn = Mathf.Atan2(v.x, ahead) * Mathf.Rad2Deg;
            bool right = turn > 0;
            float level = Mathf.Clamp(high / 2 - v.y / Mathf.Max(Mathf.Abs(ahead), 8) * scale, high * 0.3f, high * 0.68f);
            p = new Vector2(right ? wide - rim * 0.6f : rim * 0.6f, level);
            float w = span, side = right ? -1 : 1;
            // Two that lie the same way stand one under the other, the goal first.
            if (Room(new Vector2(right ? wide - w / 2 : w / 2, p.y), w, text) is not { } free) return;
            p.y = free.y;
            Ink.Back(p + new Vector2(side * (w / 2 + text * 1.1f), 0), w, text * 1.6f, 0.55f * alpha);
            Ink.Mark(Ink.Icon.Arrow, p, text, Fade(colour, alpha), right ? 90 : -90);
            Words(p.x + side * text * 1.1f - (right ? w : 0), p.y);
            return;
        }
        if (s.name is Lands or Post && midcast) return; // the disc is enough while one aims: with a long line the name lay on the blue ring
        // The rod in the hand would lie under the words: both stand left of it, the mark as near as it can.
        var under = p + new Vector2(0, s.name == Post ? text * 1.9f : -text * 1.25f); // below its ring: above it the words stood between two rings
        // Before the fish of the noon, on the side away from it.
        if (s.name == Lands && noon == 3 && Noon.Lie is { } lie && OnScreen(lie, wide, high) is { } fish) under = p + new Vector2(p.x < fish.x ? -span / 2 : span / 2, p.y > fish.y ? text * 1.25f : -text * 1.25f);
        float rod = RodAt(under, span / 2, text * 1.5f, wide, high, s.aside);
        if (s.aside = rod < float.PositiveInfinity) (p.x, under.x) = (s.name is Lands or Post ? p.x : Mathf.Min(p.x, rod - text), Mathf.Min(under.x, rod - text * 0.9f - span / 2));
        if (!first) Ink.Back(p, 0, text * 0.7f, 0.5f * shade);
        Ink.Mark(s.own ? Ink.Icon.Cross : Ink.Icon.Diamond, p, text * (first ? 0.85f : 0.6f), Fade(colour, alpha));
        if (Room(under, span, text) is not { } room) return;
        under = room;
        placed.Add(s.name);
        Ink.Back(under, span, text * 1.5f, 0.5f * shade);
        Words(under.x - span / 2, under.y);
        // The name and the number apart: a number is laid out once for all names, not anew with every step.
        void Words(float left, float y)
        {
            Ink.Text(s.name, new Vector2(left, y), text, Fade(Ink.White, alpha));
            Ink.Text(metres, new Vector2(left + named + gap, y), text, Fade(Ink.White, alpha * 0.85f));
        }
    }

    static readonly Dictionary<int, string> metred = new();
    /// How far, rounded the more the farther.
    static string Metres(float far)
    {
        int step = far < 30 ? 1 : far < 100 ? 5 : far < 1000 ? 10 : 100, m = Mathf.RoundToInt(far / step) * step;
        if (!metred.TryGetValue(m, out var words)) metred[m] = words = m < 1000 ? $"{m} m" : $"{m / 1000f:0.0} km";
        return words;
    }

    readonly List<Rect> taken = new();
    readonly HashSet<string> placed = new(); // places whose name is on the screen
    readonly Vector2[] ends = new Vector2[2];
    const int Names_ = 5; // more of them nobody reads
    readonly List<(string name, Vector3 at)> told = new();

    /// While looking round: a few names, first what the task is about, then what is near and before the eyes; each kind once, none over another. What is called (Glow.Note) has its name without that.
    void Names(float wide, float high)
    {
        float text = high / 54, scale = high / 2 / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2);
        told.Clear();
        if (look > 0 && Wanted is { } first) One(Name(first), first.transform.position, look); // before what only happens to be nearer
        var noted = Glow.Noted;
        foreach (var n in noted) if (n.name != null && Mathf.Max(look, n.called * others) is > 0 and var seen && (n.called * others > 0 || Foremost(noted, n.name, Rank(n.at))) && (n.at - eye.position).sqrMagnitude < Far * Far) One(n.name, n.at + Vector3.up * (n.tall > 0 ? n.tall + n.radius : 0), seen, n.called * others > 0);
        if (look <= 0) return;
        // From farther off the camp is one name: twelve lay over one another before the tent, and what was looked for among them. What the task is about has its mark.
        if ((camper.fire.transform.position - eye.position).sqrMagnitude is > Wide * Wide and < Far * Far) One("야영지", camper.fire.transform.position + Vector3.up, look);
        foreach (var u in useful) if (u.far < u.named && !(goal.where == Goals.Bait && u.at == goalAt)) One(u.name, u.at, look);
        void One(string name, Vector3 at, float look, bool stay = false)
        {
            if (name == "" || !stay && told.Count + placed.Count >= Names_ || placed.Contains(name)) return;
            foreach (var t in told) if (t.name == name) return;
            var v = cam.worldToCameraMatrix.MultiplyPoint(at + Vector3.up * 0.35f);
            if (v.z > -0.3f) return;
            var p = new Vector2(wide / 2 - v.x / v.z * scale, high / 2 + v.y / v.z * scale - text);
            float w = Ink.Wide(name, text);
            if (stay) p.y = Mathf.Max(p.y, high * 0.13f); // close by, the top of a tall one is above the picture
            if (p.x < 0 || p.x > wide || p.y < high * 0.1f || p.y > high * 0.95f || Room(p, w, text) is not { } free) return;
            // Moved out of the way of another: a thin line says whose it is.
            if (free != p) { ends[0] = free + new Vector2(0, free.y < p.y ? text * 0.7f : -text * 0.7f); ends[1] = p + new Vector2(0, free.y < p.y ? text : -text * 0.4f); Ink.Stroke(ends, high / 900, Fade(Ink.White, look * 0.7f)); }
            p = free;
            told.Add((name, at));
            Ink.Back(p, w, text * 1.5f, 0.55f * look);
            Ink.Text(name, p, text, Fade(Ink.White, look), 0.5f);
        }
    }
}
