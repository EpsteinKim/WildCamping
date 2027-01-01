using UnityEngine;
using UnityEngine.InputSystem;

/// Takes the player into the boat and out again, and puts the oars into both hands. The rower looks ahead: W pushes the oars, S pulls them.
/// While the oars lie inboard the hands are free for the rod, the flask or the camera.
[DefaultExecutionOrder(31)] // after the Boat has moved, before rod and hands
public class Rower : Chore
{
    public Boat boat;

    enum Act { None, Walk, Push, Climb, Row, Idle, Leave, Draw }

    // The eye over the thwart and the soles on the boards, in the boat's own space.
    static readonly Vector3 Seat = new(0, 0.94f, -0.03f);
    const float Sole = -0.06f, Stoop = 1.02f, Deep = -0.55f; // Deep: how far down the bottom may be where one gets out

    Act act;
    float t, offered, resting, let, yawWas, looked, steer;
    Vector3 from, way, shore;       // where the eye came from; level, the way the boat is pushed; where the feet go
    float stand, kick;              // how high the eye was over the feet
    bool ashore, rowed, oarsIn = true; // rowed: since the oars were taken; let: seconds the oars have been let be, resting: and the boat hardly moves
    Quaternion tilt = Quaternion.identity;
    Transform rail;                 // what the hands lie on while pushing
    HandHold[] onRail, onOars;
    Angler angler;
    CharacterController body;

    public bool Aboard => act is Act.Row or Act.Idle;
    /// For the rod: whether an angler sits in the boat, and the boat.
    public static Boat Under { get; private set; }

    // Pushing, climbing and rowing fill the hands; with the oars in they are free.
    public override bool Busy => act is not (Act.None or Act.Idle);
    public override string Down => act == Act.Row ? "E로" : null;

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        angler = GetComponent<Angler>();
        body = GetComponent<CharacterController>();
        rail = new GameObject("Rail").transform;
        onRail = new[] { Rest(-1), Rest(1) };
        HandHold Rest(int side) => new(rail, new Vector3(side * 0.21f, 0, 0), new Vector3(-side, 0, 0), new Vector3(0, 0.75f, -0.65f), 0.03f);
        onOars = new[] { Hold(0), Hold(1) };
        HandHold Hold(int i) => new(boat.Grips[i], Vector3.zero, Vector3.back, new Vector3(i == 0 ? -0.55f : 0.55f, 0.83f, 0), 0.0165f);
    }

    void OnDestroy() => Under = null;

    public override string Offer(CampSpot spot)
    {
        switch (act)
        {
            case Act.None: return Is(spot, CampSpot.Kind.Boat) ? boat.Sim.Aground > 0 ? "E  배 밀고 타기" : "E  배 타기" : "";
            // Just got in, nobody wants out again: the words on the oars stood behind it.
            case Act.Row: return ashore && (rowed || t > 12) && (resting > 0.3f || boat.Sim.Aground > 0) ? "E  내리기" : let > 2.5f && (let < 14 || !Hint.Told("boatrod")) && !(ashore && !rowed) ? "E  노 거두고 낚시하기" : "";
            // Out of the way of the float after a moment; a look down at the oars brings it back.
            // With an anchor aboard, E looking ahead is the anchor's; the oars are W, or E looking down at them: one E at a time. The eyes are down there still when it has just been let go: then not a word of oars.
            case Act.Idle: return !(TryGetComponent<Peering>(out var box) && box.Over()) && !(TryGetComponent<Sounding>(out var lead) && (lead.Busy || lead.Over())) && !(TryGetComponent<Anchoring>(out var anchor) && anchor.Moving) && Loose && boat.Sim.Anchor == null && (offered > 0 && !anchor || walker.Pitch > 32) ? "E  노 잡기" : "";
            default: return "";
        }
    }

    public override void Use(CampSpot spot)
    {
        if (act == Act.None && Is(spot, CampSpot.Kind.Boat)) Approach();
        else if (act == Act.Row && ashore) GetOut();
        else if (act == Act.Row) { boat.Sim.Still(); oarsIn = true; offered = 5; Go(Act.Idle); if (angler) angler.FromCradle(); Hint.Once("boatrod", "노를 거두었습니다. 이제 낚싯대를 쓸 수 있습니다   W  다시 노 젓기"); }
        else if (act == Act.Idle && Loose && !Moored) TakeOars();
    }

    /// No fish and no line out: the rod can be put down.
    /// Or a lure caught somewhere: it may be rowed round, the rod laid across the thwart.
    public bool Loose => !angler || angler.Sim == null || angler.Sim.Stuck || angler.Sim.Fish is FishState.None or FishState.Leaving && (angler.Sim.LineLength < 1.2f || angler.Sim.LineBroken) && !angler.Kneeling && !angler.Fighting;

    /// W takes the oars again: not with the pouch open or a bait between the fingers.
    bool CanRow => Loose && !walker.HandsFull && camper.HandsFree;

    /// On its anchor: that is hauled in first, and then the oars are taken.
    bool Moored => TryGetComponent<Anchoring>(out var anchor) && anchor.Haul(TakeOars);

    /// How far the body leans after the hand that has the anchor, in the boat's space.
    [System.NonSerialized] public Vector3 Leaning;

    bool stowing; // the rod first goes into its cradle
    void TakeOars()
    {
        if (stowing = angler && !angler.ToCradle()) return;
        oarsIn = rowed = false; resting = let = 0; Go(Act.Row); Hint.Once("row", "W  앞으로   Shift  힘껏   A D  돌기   S  멈추기, 뒤로");
    }

    void Go(Act next) => (act, t) = (next, 0);

    /// Hands only; everything that moves has moved before.
    public override void Tick(float dt, Press press)
    {
        if (act == Act.Push || act == Act.Draw || act == Act.Walk && t > 0.45f)
            for (int i = 0; i < 2; i++) { onRail[i].Closed = act == Act.Walk ? Mathf.InverseLerp(0.45f, 0.9f, t) : act == Act.Draw ? 1 - Mathf.InverseLerp(3, 3.4f, t) : 1; camper.Held[i] = onRail[i]; }
        if (act == Act.Row)
            for (int i = 0; i < 2; i++) { onOars[i].Closed = Mathf.InverseLerp(0.9f, 0.45f, boat.Stowed); if (onOars[i].Closed > 0) camper.Held[i] = onOars[i]; }
    }

    void LateUpdate() => Move(Mathf.Min(Time.deltaTime, 0.1f), Axis(Key.W, Key.S), Axis(Key.D, Key.A));

    /// Also called by the checks, which have no frames and no keys.
    public void Move(float dt, float drive, float turn)
    {
        if (dt <= 0 || !boat || rail == null) return;
        if (act == Act.None)
        {
            if (boat.Crewed) { TakeSeat(); return; } // the journey goes on in the boat
            Strand(dt);
            return;
        }
        t += dt;
        walker.Seated = true; // the rod's kneeling would let the feet go
        float stowing = boat.Stowed;
        boat.Stowed = Mathf.MoveTowards(stowing, oarsIn ? 1 : 0, dt / 1.5f);
        if (boat.Stowed == 1 && stowing < 1) boat.Bump(0.5f);

        switch (act)
        {
            case Act.Walk: Haul(dt); if (t > 1) Go(Act.Push); break;
            case Act.Push: Push(dt); break;
            case Act.Climb: Climb(dt); break;
            case Act.Row: Steer(dt, drive, turn); Sit(dt); break;
            case Act.Idle: Wait(dt, drive); Sit(dt); break;
            case Act.Leave: Step(dt); break;
            case Act.Draw: Draw(dt); break;
        }
    }

    // ---- getting in

    void Approach()
    {
        (from, stand) = (eye.position, eye.localPosition.y);
        body.enabled = false;
        walker.Seated = true;
        // It is pushed towards the deep, from the side of the land.
        var up = boat.Sim.Uphill(boat.Sim.At);
        way = up == Vector3.zero ? boat.transform.forward : -up;
        way.y = 0; way.Normalize();
        looked = 0;
        if (boat.Sim.Aground > -0.04f) { Go(Act.Walk); return; }
        Board();
    }

    /// Behind the hull, bent over it with both hands on the rail, wherever it goes.
    void Haul(float dt)
    {
        var sim = boat.Sim;
        float r = Boat.Rail(Quaternion.Euler(0, -sim.Yaw, 0) * -way);
        var edge = sim.At - way * r;
        // On the rail itself, which rises to the bow.
        var local = boat.transform.InverseTransformPoint(edge);
        float high = 0.34f + 0.17f * Mathf.Pow(Mathf.Max(0, local.z / 1.95f), 2) + 0.07f * Mathf.Pow(Mathf.Max(0, -local.z / 1.9f), 2);
        edge = boat.transform.TransformPoint(local.x, high, local.z);
        rail.SetPositionAndRotation(edge, Quaternion.LookRotation(way));
        var feet = edge - way * 0.58f;
        feet.y = Mathf.Max(sim.Ground(feet), -0.85f);
        float bent = act == Act.Draw ? Mathf.SmoothStep(1, 0, (t - 3) / 0.9f) : act == Act.Walk ? Mathf.SmoothStep(0, 1, t) : 1;
        var to = feet + Vector3.up * Mathf.Lerp(Camper.Standing, Stoop, bent);
        float k = act == Act.Walk ? Mathf.SmoothStep(0, 1, t) : 1;
        Put(Vector3.Lerp(from, to, k), Mathf.Lerp(stand, Mathf.Lerp(Camper.Standing, Stoop, bent), k));
        if (act == Act.Walk) Face(way, 33, t, dt); // over the hands on the rail, and the water ahead
    }

    void Push(float dt)
    {
        var sim = boat.Sim;
        sim.Held = false;
        boat.ThroughStones = t > 3.5f;
        sim.Tow = way * (0.75f * Mathf.SmoothStep(0, 1, t / 0.9f));
        Haul(dt);
        if (sim.Aground < -0.07f || t > 9) Board();
    }

    void Board()
    {
        boat.Sim.Tow = null;
        boat.ThroughStones = false;
        boat.Sim.Held = false;
        boat.Crewed = true;
        (from, stand, kick) = (eye.position, eye.localPosition.y, 0);
        looked = 0;
        Go(Act.Climb);
    }

    void Climb(float dt)
    {
        const float long_ = 2;
        float k = Mathf.SmoothStep(0, 1, t / long_);
        var seat = boat.transform.TransformPoint(Seat);
        Put(Vector3.Lerp(from, seat, k) + Vector3.up * (0.2f * Mathf.Sin(k * Mathf.PI)), Mathf.Lerp(stand, Seat.y - Sole, k));
        Face(boat.transform.forward, 8, t / long_, dt);
        if (kick == 0 && k > 0.35f) { kick = 1; boat.Sim.Kick(Vector3.Dot(seat - from, boat.transform.right) > 0 ? 16 : -16, 5); boat.Bump(0.6f); }
        Tip(k);
        if (t < long_) return;
        yawWas = boat.Sim.Yaw;
        Under = boat;
        TakeOars();
    }

    void TakeSeat()
    {
        body.enabled = false;
        walker.Seated = true;
        boat.Sim.Held = false;
        yawWas = boat.Sim.Yaw;
        Under = boat;
        (oarsIn, offered) = (true, 6);
        Go(Act.Idle);
        Sit(0);
        if (boat.RodLies && angler && angler.Sim != null) angler.LieInBoat();
        boat.RodLies = false;
    }

    // ---- sitting in it

    static float Axis(Key plus, Key minus) => Cursor.lockState != CursorLockMode.Locked ? 0 : Controls.Axis(plus, minus);

    void Steer(float dt, float drive, float turn)
    {
        if (walker.HandsFull || boat.Stowed > 0) drive = turn = 0;
        // Turning on the spot: one oar ahead, the other astern. Under way the inner oar rests.
        (boat.Sim.Firm, boat.Sim.Rough) = (Gear.Row, Gear.Drag);
        if (drive > 0) { Gear.Used(Gear.Thing.Oar); Gear.Used(Gear.Thing.Hull); }
        if (drive == 0) boat.Sim.Row(0.8f * turn, -0.8f * turn);
        else boat.Sim.Row(Mathf.Clamp(drive + turn, -1, 1), Mathf.Clamp(drive - turn, -1, 1));
        boat.Sim.Pace(drive, turn, Controls.Running, dt);
        rowed |= drive != 0;
        let = drive == 0 && turn == 0 ? let + dt : 0;
        resting = drive == 0 && turn == 0 && Mathf.Abs(boat.Sim.Speed) < 0.6f ? resting + dt : 0;
        if ((steer -= dt) > 0) return;
        steer = 0.25f;
        ashore = boat.Sim.Velocity.magnitude < 0.9f && Landing(out _);
    }

    void Wait(float dt, float drive)
    {
        offered -= dt;
        if (stowing && CanRow) TakeOars();
        // Wound right in with a fish still about the float: whoever wants to row lifts it out, and the fish goes. W did nothing for minutes, as the next one came.
        if (drive != 0 && angler && angler.Sim is { Fish: FishState.Approaching or FishState.Nibbling, LineLength: < 1.2f }) { angler.Sim.Strike(); Hint.Say("찌를 걷어 올리니 맴돌던 물고기가 돌아섰다"); }
        if (CanRow && drive != 0 && !Moored) TakeOars();
        else if (drive != 0 && let > 0 && !Loose && !angler.Engaged) Hint.Say("줄이 나가 있다. 오른쪽 버튼으로 끝까지 감으면 노를 잡을 수 있습니다");
        let = drive == 0 ? let + dt : 0;
        // A fish on the line draws the boat after it.
        var sim = angler ? angler.Sim : null;
        boat.Sim.Pull = Vector3.zero;
        // So does one hauled in against something that does not give.
        if (sim is { Fish: FishState.Hooked } or { Stuck: true, LineBroken: false } && sim.Line.Length > 1) boat.Sim.Pull = Vector3.ProjectOnPlane(sim.Line[1] - sim.Line[0], Vector3.up).normalized * Mathf.Min(sim.Tension, 30);
    }

    void Sit(float dt)
    {
        var sim = boat.Sim;
        if (act != Act.Idle) sim.Pull = Vector3.zero;
        // The view turns with the boat, and stays the player's own.
        transform.Rotate(0, Mathf.DeltaAngle(yawWas, sim.Yaw), 0);
        yawWas = sim.Yaw;
        float aside = Mathf.Sin(Mathf.DeltaAngle(sim.Yaw, transform.eulerAngles.y) * Mathf.Deg2Rad), gust = Mathf.PerlinNoise(Time.time * 0.31f, 5) - 0.5f;
        sim.Lean = aside * 1.1f + gust * Mathf.Min(2.4f, 0.35f * Wind.Force);
        if (angler && angler.Kneeling) return; // leans over the side by itself

        // The back goes with the oars, no faster for the quicker stroke: it is the head that would feel it.
        float reach = (sim.Oars[0].Sweep * Mathf.Sign(sim.Oars[0].Command) + sim.Oars[1].Sweep * Mathf.Sign(sim.Oars[1].Command)) * 0.5f * (1 - boat.Stowed);
        float back = -reach * Mathf.Sign(sim.Oars[0].Command + sim.Oars[1].Command);
        var seat = Seat + new Vector3(0, -0.015f * Mathf.Abs(back), 0.11f * back) * Settings.HeadMovement + Leaning;
        Put(boat.transform.TransformPoint(seat), Seat.y - Sole);
        Tip(1);
        eye.localRotation *= Quaternion.Euler(1.5f * back * Settings.HeadMovement, 0, 0);
    }

    /// The view leans with the hull, as much as the settings allow.
    void Tip(float how)
    {
        var level = Quaternion.Euler(0, boat.Sim.Yaw, 0);
        tilt = boat.transform.rotation * Quaternion.Inverse(level);
        eye.rotation = Quaternion.Slerp(Quaternion.identity, tilt, 0.8f * how * Settings.HeadMovement) * eye.rotation;
    }

    void Put(Vector3 eyes, float high)
    {
        eye.localPosition = Vector3.up * high;
        transform.position = eyes - Vector3.up * high;
    }

    /// Turns the view while something is done. Only the change is added, so the mouse stays free throughout.
    void Face(Vector3 to, float pitch, float u, float dt)
    {
        float now = Mathf.SmoothStep(0, 1, u), left = 1 - looked;
        float part = left > 1e-4f ? Mathf.Clamp01((now - looked) / left) : 0;
        looked = now;
        transform.Rotate(0, Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * part, 0);
        walker.Pitch += (pitch - walker.Pitch) * part;
    }

    // ---- getting out

    static readonly Collider[] inWay = new Collider[8];

    /// A place beside the hull where one can stand: the driest, rather where the player looks.
    bool Landing(out Vector3 at)
    {
        var sim = boat.Sim;
        at = default;
        if (sim.Aground < -0.75f) return false;
        float best = -9;
        for (int i = 0; i < 24; i++)
        {
            var local = Quaternion.Euler(0, i * 15, 0) * Vector3.forward;
            var out_ = Quaternion.Euler(0, sim.Yaw, 0) * local;
            var p = sim.At + out_ * (Boat.Rail(local) + 0.5f);
            p.y = sim.Ground(p);
            if (p.y < Deep || p.y > sim.At.y + 1) continue;
            float worth = Mathf.Min(p.y, 0.25f) + 0.12f * Vector3.Dot(out_, transform.forward);
            if (worth <= best || !Clear(p)) continue;
            (best, at) = (worth, p);
        }
        return best > -9;
    }

    bool Clear(Vector3 p)
    {
        int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.7f, p + Vector3.up * 1.5f, 0.3f, inWay, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++) if (inWay[i] != body && !inWay[i].transform.IsChildOf(boat.transform)) return false;
        return true;
    }

    void GetOut()
    {
        if (!Landing(out shore)) return;
        boat.Sim.Still();
        oarsIn = true;
        (from, stand, kick) = (eye.position, eye.localPosition.y, 0);
        Under = null;
        Go(Act.Leave);
    }

    void Step(float dt)
    {
        const float long_ = 1.9f;
        boat.Sim.Tow = Vector3.zero; // one foot on the ground holds it
        float k = Mathf.SmoothStep(0, 1, t / long_);
        Put(Vector3.Lerp(from, shore + Vector3.up * Camper.Standing, k) + Vector3.up * (0.22f * Mathf.Sin(k * Mathf.PI)), Mathf.Lerp(stand, Camper.Standing, k));
        Tip(1 - k);
        if (kick == 0 && k > 0.4f) { kick = 1; boat.Sim.Kick(Vector3.Dot(shore - from, boat.transform.right) > 0 ? 14 : -14, 5); }
        if (t < long_) return;
        boat.Crewed = false;
        var up = boat.Sim.Uphill(boat.Sim.At);
        // Left afloat it would be gone by morning.
        if (boat.Sim.Aground > 0.06f || up == Vector3.zero) { Done(); return; }
        (from, stand, way) = (eye.position, eye.localPosition.y, -up);
        Go(Act.Draw);
    }

    void Draw(float dt)
    {
        var sim = boat.Sim;
        bool there = sim.Aground > 0.12f || t > 3;
        boat.ThroughStones = true;
        sim.Tow = there ? Vector3.zero : -way * (0.6f * Mathf.SmoothStep(0, 1, (t - 0.7f) / 0.5f));
        if (there && t < 3) t = 3;
        // To the rail first.
        var eyes = eye.position;
        Haul(dt);
        float k = Mathf.SmoothStep(0, 1, t / 0.7f);
        if (k < 1) Put(Vector3.Lerp(eyes, eye.position, 1 - Mathf.Pow(1 - k, 60 * dt)), eye.localPosition.y);
        if (t > 3.9f) Done();
    }

    void Done()
    {
        boat.Sim.Tow = null;
        boat.Sim.Held = true;
        boat.ThroughStones = false;
        boat.Crewed = false;
        boat.Stowed = 1;
        Under = null;
        var feet = transform.position;
        feet.y = Mathf.Max(feet.y, boat.Sim.Ground(feet) + 0.03f);
        transform.position = Walker.Free(feet); // the boat was drawn up through stones, the feet with it
        eye.localPosition = Vector3.up * Camper.Standing;
        body.enabled = true;
        walker.Seated = false;
        Go(Act.None);
    }

    /// There is always a way back: who wakes on the island without the boat, or on the shore with the boat out there, finds it at the landing.
    void Strand(float dt)
    {
        if ((steer -= dt) > 0) return;
        steer = 1;
        bool here = Island.On(transform.position);
        if (here == Island.On(boat.Sim.At)) return;
        boat.Sim.Anchor = null; // its rope would drag the boat back across the lake
        boat.Lay(here ? boat.isle : boat.home);
    }
}
