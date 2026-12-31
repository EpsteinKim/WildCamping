using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Mushrooms, bilberries, wild garlic and dry twigs where they would grow, and picking them.
/// Each piece of forest always has the same ones; what was picked comes back after a day or more.
public class Forage : Chore
{
    public Terrain ground;
    public Pouch pouch;
    /// What stands in the forest, by kind. Bilberry bushes and their berries are separate, so that a picked bush stays.
    public GameObject[] mushrooms, garlics, twigs;
    public GameObject bush, berries;
    /// What bait hides under: a stone in the stream, a piece of wood. And a blade of grass to sit on.
    public GameObject stone, wood, blade;
    /// On the map: where a log lies for certain, beside the way to the water, and at which bank of the brook a stone (PlacesBuilder).
    public Vector2 log, slab;
    public float logTurn;

    /// For sound: what is being loosened, and what went into the pouch.
    public event Action<Food, Vector3> Touched, Picked;

    public class Find
    {
        public Food food;
        public long key;
        public Vector3 at;      // the middle of what is picked
        public float wide;      // how near the view has to pass it
        public Transform body;  // what shakes
        public Transform[] gone; // what is missing after picking
        public int jumps;        // of a grasshopper, since it was first disturbed
        public ResinPicking.Place bark; // of resin on a trunk
        public bool lid;         // the body is tipped up, and what is picked lies under it
    }

    const int Cell = 32, Side = (int)(Landscape.Size / Cell);
    const float Reach = 60, Arm = 2.5f, Loose = 1.6f, Long = 3.35f; // Loose: when it comes off

    [Serializable] struct Taken { public long key; public double until; }

    readonly Dictionary<Vector2Int, (GameObject root, List<Find> finds)> cells = new();
    readonly Dictionary<long, double> taken = new();
    readonly List<int> near = new();
    readonly List<Vector2Int> old = new();
    Thicket trees;
    Find looked, picking, refused;
    string full;
    Transform inHand;
    Grip grip;
    HandHold onFind;
    Vector2Int here = new(int.MinValue, 0);
    float t, yaw, pitch, yawTo, pitchTo, crouch, ahead;
    HandHold onLid;
    Vector3 hinge, axis;
    float tipped;
    bool loose, put;
    Vector3 lean;

    /// The same without garbage, for one who asks many times a second.
    public void Gather(List<Find> into) { into.Clear(); foreach (var c in cells.Values) into.AddRange(c.finds); }
    public IEnumerable<Find> Around => cells.Values.SelectMany(c => c.finds);
    public override bool Busy => picking != null;

    void Start() => Save.Part("picked", () => taken.Select(p => new Taken { key = p.Key, until = p.Value }).ToList(), list =>
    {
        taken.Clear();
        foreach (var p in list) if (p.until > Save.Clock()) taken[p.key] = p.until;
        foreach (var c in cells.Values) Pot.Discard(c.root);
        cells.Clear();
        here = new(int.MinValue, 0);
        asked = -1;
    });

    void Update()
    {
        if (Time.timeScale == 0 || !eye) return;
        Follow(2);
        Crawl(Save.Clock());
        Startle(Time.deltaTime);
    }

    Find leaping;
    Vector3 leapFrom, leapTo, wasAt;
    float leap;

    /// Grasshoppers sit for one who comes slowly and stops at arm's length. Run at, or walked over, they are off in a long jump, and after the third they are gone.
    public void Startle(float dt)
    {
        if (!(dt > 0)) return;
        float pace = (transform.position - wasAt).magnitude / dt;
        wasAt = transform.position;
        if (leaping != null && !leaping.body) leaping = null; // its stretch of the map was left behind
        if (leaping != null)
        {
            leap += dt / 0.55f;
            float t = Mathf.Min(1, leap);
            leaping.body.position = leaping.at = Vector3.Lerp(leapFrom, leapTo, t) + Vector3.up * (4 * 0.75f * t * (1 - t));
            if (t < 1) return;
            if (leaping.jumps > 2) { leaping.body.gameObject.SetActive(false); taken[leaping.key] = Save.Clock() + 3; leaping.food = (Food)(-1); }
            leaping = null;
            return;
        }
        if (pace < 0.8f || pace > 20 || picking != null) return;
        foreach (var (_, finds) in cells.Values)
            foreach (var f in finds)
            {
                if (f.food != Food.Hopper || Flat(f.at, transform.position) > (pace > 3 ? 4.5f : 1.3f)) continue;
                var away = f.at - transform.position;
                away.y = 0;
                var to = f.at + Quaternion.Euler(0, (f.jumps * 53 + f.key % 61) % 70 - 35, 0) * away.normalized * 2.6f;
                to.y = Height(to) + 0.02f;
                if (to.y < 1) continue; // not into the water
                (leaping, leap, leapFrom, leapTo) = (f, 0, f.at, to);
                f.jumps++;
                f.body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(to - f.at, Vector3.up));
                Touched?.Invoke(f.food, f.at);
                if (f.jumps == 1) Hint.Lore("hopper", "메뚜기는 뛰어가면 달아납니다. 천천히 다가가 한 걸음 앞에서 멈추고 E로 잡으세요");
                return;
            }
    }

    /// Grows the forest floor around the player, a few cells at a time, and drops what is far behind.
    public void Follow(int budget)
    {
        var p = transform.position;
        var now = new Vector2Int(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
        if (now == here) return;
        trees ??= FindAnyObjectByType<Wildlife>()?.Woods ?? new Thicket(ground);
        int far = Mathf.CeilToInt(Reach / Cell);
        for (int z = -far; z <= far; z++)
            for (int x = -far; x <= far; x++)
            {
                var key = now + new Vector2Int(x, z);
                if (cells.ContainsKey(key)) continue;
                if (budget-- <= 0) return;
                cells[key] = Grow(key);
            }
        here = now;
        old.Clear();
        foreach (var key in cells.Keys) if (key != Morning && Mathf.Max(Mathf.Abs(key.x - now.x), Mathf.Abs(key.y - now.y)) > far + 1) old.Add(key);
        foreach (var key in old) { Pot.Discard(cells[key].root); cells.Remove(key); }
    }

    static readonly Vector2Int Morning = new(int.MaxValue, 0); // no stretch of the map: the worms of one morning, all round the camp
    const float Stretched = 1.9f; // 13 cm: one that crawls is twice as long as one on the hook
    const float Trodden = 0.08f; // m by which a path's middle is drawn above the ground (PlacesBuilder)
    double asked = -1;
    bool untold;

    /// On the morning after rain earthworms lie on the paths round the fire, for bait. New ones with each such morning.
    public void Crawl(double clock)
    {
        if (picking == null && Math.Abs(clock - asked) > 0.05)
        {
            asked = clock;
            bool wet = Showers.Worms(clock), lie = cells.TryGetValue(Morning, out var had);
            // A whole day slept away in one frame brings the next morning's.
            if (lie && (!wet || had.root.name != Name((int)(clock / 24)))) { Pot.Discard(had.root); cells.Remove(Morning); looked = null; lie = false; }
            if (wet && !lie) { cells[Morning] = Worms((int)(clock / 24)); untold = true; }
        }
        if (!untold || !Hint.Clear || camper.Seated || !walker.enabled || !cells.TryGetValue(Morning, out var there) || Flat(transform.position, camper.fire.transform.position) > 18) return;
        if (!Hint.Told("worms out") && TryGetComponent<Guide>(out var guide) && !guide.Settled) return;
        untold = false;
        int left = 0;
        foreach (var f in there.finds) if (f.food >= 0) { left++; Glow.Note("지렁이", f.at, 0.25f, 20, 0, 1); }
        if (left > 0) Hint.While("worms out", "비가 온 뒤라 지렁이가 맨땅으로 나왔습니다. 야영지 둘레의 흙길을 보고 E로 주우면 미끼로 씁니다");
    }

    static string Name(int day) => $"Worms of day {day}";

    (GameObject, List<Find>) Worms(int day)
    {
        var root = new GameObject(Name(day));
        var finds = new List<Find>();
        var rng = new System.Random(day * 7919 + 3);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        // On the trodden earth of the paths that meet at the camp: in grass and between stones nobody saw them.
        var fire = camper.fire.transform.position;
        var path = !TryGetComponent<Guide>(out var guide) ? new() : guide.trails.SelectMany(t => t.at.Zip(t.at.Skip(1), (from, to) => (from, to)))
            .Where(p => Flat(new(p.from.x, 0, p.from.y), fire) < 22 || Flat(new(p.to.x, 0, p.to.y), fire) < 22).ToList();
        for (int i = 0; i < 200 && finds.Count < 5 && path.Count > 0; i++)
        {
            var (from, to) = path[rng.Next(path.Count)];
            var on = Vector2.Lerp(from, to, R(0, 1)) + new Vector2(R(-0.12f, 0.12f), R(-0.12f, 0.12f));
            var at = new Vector3(on.x, 0, on.y);
            if (Flat(at, fire) is < 2 or > 18) continue;
            at.y = Height(at);
            if (at.y < WaterLevel.Still(at) + 0.35f || Up(at).y < 0.93f || finds.Exists(f => Flat(f.at, at) < 2) || Rain.Cover(at) > 0 || Physics.CheckSphere(at + Vector3.up * 0.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var find = new Find { food = Food.Worm, key = 1L << 45 | (long)day << 8 | (long)finds.Count, at = at + Vector3.up * Trodden, wide = 0.22f };
            find.body = Set(pouch.shapes[(int)Food.Worm], at, R(0, 360), Stretched, -Trodden, 1, root.transform);
            find.gone = new[] { find.body };
            finds.Add(Left(find));
        }
        return (root, finds);
    }

    (GameObject, List<Find>) Grow(Vector2Int key)
    {
        var finds = new List<Find>();
        var root = new GameObject("Forest floor");
        if (Mathf.Abs(key.x + 0.5f) * 2 >= Side - 2 || Mathf.Abs(key.y + 0.5f) * 2 >= Side - 2) return (root, finds);
        var data = ground.terrainData;
        var origin = ground.transform.position;
        var rng = new System.Random(key.x * 73856093 ^ key.y * 19349663 ^ 5);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        int res = data.alphamapResolution, wide = Cell * res / (int)Landscape.Size;
        int px = (int)((key.x * Cell - origin.x) / data.size.x * res), pz = (int)((key.y * Cell - origin.z) / data.size.z * res);
        var paint = data.GetAlphamaps(px, pz, wide, wide); // layers: grass, forest, rock, pebble, snow, cliff
        var full = new bool[4];
        for (int i = 0; i < 40; i++)
        {
            // Every number is drawn whether it is needed or not, so that one find cannot move the others.
            float u = R(0, 1), v = R(0, 1), luck = R(0, 1), turn = R(0, 360), size = R(0.8f, 1.2f);
            int shape = rng.Next(1000), seed = rng.Next();
            var at = new Vector3((key.x + u) * Cell, 0, (key.y + v) * Cell);
            float grass = paint[(int)(v * wide), (int)(u * wide), 0], forest = paint[(int)(v * wide), (int)(u * wide), 1];
            if (grass + forest < 0.6f || (at - camper.fire.transform.position).sqrMagnitude < 14 * 14) continue;
            at.y = Height(at);
            var up = Up(at);
            trees.Near(at, 9, near);
            int firs = 0, close = -1;
            float gap = 99;
            foreach (int k in near)
            {
                float d = Flat(trees.At(k), at);
                if (d < (trees.IsTree(k) ? 0.45f : 1.6f)) { firs = -1; break; } // inside a trunk or a rock
                if (!trees.IsTree(k)) continue;
                firs++;
                if (d < gap) (gap, close) = (d, k);
            }
            if (firs < 1) continue;
            // Porcini in the needles near a trunk, garlic in damp deep shade low down, bilberry where light falls between trees higher up.
            Food food;
            if (forest > 0.5f && gap is > 0.9f and < 3.5f && up.y > 0.88f && at.y is > 3 and < 420 && luck < 0.06f) food = Food.Mushroom;
            else if (firs >= 5 && up.y > 0.94f && forest > 0.3f && at.y is > 1.6f and < 26 && luck < 0.07f) food = Food.Garlic;
            else if (firs <= 4 && gap > 2 && up.y > 0.8f && at.y is > 12 and < 450 && luck < 0.11f) food = Food.Berries;
            else if (gap < 2.4f && up.y > 0.85f && luck is > 0.9f and < 0.96f) food = Food.Twigs;
            else continue;
            if (full[(int)food]) continue; // one of a kind in a cell
            full[(int)food] = true;
            finds.Add(Make(food, ((long)(key.x + Side) << 24) | ((long)(key.y + Side) << 8) | (long)i, at, up, turn, size, shape, seed, root.transform));
        }
        Bait(key, finds, paint, wide, root.transform);
        Dressing(key, finds, paint, wide, root.transform);
        Resin(key, finds, root.transform);
        return (root, finds);
    }

    /// Bait: of its own after everything else, with its own numbers, so that what always grew here stays where it was.
    void Bait(Vector2Int key, List<Find> finds, float[,,] paint, int wide, Transform root)
    {
        var rng = new System.Random(key.x * 83492791 ^ key.y * 29986577 ^ 11);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        long Key(int i) => ((long)(key.x + Side) << 24) | ((long)(key.y + Side) << 8) | (long)i;
        // One stone in the shallows of each stretch of the stream.
        var nodes = Array.FindAll(Brook.Down, k => Mathf.FloorToInt(k.at.x / Cell) == key.x && Mathf.FloorToInt(k.at.y / Cell) == key.y && k.drop < 0.12f);
        if (nodes.Length > 6)
        {
            var k = nodes[rng.Next(nodes.Length)];
            Slab(k, k.half * R(0.72f, 0.86f) * (rng.Next(2) * 2 - 1), 200);
        }
        void Slab(in Brook.Node k, float off, int id)
        {
            var at = k.at + new Vector2(-k.along.y, k.along.x) * off;
            var place = new Vector3(at.x, Brook.Cross(k, Mathf.Abs(off), at), at.y);
            finds.Add(Lid(Food.Caddis, Key(id), place, Vector3.up, stone, R(0, 360), R(0.9f, 1.15f), root));
        }
        bool wood_ = false, grass = false;
        bool Here(Vector2 p) => p != default && Mathf.FloorToInt(p.x / Cell) == key.x && Mathf.FloorToInt(p.y / Cell) == key.y;
        var own = rng; // so that the certain ones do not shift the others
        rng = new System.Random(3);
        if (Here(log)) { var at = new Vector3(log.x, 0, log.y); at.y = Height(at); finds.Add(Lid(Food.Worm, Key(209), at, Up(at), wood, logTurn, 1.05f, root)); }
        if (Here(slab))
        {
            var k = Brook.Down.OrderBy(n => (n.at - slab).sqrMagnitude).First();
            Slab(k, k.half * 0.86f * Mathf.Sign(Vector2.Dot(slab - k.at, new Vector2(-k.along.y, k.along.x))), 201);
        }
        rng = own;
        for (int i = 0; i < 14; i++)
        {
            float u = R(0, 1), v = R(0, 1), turn = R(0, 360), size = R(0.85f, 1.15f), luck = R(0, 1);
            var at = new Vector3((key.x + u) * Cell, 0, (key.y + v) * Cell);
            at.y = Height(at);
            var up = Up(at);
            if (at.y < 1.2f || up.y < 0.9f || (at - camper.fire.transform.position).sqrMagnitude < 8 * 8) continue;
            float meadow = paint[(int)(v * wide), (int)(u * wide), 0], forest = paint[(int)(v * wide), (int)(u * wide), 1];
            trees.Near(at, 5, near);
            bool clear = true, shade = false;
            foreach (int k in near) { float d = Flat(trees.At(k), at); clear &= d > (trees.IsTree(k) ? 0.9f : 1.8f); shade |= trees.IsTree(k); }
            if (!clear) continue;
            if (!wood_ && shade && forest + meadow > 0.7f && luck < 0.16f) { wood_ = true; finds.Add(Lid(Food.Worm, Key(210 + i), at, up, wood, turn, size, root)); }
            else if (!grass && !shade && meadow > 0.75f && luck > 0.75f)
            {
                grass = true;
                var find = new Find { food = Food.Hopper, key = Key(230 + i), at = at + up * 0.13f, wide = 0.2f };
                for (int j = 0; j < 9; j++) Set(blade, at + Quaternion.Euler(0, j * 40, 0) * Vector3.forward * R(0.02f, 0.12f), R(0, 360), R(0.7f, 1.1f), 0.01f, 0.5f, root);
                find.body = Set(pouch.shapes[(int)Food.Hopper], at, turn, 1.15f, 0, 0, root);
                find.body.position = find.at;
                find.body.rotation = Quaternion.Euler(-38, turn, 0);
                find.gone = new[] { find.body };
                finds.Add(Left(find));
            }
        }
    }

    /// For tying flies, again with numbers of its own: a feather a bird let fall on the open shore, a tuft of deer hair caught low on a fir in the wood.
    void Dressing(Vector2Int key, List<Find> finds, float[,,] paint, int wide, Transform root)
    {
        if (pouch.shapes.Length <= (int)Food.Hair || !pouch.shapes[(int)Food.Hair]) return;
        var rng = new System.Random(key.x * 49979687 ^ key.y * 15485863 ^ 17);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        long Key(int i) => ((long)(key.x + Side) << 24) | ((long)(key.y + Side) << 8) | (long)i;
        bool feather = false, hair = false;
        for (int i = 0; i < 12; i++)
        {
            float u = R(0, 1), v = R(0, 1), turn = R(0, 360), luck = R(0, 1);
            var at = new Vector3((key.x + u) * Cell, 0, (key.y + v) * Cell);
            at.y = Height(at);
            var up = Up(at);
            if (up.y < 0.9f || (at - camper.fire.transform.position).sqrMagnitude < 6 * 6) continue;
            float forest = paint[(int)(v * wide), (int)(u * wide), 1];
            trees.Near(at, 4, near);
            float gap = 99;
            foreach (int k in near) gap = Mathf.Min(gap, Flat(trees.At(k), at) - (trees.IsTree(k) ? 0 : 1.2f));
            Food food;
            if (!feather && gap > 3 && at.y is > 0.15f and < 3 && luck < 0.25f) (food, feather) = (Food.Feather, true);
            else if (!hair && gap is > 0.5f and < 1.6f && forest > 0.4f && luck > 0.85f) (food, hair) = (Food.Hair, true);
            else continue;
            var find = new Find { food = food, key = Key(300 + i), at = at + up * 0.02f, wide = 0.18f };
            find.body = Set(pouch.shapes[(int)food], at, turn, 1.3f, -0.004f, 1, root);
            find.gone = new[] { find.body };
            finds.Add(Left(find));
        }
    }

    /// Dry resin on a spruce: first on a trunk broken off beside the path near the camp, then on the nearest trees along the paths, each on the side that looks at the path.
    void Resin(Vector2Int key, List<Find> finds, Transform root)
    {
        if (!TryGetComponent<Angler>(out var angler)) return;
        weeping ??= Weeping(angler);
        for (int i = 0; i < weeping.Count; i++)
        {
            var w = weeping[i];
            if (Mathf.FloorToInt(w.stand.position.x / Cell) != key.x || Mathf.FloorToInt(w.stand.position.z / Cell) != key.y || Run(angler, w, root, out var place, out var lumps) is not { } run) continue;
            finds.Add(Left(new Find { food = Food.Resin, key = ((long)(key.x + Side) << 24) | ((long)(key.y + Side) << 8) | (74L + i), at = place.at, wide = 0.2f, body = run, gone = lumps, bark = place }));
        }
    }

    /// A trunk with resin: its model and how that stands, where the resin looks and how high it lies.
    class Weeper { public GameObject look; public Pose stand; public Vector3 scale, way; public float high; public int seed; }
    List<Weeper> weeping;
    const int Weep = 3;

    static Transform Run(Angler angler, Weeper w, Transform root, out ResinPicking.Place place, out Transform[] lumps) =>
        ResinPicking.Run(w.look, w.stand, w.scale, w.way, w.high, w.seed, angler, root, out place, out lumps) is var run && run ? run : null;
    static bool Holds(Angler angler, Weeper w)
    {
        if (Run(angler, w, null, out _, out _) is not { } run) return false;
        Pot.Discard(run.gameObject);
        return true;
    }

    /// Reckoned once.
    List<Weeper> Weeping(Angler angler)
    {
        var all = new List<Weeper>();
        if (!(woods = FindAnyObjectByType<Trees>()) || !TryGetComponent<Guide>(out var guide)) return all;
        var fire = camper.fire.transform.position;
        // The trodden paths, a point every two metres at most.
        var path = new List<Vector3>();
        foreach (var trail in guide.trails)
            for (int i = 1; i < trail.at.Length; i++)
            {
                Vector2 from = trail.at[i - 1], to = trail.at[i];
                int steps = Mathf.CeilToInt((to - from).magnitude / 2);
                for (int k = 0; k < steps; k++) { var p = Vector2.Lerp(from, to, (float)k / steps); path.Add(new Vector3(p.x, 0, p.y)); }
            }
        path = path.OrderBy(p => Flat(p, fire)).ToList();
        // The wood begins some 45 m from the fire: nearer than that stands one trunk broken off long ago.
        foreach (float dry in new[] { 1.8f, 0.6f }) // m over the water: on the meadow, and on the shingle only if there is no place there
            if (path.Where(p => Flat(p, fire) is > 15 and < 28).Select(p => Broken(angler, p, path, dry)).FirstOrDefault(w => w != null) is { } snag) { all.Add(snag); break; }
        var tried = new HashSet<int>();
        foreach (var p in path.Where(p => Flat(p, fire) is > 28 and < 65))
        {
            if (all.Count >= Weep) break;
            if (all.Exists(o => Flat(o.stand.position, p) < 18)) continue;
            trees.Near(p, 9, near);
            foreach (int k in near.Where(k => trees[k].prototypeIndex < 2 && trees[k].heightScale > 0.7f).OrderBy(k => Flat(trees.At(k), p)).ToArray())
            {
                float far = Flat(trees.At(k), p);
                if (far < 1.2f || !tried.Add(k)) continue;
                // The side that looks at the path, or a little beside it where a bough hangs there.
                var found = new[] { 0, 25, -25, 45, -45 }.Select(turn => Weeps(angler, k, Quaternion.Euler(0, turn, 0) * Vector3.ProjectOnPlane(p - trees.At(k), Vector3.up).normalized, far)).FirstOrDefault(w => w != null);
                if (found == null) continue;
                all.Add(found);
                break;
            }
        }
        return all;
    }

    /// A trunk broken off above the eyes, three metres beside the path at `p`, on level dry ground where nothing else stands.
    Weeper Broken(Angler angler, Vector3 p, List<Vector3> path, float dry)
    {
        for (int turn = 0; turn < 360; turn += 30)
        {
            var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
            var at = p - way * 3;
            at.y = Height(at);
            if (Flat(at, camper.fire.transform.position) is < 15 or > 25 || at.y < WaterLevel.Still(at) + dry || path.Exists(o => Flat(o, at) < 2.2f) || Physics.CheckCapsule(at + Vector3.up * 1.2f, at + Vector3.up * 2, 0.9f, ~0, QueryTriggerInteraction.Ignore)) continue;
            trees.Near(at, 2.5f, near);
            if (near.Count > 0 || Enumerable.Range(0, 8).Any(i => Mathf.Abs(Height(at + Quaternion.Euler(0, 45 * i, 0) * Vector3.forward * 0.72f) - at.y) > 0.12f)) continue;
            for (int round = 0; round < 360; round += 30)
            {
                var w = new Weeper { look = woods.looks[0], stand = new Pose(at, Quaternion.AngleAxis(7, way) * Quaternion.Euler(0, round, 0)), scale = Vector3.one, way = way, high = at.y + 1.27f, seed = round + turn };
                if (!Holds(angler, w)) continue;
                ResinPicking.Snag(w.look, w.stand, w.seed, angler);
                return w;
            }
        }
        return null;
    }

    /// With level ground for the feet, nothing beside them, and no boughs before the bark, its own or a neighbour's, all the way to the path: they hid the hands and the resin (run 12).
    Weeper Weeps(Angler angler, int k, Vector3 way, float far)
    {
        Vector3 Wide(int o) => new(trees[o].widthScale, trees[o].heightScale, trees[o].widthScale);
        Pose Stood(int o) => Trees.Stand(ground.terrainData, ground.transform.position, trees[o]);
        var stand = trees.At(k) + way * 0.72f;
        stand.y = Height(stand);
        if (stand.y < 1 || Mathf.Abs(stand.y - trees.At(k).y) > 0.3f) return null;
        trees.Near(stand, 1.6f, near);
        if (near.Exists(o => o != k)) return null;
        var bark = trees.At(k) + way * 0.2f; bark.y = stand.y + 1.27f;
        trees.Near(stand, far + 4, near);
        if (near.Exists(o => trees.IsTree(o) && !ResinPicking.Open(woods.looks[trees[o].prototypeIndex], Stood(o), Wide(o), bark, way, Mathf.Max(1.7f, far)))) return null;
        var w = new Weeper { look = woods.looks[trees[k].prototypeIndex], stand = Stood(k), scale = Wide(k), way = way, high = bark.y, seed = k % 1000 };
        return Holds(angler, w) ? w : null;
    }
    Trees woods;
    ResinPicking resin;

    Find Lid(Food food, long key, Vector3 at, Vector3 up, GameObject cover, float turn, float size, Transform root)
    {
        var find = new Find { food = food, key = key, at = at + up * 0.07f, wide = 0.2f, lid = true };
        find.body = Instantiate(cover, root).transform;
        find.body.SetPositionAndRotation(at - up * 0.02f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn, 0));
        find.body.localScale *= size;
        var under = Instantiate(pouch.shapes[(int)food], root).transform;
        under.SetPositionAndRotation(at + up * 0.006f, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, turn + 70, 0));
        find.gone = new[] { under };
        return Left(find);
    }

    Transform Set(GameObject what, Vector3 place, float yaw, float scale, float sink, float follow, Transform root)
    {
        var t = Instantiate(what, root).transform;
        place.y = Height(place) - sink;
        t.SetPositionAndRotation(place, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Up(place)), follow) * Quaternion.Euler(0, yaw, 0));
        t.localScale = Vector3.one * scale;
        return t;
    }

    /// Nothing there when it was taken not long ago.
    Find Left(Find find)
    {
        if (!taken.TryGetValue(find.key, out double until)) return find;
        if (until > Save.Clock()) { foreach (var g in find.gone) g.gameObject.SetActive(false); find.food = (Food)(-1); }
        else taken.Remove(find.key);
        return find;
    }

    float Height(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    Vector3 Up(Vector3 p)
    {
        var q = p - ground.transform.position;
        return ground.terrainData.GetInterpolatedNormal(q.x / ground.terrainData.size.x, q.z / ground.terrainData.size.z);
    }

    Find Make(Food food, long key, Vector3 at, Vector3 up, float turn, float size, int shape, int seed, Transform root)
    {
        var find = new Find { food = food, key = key };
        var rng = new System.Random(seed);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Transform Set(GameObject what, Vector3 place, float yaw, float scale, float sink, float follow) => this.Set(what, place, yaw, scale, sink, follow, root);
        Vector3 Beside(float far) => at + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * far;
        switch (food)
        {
            case Food.Mushroom:
                find.body = Set(mushrooms[shape % mushrooms.Length], at, turn, size * 1.25f, 0.012f, 0.35f);
                find.gone = new[] { find.body };
                (find.at, find.wide) = (at + up * 0.09f, 0.15f);
                // Sometimes a little one beside it that is left to grow.
                if (shape % 3 == 0) Set(mushrooms[1], Beside(R(0.14f, 0.3f)), R(0, 360), size * 0.6f, 0.008f, 0.35f);
                break;
            case Food.Berries:
                for (int i = 0, n = 5 + shape % 4; i < n; i++) Set(bush, Beside(R(0.28f, 0.85f)), R(0, 360), R(0.6f, 1), 0.05f, 0.8f);
                find.body = Set(bush, at, turn, size, 0.02f, 0.8f);
                var fruit = Instantiate(berries, find.body).transform;
                find.gone = new[] { fruit };
                (find.at, find.wide) = (at + up * 0.18f * size, 0.26f);
                break;
            case Food.Garlic:
                for (int i = 0, n = 7 + shape % 6; i < n; i++) Set(garlics[i % garlics.Length], Beside(0.24f + R(0, 1) * 0.95f), R(0, 360), R(0.75f, 1.15f), 0.005f, 0.6f);
                find.body = Set(garlics[1], at, turn, size, 0.005f, 0.6f);
                find.gone = new[] { find.body };
                (find.at, find.wide) = (at + up * 0.1f, 0.24f);
                break;
            default:
                var under = Set(twigs[shape % twigs.Length], at, turn, size * 0.62f, -0.03f, 1);
                find.body = Set(twigs[(shape + 1) % twigs.Length], at, turn + R(40, 80), size * 0.5f, -0.05f, 1); // the upper one, which the hand takes
                find.gone = new[] { find.body, under };
                (find.at, find.wide) = (at + up * 0.05f, 0.24f);
                break;
        }
        return Left(find);
    }

    // --- picking

    /// Nearest to the middle of the view among what can be reached.
    Find Look()
    {
        Find best = null;
        float least = 1;
        foreach (var (_, finds) in cells.Values)
            foreach (var f in finds)
            {
                if (f.food < 0 || f == leaping) continue;
                var to = f.at - eye.position;
                float along = Vector3.Dot(to, eye.forward);
                if (along < 0.2f || to.sqrMagnitude > Arm * Arm) continue;
                if (f.food == Food.Resin && (to.sqrMagnitude > 1.9f * 1.9f || Vector3.Dot(to.normalized, f.bark.outward) > -0.4f)) continue; // from before it
                float off = (to - eye.forward * along).magnitude / f.wide;
                if (off < least) (least, best) = (off, f);
            }
        return best;
    }

    public override string Offer(CampSpot spot)
    {
        if (picking != null) return "";
        looked = spot || camper.Seated || !walker.enabled ? null : Look();
        if (looked == null) return "";
        if (looked.food == Food.Resin) return "E  송진 떼기";
        if (pouch.Full)
        {
            if (refused != looked) (refused, full) = (looked, pouch.Stuffed + "   Tab  펴 보기");
            return full;
        }
        refused = null;
        return looked.food switch { Food.Mushroom => "E  그물버섯 따기", Food.Berries => "E  빌베리 따기", Food.Garlic => "E  산마늘 뜯기", Food.Caddis => "E  돌 들춰 보기", Food.Worm => looked.lid ? "E  나무토막 들춰 보기" : "E  지렁이 줍기", Food.Hopper => "E  메뚜기 잡기", _ => "E  마른 가지 줍기" };
    }

    public override void Use(CampSpot spot)
    {
        if (looked == null || pouch.Full && looked.food != Food.Resin) return;
        picking = looked;
        looked = null;
        (t, loose, put) = (0, false, false);
        if (picking.food == Food.Resin) { resin = new ResinPicking(this, camper, picking.bark, picking.gone); return; }
        // From the player's side, whichever way it grows.
        var back = picking.body.InverseTransformDirection(Quaternion.Euler(0, Mathf.Atan2(picking.at.x - eye.position.x, picking.at.z - eye.position.z) * Mathf.Rad2Deg, 0) * new Vector3(1, 0.3f, 0));
        onFind = new HandHold(picking.body, picking.food == Food.Mushroom ? new Vector3(0, 0.042f, 0) : picking.body.InverseTransformPoint(picking.at), Vector3.up, back, picking.food == Food.Mushroom ? 0.018f * picking.body.lossyScale.x : 0.014f, 0.03f) { Closed = 0 };
        if (picking.food == Food.Twigs)
        {
            // Round the branch, on the side of the hand and clear of the one it lies on. Both branches run along z; these are places inside them (branch_0, branch_1).
            var (branch, from) = (picking.body, Quaternion.Euler(0, Mathf.Atan2(picking.at.x - eye.position.x, picking.at.z - eye.position.z) * Mathf.Rad2Deg, 0));
            bool near = Vector3.Dot(branch.forward, from * new Vector3(0.7f, 0, -0.7f)) < 0;
            var at = branch.name.StartsWith(twigs[0].name) ? near ? new Vector3(-0.027f, -0.024f, -0.16f) : new Vector3(-0.024f, -0.034f, 0.16f) : near ? new Vector3(0.052f, -0.05f, -0.173f) : new Vector3(0.027f, 0.005f, 0.173f);
            onFind = new HandHold(branch, at, Vector3.forward * Mathf.Sign(Vector3.Dot(branch.forward, from * new Vector3(-0.85f, 0, -0.5f))), Vector3.up, 0.028f * branch.lossyScale.x) { Closed = 0 };
        }
        if (picking.lid)
        {
            // The left hand tips it up by its near edge, the right one takes what is under it.
            var near = Quaternion.Euler(0, Mathf.Atan2(picking.at.x - eye.position.x, picking.at.z - eye.position.z) * Mathf.Rad2Deg, 0);
            var box = picking.body.GetComponentInChildren<Renderer>().bounds;
            float half = Mathf.Min(box.extents.x, box.extents.z) * 0.85f;
            (hinge, axis, tipped) = (box.center + near * Vector3.forward * half + Vector3.down * box.extents.y * 0.7f, near * Vector3.right, 0);
            var edge = box.center + near * new Vector3(-0.05f, 0, -half);
            onLid = new HandHold(picking.body, picking.body.InverseTransformPoint(edge), picking.body.InverseTransformDirection(near * Vector3.right), picking.body.InverseTransformDirection(near * new Vector3(0, 0.6f, -0.8f)), 0.02f, 0.03f) { Closed = 0 };
            onFind = new HandHold(picking.gone[0], Vector3.zero, picking.gone[0].InverseTransformDirection(near * new Vector3(-0.85f, 0, 0.5f)), picking.gone[0].InverseTransformDirection(near * new Vector3(0.2f, 0.9f, -0.35f)), 0.005f, 0.02f) { Closed = 0 };
        }
        walker.Seated = true; // the feet stay while bending down
        var to = picking.at - eye.position;
        float flat = new Vector2(to.x, to.z).magnitude;
        // Down and forward until the arm reaches it.
        crouch = Mathf.Clamp(-to.y - 0.45f, 0.1f, 1.2f);
        ahead = Mathf.Clamp(flat - 0.42f, 0.1f, 1.1f);
        lean = eye.localPosition;
        (yaw, pitch) = (transform.eulerAngles.y, walker.Pitch);
        yawTo = yaw + Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        pitchTo = Mathf.Atan2(-to.y - crouch, Mathf.Max(flat - ahead, 0.1f)) * Mathf.Rad2Deg;
    }

    void Resin(float dt)
    {
        if (!put) { Hint.Hold(); Hint.Past(); } // no other words over the hands: those about the bare hook stood there all the time
        if (!loose) { loose = resin.Comes(dt); return; }
        t += dt;
        if (t < ResinPicking.Long)
        {
            int off = resin.Off;
            resin.Show(dt, t, ResinPicking.Long);
            if (resin.Off > off) Touched?.Invoke(Food.Resin, picking.at);
            return;
        }
        if (!put)
        {
            put = true;
            Stuff.Put(Food.Resin);
            Picked?.Invoke(Food.Resin, picking.at);
            Hint.Say("송진을 한 번 쓸 만큼 떼었다. 작업대에서 씁니다");
        }
        if (resin.After(dt, t - ResinPicking.Long)) return;
        resin.Clear();
        resin = null;
        taken[picking.key] = Save.Clock() + 96; // it runs slowly
        picking.food = (Food)(-1);
        picking = null;
    }

    public override void Tick(float dt, Press press)
    {
        if (picking == null) return;
        if (resin != null) { Resin(dt); return; }
        float before = t;
        t += dt;
        float down = Ease(0, 0.65f, t) * (1 - Ease(Long - 0.95f, Long, t)), turn = Ease(0, 0.6f, t), last = Ease(0, 0.6f, before);
        // Only what is added each frame, so that the mouse stays free.
        transform.Rotate(0, Mathf.DeltaAngle(yaw, yawTo) * (turn - last), 0);
        walker.Pitch += (pitchTo - pitch) * (turn - last);
        eye.localPosition = lean + new Vector3(0, -crouch, ahead) * down;

        // It is worked loose: mushrooms turned, bushes and leaves pulled.
        onFind.Closed = Mathf.InverseLerp(0.2f, 1.05f, t);
        if (picking.lid)
        {
            onFind.Closed = loose ? 1 : Mathf.InverseLerp(1.05f, Loose, t);
            onLid.Closed = Mathf.InverseLerp(0.3f, 0.75f, t) * (1 - Mathf.InverseLerp(2.5f, 2.8f, t));
            float tip = 64 * (Ease(0.75f, 1.2f, t) - Ease(1.85f, 2.5f, t));
            picking.body.RotateAround(hinge, axis, tip - tipped);
            tipped = tip;
            if (before <= 0.75f && t > 0.75f) Touched?.Invoke(picking.food, picking.at);
            if (t is > 0.3f and < 2.8f) camper.Held[0] = onLid;
        }
        else if (t < Loose + 0.05f && t > 1)
        {
            float w = Mathf.Sin((t - 1) * 19) * (1 - Ease(Loose - 0.25f, Loose + 0.05f, t));
            float w0 = before < 1 ? 0 : Mathf.Sin((before - 1) * 19) * (1 - Ease(Loose - 0.25f, Loose + 0.05f, before));
            picking.body.Rotate(picking.food == Food.Mushroom ? new Vector3(1.5f, 16, 0) * (w - w0) : new Vector3(3.5f, 0, 2.5f) * (w - w0), Space.Self);
            if (before <= 1) Touched?.Invoke(picking.food, picking.at);
        }
        if (!loose && t >= Loose)
        {
            loose = true;
            if (picking.food is Food.Mushroom) { inHand = picking.body; inHand.SetParent(null, true); }
            else
            {
                inHand = Instantiate(pouch.shapes[(int)picking.food], picking.at, Quaternion.Euler(0, yawTo, 0)).transform;
                if (picking.food == Food.Worm && !picking.lid) inHand.localScale *= Stretched;
                foreach (var g in picking.gone) g.gameObject.SetActive(false);
            }
            grip = new Grip(inHand, eye, 0.55f);
            Bounce.On(inHand); // under the crowns the open sky alone made glass of dry twigs
            onFind = picking.food switch
            {
                Food.Berries => new HandHold(inHand, new Vector3(0, 0.002f, 0.012f), Vector3.forward),
                Food.Garlic => new HandHold(inHand, new Vector3(0, 0.004f, 0.085f), Vector3.back, new Vector3(1, 0.3f, 0), 0.01f, 0.03f),
                Food.Twigs => new HandHold(inHand, new Vector3(0, 0.012f, 0), Vector3.back, new Vector3(0.3f, 1, 0), 0.024f),
                > Food.Twigs => new HandHold(inHand, new Vector3(0, 0.002f, 0), Vector3.forward), // on the open palm
                _ => onFind,
            };
        }
        if (loose)
        {
            // Looked at from all sides, then into the pouch at the left hip.
            if (!put && t > Loose + 1.05f) { put = true; grip.Again(); Picked?.Invoke(picking.food, inHand.position); }
            bool upright = picking.food == Food.Mushroom;
            float show = (t - Loose) * 30;
            var lie = picking.food switch { Food.Mushroom => Quaternion.Euler(-14, show, 8), Food.Garlic => Quaternion.Euler(52, 192 + show * 0.2f, 0), Food.Twigs => Quaternion.Euler(-12, 88 + show * 0.2f, 0), _ => Quaternion.Euler(-28, show * 0.3f, 0) };
            grip.Hold(dt, put ? new Vector3(-0.22f, -0.6f, 0.2f) : new Vector3(0.02f, upright ? -0.14f : -0.09f, 0.36f), lie);
        }
        if (t > 0.2f) camper.Held[1] = onFind;
        if (t < Long) return;
        Pot.Discard(inHand.gameObject);
        pouch.Put(picking.food);
        if (Baiting.Is(picking.food)) Hint.Once("bait", "Tab  주머니를 펴서 미끼를 바늘에 꿸 수 있습니다");
        if (picking.food is Food.Feather or Food.Hair) Hint.Once("tying stuff", "깃털과 사슴 털이 모이면 모닥불 곁에서 Tab  주머니를 펴 플라이를 맬 수 있습니다");
        taken[picking.key] = Save.Clock() + (picking.key % 256 is 201 or 209 ? 10 : 26 + picking.key % 37); // hours; under the log and the slab that are there for certain others have crept by the next morning
        picking.food = (Food)(-1);
        picking = null;
        eye.localPosition = lean;
        walker.Seated = false;
    }
}
