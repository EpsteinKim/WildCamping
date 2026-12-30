using System;
using UnityEngine;

/// A seat of one's own by the water: a round from the pile by the block, carried down in both arms with F and set on end where one looks (E). One sits on it as on the camp's seats, before the rod on its rest.
/// What is made for it at the fire (Gear) goes with it: the hair pad on top, and beside it a long forked stick that leans out and holds the lantern as high as the chest, from where it lights the rod to its tip.
/// There is one; F at it takes it elsewhere.
public class Stool : Chore
{
    public const float Tall = 0.34f, Wide = 0.105f; // as the round on the block (Chopper)
    public const float Long = 1.6f; // times the size of a rod rest
    const float Grabs = 0.7f, Tips = 1.15f, Lifts = 0.9f, Lowers = 1.1f, Rises = 0.85f, High = 1.02f, Lean = 24; // s; times the size of a rod rest; the stick's crotch over the ground; degrees

    [Serializable] struct State { public bool there; public Vector3 at; public float yaw; }

    enum Act { None, Lift, Carry, Lower }
    Act act;
    float t, yaw, gaze, bent;
    Vector3 low; // from the standing eye to the stooping one
    Walker walker;
    Transform seat, log, pad, crook, view;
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
    }
    void OnDestroy() => Gear.Changed -= Dress;

    void Start() => Save.Part("stool", Keep, s =>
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
        HandHold Side(Vector3 out_) => new(seat, out_ * (Wide - 0.06f) + Vector3.up * (Tall / 2 + 0.08f), Vector3.up, out_, 0.06f) { Closed = 0.66f, Tucked = true }; // looking down on it one saw both sleeves end in round stumps
        onLog = new[] { Side(Vector3.left), Side(Vector3.right) };
        Dress();
    }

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
        Stoop(at);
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
        foreach (var c in solid) c.enabled = false;
        (act, t, grip) = (Act.Lift, 0, null);
        Stoop(from.position);
        Dress();
        Took?.Invoke();
        if (Hint.First("seat taken")) Hint.Say("물가로 가져가 앉을 데를 보고 E로 세우세요. 받침에 걸친 낚싯대 곁이 좋습니다");
    }

    /// Down to wood that stands or is to stand at `foot`: the eyes over it, so near that the arms hang down to it bent. Stretched out from higher up, both were seen to the shoulder, where the sleeves end.
    void Stoop(Vector3 foot)
    {
        var over = transform.InverseTransformPoint(foot + Vector3.up * (Tall / 2 + 0.08f + 0.47f));
        low = Vector3.ClampMagnitude(new Vector3(over.x, 0, Mathf.Max(0, over.z - 0.28f)), 1.4f) + Vector3.up * (Mathf.Clamp(over.y, 0.65f, Camper.Standing) - Camper.Standing);
        (gaze, bent) = ((57 - walker.Pitch) * Settings.HeadMovement, 0);
        walker.Seated = true; // the feet stay
    }

    /// `how` far down, 0 to 1.
    void Bend(float how)
    {
        eye.localPosition = Vector3.up * Camper.Standing + low * how;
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
            foreach (var h in onLog) h.Closed = 0.66f * Mathf.InverseLerp(0.15f, Grabs, t);
            (camper.Held[0], camper.Held[1]) = (onLog[0], onLog[1]);
            if (act == Act.Lift)
            {
                var eyes = eye.position;
                Bend(Ease(0, Grabs, t) * (1 - Ease(Tips, Tips + Lifts, t)));
                grip?.Along(eye.position - eyes); // it stayed behind the rising body, and the hands came off it by 25 cm
                float up = Ease(Grabs - 0.1f, Tips, t);
                if (t < Tips) seat.SetPositionAndRotation(from.position + Vector3.up * (0.12f * up), Quaternion.Slerp(from.rotation, to.rotation, up));
                if (t < Tips) return;
                if (t > Tips + Lifts) { Rise(); act = Act.Carry; }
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
