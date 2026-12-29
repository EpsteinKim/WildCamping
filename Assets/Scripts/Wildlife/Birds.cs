using System.Collections.Generic;
using UnityEngine;

/// One bird: wings from recorded poses, flight from where it wants to go.
public class Bird
{
    public readonly Rig Body;
    readonly Wildlife w;
    readonly Quaternion[][] beat = new Quaternion[8][];
    readonly Quaternion[] glide;
    readonly bool[] isWing;    // joints that the recorded beat moves
    readonly int[] shoulder;
    readonly bool folds;       // the scan has folded wings of its own, so the spread ones are put away
    public readonly float Seed = Random.value * 100;

    public Vector3 Place, Going = Vector3.forward;
    /// Wing beats a second, how much of the beat is used (0 glides), and how far the wings are out.
    public float Rate = 4, Beat = 1, Open = 1;
    /// Nose-up angle added to the direction of flight, and the bank.
    public float Pitch, Bank;
    /// Extra turns for single joints, set by the owner every frame.
    public readonly Dictionary<int, Quaternion> Extra = new();
    public float Phase;
    public bool Struck { get; private set; } // a downstroke began this frame

    public Bird(Wildlife world, Rig kind, float size, bool foldsAway)
    {
        w = world; folds = foldsAway;
        Body = w.Make(kind, size);
        Phase = Random.value;
        for (int i = 0; i < 8; i++) beat[i] = Body.Find("flap" + i).turn;
        glide = Body.Find("glide").turn;
        isWing = new bool[Body.bones.Length];
        for (int i = 0; i < isWing.Length; i++)
        {
            string n = Body.bones[i].name;
            isWing[i] = n.StartsWith("shoulder") || n.StartsWith("elbow") || n.StartsWith("wrist") || n.StartsWith("finger") || n.StartsWith("feather") || !folds && !n.StartsWith("head") && !n.StartsWith("neck") && !n.StartsWith("thigh") && !n.StartsWith("shin") && !n.StartsWith("ankle") && !n.StartsWith("foot");
        }
        shoulder = new[] { Body["shoulderL"], Body["shoulderR"] };
        if (Body.Has("thighL")) Extra[Body["thighL"]] = Extra[Body["thighR"]] = Quaternion.Euler(82, 0, 0); // legs tucked back
    }

    /// Steers towards `wish` (a velocity) with limited turning, and banks into the turn.
    public void Fly(Vector3 wish, float grip, float dt)
    {
        var before = Going;
        Going = Vector3.Lerp(Going, wish, 1 - Mathf.Exp(-grip * dt));
        Place += Going * dt;
        var a = new Vector3(before.x, 0, before.z); var b = new Vector3(Going.x, 0, Going.z);
        float turn = dt > 0 ? Vector3.SignedAngle(a, b, Vector3.up) / dt : 0;
        Bank = Mathf.Lerp(Bank, Mathf.Clamp(-Mathf.Atan(turn * Mathf.Deg2Rad * b.magnitude / 9.81f) * Mathf.Rad2Deg, -60, 60), 1 - Mathf.Exp(-4 * dt));
    }

    public void Pose(float dt, Quaternion? facing = null)
    {
        float was = Phase;
        Phase = Mathf.Repeat(Phase + dt * Rate, 1);
        Struck = Phase < was && Beat > 0.3f && Open > 0.5f;
        var r = Body;
        r.Clear();
        float t = Phase * 8, f = t - Mathf.Floor(t);
        Quaternion[] a = beat[(int)t % 8], b = beat[((int)t + 1) % 8];
        // The body rides up on the downstroke.
        r.transform.SetPositionAndRotation(Place + Vector3.up * (Beat * Open * 0.02f * r.transform.localScale.y * Mathf.Sin(Phase * Mathf.PI * 2)), facing ?? Quaternion.LookRotation(Going.sqrMagnitude > 1e-4f ? Going : Vector3.forward) * Quaternion.Euler(-Pitch, 0, Bank));
        for (int i = 0; i < isWing.Length; i++)
        {
            if (Extra.TryGetValue(i, out var q)) r.Set(i, q);
            else if (isWing[i] && Open > 0.01f) r.SetAll(i, Quaternion.Slerp(glide[i], Quaternion.Slerp(a[i], b[i], f), Beat));
            else r.Set(i, Quaternion.identity);
        }
        r.Apply();
        if (folds) foreach (int i in shoulder) r.bones[i].localScale = Vector3.one * Mathf.Max(Open, 0.001f);
    }

    public void Away() => Wildlife.Discard(Body.gameObject);
}

/// A few crows crossing the valley on their way somewhere else.
public class Flock : Creature
{
    public readonly List<Bird> birds = new();
    readonly List<Vector3> slots = new();
    Vector3 lead, course;
    float wait = 12, call, height;

    public override void Tick(float dt)
    {
        if (birds.Count == 0)
        {
            if ((wait -= dt) > 0) return;
            wait = Random.Range(50f, 130f);
            if (!Wildlife.Raining && Wildlife.During(5, 20.3f) > 0.5f) Come(Random.value * 360, 330);
            return;
        }
        // Follow the land, high enough to clear the trees.
        height = Mathf.Lerp(height, Mathf.Max(0, w.GroundAt(lead + course * 5)) + 42, Ease(0.4f, dt));
        lead += course * dt; lead.y = height;
        bool gone = true;
        for (int i = 0; i < birds.Count; i++)
        {
            var b = birds[i];
            float s = b.Seed, time = w.Now;
            var slot = lead + Quaternion.LookRotation(course) * (slots[i] + new Vector3(Wave(s, time * 0.12f) * 5, Wave(s + 1, time * 0.15f) * 2.5f, Wave(s + 2, time * 0.1f) * 6));
            b.Fly(course + Vector3.ClampMagnitude((slot - b.Place) * 0.5f, 4), 1.4f, dt);
            float rest = Mathf.Clamp01(Wave(s + 3, time * 0.22f) * 5 - 1.2f);
            b.Beat = Mathf.Lerp(b.Beat, 1 - rest, Ease(5, dt));
            b.Rate = 3.1f + 0.5f * Wave(s + 4, time * 0.3f) + Mathf.Clamp(slot.y - b.Place.y, 0, 2) * 0.5f;
            b.Pose(dt);
            if (b.Struck && Flat(b.Place, w.Feet) < 70) Wildlife.Say(WildSound.CrowWings, b.Place, 0.3f);
            if (Flat(b.Place, w.Feet) < 380) gone = false;
        }
        if ((call -= dt) < 0) { call = Random.Range(4f, 12f); Wildlife.Say(WildSound.CrowCall, birds[Random.Range(0, birds.Count)].Place, 0.8f); }
        if (!gone) return;
        foreach (var b in birds) b.Away();
        birds.Clear();
    }

    /// Brings a flock in from a bearing, `far` metres out, on a line that passes near the walker.
    public void Come(float bearing, float far)
    {
        if (birds.Count > 0) return;
        var from = Quaternion.Euler(0, bearing, 0) * Vector3.forward;
        var side = Vector3.Cross(Vector3.up, from) * Random.Range(-70f, 70f);
        lead = w.Feet + from * far + side;
        course = Level(w.Feet + side * 0.4f - lead).normalized * 11.5f;
        height = lead.y = Mathf.Max(0, w.GroundAt(lead)) + 42;
        int n = Random.Range(5, 8);
        slots.Clear();
        for (int i = 0; i < n; i++)
        {
            slots.Add(new Vector3(Random.Range(-11f, 11f), Random.Range(-4f, 4f), i * -5 + Random.Range(-2f, 2f)));
            birds.Add(new Bird(w, w.crow, Random.Range(0.94f, 1.06f), false) { Place = lead + Quaternion.LookRotation(course) * slots[i], Going = course });
        }
    }
}

/// A buzzard that hangs on the rising air above the steepest ground around.
public class Raptor : Creature
{
    public Bird bird;
    Vector3 centre;
    float angle, wide = 45, wait = 4, call = 20, effort, flapFor, hourWait;
    int tail, head;

    public override void Tick(float dt)
    {
        bool day = !Wildlife.Raining && Wildlife.During(7, 19.6f) > 0.5f;
        if (bird == null)
        {
            if (!day || (wait -= dt) > 0) return;
            wait = 20;
            centre = Cliffs();
            bird = new Bird(w, w.raptor, 1.05f, false) { Place = centre + Vector3.right * wide, Going = Vector3.forward * 10, Rate = 2.4f, Beat = 0 };
            tail = bird.Body["tail"]; head = bird.Body["head"];
            return;
        }
        // The circle drifts with the wind, then the bird slides back to the cliff.
        angle += dt * 9.5f / wide;
        wide = 42 + 14 * Wave(3, w.Now * 0.03f);
        float lift = 14 * Wave(5, w.Now * 0.025f);
        var mid = centre + w.Breeze * (3 + 3 * Wave(7, w.Now * 0.02f));
        var spot = mid + new Vector3(Mathf.Cos(angle) * wide, lift, -Mathf.Sin(angle) * wide);
        // Slower against the wind, faster with it.
        var wish = Vector3.ClampMagnitude((spot - bird.Place) * 0.9f + new Vector3(-Mathf.Sin(angle), 0, -Mathf.Cos(angle)) * 9.5f, 13) + w.Breeze * 0.25f;
        wish.y = Mathf.Clamp(wish.y, -1.5f, 1.2f);
        bird.Fly(wish, 1.3f, dt);
        if ((flapFor -= dt) < -9 - 8 * bird.Seed / 100) flapFor = Random.Range(0.9f, 1.8f);
        effort = Mathf.MoveTowards(effort, flapFor > 0 ? 0.75f : 0, dt * 2);
        bird.Beat = effort;
        bird.Pitch = 3;
        bird.Extra[tail] = Quaternion.Euler(-3, 0, bird.Bank * -0.35f + 10 * Wave(11, w.Now * 0.8f));
        bird.Extra[head] = Quaternion.Euler(12 + 8 * Wave(13, w.Now * 0.3f), 28 * Wave(17, w.Now * 0.25f), -bird.Bank * 0.6f);
        bird.Pose(dt);
        if ((call -= dt) < 0) { call = Random.Range(40f, 110f); Wildlife.Say(WildSound.RaptorCall, bird.Place, 0.9f); }
        hourWait += dt;
        if (Flat(bird.Place, w.Feet) < 450 && day || w.InView(bird.Place, 3) && Flat(bird.Place, w.Feet) < 900) return;
        bird.Away(); bird = null;
    }

    Vector3 Cliffs()
    {
        if (w.cliff && Flat(w.cliff.position, w.Feet) < 320) return w.cliff.position + Vector3.up * 55;
        var best = w.Feet + Vector3.forward * 120; float score = -1;
        for (int i = 0; i < 24; i++)
        {
            var p = w.Feet + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * (i % 2 == 0 ? 140 : 230);
            if (!w.Inside(p)) continue;
            float s = w.Slope(p) + Mathf.Clamp(w.GroundAt(p) - w.Feet.y, 0, 80) * 0.01f;
            if (s > score) { score = s; best = p; }
        }
        return new Vector3(best.x, Mathf.Max(w.GroundAt(best), w.Feet.y) + 58, best.z);
    }
}

/// Small brown birds that sit in the trees around the walker, flit about, and leave when he comes close.
public class Songbirds : Creature
{
    public class One { public Bird bird; public Vector3 from, to, mid; public float t = 1, time, wait, yaw, nextYaw, look, lookTo, jerk, flick, call; public bool ground; }
    public readonly List<One> flock = new();
    readonly List<int> near = new();
    float wait;
    int head, neck, tail, legL, legR;

    public override void Tick(float dt)
    {
        bool day = Wildlife.During(4.8f, 20) > 0.5f;
        if (flock.Count < 5 && day && (wait -= dt) < 0)
        {
            wait = 0.7f;
            if (Perch(w.Feet, 12, 38, w.Feet, true) is Vector3 p) Add(p);
        }
        for (int i = flock.Count - 1; i >= 0; i--)
        {
            var o = flock[i];
            float away = Flat(o.bird.Place, w.Feet);
            if (away > 60 || !day) if (!w.InView(o.bird.Place, 0.3f) || away > 90) { o.bird.Away(); flock.RemoveAt(i); continue; }
            if (o.t < 1) Wing(o, dt); else Sit(o, dt, away);
        }
    }

    public One Add(Vector3 p)
    {
        var o = new One { bird = new Bird(w, w.songbird, Random.Range(0.92f, 1.04f), true) { Place = p, Rate = 15 }, to = p, wait = Random.Range(2f, 12f), yaw = Random.value * 360, call = Random.Range(1f, 12f) };
        o.nextYaw = o.yaw;
        var r = o.bird.Body; head = r["head"]; neck = r["neck"]; tail = r["tail"]; legL = r["legL"]; legR = r["legR"];
        flock.Add(o);
        return o;
    }

    void Sit(One o, float dt, float away)
    {
        var b = o.bird;
        if (away < 5 + w.pace * 1.1f) { Go(o, true); return; }
        if ((o.wait -= dt) < 0) { Go(o, false); return; }
        // Quick looks and small shuffles, then stillness.
        if ((o.jerk -= dt) < 0) { o.jerk = Random.Range(0.25f, 1.7f); o.lookTo = Random.Range(-75f, 75f); if (Random.value < 0.15f) o.nextYaw += Random.Range(-80f, 80f); if (Random.value < 0.3f) o.flick = 1; }
        o.look = Mathf.Lerp(o.look, o.lookTo, Ease(26, dt));
        o.yaw = Mathf.LerpAngle(o.yaw, o.nextYaw, Ease(16, dt));
        o.flick = Mathf.MoveTowards(o.flick, 0, dt * 5);
        if ((o.call -= dt) < 0) { o.call = Random.Range(3f, 16f); Wildlife.Say(WildSound.SongbirdCall, b.Place, 0.7f); }
        b.Open = 0; b.Beat = 0;
        b.Extra[neck] = Quaternion.Euler(0, o.look * 0.4f, 0);
        b.Extra[head] = Quaternion.Euler(6 * Mathf.Sin(o.lookTo), o.look * 0.6f, o.look * 0.1f);
        b.Extra[tail] = Quaternion.Euler(16 * Mathf.Sin(o.flick * Mathf.PI), 0, 0);
        b.Extra[legL] = b.Extra[legR] = Quaternion.identity;
        float hop = Mathf.Abs(Mathf.DeltaAngle(o.yaw, o.nextYaw)) > 4 ? 0.012f : 0;
        b.Place = o.to + Vector3.up * hop;
        b.Pose(dt, Quaternion.Euler(0, o.yaw, 0));
    }

    public void Go(One o, bool scared)
    {
        o.wait = Random.Range(4f, 18f);
        var p = scared ? Perch(o.bird.Place, 14, 34, w.Feet, false, 14) : Perch(o.bird.Place, 3, 16, w.Feet, false);
        if (p == null && !scared) return;
        o.from = o.bird.Place;
        o.to = p ?? o.from + Level(o.from - w.Feet).normalized * 40 + Vector3.up * 12;
        float far = Vector3.Distance(o.from, o.to);
        o.mid = (o.from + o.to) / 2 + Vector3.up * (0.6f + far * (scared ? 0.16f : 0.08f)) + Random.insideUnitSphere * far * 0.12f;
        o.t = 0; o.time = far / (scared ? 9.5f : 6.5f) + 0.25f;
        Wildlife.Say(WildSound.SongbirdWings, o.from, scared ? 1 : 0.4f);
        if (scared) Wildlife.Say(WildSound.SongbirdCall, o.from, 1);
    }

    void Wing(One o, float dt)
    {
        var b = o.bird;
        o.t = Mathf.Min(1, o.t + dt / o.time);
        // Off fast, slowing to land.
        float s = Mathf.Lerp(o.t, 1 - (1 - o.t) * (1 - o.t), 0.5f), far = Vector3.Distance(o.from, o.to);
        var at = Vector3.Lerp(Vector3.Lerp(o.from, o.mid, s), Vector3.Lerp(o.mid, o.to, s), s);
        // Bursts of beats with the wings shut in between make the flight bound.
        float burst = far > 7 ? Mathf.Sin(o.t * o.time * 7.5f + o.bird.Seed) : 1, mid = Mathf.Clamp01(Mathf.Min(o.t * o.time * 4, (1 - o.t) * o.time * 3));
        at.y += 0.12f * mid * -Mathf.Cos(o.t * o.time * 7.5f + o.bird.Seed) * (far > 7 ? 1 : 0);
        var going = (at - b.Place) / Mathf.Max(dt, 1e-4f);
        b.Fly(going, 14, dt);
        b.Place = at;
        b.Open = Mathf.MoveTowards(b.Open, burst > -0.45f || mid < 0.9f ? 1 : 0.0f, dt * 14);
        b.Beat = 1; b.Rate = Mathf.Lerp(20, 15, mid);
        // The scan sits upright; in flight the body lies along the path, and it rears up to land.
        float flat = Mathf.Lerp(-8, -42, mid);
        b.Extra.Clear();
        b.Extra[head] = Quaternion.Euler(-flat * 0.5f, 0, 0);
        b.Extra[neck] = Quaternion.Euler(-flat * 0.3f, 0, 0);
        b.Extra[tail] = Quaternion.Euler(-12 * (1 - mid), 0, 0);
        b.Extra[legL] = b.Extra[legR] = Quaternion.Euler(95 * mid, 0, 0);
        var dir = Level(b.Going).sqrMagnitude > 0.01f ? b.Going : Vector3.forward;
        dir.y *= 0.6f;
        b.Pitch = flat;
        b.Pose(dt, Quaternion.LookRotation(dir) * Quaternion.Euler(-flat, 0, b.Bank));
        if (o.t < 1) return;
        o.yaw = o.nextYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; b.Bank = 0; b.Place = o.to;
        Wildlife.Say(WildSound.SongbirdWings, o.to, 0.2f);
    }

    Vector3? Perch(Vector3 around, float from, float to, Vector3 shy, bool hidden, float clear = 7)
    {
        // Every other time in the open, on a cairn by the path.
        for (int k = Random.value < 0.5f ? 0 : 8; k < 8 && w.posts.Length > 0; k++)
        {
            var p = w.posts[Random.Range(0, w.posts.Length)];
            if (Flat(p, around) >= from && Flat(p, around) <= to && Flat(p, shy) >= clear && !(hidden && w.InView(p, 0.3f)) && !flock.Exists(o => (o.to - p).sqrMagnitude < 1)) return p;
        }
        w.Woods.Near(around, to, near);
        for (int k = 0; k < 14 && near.Count > 0; k++)
        {
            int i = near[Random.Range(0, near.Count)];
            var spots = w.perches[w.Woods[i].prototypeIndex].at;
            if (spots.Length == 0) continue;
            var p = w.Woods.Spot(i, spots[Random.Range(0, spots.Length)]);
            if (Flat(p, around) < from || Flat(p, shy) < clear || p.y < 0.3f || p.y - w.Feet.y > 11) continue;
            if (hidden && w.InView(p, 0.3f)) continue;
            return p;
        }
        return null;
    }
}

/// A pair of divers on open water: they swim, dive, and run along the surface to get away.
public class Loons : Creature
{
    public enum Mode { Swim, Dive, Run, Air }
    public class One { public Bird bird; public Mode mode; public float yaw, yawTo, speed, depth, left, dive, rise, splash, ring, sway, dip, preen; public Vector3 exit; }
    public readonly List<One> pair = new();
    float wait = 1, call = 8;
    int head, neck, tail;

    public override void Tick(float dt)
    {
        if (pair.Count == 0)
        {
            if ((wait -= dt) > 0) return;
            wait = 4;
            // They fish where the fish feed today, which shows it from afar; too far or too near, anywhere out of sight.
            var g = Grounds.Where(Grounds.Now);
            var there = new Vector3(g.x, w.GroundAt(new Vector3(g.x, 0, g.y)), g.y);
            if (Wildlife.During(4.5f, 21) > 0 && Flat(there, w.Feet) is > 95 and < 420 && there.y < -1.2f) { Settle(there); wait = 120; }
            else if (Wildlife.During(4.5f, 21) > 0 && w.Hidden(38, 95, p => p.y < -3.5f && p.y > -30) is Vector3 p) { Settle(p); wait = 120; }
            return;
        }
        if ((call -= dt) < 0) { call = Random.Range(14f, 50f); if (pair[0].mode == Mode.Swim) Wildlife.Say(WildSound.LoonCall, pair[0].bird.Place, 1); }
        for (int i = pair.Count - 1; i >= 0; i--)
        {
            var o = pair[i];
            if (o.mode is Mode.Swim or Mode.Dive) Float(o, pair[(i + 1) % pair.Count], dt); else Leave(o, dt);
            float away = Flat(o.bird.Place, w.Feet);
            if (away < 170 || away < 600 && w.InView(o.bird.Place, 2)) continue;
            o.bird.Away(); pair.RemoveAt(i);
        }
    }

    public void Settle(Vector3 p)
    {
        for (int i = 0; i < 2; i++)
        {
            var b = new Bird(w, w.loon, i == 0 ? 1 : 0.93f, true) { Place = new Vector3(p.x + i * 2.4f, 0, p.z + i * 1.5f), Open = 0, Beat = 0 };
            head = b.Body["head"]; neck = b.Body["neck"]; tail = b.Body["tail"];
            float yaw = Random.value * 360;
            pair.Add(new One { bird = b, yaw = yaw, yawTo = yaw, dive = Random.Range(12f, 40f), left = 3 });
        }
    }

    public override void Startle(Vector3 where, float reach) { foreach (var o in pair) if (o.mode == Mode.Swim && Flat(o.bird.Place, where) < reach * 2.5f) Start(o); }

    void Start(One o)
    {
        // Into the wind, unless that is where the danger or the shore is.
        o.mode = Mode.Run; o.left = 0;
        float best = float.MinValue;
        for (int a = 0; a < 360; a += 20)
        {
            var d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            float open = 0;
            for (int m = 15; m <= 90; m += 15) if (w.GroundAt(o.bird.Place + d * m) < -0.8f) open += 1; else break;
            float s = open * 1.2f + Vector3.Dot(d, Level(o.bird.Place - w.Feet).normalized) * 2.5f - Vector3.Dot(d, w.Breeze.normalized) - Mathf.Abs(Mathf.DeltaAngle(o.yaw, a)) * 0.006f;
            if (s > best) { best = s; o.yawTo = a; }
        }
        Wildlife.Say(WildSound.LoonCall, o.bird.Place, 1);
    }

    void Float(One o, One mate, float dt)
    {
        var b = o.bird;
        float away = Flat(b.Place, w.Feet);
        if (o.mode == Mode.Swim && away < 13 + w.pace * 2) { Start(o); foreach (var m in pair) if (m.mode == Mode.Swim) Start(m); return; }
        bool shy = away < 30;
        if ((o.left -= dt) < 0)
        {
            o.left = Random.Range(3f, 9f);
            o.yawTo = o.yaw + Random.Range(-60f, 60f);
            var to = mate.bird.Place - b.Place;
            if (mate != o && Flat(to, Vector3.zero) > 7) o.yawTo = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + Random.Range(-20f, 20f);
            if (Random.value < 0.3f) o.preen = 1;
        }
        var ahead = b.Place + Quaternion.Euler(0, o.yaw, 0) * Vector3.forward * 9;
        if (w.GroundAt(ahead) > -2.2f || shy) { var to = shy ? b.Place - w.Feet : -b.Place; o.yawTo = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
        o.yaw = Mathf.MoveTowardsAngle(o.yaw, o.yawTo, 32 * dt);
        o.speed = Mathf.MoveTowards(o.speed, o.mode == Mode.Dive ? 1.3f : shy ? 0.95f : 0.32f + 0.22f * Wave(b.Seed, w.Now * 0.2f), 0.5f * dt);

        if ((o.dive -= dt) < 0)
        {
            if (o.mode == Mode.Swim) { o.mode = Mode.Dive; o.dive = Random.Range(9f, 22f); Splash(b.Place, 0.35f); }
            else if (o.depth > -0.02f) { o.mode = Mode.Swim; o.dive = Random.Range(18f, 60f); Splash(b.Place, 0.3f); }
        }
        // Under: a nod, the back arches over and it slides down; up: it pops out level.
        bool under = o.mode == Mode.Dive && o.dive > 1.2f;
        o.dip = Mathf.MoveTowards(o.dip, under && o.depth > -0.9f ? 1 : 0, dt * (under ? 1.5f : 2.2f));
        o.depth = Mathf.MoveTowards(o.depth, under ? -1.6f : 0, dt * (under ? Mathf.Max(0, o.dip - 0.35f) * 1.9f : 1.5f));
        b.Place += Quaternion.Euler(0, o.yaw, 0) * Vector3.forward * o.speed * dt;
        float surface = w.WaterAt(b.Place);
        b.Place.y = surface + o.depth;
        o.sway += dt;
        if (o.depth > -0.1f && (o.ring -= dt) < 0) { o.ring = 0.55f / Mathf.Max(o.speed, 0.3f); w.Get<Rings>().Drop(b.Place + Quaternion.Euler(0, o.yaw, 0) * Vector3.forward * 0.2f, 1.3f, 0.35f); }

        o.preen = Mathf.MoveTowards(o.preen, 0, dt * 0.3f);
        float look = 40 * Wave(b.Seed + 3, w.Now * 0.25f), peer = Mathf.Sin(o.preen * Mathf.PI), paddle = Mathf.Sin(o.sway * 5) * 1.2f;
        b.Open = 0; b.Beat = 0;
        b.Extra[neck] = Quaternion.Euler(shy ? -6 : 22 * peer + 30 * o.dip, look * 0.5f, 0);
        b.Extra[head] = Quaternion.Euler(shy ? 6 : 12 * peer + 20 * o.dip, look * 0.5f, 0);
        b.Extra[tail] = Quaternion.identity;
        float rock = Wave(b.Seed + 5, w.Now * 0.7f) * 3;
        b.Pose(dt, Quaternion.Euler(o.dip * 58 + rock + paddle * 0.4f, o.yaw, Wave(b.Seed + 6, w.Now * 0.6f) * 4));
    }

    void Splash(Vector3 p, float loud) { w.Get<Rings>().Drop(p, 2.2f, 1); Wildlife.Say(WildSound.Splash, p, loud); }

    void Leave(One o, float dt)
    {
        var b = o.bird;
        o.left += dt;
        o.yaw = Mathf.MoveTowardsAngle(o.yaw, o.yawTo, (o.mode == Mode.Run ? 70 : 14) * dt);
        o.speed = Mathf.MoveTowards(o.speed, o.mode == Mode.Run ? 9.5f : 17, (o.mode == Mode.Run ? 3.4f : 2) * dt);
        var d = Quaternion.Euler(0, o.yaw, 0) * Vector3.forward;
        b.Open = Mathf.MoveTowards(b.Open, 1, dt * 3.5f);
        b.Beat = 1; b.Rate = Mathf.Lerp(6.5f, 5, Mathf.InverseLerp(8, 16, o.speed));
        if (o.mode == Mode.Run)
        {
            b.Place += d * o.speed * dt;
            // The feet slap the water faster and faster while the wings take the weight.
            b.Place.y = w.WaterAt(b.Place) + Mathf.Lerp(0, 0.16f, o.speed / 8) + 0.03f * Mathf.Abs(Mathf.Sin(o.left * 14));
            if ((o.splash -= dt * o.speed) < 0) { o.splash = 0.8f; w.Get<Rings>().Drop(b.Place - d * 0.25f, 1.2f, 1); w.Get<Rings>().Spray(b.Place - d * 0.2f, 5); Wildlife.Say(WildSound.Splash, b.Place, 0.4f); }
            b.Going = d * o.speed;
            if (o.speed > 9) { o.mode = Mode.Air; o.rise = 0.2f; }
        }
        else
        {
            // Up in a wide turn over the lake until it clears the trees.
            o.rise = Mathf.MoveTowards(o.rise, 3.2f, dt * 1.1f);
            if (o.left > 9) o.yawTo += dt * 9;
            float floor = Mathf.Max(0, w.GroundAt(b.Place + d * 30)) + 25;
            b.Fly(d * o.speed + Vector3.up * (b.Place.y < floor || o.left < 12 ? o.rise : 0.2f), 2.5f, dt);
        }
        if (b.Struck) Wildlife.Say(WildSound.LoonWings, b.Place, 0.5f);
        float stretch = Mathf.InverseLerp(0.5f, 2, o.left);
        b.Extra[neck] = Quaternion.Euler(40 * stretch, 0, 0); b.Extra[head] = Quaternion.Euler(-44 * stretch, 0, 0); b.Extra[tail] = Quaternion.identity;
        b.Pose(dt, o.mode == Mode.Run ? Quaternion.Euler(-14 * Mathf.Clamp01(o.left), o.yaw, 0) : Quaternion.LookRotation(b.Going) * Quaternion.Euler(-3, 0, b.Bank));
    }
}
