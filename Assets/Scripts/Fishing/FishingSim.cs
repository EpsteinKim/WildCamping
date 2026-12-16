using System;
using UnityEngine;

public enum FishState { None, Approaching, Nibbling, Taking, Hooked, Landed, Leaving }

public enum FishingEvent
{
    Splash, Nibble, Take, Hooked, Landed,
    Spooked,    // struck before the take, or the bait left the water
    SpatHook,   // the hook-set window passed without a strike
    ThrewHook,  // slack line during the fight
    LineBroke
}

/// Fishing without art or input. Make one per rig (again after a broken line or a landed fish), then Tick it every frame.
/// Units are metres, seconds, kilograms and newtons.
public class FishingSim
{
    public const float Leader = 0.8f, FloatHeight = 0.12f;
    internal const float TopSpeed = 50;

    const float Step = 1 / 240f, Gravity = 9.81f;
    const float FloatMass = 0.012f, FloatLift = 0.0196f; // with sinker; kg of water displaced when fully under, so it rides 61% deep
    const float CastSlack = 1.03f, FishSpeed = 2.5f, LandingReach = 3, SlackLimit = 2.5f, TugTime = 0.3f;

    struct Body
    {
        public Vector3 At, Before, Velocity;
        public void Move(float h) { Before = At; At += (Velocity = Vector3.ClampMagnitude(Velocity, TopSpeed)) * h; }
        public void Put(Vector3 to, float h) { At = to; Velocity = Vector3.ClampMagnitude((At - Before) / h, TopSpeed); }
    }

    public event Action<FishingEvent> Happened;

    /// Rod tip first, float last. After a break the last point hangs free.
    public readonly Vector3[] Line;
    public Vector3 FloatPosition { get; private set; } // its middle
    public Vector3 HookPosition { get; private set; }
    public Vector3 FishPosition { get; private set; }
    public FishState Fish { get; private set; }
    public float Stamina { get; private set; }
    public float Tension => line.Tension;
    public float LineLength => line.Length; // unstretched, rod tip to float
    public bool LineBroken => line.Broken;
    /// Depth of the ground under the fish, for one that digs towards it.
    public float Bottom { get; set; } = 3;
    /// How the water moves at the float, in m/s.
    public Vector3 Current { get; set; }
    public float Drag { get => line.Drag; set => line.Drag = Mathf.Max(0, value); } // above BreakingLoad the line can break
    public float BreakingLoad { get => line.BreakingLoad; set => line.BreakingLoad = Mathf.Max(0, value); }

    /// A spoon instead of float and hook: it sinks, comes up when it is reeled, and lies on the Floor.
    public readonly bool Lure;
    /// Height of the ground under the lure.
    public float Floor { get; set; } = float.NegativeInfinity;
    /// The lure hangs in something and does not move.
    public bool Stuck { get; set; }
    /// Line runs off freely behind a sinking lure until the reel is turned.
    public bool Open { get; set; }
    /// A fish in a stream cannot go below the Bottom.
    public bool Shallow { get; set; }

    readonly float weight = FloatMass, lift = FloatLift, hold = 0.07f;
    readonly FishingLine line;
    readonly System.Random random;
    Body bob, hook, fish;
    Vector3 tip, heading, wanted;
    float water, mass, strength, depth, timer, tug, slackTime, leaderStrain;
    int nibblesLeft;
    bool casting, running, digs;
    double ahead; // the simulation runs up to one step past the frame, and the frame is blended back from it

    public FishingSim(Vector3 rodTip, float waterHeight, int seed = 0, bool lure = false)
    {
        Lure = lure;
        if (lure) (weight, lift, hold) = (0.014f, 0.005f, 0.16f); // sinks at about half a metre a second
        random = new System.Random(seed);
        tip = rodTip;
        water = waterHeight;
        bob.At = bob.Before = tip + Vector3.down * FishingLine.Shortest;
        hook.At = hook.Before = bob.At + Vector3.down * Leader;
        line = new FishingLine(tip, bob.At);
        Line = new Vector3[line.Points.Length];
        Show(1);
    }

    /// Throws the float. Only works with the float reeled in and nothing on the hook.
    public bool Cast(Vector3 velocity)
    {
        if (line.Broken || casting || Biting || line.Length > FishingLine.Shortest * 2 || !Finite(velocity)) return false;
        bob.Velocity = hook.Velocity = velocity;
        casting = true;
        return true;
    }

    /// Sends a fish to the bait. `fishStrength` is its hardest pull in newtons, about 10 per kilogram.
    /// One that `digger` is slow and heavy: no plucking, the float goes down steadily, and it keeps to the bottom for a long time.
    public bool SendFish(Vector3 from, float weight, float fishStrength, bool digger = false)
    {
        if (Fish != FishState.None || line.Broken || casting || hook.At.y > water || !Finite(from)) return false;
        mass = Mathf.Max(0.05f, weight);
        strength = Mathf.Max(0.1f, fishStrength);
        Stamina = 1;
        digs = digger;
        from.y = Mathf.Min(from.y, water - 0.1f);
        fish = new Body { At = from, Before = from };
        FishPosition = from;
        Fish = FishState.Approaching;
        return true;
    }

    /// Puts a fish straight on the line: one that took a fly or a lure. The line runs tight from the tip to its mouth.
    public bool Hook(Vector3 at, float kilograms, float fishStrength, bool digger = false)
    {
        if (Fish != FishState.None || line.Broken || !Finite(at)) return false;
        (mass, strength, Stamina, digs) = (Mathf.Max(0.05f, kilograms), Mathf.Max(0.1f, fishStrength), 1, digger);
        fish = new Body { At = at, Before = at };
        FishPosition = at;
        var way = tip - at;
        float far = Mathf.Max(way.magnitude, 1e-3f);
        bob = new Body { At = at + way * Mathf.Min(1, Leader / far) };
        bob.Before = bob.At;
        hook = new Body { At = at, Before = at };
        line.Length = Mathf.Clamp(far - Leader, FishingLine.Shortest, FishingLine.Spool);
        line.Lay(tip, bob.At);
        casting = running = Stuck = Open = false;
        timer = slackTime = leaderStrain = 0;
        depth = water - at.y + 0.5f;
        heading = wanted = Away(60);
        Fish = FishState.Hooked;
        Happened?.Invoke(FishingEvent.Hooked);
        return true;
    }

    /// Holds the bait at a place: in a mouth, or where the fly lies that another line carries.
    public void Carry(Vector3 to, Vector3 rodTip, float waterHeight)
    {
        if (!Finite(to) || !Finite(rodTip) || Biting) return;
        bob = new Body { At = to, Before = to };
        FloatPosition = HookPosition = to;
        Line[0] = tip = rodTip;
        water = waterHeight;
    }

    /// A fish that came to the bank goes back to where it was and turns along `way`.
    public void Bank(Vector3 to, Vector3 way)
    {
        fish.At = fish.Before = to;
        fish.Velocity = Vector3.Project(fish.Velocity, way) * 0.8f;
        heading = wanted = way;
    }

    public void Strike()
    {
        if (Fish == FishState.Approaching || Fish == FishState.Nibbling) Leave(FishingEvent.Spooked);
        else if (Fish == FishState.Taking)
        {
            Fish = FishState.Hooked;
            running = false;
            timer = slackTime = 0;
            Happened?.Invoke(FishingEvent.Hooked);
        }
    }

    /// `reel` is line speed in m/s: positive winds in, negative pays out.
    public void Tick(float dt, Vector3 rodTip, float waterHeight, float reel)
    {
        if (!(dt > 0)) return;
        dt = Mathf.Min(dt, 0.25f); // after a hitch, slow down instead of catching up
        if (!Finite(rodTip)) rodTip = tip;
        if (!Finite(Vector3.up * waterHeight)) waterHeight = water;
        if (!Finite(Vector3.up * reel)) reel = 0;

        Vector3 fromTip = tip;
        float fromWater = water;
        while (ahead < dt - 1e-6)
        {
            ahead += Step;
            float t = Mathf.Clamp01((float)(ahead / dt));
            tip = Vector3.Lerp(fromTip, rodTip, t);
            water = Mathf.Lerp(fromWater, waterHeight, t);
            Advance(Step, reel);
        }
        ahead -= dt;
        tip = rodTip;
        water = waterHeight;
        Show(1 - (float)(ahead / Step));
    }

    bool Biting => Fish == FishState.Taking || Fish == FishState.Hooked || Fish == FishState.Landed;

    void Advance(float h, float reel)
    {
        bool wasBroken = line.Broken;
        if (reel != 0) casting = false;
        line.Length = Mathf.Clamp(line.Length - reel * h, FishingLine.Shortest, FishingLine.Spool);

        if (Fish != FishState.None) Think(h);
        bool biting = Biting;

        float under = Mathf.Clamp01((water - bob.At.y) / FloatHeight + 0.5f);
        bob.Velocity.y += (lift * under / weight - 1) * Gravity * h;
        if (Lure) bob.Velocity.y += Mathf.Min(1.1f, (new Vector2(bob.Velocity.x, bob.Velocity.z) / 0.8f).sqrMagnitude) * (1 - lift / weight) * Gravity * under * h; // a spoon planes on the water it is drawn through
        var carried = Current * under; // the water holds it back, or takes it along
        bob.Velocity -= carried;
        Resist(ref bob.Velocity, weight, hold * under, Mathf.Lerp(1.5e-4f, 0.07f, under), h);
        bob.Velocity += carried;
        if (!biting && !casting) line.Pull(tip, bob.At, ref bob.Velocity, weight, 0, h);
        if (Stuck) bob.Velocity = Vector3.zero;
        bob.Move(h);
        if (Lure && bob.At.y < Floor && !biting)
        {
            bob.At.y = Mathf.Min(Floor, bob.At.y + 2 * h);
            bob.Velocity = new Vector3(bob.Velocity.x * 0.96f, 0, bob.Velocity.z * 0.96f);
        }
        if (reel > 0) Open = false;
        if (Open && !casting && !biting) line.Length = Mathf.Clamp(Vector3.Distance(tip, bob.At) * 1.01f, line.Length, FishingLine.Spool);

        if (Fish != FishState.None)
        {
            if (biting) line.Pull(tip, fish.At, ref fish.Velocity, mass, Leader, h);
            fish.Move(h);
            if (Shallow) fish.At.y = Mathf.Max(fish.At.y, water - Bottom + 0.05f);
        }

        if (casting)
        {
            float distance = Vector3.Distance(tip, bob.At);
            line.Length = Mathf.Clamp(distance * CastSlack, line.Length, FishingLine.Spool);
            if (line.Length >= FishingLine.Spool) casting = false;
            if (under > 0) { casting = false; Happened?.Invoke(FishingEvent.Splash); }
        }
        line.Load(Vector3.Distance(tip, biting ? fish.At : bob.At), biting ? Leader : 0);
        if (line.Broken && !wasBroken)
        {
            if (Biting) Leave(FishingEvent.LineBroke);
            else Happened?.Invoke(FishingEvent.LineBroke);
            biting = false;
        }

        MoveHook(h, biting);
        line.Settle(tip, bob.At, water, h);
    }

    /// The hook hangs from the float, unless a mouth has it: then the float has to follow the mouth.
    void MoveHook(float h, bool biting)
    {
        bool tugging = Fish == FishState.Nibbling && tug > 0;
        // Let go under load, the leader shrinks back over a moment instead of yanking the hook in one step.
        leaderStrain = biting ? line.Strain : Mathf.Max(line.Strain, leaderStrain - h);
        float leader = Leader * (1 + leaderStrain), reach = line.Broken ? float.MaxValue : line.Length * (1 + line.Strain);
        if (biting)
        {
            hook.Before = hook.At;
            hook.Put(fish.At, h);
        }
        else if (tugging)
        {
            hook.Before = hook.At;
            float speed = -Mathf.Sin(timer / TugTime * 2 * Mathf.PI) * tug * Mathf.PI / TugTime;
            var to = hook.At + Vector3.down * (speed * h);
            hook.Put(line.Broken ? to : Within(to, tip, reach + leader), h);
        }
        else
        {
            bool wet = hook.At.y < water;
            hook.Velocity.y -= (wet ? 0.5f : 1) * Gravity * h;
            var carried = wet ? Current : Vector3.zero;
            hook.Velocity = carried + (hook.Velocity - carried) / (1 + (wet ? 6 : 0.5f) * h);
            hook.Move(h);
            hook.Put(Within(hook.At, bob.At, leader), h);
            return;
        }
        var held = line.Broken ? Within(bob.At, hook.At, leader) : OnLine(bob.At, tip, reach, hook.At, leader);
        if (held != bob.At) bob.Put(held, h);
    }

    void Think(float h)
    {
        timer -= h;
        float wet = Mathf.Clamp01((water - fish.At.y) / 0.1f + 0.5f), effort = 0;
        switch (Fish)
        {
            case FishState.Approaching:
            case FishState.Nibbling:
                if (hook.At.y > water) { Leave(FishingEvent.Spooked); break; }
                var gap = hook.At - fish.At;
                if (Fish == FishState.Approaching)
                {
                    var want = Vector3.ClampMagnitude(gap * 1.5f, 0.6f);
                    fish.Velocity = Vector3.Lerp(fish.Velocity, want, 3 * h);
                    if (gap.magnitude > 0.02f) return;
                    Fish = FishState.Nibbling;
                    nibblesLeft = digs ? 0 : random.Next(2, 6);
                    timer = digs ? Range(1, 2.5f) : Range(0.3f, 1);
                    tug = 0;
                    return;
                }
                fish.Velocity = Vector3.ClampMagnitude(gap / h, 0.6f);
                if (timer > 0) return;
                if (tug > 0) { tug = 0; timer = Range(0.4f, 1.6f); }
                else if (nibblesLeft-- > 0) { tug = Range(0.012f, 0.025f); timer = TugTime; Happened?.Invoke(FishingEvent.Nibble); }
                else
                {
                    Fish = FishState.Taking;
                    timer = digs ? Range(3, 4.5f) : Range(0.9f, 1.5f);
                    depth = water - fish.At.y + 0.8f;
                    heading = Away(60);
                    Happened?.Invoke(FishingEvent.Take);
                }
                return;

            case FishState.Taking:
                effort = digs ? 0.025f : 0.2f;
                if (timer <= 0) Leave(FishingEvent.SpatHook);
                break;

            case FishState.Hooked:
                if (timer <= 0)
                {
                    running = !running;
                    timer = running ? digs ? Range(3, 7) : Range(1.5f, 4) : Range(1, 2.5f);
                    if (running) wanted = Away(70);
                }
                heading = Vector3.RotateTowards(heading, wanted, 3 * h, 0);
                effort = digs ? (running ? 0.8f : 0.5f) * (0.1f + 0.9f * Stamina) : (running ? 1 : 0.25f) * (0.1f + 0.9f * Stamina);
                bool slack = line.Tension < 0.2f;
                // Rest only helps on a slack line: keeping it tight is what tires the fish.
                Stamina = Mathf.Clamp01(Stamina + h * (slack ? 0.02f : -((running ? 0.2f : 0.05f) + line.Tension / strength) / (digs ? 22 : 15)));
                slackTime = slack ? slackTime + h : 0;
                if (slackTime > SlackLimit && Stamina > 0.1f) Leave(FishingEvent.ThrewHook);
                else if (Stamina <= 0.1f && Near(tip, fish.At))
                {
                    Fish = FishState.Landed;
                    Happened?.Invoke(FishingEvent.Landed);
                }
                break;

            case FishState.Leaving:
                effort = 0.4f;
                if (timer <= 0) Fish = FishState.None;
                break;
        }

        if (digs && Fish == FishState.Hooked) depth = Mathf.Max(0.3f, Bottom - 0.25f);
        float rise = Mathf.Clamp((water - depth - fish.At.y) * 2 - fish.Velocity.y, -1, 1);
        var thrust = Vector3.ClampMagnitude(heading * (digs ? 0.6f : 1) + Vector3.up * rise, 1) * (effort * strength * wet);
        fish.Velocity += (thrust / mass + Vector3.down * (Gravity * (1 - wet))) * h;
        Resist(ref fish.Velocity, mass, 0.2f * mass * wet, strength / (FishSpeed * FishSpeed * (digs ? 0.5f : 1)) * wet, h);
    }

    /// A tired fish at the feet can be lifted out, however high the rod is held.
    static bool Near(Vector3 tip, Vector3 fish)
    {
        var gap = tip - fish;
        return new Vector2(gap.x, gap.z).magnitude < LandingReach && gap.y < LandingReach * 2;
    }

    void Leave(FishingEvent why)
    {
        Fish = FishState.Leaving;
        timer = 4;
        depth = water - fish.At.y + 1;
        heading = Away(60);
        Happened?.Invoke(why);
    }

    /// A level direction away from the angler, off by up to `spread` degrees.
    Vector3 Away(float spread)
    {
        var away = fish.At - tip;
        away.y = 0;
        away = away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.forward;
        return Quaternion.Euler(0, Range(-spread, spread), 0) * away;
    }

    /// `alpha` blends from the previous step to the last one.
    void Show(float alpha)
    {
        for (int i = 0; i < Line.Length; i++) Line[i] = Vector3.Lerp(line.Before[i], line.Points[i], alpha);
        Line[0] = tip;
        FloatPosition = Vector3.Lerp(bob.Before, bob.At, alpha);
        HookPosition = Vector3.Lerp(hook.Before, hook.At, alpha);
        FishPosition = Vector3.Lerp(fish.Before, fish.At, alpha);
    }

    float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();

    static bool Finite(Vector3 v) => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

    /// Linear and quadratic drag, divided instead of subtracted so it can never reverse the motion.
    static void Resist(ref Vector3 velocity, float mass, float linear, float quadratic, float h) =>
        velocity /= 1 + (linear + quadratic * velocity.magnitude) * h / mass;

    static Vector3 Within(Vector3 p, Vector3 centre, float radius) => centre + Vector3.ClampMagnitude(p - centre, radius);

    /// Where the float can be with line on both sides. The last centimetres of slack would whip it sideways at unlimited
    /// speed, so it is drawn to the straight line a little ahead of that.
    static Vector3 OnLine(Vector3 p, Vector3 a, float ra, Vector3 b, float rb)
    {
        p = WithinBoth(p, a, ra, b, rb);
        float sideways = 4 * Mathf.Max(0, ra + rb - Vector3.Distance(a, b));
        return sideways > rb ? p : Within(p, a + Vector3.Project(p - a, b - a), sideways);
    }

    /// The point nearest to p that is within both spheres.
    static Vector3 WithinBoth(Vector3 p, Vector3 a, float ra, Vector3 b, float rb)
    {
        var q = Within(p, a, ra);
        if (Vector3.Distance(q, b) <= rb) return q;
        q = Within(p, b, rb);
        if (Vector3.Distance(q, a) <= ra) return q;
        float d = Mathf.Max(Vector3.Distance(a, b), 1e-5f), along = (d * d + ra * ra - rb * rb) / (2 * d);
        var axis = (b - a) / d;
        return a + axis * along + Vector3.ProjectOnPlane(p - a, axis).normalized * Mathf.Sqrt(Mathf.Max(0, ra * ra - along * along));
    }
}
