using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A plain climber for checking the long climb. It knows nothing of the wall: each move it looks about, judges by eye (and misjudges) the holds
/// that are in view and within reach, and takes one it likes. Different seeds make different choices.
class WallBot
{
    public readonly ClimbSim sim;
    public float time;
    public int moves, slips, falls, pitons;
    public float weakest = 1, weakAt, longest, longAt; // the least strength in a hand, the longest way between two holds where a hand rests, and the heights of both
    float rested;
    public string log = "";
    public bool talk;
    public System.Action Moved;
    public readonly Climber climber; // when given, the real player climbs, with eyes and hands, instead of the bare simulation
    public System.Action Framed;

    readonly System.Random rng;
    readonly List<Vector3> bad = new();
    const float dt = 1 / 30f;
    Vector3 look;
    float lastPiton, best, since, stood;
    int drift, seen, lost;

    public WallBot(int seed, Climber climber = null)
    {
        this.climber = climber;
        sim = climber ? climber.Sim : new ClimbSim();
        rng = new System.Random(seed);
        sim.Happened += (e, at, s) =>
        {
            if (talk && e is not (ClimbEvent.Breath or ClimbEvent.Step or ClimbEvent.Grab or ClimbEvent.LetGo)) Debug.Log($"WALLMOVE {time,4:0} s {e} {s:0.00}");
            if (e == ClimbEvent.Slip && s == 1) slips++;
            if (e == ClimbEvent.RopeCaught) falls++;
        };
    }

    float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
    float Off(float spread) => (R(-1, 1) + R(-1, 1) + R(-1, 1)) * spread * 0.6f;
    Vector3 Eye => sim.Eye;

    bool Going => sim.State is not (ClimbState.Standing or ClimbState.Dead);

    void Tick(ClimbInput input = default)
    {
        input.Eye = Eye; input.Look = look;
        if (climber)
        {
            var eye = climber.GetComponentInChildren<Camera>().transform;
            Vector3 want = Quaternion.LookRotation(look).eulerAngles, now = eye.eulerAngles;
            climber.Turn(new Vector2(Mathf.DeltaAngle(now.y, want.y), -Mathf.DeltaAngle(now.x, want.x)) * 0.35f); // a head takes time to turn
            climber.Tick(dt, input);
            Framed?.Invoke();
        }
        else sim.Tick(dt, input);
        time += dt;
        if (sim.State == ClimbState.OnWall)
        {
            float weak = Mathf.Min(sim.Limbs[0].Strength, sim.Limbs[1].Strength), y = sim.Hips.y;
            if (weak < weakest) (weakest, weakAt) = (weak, y);
            if (sim.Limbs[0].On && sim.Limbs[0].Rests || sim.Limbs[1].On && sim.Limbs[1].Rests) rested = y;
            else if (y - rested > longest && rested > 0) (longest, longAt) = (y - rested, y);
        }
        else rested = sim.Hips.y;
    }

    void Wait(float seconds, ClimbInput input = default) { for (float end = time + seconds; time < end && Going;) Tick(input); }

    /// Climbs from the ledge to the top of a pitch. False when dead or hopeless.
    public bool Climb(WallBuilder.Pitch p)
    {
        float most = p.high * 48; // a longer pitch is given longer
        float start = time;
        while (time - start < most)
        {
            if (!(sim.StandAt.y > p.foot.y + 1 && Again()) && !Start(p)) { log += " no start;"; return false; }
            lastPiton = sim.Hips.y + 1; best = sim.Hips.y; since = time; bad.Clear();
            // Back on the shelf he left: the way up is not right above it.
            drift = stood > 0 && Mathf.Abs(sim.StandAt.y - stood) < 0.8f ? rng.Next(2) * 2 - 1 : 0;
            stood = sim.StandAt.y;
            while (Going && time - start < most)
            {
                if (sim.State == ClimbState.OnWall) Move(p);
                else if (sim.State == ClimbState.OnRope) Regain();
                else Wait(0.1f);
            }
            if (sim.State == ClimbState.Dead) { log += $" died from {best - p.foot.y:0} m;"; return false; }
            if (sim.State == ClimbState.Standing && sim.StandAt.y > p.foot.y + p.high - 1.2f) { sim.Untie(); return true; }
            if (sim.State == ClimbState.Standing) { log += $" stood at {sim.StandAt.y - p.foot.y:0} m;"; sim.Rest(30); time += 18; }
        }
        log += $" gave up at {sim.Hips.y - p.foot.y:0} m;";
        return false;
    }

    bool Begin(Vector3 feet, Vector3 eye)
    {
        if (!climber) return sim.Begin(feet + Vector3.up * ClimbSim.Stand, eye, look);
        climber.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(Holds.Flat(look, Vector3.forward)));
        var view = climber.GetComponentInChildren<Camera>().transform;
        view.localPosition = Vector3.up * 1.65f;
        view.rotation = Quaternion.LookRotation(look);
        return climber.Take();
    }

    bool Start(WallBuilder.Pitch p)
    {
        for (int k = 0; k < 25; k++)
        {
            float side = Mathf.Clamp(Off(1.6f), -p.wide / 2 + 3, p.wide / 2 - 3);
            if (!Physics.Raycast(p.At(side, 1.5f, 2.6f), p.into, out var wall, 4) || !Physics.Raycast(wall.point - p.into * 0.62f, Vector3.down, out var floor, 3)) continue;
            var eye = floor.point + Vector3.up * 1.65f;
            time += 1;
            look = wall.point + Vector3.up * R(0, 0.4f) - eye;
            if (!Begin(floor.point, eye)) continue;
            Wait(0.8f);
            if (sim.State == ClimbState.OnWall && (sim.Limbs[0].On || sim.Limbs[1].On)) return true;
            sim.StepOff();
        }
        return false;
    }

    /// From a shelf in the wall.
    bool Again()
    {
        for (int k = 0; k < 12; k++)
        {
            var eye = sim.StandAt + Vector3.up * 1.65f;
            look = -sim.Out + Vector3.up * R(-0.3f, 0.3f) + sim.Right * R(-0.6f, 0.6f);
            if (!Begin(sim.StandAt, eye)) continue;
            Wait(0.8f);
            if (sim.State == ClimbState.OnWall && (sim.Limbs[0].On || sim.Limbs[1].On)) return true;
            sim.StepOff();
        }
        return false;
    }

    void Regain()
    {
        Wait(6); // breathe
        for (float end = time + 12; time < end && sim.State == ClimbState.OnRope;)
        {
            Wait(0.4f, new ClimbInput { Rise = sim.RopeLength > 0.9f ? 1 : 0 });
            look = -sim.Out + Vector3.up * R(-0.2f, 0.5f) + sim.Right * R(-0.4f, 0.4f);
            if (sim.RopeLength < 1.4f && sim.Begin(sim.Hips, Eye, look)) { Wait(0.6f); return; }
        }
        if (sim.State == ClimbState.OnRope) Wait(30, new ClimbInput { Rise = -1 }); // down to the ledge
    }

    void Move(WallBuilder.Pitch p)
    {
        var l = sim.Limbs;
        float y = sim.Hips.y;
        if (y > best + 0.25f) { best = y; since = time; drift = 0; bad.Clear(); }
        // Stuck: try along the wall for a while.
        if (time - since > 16) { since = time - 4; drift = rng.Next(2) * 2 - 1; bad.Clear(); }

        // Tired arms: hang low on straight arms as long as that helps.
        float tired = Mathf.Min(l[0].Strength, l[1].Strength);
        if (tired < (Mathf.Min(l[0].Hold.Quality, l[1].Hold.Quality) > 0.45f ? 0.75f : 0.45f) && l[0].On && l[1].On)
        {
            for (float was = tired; tired < 0.9f;)
            {
                Wait(2);
                tired = Mathf.Min(l[0].Strength, l[1].Strength);
                if (tired < was + 0.02f || sim.State != ClimbState.OnWall) break;
                was = tired;
            }
            if (sim.State != ClimbState.OnWall) return;
        }
        if (y > lastPiton + 3.2f && sim.Carried > 0 && l[0].On && l[1].On && tired > 0.35f) Protect();
        if (sim.State != ClimbState.OnWall) return;

        int hand = !l[0].On ? 0 : !l[1].On ? 1 : l[0].At.y < l[1].At.y - 0.05f ? 0 : l[1].At.y < l[0].At.y - 0.05f ? 1 : rng.Next(2);
        if (rng.NextDouble() < 0.12) hand = 1 - hand;
        if (!Choose(p, hand, out var hold) && !Choose(p, hand = 1 - hand, out hold)) 
        {
            // Nothing to be seen: shift about, and if that does not help, down again where the ground is near.
            Wait(0.6f, new ClimbInput { Rise = 1, Lean = R(-1, 1) });
            bad.Clear();
            if (++lost > 6 && sim.StepOff()) lost = 0;
            return;
        }
        lost = 0;
        moves++;
        Wait(0.35f, new ClimbInput { Rise = 1 });
        var aim = hold + new Vector3(Off(0.02f), Off(0.02f), Off(0.02f));
        for (float end = time + 0.55f + Vector3.Distance(l[hand].At, hold) * 0.5f; time < end && sim.State == ClimbState.OnWall;)
        {
            look = aim - Eye;
            Tick(new ClimbInput { Left = hand == 0, Right = hand == 1, Rise = 1 });
        }
        Wait(0.65f, new ClimbInput { Rise = 0.4f });
        if (sim.State != ClimbState.OnWall) return;
        if (!l[hand].On || Vector3.Distance(l[hand].At, hold) > 0.2f) bad.Add(hold);
        Moved?.Invoke();
        if (talk) Debug.Log($"WALLMOVE {time,4:0} s h{sim.Hips.y - p.foot.y:0.00} {(hand == 0 ? "L" : "R")} q {l[0].Hold.Quality:0.00} {l[1].Hold.Quality:0.00} | {l[2].Hold.Quality * (l[2].On ? 1 : 0):0.00} {l[3].Hold.Quality * (l[3].On ? 1 : 0):0.00} strain {l[0].Strain:0.00} {l[1].Strain:0.00} | {l[2].Strain:0.00} {l[3].Strain:0.00} strength {l[0].Strength:0.00} {l[1].Strength:0.00} load {l[0].Load:0} {l[1].Load:0} {l[2].Load:0} {l[3].Load:0} hands {l[0].At.y - sim.Hips.y:0.00} {l[1].At.y - sim.Hips.y:0.00} feet {l[2].At.y - sim.Hips.y:0.00} {l[3].At.y - sim.Hips.y:0.00} out {Vector3.Dot(sim.Hips - (l[0].At + l[1].At) / 2, sim.Out):0.00} seen {seen} drift {drift}");
    }

    /// Looks about and takes the hold that seems best.
    bool Choose(WallBuilder.Pitch p, int hand, out Vector3 at)
    {
        at = default;
        float top = 0.15f;
        seen = 0;
        var other = sim.Limbs[1 - hand];
        var stays = other.On ? other.At : sim.Hips + Vector3.up * 0.6f;
        int side = hand == 0 ? -1 : 1;
        var ahead = Quaternion.LookRotation(-sim.Out);
        for (int k = 0; k < 45; k++)
        {
            var way = ahead * Quaternion.Euler(-R(-25, 70), R(-50, 50), 0) * Vector3.forward;
            if (!Physics.SphereCast(Eye, 0.02f, way, out var hit, 1.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var h = Holds.Best(hit.point, Vector3.Dot(hit.normal, sim.Out) > 0.3f ? hit.normal + sim.Out : sim.Out, HoldUse.Hand, 0.14f);
            if (!h.Found || Physics.Linecast(Eye, h.Point + sim.Out * 0.03f, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (bad.Any(b => Vector3.Distance(b, h.Point) < 0.12f)) continue;
            var to = h.Point - stays;
            float up = to.y, across = Vector3.Dot(to, sim.Right) * side;
            if (to.magnitude < 0.12f || to.magnitude > 0.95f || up > 0.68f || across < -0.12f || across > 0.75f) continue;
            // A climber knows the length of his arms, more or less.
            if (Vector3.Distance(sim.Shoulder(hand, sim.Hips) + Vector3.up * 0.15f, h.Point) > ClimbSim.ArmReach + 0.06f + Off(0.06f)) continue;
            seen++;
            float seems = Mathf.Clamp01(h.Quality + Off(0.12f));
            float score = seems * 1.1f + Mathf.Clamp(up, -0.4f, 0.6f) * 1.3f - Mathf.Abs(across - 0.36f) * 0.5f + drift * Vector3.Dot(h.Point - sim.Hips, sim.Right) * 1.2f + Off(0.1f);
            if (seems < 0.35f) score -= seems < 0.22f ? 0.7f : 0.35f;
            // Changing one hold for another at the same height only tires the arms.
            var mine = sim.Limbs[hand];
            if (mine.On && h.Point.y < mine.At.y + 0.1f && seems < mine.Hold.Quality + 0.2f) score -= 0.6f - 0.6f * Mathf.Abs(drift);
            if (score <= top || Vector3.Distance(h.Point, sim.Limbs[hand].At) < 0.08f && sim.Limbs[hand].On) continue;
            top = score;
            at = h.Point;
        }
        Wait(0.4f, new ClimbInput { Rise = 0.4f }); // the look itself
        return top > 0.15f;
    }

    void Protect()
    {
        Hold crack = default;
        for (int k = 0; k < 30; k++)
        {
            var way = Quaternion.LookRotation(-sim.Out) * Quaternion.Euler(R(-40, 30), R(-40, 40), 0) * Vector3.forward;
            if (!Physics.SphereCast(Eye, 0.02f, way, out var hit, 1.1f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var h = Holds.Best(hit.point, sim.Out, HoldUse.Piton, 0.1f);
            if (h.Quality > crack.Quality) crack = h;
        }
        lastPiton = sim.Hips.y;
        if (crack.Quality < 0.35f) { lastPiton -= 2.4f; return; }
        int had = sim.Pitons.Count;
        for (float end = time + 3.4f; time < end && sim.State == ClimbState.OnWall && sim.Pitons.Count == had;) { look = crack.Point - Eye; Tick(new ClimbInput { Piton = true }); }
        if (sim.Pitons.Count > had) pitons++;
        Wait(0.5f);
    }
}
