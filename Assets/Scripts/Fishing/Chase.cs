using System;
using UnityEngine;

public enum ChaseState { Coming, Near, Rising, Taken, Gone }

/// A fish that comes to a fly from below or after a lure from behind, thinks about it, and takes it or turns away. Once struck, FishingSim goes on with the fight.
public class Chase
{
    const float Step = 1 / 120f;
    /// A strike within this time pulls the fly out of the open mouth.
    public const float Breath = 0.18f;
    /// The most a fish after a lure swims while it comes up behind it, m/s.
    public const float Chasing = 2.6f;
    /// Seconds a fish follows alongside a lure, times how much it likes the way it is worked (Liking).
    public const float Follows = 4.5f;

    public Vector3 At { get; private set; }
    public Vector3 Velocity { get; private set; }
    /// Level, where a fish that has the lure turns off to: away from the angler and aside, set when it takes (Angler.Took, the same way
    /// the rod is pulled). Zero: on the way it came.
    public Vector3 Away;
    public ChaseState State { get; private set; }
    /// Seconds since the take.
    public float Since { get; private set; }
    /// The rod was struck while it was there.
    public bool Struck { get; private set; }
    public event Action Bumped, Took;
    /// It came up under the fly, looked it over and is going down without it (`picky`): what made it go, for the angler to be told.
    public bool Refused => refusing;
    /// The fly has been drawn faster than the water long enough to put it off.
    public bool Dragged => dragged > 0.4f;

    readonly System.Random random;
    readonly bool fly, jig;
    Vector3 bait, last;
    float timer, still, dragged, mood, keen, picky, nip, alongside;
    /// How much a fish following a lure warms to the way it is worked (Retrieve.Liking); 1 knows nothing of it.
    public float Liking { get; set; } = 1;
    double ahead;
    bool moved, refusing;

    /// `bold`: it has made up its mind and darts at it. `picky`: the chance that it comes up under a fly, looks it over and goes down again.
    /// `jig`: a lure lifted and let fall straight under a still boat, near the bed: the fish stays with it down there and takes it as it falls.
    public Chase(Vector3 from, Vector3 bait, bool fly, int seed, bool bold = false, float picky = 0, bool jig = false)
    {
        random = new System.Random(seed);
        this.jig = jig;
        this.picky = picky;
        (At, last, this.bait, this.fly) = (from, from, bait, fly);
        keen = Range(0.7f, 1.6f);
        timer = 9;
        if (bold) State = ChaseState.Rising;
    }

    /// `moving` is how fast the bait goes through the water in m/s, `floor` the ground under the fish. `twitch` is true in the frame the angler jerks the rod.
    public void Tick(float dt, Vector3 to, float moving, float floor, bool twitch = false)
    {
        if (!(dt > 0) || State == ChaseState.Gone) return;
        dt = Mathf.Min(dt, 0.1f);
        if (twitch && State == ChaseState.Near) mood += 0.4f * Liking;
        var from = bait;
        var speed = (to - from) / dt;
        while (ahead < dt - 1e-6)
        {
            ahead += Step;
            bait = Vector3.Lerp(from, to, Mathf.Clamp01((float)(ahead / dt)));
            Think(Step, speed, moving, floor);
            var next = At + Velocity * Step;
            next.y = Mathf.Max(next.y, Mathf.Min(floor + 0.06f, bait.y));
            At = next;
        }
        ahead -= dt;
        bait = to;
    }

    /// Under the jig: each fall draws it on, a lift teases it, and it takes only as the lure goes down; left lying on the bed too long it goes.
    void Jigged(float h, Vector3 speed)
    {
        bool falling = speed.y < -0.08f;
        mood += (falling ? 0.9f : 0.05f) * h;
        if (falling && nip <= 0 && random.NextDouble() < 0.6 * h) { Bumped?.Invoke(); nip = 0.4f; } // a touch on the way down: the tick
        if (mood > keen && falling) State = ChaseState.Rising;
        if (still > 4) Leave();
    }

    void Think(float h, Vector3 speed, float moving, float floor)
    {
        timer -= h;
        nip -= h;
        // Drift: what a fly dragged by its line looks like. Still: a lure that nobody moves.
        dragged = Mathf.Clamp(dragged + (moving > 0.22f ? h : -h), 0, 1);
        still = moving > 0.12f ? 0 : still + h;
        Vector3 want = At;
        float most = 1.1f;
        switch (State)
        {
            case ChaseState.Coming:
                want = Beside(speed, floor);
                most = fly ? 1.1f : 2.2f;
                if ((want - At).magnitude < 0.15f) { State = ChaseState.Near; timer = fly ? Range(0.3f, 1.1f) : 1; }
                if (timer < 0 || !fly && !jig && bait.y - floor < 0.18f) Leave();
                break;
            case ChaseState.Near:
                want = Beside(speed, floor);
                most = fly ? 1.4f : 2.4f;
                if (fly)
                {
                    // Up under it, nose almost touching, drifting back with it; then down again without it.
                    if (refusing) { want = bait + Vector3.down * 0.07f; most = 0.6f; if (timer < 0) Leave(); break; }
                    if (timer < 0 && random.NextDouble() < picky) (refusing, timer) = (true, Range(0.8f, 1.8f));
                    else if (timer < 0) State = ChaseState.Rising;
                    break;
                }
                if (jig) { Jigged(h, speed); break; }
                // Followed into water too shallow for it, at the bank or the angler's feet: it sheers off.
                if (bait.y - floor < 0.18f) { Leave(); break; }
                // A nip: a quick touch at the tail of the lure, and back.
                if (nip > 0) { want = bait; most = 3; }
                // A lure that stops after it ran is what it cannot bear.
                if (moving > 0.3f) moved = true;
                else if (moved && still > 0.15f) { moved = false; mood += 0.6f * Liking; }
                mood += 0.12f * h * Liking;
                if (timer < 0 && mood > keen * 0.5f) { timer = Range(1.2f, 3); if (random.NextDouble() < 0.6) { Bumped?.Invoke(); nip = 0.25f; } mood += 0.1f; }
                if (mood > keen) State = ChaseState.Rising;
                if (still > 3.5f) Leave();
                // It follows a lure worked the way it likes for long; one it does not care for it soon leaves, now that it can keep up with it.
                if ((alongside += h) > Follows * Liking) Leave();
                break;
            case ChaseState.Rising:
                want = bait;
                most = fly ? 0.9f : 3;
                if ((want - At).magnitude > 0.05f) break;
                State = ChaseState.Taken;
                (Since, timer) = (0, fly ? 1.7f : 1.3f);
                Took?.Invoke();
                break;
            case ChaseState.Taken:
                Since += h;
                // Down again with it, or aside. A trout that has a lure turns off within 0.2 s, aside and down away from the pull: on the way
                // it came, after the lure, it swam on to the angler and the line hung from the tip as if the fish were at the feet.
                var off = !fly && Away != Vector3.zero ? Away : last;
                Velocity = Vector3.Lerp(Velocity, new Vector3(off.x * 0.35f, fly ? -0.3f : -0.15f, off.z * 0.35f), 1 - Mathf.Exp((!fly && Away != Vector3.zero ? -15 : -5) * h));
                if (timer < 0) Leave();
                return;
        }
        if (fly && State is ChaseState.Near or ChaseState.Rising && dragged > 0.4f) Leave();
        var gap = want - At;
        // Coming to a fly it rises at its own pace; after a lure it swims with it as well, or a lure wound on faster than 0.6 m/s was never caught up
        // (it hung v/4 behind for good). No faster than a trout can keep up a chase.
        var go = Vector3.ClampMagnitude(gap * 4, most) + (State == ChaseState.Coming && fly ? Vector3.zero : new Vector3(speed.x, 0, speed.z));
        if (!fly && State == ChaseState.Coming) go = Vector3.ClampMagnitude(go, Chasing);
        if (new Vector2(gap.x, gap.z).sqrMagnitude > 0.04f) last = new Vector3(gap.x, 0, gap.z).normalized;
        Velocity = Vector3.Lerp(Velocity, go, 1 - Mathf.Exp(-9 * h));
    }

    /// Under a fly; behind a lure, where it is out of the fish's blind spot.
    Vector3 Beside(Vector3 speed, float floor)
    {
        // Under a nymph that rides the bed it lies on the bed beside it: it cannot get below it, and waited for that till it gave up.
        if (fly) return new Vector3(bait.x, Mathf.Max(bait.y - 0.35f, floor + 0.06f), bait.z);
        var back = bait - At;
        if (speed.sqrMagnitude > 0.04f) back = speed;
        back.y = 0;
        return bait - back.normalized * 0.45f + Vector3.down * 0.08f;
    }

    /// True when it is hooked. Struck before the take, or too soon after it, the fish is off.
    public bool Strike()
    {
        bool on = State == ChaseState.Taken && (!fly || Since >= Breath);
        Struck = true;
        Leave();
        return on;
    }

    /// Seconds before the take within which a twitch still held strikes: about one twitch and its answer. Longer, holding the button would catch by itself.
    public const float Tap = 0.4f;
    /// Whether a twitch begun `ago` seconds ago, and still held, has met the take.
    public bool Tapped(float ago) => State == ChaseState.Taken && ago - Since <= Tap;

    public void Leave() => State = ChaseState.Gone;

    float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
}
