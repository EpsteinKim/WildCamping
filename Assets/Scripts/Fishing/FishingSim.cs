using System;
using UnityEngine;

public enum FishState { None, Approaching, Nibbling, Taking, Hooked, Landed, Leaving }

public enum FishingEvent
{
    Splash, Nibble, Take, Hooked, Landed,
    Spooked,    // struck before the take, or the bait left the water
    SpatHook,   // the hook-set window passed without a strike
    ThrewHook,  // slack line during the fight
    LineBroke,
    Leapt,      // broke the surface in the fight
    FellBack,
    Snagged     // let lie wedged among stones, it is lost there
}

/// How one kind bites and fights. The values here are the trout's. Pairs of numbers are the least and the most; times are seconds.
public sealed class Nature
{
    public Vector2 look = new(0.3f, 1), pause = new(0.4f, 1.6f); // before the first pluck or the take, and between plucks
    public int fewest = 2, most = 5;                             // plucks
    public Vector2 pluck = new(0.012f, 0.025f);                  // metres
    public Vector2 keeps = new(0.9f, 1.5f);                      // how long it has the bait in its mouth
    public float takes = 0.2f;                                   // share of its strength it swims off with, which is how fast the float goes
    public bool lifts;                                           // takes the weight up with the bait: the float rises and leans over
    public Vector2 runs = new(1.5f, 4), rests = new(1, 2.5f);
    public float running = 1, resting = 0.25f;                   // shares of its strength
    public float tires = 15, pace = 1, level = 1, veers = 70;    // seconds of hard work it has in it; speed; how flat it pulls; degrees it turns by
    public float leaps, wedges;                                  // chance that a run goes through the surface, and that a rest is spent wedged on the ground
    public bool hugs;                                            // keeps to the ground
    public bool snags;                                           // wedged and left there without a hard pull, it is lost among the stones
    public float wriggle = 1;                                    // how much the body is seen to fight

    /// Mouths the worm a long while, then draws it slowly away along the bed; hooked it bores down and holds there, and goes on writhing in the hand.
    public static readonly Nature Eel = new()
    {
        look = new(2, 4), fewest = 2, most = 5, pluck = new(0.004f, 0.009f), keeps = new(5, 8), takes = 0.015f, runs = new(2, 5), running = 0.7f, resting = 0.6f, tires = 26, pace = 0.35f, level = 0.5f, hugs = true, wriggle = 1.6f,
    };
    public static readonly Nature Plain = new(), Digger = new()
    {
        look = new(1, 2.5f), fewest = 0, most = 0, keeps = new(3, 4.5f), takes = 0.025f, runs = new(3, 7), running = 0.8f, resting = 0.5f, tires = 22, pace = 0.5f, level = 0.6f, hugs = true, wriggle = 0.45f,
    };
}

/// Fishing without art or input. Make one per rig (again after a broken line or a landed fish), then Tick it every frame.
/// Units are metres, seconds, kilograms and newtons.
public class FishingSim
{
    /// The line's pull for its stretch, N for each unit of strain (FishingLine).
    public const float LineStiffness = FishingLine.Stiffness;
    public const float Leader = 0.8f, FloatHeight = 0.12f;
    /// Speed of the shortest throw, m/s: it lands some five metres off.
    public const float Flick = 3.2f;
    /// How fast the rig leaves the tip for a load held so long (s), where it comes down from the bank: a click 4 m out, 0.3 s 5, 0.6 s 7,
    /// 0.9 s 8.5, 1.15 s 10, 1.35 s 15, 1.5 s 22, and the full load at 1.6 s as before (31 m the float, 37 the spoon). About a second from the near
    /// to the far edge of a pool of 4 to 10 m, as one lobs at a brook: the ring of Angler.Lands crossed it in half a second, and from 0.8 s on
    /// it climbed 6 m a tenth (notebook's first five minutes, 2026-12-25). The float rod lets go 2 m further out and higher, so it is given less.
    public static float Pace(float load, bool lure) => Keyed(lure ? LurePace : FloatPace, load);
    // Keys between the old ones at 1.05, 1.25, 1.45 and 1.55 (the speeds there as they were, on the straight between): where the throw's curve is
    // steep, Angler's tables of where the rig comes down needed them (RodCastCurve, 2027-01-02).
    static readonly float[] Loads = { 0f, 0.05f, 0.3f, 0.6f, 0.9f, 1.05f, 1.15f, 1.25f, 1.35f, 1.45f, 1.5f, 1.55f, 1.6f },
        LurePace = { 2.3f, 2.5f, 4f, 5.72f, 7.4f, 7.94f, 8.3f, 9.575f, 10.85f, 12.95f, 14f, 17.95f, 21.9f }, FloatPace = { 0.4f, 0.5f, 2.3f, 5.13f, 7f, 7.378f, 7.63f, 8.995f, 10.36f, 12.4733f, 13.53f, 16.345f, 19.16f }; // m/s; the spoon's lighter line lets it go faster
        // Retuned for the softer, through-bending float and spinning rods (RodBeam.Taper, 2026-12-25), which let go a little later and lower:
        // the same throw then came down up to 4 % short (float, 1.35 s) or 3 % long (0.6 s) of what it did.
    /// A value for a load, between the ones given at the loads of the throw's curve (FishingSim.Loads).
    public static float Keyed(float[] at, float load)
    {
        int k = 1;
        while (k < Loads.Length - 1 && load > Loads[k]) k++;
        return Mathf.Lerp(at[k - 1], at[k], Mathf.InverseLerp(Loads[k - 1], Loads[k], load));
    }
    /// The load at which a value keyed as Keyed's (rising with the load) reaches `want`: its inverse.
    public static float LoadFor(float[] at, float want)
    {
        int k = 1;
        while (k < Loads.Length - 1 && want >= at[k]) k++; // >=: past a flat start (the click's two equal reaches), or it stood at load 0
        return Mathf.Lerp(Loads[k - 1], Loads[k], Mathf.InverseLerp(at[k - 1], at[k], want));
    }
    /// The rig's drag in flight, per metre per second of speed (Resist while casting): for Angler.Lands, which draws where it would come down.
    public const float FlightDrag = 1.5e-4f / FloatMass;
    internal const float TopSpeed = 50;

    const float Step = 1 / 240f, Gravity = 9.81f;
    const float FloatMass = 0.012f, FloatLift = 0.0196f; // with sinker; kg of water displaced when fully under, so it rides 61% deep
    const float CastSlack = 1.03f, FishSpeed = 2.5f, LandingReach = 3, TugTime = 0.3f;
    /// Seconds a hooked fish may have slack line that nobody winds in before the hook falls out.
    public const float SlackLimit = 2.5f;
    /// Seconds wedged among stones without a heavy pull before the line is lost there.
    public const float SnagLimit = 5;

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
    public Vector3 FishVelocity => fish.Velocity;
    public FishState Fish { get; private set; }
    public float Stamina { get; private set; }
    public float Tension => line.Tension;
    public float LineLength => line.Length; // unstretched, rod tip to float
    public bool LineBroken => line.Broken;
    /// Depth of the ground under the fish.
    public float Bottom { get; set; } = 3;
    /// How the water moves at the float, in m/s.
    public Vector3 Current { get; set; }
    /// Where the water is deeper for a fish that runs aground, as a direction; zero where it need not care.
    public Vector3 Open { get; set; }
    /// The middle of a hull that a fish on the line may run under; null where there is none.
    public Vector3? Shelter { get; set; }
    /// Something lies between rod and fish over which it cannot be lifted.
    public bool Barred { get; set; }
    /// The angler sinks a net: from then on the fish is not lifted out at the tip but landed only when it is drawn over the hoop (Net).
    public bool NetOnly { get; set; }
    /// The middle of the net's hoop in the water, in the world; null while it is not in the water.
    public Vector3? Net { get; set; }
    /// How near the middle of the hoop a fish has to come, sideways and above, to be in the net.
    public const float NetReach = 0.3f, NetLead = 0.4f; // m, m/s
    /// From float to hook. Shorter where the water is shallow.
    public float Hang { get; set; } = Leader;
    /// 0 to 1: the rod is carried under the arm or taken back by the hand, the line held against it, so a rig at the tip swings out less
    /// (Angler; standing up from a release it was flung out level from a tip going 2 m/s).
    public float Calm { get; set; }
    /// 0 to 1 while a fish holds up the weight under the float.
    public float Raised { get; private set; }
    public float Drag { get => line.Drag; set => line.Drag = Mathf.Max(0, value); } // above BreakingLoad the line can break
    /// What the line holds now: less the more it is Worn, so that all that warns of breaking (sound, rod, pad) goes by the pull's share of it.
    public float BreakingLoad { get => line.BreakingLoad; set => line.BreakingLoad = whole = Mathf.Max(0, value); }
    /// 0 to 1, where it parts: how far the line has been twisted by winding while a fish runs and takes line off the reel. Letting go of the handle lets it out again.
    public float Worn { get; private set; }
    /// Seconds of winding against a run that cost the line, and seconds with the hand off that make it good.
    public const float Wears = 3.5f, Eases = 1.2f;

    /// A spoon instead of float and hook: it sinks, comes up when it is reeled, and lies on the Floor.
    public readonly bool Lure;
    /// A wooden minnow: it floats, and its lip draws it down as it is reeled.
    public readonly bool Wooden;
    /// A float rod rigged for the bottom: a lead sinker instead of the float, lying on the bed with the bait beside it. Bites are the float's.
    public readonly bool Ledger;
    /// Height of the ground under the lure.
    public float Floor { get; set; } = float.NegativeInfinity;
    /// The lure hangs in something and does not move.
    public bool Stuck { get; set; }
    /// Line runs off freely behind a sinking lure until the reel is turned.
    public bool Spooling { get; set; }

    readonly float weight = FloatMass, lift = FloatLift, hold = 0.07f;
    /// All positions inside are from here. A kilometre from the middle of the map a float is too coarse for steps of 1/240 s: the hook stuck aslant and a fish never quite reached it.
    Vector3 origin;
    readonly FishingLine line;
    readonly System.Random random;
    Body bob, hook, fish;
    Vector3 tip, heading, wanted;
    float water, mass, strength, depth, timer, tug, slackTime, leaderStrain, stuckFor;
    float whole = 20;
    int nibblesLeft;
    bool casting, running, wedged, aloft, reeling;
    float leaping;
    Nature nature = Nature.Plain;
    double ahead; // the simulation runs up to one step past the frame, and the frame is blended back from it

    public FishingSim(Vector3 rodTip, float waterHeight, int seed = 0, bool lure = false, bool wooden = false, bool ledger = false)
    {
        Lure = lure;
        Wooden = lure && wooden;
        Ledger = !lure && ledger;
        if (Ledger) (weight, lift, hold) = (0.025f, 0.003f, 0.2f); // a 25 g lead goes straight down
        else if (Wooden) (weight, lift, hold) = (0.011f, 0.0135f, 0.12f);
        else if (lure) (weight, lift, hold) = (0.014f, 0.005f, 0.16f); // sinks at about half a metre a second
        random = new System.Random(seed);
        origin = new Vector3(Mathf.Round(rodTip.x), 0, Mathf.Round(rodTip.z));
        tip = rodTip - origin;
        water = waterHeight;
        bob.At = bob.Before = tip + Vector3.down * FishingLine.Shortest;
        hook.At = hook.Before = bob.At + Vector3.down * Leader;
        line = new FishingLine(tip, bob.At);
        Line = new Vector3[line.Points.Length];
        Show(1);
    }

    /// Throws the float. Only works with the float reeled in and nothing on the hook.
    /// The rod snatched up with a lure hanging under it: the lure jumps that way and falls back on its own weight.
    /// For `seconds` it rises at `speed` m/s, as fast as the rod tip sweeps up, whatever the water holds back.
    public void Jerk(float speed, float seconds) { if (Lure && Fish == FishState.None && !Stuck && !line.Broken) (jerk, jerking) = (speed, seconds); }
    float jerk, jerking;
    /// A twitch of the rod with a lure out: for `seconds` it darts towards the rod at `speed` m/s, some 20 cm, and then swims or sinks on.
    public void Dart(float speed, float seconds) { if (Lure && Fish == FishState.None && !Stuck && !line.Broken) (dart, darting) = (speed, seconds); }
    float dart, darting;
    Vector3 lastTip;

    public bool Cast(Vector3 velocity)
    {
        if (line.Broken || casting || Biting || line.Length > FishingLine.Shortest * 2 || !Finite(velocity)) return false;
        bob.Velocity = hook.Velocity = velocity;
        casting = dry = true;
        return true;
    }
    bool dry; // cast, and not in the water yet

    /// Held up by a stone or the bank: what would go into it is gone, and of the speed along it `keeps` is left.
    public void Rest(Vector3 at, Vector3 normal, float keeps)
    {
        if (!Finite(at) || !Finite(normal) || Biting) return;
        bob.At = bob.Before = at - origin;
        bob.Velocity = Vector3.ProjectOnPlane(bob.Velocity, normal) * keeps;
        FloatPosition = at;
    }

    /// Takes the origin along with an angler who walks or rows on.
    void Move(Vector3 by)
    {
        origin += by;
        tip -= by;
        lastTip -= by;
        foreach (var points in new[] { line.Points, line.Before }) for (int i = 0; i < points.Length; i++) points[i] -= by;
        (bob.At, bob.Before, hook.At, hook.Before, fish.At, fish.Before) = (bob.At - by, bob.Before - by, hook.At - by, hook.Before - by, fish.At - by, fish.Before - by);
    }

    /// Sends a fish to the bait. `fishStrength` is its hardest pull in newtons, about 10 per kilogram.
    public bool SendFish(Vector3 from, float weight, float fishStrength, Nature kind = null)
    {
        if (Fish != FishState.None || line.Broken || casting || hook.At.y > water || !Finite(from)) return false;
        mass = Mathf.Max(0.05f, weight);
        strength = Mathf.Max(0.1f, fishStrength);
        Stamina = 1;
        nature = kind ?? Nature.Plain;
        (wedged, aloft, leaping) = (false, false, 0);
        from.y = Mathf.Min(from.y, water - 0.1f);
        FishPosition = from;
        fish = new Body { At = from - origin, Before = from - origin };
        Fish = FishState.Approaching;
        return true;
    }

    /// For probes only (TackleCheck.RodBendFloatSwap): carries the fish on the line, with its hook and float, by `by` metres at once. How a fish
    /// swims, bites and pulls is not touched by it.
    public void Shift(Vector3 by)
    {
        (fish.At, fish.Before, hook.At, hook.Before, bob.At, bob.Before) = (fish.At + by, fish.Before + by, hook.At + by, hook.Before + by, bob.At + by, bob.Before + by);
        FishPosition += by;
    }

    /// Puts a fish straight on the line: one that took a fly or a lure. The line runs tight from the tip to its mouth.
    public bool Hook(Vector3 at, float kilograms, float fishStrength, Nature kind = null)
    {
        if (Fish != FishState.None || line.Broken || !Finite(at)) return false;
        (mass, strength, Stamina, nature) = (Mathf.Max(0.05f, kilograms), Mathf.Max(0.1f, fishStrength), 1, kind ?? Nature.Plain);
        (wedged, aloft, leaping, Raised, Hang) = (false, false, 0, 0, Leader);
        Move(new Vector3(Mathf.Round(tip.x), 0, Mathf.Round(tip.z)));
        FishPosition = at;
        at -= origin;
        fish = new Body { At = at, Before = at };
        var way = tip - at;
        float far = Mathf.Max(way.magnitude, 1e-3f);
        bob = new Body { At = at + way * Mathf.Min(1, Leader / far) };
        bob.Before = bob.At;
        hook = new Body { At = at, Before = at };
        line.Length = Mathf.Clamp(far - Leader, FishingLine.Shortest, FishingLine.Spool);
        line.Lay(tip, bob.At);
        casting = running = Stuck = Spooling = false;
        timer = slackTime = leaderStrain = stuckFor = 0;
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
        bob = new Body { At = to - origin, Before = to - origin };
        FloatPosition = HookPosition = to;
        Line[0] = rodTip;
        tip = rodTip - origin;
        water = waterHeight;
    }

    /// The line parts, whatever it holds: sawn through, or pulled too hard.
    public void Break()
    {
        if (line.Broken) return;
        line.Break();
        if (Biting) Leave(FishingEvent.LineBroke); else Happened?.Invoke(FishingEvent.LineBroke);
    }

    public void Strike()
    {
        if (Fish == FishState.Approaching || Fish == FishState.Nibbling) Leave(FishingEvent.Spooked);
        else if (Fish == FishState.Taking)
        {
            Fish = FishState.Hooked;
            running = false;
            timer = slackTime = stuckFor = 0;
            Happened?.Invoke(FishingEvent.Hooked);
        }
    }

    /// `reel` is line speed in m/s: positive winds in, negative pays out.
    public void Tick(float dt, Vector3 rodTip, float waterHeight, float reel)
    {
        if (!(dt > 0)) return;
        dt = Mathf.Min(dt, 0.25f); // after a hitch, slow down instead of catching up
        rodTip = Finite(rodTip) ? rodTip - origin : tip;
        if (new Vector2(rodTip.x, rodTip.z).magnitude > 50)
        {
            var by = new Vector3(Mathf.Round(rodTip.x), 0, Mathf.Round(rodTip.z));
            Move(by);
            rodTip -= by;
        }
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

    /// Spent, or near it, with the net in the water. Wedged between stones it has to be pulled out first.
    bool Led => Fish == FishState.Hooked && Net != null && !wedged && Stamina <= 0.2f;
    bool Biting => Fish == FishState.Taking || Fish == FishState.Hooked || Fish == FishState.Landed;

    void Advance(float h, float reel)
    {
        bool wasBroken = line.Broken;
        if (reel != 0) casting = false;
        line.Length = Mathf.Clamp(line.Length - reel * h, FishingLine.Shortest, FishingLine.Spool);

        reeling = reel > 0;
        if (Fish != FishState.None) Think(h);
        bool biting = Biting;

        float under = Mathf.Clamp01((water - bob.At.y) / FloatHeight + 0.5f);
        bob.Velocity.y += (lift * under / (weight * (1 - 0.8f * Raised)) - 1) * Gravity * h;
        if (Wooden)
        {
            float drawn = Mathf.Min(1.2f, new Vector2(bob.Velocity.x, bob.Velocity.z).magnitude / 0.8f);
            bob.Velocity.y -= drawn * drawn * 11 * Mathf.Clamp01(1 - (water - bob.At.y) / 1.7f) * under * h;
        }
        else if (Lure) bob.Velocity.y += Mathf.Min(1.1f, (new Vector2(bob.Velocity.x, bob.Velocity.z) / 0.8f).sqrMagnitude) * (1 - lift / weight) * Gravity * under * h; // a spoon planes on the water it is drawn through
        var carried = Current * under; // the water holds it back, or takes it along
        bob.Velocity -= carried;
        // In the air: the float's own drag in flight; hanging at the tip, with the line and hook swung along, some eight times that (a 2 by 6 cm
        // body, 0.5 m of line in the wind it makes), or swung by a quick turn it went round the tip at 8 m/s for seconds.
        Resist(ref bob.Velocity, weight, hold * under, Mathf.Lerp(casting ? 1.5e-4f : 1.2e-3f, 0.07f, under), h);
        // A rig swinging on a short line under the tip gives its swing to the blank, which bends and soaks it up: against the tip it dies in two
        // or three swings, where it went on swinging and circling for seconds. Against the tip only, so walking does not hold it back.
        var tipSpeed = (tip - lastTip) / h;
        lastTip = tip;
        if (!casting && !biting && under <= 0 && line.Length < 2 && Finite(tipSpeed) && tipSpeed.sqrMagnitude < 3600) bob.Velocity -= (bob.Velocity - tipSpeed) * (1 - Mathf.Exp(-(1.4f + 6 * Calm) * h));
        bob.Velocity += carried;
        if ((jerking -= h) > 0) bob.Velocity.y = Mathf.Max(bob.Velocity.y, jerk);
        if ((darting -= h) > 0 && new Vector2(tip.x - bob.At.x, tip.z - bob.At.z) is var home && home.magnitude > 1)
        {
            var on = new Vector3(home.x, 0, home.y).normalized;
            bob.Velocity += on * Mathf.Max(0, dart - Vector3.Dot(bob.Velocity, on));
        }
        var free = bob.Velocity;
        if (!biting && !casting) line.Pull(tip, bob.At, ref bob.Velocity, weight, 0, h);
        if (Capped(biting)) bob.Velocity = Vector3.ClampMagnitude(bob.Velocity, Mathf.Max(free.magnitude, FloatTop));
        if (Stuck) bob.Velocity = Vector3.zero;
        bob.Move(h);
        if ((Lure || Ledger) && bob.At.y < Floor && !biting)
        {
            bob.At.y = Mathf.Min(Floor, bob.At.y + 2 * h);
            bob.Velocity = new Vector3(bob.Velocity.x * 0.96f, 0, bob.Velocity.z * 0.96f);
        }
        if (Ledger && !casting && !biting && bob.At.y < water - 0.2f) line.Length = Mathf.Min(line.Length, Vector3.Distance(tip, bob.At) * 1.01f); // the slack taken up once the lead is down, as a ledger is fished
        if (reel > 0) Spooling = false;
        if (Spooling && !casting && !biting) line.Length = Mathf.Clamp(Vector3.Distance(tip, bob.At) * 1.01f, line.Length, FishingLine.Spool);

        if (Fish != FishState.None)
        {
            if (biting) line.Pull(tip, fish.At, ref fish.Velocity, mass, Hang, h);
            fish.Move(h);
            // A spent fish at the net is led over it by the raised rod: however heavy, it slides towards the hoop at the pace the rod leads it,
            // as a hand would draw it, not by a force its weight could hold off. Only with the net in the water (Net): the fight before is as it was.
            if (Led && Net is { } hoop)
            {
                var to = hoop - origin + Vector3.down * 0.15f - fish.At; // up under the hoop, too, a spent fish rolls up to the top
                slackTime = 0; // the rod leads it: a line eased as it comes does not throw the hook
                // Reeled, it comes the faster the further it lies: a spent fish of 5 kg, ten metres out, is in the net within about ten seconds.
                fish.At += Vector3.ClampMagnitude(to, (reel > 0 ? Mathf.Clamp(to.magnitude * 0.6f, NetLead, 1.5f) : NetLead) * h);
                float off = Vector3.Dot(fish.Velocity, -to.normalized); // nor does it swim off from it any more
                if (off > 0) fish.Velocity += to.normalized * off;
            }
        }

        if (casting)
        {
            float distance = Vector3.Distance(tip, bob.At);
            line.Length = Mathf.Clamp(distance * CastSlack, line.Length, FishingLine.Spool);
            if (line.Length >= FishingLine.Spool) casting = false;
        }
        // Also when it is drawn off a stone into the water.
        if (dry && under > 0 && !biting) { casting = dry = false; Happened?.Invoke(FishingEvent.Splash); }
        else if (!casting && line.Length <= FishingLine.Shortest * 2) dry = false; // in again
        Wear(h, reel);
        line.Load(Vector3.Distance(tip, biting ? fish.At : bob.At), biting ? Hang : 0);
        if (line.Broken && !wasBroken)
        {
            if (Biting) Leave(FishingEvent.LineBroke);
            else Happened?.Invoke(FishingEvent.LineBroke);
            biting = false;
        }

        MoveHook(h, biting);
        line.Settle(tip, bob.At, water, h);
    }

    /// A small fish never pulls the drag loose, and one that only rests or lies wedged does no harm either: it may be hauled at.
    void Wear(float h, float reel)
    {
        bool led = Led; // to the net the rod draws it, not the reel: the button held as the words there say must not twist the line
        bool against = Fish == FishState.Hooked && running && reel > 0 && !led && line.Tension >= line.Drag * 0.98f;
        if (against) Worn += h / Wears; else if (reel <= 0 || Fish != FishState.Hooked || led) Worn = Mathf.Max(0, Worn - h / Eases);
        if (Worn >= 1) { Worn = 1; line.Break(); }
        line.BreakingLoad = line.Drag >= whole ? whole : 1 / Mathf.Lerp(1 / whole, 1 / line.Drag, Worn);
    }

    /// The hook hangs from the float, unless a mouth has it: then the float has to follow the mouth.
    void MoveHook(float h, bool biting)
    {
        bool tugging = Fish == FishState.Nibbling && tug > 0;
        // Let go under load, the leader shrinks back over a moment instead of yanking the hook in one step.
        leaderStrain = biting ? line.Strain : Mathf.Max(line.Strain, leaderStrain - h);
        float leader = Hang * (1 + leaderStrain), reach = line.Broken ? float.MaxValue : line.Length * (1 + line.Strain);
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
        if (held != bob.At) { var kept = bob.Velocity; bob.Put(held, h); if (Capped(biting)) bob.Velocity = Vector3.ClampMagnitude(bob.Velocity, Mathf.Max(kept.magnitude, FloatTop)); }
    }

    /// The float on the water is drawn by the line no faster than this, m/s: a rod swung round dragged it 5.9 m in 0.3 s, a turn about 33 m.
    /// Only the float rod's (float or lead), nothing on, not in the cast, with more than 1.2 m of line out.
    const float FloatTop = 10;
    static bool capFloat = true; // the tests compare with and without it
    bool Capped(bool biting) => capFloat && !Lure && !casting && !biting && line.Length > 1.2f;

    void Think(float h)
    {
        timer -= h;
        Raised = Mathf.MoveTowards(Raised, nature.lifts && Fish == FishState.Taking ? 1 : 0, h * (Fish == FishState.Taking ? 0.7f : 4));
        float wet = Mathf.Clamp01((water - fish.At.y) / 0.1f + 0.5f), effort = 0;
        switch (Fish)
        {
            case FishState.Approaching:
            case FishState.Nibbling:
                if (hook.At.y > water) { Leave(FishingEvent.Spooked); break; }
                var gap = hook.At - fish.At;
                if (Fish == FishState.Approaching)
                {
                    var want = Vector3.ClampMagnitude(gap * 1.5f, 0.6f) + (Current == Vector3.zero ? Current : new Vector3(hook.Velocity.x, 0, hook.Velocity.z)); // in a stream it keeps up with the bait, which drifts or hangs on its line
                    fish.Velocity = Vector3.Lerp(fish.Velocity, want, 3 * h);
                    if (gap.magnitude > 0.02f) return;
                    Fish = FishState.Nibbling;
                    nibblesLeft = nature.most == 0 ? 0 : random.Next(nature.fewest, nature.most + 1);
                    timer = Range(nature.look);
                    tug = 0;
                    return;
                }
                fish.Velocity = Vector3.ClampMagnitude(gap / h, 0.6f);
                if (timer > 0) return;
                if (tug > 0) { tug = 0; timer = Range(nature.pause); }
                else if (nibblesLeft-- > 0) { tug = Range(nature.pluck); timer = TugTime; Happened?.Invoke(FishingEvent.Nibble); }
                else
                {
                    Fish = FishState.Taking;
                    timer = Range(nature.keeps);
                    depth = water - fish.At.y + (nature.lifts ? -0.08f : 0.8f);
                    heading = Away(60);
                    Happened?.Invoke(FishingEvent.Take);
                }
                return;

            case FishState.Taking:
                effort = nature.takes;
                if (timer <= 0) Leave(FishingEvent.SpatHook);
                break;

            case FishState.Hooked:
                if (timer <= 0)
                {
                    running = !running;
                    timer = Range(running ? nature.runs : nature.rests);
                    if (running) wanted = Away(nature.veers);
                    if (running && Shelter is { } hull)
                    {
                        var under = hull - origin - fish.At;
                        under.y = 0;
                        if (under.magnitude is > 0.3f and < 6 && random.NextDouble() < 0.6) { wanted = under.normalized; timer = Mathf.Max(timer, 1.6f); depth = Mathf.Max(depth, 1.1f); }
                    }
                    if (nature.leaps > 0 && running && random.NextDouble() < nature.leaps * Stamina) leaping = 1.4f;
                    wedged = nature.wedges > 0 && !running && random.NextDouble() < nature.wedges && Stamina > 0.15f && !Led;
                }
                if (Open != Vector3.zero && Bottom < 0.4f) wanted = Open;
                heading = Vector3.RotateTowards(heading, wanted, 3 * h, 0);
                effort = (running ? nature.running : nature.resting) * (0.1f + 0.9f * Stamina);
                bool slack = line.Tension < 0.2f;
                // Rest only helps on a slack line: keeping it tight is what tires the fish. Led to the net faster than the reel takes in line, it gets no rest.
                Stamina = Mathf.Clamp01(Stamina + h * (slack ? Led ? 0 : 0.02f : -((running ? 0.2f : 0.05f) + line.Tension / strength) / nature.tires));
                slackTime = !slack ? 0 : reeling ? slackTime : slackTime + h; // winding, the angler takes the slack in as fast as he can: it does not count, but only a tight line makes good what did
                // Every second it lies wedged without a heavy pull on it, the line chafes deeper into the rock.
                stuckFor = nature.snags && wedged ? Mathf.Max(0, stuckFor + (line.Tension < strength * 0.35f ? h : -0.5f * h)) : Mathf.Max(0, stuckFor - h);
                if (stuckFor > SnagLimit) Leave(FishingEvent.Snagged);
                else if (slackTime > SlackLimit && Stamina > 0.1f) Leave(FishingEvent.ThrewHook);
                else if (Stamina <= 0.1f && !Barred && (NetOnly ? Net is { } net && InNet(net - origin, fish.At) : Near(tip, fish.At)))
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

        bool hooked = Fish == FishState.Hooked;
        if (hooked && (nature.hugs || wedged)) depth = Mathf.Max(0.3f, Bottom - 0.25f);
        float keeps = Bottom < depth + 0.15f ? Mathf.Max(0.12f, Bottom - 0.15f) : depth;
        // Straight up with all it has, then through the air as it fell out of the water.
        leaping = hooked ? leaping - h : 0;
        if (leaping > 0) effort = 1.4f;
        bool above = fish.At.y > water + 0.02f;
        if (hooked && above != aloft && nature.leaps > 0) { aloft = above; if (above) leaping = 0; Happened?.Invoke(above ? FishingEvent.Leapt : FishingEvent.FellBack); }
        float rise = Mathf.Clamp((water - keeps - fish.At.y) * 2 - fish.Velocity.y, -1, 1);
        var thrust = Vector3.ClampMagnitude(heading * (leaping > 0 ? 0.45f : nature.level) + Vector3.up * (leaping > 0 ? 1 : rise), 1) * (effort * strength * wet);
        fish.Velocity += (thrust / mass + Vector3.down * (Gravity * (1 - wet))) * h;
        Resist(ref fish.Velocity, mass, 0.2f * mass * wet, strength / (FishSpeed * FishSpeed * nature.pace) * wet, h);
        // Between two stones it gives only to a steady, heavy pull, and that is what wears it out.
        if (wedged && hooked && line.Tension < strength * 0.55f) fish.Velocity /= 1 + 14 * h;
    }

    /// A tired fish at the feet can be lifted out, however high the rod is held.
    static bool Near(Vector3 tip, Vector3 fish)
    {
        var gap = tip - fish;
        return new Vector2(gap.x, gap.z).magnitude < LandingReach && gap.y < LandingReach * 2;
    }

    /// Over the hoop and not deep under it: the fish slides in as the net comes up.
    static bool InNet(Vector3 net, Vector3 fish)
    {
        var gap = fish - net;
        return new Vector2(gap.x, gap.z).magnitude < NetReach && gap.y > -0.45f;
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
        for (int i = 0; i < Line.Length; i++) Line[i] = origin + Vector3.Lerp(line.Before[i], line.Points[i], alpha);
        Line[0] = origin + tip;
        FloatPosition = origin + Vector3.Lerp(bob.Before, bob.At, alpha);
        HookPosition = origin + Vector3.Lerp(hook.Before, hook.At, alpha);
        FishPosition = origin + Vector3.Lerp(fish.Before, fish.At, alpha);
    }

    float Range(Vector2 span) => Range(span.x, span.y);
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
