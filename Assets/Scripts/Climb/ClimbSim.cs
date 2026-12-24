using System;
using System.Collections.Generic;
using UnityEngine;

public enum ClimbState { OnWall, Falling, OnRope, Mantling, Standing, Dead }

public enum ClimbEvent
{
    Grab, Step, LetGo,
    Slip,        // a hand or foot comes off by itself
    Breath,      // one breath in, harder with effort
    PitonStrike, PitonSet, PitonRipped, PitonPulled,
    NoPiton,     // the rack is empty
    RopeCaught,
    Bump,        // the body hits rock
}

public enum LimbState { Free, Reaching, Closing, Planted }

/// One hand or foot and what it is doing. Hands are 0 (left) and 1 (right), feet 2 and 3.
public class Limb
{
    public LimbState State;
    public Hold Hold, Last;
    public Vector3 At, Before, Velocity, From;
    public float Time, Load, Strain, Strength = 1, Slip; // Strain is load over what the hold and the grip can take
    public float Spent; // 0 to 1: a hand with no strength left opens
    public bool Rests; // a hand whose strength comes back where it hangs
    public bool Placed; // a foot the player put there
    public bool On => State == LimbState.Planted;
}

public struct ClimbInput
{
    public Vector3 Eye, Look;
    public bool Left, Right; // held: that limb reaches for what is looked at; let go: it grabs
    public bool Feet;        // Left and Right mean feet
    public bool Piton;       // held: a hand drives a piton into what is looked at, or takes out the one looked at
    public bool Let;         // let go of everything
    public float Lean, Rise; // -1 to 1
}

/// A body on a wall: limbs on holds, weight shared between them, grip, pitons, rope and falls. No drawing and no keys.
/// Runs in fixed steps, so the frame rate does not change what happens.
public class ClimbSim
{
    public const float Stand = 0.95f, ShoulderUp = 0.46f, ShoulderSide = 0.19f, HipSide = 0.1f, EyeUp = 0.7f; // from the hips
    public const float ArmReach = 0.68f, LegReach = 0.9f, DeadlyDrop = 7, StumbleDrop = 2.2f;
    public const int Rack = 6; // all the pitons there are
    const float H = 1 / 120f, Mass = 72, Weight = Mass * 9.81f, RopeStiffness = 22000, Gap = 0.3f;

    public class Piton { public Vector3 Point, Out; public float Strength; }
    public struct Turn { public Vector3 At; public Piton Piton; } // where the rope changes direction: at a piton, or over an edge when Piton is null

    public event Action<ClimbEvent, Vector3, float> Happened;

    public readonly Limb[] Limbs = { new(), new(), new(), new() };
    public readonly List<Piton> Pitons = new(); // the rope runs through these, last one nearest the climber
    public readonly List<Piton> Left = new();   // still in the rock from earlier, without the rope
    public readonly List<Turn> Rope = new();    // the whole way of the rope, from the first piton to the last turn before the climber
    public int Carried = Rack;
    public Vector3 Push; // wind on the body, in newtons
    public ClimbState State { get; private set; } = ClimbState.Standing;
    public Vector3 Hips => Vector3.Lerp(before, hips, blend);
    public Vector3 Out { get; private set; } = Vector3.back;
    public Vector3 Right => Vector3.Cross(Vector3.up, -Out);
    public Vector3 Velocity { get; private set; }
    public Vector3 StandAt { get; private set; } // feet, when Standing
    public float Drop { get; private set; }      // height whose fall equals the last impact
    public float Effort { get; private set; }    // 0 calm, 1 at the limit
    public float Unbalance { get; private set; }
    public float RopeLength { get; private set; } // from the last turn to the climber
    public float RopeTension { get; private set; }
    public int PitonHand { get; private set; } = -1;
    public float PitonDepth { get; private set; }
    public Hold PitonSpot { get; private set; }
    public Piton Pulled { get; private set; } // the one being taken out
    public Vector3 LimbAt(int i) => Vector3.Lerp(Limbs[i].Before, Limbs[i].At, blend);

    /// 0 to 1: warm hands recover faster.
    public float Warm;

    Vector3 hips, before, speed, mantleFrom, mantleTo;
    float fellFrom;
    float headBack; // how far the head keeps back, to see the rock
    float tilt; // how far the shoulders lean in over the hips, so that a belly of rock does not keep the hands off what lies above it
    float blend, ahead, breath, off, clock, calm, rising;
    bool refused;
    ClimbInput input;

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
    static float Side(int limb) => (limb & 1) == 0 ? -1 : 1;
    public Vector3 Shoulder(int hand, Vector3 at) => at + Vector3.up * ShoulderUp - Out * tilt + Right * (Side(hand) * ShoulderSide);
    public Vector3 Eye => Hips + Vector3.up * EyeUp + Out * headBack;
    public Vector3 Hip(int foot, Vector3 at) => at + Right * (Side(foot) * HipSide);
    void Tell(ClimbEvent e, Vector3 at, float strength) => Happened?.Invoke(e, at, strength);

    /// From standing or hanging on the rope: both hands to the best holds around what is looked at. False if there are none.
    public bool Begin(Vector3 atHips, Vector3 eye, Vector3 look)
    {
        if (!Physics.SphereCast(eye, 0.05f, look, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y > 0.8f) return false;
        var back = Holds.Flat(-look, Vector3.back);
        var facing = Wall(hit.point, back);
        var right = Vector3.Cross(Vector3.up, -facing);
        var middle = hit.point;
        middle.y = Mathf.Clamp(middle.y, atHips.y + 0.3f, atHips.y + 0.95f);
        // The best hold near the aim, then the best one for the other hand to either side of it.
        Hold At(Vector3 near, float radius)
        {
            near.y = Mathf.Clamp(near.y, atHips.y + 0.3f, atHips.y + 0.95f);
            if (Physics.Raycast(near + facing * 0.6f, -facing, out var wall, 1.6f, ~0, QueryTriggerInteraction.Ignore)) near = wall.point;
            return Holds.Best(near, facing, HoldUse.Hand, radius);
        }
        var first = At(middle, 0.3f);
        if (!first.Found) return false;
        var found = new Hold[2];
        float other = 0;
        for (int i = 0; i < 2; i++)
        {
            var second = At(first.Point + right * (Side(i) * 0.38f), 0.18f);
            if (second.Quality <= other || Side(i) * Vector3.Dot(second.Point - first.Point, right) < 0.18f) continue;
            other = second.Quality;
            found[i] = second;
            found[1 - i] = first;
        }
        if (!found[0].Found) found[Vector3.Dot(first.Point - atHips, right) < 0 ? 0 : 1] = first;

        Out = facing;
        hips = before = atHips;
        speed = Vector3.zero;
        off = rising = clock = tilt = headBack = 0;
        PitonHand = -1;
        State = ClimbState.OnWall;
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            l.State = LimbState.Free;
            l.Slip = 0; l.Placed = false; l.Last = default; l.Velocity = Vector3.zero;
            l.At = l.Before = i < 2 ? Shoulder(i, hips) - Vector3.up * 0.45f + facing * -0.2f : Hip(i, hips) - Vector3.up * (Stand - 0.06f);
            if (i < 2 && found[i].Found) Close(l, found[i]);
        }
        return true;
    }

    /// Which way a metre of wall faces, without its bumps.
    static Vector3 Wall(Vector3 at, Vector3 outward)
    {
        var right = Vector3.Cross(Vector3.up, -outward);
        var sum = outward;
        for (int i = 0; i < 9; i++)
        {
            var from = at + right * ((i % 3 - 1) * 0.35f) + Vector3.up * ((i / 3 - 1) * 0.35f) + outward * 0.6f;
            if (Physics.Raycast(from, -outward, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore)) sum += Holds.Flat(hit.normal, Vector3.zero);
        }
        return Holds.Flat(sum, outward);
    }

    void Close(Limb l, Hold hold) { l.Hold = hold; l.State = LimbState.Closing; l.From = l.At; l.Time = 0; }

    public void Tick(float dt, ClimbInput now)
    {
        // A new aim is read once per frame; everything after it runs in fixed steps.
        input = now;
        if (State == ClimbState.OnWall) Aim();
        Wrap();
        ahead += Mathf.Min(dt, 0.1f);
        while (ahead >= H && State != ClimbState.Standing && State != ClimbState.Dead)
        {
            ahead -= H;
            before = hips;
            foreach (var l in Limbs) l.Before = l.At;
            Step();
        }
        blend = State == ClimbState.Standing || State == ClimbState.Dead ? 1 : ahead / H;
        Velocity = speed;
    }

    /// Strength comes back while standing somewhere safe.
    public void Rest(float dt) { foreach (var l in Limbs) l.Strength = Mathf.Min(1, l.Strength + dt / 18 * (1 + Warm)); Effort = Mathf.MoveTowards(Effort, 0, dt / 6); }

    void Step()
    {
        clock += H;
        switch (State)
        {
            case ClimbState.OnWall: OnWall(); break;
            case ClimbState.Mantling: Mantle(); break;
            default: Fly(); break;
        }
        float rate = Mathf.Lerp(0.22f, 0.75f, Effort);
        if ((breath += rate * H) >= 1) { breath -= 1; Tell(ClimbEvent.Breath, hips + Vector3.up * EyeUp, Effort); }
    }

    /// 0 to 1 through one breath, for moving the view with it.
    public float BreathPhase => breath;

    // ---- limbs ----

    void Aim()
    {
        if (input.Let) { if (!StepOff()) Fall(); return; } // a fall that starts with the feet in the ground goes through it
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            if (i == PitonHand) continue;
            bool held = (Side(i) < 0 ? input.Left : input.Right) && input.Feet == i >= 2;
            if (held && l.State != LimbState.Reaching && l.State != LimbState.Closing && PitonHand < 0)
            {
                if (l.On) { l.Last = l.Hold; Tell(ClimbEvent.LetGo, l.At, 0); }
                l.State = LimbState.Reaching;
                l.Time = 0;
                l.Hold = default;
            }
            if (l.State != LimbState.Reaching) continue;
            if (held) { if (Look(i < 2 ? HoldUse.Hand : HoldUse.Foot, i, out var hold)) l.Hold = hold; }
            else Let(l, i);
        }
        Drive();
    }

    /// The reaching button is up: grab what was found, or go back.
    void Let(Limb l, int i)
    {
        if (l.Hold.Found) { l.Placed = i >= 2; Close(l, l.Hold); }
        else if (l.Last.Found) Close(l, l.Last);
        else l.State = LimbState.Free;
    }

    /// What a hand would take where the eyes rest: the one held out, or else the one on that side.
    public bool Seek(out Hold hold, out bool far)
    {
        int hand = Limbs[0].State == LimbState.Reaching ? 0 : Limbs[1].State == LimbState.Reaching || Vector3.Dot(input.Look, Right) > Vector3.Dot((Limbs[0].At + Limbs[1].At) / 2 - input.Eye, Right) ? 1 : 0;
        bool found = Look(HoldUse.Hand, hand, out hold);
        far = found && Vector3.Distance(Shoulder(hand, hips), hold.Point) > ArmReach + 0.05f;
        for (int i = 0; i < 2; i++) found &= !Limbs[i].On || Vector3.Distance(hold.Point, Limbs[i].At) > 0.11f; // a hand is there
        return found;
    }

    bool Look(HoldUse use, int limb, out Hold hold)
    {
        hold = default;
        if (!Physics.SphereCast(input.Eye, 0.02f, input.Look, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore)) return false;
        var outward = Vector3.Dot(hit.normal, Out) > 0.3f ? hit.normal + Out : Out;
        hold = Holds.Best(hit.point, outward, use, use == HoldUse.Piton ? 0.1f : 0.14f);
        // Two hands do not fit on one spot. With their thumbs they need 16 cm to lie side by side: a little further out on its own side there may be room.
        float Room(Hold h) => limb < 2 && use == HoldUse.Hand && Limbs[1 - limb].On ? Vector3.Distance(h.Point, Limbs[1 - limb].At) : 1;
        if (hold.Found && Room(hold) < 0.16f)
        {
            var aside = Holds.Best(hit.point + Right * (Side(limb) * 0.08f), outward, use, 0.1f);
            if (aside.Found && Room(aside) > Room(hold)) hold = aside;
        }
        return hold.Found && Room(hold) >= 0.11f;
    }

    /// The piton in the middle of the view, if a hand could get at it from here.
    public Piton Seen(Vector3 eye, Vector3 look)
    {
        Piton best = null;
        float near = 0.12f;
        foreach (var list in new[] { Pitons, Left })
            foreach (var p in list)
            {
                var to = p.Point - eye;
                float aside = Vector3.Cross(look.normalized, to).magnitude;
                if (aside < near && Vector3.Dot(to, look) > 0 && to.magnitude < 1.5f) { near = aside; best = p; }
            }
        return best;
    }

    void Drive()
    {
        if (PitonHand >= 0) { if (!input.Piton && Limbs[PitonHand].Time < Struck) EndPiton(); return; }
        if (!input.Piton) { refused = false; return; }
        if (refused || !Limbs[0].On || !Limbs[1].On) return;
        Pulled = Seen(input.Eye, input.Look);
        Hold spot;
        if (Pulled != null) spot = new Hold { Point = Pulled.Point - Pulled.Out * 0.02f, Normal = Pulled.Out, Out = Pulled.Out, Quality = 1 };
        else if (Carried == 0) { refused = true; Tell(ClimbEvent.NoPiton, hips, 0); return; }
        else if (!Look(HoldUse.Piton, 0, out spot)) return;
        // The hand with less to carry lets go, if it can reach.
        int hand = Limbs[0].Load < Limbs[1].Load ? 0 : 1;
        if (Vector3.Distance(Shoulder(hand, hips), spot.Point) > ArmReach + 0.15f) hand = 1 - hand;
        if (Vector3.Distance(Shoulder(hand, hips), spot.Point) > ArmReach + 0.15f) return;
        PitonHand = hand;
        PitonSpot = spot;
        PitonDepth = Pulled != null ? 1 : 0;
        var l = Limbs[hand];
        l.Last = l.Hold;
        l.Hold = spot;
        l.Hold.Point += spot.Out * 0.13f;
        l.State = LimbState.Reaching;
        l.Time = 0;
    }

    void EndPiton()
    {
        var l = Limbs[PitonHand];
        PitonHand = -1;
        Pulled = null;
        refused = true; // one press, one piton
        Close(l, l.Last);
    }

    /// Out of the rock and back on the belt.
    public void Take(Piton p)
    {
        Tell(ClimbEvent.PitonPulled, p.Point, 1);
        Carried = Mathf.Min(Rack, Carried + 1);
        Left.Remove(p);
        Unclip(p);
    }

    /// The rope no longer runs through this one.
    void Unclip(Piton p)
    {
        bool last = Pitons.Count > 0 && Pitons[^1] == p;
        if (!Pitons.Remove(p)) return;
        if (!last) { Rope.RemoveAll(t => t.Piton == p); return; }
        // Everything back to the piton before it is free rope now.
        while (Rope.Count > 0 && (Rope[^1].Piton == null || Rope[^1].Piton == p))
        {
            if (Rope.Count > 1) RopeLength += Vector3.Distance(Rope[^1].At, Rope[^2].At);
            Rope.RemoveAt(Rope.Count - 1);
        }
    }

    static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, ~0, QueryTriggerInteraction.Ignore) && !Physics.Linecast(b, a, ~0, QueryTriggerInteraction.Ignore);

    /// Lays the last stretch of rope over an edge that has come between, and lifts it off again.
    void Wrap()
    {
        if (Pitons.Count == 0) { Rope.Clear(); return; }
        if (State is not (ClimbState.OnWall or ClimbState.Falling or ClimbState.OnRope)) return;
        // From a little off the body, or every lump under the belly would count.
        var tip = hips + Out * 0.1f;
        while (Rope.Count > 1 && Rope[^1].Piton == null && Clear(Rope[^2].At, tip))
        {
            RopeLength += Vector3.Distance(Rope[^1].At, Rope[^2].At);
            Rope.RemoveAt(Rope.Count - 1);
        }
        var last = Rope[^1].At;
        if (Rope.Count > 40 || !Physics.Linecast(last, tip, out var a, ~0, QueryTriggerInteraction.Ignore) || !Physics.Linecast(tip, last, out var b, ~0, QueryTriggerInteraction.Ignore)) return;
        var off = (a.normal + b.normal + Out * 0.5f).normalized;
        for (float k = 0.02f; k < 1; k += 0.03f)
        {
            var over = (a.point + b.point) / 2 + off * k;
            if (!Clear(last, over) || !Clear(over, tip)) continue;
            if (Vector3.Distance(over, last) < 0.08f) return;
            RopeLength = Mathf.Max(0.3f, RopeLength - Vector3.Distance(over, last));
            Rope.Add(new Turn { At = over });
            return;
        }
    }

    void MoveLimbs()
    {
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            l.Time += H;
            var root = i < 2 ? Shoulder(i, hips) : Hip(i, hips);
            float reach = i < 2 ? ArmReach : LegReach;
            if (l.State == LimbState.Planted)
            {
                // A failing grip creeps before it goes.
                l.At = l.Hold.Point + Vector3.down * (0.018f * l.Slip);
                continue;
            }
            if (l.State == LimbState.Free)
            {
                var hang = root + (i < 2 ? new Vector3(0, -0.42f, 0) - Out * 0.12f : new Vector3(0, -0.8f, 0) + Out * 0.02f);
                // Hanging, both hands hold the rope above the harness.
                bool rope = i < 2 && State == ClimbState.OnRope && Pitons.Count > 0;
                if (rope) hang = hips + Vector3.up * 0.04f - Out * 0.13f + (Rope[^1].At - hips).normalized * (0.34f + 0.16f * i);
                Follow(l, hang, rope ? 16 : 7);
                continue;
            }
            if (i == PitonHand) { PitonWork(l); continue; }
            if (l.State == LimbState.Closing)
            {
                // An arc: off the rock, across, and onto it from outside.
                float length = Vector3.Distance(l.From, l.Hold.Point), t = l.Time / ((i < 2 ? 0.16f : 0.26f) + length * 0.45f), u = Ease(t);
                var to = l.Hold.Point;
                l.At = Vector3.Lerp(l.From, to, u) + Out * (Mathf.Sin(u * Mathf.PI) * Mathf.Min(0.12f, length * 0.35f));
                var arm = l.At - root;
                if (arm.magnitude > reach) l.At = root + arm.normalized * reach;
                if (t < 1) continue;
                if (Vector3.Distance(l.At, to) < 0.012f)
                {
                    l.State = LimbState.Planted;
                    l.At = to;
                    l.Slip = 0;
                    Tell(i < 2 ? ClimbEvent.Grab : ClimbEvent.Step, to, l.Hold.Quality);
                }
                else if (i >= 2 && !l.Placed) { l.State = LimbState.Free; l.Time = 0.3f; }
                else if (l.Time > 1.3f)
                {
                    // Too far after all.
                    bool back = l.Last.Found && l.Hold.Point != l.Last.Point && Vector3.Distance(root, l.Last.Point) < reach;
                    if (back) Close(l, l.Last); else l.State = LimbState.Free;
                }
                continue;
            }
            // Hovering just off the hold that is looked at, or feeling along the line of sight.
            Vector3 want = l.Hold.Found ? l.Hold.Point + Out * 0.06f : root + input.Look.normalized * (reach * 0.8f) + Out * 0.05f;
            float away = Vector3.Distance(want, l.At);
            want += Out * Mathf.Min(0.1f, away * 0.4f);
            var stretch = want - root;
            if (stretch.magnitude > reach) want = root + stretch.normalized * reach;
            Follow(l, want, 11);
        }
    }

    static void Follow(Limb l, Vector3 want, float quick)
    {
        l.Velocity += ((want - l.At) * quick * quick - l.Velocity * 2 * quick) * H;
        l.At += l.Velocity * H;
    }

    /// The piton is set into the crack by hand, the hatchet taken from the belt, five blows, and the hatchet put back.
    public const float Placed = 0.4f, Fetched = 0.9f, Beat = 0.42f, Struck = Fetched + Blows * Beat, Stowed = Struck + 0.35f;
    const int Blows = 5;

    void PitonWork(Limb l)
    {
        Follow(l, PitonSpot.Point + Out * (0.13f * (1 - PitonDepth) + 0.03f), 12);
        if (l.Time > Stowed) { EndPiton(); return; }
        int done = Mathf.FloorToInt((l.Time - Fetched) / Beat);
        if (done < 1 || done > Blows || Mathf.FloorToInt((l.Time - H - Fetched) / Beat) >= done) return;
        float part = done / (float)Blows;
        PitonDepth = Pulled != null ? 1 - part : part;
        Tell(ClimbEvent.PitonStrike, PitonSpot.Point, PitonSpot.Quality);
        if (done < Blows) return;
        if (Pulled != null) Take(Pulled);
        else Place(PitonSpot);
    }

    /// Puts a piton in and the rope through it.
    public void Place(Hold spot)
    {
        var p = new Piton { Point = spot.Point + spot.Out * 0.02f, Out = spot.Out, Strength = Mathf.Lerp(1200, 14000, spot.Quality) };
        Carried--;
        Pitons.Add(p);
        Rope.Add(new Turn { At = p.Point + p.Out * 0.04f, Piton = p });
        Slack();
        Tell(ClimbEvent.PitonSet, spot.Point, spot.Quality);
    }

    /// On the wall the rope is paid out as needed.
    void Slack() => RopeLength = Mathf.Max(0.6f, Vector3.Distance(Rope[^1].At, hips) + 0.25f);

    /// Feet look after themselves: the one worst placed for where the body is going moves first, one at a time.
    void MoveFeet(Vector3 goal)
    {
        if (Limbs[2].State == LimbState.Closing || Limbs[3].State == LimbState.Closing || PitonHand >= 0) return;
        int worst = -1;
        float most = 1;
        for (int i = 2; i < 4; i++)
        {
            var l = Limbs[i];
            if (l.State == LimbState.Reaching || l.State == LimbState.Free && l.Time < 0.35f) continue;
            var d = l.At - Ideal(i, goal);
            float bad = l.On ? Mathf.Max(Mathf.Abs(d.y) / 0.27f, Mathf.Abs(Vector3.Dot(d, Right)) / 0.21f) : 3;
            // A foot put there by the player stays until the leg cannot keep it.
            if (l.On && l.Placed) bad = Vector3.Distance(Hip(i, goal), l.At) > LegReach || l.At.y > goal.y - 0.3f ? 2 : 0;
            if (l.On && l.Slip > 0.5f) bad += 1;
            if (bad > most) { most = bad; worst = i; }
        }
        if (worst < 0) return;
        var foot = Limbs[worst];
        var near = Ideal(worst, goal);
        if (Physics.Raycast(near + Out * 0.7f, -Out, out var wall, 1.7f, ~0, QueryTriggerInteraction.Ignore)) near = wall.point;
        var hold = Holds.Best(near, Out, HoldUse.Foot, 0.28f);
        // Not onto or across the other foot.
        bool Crowds(Hold h) => Limbs[5 - worst].On && Side(worst) * Vector3.Dot(h.Point - Limbs[5 - worst].At, Right) < 0.12f;
        if (hold.Found && Crowds(hold)) hold = Holds.Best(near + Right * (Side(worst) * 0.06f), Out, HoldUse.Foot, 0.15f);
        foot.Time = 0;
        if (!hold.Found || Vector3.Distance(Hip(worst, hips), hold.Point) > LegReach - 0.02f || foot.On && Vector3.Distance(hold.Point, foot.At) < 0.06f) return;
        foot.Placed = false;
        foot.Last = default;
        Close(foot, hold);
    }

    Vector3 Ideal(int foot, Vector3 goal) => goal + Right * (Side(foot) * 0.19f) - Vector3.up * 0.7f - Out * 0.2f;

    // ---- body ----

    void OnWall()
    {
        Vector3 hands = Vector3.zero, feet = Vector3.zero;
        int handCount = 0, footCount = 0;
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            if (!l.On && l.State != LimbState.Closing) continue;
            if (i < 2) { hands += l.Hold.Point; handCount++; } else { feet += l.Hold.Point; footCount++; }
        }
        if (handCount + footCount == 0) { Fall(); return; }
        Out = Holds.Flat(Vector3.Lerp(Out, Wall(hips + Vector3.up * 0.3f - Out * Gap, Out), 1 - Mathf.Exp(-2 * H)), Out);

        // Where the hips want to be: under the hands, over the feet, close to the rock.
        var goal = hips;
        if (handCount > 0) hands /= handCount;
        if (footCount > 0) feet /= footCount;
        goal.y = handCount > 0 ? hands.y - ShoulderUp - 0.2f : hips.y;
        if (footCount > 0) goal.y = Mathf.Min(goal.y, feet.y + 0.84f);
        goal.y += input.Rise * (input.Rise > 0 ? 0.42f : 0.3f);
        var level = handCount == 0 ? feet : footCount == 0 ? hands : Vector3.Lerp(feet, hands, 0.45f);
        goal += Right * (Vector3.Dot(level - hips, Right) + input.Lean * 0.26f);
        // Weight goes over the foot that stays before the other lifts.
        for (int i = 2; i < 4; i++) if (Limbs[i].State == LimbState.Closing) goal -= Right * (Side(i) * 0.07f);

        for (int i = 0; i < 2; i++)
        {
            var l = Limbs[i];
            if (l.On || l.State == LimbState.Free || !l.Hold.Found) continue;
            // The body goes along with a reach instead of hanging back.
            var far = l.Hold.Point - Shoulder(i, goal);
            float lack = far.magnitude - (ArmReach - 0.05f);
            if (lack > 0) goal += far.normalized * lack;
        }
        float wall = Clearance(goal, 0, 2), chest = Clearance(goal, 2, 4), lean = Mathf.Clamp(chest - wall, -0.12f, 0.3f);
        wall = Mathf.Min(wall, chest + 0.12f); // only a roof at the chest pushes the hips out
        tilt = Mathf.Lerp(tilt, lean, 1 - Mathf.Exp(-5 * H));
        float sight = Physics.SphereCast(hips + Vector3.up * EyeUp + Out * 0.6f, 0.12f, -Out, out var brow, 1.5f, ~0, QueryTriggerInteraction.Ignore) ? brow.distance + 0.12f - 0.6f : 0.9f;
        headBack = Mathf.Lerp(headBack, Mathf.Clamp(0.45f - sight, -0.2f, 0.2f - tilt), 1 - Mathf.Exp(-4 * H));
        goal += Out * (Gap + (input.Rise < 0 ? 0.08f : 0) - wall);
        MoveFeet(goal);
        goal = Within(goal, 5, 0.97f);

        const float quick = 6.5f;
        speed += ((goal - hips) * quick * quick - speed * 2 * quick) * H;
        hips += speed * H;
        var held = Within(hips, 3, 1);
        speed += (held - hips) / H * 0.2f;
        hips = held;
        float gap = Mathf.Min(Clearance(hips, 0, 2), Clearance(hips, 2, 4) + tilt);
        if (gap < Gap - 0.08f) hips += Out * (Gap - 0.08f - gap);

        MoveLimbs();
        Carry();
        if (State == ClimbState.OnWall) TryTop(handCount);

        if (Pitons.Count > 0) Slack();
    }

    /// Keeps planted hands and feet within the length of arms and legs.
    Vector3 Within(Vector3 at, int passes, float share)
    {
        for (int k = 0; k < passes; k++)
            for (int i = 0; i < 4; i++)
            {
                // A foot on its way counts too: the body rises once it stands.
                if (!Limbs[i].On && (i < 2 || Limbs[i].State != LimbState.Closing)) continue;
                var limb = Limbs[i].Hold.Point - (i < 2 ? Shoulder(i, at) : Hip(i, at));
                float over = limb.magnitude - (i < 2 ? ArmReach : LegReach) * share;
                if (over > 0) at += limb.normalized * over;
            }
        return at;
    }

    /// Distance from the line of the body to the rock in front of it, at its nearest; hips are 0 and 1, the chest 2 and 3.
    float Clearance(Vector3 at, int from = 0, int to = 4)
    {
        float least = 0.9f;
        for (int i = from; i < to; i++)
            if (Physics.SphereCast(at + Vector3.up * (-0.15f + i * 0.3f) + Out * 0.5f, 0.06f, -Out, out var hit, 1.4f, ~0, QueryTriggerInteraction.Ignore))
                least = Mathf.Min(least, hit.distance + 0.06f - 0.5f);
        return least;
    }

    // ---- loads ----

    readonly float[,] system = new float[6, 7];
    readonly Vector3[] forces = new Vector3[4];
    readonly float[] share = new float[4];

    /// Shares the weight between hands and feet so that nothing falls or turns, then sees what each can take.
    void Carry()
    {
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            share[i] = !l.On ? 0 : i < 2 ? 0.15f + l.Hold.Quality * 0.6f : 1 + 3 * l.Hold.Quality;
        }
        Vector3 force = default, turn = default;
        for (int pass = 0; pass < 5; pass++)
        {
            Solve(out force, out turn);
            for (int i = 0; i < 4; i++)
            {
                var l = Limbs[i];
                forces[i] = share[i] * (force + Vector3.Cross(turn, l.Hold.Point - hips));
                l.Load = forces[i].magnitude;
                l.Strain = l.On ? i < 2 ? HandStrain(l, forces[i]) : FootStrain(l, forces[i]) : 0;
                // What one limb cannot hold goes to the others.
                if (pass < 4 && l.Strain > 0.9f) share[i] *= i < 2 && Vector3.Dot(forces[i], l.Hold.Normal) > 0 ? 0.8f : 0.5f;
            }
        }
        // What the joints have to hold by stiffness alone.
        Unbalance = turn.magnitude * Stiff / 130;

        float hardest = 0;
        int hands = 0;
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            if (i < 2)
            {
                float bent = 1.5f - 0.8f * Mathf.InverseLerp(0.4f, ArmReach * 0.97f, Vector3.Distance(Shoulder(i, hips), l.At));
                // Whether it rests goes by the load itself, as a fresh hand feels it: measured against the grip it has left, a weak hand tired on every edge, however deep, until it opened.
                float ease = input.Rise == 0 && Limbs[0].On && Limbs[1].On ? 0.4f : 0.32f, fresh = l.Strain * Grip(l.Strength, l.Spent);
                l.Rests = fresh <= ease;
                if (!l.Rests) l.Strength -= Mathf.Pow(Mathf.Min(l.Strain, 1.6f), 1.6f) * bent / 19 * H;
                else l.Strength += (1 - fresh / ease) * 0.09f * (1 + Warm) * H;
                l.Strength = Mathf.Clamp01(l.Strength);
                l.Spent = Spend(l.Spent, l.Strength, H);
                hardest = Mathf.Max(hardest, l.Strain * 0.8f, 0.9f * (1 - l.Strength));
                if (l.On) hands++;
            }
            if (!l.On) continue;
            l.Slip = Mathf.Clamp01(l.Slip + (l.Strain > 1 ? Mathf.Min(l.Strain - 1 + 0.15f, 1.5f) * 1.3f : -1.5f) * H);
            if (l.Slip < 1) continue;
            l.State = LimbState.Free;
            l.Time = 0;
            l.Placed = false;
            l.Velocity = Vector3.down;
            Tell(ClimbEvent.Slip, l.At, i < 2 ? 1 : 0.5f);
        }
        Effort = Mathf.MoveTowards(Effort, Mathf.Clamp01(hardest), H / (hardest > Effort ? 1.5f : 5));
        off = hands == 0 && Unbalance > 1 ? off + H : 0;
        if (off > 0.3f) Fall();
    }

    const float Stiff = 0.06f;

    /// Least total effort that balances weight and turning: one force and one turning value shared by all contacts.
    void Solve(out Vector3 force, out Vector3 turn)
    {
        Array.Clear(system, 0, system.Length);
        for (int i = 0; i < 4; i++)
        {
            if (share[i] == 0) continue;
            float w = share[i];
            var r = Limbs[i].Hold.Point - hips;
            for (int k = 0; k < 3; k++)
            {
                // Column k for a unit force value, column k + 3 for a unit turning value.
                Vector3 axis = default; axis[k] = 1;
                Vector3 f = w * Vector3.Cross(axis, r), t = w * Vector3.Cross(r, axis), tt = Vector3.Cross(r, f);
                system[k, k] += w;
                for (int a = 0; a < 3; a++) { system[a + 3, k] += t[a]; system[a, k + 3] += f[a]; system[a + 3, k + 3] += tt[a]; }
            }
        }
        for (int k = 0; k < 3; k++) { system[k, k] += 1e-4f; system[k + 3, k + 3] += Stiff; }
        for (int k = 0; k < 3; k++) system[k, 6] = (k == 1 ? Weight : 0) - Push[k];
        for (int c = 0; c < 6; c++)
        {
            int p = c;
            for (int r = c + 1; r < 6; r++) if (Mathf.Abs(system[r, c]) > Mathf.Abs(system[p, c])) p = r;
            for (int k = c; k < 7; k++) (system[c, k], system[p, k]) = (system[p, k], system[c, k]);
            for (int r = 0; r < 6; r++)
            {
                if (r == c) continue;
                float m = system[r, c] / system[c, c];
                for (int k = c; k < 7; k++) system[r, k] -= m * system[c, k];
            }
        }
        force = new Vector3(system[0, 6] / system[0, 0], system[1, 6] / system[1, 1], system[2, 6] / system[2, 2]);
        turn = new Vector3(system[3, 6] / system[3, 3], system[4, 6] / system[4, 4], system[5, 6] / system[5, 5]);
    }

    /// Below a tenth of its strength, trembling long since, a hand opens within three seconds; once it has rested above that it closes again in one.
    public static float Spend(float spent, float strength, float dt) => Mathf.Clamp01(spent + (strength < 0.1f ? dt / 3 : -dt));
    /// What is left of the grip of a fresh hand.
    public static float Grip(float strength, float spent) => (0.45f + 0.55f * strength) * Mathf.Lerp(1, 0.1f, spent);

    static float HandStrain(Limb l, Vector3 f)
    {
        if (f.sqrMagnitude < 1) return 0;
        // An edge holds best when pulled straight onto it.
        float onto = Mathf.Max(0.4f, 0.45f + 0.55f * Vector3.Dot(f.normalized, l.Hold.Normal));
        return f.magnitude / (1250 * (1 - 0.3f * Weather.Slick) * Mathf.Lerp(0.18f, 1, l.Hold.Quality) * Grip(l.Strength, l.Spent) * onto);
    }

    static float FootStrain(Limb l, Vector3 f)
    {
        if (f.sqrMagnitude < 400) return 0;
        float press = Vector3.Dot(f, l.Hold.Normal);
        if (press <= 1) return 2; // a foot cannot pull
        return (f - l.Hold.Normal * press).magnitude / press / Mathf.Lerp(0.95f, 2.4f, l.Hold.Quality) / (1 - 0.3f * Weather.Slick);
    }

    // ---- over the top, and off the wall ----

    void TryTop(int hands)
    {
        rising = input.Rise > 0.5f && hands > 0 ? rising + H : 0;
        if (rising < 0.25f) return;
        float high = Mathf.Max(Limbs[0].On ? Limbs[0].At.y : -1e9f, Limbs[1].On ? Limbs[1].At.y : -1e9f);
        for (float into = 0.55f; into < 1.3f; into += 0.2f)
        {
            var above = new Vector3(hips.x, high + 1, hips.z) - Out * into;
            if (!Physics.SphereCast(above, 0.12f, Vector3.down, out var hit, 1.7f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.7f) continue;
            float up = hit.point.y - hips.y;
            if (up < -0.3f || up > 0.95f) continue;
            // Where the wall goes on behind it a shelf has to be wide; at the end of the wall a rough edge will do.
            bool end = !Physics.Raycast(hit.point + Vector3.up * 1.2f, -Out, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            if (!Roomy(hit.point, !end) || Physics.CheckCapsule(hit.point + Vector3.up * 0.6f, hit.point + Vector3.up * 1.5f, 0.26f, ~0, QueryTriggerInteraction.Ignore)) continue;
            State = ClimbState.Mantling;
            mantleFrom = hips;
            mantleTo = hit.point + Vector3.up * Stand;
            StandAt = hit.point;
            Drop = 0;
            clock = 0;
            PitonHand = -1;
            return;
        }
        rising = 0;
    }

    /// Pull, press down over the hands, then step up.
    void Mantle()
    {
        const float time = 1.7f;
        float t = clock / time;
        var last = hips;
        float y = Mathf.Lerp(mantleFrom.y, mantleTo.y, Ease(t / 0.8f));
        hips = Vector3.Lerp(mantleFrom, mantleTo, Ease((t - 0.3f) / 0.7f));
        hips.y = y;
        speed = (hips - last) / H;
        for (int i = 0; i < 4; i++)
        {
            var l = Limbs[i];
            var root = i < 2 ? Shoulder(i, hips) : Hip(i, hips);
            float from = i == 2 ? 0.35f : 0.62f;
            if (i < 2 && l.On && Vector3.Distance(root, l.Hold.Point) > ArmReach + 0.02f) { l.State = LimbState.Free; l.Velocity = speed; }
            if (i >= 2 && t > from && l.State != LimbState.Closing && l.Hold.Point != StandAt + Right * (Side(i) * 0.12f))
                Close(l, new Hold { Point = StandAt + Right * (Side(i) * 0.12f), Normal = Vector3.up, Out = Out, Quality = 1 });
            else if (i >= 2 && l.On && Vector3.Distance(root, l.Hold.Point) > LegReach + 0.04f) { l.State = LimbState.Free; l.Velocity = speed; }
        }
        MoveLimbs();
        Effort = Mathf.MoveTowards(Effort, 0.7f, H / 2);
        if (t >= 1) Finish();
    }

    void Finish()
    {
        State = ClimbState.Standing;
        RopeTension = 0;
        speed = Vector3.zero;
        foreach (var l in Limbs) l.State = LimbState.Free;
    }

    /// Unties: the pitons stay in the rock.
    public void Untie() { Left.AddRange(Pitons); Pitons.Clear(); Rope.Clear(); }

    /// Ground to stand on, not just a knob sticking out of the wall. `wide` asks for enough to walk about on.
    bool Roomy(Vector3 at, bool wide = false)
    {
        int level = 0;
        for (int i = 0; i < (wide ? 12 : 6); i++)
            if (Physics.Raycast(at + Quaternion.Euler(0, i * 60, 0) * Out * (i < 6 ? 0.28f : 0.6f) + Vector3.up * 0.5f, Vector3.down, 0.85f, ~0, QueryTriggerInteraction.Ignore)) level++;
        return level >= (wide ? 10 : 5);
    }

    /// Ground right below to step off onto.
    public bool Low => Floor(out _);
    bool Floor(out RaycastHit hit)
    {
        hit = default;
        return State is ClimbState.OnWall or ClimbState.OnRope && Physics.SphereCast(hips + Out * 0.1f, 0.15f, Vector3.down, out hit, 1.35f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y >= 0.65f && Roomy(hit.point);
    }

    /// Steps off onto ground right below, if there is any.
    public bool StepOff()
    {
        if (!Floor(out var hit)) return false;
        StandAt = hit.point;
        Drop = 0;
        Finish();
        return true;
    }

    /// Falls from a given place; for checking.
    public void Throw(Vector3 from) { State = ClimbState.Falling; hips = before = from; if (Pitons.Count > 0) Slack(); Fall(); }

    void Fall()
    {
        // Low on the wall the feet are in the ground already, and a body that starts inside it would fall through it.
        if (StepOff()) return;
        if (Physics.Raycast(hips + Out * 0.1f, Vector3.down, out var floor, Stand, ~0, QueryTriggerInteraction.Ignore)) hips.y = before.y = floor.point.y + Stand + 0.02f;
        State = ClimbState.Falling;
        fellFrom = hips.y;
        PitonHand = -1;
        calm = 0;
        speed += Out * 0.6f;
        tilt = 0;
        foreach (var l in Limbs) { l.State = LimbState.Free; l.Velocity = speed; }
    }

    // ---- falling and hanging ----

    void Fly()
    {
        speed += Vector3.down * (9.81f * H);
        speed *= 1 - 0.12f * H;
        RopeTension = 0;
        if (Pitons.Count > 0)
        {
            if (State == ClimbState.OnRope)
            {
                RopeLength = Mathf.Max(0.5f, RopeLength - (input.Rise > 0 ? 0.5f : input.Rise < 0 ? -1.1f : 0) * H);
                speed += Right * (input.Lean * 1.6f * H);
                speed *= 1 - 0.5f * H;
            }
            var to = Rope[^1].At - hips;
            float length = to.magnitude, over = length - RopeLength;
            if (over > 0)
            {
                to /= length;
                float total = RopeLength;
                for (int i = 1; i < Rope.Count; i++) total += Vector3.Distance(Rope[i].At, Rope[i - 1].At);
                float k = RopeStiffness / Mathf.Max(1, total);
                RopeTension = Mathf.Max(0, k * over - 0.8f * Mathf.Sqrt(k * Mass) * Vector3.Dot(speed, to));
                if (RopeTension > Pitons[^1].Strength)
                {
                    Tell(ClimbEvent.PitonRipped, Pitons[^1].Point, 1);
                    Carried++; // it hangs on the rope
                    Unclip(Pitons[^1]);
                    RopeTension = 0;
                }
                speed += to * (RopeTension / Mass * H);
                if (State == ClimbState.Falling && calm == 0 && RopeTension > 900) { calm = H; Tell(ClimbEvent.RopeCaught, Rope[^1].At, RopeTension); }
            }
            else if (over < -0.2f) calm = 0;
            if (calm > 0 && (calm += H) > 0.5f) State = ClimbState.OnRope;
        }
        else if (State == ClimbState.OnRope) State = ClimbState.Falling;

        Sweep();
        if (State == ClimbState.Falling && hips.y < fellFrom - 300) { State = ClimbState.Dead; return; } // no ground was met
        MoveLimbs();
        Effort = Mathf.MoveTowards(Effort, State == ClimbState.OnRope ? 0.15f : 1, H / (State == ClimbState.OnRope ? 6 : 0.5f));
        foreach (var l in Limbs) if (State == ClimbState.OnRope) l.Strength = Mathf.Min(1, l.Strength + H / 20 * (1 + Warm));
    }

    void Sweep()
    {
        // A cast that starts inside the ground does not see it, so feet that got into it are put back on top first.
        if (Physics.Raycast(hips + Vector3.up * 0.5f, Vector3.down, out var under, 0.47f + Stand, ~0, QueryTriggerInteraction.Ignore) && under.normal.y > 0.5f)
        {
            float hard = Mathf.Max(0, -speed.y);
            Drop = hard * hard / (2 * 9.81f);
            if (hard > 1.2f) Tell(ClimbEvent.Bump, under.point, hard);
            if (Drop >= DeadlyDrop) { State = ClimbState.Dead; return; }
            hips.y = under.point.y + Stand;
            speed.y = Mathf.Max(0, speed.y);
            if (under.normal.y > 0.65f && RopeTension < Weight * 0.5f && Roomy(under.point)) { StandAt = under.point; Finish(); return; }
        }
        var move = speed * H;
        for (int k = 0; k < 3 && move.sqrMagnitude > 1e-12f; k++)
        {
            const float r = 0.24f, skin = 0.01f;
            float length = move.magnitude;
            if (!Physics.CapsuleCast(hips + Vector3.up * 0.55f, hips + Vector3.down * (Stand - r), r, move / length, out var hit, length + skin, ~0, QueryTriggerInteraction.Ignore))
            {
                hips += move;
                break;
            }
            float go = Mathf.Max(0, hit.distance - skin);
            hips += move / length * go;
            move -= move / length * go;
            float into = -Vector3.Dot(speed, hit.normal);
            move += hit.normal * Mathf.Max(0, -Vector3.Dot(move, hit.normal));
            if (into <= 0) continue;
            speed += hit.normal * (into * 1.12f);
            var along = Vector3.ProjectOnPlane(speed, hit.normal);
            speed -= Vector3.ClampMagnitude(along, into * 0.35f);
            Drop = into * into / (2 * 9.81f);
            if (into > 1.2f) Tell(ClimbEvent.Bump, hit.point, into);
            if (Drop >= DeadlyDrop) { State = ClimbState.Dead; return; }
            if (hit.normal.y < 0.65f || RopeTension > Weight * 0.5f || !Roomy(hit.point)) continue;
            StandAt = new Vector3(hips.x, hips.y - Stand, hips.z);
            Finish();
            return;
        }
        float gap = Clearance(hips);
        if (gap < 0.24f) hips += Out * Mathf.Min(0.24f - gap, 1.5f * H);
    }
}
