using System.Collections.Generic;
using UnityEngine;

/// At the brook, until its first fish: where one stands and where one throws, as at the lake. Two readers of the pictures knew neither (2026-12-25).
public partial class Guide
{
    const string Post = "설 자리";
    // The ring may lie half a metre past a first cast: held at 9.9 with the cast at 9.9 too, it lay pressed to its edge and a throw half a metre long put the line over the fish (NoonTests 896 of 1200, now 916).
    const float Near_ = 8, Far_ = Lead.Cast + 0.5f, First = Lead.Cast; // metres: a first fly cast, thrown when the line lies straight, goes that far (WalkCheck.FlyRing); the lure goes as far as one presses
    /// Metres a second: from below the lip of a pool the quick water takes the fly line, and the fly with it, out of the ring within a second; over slower water it drifts for seven and more (WalkCheck.FlyDrift). Lure and float do not mind.
    const float Quick = 1;
    /// Rings, in metres from the fall, where the line draws the fly after a second for all that.
    static readonly float[] Draws = { 175, 377 };
    public const float Spread = 1.5f;      // half the ring: a pool is 4 to 6 m wide, and a beginner's fly comes down within that of the middle

    readonly List<(Vector3 stand, Vector3 lands, float quick)> posts = new(); // quick: the fastest water between the two
    int searched; // the node of the brook up to which they have been looked for
    /// One for each pool where there is one for the rod in the hand. Nothing of it changes, so each is looked for once, one pool with every thought: all at once took 150 ms.
    public List<(Vector3 stand, Vector3 lands)> Posts { get { while (NextPost()) { } return posts.FindAll(p => Suits(p.quick)).ConvertAll(p => (p.stand, p.lands)); } }

    bool Suits(float quick) => quick < Quick || angler.Way != Tackle.Fly;

    (Vector3 stand, Vector3 lands)? post; // the nearest
    bool there;                          // one stands at it
    /// The brook's first fish is still to be caught, by one who is at a pool with a place to stand.
    bool Learning => post != null && (noon > 1 ? noon == 3 || !there : goal.where == Goals.Stream || goal.key == "bait" && Baited);

    /// Half the ring one throws at: before the fish of the noon no larger than the error it was reckoned for.
    float Round => noon > 1 ? Lead.Error : Spread;

    /// What one looks at to throw there: the ring itself, for the fly comes down where one looks (FlyLine.Turn).
    Vector3 Eyed => Ring;

    void Nearest()
    {
        NextPost();
        post = null;
        float near = 25;
        foreach (var p in posts) if (Suits(p.quick) && Flat(p.stand - transform.position).magnitude is var far && far < near && Mathf.Abs(p.stand.y - transform.position.y) < 6) (near, post) = (far, (p.stand, p.lands));
        if (noon > 0 && Sunny is { } sun && Flat(sun.stand - transform.position).magnitude is var off && off < 25)
        {
            post = Leads; // no ring before it is known where
            if (post is { } to) near = Flat(to.stand - transform.position).magnitude;
        }
        there = post != null && near < (there ? 2.5f : 1.5f);
    }

    int noon; // as Goals.Now.noon
    (Vector3 stand, Vector3 lands)? sunny;
    bool sought;
    /// The pool of the clear noon (Noon): not so deep that its bed goes dark and slow enough to see into, with a place to throw from; null until all have been looked for.
    (Vector3 stand, Vector3 lands)? Sunny
    {
        get
        {
            if (sought || searched < Brook.Down.Length) return sunny;
            sought = true;
            float best = 9;
            foreach (var p in posts)
            {
                var k = Brook.Down[0];
                foreach (var n in Brook.Down) if ((n.at - Flat(p.lands)).sqrMagnitude < (k.at - Flat(p.lands)).sqrMagnitude) k = n;
                if (Depth(k) is var deep && (deep < 0.5f || deep > 1.2f) || p.quick > 0.7f || LieBelow(p.stand, p.lands, k) is not { } lie || Mathf.Abs(deep - 0.7f) + p.quick >= best) continue;
                (best, sunny) = (Mathf.Abs(deep - 0.7f) + p.quick, (p.stand, p.lands));
                (Noon.Lie, Noon.Face) = (lie, -new Vector3(k.along.x, 0, k.along.y));
            }
            return sunny;
        }
    }

    readonly (Vector3 stand, Vector3 lands)?[] leads = new (Vector3, Vector3)?[3];
    readonly IEnumerator<(Vector3 stand, Vector3 lands)?>[] reckoning = new IEnumerator<(Vector3, Vector3)?>[3];
    readonly bool[] reckoned = new bool[3];
    readonly System.Diagnostics.Stopwatch spent = new();
    float timid; // the fish they were reckoned for
    /// Where to stand and where to throw to the fish of the noon with the rod in the hand (Lead): the current keeps its way at high and at low water, so it is looked for once for each rod. Null until that is done.
    (Vector3 stand, Vector3 lands)? Leads => reckoned[(int)angler.Way] ? leads[(int)angler.Way] ?? sunny : null;

    /// Half a millisecond of that a frame, from 30 m off on: done within a second or two, before one is there.
    void Reckon()
    {
        int way = (int)angler.Way;
        if (timid != Noon.Timid) { timid = Noon.Timid; System.Array.Clear(reckoned, 0, 3); System.Array.Clear(reckoning, 0, 3); }
        if (noon == 0 || reckoned[way] || Noon.Lie is not { } lie || sunny is not { } sun || Flat(sun.stand - transform.position).sqrMagnitude > 30 * 30) return;
        spent.Restart();
        var work = reckoning[way] ??= Reckoned(way, lie, sun);
        while (work.MoveNext()) { leads[way] = work.Current; if (spent.Elapsed.TotalMilliseconds > 0.5) return; }
        reckoned[way] = true;
        reckoning[way] = null;
        if (leads[way] is { } at) leads[way] = (On(Flat(at.stand)), new Vector3(at.lands.x, Brook.Level(new Vector3(at.lands.x, lie.y, at.lands.z)), at.lands.z));
        wait = 0; // the marks at once
    }

    IEnumerator<(Vector3 stand, Vector3 lands)?> Reckoned(int way, Vector3 lie, (Vector3 stand, Vector3 lands) sun)
    {
        float top = Brook.Level(lie);
        Vector3 Top(Vector3 p) => new(p.x, top, p.z);
        // A stone at the ring's edge is borne, but a ring without one is better.
        float Open(Vector3 p) => !(Brook.Level(Top(p)) is var level && Mathf.Abs(level - top) < 0.15f && level - Height(p) > 0.4f) || Physics.CheckSphere(Top(p) + Vector3.up * 0.1f, 0.45f) ? 0 : Physics.CheckSphere(Top(p) + Vector3.up * 0.1f, Lead.Error) ? 0.1f : 1;
        var pool = Brook.Down[0];
        foreach (var n in Brook.Down) if ((n.at - Flat(lie)).sqrMagnitude < (pool.at - Flat(lie)).sqrMagnitude) pool = n;
        bool Stands(Vector3 stand, Vector3 lands) { var ring = pool; ring.at = Flat(lands); return Worth(Flat(stand), ring, 1) > 0; }
        bool fly = way == (int)Tackle.Fly;
        return Lead.From((Lead.Rig)way, timid, sun.stand, Top(lie), Noon.Face, fly ? Near_ : 5, fly ? Far_ : 14, fly ? Lead.Cast : Flat(sun.lands - sun.stand).magnitude, p => Brook.Drift(Top(p)), Open, p => Slope(Flat(p)), Stands).GetEnumerator();
    }

    /// Where the fish of the noon lies: below the ring, so that what comes down there drifts past its nose, and as far to the side as that allows, for the line lies between the ring and the stand (Wary.Line, Wary.InLane).
    Vector3? LieBelow(Vector3 stand, Vector3 lands, in Brook.Node k)
    {
        Vector2 from = Flat(stand), to = Flat(lands), side = new(-k.along.y, k.along.x);
        Vector3? best = null;
        float most = -9; // nearer to the line than 0.6 m it would take fright of a good cast
        for (float down = 1.2f; down < 2.6f; down += 0.3f)
            for (float over = -0.7f; over < 0.75f; over += 0.1f)
            {
                var p = to + k.along * down + side * over;
                var way = to - from;
                float off = (p - from - way * Mathf.Clamp01(Vector2.Dot(p - from, way) / way.sqrMagnitude)).magnitude;
                var at = new Vector3(p.x, k.level, p.y);
                float top = Brook.Level(at), deep = top - Mathf.Max(Height(at), Brook.Bed(p, out float bed) ? bed + 0.08f : -99);
                float worth = off - 0.1f * down - 1.2f * Mathf.Max(0, deep - 0.5f); // over the paler bed towards the side its back and its shadow stand out
                if (off < 0.6f || worth <= most || !(deep > 0.45f) || !Holding.Clear(at)) continue;
                (most, best) = (worth, new Vector3(p.x, top - deep * 0.35f, p.y));
            }
        return best;
    }

    /// How far one has come with the plan for the noon, 0 when there is none or it is not the hour.
    int Sighting(bool planned, double clock)
    {
        if (!planned || !kept.slept || !Noon.Open(clock) || Rower.Under || Sunny is not { } sun) return 0;
        if (Flat(sun.stand - transform.position).magnitude > 20) return 1;
        Hint.While("noon pool", "한낮의 맑은 웅덩이입니다. 뛰지 말고 다가가, 멈춰 서서 바닥의 그림자를 찾으세요");
        return Noon.Here && Noon.Fled ? 4 : Noon.Spotted ? 3 : 2;
    }

    /// The stand nearest to where one is, near or far; null until all have been looked for.
    Vector3? NearestPost(bool? slow = null)
    {
        if (searched < Brook.Down.Length) return null;
        Vector3? best = null;
        foreach (var p in posts) if (Suits(p.quick) && (slow is not { } so || Angler.Slow(p.lands) == so) && (best is not { } b || Flat(p.stand - transform.position).sqrMagnitude < Flat(b - transform.position).sqrMagnitude)) best = p.stand;
        return best;
    }

    const string Slack_ = "돌이 물살을 막은 곳";
    List<Vector3> slacks; // the still water below each big stone, on its surface
    float slackAge = 99;  // since words spoke of it: "behind a stone" was said, and two readers did not know which side that is (2026-12-28)

    /// The still water below a big stone, a throw away and before the eyes: ringed and named for a while when words speak of it, and whenever one looks round (V).
    void Slack()
    {
        slackAge += 0.25f;
        if (Level == 0 || !atBrook) return;
        slacks ??= Slacks();
        Vector3? best = null;
        foreach (var s in slacks) if ((s - eye.position).sqrMagnitude is > 5 * 5 and < 18 * 18 && (best is not { } b || Rank(s) < Rank(b))) best = s;
        if (best is { } at) Glow.Note(Slack_, at + Vector3.up * 0.1f, 0.7f, 0.6f, -1, Mathf.Clamp01(12 - slackAge));
    }

    List<Vector3> Slacks()
    {
        var all = new List<Vector3>();
        if (FindAnyObjectByType<Stream>() is not { rocks: { } rocks }) return all;
        foreach (var r in rocks)
        {
            if (r.y < 0.45f) continue;
            var at = new Vector2(r.x, r.z);
            var k = Brook.Down[0];
            foreach (var n in Brook.Down) if ((n.at - at).sqrMagnitude < (k.at - at).sqrMagnitude) k = n;
            if ((k.at - at).magnitude > k.half) continue;
            // The first open water below it, where it still holds back the current (Brook.Pace): a smaller stone often lies in between.
            for (float after = 1.4f; after < 3; after += 0.4f)
            {
                var below = at + k.along * (r.y * after);
                var p = new Vector3(below.x, k.level, below.y);
                float top = Brook.Level(p);
                if (!(top + Brook.Dip(p) - Height(p) > 0.35f) || Physics.CheckSphere(new Vector3(p.x, top, p.z), 0.4f)) continue; // NaN: no
                p.y = top;
                if (Physics.CheckSphere(new Vector3(r.x, top + 0.2f, r.z), r.y * 0.6f) && Holds(p, new Vector3(-k.along.y, 0, k.along.x) * (r.y * 2))) all.Add(p); // the stone stands out of the water
                break;
            }
        }
        return all;
    }

    /// The water there runs at most half as fast as the quicker of the two sides, and that by enough to be seen.
    public static bool Holds(Vector3 p, Vector3 side) => Holds(BrookRises.Speed(p), BrookRises.Speed(p + side), BrookRises.Speed(p - side));
    public static bool Holds(float here, float left, float right) => Mathf.Max(float.IsNaN(left) ? 0 : left, float.IsNaN(right) ? 0 : right) is var beside && here < beside * 0.5f && beside - here > 0.15f;

    /// Looks through the next pool down the brook; false when there is none left.
    bool NextPost()
    {
        var run = Brook.Down;
        ref int i = ref searched;
        while (i < run.Length && run[i].deep < 0.42f) i++;
        if (i >= run.Length) return false;
        float best = float.MinValue;
        (Vector3, Vector3, float) spot = default;
        for (; i < run.Length && run[i].deep >= 0.42f; i++)
            if (Depth(run[i]) is var deep && deep > 0)
            {
                float s = run[i].s, quick = System.Array.Exists(Draws, d => Mathf.Abs(d - s) < 5) ? Quick : run[i].speed;
                for (int j = i + 1; j < run.Length && (run[j].at - run[i].at).magnitude < Far_ + 3; j++)
                {
                    quick = Mathf.Max(quick, run[j].speed);
                    for (int side = -1; side < 2; side += 2)
                        for (float out_ = -0.4f; out_ < 1.3f; out_ += 0.4f)
                        {
                            var stand = run[j].at + new Vector2(-run[j].along.y, run[j].along.x) * (side * (run[j].half + out_));
                            if (Worth(stand, run[i], deep) is var worth && worth > 0 && worth - 3 * quick > best) (best, spot) = (worth - 3 * quick, (On(stand), new Vector3(run[i].at.x, Brook.Top(run[i]), run[i].at.y), quick));
                        }
                }
            }
        if (best > float.MinValue) posts.Add(spot);
        return true;
    }

    /// The least depth within a throw's error of the middle, 0 where nothing bites at one side of it: by the depth the angler asks for, the drawn water and its Dip.
    float Depth(in Brook.Node k)
    {
        float least = 9;
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector3(k.at.x, k.level, k.at.y) + (i == 4 ? Vector3.zero : Quaternion.Euler(0, i * 90, 0) * new Vector3(k.along.x, 0, k.along.y) * 1.2f);
            float deep = Brook.Level(p) + Brook.Dip(p) - Height(p);
            if (!Species.Bites(new global::Spot { waters = Waters.Stream, depth = deep, hour = Day.Hour, clock = Save.Clock() })) return 0; // NaN too
            least = Mathf.Min(least, deep);
        }
        return least;
    }

    /// The most the ground rises or falls within half a metre of it.
    float Slope(Vector2 at)
    {
        float here = On(at).y, most = 0;
        for (int i = 0; i < 4; i++) most = Mathf.Max(most, Mathf.Abs(On(at + new Vector2(i % 2 == 0 ? 0.5f : 0, i % 2 == 0 ? 0 : 0.5f) * (i < 2 ? 1 : -1)).y - here));
        return most;
    }

    /// How good it is to stand there and throw to that pool; 0: not at all.
    float Worth(Vector2 stand, in Brook.Node pool, float deep)
    {
        var way = pool.at - stand;
        float far = way.magnitude;
        if (far < Near_ || far > Far_) return 0;
        way /= far;
        float up = -Vector2.Dot(way, pool.along);
        if (up < 0.7f) return 0; // up the current, along the pool and not across it
        var feet = On(stand);
        float top = Brook.Top(pool);
        float water = Brook.Level(feet + Vector3.up * (top - feet.y)), over = feet.y - top;
        if (!float.IsNaN(water) && water - feet.y > 0.12f || over > 0.9f || over < -0.35f) return 0; // no deeper than the ankles, no high bank, and no step of the brook between
        float slope = Slope(stand);
        if (slope > 0.3f) return 0;
        // Nothing but water, and no boulder out of it, for two metres before the ring and one behind it, and the pool seen over the ground between.
        for (float m = far - 2; m < far + 1.1f; m += 0.5f) { var p = stand + way * m; if (!(Mathf.Abs(Brook.Level(new Vector3(p.x, top, p.y)) - top) < 0.15f) || /* NaN too; and no step of a cascade in the ring */ Physics.CheckSphere(new Vector3(p.x, top + 0.1f, p.y), 0.45f)) return 0; }
        var eyes = feet + Vector3.up * 1.6f; var to = new Vector3(pool.at.x, top, pool.at.y);
        for (float t = 0.2f; t < 0.9f; t += 0.1f) if (Vector3.Lerp(eyes, to, t) is var p && Height(p) > p.y - 0.1f) return 0;
        if (Physics.CheckCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.7f, 0.35f) || Physics.Linecast(eyes, to + Vector3.up * 0.15f) || Physics.Raycast(eyes, new Vector3(way.x, 0.3f, way.y), far)) return 0;
        return deep + up - slope - Mathf.Abs(far - First);
    }
}
