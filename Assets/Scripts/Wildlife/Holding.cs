using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// Fish that can be seen where they stand: crucians nosing in the weed, a carp among drowned trees, a mandarin beside its rock, a trout with its head to the current.
/// Who is there follows from the species table for that place and hour, and stays the same for three hours, so a second look finds the same fish.
/// They bolt from steps, shadows and a hard splash; a bait that lands softly near by they may look at, and the one that takes it is the fish on the angler's hook.
public class Holding : Creature
{
    public enum Doing { Idle, Notice, Come, Look, Bolt, Away, OnHook }

    public class One
    {
        public Fish body;
        public Vector3 at, way, goal;
        public float kg, strength, alarm, time, turned, roll, leans, speed, seed;
        public readonly Glimpse sight = new();
        public float slash; // seconds to the next rush into the small fish under a lamp
        public float big;   // Wary.Bigness
        public float feed, taking; // seconds to the next take of food, and left of this one
        public float lit, shadeNext; // how much of the sun reaches it through the trees, and when to look again
        public float tailUp;       // seconds left of standing up with the tail clear of the water
        public float tail;         // seconds to the next stir of a tail that breaks the surface (tailing in the shallows)
        public Vector3 take;       // where it goes for it, from its lie
        public bool dashing;
        public Doing doing;
        public readonly Fright fright = new();
        public float eyed;         // seconds it has been before the player's eyes
        public bool Seen => body && body.gameObject.activeSelf;
    }

    public class Group
    {
        public Species who;
        public Habit habit;
        public Waters waters;
        public Vector3 home, face;
        public float level, back;
        public bool rests; // by day, between its meals: deeper, in the shade, slow, and hard to tempt
        public int hours;
        public bool noon;  // the one to be seen and thrown to (Noon)
        public Vector2Int key;
        public readonly List<One> fish = new();
    }

    const int Most = 2;              // groups at a time
    const float Cell = 8, Reach = 26, Forget = 45, Block = 3;
    const float Midday = 0.24f;      // the chance of a cell by day; at other hours it follows the appetite
    const float Unwilling = 0.3f;    // how much of their readiness is left while they rest
    const float Notices = Wary.Notices, Stops = 0.35f;

    public readonly List<Group> groups = new();
    readonly Dictionary<string, Stack<Fish>> spare = new();
    readonly HashSet<(Vector2Int, int)> fished = new(); // caught, or frightened for good: empty for those hours
    readonly List<Brook.Node> pools = new();
    readonly List<int> stones = new();
    Angler angler;
    One keen, hooked;                // the one busy with the bait, and the one that took it
    Group of;
    FishingSim rig;
    Chase pursuit;                   // while it follows the fly or the lure
    Fish twin;                       // the angler's own body for it, which is shown from the take on
    Vector3 bait;
    float fall, drawn, nip = 4;
    int turn;

    static bool Midtime => Save.Clock() % 24 is > 8.5 and < 17;

    protected override void Begin()
    {
        angler = w.walker.GetComponent<Angler>();
        Save.Part("fishMemory", () => Memory.All, list => Memory.All = list ?? new(), list => list?.FindAll(f => !Land.Gone(f.at)).ConvertAll(f => { f.at = Land.At(f.at, out _); return f; }));
        foreach (var n in Brook.Down) if (n.deep > 0.5f && n.half > 1.5f && n.speed < 1.2f && (pools.Count == 0 || n.s - pools[^1].s > 6)) pools.Add(n);
    }

    // ---------------------------------------------------------------- who stands where

    static int Hours => (int)(Save.Clock() / Block);

    /// One cell of the map a tick, round the walker.
    void Search()
    {
        const int across = 2 * (int)(Reach / Cell) + 1;
        turn = (turn + 1) % (across * across + pools.Count);
        if (groups.Count >= Most) return;
        if (turn < across * across)
        {
            var key = new Vector2Int(Mathf.FloorToInt(w.Feet.x / Cell) + turn % across - across / 2, Mathf.FloorToInt(w.Feet.z / Cell) + turn / across - across / 2);
            if (Free(key)) Ask(key);
        }
        else
        {
            var node = pools[turn - across * across];
            var key = new Vector2Int(int.MaxValue, turn);
            var home = new Vector3(node.at.x, node.level, node.at.y);
            float top = Brook.Level(home); // as it is drawn: in the cascades a pool stands higher or lower than the slope
            home.y = top - node.deep * 0.35f;
            if (!Free(key) || !Comes(home) || Noon.Lie is { } lie && Flat(lie, home) < 5 && Noon.Open(Save.Clock())) return;
            var dice = Dice(key);
            if (dice.NextDouble() < 0.7f) Choose(key, dice, Waters.Stream, home, top, Mathf.Max(node.deep, 0.5f), -new Vector3(node.along.x, 0, node.along.y));
        }
    }

    // Asked every tick: a loop, not a lambda that would capture `key` and allocate each time.
    bool Free(Vector2Int key)
    {
        if (fished.Contains((key, Hours))) return false;
        foreach (var g in groups) if (g.key == key) return false;
        return true;
    }

    /// On a clear noon one stands where the guide has found the pool and a place to throw from; the same one all day, until it has been landed or has broken off.
    void Sunny()
    {
        double clock = Save.Clock();
        Noon.Here = false;
        foreach (var it in groups) if (it.noon) { Noon.Here = true; Noon.Fled = it.fish.TrueForAll(o => o.doing is Doing.Bolt or Doing.Away); return; }
        Noon.Fled = false;
        if (Noon.Lie is not { } home || !Noon.Open(clock)) return;
        int day = (int)(clock / 24);
        var key = new Vector2Int(int.MaxValue, -1);
        if (day != middayOf) (middayOf, Noon.Spotted) = (day, false);
        if (fished.Contains((key, -day)) || Noon.Done(day, Angler.Catches) || Vector3.Distance(home, w.Feet) is < 5 or > Reach) return;
        bool watched = !Comes(home); // one stands there already: it comes up out of the deeper water before long
        // Another in the same pool goes first, unseen.
        for (int i = groups.Count - 1; i >= 0; i--)
            if (Flat(groups[i].home, home) < 5)
            {
                if (hooked != null && of == groups[i] || groups[i].fish.Exists(o => o.Seen && w.InView(o.at, 0.5f))) return;
                foreach (var o in groups[i].fish) Drop(o, groups[i]);
                groups.RemoveAt(i);
            }
        float level = Brook.Level(home), depth = level - w.GroundAt(home);
        var spot = new Spot { waters = Waters.Stream, depth = depth, hour = (float)(clock % 24) };
        if (Noon.Pick(day, spot, out float kg, out float strength) is not { } who) return;
        var g = Put(who, Waters.Stream, home, level, Noon.Face);
        (g.key, g.hours, g.noon) = (key, -day, true);
        Noon.Timid = Mathf.Max(0.2f, who.shy);
        var f = Join(g, kg, strength);
        Noon.Here = true;
        if (!watched) return;
        f.doing = Doing.Away;
        f.body.gameObject.SetActive(false);
        g.back = w.Now + 20;
        for (float up = 5; up > 1; up -= 0.5f) if (home + g.face * up is var from && level - Floor(g, from) > 0.35f) { f.at = new Vector3(from.x, Floor(g, from) + 0.12f, from.z); break; }
    }
    int middayOf = -1;
    float stood, marked; // seconds: before the noon's fish; with the place to throw at shown

    /// It has been before the eyes long enough to be made out: the shadow, or the fish.
    void Eyed(Group g, One f, float dt)
    {
        if (!w.eye || !f.Seen || f.doing == Doing.Bolt) return;
        // Whoever stands and has looked in vain for some seconds is shown it.
        stood = g.noon && w.pace < 0.3f && Flat(f.at, w.Feet) < 12 ? stood + dt : g.noon ? 0 : stood;
        if (g.noon) marked = Noon.Marked ? marked + dt : 0;
        if (g.noon && stood is > 3 and < 10) Glow.Note("물고기", f.at, 0.35f, 0.3f, 0, Noon.Marked ? 0 : Mathf.Min(1, 10 - stood));
        // Two marks lay on each other and hid the fish (walk/495): from the place to throw from a pale ring without a name says once more where it is, then the shadow alone.
        if (g.noon && marked is > 0 and < 2) Glow.Note(null, f.at, 0.35f, 0.1f, 0, 0.5f * Mathf.Min(1, 2 * (2 - marked)));
        var to = f.at - w.eye.transform.position;
        if (to.sqrMagnitude > 14 * 14 || Vector3.Angle(to, w.eye.transform.forward) > 14) return;
        f.eyed += dt;
        if (!g.noon || f.eyed < 4 || Noon.Spotted) return;
        Noon.Spotted = true;
        Noon.Saw(g.who.name, g.who.lengthAtKg * Mathf.Pow(f.kg, 1 / 3f), f.kg, Save.Clock());
        Hint.Once("noon shadow", "바닥에 미끄러지는 그림자가 물고기입니다. 잠시 지켜보고, 그보다 위쪽에 던지세요");
    }

    /// Near enough to be seen, and not under the eye that would see it appear.
    bool Comes(Vector3 p) => Vector3.Distance(p, w.Feet) is > 7 and < Reach && (Flat(p, w.Feet) > 17 || !w.InView(p, 1));

    static System.Random Dice(Vector2Int key) { unchecked { return new System.Random(key.x * 73856093 ^ key.y * 19349663 ^ Hours * 83492791); } }

    void Ask(Vector2Int key)
    {
        var dice = Dice(key);
        Vector3 best = default;
        Cover cover = default;
        float most = 0;
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector3((key.x + (float)dice.NextDouble()) * Cell, 0, (key.y + (float)dice.NextDouble()) * Cell);
            float deep = w.Depth(p);
            if (deep < 0.85f || deep > 8) continue;
            var c = Shallows.At(p);
            float worth = c.Any + (Midtime && Shallows.Shaded(p) ? 1 : 0);
            if (best != default && worth <= most) continue;
            (best, cover, most) = (p, c, worth);
        }
        if (best == default) return;
        float level = Wildlife.Still(best), depth = w.Depth(best);
        best.y = level;
        if (!Comes(best)) return;
        var waters = Wildlife.Kind(best);
        w.Woods.Near(best, 7, stones);
        if (stones.Exists(Great)) waters |= Waters.Rocks;
        if (dice.NextDouble() > (Midtime ? Midday : 0.08f + 0.1f * Appetite.At(waters, depth, Save.Clock()))) return;
        Choose(key, dice, waters, best, level, depth, default, cover);
    }

    bool Great(int i) => w.Woods.IsRock(i) && w.Woods[i].widthScale > 0.7f && w.Depth(w.Woods.At(i)) > 0.3f;

    void Choose(Vector2Int key, System.Random dice, Waters waters, Vector3 home, float level, float depth, Vector3 face, Cover c = default)
    {
        var spot = new Spot { waters = waters, depth = depth, hour = (float)(Save.Clock() % 24), rain = Weather.Now.Rain, weeds = c.weeds, timber = c.timber };
        Species Roll(out float kg, out float strength) => Species.Choose(spot, () => (float)dice.NextDouble(), _ => true, out kg, out strength); // the ones that are alone in the lake are never just seen
        bool Holds(Species s) => s != null && !s.shoals && s.model != "minnow" && Wary.Suits(Wary.HabitOf(s, waters), waters, c.weeds, c.timber, c.stones, c.edge); // smelt and minnows have shoals of their own
        var who = Roll(out float kg, out float strength);
        bool rests = false;
        if (Midtime && !Holds(who))
        {
            // Those that feed here in the evening or at dawn have not gone far.
            rests = true;
            spot.hour = dice.NextDouble() < 0.5f ? 18.8f : 5.5f;
            who = Roll(out kg, out strength);
        }
        if (!Holds(who)) return;
        var habit = Wary.HabitOf(who, waters);
        if (habit == Habit.Still && !Beside(ref home, ref face, rests)) return;
        var g = Put(who, waters, home, level, face);
        g.rests = rests;
        g.key = key;
        int many = Wary.Together(habit, (float)dice.NextDouble());
        Join(g, kg, strength);
        for (int i = 0; i < 12 && g.fish.Count < many; i++) if (Roll(out kg, out strength) == who) Join(g, kg, strength);
    }

    /// At the flank of the nearest great rock, on the side where the water is deep and the low sun falls in: in the shade of the stone nobody would see it. Who wants `shade` goes to the other side.
    bool Beside(ref Vector3 p, ref Vector3 face, bool shade)
    {
        var near = p;
        int rock = -1;
        w.Woods.Near(p, 7, stones);
        foreach (int i in stones)
            if (Great(i) && (rock < 0 || Flat(w.Woods.At(i), near) < Flat(w.Woods.At(rock), near))) rock = i;
        if (rock < 0) return false;
        var middle = w.Woods.At(rock);
        var sun = Level(w.Sunward).normalized * (shade ? -1 : 1);
        float level = Wildlife.Still(p), most = float.MinValue;
        for (int a = 0; a < 16; a++)
        {
            var out_ = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward;
            middle.y = level - 0.5f;
            // Stones are shells to the physics and their inside counts as free, so the way is measured from outside.
            if (!Physics.Raycast(middle + out_ * 4, -out_, out var hit, 4) || hit.collider is TerrainCollider) continue;
            var q = hit.point + out_ * 0.32f;
            var along = Quaternion.Euler(0, 75, 0) * out_; // beside the stone, not away from it
            float depth = w.Depth(q), worth = Mathf.Min(depth, 2.5f) + 1.5f * Vector3.Dot(out_, sun);
            if (depth < 1.2f || worth < most || !Clear(q) || !Clear(q - along * 0.5f) || Physics.CheckCapsule(q + along * 0.1f, q - along * 0.55f, 0.14f)) continue;
            (most, p, face) = (worth, q, along);
        }
        return most > float.MinValue;
    }

    /// Nothing between a place in the water and the sky.
    public static bool Clear(Vector3 p) => !Physics.Raycast(p + Vector3.up * 5, Vector3.down, 4.9f);

    /// A group without fish yet. Pictures and play tests set one where they need it.
    public Group Put(Species who, Waters waters, Vector3 home, float level, Vector3 face)
    {
        var g = new Group { who = who, waters = waters, habit = Wary.HabitOf(who, waters), home = home, level = level, hours = Hours, key = new Vector2Int(int.MinValue, groups.Count) };
        g.face = face != Vector3.zero ? face.normalized : Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward;
        groups.Add(g);
        return g;
    }

    public One Join(Group g, float kg, float strength)
    {
        if (!spare.TryGetValue(g.who.model, out var pool)) spare[g.who.model] = pool = new();
        Fish body;
        if (pool.Count > 0) body = pool.Pop();
        else
        {
            body = Object.Instantiate(angler.fishes[System.Array.IndexOf(Species.Models, g.who.model)], w.transform);
            Bounce.On(body);
        }
        body.Dye(g.who.tint);
        body.Weigh(kg);
        var f = new One { body = body, kg = kg, strength = strength, seed = Random.value * 100, way = g.face, big = Wary.Bigness(g.who, kg), feed = Random.Range(2f, 10f) };
        f.at = f.goal = Station(g, f, g.fish.Count == 0);
        body.transform.SetPositionAndRotation(f.at, Quaternion.LookRotation(f.way));
        body.gameObject.SetActive(true);
        g.fish.Add(f);
        return f;
    }

    void Drop(One f, Group g)
    {
        f.body.gameObject.SetActive(false);
        spare[g.who.model].Push(f.body);
        if (f == keen) keen = null;
    }

    /// Where it swims over that ground, so high that one sees its back: crucians half way up the stems, cruisers a little deeper.
    float High(Group g, Vector3 p, float big = 0)
    {
        // On a cold morning they sink and wait for the sun.
        float depth = g.level - w.GroundAt(p), down = Wary.BigDeeper(big, HighSun) + 0.3f * ColdNow;
        if (Peering.Below && g.waters == Waters.Lake) return g.level - depth * 0.78f; // a face in the water over them (and no rod in hand meanwhile): down among the stems, where the box shows them
        return g.level - (g.rests ? Mathf.Clamp(depth * (0.55f + down), 0.3f, 0.85f + down) : Mathf.Clamp(depth * (0.4f + down), 0.22f, (g.habit == Habit.Nose ? 0.5f : 0.6f) + down * 2));
    }

    static float HighSun => Appetite.Glare(Save.Clock());
    static bool Hatching => Hatches.Now(Save.Clock(), Weather.Now.Rain) != Insect.None;
    static float ColdNow => Wary.Cold((float)(Save.Clock() % 24), Weather.At(Save.Clock() - (Save.Clock() % 24) - 2).Cloud);

    /// How broken the surface is over a group in still water; a brook's own flow is reckoned with its habit.
    float Surface(Group g) => g.habit == Habit.Current ? 0 : Wary.Ripple(Wind.Force * Weather.Now.Wind, Weather.Now.Rain);
    /// Where a body may lie: in a brook or a fall's pool the stones one sees (Brook.Bed) lie up to 0.3 m over the ground under them, and a fish
    /// put by the ground sank into them. Depths for places and appetite stay on the ground (w.GroundAt), so that nothing about fishing moves.
    float Floor(Group g, Vector3 p) => (g.waters & (Waters.Stream | Waters.Fall)) != 0 && Brook.Bed(new Vector2(p.x, p.z), out float y) && y < g.level ? Mathf.Max(w.GroundAt(p), y + 0.08f) : w.GroundAt(p);
    static float Coloured(Group g) => (g.waters & (Waters.Stream | Waters.Fall)) != 0 ? Spate.At(Save.Clock()) : 0;

    /// Where a brook fish lies: its place in clear water, nearer the shallower bank as the water colours.
    Vector3 Edge(Group g)
    {
        float brown = Coloured(g);
        if (brown < 0.05f) return g.home;
        var side = Vector3.Cross(Vector3.up, g.face).normalized;
        if (w.GroundAt(g.home + side) < w.GroundAt(g.home - side)) side = -side; // towards the shallower side
        for (float r = 1.4f * brown; r > 0.1f; r -= 0.2f)
        {
            var p = g.home + side * r;
            if (g.level - w.GroundAt(p) > 0.25f) return new Vector3(p.x, Mathf.Max(Floor(g, p) + 0.1f, g.home.y), p.z);
        }
        return g.home;
    }

    const float Strays = 0.95f; // metres a brook fish goes from its lie by itself
    /// `p`, or the lie itself where that is too shallow to swim.
    Vector3 Wet(Group g, Vector3 lie, Vector3 p) => g.level - Floor(g, p) > 0.25f ? p : lie;
    /// Where it stands for bait, line and lure: how far it slides about its lie is for the eye alone and changes nothing about when it bites.
    Vector3 Stands(Group g, One f) => g.habit == Habit.Current && f.doing == Doing.Idle && Edge(g) is var lie && Flat(f.at, lie) < Strays ? lie : f.at;

    Vector3 Station(Group g, One f, bool first)
    {
        if (g.habit is Habit.Still or Habit.Current) return g.home;
        float reach = (g.habit == Habit.Nose ? 1.3f : g.rests ? 2 : 6) * Wary.BigStrays(f.big, HighSun);
        for (int i = 0; i < 8; i++)
        {
            var p = g.home + Quaternion.Euler(0, Random.value * 360, 0) * Vector3.forward * (first ? 0.1f : Random.Range(0.35f, reach));
            if (g.level - w.GroundAt(p) < 0.6f || g.fish.Exists(o => o != f && Flat(o.goal, p) < 0.5f)) continue;
            p.y = High(g, p, f.big);
            return p;
        }
        return new Vector3(g.home.x, High(g, g.home, f.big), g.home.z);
    }

    // ---------------------------------------------------------------- each tick

    public override void Tick(float dt)
    {
        Bait(dt);
        Sunny();
        Search();
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            var g = groups[i];
            float away = Flat(g.home, w.Feet);
            bool over = (g.noon ? !Noon.Open(Save.Clock()) || g.hours != -(int)(Save.Clock() / 24) : g.hours != Hours) && away > 14 && !g.fish.Exists(f => f.Seen && w.InView(f.at, 0.5f));
            if (hooked != null && of == g) { }
            else if (away > Forget || over || g.fish.Count == 0)
            {
                foreach (var f in g.fish) Drop(f, g);
                groups.RemoveAt(i);
                continue;
            }
            for (int k = g.fish.Count - 1; k >= 0; k--) Live(g, g.fish[k], dt);
        }
        Nip(dt);
        Shown();
    }

    static readonly int LieId = Shader.PropertyToID("_FishLie"), WayId = Shader.PropertyToID("_FishWay"), SideId = Shader.PropertyToID("_FishSide"), SunId = Shader.PropertyToID("_FishSun");
    readonly Vector4[] lies = new Vector4[4], ways = new Vector4[4], sides = new Vector4[4];

    /// What gives the brook's fish away (StreamWater.hlsl draws it): their shadows on the bed, and the silver of a flank turned up over food.
    void Shown()
    {
        int n = 0;
        var sun = w.Sunward;
        float strong = 0.7f * Weather.Now.Sun * Mathf.Clamp01(sun.y * 5) * (1 - Spate.At(Save.Clock()));
        // One that has come up under a dry fly tilts to look at it, and its flank flashes: 35 cm under the fly and 7 m off a trout with the bed's own
        // colours was not to be seen, and "it only looked" spoke of nothing. The splash comes after it.
        if (angler.Way == Tackle.Fly && !angler.Nymph && angler.Pursuit is { State: ChaseState.Near or ChaseState.Rising })
        {
            if (looks < 0)
            {
                (looks, looksLit) = (w.Now, strong > 0 ? Sunlit(angler.Pursuit.At, sun) : 0);
                // Seen from behind, as it stands into the current, the flank is a speck: the water it pushes up under the fly tells it, a low ring without the white of a take.
                if (angler.Loop is { } line) w.Get<Rings>().Drop(line.Fly, 0.6f, 0.4f);
            }
            var t = angler.Caught;
            float length = t.localScale.z;
            lies[n] = t.position - t.forward * (length / 2);
            lies[n].w = length / 2 * 1.3f; // its shadow a little larger than life: beside it on the bed that is what one sees first by day
            ways[n] = t.forward;
            ways[n].w = 1.2f * strong * looksLit;
            sides[n] = t.right * (w.eye && Vector3.Dot(t.right, w.eye.transform.position - t.position) < 0 ? -1 : 1);
            // In the sun its dark back and the shadow tell it, and a whole flash lay under the fly like a scrap of white paper: only a glint is left of it there.
            sides[n++].w = Mathf.Exp(-Mathf.Pow(((w.Now - looks) % 0.9f - 0.3f) / 0.17f, 2)) * (0.5f - 0.4f * looksLit * Mathf.Clamp01(strong * 2)); // whole, from 7 m off in the evening, it was a grey scrap of paper beside the fly
        }
        else looks = -1;
        foreach (var g in groups)
            if (g.habit == Habit.Current)
                foreach (var f in g.fish)
                    if (n < lies.Length && f.Seen)
                    {
                        var t = f.body.transform;
                        if (w.Now > f.shadeNext) (f.shadeNext, f.lit) = (w.Now + 4, strong > 0 ? Sunlit(f.at, sun) : 0);
                        lies[n] = t.position - t.forward * (f.body.Length / 2);
                        lies[n].w = f.body.Length / 2 * (g.noon ? 1.5f : 1.3f); // a little larger than life, as under the fly
                        ways[n] = t.forward;
                        ways[n].w = 1.3f * strong * f.lit;
                        sides[n] = t.right * Mathf.Sign(f.leans);
                        // The mirrors stand right for the eye for a fifth of a second of the roll; far off, where that is missed, for nearly half a second.
                        float off = w.eye ? Mathf.SmoothStep(0.15f, 0.3f, Mathf.InverseLerp(4, 8, Vector3.Distance(w.eye.transform.position, t.position))) : 0.15f;
                        sides[n++].w = f.roll > 0 ? Mathf.Exp(-Mathf.Pow((f.roll - 0.5f) / off, 2)) : 0;
                    }
        for (; n < lies.Length; n++) lies[n] = Vector4.zero;
        var flat = new Vector2(sun.x, sun.z) / 1.33f; // water bends the ray down
        Shader.SetGlobalVectorArray(LieId, lies);
        Shader.SetGlobalVectorArray(WayId, ways);
        Shader.SetGlobalVectorArray(SideId, sides);
        flat /= Mathf.Sqrt(1 - flat.sqrMagnitude);
        Shader.SetGlobalVector(SunId, new Vector4(flat.x, flat.y, Mathf.Lerp(4.5f, 2.6f, strong / 0.7f))); // in the sun twice the bed: at 1.8, a pebble's, the dark fish only went out for that moment (walk/492); at dusk and by night it is all there is to see
    }

    float looks = -1, looksLit; // since when the one under the fly has been looking at it, and how much of the sun reaches it there
    Bounds[] alders, firs;

    /// How much of the sun comes through the crowns to a place, 0 to 1: under a tree a fish throws no shadow.
    float Sunlit(Vector3 p, Vector3 sun)
    {
        static Bounds Crown(GameObject tree)
        {
            var parts = tree.GetComponentsInChildren<Renderer>();
            var b = parts[0].bounds;
            foreach (var r in parts) b.Encapsulate(r.bounds);
            return b;
        }
        alders ??= System.Array.ConvertAll(System.Array.FindAll(Object.FindObjectsByType<LODGroup>(), l => l.name == "Alder"), l => Crown(l.gameObject));
        firs ??= System.Array.ConvertAll(w.ground.terrainData.treePrototypes[..3], k => Crown(k.prefab));
        float through = 0; // metres of crown on the way
        void Pass(Vector3 middle, Vector3 half)
        {
            half *= 0.85f; // the box holds the last twig: at its full size two pools in the noon sun counted as shaded
            Vector3 way = new(sun.x / half.x, sun.y / half.y, sun.z / half.z), from = new((p.x - middle.x) / half.x, (p.y - middle.y) / half.y, (p.z - middle.z) / half.z);
            float a = way.sqrMagnitude, b = Vector3.Dot(way, from), c = b * b - a * (from.sqrMagnitude - 1);
            if (c > 0 && b < 0) through += 2 * Mathf.Sqrt(c) / a;
        }
        foreach (var b in alders) if (Flat(b.center, p) < 40) Pass(b.center, b.extents);
        w.Woods.Near(p, 40, stones);
        foreach (int i in stones)
            if (w.Woods.IsTree(i))
            {
                var tree = w.Woods[i];
                var size = new Vector3(tree.widthScale, tree.heightScale, tree.widthScale);
                var b = firs[tree.prototypeIndex];
                Pass(w.Woods.At(i) + Vector3.Scale(b.center, size), Vector3.Scale(b.extents, size));
            }
        return Mathf.Exp(-0.8f * through);
    }

    void Live(Group g, One f, float dt)
    {
        if (f.doing == Doing.OnHook) return;
        if (f.doing == Doing.Away)
        {
            // Back when all has been quiet for a while, out of the dark it went to.
            if (w.Now < g.back || Flat(g.home, w.Feet) < 12 && w.pace > 0.5f) return;
            (f.doing, f.alarm, f.time) = (Doing.Idle, 0, 0);
            f.fright.Clear();
            f.goal = Station(g, f, false);
            f.body.Weigh(f.kg);
            f.body.transform.SetPositionAndRotation(f.at, Quaternion.LookRotation(Level(g.home - f.at).sqrMagnitude > 0.01f ? Level(g.home - f.at) : f.way));
            (f.leans, f.roll) = (0, 0);
            f.body.gameObject.SetActive(true);
            return;
        }
        f.time -= dt;
        Eyed(g, f, dt);
        if (f.doing == Doing.Bolt) { Bolt(g, f, dt); return; }

        // Fish that remember being troubled here notice a walker sooner; a rippled surface or brown water hides him.
        float shy = Mathf.Max(0.2f, g.who.shy), rate = Wary.Steps(Vector3.Distance(f.at, w.Feet), Rower.Under ? Mathf.Min(w.pace, 1.25f) * 1.4f : w.pace, shy) * Wary.BigShy(f.big, HighSun) * (1 + 1.2f * Remembers(g));
        float steps = rate, shade = 0;
        // Against a low sun a shadow reaches as far as the bank is high, but out there it is too soft to be a man.
        if (Flat(f.at, w.Feet) < 14 && angler.Shaded(f.at)) shade = Wary.Shade(w.pace, shy);
        rate += shade;
        rate *= Moonlit.Wary(Moon.Lit(Save.Clock()), Day.IsNight); // a bright moon shows a walker on the bank; a dark night hides him
        float hides = Wary.Unseen(Surface(g), Coloured(g));
        rate *= hides;
        if (hides < 0.65f && f.alarm < Wary.Uneasy && w.pace > 0.6f && Flat(f.at, w.Feet) < 5 && f.Seen)
            Hint.Lore(Coloured(g) > 0.3f ? "spate hides" : "ripple hides", Coloured(g) > 0.3f ? "흙탕물에서는 물고기가 가까이 가도 사람을 잘 못 본다" : "바람에 물결이 일면 물고기가 사람을 잘 못 본다. 다가가기 좋은 때다");
        // A hooked fish thrashing close by frightens the rest, unless they are of its own shoal: those come after it to see.
        if (angler.Sim?.Fish == FishState.Hooked && Flat(f.at, angler.Sim.FishPosition) < 4 && Follows(g) == null) rate += 1.5f;
        // What a line or a lure has brought to 1 must not calm down before it is acted on.
        if (f.alarm < 1)
        {
            f.alarm = Mathf.Clamp01(f.alarm + (rate > 0 ? rate : -0.12f) * dt);
            if (f.alarm == 0) f.fright.Clear();
            f.fright.Add(Fright.Feet(w.pace, w.Depth(w.Feet) > 0.12f || Brook.Level(w.Feet) - w.Feet.y > 0.12f), steps * dt);
            f.fright.Add(Fear.Shadow, shade * dt);
        }
        if (f.alarm >= 1) { Scatter(g, w.Feet); return; }
        if (f.alarm > Wary.Uneasy && f.doing != Doing.Idle) Refuse(f);

        switch (f.doing)
        {
            case Doing.Idle: Idle(g, f, dt); break;
            case Doing.Notice:
                // It stops, and turns to it.
                Hold(g, f, bait - f.at, dt);
                if (f.time > 0) break;
                if (Random.value < Wary.Comes(Taste(g), Eager(g), f.alarm) * Will(g)) f.doing = Doing.Come; else Refuse(f);
                break;
            case Doing.Come:
                var to = bait - f.at;
                if (to.magnitude > Stops + 0.05f) { Swim(g, f, bait - to.normalized * Stops, to.magnitude > 1.5f ? 0.6f : 0.28f, dt); break; }
                (f.doing, f.time) = (Doing.Look, Random.Range(0.6f, 2.2f) + g.who.nature.look.x * 0.5f);
                break;
            case Doing.Look:
                Hold(g, f, bait - f.at, dt);
                if ((bait - f.at).magnitude > Stops + 0.5f) { f.doing = Doing.Come; break; }
                if (f.time > 0) break;
                if (Random.value < Wary.Takes(Taste(g), Eager(g), shy) * Will(g) && angler.Meet(g.who, f.kg, f.strength, f.at) is { } body)
                {
                    (twin, rig, hooked, of, keen, f.doing) = (body, angler.Sim, f, g, null, Doing.OnHook);
                    angler.Shown = true;
                    break;
                }
                Refuse(f);
                break;
        }
    }

    static float Will(Group g) => g.rests ? Unwilling : 1;

    /// Where the hooked fish is, when this group are of its kind, keep together and it is fighting within 8 m of them; else null.
    Vector3? Follows(Group g)
    {
        var sim = angler.Sim;
        if (sim == null || sim.Fish != FishState.Hooked || angler.Kind != g.who.name || !(g.who.shoals || g.habit is Habit.Nose or Habit.Cruise)) return null;
        var at = sim.FishPosition;
        return Flat(at, g.home) < 8 ? at : null;
    }
    static float Remembers(Group g) => Memory.Wariness(g.home, Save.Clock());
    float Taste(Group g) => g.who.Taste(angler.Offered);
    float Eager(Group g) => Appetite.At(g.waters, g.level - w.GroundAt(g.home) + Brook.Dip(g.home), Save.Clock());

    /// Turns away and lets it lie for a good while.
    void Refuse(One f)
    {
        (f.doing, f.turned) = (Doing.Idle, w.Now + Random.Range(35f, 80f));
        f.goal = f.at - Level(bait - f.at).normalized * 1.2f;
        f.time = 3;
        f.roll = 1;
        if (f == keen) keen = null;
    }

    void Idle(Group g, One f, float dt)
    {
        if (Follows(g) is Vector3 hooked)
        {
            // A length or so behind and beside it, as long as the water lets them; near the angler's feet they turn back.
            var toFeet = Level(w.Feet - hooked).normalized;
            var to = hooked - toFeet * 0.8f + Vector3.Cross(Vector3.up, toFeet) * (f.seed / 50 - 1);
            if (Flat(hooked, w.Feet) > 3.5f && g.level - w.GroundAt(to) > 0.4f)
            {
                Swim(g, f, to, 0.9f, dt, false); // up or down to where the hooked one is, as followers do
                if (f.Seen && Flat(f.at, w.Feet) < 12) Hint.Lore("followers", "걸린 물고기를 다른 물고기들이 따라왔다. 무리가 모여 있는 곳이다");
                return;
            }
        }
        switch (g.habit)
        {
            case Habit.Still:
            case Habit.Current:
                // In brown water after rain a trout leaves the heavy flow of the middle and lies in the slack at the edge.
                var lie = g.habit == Habit.Current ? Edge(g) : g.home;
                if (Flat(f.at, lie) > Strays) { Swim(g, f, lie, 0.5f, dt, false); break; }
                // A trout is never quite at rest in the current; a mandarin moves nothing but its fins.
                float sway = g.habit == Habit.Current ? 0.16f : 0.015f;
                var p = lie + new Vector3(Wave(f.seed, w.Now * 0.3f), Wave(f.seed + 5, w.Now * 0.2f) * 0.3f, Wave(f.seed + 7, w.Now * 0.3f)) * sway;
                // It slides aside over its place and back, a body's length and more within two seconds: that movement is what betrays it from the bank, a smudge of thirty pixels does not.
                var across = Vector3.Cross(Vector3.up, g.face).normalized;
                if (g.habit == Habit.Current) p = Wet(g, lie, p + across * (0.6f * Wave(f.seed + 9, w.Now * 0.5f)));
                // A trout in the current takes what the water brings it: a quick move aside or up, the flank flashing as it turns, and back to its lie.
                if (g.habit == Habit.Current)
                {
                    if (f.taking > 0) { f.taking -= dt; p = Wet(g, lie, lie + f.take); }
                    else if ((f.feed -= dt * (g.noon ? 1 : Eager(g) * (Hatching ? 1.6f : 1))) <= 0 && f.alarm < Wary.Uneasy)
                    {
                        (f.feed, f.taking, f.roll) = (g.noon ? Random.Range(2f, 4f) : Random.Range(3f, 8f), 0.45f, 1); // for the eye alone; not slowed by noon's small appetite: in three seconds of pictures no flank flashed, and a speck of 30 pixels is not found without (walk/491)
                        f.take = across * (Random.Range(0.35f, 0.7f) * (Random.value < 0.5f ? -1 : 1)) + Vector3.up * Random.Range(0.05f, 0.2f) + g.face * Random.Range(0.1f, 0.35f);
                        // With the sun off the water trout feed at the top, and under the glitter of quick water nothing else of them is to be seen: the ring shows where.
                        bool dusk = w.Sunward.y < 0.25f;
                        if (dusk) f.take.y = 0.9f;
                        f.take.y = Mathf.Min(f.take.y, g.level - 0.06f - lie.y); // not out of the water
                        // The mouth opens on it, white inside, and close under the top the water bulges over the turn.
                        f.body.Take(0.6f);
                        var top = lie + f.take;
                        var over = new Vector3(top.x, g.level, top.z);
                        if (g.level - top.y < 0.3f) w.Get<Rings>().Drop(over, dusk ? 1 : 0.6f, dusk ? 1 : 0.4f);
                        if (f.Seen && g.who.name == Species.Silver && Flat(f.at, w.Feet) < 18 && w.InView(f.at, 1)) Notebook.Glimpsed(Species.Silver, f.at);
                        if (f.Seen) Glow.Note("먹는 고기", f.at, 0.4f, 3);
                        if (f.Seen && Flat(f.at, w.Feet) < 14) Hint.Lore("nymphing", "물속에서 번쩍이는 물고기는 흘러오는 먹이를 받아먹고 있다. 그보다 상류 쪽으로 던져, 눈앞을 지나가게 해 보세요");
                    }
                }
                if (g.habit == Habit.Current && f.roll == 0 && Random.value < dt / 9) f.roll = 1; // now and then it turns on its side over the stones, and the flank flashes
                var was = f.at;
                f.at = Vector3.MoveTowards(f.at, p, (f.taking > 0 ? 1.6f : g.habit == Habit.Current ? 0.4f : 0.25f) * dt);
                float slides = g.habit == Habit.Current && dt > 0 ? Vector3.Dot(f.at - was, across) / dt : 0;
                // Taking, its nose goes to what it takes, up or aside; then back to facing the current.
                Pose(g, f, f.at, g.habit == Habit.Current && f.taking > 0 ? (g.face + f.take * 2.5f).normalized : (g.face + across * slides).normalized, dt);
                break;
            case Habit.Nose:
                if (Flat(f.at, f.goal) > 0.12f) { Swim(g, f, f.goal, 0.16f, dt); break; }
                // Head down between the stems, now and then on its side: that is the flash one sees.
                if (!Tailing(g, f, dt)) Hold(g, f, f.way + Vector3.down * (0.55f + 0.2f * Wave(f.seed, w.Now * 0.8f)), dt);
                if (f.time > 0) break;
                f.time = Random.Range(3f, 9f) * (g.rests ? 3 : 1);
                if (Random.value < 0.35f) f.roll = 1;
                else f.goal = Station(g, f, false);
                if (Random.value < 0.25f) { var up = f.at; up.y = g.level; w.Get<Rings>().Drop(up, 0.25f, 0.18f); }
                break;
            default:
                if (w.Get<Shoal>().Lamp is Vector3 lamp && Flat(g.home, lamp) < 14 && g.who.Taste(Offer.SmallFish) > 0.5f) { Prowl(g, f, lamp, dt); break; }
                // Now and then it tips down to pick something off the bottom, and its side flashes.
                if (f.taking > 0) { f.taking -= dt; Hold(g, f, f.way + Vector3.down * 1.3f, dt); break; }
                if ((f.feed -= dt * Eager(g)) <= 0 && f.alarm < Wary.Uneasy && g.level - w.GroundAt(f.at) < 2.5f)
                {
                    (f.feed, f.taking, f.roll) = (Random.Range(8f, 20f), Random.Range(0.8f, 1.5f), 0.6f);
                    if (f.Seen) Glow.Note("먹는 고기", f.at, 0.4f, 3);
                    if (f.Seen && Flat(f.at, w.Feet) < 14) Hint.Lore("grubbing", "바닥을 쪼며 번쩍이는 물고기는 먹이를 찾고 있다. 바닥 가까이 가라앉혀 보세요");
                }
                if (Flat(f.at, f.goal) < 0.4f || f.time < -40) { f.goal = Station(g, f, false); f.time = 0; if (Random.value < 0.3f) f.roll = 1; }
                // The second keeps beside the first.
                var goal = g.fish[0] != f && g.fish[0].doing == Doing.Idle ? g.fish[0].at - g.fish[0].way * 0.5f + Vector3.Cross(Vector3.up, g.fish[0].way) * 0.55f : f.goal;
                Swim(g, f, goal, ((g.rests ? 0.12f : 0.3f) + 0.1f * Wave(f.seed, w.Now * 0.2f)) * (1 - 0.5f * ColdNow), dt);
                if (ColdNow > 0.5f && f.Seen && Flat(f.at, w.Feet) < 12) Hint.Lore("cold morning", "추운 아침이라 물고기가 깊이 가라앉아 굼뜨다. 해가 들면 올라온다");
                break;
        }
    }

    /// By night round the edge of a lamp's light, where the small fish that gather in it can be seen against it; now and then a rush in among them.
    void Prowl(Group g, One f, Vector3 lamp, float dt)
    {
        var shoal = w.Get<Shoal>();
        if (f.slash <= 0 && !f.dashing) f.slash = Random.Range(4f, 12f);
        if (f.dashing)
        {
            var at = shoal.Centre;
            Swim(g, f, at, 2.4f, dt, false);
            if (Flat(f.at, at) > 0.45f && f.speed > 0.2f) return;
            var top = at; top.y = Wildlife.Still(at);
            w.Get<Rings>().Drop(top, 0.7f, 0.3f);
            shoal.Startle(at, 1.8f);
            NightWater.Slash(top, f.kg, g.who.model);
            (f.dashing, f.slash, f.roll) = (false, Random.Range(10f, 25f), 1);
            return;
        }
        // Slowly round the lit edge (Lamplight.Edge, 2.5 to 6 m from the lantern), on the water's side of it; it turns back where the ring runs ashore.
        var lantern = Lamplight.At ?? lamp;
        var centre = new Vector3(lantern.x, lamp.y, lantern.z);
        var from = Level(f.at - centre);
        float radius = 3 + 2.5f * (f.seed / 100), turn = Mathf.Atan2(from.z, from.x);
        Vector3 Ring(float by) => centre + new Vector3(Mathf.Cos(turn + by), 0, Mathf.Sin(turn + by)) * radius;
        float by = f.seed > 50 ? 0.5f : -0.5f;
        if (w.Depth(Ring(by)) < 0.3f) by = -by;
        var to = Ring(by);
        Swim(g, f, w.Depth(to) > 0.3f ? to : lamp + Level(lamp - centre).normalized * radius, 0.35f, dt);
        if ((f.slash -= dt) < 0 && shoal.fish.Count > 0) f.dashing = true;
    }

    // ---------------------------------------------------------------- moving

    void Swim(Group g, One f, Vector3 to, float pace, float dt, bool keepsDepth = true)
    {
        var way = to - f.at;
        if (keepsDepth && f.doing == Doing.Idle) way.y = High(g, f.at, f.big) - f.at.y;
        f.speed = Mathf.MoveTowards(f.speed, Mathf.Min(pace, way.magnitude * 1.5f), 0.6f * dt);
        // It swims where its head points, and the head comes round slowly.
        if (way.sqrMagnitude > 1e-4f) f.way = Vector3.RotateTowards(f.way, way.normalized, (1.2f + f.speed * 2) * dt, 0);
        var next = f.at + f.way * (f.speed * dt);
        next.y = Mathf.Clamp(next.y, Floor(g, next) + 0.06f, g.level - 0.12f);
        f.at = next;
        Pose(g, f, f.at, f.way, dt);
    }

    /// Grubbing head down where the water is not much deeper than it is long, a carp or a crucian breaks the surface with its tail:
    /// the tail waves out of the water in little stirs, rings spread from it, and that is how one finds them from the bank.
    /// True when it is tailing (it then takes its own pose).
    bool Tailing(Group g, One f, float dt)
    {
        float deep = g.level - w.GroundAt(f.at), length = f.body ? f.body.Length : 0.3f;
        if (deep > length * 0.85f || !f.Seen) return false;
        // Down onto the bottom, the snout at the bed. Now and then, for a second or two, it stands up steep enough for the tail fin
        // and a hand's width of the tail to stand clear of the water, swaying; then it lies down at a slant again.
        f.at.y = Mathf.MoveTowards(f.at.y, Floor(g, f.at) + 0.03f, 0.15f * dt);
        bool up = f.tailUp > 0;
        float steep = up ? Mathf.Asin(Mathf.Clamp((deep + 0.12f) / length, 0.5f, 0.985f)) : 45 * Mathf.Deg2Rad;
        steep += up ? 0.06f * Mathf.Sin(w.Now * 2.3f + f.seed) : 0; // the tail sways as it works the bed
        Hold(g, f, Level(f.way).normalized * Mathf.Cos(steep) + Vector3.down * Mathf.Sin(steep), dt);
        if (up) f.tailUp -= dt;
        if ((f.tail -= dt) > 0) return true;
        if (!up && Random.value < 0.5f) f.tailUp = Random.Range(1.2f, 2.2f);
        f.tail = up ? Random.Range(0.4f, 0.7f) : Random.Range(1.5f, 3.5f);
        var tail = f.body.Stem.position;
        tail.y = g.level;
        w.Get<Rings>().Drop(tail, Random.Range(0.3f, 0.5f), 0.3f);
        if (Random.value < 0.35f) FishWater.Say(FishWater.Mark.Dip, tail, f.kg, 0.3f); // now and then the tail slaps the surface softly; heard only from close by
        if (f.tailUp > 0) Glow.Note("꼬리 내민 고기", tail, 0.5f, 4);
        if (f.tailUp > 0 && Flat(f.at, w.Feet) < 25 && w.InView(tail, 1)) Hint.Lore("tailing", "물 밖으로 들락거리는 꼬리는 바닥을 뒤지는 붕어나 잉어다. 그 앞에 미끼를 살며시 놓아 보세요");
        return true;
    }

    void Hold(Group g, One f, Vector3 look, float dt)
    {
        f.speed = Mathf.MoveTowards(f.speed, 0, dt);
        if (look.sqrMagnitude > 1e-4f) Pose(g, f, f.at, look.normalized, dt);
        if (f.doing != Doing.Idle && Level(look).sqrMagnitude > 1e-4f) f.way = Vector3.RotateTowards(f.way, look.normalized, 2.5f * dt, 0);
    }

    /// The body rolls on its side for a moment when `roll` is set to 1, and the light flank shows.
    void Pose(Group g, One f, Vector3 at, Vector3 way, float dt, float fight = 0)
    {
        // Drawn never inside the stones one sees, however it got down there (a fish holding in the current is not moved by Swim); f.at stays as it is.
        at.y = Mathf.Max(at.y, Mathf.Min(Floor(g, at) + 0.03f, g.level - 0.05f));
        f.body.Current = (g.waters & (Waters.Stream | Waters.Fall)) != 0 ? Brook.Drift(at) : Vector3.zero;
        Glare(g, f, at, dt);
        var t = f.body.transform;
        t.Rotate(0, 0, -f.leans, Space.Self);
        if (f.speed > 0.05f) f.body.Swim(at, fight, dt); else f.body.Rest(at, way, dt);
        f.roll = Mathf.Max(0, f.roll - dt / 0.8f);
        // Always the flank one can see: half the flashes went off on the far side.
        // A brook fish leans less, so that its dark back stays in sight: on its side the whole of it was pale, a fish cut out of paper.
        f.leans = (g.habit == Habit.Current ? 38 : 55) * Mathf.Sin(f.roll * Mathf.PI) * (w.eye && Vector3.Dot(t.right, w.eye.transform.position - at) > 0 ? 1 : -1);
        t.Rotate(0, 0, f.leans, Space.Self);
    }

    /// Whether one can make it out from where the eye is: glare towards the sun, the dark of a bank mirrored in the water, wind on it, cloud and dusk (Wary.Sight).
    void Glare(Group g, One f, Vector3 at, float dt)
    {
        // A flank turned to the light shows for a moment through any glare: rushing into the lamplight, turning hard as a follower or a feeder does, or rolling as it flees.
        // In the brook the water itself draws that flank (Shown). No brighter than its paint: half as bright again, a crucian in the sun was white paper without scales.
        float side = g.habit == Habit.Current ? 0 : Mathf.Abs(f.leans) / 55, flash = Mathf.Max(f.dashing ? 1.3f * w.LampLit(new Vector3(at.x, g.level, at.z)) : 0, f.body.Flash, side);
        f.body.Veil(f.sight.Hidden(w, at, g.level, (g.habit == Habit.Current ? 0.35f : 0) + (Shallows.Shaded(at) ? -1 : 0), dt, flash), Coloured(g), g.level - w.GroundAt(at), g.habit == Habit.Current ? Mathf.Lerp(-0.6f, Mathf.Lerp(-0.66f, -0.8f, Mathf.InverseLerp(0.15f, 0.4f, g.level - at.y)), w.Sunward.y * 5) : 0); // from the bank a trout is its dark back: in the paint of its flank it was as light as the bed of the deep bend and not to be found
    }

    // ---------------------------------------------------------------- fright

    void Scatter(Group g, Vector3 from)
    {
        bool any = false;
        foreach (var f in g.fish)
        {
            if (f.doing is Doing.Bolt or Doing.Away or Doing.OnHook) continue;
            if (f == keen) keen = null;
            (f.doing, f.time, f.roll, any) = (Doing.Bolt, 3.5f, 1, true);
            // Away from it, to where the water is deepest or the cover thickest.
            float best = float.MinValue;
            for (int a = 0; a < 12; a++)
            {
                var way = Quaternion.Euler(0, a * 30 + f.seed, 0) * Vector3.forward;
                var p = f.at + way * 6;
                float depth = g.level - w.GroundAt(p), off = Vector3.Dot(way, Level(f.at - from).normalized);
                if (depth < 0.5f || g.level - w.GroundAt(f.at + way * 2.5f) < 0.35f) continue;
                float worth = off * 2 + Mathf.Min(depth, 4) * 0.5f + (g.habit == Habit.Current ? Vector3.Dot(way, g.face) * 3 : Shallows.At(p).Any);
                if (worth > best) (best, f.way) = (worth, way);
            }
            f.speed = 3.4f;
        }
        if (!any) return;
        // Told to whoever was watching it, or had come to see it.
        var one = g.fish[0];
        var why = one.fright.Worst;
        foreach (var f in g.fish) f.fright.Clear();
        if (why != Fear.None && Flat(one.at, w.Feet) < 16 && (g.noon || one.eyed > 1.5f)) { Hint.Say(Fright.Words(why)); if (g.noon) Noon.Scared(why, Save.Clock()); }
        float before = Remembers(g);
        Memory.Add(g.home, Save.Clock(), 0.45f);
        if (before > 0.3f) Hint.Lore("fish remember", "이곳 물고기들은 아까 일을 기억한다. 오늘은 쉽게 다가오지 않는다");
        g.back = w.Now + Random.Range(70f, 160f) * (1 + before); // and stay away longer where they remember
        Wildlife.Say(WildSound.FishBolt, g.home, 0.5f);
        // A boil where they stood.
        var top = g.fish[0].at; top.y = g.level;
        w.Get<Rings>().Drop(top, 0.9f, 0.35f);
    }

    void Bolt(Group g, One f, float dt)
    {
        f.speed = Mathf.Max(1.1f, f.speed - 1.5f * dt);
        var next = f.at + f.way * (f.speed * dt);
        float floor = w.GroundAt(next), deep = g.level - floor;
        // First away, then down, or nobody would see it go.
        if (deep > 0.3f) { next.y = Mathf.MoveTowards(f.at.y, Mathf.Max(Floor(g, next) + 0.15f, g.level - 2.6f), (f.time > 2.7f ? 0.25f : 0.9f) * dt); next.y = Mathf.Min(next.y, g.level - 0.12f); f.at = next; }
        else f.way = Quaternion.Euler(0, 200 * dt, 0) * f.way; // along the bank until there is water again
        Pose(g, f, f.at, f.way, dt, 0.7f);
        if (f.time > 0 && (g.level - f.at.y < 1.9f || Flat(f.at, g.home) < 4)) return;
        f.doing = Doing.Away;
        f.body.gameObject.SetActive(false);
    }

    /// Something hit the water; how hard is told by the speed at which the float came down.
    public override void Startle(Vector3 where, float reach)
    {
        foreach (var g in groups)
        {
            float most = 0;
            foreach (var f in g.fish)
            {
                if (f.doing is Doing.Away or Doing.Bolt or Doing.OnHook) continue;
                float splash = Wary.Splash(Flat(f.at, where), fall, Mathf.Max(0.2f, g.who.shy)) * (1 + 0.5f * Remembers(g));
                f.alarm = Mathf.Clamp01(f.alarm + splash);
                f.fright.Add(Fear.Splash, splash);
                most = Mathf.Max(most, f.alarm);
            }
            if (most >= 1) Scatter(g, where);
        }
    }

    // ---------------------------------------------------------------- the bait

    void Bait(float dt)
    {
        if (hooked != null) OnHook(dt);
        var sim = angler.Sim;
        if (sim == null) return;
        float moved = (sim.HookPosition - bait).magnitude / dt;
        bait = sim.HookPosition;
        // Update comes before the angler's, so the speed of the frame before counts too.
        fall = Mathf.Min(25, Mathf.Max(moved, fall - 60 * dt));
        if (angler.Way != Tackle.Float) { Work(dt); return; }
        bool lies = angler.isActiveAndEnabled && angler.Way == Tackle.Float && sim.Fish == FishState.None && !sim.LineBroken && sim.LineLength > 1.2f && bait.y < Surface(bait) && moved < 1.5f;
        drawn = lies ? drawn + dt : 0;
        if (drawn < 0.8f) { if (keen != null) Refuse(keen); return; }
        if (keen != null)
        {
            // Jerked away before its nose.
            if (moved > 0.5f && keen.doing is Doing.Look && (keen.alarm += 0.8f * dt) > Wary.Uneasy) Refuse(keen);
            return;
        }
        float near = Notices;
        foreach (var g in groups)
            foreach (var f in g.fish)
            {
                float away = Vector3.Distance(Stands(g, f), bait);
                if (f.doing != Doing.Idle || w.Now < f.turned || f.alarm > Wary.Uneasy || away > near) continue;
                (near, keen) = (away, f);
            }
        if (keen != null) (keen.doing, keen.time) = (Doing.Notice, Random.Range(0.5f, 2));
    }

    /// Fly and lure: a trout takes what drifts down its lane, a mandarin what brushes past its rock, and a carp will have none of it.
    void Work(float dt)
    {
        if (keen != null) Refuse(keen);
        for (int i = groups.Count - 1; i >= 0; i--)
            foreach (var f in groups[i].fish)
                for (int k = 0; f.doing == Doing.Idle && angler.LineAt(k, out var p); k += 2)
                {
                    float line = Wary.Line(Flat(p, Stands(groups[i], f)), Mathf.Max(0.2f, groups[i].who.shy));
                    if (line > f.alarm) { f.fright.Add(Fear.Line, line - f.alarm); f.alarm = line; }
                }
        var shown = angler.Worked;
        drawn = shown != null ? drawn + dt : 0;
        if (hooked != null || shown is not { } at || drawn < 0.6f) return; // just come down, it still moves
        foreach (var g in groups)
            foreach (var f in g.fish)
            {
                if (f.doing != Doing.Idle) continue;
                float away = Vector3.Distance(at, Stands(g, f));
                var does = angler.Way == Tackle.Lure ? Wary.ToLure(g.habit, Taste(g), away) : Lured.Follows;
                if (does == Lured.Flees) { f.alarm = Mathf.Clamp01(f.alarm + 1.5f * dt); continue; }
                if (does == Lured.Ignores || f.alarm > Wary.Uneasy) continue;
                if (angler.Way == Tackle.Fly)
                {
                    if (w.Now < f.turned || !(g.habit == Habit.Current ? Wary.InLane(at - Stands(g, f), g.face) : Flat(at, f.at) < 2.5f)) continue;
                    // One that is dragged across is no insect.
                    if (angler.Dragging > 0.35f) { f.turned = w.Now + Random.Range(6f, 12f); f.alarm += 0.15f; continue; }
                }
                else if (w.Now < f.turned) continue;
                if (Random.value < Wary.Comes(Taste(g), Eager(g), f.alarm) * Will(g) * Wary.BigTakes(f.big, HighSun) * (1 - 0.65f * Remembers(g)) && Pursue(g, f, does == Lured.Darts)) return;
                f.turned = w.Now + Random.Range(10f, 25f);
            }
    }

    bool Pursue(Group g, One f, bool bold)
    {
        var body = angler.Pursue(g.who, f.kg, f.strength, f.at, bold);
        if (!body) return false;
        (twin, rig, pursuit, hooked, of, f.doing) = (body, angler.Sim, angler.Pursuit, f, g, Doing.OnHook);
        body.transform.SetPositionAndRotation(f.at, f.body.transform.rotation);
        f.body.gameObject.SetActive(false);
        return true;
    }

    /// A calm fish that would eat it is in sight there, so no other comes to the fly or the lure.
    public bool Watched(Vector3 at) => groups.Exists(g => Taste(g) > 0.05f && g.fish.Exists(f => f.Seen && f.doing == Doing.Idle && f.alarm < Wary.Uneasy && Flat(f.at, at) < 3.2f));

    /// Back in its own body where the angler's was.
    void Return(One f, Vector3 at)
    {
        at.y = Mathf.Min(at.y, of.level - 0.12f);
        f.at = at;
        f.body.Weigh(f.kg);
        f.body.transform.SetPositionAndRotation(at, twin.transform.rotation);
        (f.leans, f.speed, f.way) = (0, 0, twin.transform.forward);
        f.body.gameObject.SetActive(true);
        (f.doing, hooked) = (Doing.Idle, null);
    }

    static float Surface(Vector3 p) => Brook.Level(p) is var level && float.IsNaN(level) ? Wildlife.Still(p) : level;

    /// From the take on the angler shows and moves it; before that it is this body, at the place where the bite code has it.
    void OnHook(float dt)
    {
        var f = hooked;
        var sim = angler.Sim;
        if (pursuit != null)
        {
            if (angler.Pursuit == pursuit) { f.at = pursuit.At; return; } // the angler shows it
            var was = pursuit;
            pursuit = null;
            if (sim != rig || sim.Fish == FishState.None)
            {
                angler.Yield();
                Return(f, was.At);
                // Pricked, or the rod struck over its head: gone. Otherwise it drops back to its place and lets the next ones pass.
                if (was.Struck || was.Since > 0) { f.fright.Clear(); Scatter(of, w.Feet); }
                else (f.turned, f.goal) = (w.Now + Random.Range(12f, 30f), of.home);
                return;
            }
        }
        if (sim != rig) { of.fish.Remove(f); Drop(f, of); fished.Add((of.key, of.hours)); hooked = null; return; } // landed, or the rig is gone and the fish with it
        switch (sim.Fish)
        {
            case FishState.Approaching:
            case FishState.Nibbling:
                (f.at, f.speed) = (sim.FishPosition, 0);
                Pose(of, f, f.at, f.way = Vector3.RotateTowards(f.way, (sim.HookPosition - f.at).sqrMagnitude > 1e-3f ? (sim.HookPosition - f.at).normalized : f.way, 3 * dt, 0), dt);
                twin.transform.rotation = f.body.transform.rotation;
                break;
            case FishState.Leaving:
            case FishState.None:
                Return(f, sim.FishPosition);
                f.fright.Clear(); // struck too soon: the angler says so
                Scatter(of, w.Feet);
                break;
            default:
                f.body.gameObject.SetActive(false);
                break;
        }
    }

    /// A float among the smelt is in the mouth of one of them before long.
    void Nip(float dt)
    {
        var shoal = w.Get<Smelt>();
        if (shoal.fish.Count == 0 || drawn < 1 || (nip -= dt) > 0) return;
        nip = Random.Range(2f, 7f);
        Shoal.Fish next = null;
        foreach (var s in shoal.fish) if (Flat(s.at, bait) < 3 && (next == null || (s.at - bait).sqrMagnitude < (next.at - bait).sqrMagnitude)) next = s;
        if (next == null) return;
        var spot = new Spot { waters = Wildlife.Kind(bait) | Waters.Island, depth = w.Depth(bait), hour = (float)(Save.Clock() % 24), rain = Weather.Now.Rain, offer = angler.Offered };
        var who = Species.Choose(spot, () => Random.value, _ => true, out float kg, out float strength);
        // The smelt of the shoal is already drawn there: the angler draws its own only from the take, or there would be two.
        if (who != null && who.shoals && angler.Meet(who, kg, strength, next.at) != null) angler.Shown = true;
    }
}

/// How plain something under the water is to the walker's eye just now, smoothed; for one fish or a whole shoal (Wary.Sight).
public class Glimpse
{
    public float seen = 1;
    public bool dark;
    float next;

    /// 0 plain to see to 1 gone into the water. `rough` is added to the wind's; below 0 it stands in shade (under lily pads), which mirrors no sky.
    public float Hidden(Wildlife w, Vector3 at, float surface, float rough, float dt, float flash = 0)
    {
        if (!w.eye || Peering.Below) return 0; // no glare and no mirror between
        var eye = w.eye.transform.position;
        if (w.Now > next)
        {
            // What the water mirrors there: sky, or the bank and the trees behind.
            next = w.Now + 0.5f + 0.2f * Random.value;
            var through = eye + (at - eye) * ((eye.y - surface) / Mathf.Max(eye.y - at.y, 1e-3f));
            var look = (through - eye).normalized;
            dark = eye.y > surface && Physics.Raycast(through + Vector3.up * 0.05f, new Vector3(look.x, -look.y, look.z), 80);
        }
        float r = Mathf.Clamp01(Wind.Force * Weather.Now.Wind / 7 + Mathf.Max(0, rough) + 0.4f * Weather.Now.Rain);
        float moon = 0.1f * Moon.Light(Moon.Lit(Save.Clock())) * Weather.Now.Sun; // clouds hide it as they hide the sun
        float now = Wary.Sight(eye, at, surface, w.Sunward, Weather.Now.Sun, r, dark || rough < 0, w.LampLit(new Vector3(at.x, surface, at.z)), moon);
        seen = Mathf.MoveTowards(seen, now, dt * 1.5f);
        // A flank turned to the light shows for a moment through any glare.
        return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.25f, 0.8f, Mathf.Max(seen, flash)));
    }
}
