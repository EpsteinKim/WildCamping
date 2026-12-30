using System;
using UnityEngine;

/// A seat of one's own by the water: a round from the pile by the block, carried down in both arms with F and set on end where one looks (E). One sits on it as on the camp's seats, before the rod on its rest.
/// What is made for it at the fire (Gear) goes with it: the hair pad on top, and beside it a long forked stick that leans out and holds the lantern as high as the chest, from where it lights the rod to its tip.
/// There is one; F at it takes it elsewhere.
public class Stool : Chore
{
    public const float Tall = 0.34f, Wide = 0.105f; // as the round on the block (Chopper)
    const float Lifts = 1.1f, Lowers = 0.75f, Long = 1.6f, High = 1.02f, Lean = 24; // s; times the size of a rod rest; the stick's crotch over the ground; degrees

    [Serializable] struct State { public bool there; public Vector3 at; public float yaw; }

    enum Act { None, Lift, Carry, Lower }
    Act act;
    float t, yaw;
    Transform seat, pad, crook, view;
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
        if (seat) { Pot.Discard(seat.gameObject); Pot.Discard(crook.gameObject); Pot.Discard(view.gameObject); }
        (seat, act) = (null, Act.None);
    }

    void Build()
    {
        seat = new GameObject("Seat of one's own").transform;
        var log = Instantiate(chopper.round, seat).transform;
        log.SetLocalPositionAndRotation(Vector3.up * Tall / 2, Quaternion.Euler(90, 0, 0));
        solid = log.GetComponentsInChildren<Collider>();
        view = new GameObject("View from the seat").transform;
        spot = seat.gameObject.AddComponent<CampSpot>();
        (spot.kind, spot.facing) = (CampSpot.Kind.Seat, view);
        // The pouch's cloth filled and folded flat: as wide as the wood and a little over its edge.
        pad = new GameObject("Hair pad").transform;
        pad.SetParent(seat, false);
        var cloth = Instantiate(pouch.folded, pad);
        cloth.gameObject.SetActive(true);
        cloth.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        var box = new Bounds();
        bool any = false;
        foreach (var f in cloth.GetComponentsInChildren<MeshFilter>())
            foreach (var corner in new[] { f.sharedMesh.bounds.min, f.sharedMesh.bounds.max })
            {
                var p = pad.InverseTransformPoint(f.transform.TransformPoint(corner));
                if (any) box.Encapsulate(p); else (box, any) = (new Bounds(p, Vector3.zero), true);
            }
        var size = Vector3.one * (2.1f * Wide / Mathf.Max(0.01f, box.size.x, box.size.z)); // drawn higher, its folds were waves
        pad.localScale = size;
        pad.localPosition = Vector3.up * (Tall - 0.004f) - Vector3.Scale(size, box.center - Vector3.up * box.extents.y);
        crook = Instantiate(rests.fork).transform;
        crook.name = "Forked stick for the lantern";
        crook.localScale = Vector3.Scale(crook.localScale, new Vector3(1.1f, Long, 1.1f)); // longer, not as thick as a post
        HandHold Side(Vector3 out_) => new(seat, out_ * (Wide - 0.06f) + Vector3.up * (Tall / 2 + 0.08f), Vector3.up, out_, 0.06f) { Closed = 0.66f };
        onLog = new[] { Side(Vector3.left), Side(Vector3.right) };
        Dress();
    }

    void Dress()
    {
        if (!this) { Gear.Changed -= Dress; return; } // of a world left behind
        if (!seat) return;
        bool soft = Gear.Level(Gear.Thing.Seat) > 0;
        pad.gameObject.SetActive(soft);
        crook.gameObject.SetActive(act == Act.None && Gear.Level(Gear.Thing.Crook) > 0);
        spot.top = Vector3.up * (Tall + (soft ? 0.025f : 0));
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
    }

    void Take()
    {
        if (seat)
        {
            if (lantern) lantern.Unhook();
        }
        else
        {
            var at = chopper.Give();
            Build();
            seat.SetPositionAndRotation(at, Quaternion.Euler(0, transform.eulerAngles.y, 0));
        }
        foreach (var c in solid) c.enabled = false;
        (act, t, grip) = (Act.Lift, 0, new Grip(seat, eye, Lifts));
        Dress();
        Took?.Invoke();
        if (Hint.First("seat taken")) Hint.Say("물가로 가져가 앉을 데를 보고 E로 세우세요. 받침에 걸친 낚싯대 곁이 좋습니다");
    }

    public override void Tick(float dt, Press press)
    {
        t += dt;
        Warmth.Padded = Sat && Gear.Level(Gear.Thing.Seat) > 0;
        if (act == Act.None)
        {
            if (seat) Look();
            if (Aside(press.spot) != "" && !(pouch && pouch.Open) && Controls.Pressed(UnityEngine.InputSystem.Key.F)) Take();
            return;
        }
        float down = act == Act.Lift ? 1 - Ease(0.1f, Lifts, t) : act == Act.Lower ? Ease(0, Lowers, t) * (1 - Ease(Lowers + 0.1f, Lowers + 0.7f, t)) : 0;
        eye.localPosition = Vector3.up * Camper.Standing + new Vector3(0, -0.8f, 0.35f) * down;
        if (act != Act.Lower)
        {
            foreach (var h in onLog) h.Closed = 0.66f * Mathf.Clamp01(t / 0.3f);
            grip.Hold(dt, new Vector3(0, -0.4f - Tall / 2, 0.5f), Quaternion.identity, 0.7f);
            (camper.Held[0], camper.Held[1]) = (onLog[0], onLog[1]);
            if (act == Act.Lift && t > Lifts) act = Act.Carry;
            return;
        }
        float k = Ease(0, Lowers, t);
        seat.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, k), Quaternion.Slerp(from.rotation, to.rotation, k));
        if (t < Lowers + 0.1f) (camper.Held[0], camper.Held[1]) = (onLog[0], onLog[1]);
        else if (t - dt < Lowers + 0.1f) SetDown?.Invoke();
        if (t < Lowers + 0.7f) return;
        eye.localPosition = Vector3.up * Camper.Standing;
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
