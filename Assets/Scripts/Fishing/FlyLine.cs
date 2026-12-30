using System;
using UnityEngine;

/// A heavy floating fly line in the air and on the water: a chain of weighted points that keeps its length exactly, so a tip that stops sends a loop down the line.
/// Points run from the fly (0) to the last one before the rod tip. Units are metres, seconds and kilograms.
public class FlyLine
{
    public const float Piece = 0.25f, Least = 3.2f, Most = 15.5f, Furthest = 13; // metres: pieces, the shortest line, the longest, and the longest that is thrown
    const float Step = 1 / 240f, Gravity = 9.81f, Aloft = 0.75f, TopSpeed = 45;
    // A trout leader is 9 ft (2.74 m) as bought, the one most used; 9 pieces were 2.25 m.
    public const int LeaderPieces = 11;
    public const int Room = 72;
    const float LineMass = 0.0011f * Piece, FlyMass = 0.00012f, Rub = 0.02f, Ready = 0.003f;

    /// What lies around each point, set before every Tick for the points of Points: height of the water (NaN for none), its current, and the ground.
    public readonly float[] Water = new float[Room], Ground = new float[Room];
    public readonly Vector3[] Flow = new Vector3[Room];
    public readonly Vector3[] Points = new Vector3[Room];
    public int Count { get; private set; }
    public float Length => (Count - 1) * Piece + last;
    /// How far it is fished: as it lay down, less what was stripped in to come home (Shorten). The slack the left hand takes up by itself does not count: with it no fish came any more two seconds after a cast of seven metres (WalkCheck.NewFlyEve).
    public float Out => Mathf.Max(Length, lastFished);
    public Vector3 Fly => Points[0];
    public Vector3 FlySpeed { get; private set; }
    /// How fast a piece of the line moves (the indicator's, for a nymph).
    public Vector3 SpeedAt(int i) => speed[Mathf.Clamp(i, 0, Count - 1)];
    /// Pull on the rod tip in newtons, smoothed over a few steps.
    public float Tension { get; private set; }
    /// Line that the caster lets go as soon as the loop pulls at it, in metres.
    public float Shoot { get; private set; }
    /// How far the line is stretched out between tip and fly: 1 is straight.
    public float Straight => Vector3.Distance(origin + tip, Points[0]) / Length;
    /// The back cast has unrolled: the line lies out straight behind. The moment to come forward. (Straight alone was high already as the
    /// back cast began, the line still lying out in front.)
    /// With the fly hanging at the tip when the back cast began there is no heading (Turn): then behind is away from where the caster looks.
    // A short line, as at a brook, lies out behind sooner but never as straight (the leader droops, the grass holds it): there it counts at
    // 0.7, and once it has had the time a line of its length takes to unroll (BackStroke and 0.08 s a metre) with the fly well back, it is ripe
    // even so. Held for 6 s at the brook with 5 m out, it never was, while the guide said so (notebook, 2026-12-25).
    public bool Ripe => Casting && Back && Vector3.Dot(at[0] - tip, heading != Vector3.zero ? heading : -new Vector3(Aim.x, 0, Aim.z).normalized) is var behind
        && (Straight > (Length < 6.5f ? 0.7f : 0.8f) && behind > 0.5f * Length || since > BackStroke + 0.6f + 0.08f * Length && behind > 0.3f * Length);
    public bool Wet => Points[0].y < Water[0] + 0.03f;
    /// The caster: no line passes through this upright post.
    public Vector3 Body { get; set; }
    public float BodyTop { get; set; } = float.NegativeInfinity;

    /// The rod is held back; a cast is under way until the fly is down; how well the last stroke loaded the rod, 0 to 1.
    public bool Back { get; private set; }
    public bool Casting { get; private set; }
    public float Loaded { get; private set; }
    /// Degrees of the rod from where it is held at rest, negative to the back.
    public float Swing { get; private set; }

    /// How the rod leans out to the side while it casts, for its swing in degrees. Straight up, the loop would unroll in one plane with the eye and be a single stroke to see; leaned over, its two legs lie apart.
    /// The same lean all the way, or the line flies off to the side; and a little inwards, so that it still goes where one looks.
    public static Quaternion Lean(float swing) => Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0, -4, -15), swing / -14); // 27 degrees threw the back cast 2.6 m aside

    readonly Vector3[] at = new Vector3[Room], before = new Vector3[Room], speed = new Vector3[Room];
    readonly float[] light = new float[Room], a = new float[Room], b = new float[Room], c = new float[Room], d = new float[Room];
    readonly Vector3[] way = new Vector3[Room];
    Vector3 tip, origin; // all positions inside are from the origin, as in FishingSim: far from the middle of the map a float is too coarse for such small steps
    Vector3 heading;
    float stall; // 0 to 1: how much of the line's going back a forward stroke let go too early stops
    /// Stripped in to be thrown shorter: the next cast goes no further than what is out now.
    public void Shorten() => lastFished = Mathf.Min(lastFished, Length);
    float lastFished; bool pickedUp; // the length the line lay on the water before it was picked up, and the forward cast after that still to come
    /// Level, the way the caster looks. Set, the loop is driven that way whatever the rod's lean draws; zero leaves it to the stroke.
    public Vector3 Aim { get; set; }
    /// A nymph: the fly and the leader below the indicator hang this far under the surface while the indicator floats. 0 for a dry fly.
    public float Sinks { get; set; }
    /// The piece of the leader the indicator sits on, or -1 with a dry fly.
    public int Indicator => Sinks > 0 ? Mathf.Min(Count - 1, Mathf.CeilToInt((Sinks + 0.15f) / Piece)) : -1;
    /// Where a fish holds the nymph in its mouth: the fly goes where it goes and the indicator shows it. Null when nothing has it.
    public Vector3? Mouth { get; set; }
    float haul, feed;
    float last, running, swingSpeed, since, pending;
    double ahead;

    public FlyLine(Vector3 rodTip) => Reset(rodTip);

    /// Hanging from the tip with as little line out as there can be: straight down, or with `lying` out in front and down, as a line just
    /// taken up from the water lies (hung straight down from a tip 2.7 m up it stood in the view like a pole).
    public void Reset(Vector3 rodTip, Vector3 lying = default)
    {
        origin = new Vector3(Mathf.Round(rodTip.x), 0, Mathf.Round(rodTip.z));
        tip = rodTip - origin;
        Count = (int)(Least / Piece);
        last = Least - (Count - 1) * Piece;
        for (int i = 0; i < Room; i++)
        {
            // The leader tapers to a hair, so the last of the cast turns it over instead of piling it up.
            light[i] = 1 / (i == 0 ? FlyMass : LineMass * (i < LeaderPieces ? Mathf.Lerp(0.12f, 0.8f, i / (float)LeaderPieces) : 1));
            (Water[i], Ground[i], Flow[i]) = (float.NaN, float.NegativeInfinity, Vector3.zero);
        }
        var hang = lying.sqrMagnitude > 1e-4f ? (new Vector3(lying.x, 0, lying.z).normalized * 0.6f + Vector3.down * 0.8f).normalized : Vector3.down;
        for (int i = 0; i < Count; i++) { at[i] = before[i] = tip + hang * (last + (Count - 1 - i) * Piece); speed[i] = Vector3.zero; }
        (haul, feed, lastFished) = (0, 0, 0);
        (Shoot, Tension, running, ahead, Swing, swingSpeed, pending, since, strokeTo, Reach) = (0, 0, 0, 0, 0, 0, 0, 9, float.NaN, 0);
        Back = Casting = false;
        Show(1);
    }

    /// `rodTip` gives the tip for a swing of the rod in degrees and a moment from 0, the last frame, to 1, now. `back` holds the rod back for the back cast; letting go throws it forward.
    /// The rod is moved in the same small steps as the line, so that a cast is the same at every frame rate. `pull` is line taken in by the hand in m/s.
    public void Tick(float dt, Func<float, float, Vector3> rodTip, bool back, float pull)
    {
        if (!(dt > 0)) return;
        dt = Mathf.Min(dt, 0.1f);
        if (back != Back) Turn(back);
        while (ahead < dt - 1e-6)
        {
            ahead += Step;
            since += Step;
            // As filmed (Tools/handoff/reference-rods.md, angles from level forward): the back stroke stops near 112 degrees and drifts on to
            // 146 while the loop unrolls behind. Ours stops at 100 and drifts to 116: stopped at 112, the line behind had sunk half a metre below the
            // tip by the time it lay straight, and the forward cast drew it up from below through the rod's leg (a closed knot at the front); the forward stroke stops near 45 and the rod settles near 28 after it. Ours stops at 62: stopped at
            // 46, the tip was still going 25 degrees down and threw the rod's leg down, an open loop with its front hanging (legs 1.3 to 2.8 m apart);
            // at 62 the tip goes level and the legs run 0.6 to 0.8 m apart.
            // The film's drift to 146 is for a long line; with ours the rod drifts to about 124, or the arc is 100 degrees and the loop opens wide.
            float rest = Back ? (since < BackStroke + 0.05f ? -68 : -84) : !Casting ? 0 : since < 0.75f ? -30 : 5;
            Stroke(rest);
            tip = rodTip(Swing, Mathf.Clamp01((float)(ahead / dt))) - origin;
            if (since > 0.17f && pending > 0) (Shoot, pending) = (pending, 0);
            Advance(Step, pull);
            // Down once the fly lies on the water before the caster. Ticked on the water behind by a late back cast, the forward stroke still
            // draws it out; ended there, the cast lay behind a wading angler (7 of 32 casts outside Unity).
            if (Casting && !Back && since > 0.6f && (Wet && (heading == Vector3.zero || Vector3.Dot(at[0] - tip, heading) > 0) || since > 4)) (Casting, lastFished) = (false, Length);
        }
        ahead -= dt;
        tip = rodTip(Swing, 1) - origin;
        Show(1 - (float)(ahead / Step));
    }

    // The stroke: the hand speeds up all the way through it and stops dead, as a caster's does: u^5 (6 - 5u) covers two thirds of its angle
    // in the last third and stops in the last sixth. The rod loads on the way and unloads into the line at the stop. Drifting and lowering after it are slow.
    float strokeFrom, strokeTo = float.NaN, strokeAt, strokeFor, reachFrom, reachTo;
    /// Where the casting hand is, 0 forward at rest to 1 up beside the ear and back. It goes early in the stroke and the rod turns late, so the
    /// tip runs nearly level instead of round an arc (the straight line path of the cast).
    public float Reach { get; private set; }
    /// Seconds since the stroke began.
    public float Since => since;
    const float BackStroke = 0.35f, ForwardStroke = 0.35f, Lowering = 0.6f;

    void Stroke(float rest)
    {
        if (rest != strokeTo)
        {
            bool drive = Back ? rest == -68 : Casting && rest == -30;
            (strokeFrom, strokeTo, strokeAt) = (Swing, rest, 0);
            (reachFrom, reachTo) = (Reach, Back ? 1 : 0);
            strokeFor = drive ? (Back ? BackStroke : ForwardStroke) * Mathf.Clamp(Mathf.Abs(rest - Swing) / 80, 0.5f, 1.2f) : Lowering;
            driving = drive;
        }
        strokeAt += Step;
        float u = Mathf.Clamp01(strokeAt / strokeFor), f = driving ? u * u * u * u * u * (6 - 5 * u) : Mathf.SmoothStep(0, 1, u);
        Swing = Mathf.Lerp(strokeFrom, strokeTo, f);
        Reach = Mathf.Lerp(reachFrom, reachTo, driving ? Mathf.SmoothStep(0, 1, u / 0.6f) : Mathf.SmoothStep(0, 1, u));
    }
    bool driving;

    public const float Lifted = 7.5f; const float Fed = 2.5f; // metres: the most that is lifted off the water in one go, and what is given after a fly that drifts away

    /// A mend: the rod tip rolls the belly of the line lying on the water over to the `way` side (upstream), `metres` at the middle,
    /// without moving the fly; the line then lies upstream of the fly and the current has to carry it round before it drags again.
    /// Points are counted from the fly, so weight 0 at the fly and at the rod, most between.
    /// Why a mend is refused, for the angler's words: 0 it is done, 1 the line lies along the current and has no belly to flip,
    /// 2 too little of the line floats between the leader and the rod's end, 3 too taut to lay over. Set by Mend.
    public int MendRefused { get; private set; }
    const int MendRod = 8; // pieces at the rod's end a mend leaves: they hang in the air from it
    Vector3[] laid = new Vector3[Room];

    /// Into `laid`: the floating run between the leader and the rod's end laid over upstream, `first` to `end`. Only the line that floats is laid
    /// over: up to the first piece in the air or on land or a stone (Water NaN there); grounded pieces moved before, up to 1.5 m, and drew the fly.
    /// Each piece of the run is laid again from the fly outwards at the length it had, the belly upstream; what lies beyond the run is not
    /// touched, so the run's last piece has to meet it again: laid over as far as the slack in the run allows, more and the pieces beyond would
    /// be stretched and the next pass of Hold would take that back from the fly. Tried at `metres`, then smaller; too taut for 0.3 m: refused.
    bool Plan(Vector3 way, float metres, out int first, out int end)
    {
        (first, end) = (LeaderPieces + 2, LeaderPieces + 2); // half a metre of fly line past the leader stays: laid over from the leader's end, the now straight leader drew the fly 0.37 m (TackleTests.AMendDoesNotSnatchTheFly, 30 degrees)
        way.y = 0;
        MendRefused = 2;
        if (Casting || way.sqrMagnitude < 1e-4f || Count < 6) return false;
        way.Normalize();
        // A line lying up or down the current has no belly to flip, and laid over it does not lessen the drag (measured at 0 to 15 degrees: 296ce08c).
        var along = at[Count - 1] - at[0];
        along.y = 0;
        MendRefused = 1;
        if (along.sqrMagnitude > 1e-4f && Mathf.Abs(Vector3.Dot(way, along.normalized)) > 0.85f) return false;
        while (end + 1 < Count - MendRod && Water[end + 1] - at[end + 1].y >= -0.05f && at[end + 1].y - Water[end + 1] < 0.05f) end++;
        MendRefused = 2;
        if (end - first < 4) return false;
        MendRefused = 3;
        for (float m = metres; m >= 0.3f; m *= 0.7f)
        {
            laid[first - 1] = at[first - 1];
            for (int i = first; i <= end; i++)
            {
                float u = Mathf.InverseLerp(first - 1, end + 1, i);
                var target = at[i] + way * (m * Mathf.Sin(Mathf.PI * u));
                float size = Vector3.Distance(at[i], at[i - 1]);
                var to = target - laid[i - 1];
                laid[i] = to.sqrMagnitude > 1e-8f ? laid[i - 1] + to.normalized * size : laid[i - 1] + (at[i] - at[i - 1]);
            }
            var next = end + 1 < Count ? at[end + 1] : tip;
            float had = end + 1 < Count ? Vector3.Distance(at[end + 1], at[end]) : last;
            if (Vector3.Distance(next, laid[end]) > had + 0.01f) continue;
            MendRefused = 0;
            return true;
        }
        return false;
    }

    public bool Mend(Vector3 way, float metres)
    {
        if (!Plan(way, metres, out int first, out int end)) return false;
        for (int i = first; i <= end; i++) { at[i] = before[i] = laid[i]; speed[i] = Flow[i]; }
        return true;
    }

    /// The line has touched something in the air: its speed is gone and the loop with it. The next stroke has to begin anew.
    public void Spoil()
    {
        for (int i = 0; i < Count; i++) speed[i] *= 0.15f;
        (Shoot, pending, running, Loaded, heading) = (0, 0, 0, 0, Vector3.zero);
    }

    /// How well a stroke begun now would load the rod.
    float Load(bool back)
    {
        if (!Casting) return 0.8f;
        float loaded = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 0.8f, Straight));
        // Loaded only by line that lies out on the far side of the stroke: straight out in front, it loads no forward cast (let go too early,
        // 0.3 s into the back stroke, it shot all 13 m as from a line laid out behind: Logs/tackle-edit/02-rods-flyhurried).
        if (Aim.sqrMagnitude > 0.5f)
            loaded *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.6f * Length, Vector3.Dot(tip - at[0], new Vector3(Aim.x, 0, Aim.z).normalized) * (back ? -1 : 1)));
        // Come down behind, the line loads the rod only by its rub on the ground: the forward cast drags it off and lays it out short.
        int down = 0;
        for (int i = 0; i < Count; i++) if (at[i].y < Ground[i] + 0.02f) down++;
        return loaded * Mathf.Lerp(1, 0.1f, down / (float)Count);
    }

    /// Metres of line that will be out when the fly comes down: thrown forward now, or as it was thrown. For the ring that shows where (Angler.Lands).
    public float Reaching
    {
        get
        {
            if (!Back) return Mathf.Min(Length + Shoot + pending, Mathf.Max(Length, Furthest));
            float shot = 0.3f + 2.7f * Load(false);
            return Mathf.Min(Length + (pickedUp ? Mathf.Min(shot, Mathf.Max(0, lastFished - Length)) : shot), Furthest);
        }
    }

    /// One stroke ends and the other begins. The straighter the line lies behind or before the rod, the better it loads.
    void Turn(bool back)
    {
        Loaded = Load(back);
        haul = !Casting ? Mathf.Max(0, Length - Lifted) : 0;
        feed = Fed;
        // Picked up off the water, the first forward cast goes out as far as the line was fished, no further: a beginner who did as told at a
        // 9.5 m brook landed one throw in four on the far bank (notebook, 2026-12-25). Casting on from there, each stroke shoots as before.
        bool fromWater = !Casting;
        // The length it was fished at is the one it last lay down at, before slack was taken in or line fed after the fly (fed, 8.7 m became 10.5, over a
        // pool of ten), unless the hand has shortened it for the next throw (Shorten); a line just tied on, no longer than the leader
        // and a little, is to be cast out.
        if (back && fromWater) pickedUp = Length > Least + 1.5f;
        (Back, Casting, since) = (back, true, 0);
        (Shoot, pending) = (0, 0.3f + 2.7f * Loaded);
        if (pickedUp) pending = Mathf.Min(pending, Mathf.Max(0, lastFished - Length)); // the back stroke shoots as well
        if (!back) pickedUp = false;
        heading = at[0] - tip;
        heading.y = 0;
        heading = heading.sqrMagnitude > 0.5f ? -heading.normalized : Vector3.zero;
        // A caster aims with the rod: the fly goes where he looks. The rod's plane is turned to it (Angler.PoseRod), and the stroke drives the
        // line along that plane, ahead or straight behind, wherever it lay: the tip draws it after itself (Advance keeps the running leg in the
        // plane). Thrown instead from where the fly lay to where it was to come down, a line lying off the aim went back mirrored, came forward
        // mirrored again, and the fly fell 0.4 to 2 m to either side of the mark depending on how the line had lain (walk/496).
        // Turning each piece of the running leg to the aim instead drew the loop's front out of the rod's plane, across leg and tip.
        // Also with the fly hanging by the tip (a back cast fallen in on the rod): left without a heading, nothing drove it and a wet fly by the
        // feet ended the cast there.
        if (Aim.sqrMagnitude > 0.5f)
        {
            heading = new Vector3(Aim.x, 0, Aim.z).normalized * (back ? -1 : 1);
            // And what still flies back from the short back stroke stalls in the air: the rod coming forward takes the life out of it, and it
            // falls in a heap ahead. Flown on, the fly came down 2 to 7 m behind the angler (01-rods-flytimings).
            stall = back ? 0 : 1 - Loaded;
        }
    }

    void Advance(float h, float pull)
    {
        Pay(h, pull);
        int n = Count;
        for (int i = 0; i < n; i++)
        {
            before[i] = at[i];
            var v = speed[i];
            var along = (i + 1 < n ? at[i + 1] : tip) - (i > 0 ? at[i - 1] : at[i]);
            along = along.sqrMagnitude > 1e-9f ? along.normalized : Vector3.up;
            float surface = Water[i];
            if (Sinks > 0 && i < Indicator) surface -= Sinks * (1 - i / (float)Indicator); // the nymph and its tippet hang below the indicator
            float wet = float.IsNaN(surface) ? 0 : Mathf.Clamp01((surface - at[i].y) / 0.02f + 0.5f);
            v.y -= Gravity * (Aloft * (1 - wet) - 0.9f * wet) * h; // a little lighter in the air than it is, which forgives a late stroke
            // Air holds a line across its length far more than along it; that keeps the loop up while it unrolls.
            // Air slows a piece by its breadth over its weight. The leader's nylon runs from half the line's breadth at the butt to 0.15 of it at the tippet,
            // and weighs (light) 0.8 to 0.12 of it: per weight it is held no more than the line. Held 1.25 to 2.75 times as hard, it lost the loop and
            // came down 1.75 m of 2.25 out past the line's end in a cast laid at the tug, and the line beside the fish (notebook, walk/495).
            float u = i / (float)LeaderPieces, s = Vector3.Dot(v, along), thick = 0.8f * (i < LeaderPieces ? Mathf.Lerp(0.15f, 0.5f, u) / Mathf.Lerp(0.12f, 0.8f, u) : 1);
            var across = v - along * s;
            if (i == 0) v /= 1 + 0.5f * v.magnitude * h;
            else v = along * (s / (1 + 0.012f * Mathf.Abs(s) * h)) + across / (1 + thick * across.magnitude * h);
            // The running leg of the loop keeps its speed: what a good caster does with his line hand.
            if (Casting && since is > 0.15f and < 1.6f && wet == 0)
            {
                // Line lying on the ground is torn up off it by the stroke towards the tip high above, from rest and more slowly: chained by three
                // passes a step, the pull of the tip did not reach 9 m of it; drawn level, it slid along the grass under the tip into the shallows
                // at the feet (07-rods-flytimings). This stands for that pull.
                bool land = float.IsNaN(Water[i]), down = land && at[i].y < Ground[i] + 0.02f, near = land && at[i].y < Ground[i] + 0.3f;
                float fast = Vector3.Dot(v, heading), aim = down ? 6 : Mathf.Lerp(9, 17, Loaded);
                // What the stroke drives goes along the stroke: the tip draws the running leg after it, and what swung across in it, from a
                // line lying off the aim or the leaned back cast, is taken out. Left in, it swung on through the turn and threw the fly a metre aside.
                if ((down || fast > 3) && Aim.sqrMagnitude > 0.5f) { var side = v - heading * fast; side.y = 0; v -= side * (1 - 1 / (1 + 6 * h)); }
                if ((down || fast > 3) && fast < aim) v += heading * ((aim - fast) * 5 * h * (Aim.sqrMagnitude > 0.5f ? Mathf.Lerp(0.2f, 1, Mathf.InverseLerp(0, 0.5f, Loaded)) : 1)); // a slack line the hand cannot drive (only for an aimed cast, where Loaded knows which side the line lies)
                // Drawn over the grass, it goes the way it is pulled, up to the tip, and leaves the ground: drawn level it skimmed the grass at
                // 12 m/s under the tip into the shallows at the feet (09-rods-flytimings).
                var toTip = tip - at[i];
                if (near && toTip.y > 0.3f) v = Vector3.Lerp(v, toTip.normalized * v.magnitude, 6 * h);
                else if (fast > 3) v.y /= 1 + 2.5f * h;
                // No turning of the running leg towards the aim: that drew the loop's front out of the plane the rod was swung in, and from the
                // eye loop, leg and tip crossed like a crumpled ribbon. The rod's plane is turned to the aim instead (Angler.PoseRod).
            }
            if (Casting && !Back && stall > 0 && since < 0.4f && Vector3.Dot(v, heading) < 0)
                v -= heading * (Vector3.Dot(v, heading) * (1 - 1 / (1 + 10 * stall * h)));
            if (wet > 0)
            {
                var still = v - Flow[i];
                still.y /= 1 + 30 * wet * h;
                float hold = 1 + (7 + 5 * new Vector2(still.x, still.z).magnitude) * wet * h;
                v = Flow[i] + new Vector3(still.x / hold, still.y, still.z / hold);
            }
            speed[i] = v = Vector3.ClampMagnitude(v, TopSpeed);
            at[i] += v * h;
        }
        if (Mouth is { } mouth) { at[0] = mouth - origin; speed[0] = Vector3.zero; }
        for (int pass = 0; pass < 3; pass++) { Hold(n, h, pass == 0); if (pass < 2) Bend(n); }
        for (int i = 0; i < n; i++)
        {
            bool lies = at[i].y < Ground[i];
            if (lies) at[i].y = Mathf.Min(Ground[i], at[i].y + 3 * h); // stones under it lift it, they do not throw it
            if (at[i].y < BodyTop)
            {
                var off = at[i] + origin - Body;
                off.y = 0;
                const float round = 0.26f;
                if (off.sqrMagnitude < round * round) at[i] += (off.sqrMagnitude > 1e-6f ? off.normalized : Vector3.right) * (round - off.magnitude);
            }
            speed[i] = (at[i] - before[i]) / h;
            // Grass and stones hold it by its weight, not by its speed: drawn, it slides against a rub of some 0.4 g. Held back by its speed
            // (1 + 8h a step) a line dropped behind could not be drawn off by a late forward cast and the fly came down at the feet (01-rods-flytimings).
            if (lies)
            {
                var flat = new Vector3(speed[i].x, 0, speed[i].z);
                float fast = flat.magnitude;
                if (fast > 1e-5f) speed[i] -= flat * (Mathf.Min(fast, 4 * h) / fast);
            }
        }
    }

    /// Line let out at the tip while the loop pulls at it, or taken in.
    void Pay(float h, float pull)
    {
        // The line lying ready has to be set going by the pull of the loop, against the rub in the rings.
        if (pull > 0) Shoot = pending = 0; // the hand has closed on the line: what the cast had not yet shot ran out again as fast as it was stripped in
        running = Shoot > 0 ? Mathf.Clamp(running + ((Tension - Rub) / Ready - running * 1.2f) * h, 0, 14) : 0;
        float gone = Mathf.Min(running * h, Mathf.Min(Shoot, Mathf.Max(0, Furthest - Length)));
        last += gone;
        Shoot -= gone;
        if (haul > 0) { float took = Mathf.Min(haul, 14 * h); haul -= took; last -= took; }
        if (!Casting && feed > 0 && Tension > 0.035f && pull <= 0 && Wet)
        {
            float given = Mathf.Min(0.6f * h, Most - Length);
            feed -= given;
            last += given;
        }
        last = Mathf.Max(last - Mathf.Min(pull * h, Length - Least), 0.02f);
        while (last > Piece * 1.5f && Count < Room)
        {
            float t = Piece / last;
            at[Count] = before[Count] = Vector3.Lerp(at[Count - 1], tip, t);
            speed[Count] = speed[Count - 1];
            (Water[Count], Ground[Count], Flow[Count]) = (Water[Count - 1], Ground[Count - 1], Flow[Count - 1]);
            Count++;
            last -= Piece;
        }
        while (last < Piece * 0.5f && Count > 4) { Count--; last += Piece; }
    }

    /// A fly line is a plastic tube of a millimetre and more: it turns no tighter than a hand's breadth. Each joint of the line opens to 90 degrees
    /// off straight at most, so a turn right over takes two pieces, some 15 cm round. The loop's front folded in one joint, 7 cm round, its legs
    /// 15 cm apart a metre behind it (Logs/tackle-edit/17-rods-flyaim). The leader, thin nylon, is left free. Lengths are put right by the Hold
    /// after it. At 60 degrees and at 30 the loop grew and coiled in knots and the fly came down 4 to 9 degrees off the aim (11-, 12-rods-flyaim).
    void Bend(int n)
    {
        const float Open = 0.707f; // cos 45 degrees: the ends of two pieces 90 degrees off straight stand (a + b) cos 45 apart
        for (int i = LeaderPieces; i < n; i++)
        {
            bool atTip = i + 1 >= n;
            var gap = (atTip ? tip : at[i + 1]) - at[i - 1];
            float size = gap.magnitude, least = (Piece + (atTip ? last : Piece)) * Open;
            float wa = light[i - 1], wb = atTip ? 0 : light[i + 1];
            if (size >= least || size < 1e-5f || wa + wb <= 0) continue;
            var push = gap * ((least - size) / (size * (wa + wb)));
            at[i - 1] -= push * wa;
            if (!atTip) at[i + 1] += push * wb;
        }
    }

    /// All lengths at once: in a chain each piece only touches its two neighbours, so this is one sweep up and one down.
    void Hold(int n, float h, bool first)
    {
        for (int i = 0; i < n; i++)
        {
            var gap = (i + 1 < n ? at[i + 1] : tip) - at[i];
            float size = Mathf.Max(gap.magnitude, 1e-6f);
            way[i] = gap / size;
            b[i] = light[i] + (i + 1 < n ? light[i + 1] : 0);
            d[i] = size - (i + 1 < n ? Piece : last);
            if (i > 0) a[i] = c[i - 1] = -light[i] * Vector3.Dot(way[i - 1], way[i]);
        }
        for (int i = 1; i < n; i++)
        {
            float m = a[i] / b[i - 1];
            b[i] -= m * c[i - 1];
            d[i] -= m * d[i - 1];
        }
        for (int i = n - 1; i >= 0; i--) d[i] = (d[i] - (i + 1 < n ? c[i] * d[i + 1] : 0)) / b[i];
        for (int i = 0; i < n; i++) at[i] += (way[i] * d[i] - (i > 0 ? way[i - 1] * d[i - 1] : Vector3.zero)) * light[i];
        if (first) Tension = Mathf.Lerp(Tension, Mathf.Clamp(d[n - 1] / (h * h), 0, 12), 0.12f);
    }

    void Show(float alpha)
    {
        for (int i = 0; i < Count; i++) Points[i] = origin + Vector3.Lerp(before[i], at[i], alpha);
        FlySpeed = speed[0];
    }
}
