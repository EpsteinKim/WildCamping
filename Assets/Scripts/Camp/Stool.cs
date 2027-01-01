using System;
using UnityEngine;

/// A seat of one's own by the water: a round from the pile by the block, carried down in both arms with F and set on end where one looks (E). One sits on it as on the camp's seats, before the rod on its rest.
/// What is made for it at the fire (Gear) goes with it: the hair pad on top, and beside it a long forked stick that leans out and holds the lantern as high as the chest, from where it lights the rod to its tip.
/// There is one; F at it takes it elsewhere.
public class Stool : Chore
{
    public const float Tall = 0.34f, Wide = 0.105f; // as the round on the block (Chopper)
    public const float Long = 1.6f; // times the size of a rod rest
    const float Grabs = 0.8f, Tips = 1.25f, Gives = 0.2f, Lifts = 0.9f, Lowers = 1.1f, Rises = 0.85f, High = 1.02f, Lean = 24; // s; times the size of a rod rest; the stick's crotch over the ground; degrees

    [Serializable] struct State { public bool there; public Vector3 at; public float yaw; }

    enum Act { None, Lift, Carry, Lower }
    Act act;
    float t, yaw, gaze, bent, sunk;
    Vector3 low, lying; // from the standing eye to the stooping one; and to where it is over a log that lies
    Quaternion sides; // the way a lying log points, level: the hands come to its left and right
    bool lay;
    int waits; // the hand the pile is in the way of: the other tips the log up on its lower edge, it comes to it over the pile, and only then both lift; -1: neither
    float Both => waits < 0 ? Tips : Tips + 0.2f; // s: both have it
    Walker walker;
    Transform seat, log, pad, crook, view, palms; // `palms`: between the hands, its z ahead
    CampSpot spot;
    HandHold[] onLog;
    Grip grip;
    Pose from, to;
    Chopper chopper;
    Rests rests;
    Angler angler;
    Lantern lantern;
    Pouch pouch;
    Collider[] solid;

    /// For sound: taken up, and set down.
    public event Action Took, SetDown;

    public bool There => seat;
    public override bool Busy => act != Act.None;
    public override string Down => act == Act.Carry ? "E로" : null;
    /// It stands, and one sits on it.
    public bool Sat => seat && act == Act.None && camper.On == spot;
    /// It stands within so many metres of the feet.
    public bool Near(float within) => seat && act == Act.None && Flat(seat.position - transform.position).sqrMagnitude < within * within;
    public Vector3 At => seat.position;
    public Vector3? Crook => crook && crook.gameObject.activeSelf ? crook.position : null;

    /// How the lantern hangs from the stick: `top` is its handle's height over its foot. Null while there is no stick, or it is out of the arm's reach.
    public Pose? Hook(float top, float within = 1.9f) =>
        crook && crook.gameObject.activeSelf && act == Act.None && Flat(crook.position - transform.position).sqrMagnitude < within * within ? Hangs(top) : null;
    public bool Holds(Vector3 lamp, float top) => crook && crook.gameObject.activeSelf && act == Act.None && (Hangs(top).position - lamp).sqrMagnitude < 0.05f * 0.05f;
    // Its handle lies in the crotch across the way the stick leans, so that it hangs free before it.
    Pose Hangs(float top) => new(crook.position + Vector3.down * (top - 0.012f), Quaternion.LookRotation(Vector3.Cross(Flat(crook.forward).normalized, Vector3.up)));

    static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        (chopper, rests, angler, lantern, pouch) = (GetComponent<Chopper>(), GetComponent<Rests>(), GetComponent<Angler>(), GetComponent<Lantern>(), GetComponent<Pouch>());
        walker = GetComponent<Walker>();
        Gear.Changed += Dress;
        Register();
    }
    void OnDestroy() => Gear.Changed -= Dress;

    /// Not in Start: it may come before the Camper has begun (ChoreSounds adds this too), and the seat of a journey open by then would be lost.
    void Register() => Save.Part("stool", Keep, s =>
    {
        Clear();
        if (!s.there || !float.IsFinite(s.at.x + s.at.y + s.at.z + s.yaw) || !camper.Within(s.at)) return;
        Build();
        Set(s.at, s.yaw);
        if (lantern) lantern.Settle(); // hung there before it stood
    }, _ => default); // on another land one fetches another

    /// Saved in the arms, it stands where one stood.
    State Keep() => !seat ? default : Busy ? new() { there = true, at = Ground(transform.position), yaw = transform.eulerAngles.y } : new() { there = true, at = seat.position, yaw = yaw };
    Vector3 Ground(Vector3 p) => new(p.x, camper.ground.SampleHeight(p) + camper.ground.transform.position.y, p.z);

    void Clear()
    {
        if (act is Act.Lift or Act.Lower) Rise();
        if (seat) { Pot.Discard(seat.gameObject); Pot.Discard(crook.gameObject); Pot.Discard(view.gameObject); }
        (seat, act) = (null, Act.None);
    }

    void Build()
    {
        seat = new GameObject("Seat of one's own").transform;
        log = Instantiate(chopper.round, seat).transform;
        log.SetLocalPositionAndRotation(Vector3.up * Tall / 2, Quaternion.Euler(90, 0, 0));
        solid = log.GetComponentsInChildren<Collider>();
        view = new GameObject("View from the seat").transform;
        spot = seat.gameObject.AddComponent<CampSpot>();
        (spot.kind, spot.facing) = (CampSpot.Kind.Seat, view);
        pad = new GameObject("Hair pad").transform;
        pad.SetParent(seat, false);
        pad.localPosition = Vector3.up * Tall;
        pad.gameObject.AddComponent<MeshFilter>().sharedMesh = Stuffed();
        pad.gameObject.AddComponent<MeshRenderer>().sharedMaterial = pouch.cloth.GetComponentInChildren<Renderer>(true).sharedMaterial;
        crook = Instantiate(rests.fork).transform;
        crook.name = "Forked stick for the lantern";
        crook.localScale = Vector3.Scale(crook.localScale, new Vector3(1.1f, Long, 1.1f)); // longer, not as thick as a post
        palms = new GameObject("Between the hands").transform;
        palms.SetParent(seat, false);
        palms.localPosition = Vector3.up * Held;
        HandHold Side(Vector3 out_) => new(palms, out_ * (Wide - 0.06f), Vector3.up, out_, 0.06f) { Closed = 0.66f, Full = 0.66f, Tucked = true }; // looking down on it one saw both sleeves end in round stumps
        onLog = new[] { Side(Vector3.left), Side(Vector3.right) };
        Dress();
    }

    const float Held = Tall / 2 + 0.08f; // m over its foot
    Mesh stuffed;
    /// A square of the pouch's linen sewn round the hair, a hand and a half wide: plump to its rounded edge, a little sunk where one sits.
    public Mesh Stuffed()
    {
        if (stuffed) return stuffed;
        const int n = 21;
        const float half = 0.118f, seam = 0.024f; // the ragged bark of the rim came through at 0.02
        var (at, uv, sides) = (new Vector3[2 * n * n], new Vector2[2 * n * n], new System.Collections.Generic.List<int>());
        for (int i = 0; i < n * n; i++)
        {
            // Closer together towards the edge, where it curves.
            float Set(int k) => Mathf.Sin((k * 2f / (n - 1) - 1) * Mathf.PI / 2);
            Vector2 p = new(Set(i % n), Set(i / n)), q = p * p;
            float full = Mathf.Pow(Mathf.Max(0, (1 - q.x * q.x) * (1 - q.y * q.y)), 0.4f), x = p.x * half * Mathf.Sqrt(1 - 0.36f * q.y), z = p.y * half * Mathf.Sqrt(1 - 0.36f * q.x);
            float drawn = 0.003f * full * (1 - full) * (Mathf.Sin(19 * p.x + 2) + Mathf.Sin(23 * p.y)), sunk = 0.011f * Mathf.Exp(-3.5f * (q.x + q.y));
            at[i] = new Vector3(x, seam + 0.028f * full + drawn - sunk, z);
            at[i + n * n] = new Vector3(x, seam - 0.022f * full, z);
            uv[i] = uv[i + n * n] = p * 0.28f;
            if (i % n == n - 1 || i / n == n - 1) continue;
            foreach (int k in new[] { 0, n, 1, 1, n, n + 1 }) sides.Add(i + k);
            foreach (int k in new[] { 0, 1, n, 1, n + 1, n }) sides.Add(i + k + n * n);
        }
        stuffed = new Mesh { name = "Hair pad", vertices = at, uv = uv };
        stuffed.SetTriangles(sides, 0);
        stuffed.RecalculateNormals();
        stuffed.RecalculateTangents();
        return stuffed;
    }

    void Dress()
    {
        if (!this) { Gear.Changed -= Dress; return; } // of a world left behind
        if (!seat) return;
        bool soft = Gear.Level(Gear.Thing.Seat) > 0;
        pad.gameObject.SetActive(soft);
        float plump = Gear.Level(Gear.Thing.Seat) > 1 ? 1.6f : 1; // its underside stays on the wood
        (pad.localScale, pad.localPosition) = (new Vector3(1, plump, 1), Vector3.up * Tall);
        crook.gameObject.SetActive(act == Act.None && Gear.Level(Gear.Thing.Crook) > 0);
        spot.top = Vector3.up * (Tall + (soft ? 0.035f * plump : 0));
    }

    /// Stood on end, a finger deep in the gravel; the stick to the left of who looks out over the water, leaning out ahead of him.
    void Set(Vector3 at, float turn)
    {
        yaw = turn;
        seat.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0));
        foreach (var c in solid) c.enabled = true;
        var foot = Ground(seat.TransformPoint(-0.6f, 0, 0.12f));
        var ahead = Quaternion.Euler(0, turn - 25, 0) * Vector3.forward;
        var across = Vector3.Cross(Vector3.up, ahead);
        var turned = Quaternion.AngleAxis(Lean, across) * Quaternion.LookRotation(across);
        crook.SetPositionAndRotation(foot + turned * Vector3.up * (High / Mathf.Cos(Lean * Mathf.Deg2Rad)), turned);
        act = Act.None;
        Dress();
    }

    bool Free => camper.HandsFree && !camper.Seated && !(angler && (angler.Thrown || angler.Engaged)); // with the line out F is the rod's

    /// Said along with what the block or the seat offers.
    public string Aside(CampSpot looked) => !Free ? "" : seat ? looked == spot ? "   F  들고 옮기기" : "" : Is(looked, CampSpot.Kind.Block) && chopper && chopper.Spare ? "   F  앉을 통나무 들기" : "";

    public override string Offer(CampSpot looked) => act == Act.Carry ? "E  앉을 자리로 내려놓기" : "";

    public override void Use(CampSpot looked)
    {
        if (act != Act.Carry) return;
        if (!Floor(out var at, out _)) { Hint.Say("여기에는 통나무를 세울 수 없습니다. 물가의 평평한 땅을 보세요"); return; }
        yaw = transform.eulerAngles.y;
        (from, to) = (new(seat.position, seat.rotation), new(at + Vector3.down * 0.012f, Quaternion.Euler(0, yaw, 0)));
        (act, t) = (Act.Lower, 0);
        Stoop(at + Vector3.up * Held);
    }

    void Take()
    {
        var facing = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        if (seat)
        {
            if (lantern) lantern.Unhook();
            // Its root turns to who takes it, so that the hands come to left and right; what is seen of it stays as it stood.
            Quaternion wood = log.rotation, cloth = pad.rotation;
            seat.rotation = facing;
            (log.rotation, pad.rotation) = (wood, cloth);
            from = new(seat.position, facing);
        }
        else
        {
            // As it lay on the pile, the end farther off to come up.
            var lay = chopper.Give();
            var up = lay.rotation * Vector3.back;
            if (Vector3.Dot(up, transform.forward) < 0) up = -up;
            Build();
            from = new(lay.position - up * Tall / 2, Quaternion.FromToRotation(Vector3.up, up) * facing);
            seat.SetPositionAndRotation(from.position, from.rotation);
            log.SetPositionAndRotation(lay.position, lay.rotation);
        }
        to = new(from.position, facing);
        var axis = from.rotation * Vector3.up;
        lay = axis.y < 0.7f;
        sides = lay ? Quaternion.LookRotation(Flat(axis)) : facing;
        foreach (var c in solid) c.enabled = false;
        (act, t, grip, sunk) = (Act.Lift, 0, null, 0);
        var middle = from.position + (lay ? axis * Tall / 2 : Vector3.up * Held);
        float left = lay ? Through(middle, -1) : 0, right = lay ? Through(middle, 1) : 0;
        waits = Mathf.Max(left, right) < 0.02f ? -1 : left > right ? 0 : 1;
        // Stood on end it is on the ground, a radius lower, and drawn clear of the pile to where the arm passes beside that.
        if (lay) to.position += Vector3.down * Wide + (waits < 0 ? Vector3.zero : facing * new Vector3(waits == 0 ? 0.24f : -0.24f, 0, 0.03f));
        Stoop(to.position + Vector3.up * (waits < 0 ? Held : Held + 0.13f));
        lying = Over(middle);
        Dress();
        Took?.Invoke();
        if (Hint.First("seat taken")) Hint.Say("물가로 가져가 앉을 데를 보고 E로 세우세요. 받침에 걸친 낚싯대 곁이 좋습니다");
    }

    /// From the standing eye to where it is over what the hands hold, so near that the arms hang down to it bent. Stretched out from higher up, both were seen to the shoulder, where the sleeves end.
    Vector3 Over(Vector3 hands)
    {
        var over = transform.InverseTransformPoint(hands + Vector3.up * 0.47f);
        return Vector3.ClampMagnitude(new Vector3(over.x, 0, Mathf.Max(0, over.z - 0.28f)), 1.4f) + Vector3.up * (Mathf.Clamp(over.y, 0.6f, Camper.Standing) - Camper.Standing);
    }

    /// How deep the arm on this side would go through the others of the pile, bent down to a log that lies there.
    float Through(Vector3 hands, int side)
    {
        var facing = transform.rotation;
        Vector3 shoulder = transform.TransformPoint(Vector3.up * Camper.Standing + Over(hands)) + facing * new Vector3(side * 0.21f, -0.31f, -0.09f), wrist = hands + sides * new Vector3(side * (Wide + 0.03f), 0, -0.05f);
        var elbow = HandShape.Middle(shoulder, wrist, HandShape.UpperArm, HandShape.Forearm, wrist + facing * Pole(side) - shoulder);
        float deep = 0;
        foreach (Transform round in chopper.rounds) if (round.gameObject.activeSelf)
            for (int k = 0; k < 12; k++)
            {
                var q = Quaternion.Inverse(round.rotation) * ((k < 6 ? Vector3.Lerp(shoulder, elbow, k / 6f) : Vector3.Lerp(elbow, wrist, (k - 6) / 6f)) - round.position);
                deep = Mathf.Max(deep, Mathf.Min(Wide + 0.045f - new Vector2(q.x, q.y).magnitude, Tall / 2 + 0.045f - Mathf.Abs(q.z)));
            }
        return deep;
    }
    // From the wrist to where the elbow lies, seen from the body.
    static Vector3 Pole(int side) => new(side * 0.4f, -0.2f, -0.85f);

    void Stoop(Vector3 hands)
    {
        low = Over(hands);
        (gaze, bent) = ((57 - walker.Pitch) * Settings.HeadMovement, 0);
        walker.Seated = true; // the feet stay
    }

    /// `how` far down, 0 to 1.
    void Bend(float how)
    {
        // The steeper one looks down, the nearer: the shoulders stay out of the view, and from there the arms were 16 cm short.
        var nearer = new Vector3(0, -0.08f, 0.09f) * Mathf.InverseLerp(57, 78, walker.Pitch);
        // Ahead before down, and up before back: with the log in the arms the straight way went through the pile.
        var over = (act == Act.Lift ? Vector3.Lerp(lying, low, Ease(Grabs - 0.1f, Tips, t)) : low) + nearer;
        float ahead = 1 - Mathf.Pow(1 - how, 1.8f);
        eye.localPosition = Vector3.up * Camper.Standing + new Vector3(over.x * ahead, over.y * how, over.z * ahead);
        walker.Pitch += gaze * (how - bent);
        bent = how;
    }

    void Rise()
    {
        Bend(0);
        walker.Seated = false;
    }

    public override void Tick(float dt, Press press)
    {
        t += dt;
        Warmth.Padded = Sat && Gear.Level(Gear.Thing.Seat) > 0;
        if (Warmth.Padded) Gear.Used(Gear.Thing.Seat);
        if (act == Act.None)
        {
            if (seat) Look();
            if (Aside(press.spot) != "" && !(pouch && pouch.Open) && Controls.Pressed(UnityEngine.InputSystem.Key.F)) Take();
            return;
        }
        if (act != Act.Lower)
        {
            // Down, the hands to its sides, it is tipped on end, then up with it.
            float tipped = act == Act.Lift ? Ease(Grabs - 0.1f, Tips, t) : 1;
            for (int i = 0; i < 2; i++)
            {
                // Knees and back go down first, then the hands out, the elbows below them and close to the ribs; round a lying log the fingers are more open.
                onLog[i].Full = Mathf.Lerp(lay ? 0.5f : 0.66f, 0.66f, tipped);
                onLog[i].Closed = onLog[i].Full * (act == Act.Lift ? (i == waits ? Mathf.InverseLerp(Tips - 0.1f, Both, t) : Mathf.InverseLerp(0.35f, Grabs, t)) : 1);
                // The hip is down among the pile. From higher up it came in large, its fingers spread as if it waved.
                onLog[i].From = i == waits ? new Vector3((i * 2 - 1) * 0.3f, -0.4f, -0.08f) : null;
                onLog[i].Curled = i == waits ? 0.6f : 0;
                onLog[i].Elbow = act == Act.Lift ? Quaternion.Euler(0, transform.eulerAngles.y, 0) * Pole(i * 2 - 1) : null;
            }
            for (int i = 0; i < 2; i++) camper.Held[i] = onLog[i].Closed > 0 ? onLog[i] : null; // on its way from the hip no sooner than it goes
            if (act == Act.Lift)
            {
                var eyes = eye.position + Vector3.up * sunk;
                Bend(Ease(0, 0.55f, t) * (1 - Ease(Both + Gives, Both + Gives + Lifts, t)));
                grip?.Along(eye.position - eyes); // it stayed behind the rising body, and the hands came off it by 25 cm
                // Its weight comes onto the arms: the knees give a little before they straighten.
                sunk = 0.045f * Ease(Both - 0.05f, Both + Gives, t) * (1 - Ease(Both + Gives, Both + Gives + 0.45f, t));
                eye.localPosition += Vector3.down * sunk;
                if (t < Both)
                {
                    // On the lower edge of its foot, which slides on the ground.
                    var turn = Quaternion.Slerp(from.rotation, to.rotation, tipped);
                    var at = Vector3.Lerp(from.position, to.position, tipped);
                    float up = (turn * Vector3.up).y;
                    if (lay) at.y = to.position.y + Wide * Mathf.Sqrt(Mathf.Max(0, 1 - up * up));
                    seat.SetPositionAndRotation(at, turn);
                }
                // It turns between the palms: held as if it stood, the hands pointed at the ground there and both elbows stood up in the view.
                palms.SetPositionAndRotation(seat.TransformPoint(Vector3.up * Mathf.Lerp(lay ? Tall / 2 : Held, Held, tipped)), Quaternion.Slerp(Quaternion.Slerp(sides, to.rotation, tipped), seat.rotation, lay ? Mathf.Lerp(0.35f, 1, tipped) : 1));
                if (t < Both + Gives) return;
                if (t > Both + Gives + Lifts) { Rise(); act = Act.Carry; }
            }
            // The steeper one looks down on it, the closer to the body, or the arms would not reach it from shoulders out of the view.
            (grip ??= new Grip(seat, eye, Lifts)).Hold(dt, new Vector3(0, -0.4f - Tall / 2, Mathf.Lerp(0.46f, 0.38f, Mathf.InverseLerp(15, 50, walker.Pitch))), Quaternion.identity, 0.7f);
            return;
        }
        Bend(Ease(0, Lowers, t) * (1 - Ease(Lowers + 0.15f, Lowers + Rises, t)));
        float k = Ease(0, Lowers, t);
        seat.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k), Quaternion.Slerp(from.rotation, to.rotation, k));
        if (t < Lowers + 0.1f) (camper.Held[0], camper.Held[1]) = (onLog[0], onLog[1]);
        else if (t - dt < Lowers + 0.1f) SetDown?.Invoke();
        if (t < Lowers + Rises) return;
        Rise();
        Set(to.position, yaw);
        if (Hint.First("seat set")) Hint.Say("앉을 자리가 생겼다. 통나무를 보고 E로 앉습니다. 앉은 채 낚싯대를 걸치고 방울을 기다릴 수 있습니다");
    }

    /// Whoever sits down turns to the fire near by, or to the tip of the rod that waits, else out the way it was set.
    void Look()
    {
        if (camper.On == spot) return;
        var fire = camper.fire.transform.position;
        view.position = Flat(fire - seat.position).sqrMagnitude < 9 ? fire
            : angler && angler.Laid && (angler.Tip - seat.position).sqrMagnitude < 49 ? angler.Tip + Vector3.down * 0.7f : seat.position + seat.forward * 8;
    }
}
