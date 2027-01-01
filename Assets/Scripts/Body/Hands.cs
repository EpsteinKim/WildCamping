using UnityEngine;

/// The player's two arms. On the wall they follow Climber.Hands; with the rod out, the right hand holds it and the left one
/// turns the reel, helps with the cast, holds the line over a landed fish, or lies under one that is let go.
/// A big fish takes both: the right one leaves the rod to the crook of the arm and grips the stem of the tail.
/// In camp they hold what Camper.Held says. Otherwise they are out of sight.
[DefaultExecutionOrder(61)]
public class Hands : MonoBehaviour
{
    public Arm left, right;

    enum Job { Crank, Butt, Water, Strip, Unhook, Free, Fit, Neck, Net, Tail, Rest, Held }
    const float Idle = 1.2f; // seconds until a left hand with nothing to do goes down out of the view

    readonly HandPose onRod = new(), onCrank = new(), onButt = new(), onLine = new(), belly = new(), onPalm = new(), inFork = new(), onNeck = new(), photo = new(), stout = new(), onNet = new(), letGo = new(), now = new(), from = new(), holding = new(), fist = new();
    Arm[] arms;
    Angler angler;
    Climber climber;
    Camper camper;
    Camera view;
    Transform eye, rod;
    Job job;
    Tackle gripped;
    bool fromButt;
    Quaternion onKnob; // how the winding hand lies on it, in the rod's space
    float crossed = 1, lowered, inAir, neckThick, turnedOver, slack, bow, raised, raisedSpeed, finger, idle, step, fought, hauled, asked, unwound, parted, pitch, rises, under = 16; // under: degrees the palm is turned under the grip
    readonly HandPose[] freed = { new(), new() }; // how each hand last held something, from the eye and turned with the body
    static readonly Vector3 idleThumb = new HandPose().Thumb;
    readonly float[] since = { 1, 1 };            // 0 to 1: it has let go and sinks to the hip
    readonly HandHold[] last = new HandHold[2];
    readonly HandPose[] leaving = { new(), new() }; // how it was when it set out for the next, level with the eye
    readonly float[] lasts = new float[2];
    readonly float[] passing = new float[2];      // seconds left on the way from an empty hold to the next
    readonly Vector3[] elbows = new Vector3[2], elbowSpeeds = new Vector3[2], // from the eye, turned with the body
        rolled = new Vector3[2], // which way each elbow stands off the line from shoulder to hand
        wrists = new Vector3[2]; // where each hand was, from the eye
    Vector3 knobAt;
    readonly Trunk chest = new();
    readonly Vector3[] drawnOut = new Vector3[2], drawnSpeed = new Vector3[2]; // how far each shoulder goes with an elbow that has no other way
    readonly bool[] wasFar = { true, true }, works = new bool[2]; // this arm reached for something in the last frame
    HandHold onHook, onShank, onEnd; // only for how the fingers bend, and in the view's axes
    Vector3 leftAt;     // where the right hand let go of the rod it laid down, in the view
    Quaternion leftTurn;

    void Start() => Setup();
    void LateUpdate() => Draw(Mathf.Min(Time.deltaTime, 0.1f));

    public void Setup()
    {
        arms = new[] { Instantiate(left), Instantiate(right) };
        foreach (var a in arms) { a.Bind(); Bounce.On(a); a.gameObject.SetActive(false); }
        // Head and trunk of one who kneels over the water are only a shadow: with the sun behind it lies over hands and fish.
        foreach (var (kind, at, size) in new[] { (PrimitiveType.Sphere, new Vector3(0, 0, -0.08f), new Vector3(0.19f, 0.24f, 0.21f)), (PrimitiveType.Capsule, new Vector3(0, -0.16f, -0.4f), new Vector3(0.42f, 0.36f, 0.26f)) })
        {
            if (!trunk) (trunk = new GameObject("Trunk").transform).SetParent(transform, false);
            var part = Arm.Bare(kind).GetComponent<MeshRenderer>();
            (part.shadowCastingMode, part.sharedMaterial) = (UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, arms[0].GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial);
            part.transform.SetParent(trunk, false);
            part.transform.SetLocalPositionAndRotation(at, kind == PrimitiveType.Capsule ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
            part.transform.localScale = size;
        }
        trunk.gameObject.SetActive(false);
        angler = GetComponent<Angler>();
        climber = GetComponent<Climber>();
        camper = GetComponent<Camper>();
        eye = (view = GetComponentInChildren<Camera>()).transform;
    }

    public void Draw(float dt)
    {
        step = dt;
        alive += dt;
        {
            var level = Quaternion.Inverse(Quaternion.Euler(0, eye.eulerAngles.y, 0));
            Vector3 Rest(int side) => level * (Shoulder(eye, side) - eye.position);
            var past = angler ? angler.Overshot : default;
            chest.Step(dt, eye.eulerAngles.y, angler ? angler.DrawnBack : 0, hauled * fought, angler ? angler.Walking : 0, angler ? angler.Strode : 0, Rest(-1), Rest(1), works[0] ? wrists[0] - past : null, works[1] ? wrists[1] - past : null);
            works[0] = works[1] = false;
        }
        bool climbing = climber && climber.Climbing, fishing = !climbing && angler && angler.enabled && angler.Rod
            && (!angler.Laid || angler.Picking > 0 || raised > 0.03f && !(camper && (camper.Held[0] != null || camper.Held[1] != null))); // the rod laid down, they draw back out of sight
        if (!fishing) raised = raisedSpeed = 0;
        bool camping = !climbing && !fishing && camper;
        for (int i = 0; i < 2; i++) arms[i].gameObject.SetActive(climbing || fishing || camping && (camper.Held[i] != null || since[i] < 1));
        if (!camping) since[0] = since[1] = 1;
        else
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0);
                var hip = new Vector3(side * 0.22f, -0.55f, 0.12f);
                if (camper.Held[i] is { } held && held.on)
                {
                    raised = 1; // the thing itself comes up from below, and the hand with it
                    bool passes = held != last[i] && since[i] == 0 && last[i] is { Empty: true };
                    if (held != last[i]) passing[i] = 0;
                    last[i] = held;
                    held.Place(side, holding);
                    if (held.Turns > 0) Turn(holding, held.Middle, held.Along, side, held.Turns, held.Elbow);
                    // A hand that reaches for something comes from beside the hip, as fast as people do (Tools/hands/mocap.py), and closes as it arrives.
                    if (held.Closed < 1) holding.Wrist = Vector3.Lerp(eye.position + ahead * (held.From ?? hip), holding.Wrist, Mathf.SmoothStep(0, 1, Mathf.Pow(held.Arrived / 0.75f, 0.924f)));
                    if (passes)
                    {
                        leaving[i].Set(freed[i]);
                        passing[i] = lasts[i] = Mathf.Clamp(0.2f + 0.7f * Vector3.Distance(eye.position + ahead * freed[i].Wrist, holding.Wrist), 0.3f, 0.55f);
                    }
                    if (passing[i] > dt)
                    {
                        // It lets go, goes low round to the next with loose fingers, and closes there.
                        passing[i] -= dt;
                        float u = 1 - passing[i] / lasts[i], k = Mathf.SmoothStep(0, 1, u);
                        var set = eye.position + ahead * leaving[i].Wrist;
                        float loose = Mathf.Sin(Mathf.PI * u) * Mathf.InverseLerp(0.04f, 0.15f, Vector3.Distance(set, holding.Wrist));
                        (holding.Wrist, holding.Rotation) = (Vector3.Lerp(set, holding.Wrist, k) + ahead * new Vector3(0, -0.04f, -0.03f) * loose, Quaternion.Slerp(ahead * leaving[i].Rotation, holding.Rotation, k));
                        holding.Fingers(leaving[i], holding, k);
                        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = Mathf.Lerp(holding.Bend[f, j], HandShape.Loose(f, j, 0.6f), 0.8f * loose);
                    }
                    // Round a stick or a cup held for minutes a finger eases now and then and closes again; thumb and forefinger, which may pinch, stay.
                    if (held.Closed >= 1) for (int f = 2; f < 5; f++) { float eases = Stir(f, out _, 5.3f * i); holding.Bend[f, 0] -= 6 * eases; holding.Bend[f, 1] -= 5 * eases; }
                    Reach(holding, side, along: held.Elbow, placed: held.Elbow != null, tucked: held.Tucked);
                    freed[i].Set(holding);
                    (freed[i].Wrist, freed[i].Rotation, since[i]) = (Quaternion.Inverse(ahead) * (holding.Wrist - eye.position), Quaternion.Inverse(ahead) * holding.Rotation, 0);
                }
                else if (since[i] < 1)
                {
                    // Let go, a hand goes limp (one that lay palm up under something slips out to the side and down, and the forearm turns it thumb up on the way): the wrist sinks, the fingers fall one after the other, and the left is a little behind the right.
                    since[i] = Mathf.Min(1, since[i] + dt / (side < 0 ? 0.46f : 0.38f));
                    float palmUp = Mathf.Clamp01(-(freed[i].Rotation * Vector3.up).y), away = Mathf.Lerp(Mathf.SmoothStep(0, 1, since[i]), 1 - (1 - since[i]) * (1 - since[i]), palmUp); // from under a thing at once, before it comes down on the fingers
                    holding.Set(freed[i]);
                    float turns = Mathf.Min(1, since[i] * 2), slips = palmUp * Mathf.Sin(Mathf.PI * away);
                    holding.Thumb = Vector3.Slerp(freed[i].Thumb, idleThumb, turns);
                    var rolled = freed[i].Rotation * Quaternion.Euler(0, 0, side * (Mathf.Asin(palmUp) * Mathf.Rad2Deg * (1 - (1 - turns) * (1 - turns)) - 10 * away * (1 - palmUp)));
                    (holding.Wrist, holding.Rotation) = (eye.position + ahead * (Vector3.Lerp(freed[i].Wrist, hip, away) + new Vector3(side * 0.05f, -0.05f, 0) * slips), ahead * rolled * Quaternion.Euler((side < 0 ? 26 : 18) * away * (rolled * Vector3.up).y, 0, 0)); // down, whichever way the palm looks
                    if (camper.ground) holding.Wrist.y = Mathf.Max(holding.Wrist.y, Mathf.Min(eye.position.y + freed[i].Wrist.y, camper.ground.SampleHeight(holding.Wrist) + camper.ground.transform.position.y + 0.08f)); // the bank rises towards the hip
                    for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = Mathf.Lerp(freed[i].Bend[f, j], HandShape.Loose(f, j, side < 0 ? 0.15f : 0.35f) + 5 * Mathf.Sin(f * 2.3f + i), since[i] * 3.5f - 0.12f * (side < 0 ? f : 4 - f));
                    Reach(holding, side, rising: false, tucked: last[i] is { Tucked: true }); // from where it was: risen from below like a hand that comes, it leapt down 45 cm in the frame it let go
                }
                else continue;
                arms[i].Pose(holding);
            }
        for (int i = 0; i < 2; i++) { if (climbing) arms[i].Pose(climber.Hands[i]); arms[i].Join(climbing); }
        if (fishing) Fish(dt);
        bool over = fishing && angler.Kneeling;
        if (over) trunk.SetPositionAndRotation(eye.position, Quaternion.Euler(0, eye.eulerAngles.y, 0));
        // Round the fish the net of light on the stones is faint (LightNet.hlsl): among it nobody saw the fish wake.
        // It goes with the fish on its way out, and comes back softly.
        if (over || hush > 0)
        {
            hush = Mathf.MoveTowards(hush, over ? 1 : 0, dt / (over ? 0.4f : 1.5f));
            var at = angler.Going;
            Shader.SetGlobalVector(netHush, hush > 0 ? new Vector4(at.x, at.z, 0.7f, 1 - 0.75f * hush) : default);
        }
        if (trunk.gameObject.activeSelf != over) trunk.gameObject.SetActive(over);
    }
    Transform trunk;
    float hush, beat;
    static readonly int netHush = Shader.PropertyToID("_NetHush");

    void Fish(float dt)
    {
        if (!rod || gripped != angler.Way) Lay();
        // Up into view when the rod comes out.
        raisedSpeed += (((angler.Laid ? 0 : 1) - raised) * 90 - raisedSpeed * 17) * Mathf.Min(dt, 0.033f);
        raised += raisedSpeed * Mathf.Min(dt, 0.033f);
        if (angler.Picking > 0) (raised, raisedSpeed) = (1, 0); // it comes from beside the hip, below

        hauled = Mathf.Lerp(hauled, Mathf.InverseLerp(0.5f, 8, angler.Sim.Tension), 1 - Mathf.Exp(-dt / 0.25f)); // 8 N: the drag
        fought = Mathf.MoveTowards(fought, angler.Sim.Fish == FishState.Hooked && angler.Way != Tackle.Fly ? 1 : 0, dt / 0.5f);
        var turned = rod.InverseTransformPoint(angler.Knob.position);
        idle = (turned - knobAt).sqrMagnitude > 1e-7f || angler.Reel || angler.Casting || job == Job.Butt || job == Job.Crank && crossed < 1 || angler.Sim.Fish == FishState.Hooked || angler.LineOut ? 0 : idle + dt; // with the line out it waits on the handle, as filmed (xbeaWxipvXg 45.4 s): from below the view it came half a second after the strike, an open claw in the air
        knobAt = turned;
        // An angler who only holds the fish takes the hand off the handle; to wind, and while the rod goes up, it is on it.
        rises = Mathf.Lerp(rises, dt > 0 ? (rod.forward.y - pitch) / dt : 0, 1 - Mathf.Exp(-dt / 0.1f));
        pitch = rod.forward.y;
        unwound = angler.Reel || rises > 0.12f || job != Job.Crank || crossed < 1 || angler.Sim.Fish != FishState.Hooked ? 0 : unwound + dt;
        parted = Mathf.MoveTowards(parted, unwound > 2.5f && angler.Way != Tackle.Fly ? 1 : 0, dt / (unwound > 0 ? 0.55f : 0.22f));
        var other = camper ? camper.Held[0] : null; // the anchor, with the rod in the right hand
        var want = other != null ? Job.Held : angler.Lowered > 0 || angler.Exchanging || angler.Kneeling && angler.Opened > 0.9f && !angler.Lingers ? Job.Free : angler.Fitting ? Job.Fit : angler.OnNet ? Job.Net : angler.Eel && (angler.Kneeling || angler.Keeping || angler.LeftToFish) ? Job.Neck : angler.Changed ? Job.Tail : angler.InArms && angler.Unhooking >= 1 && angler.Drawing < 1 ? Job.Unhook : angler.Kneeling || angler.Keeping || angler.LeftToFish ? Job.Water : angler.Loading || job == Job.Butt && angler.Followed < angler.Reaches ? Job.Butt : angler.Way == Tackle.Fly && (angler.Sim.Fish != FishState.Hooked || angler.Gripping > 0.5f) ? Job.Strip : idle > Idle ? Job.Rest : Job.Crank;
        // Both casts in the motion capture (CMU 79_35) agree: both hands stay on the rod while it swings through, stops and sinks, a second and more; then one goes to wind.
        if (want != job && (crossed >= 1 || job is Job.Rest or Job.Held || job is (Job.Crank or Job.Strip) && angler.LeftToFish)) { from.Set(now); fromButt = job == Job.Butt; crossed = want == Job.Fit && angler.FitUp && crossed >= 1 && job is Job.Free or Job.Rest ? 1 : 0; job = want; } // called back on its way down, it turns round at once; both below the view, it need not go over

        // Slowly, as a grip settles: turned with every stroke, the skin slid 2 mm a frame on the cork.
        bool fly = gripped == Tackle.Fly;
        // What the rod itself is turned about its axis (Angler.PoseRod, so that the reel shows) the palm need not turn on it.
        float lies = Vector3.SignedAngle(rod.up, Vector3.ProjectOnPlane(Vector3.up, rod.forward), rod.forward);
        // A strike and a fight keep the grip of a level rod: with the palm gone back behind the upright rod the forearm stood straight down under the hand; filmed, it comes from the lower right (xbeaWxipvXg).
        under = Mathf.MoveTowards(under, Mathf.Max(0, Mathf.Lerp(fly ? 18 : 32, 0, fly || angler.Sim.Fish != FishState.Hooked ? Mathf.InverseLerp(0.2f, 0.85f, rod.forward.y) : 0) - Mathf.Max(0, lies)), (angler.Casting || angler.Sim.Fish == FishState.Hooked || angler.Sim.Tension > 1 ? 4 : 35) * dt); // under load a hand does not turn on the cork: at 35 it went round by 26 degrees in a strike
        Grip(rod, holding);
        // A heavier pull closes the fist.
        float squeeze = Mathf.Clamp01(angler.Sim.Tension / 12) * 3;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = onRod.Bend[f, j] + (j == 2 ? squeeze : 0);
        // It settles its grip now and then, a finger at a time.
        for (int f = 0; f < 5; f++)
        {
            float stir = Stir(f, out float spot) * (1 - squeeze / 3) * (f == 1 ? 1 - Mathf.Abs(finger) : 1);
            bool shifts = f == 1 && angler.Way != Tackle.Fly; // the forefinger comes off and lies down on another spot; on the fly rod it has the line under it
            holding.Bend[f, 0] -= (shifts ? 14 : 5) * stir;
            holding.Bend[f, 1] -= (shifts ? 26 : 4) * stir;
            if (shifts) holding.Splay[f] = onRod.Splay[f] - 7 * spot * (1 - Mathf.Abs(finger));
        }
        // The index finger reaches down for the line, holds it while the cast is loaded and straightens to let it go.
        finger = Mathf.MoveTowards(finger, angler.Way == Tackle.Fly || !angler.Casting ? 0 : angler.Loading ? 1 : -1, dt / (angler.Casting && !angler.Loading ? 0.015f : 0.09f)); // it lets go at once, or the line would hang on it
        for (int j = 0; j < 3; j++) holding.Bend[1, j] = Mathf.Lerp(holding.Bend[1, j], finger > 0 ? onLineFinger[j] : 6, Mathf.Abs(finger));
        holding.Wrist += rod.forward * angler.Slid;
        if (angler.Slid > 0) for (int f = 1; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] += 12 * angler.Slid / Angler.Slip; // the blank is thinner there than the grip
        if (angler.Exchanging) Exchange(holding, angler.Exchanged);
        lowered = angler.Kneeling ? Mathf.MoveTowards(lowered, angler.Near && angler.Lowers <= 0 ? 0 : 1, dt) : 0;
        slack = angler.Kneeling ? Mathf.MoveTowards(slack, angler.Opened > 0.9f ? 1 : 0, dt / 0.5f) : 0;
        turnedOver = angler.Carried <= 0 ? 0 : Mathf.MoveTowards(turnedOver, angler.Changed ? 1 : 0, dt / 0.5f);
        if (angler.Carried > 0)
        {
            // The rod waits under the arm until the hand is there (Angler.PoseRod).
            float held = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1, angler.Carried));
            if (turnedOver < 1) Tail(holding, 1, held);
            if (turnedOver > 0)
            {
                Under(belly, 1);
                Unhook(belly, 1, angler.Unhooking);
                Mix(holding, belly, turnedOver < 1 ? Mathf.SmoothStep(0, 1, turnedOver) : held);
            }
        }
        else if (angler.Near && angler.Unhooking > 0) TakeHook(holding, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1, angler.Unhooking)));
        else if (!angler.InArms && angler.Unhooking > 0) Unhook(holding, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 1, angler.Unhooking))); // out of the hand and back into it under the arm, as above: on its way back the rod went through the wrist
        if (angler.Lowered > 0)
        {
            // Lets go once the butt lies on the ground, and closes again as it comes back to it.
            float come = angler.Picking, let = come > 0 ? Mathf.InverseLerp(1, 0.6f, come) : Mathf.InverseLerp(0.5f, 0.62f, angler.Lowered);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = Mathf.Lerp(holding.Bend[f, j], HandShape.Loose(f, j, 0.6f), let);
            if (come > 0) holding.Wrist = Vector3.Lerp(eye.TransformPoint(0.24f, -0.55f, 0.15f), holding.Wrist, Mathf.SmoothStep(0, 1, come));
            else if (angler.Laid) (holding.Wrist, holding.Rotation) = (eye.TransformPoint(leftAt), eye.rotation * leftTurn);
            else (leftAt, leftTurn) = (eye.InverseTransformPoint(holding.Wrist), Quaternion.Inverse(eye.rotation) * holding.Rotation);
        }
        // Down into the net the forearm goes just over the rim, from the right: from above the sleeve hid the fish. On the tail before the body it comes from the lower right, as anglers see it (7lYG4CjzNOE at 1250 s): from below, the hand hid its own fingers.
        var elbow = Vector3.Slerp(new(0.93f, 0.12f, -0.35f), new(0.9f, -0.25f, -0.35f), Mathf.Min(1, angler.OutOfNet * 2.5f));
        // The fly rod resting, pointed down at the water: the forearm comes up from the lower right, the elbow out to the side and below
        // the hand, out of the picture (the footage at rest, jhRT61Ulz78 at 101 s). Along the rod the forearm bent up over it like a knee (method).
        float rest = angler.FlyRest;
        var resting = Vector3.RotateTowards(holding.Rotation * Vector3.back, Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.25f, -0.6f, -0.76f), 29 * Mathf.Deg2Rad * rest, 0); // from below and behind, as far as the wrist gives: more to the side the sleeve lay level across the bottom of the view
        // Setting a rod down, the arm comes from the shoulder over it, not along it.
        var above = Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.35f, 0.45f, -0.8f).normalized;
        float setting = Mathf.Max(angler.Laid ? 1 : Mathf.SmoothStep(0, 1, angler.Lowered * 3), angler.Slid / Angler.Slip);
        // This shoulder goes down with the hand that leaves the rod: bent down before, the arm was too short and the rod stood alone in the air for 0.3 s.
        // While the hand is still on the rod as that goes under the arm (Unhook), the wrist gives as ever: held stiff, the level rod turned the elbow up into the view.
        Reach(holding, 1, angler.Laid, angler.Bowed * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1, angler.Carried)), setting > 0 ? Vector3.Slerp(holding.Rotation * Vector3.back, above, setting) : angler.Carried > 0 ? Vector3.Slerp(holding.Rotation * Vector3.back, Quaternion.Euler(0, eye.eulerAngles.y, 0) * elbow, Mathf.Lerp(0.9f, 0.35f, angler.OutOfNet) * angler.Carried) : rest > 0 ? resting : null, wrist: !(setting > 0.3f || angler.Carried > 0 || angler.Unhooking > 0.35f || rest > 0.5f), placed: rest > 0.5f && setting <= 0 && angler.Carried <= 0);
        // A fish leaves its water on the hands that hold it.
        if (angler.InArms) foreach (var a in arms) a.Wet(0.75f);
        else if (angler.Unhooking > 0 || job is Job.Water or Job.Neck) arms[0].Wet(0.75f);
        holding.Pressed = (angler.Way == Tackle.Fly ? HandPose.Press.Fly : HandPose.Press.Rod, holding.Holds(onRod));
        arms[1].Pose(holding);

        var target = job switch { Job.Crank => onCrank, Job.Butt => onButt, _ => onLine };
        var made = new HandPose();
        follows = job == Job.Crank && angler.Way != Tackle.Fly ? Vector3.ProjectOnPlane(angler.Knob.position - angler.Knob.parent.position, rod.right) * 0.6f : default;
        if (job == Job.Crank)
        {
            var knob = angler.Knob;
            Place(target, rod, made);
            // Off the handle of a fly reel that runs backwards, the fingers open beside it. A spinning reel's stands still while the drag gives: the hand stays on it.
            float off = angler.Way == Tackle.Fly ? angler.LetRun : 0;
            var on = Vector3.Lerp(knob.position + rod.right * (angler.Way == Tackle.Fly ? 0 : 0.0055f), // over its middle, so that its end is seen between the fingers: at the very end of it the hand closed round nothing
                knob.parent.position - rod.right * 0.075f, off);
            made.Wrist = on + rod.rotation * target.Wrist;
            for (int f = 0; f < 5; f++) for (int j = 0; j < 2; j++) made.Bend[f, j] -= 14 * off;
            Turn(made, on, rod.right, -1, 150, Winds(made)); // the round knob rolls between the pads: the wrist stays in line with the forearm all the way round
            // The fly reel's pin stands well off the forearm, and no turn about it helps: the pads roll over the round knob towards the forearm, or the wrist bent 57 degrees.
            if (angler.Way == Tackle.Fly)
            {
                Vector3 back = made.Rotation * Vector3.back, to = Winds(made);
                var roll = Quaternion.FromToRotation(back, Vector3.RotateTowards(back, to, Mathf.Clamp(Vector3.Angle(back, to) - 30, 0, 22) * Mathf.Deg2Rad, 0));
                (made.Wrist, made.Rotation) = (on + roll * (made.Wrist - on), roll * made.Rotation);
            }
            // No wrist whips round: as the rod comes over, the side the forearm lies on changes at once, and the hand turned 1232 degrees a second.
            var asKnob = Quaternion.Inverse(rod.rotation) * made.Rotation;
            onKnob = crossed < 1 ? asKnob : Quaternion.RotateTowards(onKnob, asKnob, 250 * dt);
            var lags = rod.rotation * onKnob * Quaternion.Inverse(made.Rotation);
            (made.Wrist, made.Rotation) = (on + lags * (made.Wrist - on), lags * made.Rotation);
            // The wrist works the handle round: bent down over it at the top of the turn, up under it at the bottom, and the fingers roll with the knob. All in line, one stiff hand went round like a part of the reel.
            if (angler.Way != Tackle.Fly && crossed >= 1)
            {
                var spoke = rod.InverseTransformVector(knob.position - knob.parent.position); spoke.x = 0; spoke.Normalize();
                cranks = Mathf.MoveTowards(cranks, angler.Reel ? 1 : 0.3f, dt / 0.4f);
                var cocked = Quaternion.AngleAxis(14 * cranks * spoke.z, rod.right) * Quaternion.AngleAxis(8 * cranks * spoke.y, rod.up);
                (made.Wrist, made.Rotation) = (on + cocked * (made.Wrist - on), cocked * made.Rotation);
                for (int f = 1; f < 5; f++) made.Bend[f, 1] += (f < 2 ? 2 : 6) * cranks * spoke.y;
            }
            // Off along its axis, half open a hand's breadth beside it (Library/Caches/WildCampingWork/method/real-lure.jpg); the fingers open first and close last.
            float opens = Mathf.SmoothStep(0, 1, parted * 2), goes = Mathf.SmoothStep(0, 1, parted * 1.3f - 0.3f);
            made.Wrist += rod.right * (-0.1f * goes) + Vector3.down * ((0.03f + 0.06f * fought) * goes * goes);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) made.Bend[f, j] = Mathf.Lerp(made.Bend[f, j], HandShape.Loose(f, j, 0), opens);
        }
        else if (job == Job.Butt) { Place(target, rod, made); Turn(made, rod.position, rod.forward, -1); }
        else if (job == Job.Held) other.Place(-1, made);
        else if (job == Job.Water) Under(made, -1);
        else if (job == Job.Tail) Tail(made, -1, 1);
        else if (job == Job.Neck) Neck(made);
        else if (job == Job.Unhook) Unhook(made, -1, 1);
        else if (job == Job.Net)
        {
            var pole = angler.NetHold;
            made.Set(onNet);
            (made.Wrist, made.Rotation) = (pole.position + pole.rotation * onNet.Wrist, pole.rotation * onNet.Rotation);
            Turn(made, pole.position, pole.forward, -1);
            // With the end of the pole at the hip the forearm comes from behind it, not from the side: square to the pole, the elbow stuck up into the picture.
            Vector3 back = made.Rotation * Vector3.back;
            var slant = Quaternion.FromToRotation(back, Vector3.RotateTowards(back, -pole.forward, 0.6f * angler.Topped, 0));
            (made.Wrist, made.Rotation) = (pole.position + slant * (made.Wrist - pole.position), slant * made.Rotation);
        }
        else if (job == Job.Fit)
        {
            // Lure, fly or float hangs from the fingertips.
            Place((onEnd ??= HandHold.Pinch(null, Vector3.zero, HandHold.Ahead(-1), HandHold.ThumbSide(-1))).Pose(-1), eye, made);
            made.Wrist += angler.FitAt - eye.position;
        }
        else if (job is Job.Free or Job.Rest)
        {
            made.Wrist = eye.position + Quaternion.Slerp(Quaternion.Euler(0, eye.eulerAngles.y, 0), eye.rotation, 0.8f) * new Vector3(-0.24f, -0.6f, 0.16f); // below the view, also of one who looks down
            made.Rotation = Quaternion.Euler(0, eye.eulerAngles.y, 0) * Quaternion.Euler(35, 8, 70);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) made.Bend[f, j] = HandShape.Loose(f, j, 0);
        }
        else if (job == Job.Strip)
        {
            // The line runs through thumb and fingers towards the reel; they only loosen on the way back up, or it is bent in the empty air beside them.
            made.Set(target);
            // A pull comes from the shoulder and the elbow: the hand goes along with the forearm, the wrist all but still.
            var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
            Vector3 point = Vector3.Lerp(angler.LineHand, angler.LineGrip, angler.Gripping), body = Shoulder(eye, -1), wrist = point + level * target.Wrist, back = level * target.Rotation * Vector3.back;
            made.Wrist = wrist;
            // The elbow out to the side, as in winding: hung under the hand, the forearm rose steep and bare from the lower edge.
            pulls = Vector3.Slerp((HandShape.Middle(body, wrist, HandShape.UpperArm, HandShape.Forearm, Pole(body, wrist, -1)) - wrist).normalized, Winds(made), 0.7f);
            level = Quaternion.FromToRotation(back, Vector3.RotateTowards(pulls, back, 5 * Mathf.Deg2Rad, 0)) * level;
            made.Rotation = level * target.Rotation;
            for (int f = 0; f < 5; f++) for (int j = 0; j < 2; j++) made.Bend[f, j] -= 4 * angler.LineOpen + (f < 2 ? 0.5f : 2) * angler.LetRun * angler.Gripping; // and give as a fish draws the line through them, thumb and forefinger hardly
            made.Wrist = point + level * target.Wrist; // a fish on, it holds the line below the rod hand's finger
        }
        // In the view's own space: turning the head must not drag the hand behind. Time, pace and bow of the way are those of people who reach (Tools/hands/mocap.py),
        // done quicker with a fish on, and to a lure that swings in to be held. The arm sets off first, the wrist turns after it, and the
        // fingers open on the way and close last.
        bool toLine = angler.LeftToFish && !angler.InHand && job is not (Job.Crank or Job.Strip); // to a fish that hangs there: unhurried, and slow at the end
        bool waits = toLine && job == Job.Water && !angler.TailFirst; // for one that comes up on the line: where it will hang, not after every turn of it in the air
        if (waits)
        {
            var hangs = angler.Hangs; var turn = hangs.rotation * Quaternion.Inverse(angler.FishGrip);
            float still = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Waiting, 1, crossed));
            made.Wrist = Vector3.Lerp(made.Wrist, hangs.position + turn * (made.Wrist - angler.Cradle), still);
            made.Rotation = Quaternion.Slerp(made.Rotation, turn * made.Rotation, still);
            // Aside and a little lower, the palm turned up, until the fish is over it: waiting on the way to where it will hang, the open hand stood
            // between the eye and the small fish rising to it, from 0.2 to 0.7 s (landsmall-f5). In under it as it comes.
            aside = Mathf.MoveTowards(aside, angler.Comes ? 1 : 0, dt / (angler.Comes ? 0.4f : 0.3f));
            float off = Mathf.SmoothStep(0, 1, aside);
            made.Wrist += eye.TransformVector(new Vector3(-0.13f, -0.07f, -0.03f) * off);
            made.Rotation = Quaternion.AngleAxis(-30 * off, eye.forward) * made.Rotation;
        }
        else aside = 0;
        var goal = eye.InverseTransformPoint(made.Wrist + (toLine && !waits ? angler.StillToCome : Vector3.zero));
        float way = Vector3.Distance(from.Wrist, goal);
        crossed = Mathf.Min(1, crossed + dt / Mathf.Max(angler.Kneeling ? 3.5f * way : 0, (0.39f + 0.81f * way) * (toLine ? 1.3f : job == Job.Butt ? 0.35f : angler.LeftToFish && angler.TailFirst ? 0.42f : angler.Sim.Fish == FishState.Hooked && !angler.Reel && job == Job.Crank ? 0.8f : angler.Sim.Fish == FishState.Hooked || angler.Casting || angler.LeftToFish || job is Job.Fit or Job.Net or Job.Held ? 0.6f : 1))); // water brakes a hand: a third of a second to its own width
        if (waits && angler.Comes) crossed = Mathf.Min(crossed, Waiting);
        angler.Grasped = job is Job.Water or Job.Neck && crossed >= 1;
        angler.Poled = job == Job.Net && crossed > 0.8f;
        float t = Mathf.SmoothStep(0, 1, Mathf.Pow(crossed, toLine ? 0.7f : 0.924f)), late = Mathf.SmoothStep(0, 1, crossed * 1.25f - 0.25f), open = Mathf.Sin(Mathf.PI * Mathf.Pow(crossed, 1.6f));
        if (job is Job.Free or Job.Rest) (late, open) = (t, 0); // sinks at ease, reaching for nothing
        bool toKnob = fromButt && job == Job.Crank;
        if (toKnob) late = Mathf.SmoothStep(0, 1, crossed * 1.6f); // the back of the hand turns to the eye first, or the open palm would pass before it
        now.Wrist = Vector3.Lerp(from.Wrist, goal, t) + new Vector3(-0.13f, -0.09f, 0) * way * Mathf.Sin(t * Mathf.PI);
        // Between the mouth and the belly of one in both arms the hand goes on the near side and below: straight across, its thumb went over the head.
        bool past = angler.Kneeling && angler.InArms && job is Job.Water or Job.Unhook;
        if (past) now.Wrist += new Vector3(0, -0.075f, 0) * Mathf.Sin(t * Mathf.PI);
        if (toLine)
        {
            // From the left, level with the fish, thumb before and fingers behind it: from below or from nearer they went through its tail.
            // Down off the knob and over to the left first, while the fish is still out over the water: straight across, the hand lay over it as it came in.
            Vector3 below = from.Wrist + new Vector3(-0.12f, -0.14f, 0), beside = goal + new Vector3(-0.24f, -0.08f, 0.02f);
            Vector3 a = Vector3.Lerp(from.Wrist, below, t), b = Vector3.Lerp(below, beside, t), c = Vector3.Lerp(beside, goal, t);
            now.Wrist = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
            late = Mathf.SmoothStep(0, 1, crossed * 1.7f);
            // It waits clear of a big one, to the left: the hand lies across there, a span longer than its wrist, and covered the fish.
            if (waits) now.Wrist += new Vector3(-0.24f, -0.04f, 0) * (Mathf.InverseLerp(0.3f, 1, angler.CaughtKg) * Mathf.SmoothStep(0, 1, crossed * 2.5f) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Waiting, 1, crossed))));
        }
        // An arm that goes out takes the other shoulder back a little, and the weight of a fish on the line hangs on the hand until the other one has it. Springy, as flesh is.
        var give = (now.Wrist - new Vector3(-0.24f, -0.6f, 0.16f)) * -0.03f + Vector3.down * (angler.Sim.Fish == FishState.Landed && !angler.InHand && !angler.InArms ? 0.012f : 0);
        swaySpeed += ((give - angler.Swayed) * 70 - swaySpeed * 9) * Mathf.Min(dt, 0.033f);
        angler.Swayed += swaySpeed * Mathf.Min(dt, 0.033f);
        now.Rotation = Quaternion.Slerp(from.Rotation, Quaternion.Inverse(eye.rotation) * made.Rotation, late);
        float heavy = Mathf.InverseLerp(0.3f, 1.2f, angler.CaughtKg); // cradled from below; a small one, which hangs higher, is taken from the side
        if (toLine)
        {
            // On the way the hand lies in line with a low forearm, thumb and forefinger to the eye and the palm turned away from it to the fish, as filmed; only at the fish it stands up to it. With the palm up it waved at the angler.
            float along = heavy * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 0.95f, crossed)));
            Vector3 wrist = eye.TransformPoint(now.Wrist), body = Shoulder(eye, -1);
            var ahead = (wrist - HandShape.Middle(body, wrist, HandShape.UpperArm, HandShape.Forearm, Pole(body, wrist, -1))).normalized;
            var easy = Quaternion.AngleAxis(-25, ahead) * Quaternion.LookRotation(ahead, Vector3.Cross(ahead, eye.position - wrist));
            now.Rotation = Quaternion.Slerp(now.Rotation, Quaternion.Inverse(eye.rotation) * easy, along * Mathf.Min(1, crossed * 4));
        }
        now.Fingers(from, made, toKnob ? t : late);
        if (toKnob) for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) now.Bend[f, j] = Mathf.Lerp(now.Bend[f, j], HandShape.Loose(f, j, 0.8f), open * 0.7f); // half shut all the way
        else if (toLine || job == Job.Crank && crossed < 1) // to the knob too: shut from the start, the hand came up into the view after a strike as a finished pinch
        {
            // Half curled, the fingers together and the thumb off them, and open only at the fish, as filmed (EJbkemb_vYg at 135 and 144 s, xbeaWxipvXg at 216).
            float nears = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.75f, crossed));
            for (int f = 0; f < 5; f++)
            {
                float shut = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f + 0.05f * f, 0.8f + 0.05f * f, f == 0 ? crossed - 0.2f : crossed)); // the forefinger first, the thumb last
                for (int j = 0; j < 3; j++) now.Bend[f, j] = Mathf.Lerp(Mathf.Lerp(from.Bend[f, j], Mathf.Lerp(HandShape.Loose(f, j, 0.25f), half[f, j], toLine ? Curled * nears : 0), crossed * 4), made.Bend[f, j], shut);
            }
            if (toLine)
            {
                float free = Curled * Mathf.Min(1, crossed * 4) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 0.95f, crossed)));
                now.Thumb = Vector3.Slerp(now.Thumb, new Vector3(0.6f, -0.35f, 0.8f), free);
                for (int f = 1; f < 5; f++) now.Splay[f] = Mathf.Lerp(now.Splay[f], apart[f], free);
            }
        }
        else Open(now, open);
        if (past) for (int f = 1; f < 5; f++) now.Splay[f] = Mathf.Lerp(now.Splay[f], apart[f], open);
        made.Set(now);
        (made.Wrist, made.Rotation) = (eye.TransformPoint(now.Wrist), eye.rotation * now.Rotation);
        bow = Mathf.MoveTowards(bow, Mathf.Max(job == Job.Net ? angler.Stoop * 0.75f : 0, angler.Bowed), dt * 2.2f);
        // Winding, the elbow hangs by the ribs and the wrist gives for it. Under a fish it gives a little too: quite in line, the sleeve lay level across the view.
        Reach(made, -1, true, bow, tucked: raised < 0.99f, along: job == Job.Water ? Vector3.RotateTowards(Vector3.Slerp(made.Rotation * Vector3.back, Quaternion.Euler(0, eye.eulerAngles.y, 0) * Vector3.Slerp(new(-0.4f, -0.75f, -0.53f), new(-0.96f, -0.15f, -0.2f), angler.InArms ? 0 : angler.Turned / -120), 0.4f * (1 - inAir)), Winds(made), inAir * 35 * Mathf.Deg2Rad, 0) : job == Job.Crank ? Vector3.RotateTowards(made.Rotation * Vector3.back, Winds(made), (angler.Way == Tackle.Fly ? 45 : 28) * Mathf.Deg2Rad, 0) : job == Job.Strip ? pulls : job == Job.Net ? Vector3.Slerp(made.Rotation * Vector3.back, Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.35f, 0.35f, -0.87f), angler.Topped) : null);
        if (job == Job.Strip) made.Pressed = (HandPose.Press.Line, made.Holds(onLine));
        else if (job == Job.Crank && angler.Way != Tackle.Fly) made.Pressed = (HandPose.Press.Crank, made.Holds(onCrank));
        arms[0].Pose(made);
        threads = Mathf.MoveTowards(threads, job == Job.Strip && crossed > 0.85f ? 1 : 0, dt / 0.15f);
        if (threads == 0) return;
        HandShape.Finger(made, -1, 1, joints, turns);
        angler.Thread(joints[2], joints[3], turns[2] * Vector3.down, threads); // round its last bone, where the thumb lies against it
    }
    float threads, alive, cranks; // cranks: how much the wrist works as it winds
    Vector3 swaySpeed, pulls; // pulls: from the hand on the line to its elbow

    /// 0, and every few seconds, never evenly, up to 1 and back within half a second.
    /// `spot`: 0 to 1, another one after each.
    float Stir(int f, out float spot, float after = 0)
    {
        float t = (alive + after) / (2.9f + 0.8f * f) + 0.37f * f;
        int n = Mathf.FloorToInt(t);
        float Dice(int k, int back = 0) => Mathf.Repeat(Mathf.Sin((n - back) * 12.9898f + f * 78.233f + k * 37.719f) * 43758.55f, 1);
        float at = (t - n - 0.75f * Dice(0)) * (2.9f + 0.8f * f) / 0.55f;
        spot = Mathf.Lerp(Dice(3, 1), Dice(3), Mathf.SmoothStep(0, 1, at));
        return at is > 0 and < 1 && (f == 1 || Dice(1) > 0.35f) ? (0.5f + 0.5f * Dice(2)) * Mathf.Pow(Mathf.Sin(at * Mathf.PI), 2) : 0;
    }
    readonly Vector3[] joints = new Vector3[4];
    readonly Quaternion[] turns = new Quaternion[3];

    /// From the rod that stands in its place to the next one: the fingers open, the hand goes over and closes again.
    void Exchange(HandPose to, float e)
    {
        const float Go = 0.42f, There = 0.59f;
        if (e < Go) letGo.Set(to);
        else if (e < There && angler.OutOf)
        {
            Grip(angler.OutOf, to);
            to.Wrist += angler.OutOf.forward * Angler.Slip;
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Go, There, e));
            // Round the rods, on the near side of them.
            to.Wrist = Vector3.Lerp(letGo.Wrist, to.Wrist, t) + (Quaternion.Euler(0, eye.eulerAngles.y, 0) * Vector3.back) * (0.07f * Mathf.Sin(t * Mathf.PI));
            to.Rotation = Quaternion.Slerp(letGo.Rotation, to.Rotation, t);
        }
        Open(to, Mathf.InverseLerp(Go - 0.04f, Go, e) * Mathf.InverseLerp(There + 0.04f, There, e));
    }

    /// From the rod, `t` of the way round the thin part before the tail fin, thumb and index finger towards the head.
    void Tail(HandPose to, int side, float t)
    {
        // The hand comes over its back from the near side, or, the left one with the fish turned round, from the other.
        var size = angler.TailSize;
        var stem = angler.Stem;
        Vector3 along = stem.rotation * Vector3.forward, up = stem.rotation * Vector3.up;
        // From above also when it lies on its flank in the net, where it is thinner that way; it turns upright within the fist.
        var over = Vector3.RotateTowards(Vector3.ProjectOnPlane(Vector3.up, along).normalized, up, 0.35f, 0);
        var fish = angler.Caught.GetComponent<Fish>();
        bool stout = (size.z - size.y) / 2 > 0.033f;
        if (stout)
        {
            // Too stout to close a hand round, a big carp's: it is borne from beneath, as the belly is by the other hand. Nearly square, close behind the anal fin: aslant, the little finger went through that.
            // Its fingers always point ahead: by the world's up it swung round to the right while the fish hung from it head down.
            over = Vector3.Cross(along, Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(0.1f * side, -0.15f, 0.98f)).normalized * side;
            Grips.Under(fist, side, (size.z - size.y) / 2);
            Round(fist, fist, 1, stem.position + over * ((size.z + size.y) / 2), -along, over);
            Vector3 ahead = Vector3.ProjectOnPlane(fist.Rotation * Vector3.forward, over).normalized, bears = stem.position + over * size.y, back = along * -0.01f;
            var aslant = Quaternion.FromToRotation(ahead, Vector3.RotateTowards(ahead, along, 10 * Mathf.Deg2Rad, 0));
            (fist.Wrist, fist.Rotation) = (bears + back + aslant * (fist.Wrist - bears), aslant * fist.Rotation);
            for (int f = 1; f < 5; f++) fist.Splay[f] += 0.5f * apart[f];
            LayOn(tailHold, fist, side, fish, flat: true);
        }
        else
        {
            float upright = Vector3.Dot(over, up);
            Grips.Tail(fist, side, Mathf.Lerp(size.x, (size.z - size.y) / 2, upright * upright));
            Round(fist, fist, 1, stem.position + up * ((size.z + size.y) / 2), along, over);
            // Square across the tail, the wrist beside it and the whole fin free behind the hand: aslant, as the table has it, wrist and sleeve lay over the fin.
            Vector3 points = Vector3.ProjectOnPlane(fist.Rotation * Vector3.forward, over), across = Vector3.Cross(along, over);
            across = Vector3.RotateTowards(across * Mathf.Sign(Vector3.Dot(points, across)), along, 0.44f * angler.OutOfNet, 0);
            var square = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(points, across, over), -Square, Square), over);
            (fist.Wrist, fist.Rotation) = (stem.position + square * (fist.Wrist - stem.position), square * fist.Rotation);
            // Before the body thumb and back of the hand are to the eye, the wrist hardly bent: turned further down it was a lump without fingers.
            Turn(fist, stem.position, along, side, 20 * angler.OutOfNet);
            // The edge that the fingers go over lies in the fold at their roots. A tail is higher than thick: turned about it the hand stood above its back, the fingers arched over nothing or straight up.
            Vector3 reaches = Vector3.ProjectOnPlane(fist.Rotation * Vector3.forward, along).normalized;
            float edge = new Vector2(Vector3.Dot(reaches, up) * (size.z - size.y) / 2, Vector3.Dot(reaches, stem.rotation * Vector3.right) * size.x).magnitude;
            fist.Wrist += reaches * ((Vector3.Dot(stem.position + up * ((size.z + size.y) / 2) - fist.Wrist, reaches) + edge - Fold) * angler.OutOfNet);
            LayOn(tailHold, fist, side, fish);
            // The wrist lies over the root of the tail fin, which gives way under it, to the near side and down, its rays together: stiff, a third of it came out through the back of the hand (`TailFin`). Some 50 degrees in all: at 50 and 50 with a kink at its root the tail looked broken.
            fish.Swept = new Vector3(40, 35, 0.6f) * (t * angler.OutOfNet * (1 - angler.Opened));
            // Where the anal fin hangs the fingers stay behind it: closed all the way they came through it.
            // Where it runs on past the hand, a catfish's, the body above it is a thin wedge, and a tip came out of its near side: there they stay on the far one.
            float low = fish.Skirted(stem.position - along * 0.06f) ? 0 : size.y;
            for (int f = 1; f < 5; f++)
            {
                float knuckle = fist.Bend[f, 0], middle = fist.Bend[f, 1], last = fist.Bend[f, 2], straight = 0;
                bool Behind(float s)
                {
                    (fist.Bend[f, 0], fist.Bend[f, 1], fist.Bend[f, 2]) = (knuckle - 45 * s, middle * (1 - 0.35f * s), last); // off the flank from the knuckle: straightened, the tips hung out below the fin
                    HandShape.Finger(fist, side, f, joints, turns);
                    return !fish.Skirted(joints[3]) || Vector3.Dot(joints[3] - stem.position, up) > low || Vector3.Dot(joints[3] - stem.position, stem.rotation * Vector3.right) * side > HandShape.Radius[f] + 0.005f; // the tail bends: just clear of its middle here, a tip still showed ahead of the hand
                }
                if (Behind(0)) continue;
                for (float step = 0.5f; step > 0.01f; step /= 2) if (!Behind(straight + step)) straight += step;
                Behind(straight);
            }
        }
        float open = Mathf.Sin(t * Mathf.PI) + angler.Opened * t;
        to.Wrist = Vector3.Lerp(to.Wrist, fist.Wrist, t) + (eye.rotation * new Vector3(0.05f * side, stout ? -0.05f : 0.03f, 0) + Vector3.up * (0.22f * (1 - angler.OutOfNet))) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, fist.Rotation, t);
        to.Fingers(to, fist, t);
        Open(to, open);
        Slacken(to, side, t);
    }

    /// The fish has gone out of it: a hand left in the water goes slack, the forefinger first, and the palm that bore it turns over. It kept the shape of the fish, a claw.
    void Slacken(HandPose to, int side, float share = 1)
    {
        if (slack <= 0) return;
        for (int f = 0; f < 5; f++)
        {
            float t = share * Mathf.SmoothStep(0, 1, 1.4f * slack - 0.1f * f);
            for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], HandShape.Loose(f, j, 0) + eased[f], t);
            to.Splay[f] = Mathf.Lerp(to.Splay[f], 0.3f * apart[f], t);
        }
        to.Thumb = Vector3.Slerp(to.Thumb, new Vector3(0.3f, -0.3f, 0.9f), share * slack); // beside the forefinger: held off, the empty hand still seemed to grasp
        // The way a forearm turns, thumb over the top, however the palm lay.
        var ahead = to.Rotation * Vector3.forward;
        float over = Vector3.SignedAngle(to.Rotation * Vector3.down, Vector3.down, ahead) * side;
        if (over < -90) over += 360;
        to.Rotation = Quaternion.AngleAxis(Mathf.Clamp(over, 0, 100) * side * share * Mathf.SmoothStep(0, 1, slack), ahead) * to.Rotation;
    }

    Vector3 Pole(Vector3 shoulder, Vector3 wrist, int side)
    {
        var ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        return ahead * HandShape.Pole(Quaternion.Inverse(ahead) * (wrist - shoulder), side);
    }

    /// A fist holds a bar just as well from another side: turned about it, up to `most` degrees, until the wrist lies towards where the elbow hangs, or `towards`.
    void Turn(HandPose fist, Vector3 at, Vector3 along, int side, float most = 60, Vector3? towards = null)
    {
        var body = Shoulder(eye, side) + Vector3.down * bow;
        var elbow = towards.HasValue ? fist.Wrist + towards.Value : HandShape.Middle(body, fist.Wrist, HandShape.UpperArm, HandShape.Forearm, Pole(body, fist.Wrist, side));
        Vector3 back = Vector3.ProjectOnPlane(fist.Rotation * Vector3.back, along), want = Vector3.ProjectOnPlane((elbow - fist.Wrist).normalized, along);
        // Nearly along the bar neither says which way.
        var turn = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(back, want, along), -most, most) * Mathf.Clamp01(Mathf.Min(back.magnitude, want.magnitude) * 3), along);
        (fist.Wrist, fist.Rotation) = (at + turn * (fist.Wrist - at), turn * fist.Rotation);
    }

    static void Mix(HandPose to, HandPose other, float t)
    {
        to.Wrist = Vector3.Lerp(to.Wrist, other.Wrist, t);
        to.Rotation = Quaternion.Slerp(to.Rotation, other.Rotation, t);
        to.Fingers(to, other, t);
    }

    /// Fingers open to reach or let go, but no further than a hand at ease: straight ones look stiff.
    static void Open(HandPose to, float open)
    {
        for (int f = 0; f < 5; f++)
            for (int j = 0; j < 3; j++)
                to.Bend[f, j] = Mathf.Max(to.Bend[f, j] - open * (j == 0 ? 12 : 22), Mathf.Min(to.Bend[f, j], HandShape.Loose(f, j, 0.35f)));
    }

    /// From the winding hand to its elbow, which is held out to the side, all but as high as the hand: the forearm comes in from the left edge as filmed (xbeaWxipvXg). Hung by the ribs it rose steeply from below, short, the wrist bent.
    Vector3 Winds(HandPose hand) => (Shoulder(eye, -1) + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.2f, 0.03f, 0.2f) + follows - hand.Wrist).normalized;
    Vector3 follows; // the elbow goes round after the knob, a little over half as far
    const float Curled = 0.6f; // how far from a loose hand to `half`
    static readonly float[,] half = { { 10, 20, 15 }, { 38, 45, 25 }, { 42, 50, 28 }, { 45, 52, 28 }, { 45, 50, 25 } }; // degrees, of a hand on its way to a fish
    static readonly float[] eased = { 0, -8, 4, 16, 10 }; // degrees a joint in an open hand from which a fish has gone: no two fingers alike
    static readonly float[] onLineFinger = { 42, 50, 25 }, apart = { 0, 9, 2, -7, -17 }; // the fingers of an open hand

    /// From where the hand is, `t` of the way to the hook in the corner of the mouth, between thumb and index finger. It turns the hook back, then draws it.
    void Unhook(HandPose to, int side, float t)
    {
        var pinch = (onHook ??= HandHold.Pinch(null, Vector3.zero, Vector3.back, Vector3.up)).Pose(side);
        var fish = angler.Caught;
        // The thumb on the side the arm comes from.
        Vector3 back = Shoulder(eye, side) - fish.position, comes = angler.Out;
        if (side > 0 && !angler.Eel)
        {
            // Of a small fish the right hand takes the hook with the elbow low at its own side; the fingers keep to the hook's line as nearly as that lets them.
            // Turned by the hook alone, the elbow swung across to the left of the wrist (Logs/hands/381).
            back = (back.normalized + eye.right * 0.3f + Vector3.down * 0.25f).normalized;
            comes = Quaternion.AngleAxis(95, Vector3.Cross(back, comes)) * back;
        }
        var (easy, wrist) = HandHold.Pinched(side, -comes, Vector3.ProjectOnPlane(back, comes));
        float drawn = angler.Drawing, twist = Mathf.Sin(Mathf.PI * drawn);
        beat += 3.1f * step;
        // Before it comes the fingers work at it, never evenly; still, they seemed to rest there.
        // Twice to and fro, the second time further, then it comes.
        float wring = t * (0.6f + 0.4f * angler.Loosing) * Mathf.Sin(4 * Mathf.PI * Mathf.Pow(angler.Loosing, 1.25f));
        float Works(float seed) => (Mathf.PerlinNoise(beat, seed) - 0.5f) * 2 * t * (1 - drawn);
        var turned = fish.rotation * Quaternion.Euler(-28 * twist + 9 * wring + 16 * Works(61), 12 * Works(62), side * (24 * twist + 26 * wring) + 20 * Works(63)) * Quaternion.Inverse(fish.rotation);
        var turn = turned * easy;
        var at = fish.position + angler.Out * (0.012f + 0.07f * drawn + 0.006f * Works(64)) + turned * wrist;
        float open = Mathf.Sin(t * Mathf.PI);
        to.Wrist = Vector3.Lerp(to.Wrist, at, t) + eye.rotation * new Vector3(0.04f * side, 0.05f, 0) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, turn, t);
        to.Fingers(to, pinch, t);
        Open(to, open);
    }

    /// A small fish's hook, before the eyes: the forearm in line with the hand, thumb and forefinger down on the shank from above. By the hook alone it came from below, and the hand stood on a hump over it.
    void TakeHook(HandPose to, float t)
    {
        var held = (onShank ??= HandHold.Pinch(null, Vector3.zero, Vector3.forward, Vector3.up, Grips.Take)).Pose(1);
        var into = -angler.Shank;
        var on = Quaternion.LookRotation(into);
        on = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(on * held.Rotation * Vector3.back, into), Vector3.ProjectOnPlane(angler.Forearm, into), into), into) * on;
        beat += 3.1f * step;
        float drawn = angler.Drawing, slips = 1 - angler.Pinches;
        float Works(float seed) => (Mathf.PerlinNoise(beat, seed) - 0.5f) * 2 * (1 - drawn);
        float stick = angler.Stick; // held at its end it is turned about itself: about the forearm its fork would swing out of the mouth
        on = stick > 0 ? Quaternion.AngleAxis(50 * angler.Loosened + 5 * Works(61), into) * on : angler.Wrung * Quaternion.AngleAxis(9 * Works(63), angler.Forearm) * Quaternion.AngleAxis(8 * Works(61), into) * on;
        // Feeling for the shank, up and down before the mouth.
        var at = angler.HookAt - into * (0.004f * Works(64) + 0.018f * slips + stick - 0.01f * angler.Pushed) + eye.up * (0.009f * slips * Mathf.Sin(beat * 2.6f)) + on * held.Wrist;
        float open = Mathf.Sin(Mathf.PI * Mathf.Min(1, drawn > 0 ? 1.6f * t : t)); // it goes off with the hook still between the fingers
        to.Wrist = Vector3.Lerp(to.Wrist, at, t) + eye.rotation * new Vector3(0.05f, 0.03f, 0) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, on * held.Rotation, t);
        to.Fingers(to, held, t);
        Open(to, Mathf.Max(open, 0.6f * slips * t));
        if (stick <= 0) return;
        var turned = to.Rotation * Quaternion.Inverse(held.Rotation);
        angler.Wield(to.Wrist - turned * held.Wrist, turned);
    }

    /// The fist round an eel behind its head, thumb and index finger towards it. It opens to let go.
    void Neck(HandPose to)
    {
        if (neckThick != angler.NeckThick)
        {
            neckThick = angler.NeckThick;
            Fist(onNeck, -1, Vector3.zero, Vector3.up, new Vector3(-0.75f, 0, 0.65f), neckThick);
        }
        var neck = angler.Neck;
        var turn = Quaternion.FromToRotation(eye.up, neck.rotation * Vector3.forward) * eye.rotation;
        float open = angler.Opened;
        to.Rotation = turn * onNeck.Rotation;
        to.Wrist = neck.position + turn * onNeck.Wrist + to.Rotation * new Vector3(0, 0.03f, -0.03f) * open;
        to.Fingers(onNeck, onNeck, 0);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(onNeck.Bend[f, j], HandShape.Loose(f, j, 1), open);
    }

    float aside; // the waiting hand held aside (waits)
    const float Waiting = 0.68f; // of the way: beside where the fish will hang, open

    // How a fish lies in the fork of the hand, by half the height of its body. Searched for on crucian, trout and carp from the player's eye: the least of the open palm seen,
    // no finger over the back or through the body, the thumb pressed on the near flank. Palm rolled up behind the belly, fingers turned towards the wrist's far side, then
    // knuckle and middle joint of the four fingers, then the thumb: how far it stands up, how hard it leans in, its two joints.
    static readonly float[] tall = { 0.027f, 0.034f, 0.04f, 0.0685f };
    static readonly float[][] forks =
    {
        new[] { 15f, 30, -4, 10, -6, 10, -8, 18, -8, 18, 30, 0.6f, 20, 30 },
        new[] { 15f, 35, 20, 80, 10, 80, -8, 74, -10, 48, 35, 0.35f, 16, 16 },
        new[] { 35f, 45, 10, 64, 0, 64, -4, 42, -8, 32, 35, 0.15f, 18, 18 },
        new[] { 35f, 30, 20, 32, 20, 16, 10, 16, -8, 16, 60, 0, 28, 10 },
    };

    /// Under the belly: the fish lies between the thumb, on the near flank, and the fingers, which go round behind it. Letting go, they open and the hand draws back a little.
    void Under(HandPose to, int side)
    {
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        Vector3 snout = angler.Kneeling ? Vector3.ProjectOnPlane(angler.StaysHeld ? angler.Caught.forward : angler.Heading, Vector3.up).normalized : angler.Heading, head = snout;
        float open = angler.Opened;
        var size = angler.BellySize;
        // The fingers go on as the forearm comes, from the hip ahead: across the body, so that the tail stays clear of the sleeve.
        var fingers = level * new Vector3(-0.4f * side, 0, 0.92f);
        // With the fish, but never on its side; one that hangs on the line is taken round the middle from the hand's own side.
        float hangs = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.4f, 0.9f, Mathf.Abs(head.y))), on = 1 - hangs, length = angler.Caught.localScale.z;
        var up = Vector3.ProjectOnPlane(Vector3.Slerp(Vector3.RotateTowards(Vector3.up, angler.Caught.up, 0.35f, 0), level * new Vector3(-0.9f * side, 0.1f, -0.35f), hangs), head).normalized;
        if (!angler.StaysHeld && Vector3.Dot(Vector3.Cross(head, -up) * -side, fingers) < 0) head = -head;
        if (hangs > 0)
        {
            Grips.Palm(to, side, size.x);
            Round(to, to, 1, angler.Cradle - up * size.x, head, -up);
            float slim = Mathf.InverseLerp(0.03f, 0.02f, size.x) * Mathf.InverseLerp(0.01f, 0.012f, size.x);
            for (int f = 1; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], j == 0 ? 20 : j == 1 ? 90 : 50, slim);
        }
        if (on > 0)
        {
            float high = (size.z - size.y) / 2;
            int row = high < tall[1] ? 0 : high < tall[2] ? 1 : 2;
            float part = Mathf.InverseLerp(tall[row], tall[row + 1], high);
            float Fork(int i) => Mathf.Lerp(forks[row][i], forks[row + 1][i], part);
            var far = Vector3.Cross(head, -up) * -side;
            // Turned to where the forearm comes from, as far as the hold goes; a fish that heads away from the angler lies the other way in the hand.
            float roll = Fork(0) * Mathf.Deg2Rad, lean = Mathf.Clamp(Vector3.SignedAngle(far, Quaternion.Euler(0, angler.Turned, 0) * level * new Vector3(-0.84f * side, 0, 0.54f), up), -Fork(1), Fork(1)), aside = lean / Fork(1);
            Vector3 under = up * Mathf.Cos(roll) - far * Mathf.Sin(roll), way = Quaternion.AngleAxis(lean, under) * (far * Mathf.Cos(roll) + up * Mathf.Sin(roll)), along = Vector3.Cross(up, far) * aside;
            float round = new Vector2(high * Mathf.Cos(roll), size.x * Mathf.Sin(roll)).magnitude;
            var touch = angler.Cradle + up * ((size.y + size.z) / 2 - high * high * Mathf.Cos(roll) / round) + far * (size.x * size.x * Mathf.Sin(roll) / round) - along * 0.02f;
            (inFork.Wrist, inFork.Rotation) = (touch - way * 0.09f - under * 0.014f, Quaternion.LookRotation(way, -under));
            float rise = Fork(10) * Mathf.Deg2Rad;
            var lies = Quaternion.Inverse(inFork.Rotation) * (along * Mathf.Cos(rise) + up * Mathf.Sin(rise) + far * Fork(11));
            inFork.Thumb = new Vector3(-side * lies.x, lies.y, lies.z).normalized;
            (inFork.Bend[0, 0], inFork.Bend[0, 1], inFork.Bend[0, 2]) = (0, Fork(12), Fork(13));
            for (int f = 1; f < 5; f++) (inFork.Bend[f, 0], inFork.Bend[f, 1], inFork.Bend[f, 2]) = (Fork(2 * f), Fork(2 * f + 1), 0.55f * Fork(2 * f + 1));
            if (hangs > 0) Mix(to, inFork, on); else to.Set(inFork);
        }
        // A very small one lies on its side in the hollow of the palm, the fingers a little curled beside it: round it they closed on nothing, like a claw.
        float flat = angler.Palmed ? on : 0;
        if (flat > 0)
        {
            // Before the eyes the forearm comes from the left and the palm looks at the angler, as in photographs of minnows: from below it showed paddles for fingers.
            Vector3 palm = level * Vector3.Slerp(new(0, 0.8f, -0.6f), new(0, 0.97f, -0.26f), lowered), way = Vector3.ProjectOnPlane(Vector3.Slerp(level * new Vector3(0.95f, 0.1f, 0.3f), fingers + 0.3f * snout, lowered), palm).normalized;
            float stands = Vector3.Dot(palm, angler.Caught.up), high = (size.z - size.y) / 2;
            float low = (size.y + size.z) / 2 * stands - Mathf.Sqrt(high * high * stands * stands + size.x * size.x * (1 - stands * stands));
            (onPalm.Wrist, onPalm.Rotation) = (angler.Cradle + snout * 0.02f + palm * (low - 0.02f) - way * Mathf.Lerp(0.09f, 0.07f, lowered), Quaternion.LookRotation(way, -palm));
            onPalm.Thumb = new Vector3(0.72f, -0.05f, 0.69f); // well away from the fingers, or its snout ran into the thumb
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) onPalm.Bend[f, j] = f == 0 ? 6 * j : j == 0 ? 4 + 4 * f : j == 1 ? 16 + 5 * f : 9 + 4 * f;
            onPalm.Cup = 8;
            for (int f = 1; f < 5; f++) onPalm.Splay[f] = apart[f];
            LayOn(palmHold, onPalm, side, angler.Caught.GetComponent<Fish>(), flat: true, reach: 0.25f);
            Mix(to, onPalm, flat);
        }
        // In the air as photographs show it, from the angler's own eye (Grips). Down at the water it may head any way, and the hand lies as above.
        // One that turns on the line is taken as it will lie, whatever flank it shows just then (Angler.FishGrip).
        inAir = angler.StaysHeld ? 1 - angler.Borne : 1 - lowered;
        var held = angler.Caught.GetComponent<Fish>();
        if (!angler.Palmed) LayOn(borneHold, to, side, held, (1 - inAir) * (1 - open), flat: true); // cupped round it: flat, the fish lay on the hand as on a plate
        held.Sag = (1 - lowered) * (1 - open) * (angler.InArms ? 5 + 8 * angler.Load : angler.Palmed ? 0 : 6);
        if (inAir > 0 && !angler.Palmed)
        {
            var fish = angler.Caught;
            float middle = (size.y + size.z) / 2, half = (size.z - size.y) / 2;
            var back = angler.FishGrip * Vector3.up;
            if (angler.InArms) Grips.Under(photo, side, half); else
            {
                Grips.Lying(photo, side, half); Grips.Stouts(stout, side, half);
                float wide = Grips.Stout(half, size.x);
                Mix(photo, stout, Mathf.Min(1, wide));
                for (int f = 1; f < 5; f++) photo.Bend[f, 0] -= Mathf.Max(0, wide - 1) * (30 - 7 * f); // a catfish is widest at the head, under the first finger
                float little = wide > 1 ? Mathf.Max(0, 3 - 2 * wide) : wide; // the belly of a char or carp reaches back to the little finger, a catfish's ends before it
                photo.Bend[4, 0] -= 16 * little; photo.Bend[4, 1] += 6 * little;
            }
            Round(photo, photo, 1, (angler.InArms ? angler.Cradle : fish.position - fish.forward * (angler.InHandAt * length)) + back * middle, fish.forward, back);
            if (angler.InArms)
            {
                // A little aslant under the belly, as the forearm comes from the ribs. At 38 degrees it came in from the left at the height of the shoulder and covered the corner.
                Vector3 across = Vector3.ProjectOnPlane(photo.Rotation * Vector3.forward, back).normalized, bears = angler.Cradle + back * (middle - half);
                var aslant = Quaternion.FromToRotation(across, Vector3.RotateTowards(across, -fish.forward, Aslant * Mathf.Deg2Rad, 0));
                (photo.Wrist, photo.Rotation) = (bears + aslant * (photo.Wrist - bears), aslant * photo.Rotation);
                for (int f = 1; f < 5; f++) photo.Splay[f] += 0.5f * apart[f] * angler.Load; // the weight spreads them
            }
            // Tipped over, the thumb stays on the flank until the fish all but lies, and only then goes under the belly beside the palm: mixed all the way, it stood off for a fifth of a second.
            bool tips = angler.InArms && !angler.TailFirst && !angler.Kneeling && !angler.Keeping;
            float under = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 0.15f, Mathf.Abs(head.y)));
            if (tips && under < 1)
            {
                // Nearer to the eye, so that the thumb lies on the flank one sees: behind the fish it was hidden and the hand seemed only to lean on it. The fingers open for that.
                photo.Wrist += Vector3.ProjectOnPlane(eye.position - angler.Cradle, fish.forward).normalized * (0.55f * half * (1 - under));
                for (int f = 1; f < 5; f++) photo.Bend[f, 0] -= 15 * (1 - under);
            }
            var (thumb, thumb0, thumb1, thumb2) = (photo.Thumb, photo.Bend[0, 0], photo.Bend[0, 1], photo.Bend[0, 2]);
            // Still turning into the grip it is not yet where the hold takes it to be.
            // Nor on one for both arms that still hangs from the line: laid on it then, if it happened to hang turned into the grip, the thumb stood up along its belly and the elbow came 10 cm in, the sleeve before the view (run 616).
            LayOn(bellyHold, photo, side, held, angler.Near ? 1 : Mathf.InverseLerp(15, 3, Quaternion.Angle(angler.FishGrip, fish.rotation)) * (angler.InArms && !angler.TailFirst ? on : 1), flat: true);
            if (tips)
            {
                photo.Thumb = Vector3.Slerp(thumb, photo.Thumb, under);
                (photo.Bend[0, 0], photo.Bend[0, 1], photo.Bend[0, 2]) = (Mathf.Lerp(thumb0, photo.Bend[0, 0], under), Mathf.Lerp(thumb1, photo.Bend[0, 1], under), Mathf.Lerp(thumb2, photo.Bend[0, 2], under));
            }
            Mix(to, photo, inAir);
            if (angler.Near)
            {
                // It feels the fish: no finger quite still, all of them hard as it kicks, and the thumb slips along the back and is set down again.
                float hard = angler.Clenched, slides = angler.Slipped * inAir;
                for (int f = 1; f < 5; f++) (to.Bend[f, 1], to.Bend[f, 2]) = (to.Bend[f, 1] + inAir * (11 * hard + 8 * (Mathf.PerlinNoise(0.8f * beat, 70 + f) - 0.5f)), to.Bend[f, 2] + inAir * 8 * hard);
                to.Thumb = Vector3.Slerp(to.Thumb, new Vector3(0.3f, -0.1f, 0.95f), 0.7f * slides);
                to.Bend[0, 1] += inAir * (8 * hard - 26 * slides);
            }
            // From the one hold to the other the thumb lifts off and goes round over the back: only mixed, it went through the flank.
            float lifts = angler.StaysHeld ? Mathf.SmoothStep(0, 1, Mathf.Min(1 - inAir, inAir) * 5) : 0;
            to.Thumb = Vector3.Slerp(to.Thumb, new Vector3(0.88f, 0.02f, 0.47f), lifts); // low over the back: higher it stood up like a hitchhiker's
            for (int j = 0; j < 3; j++) to.Bend[0, j] = Mathf.Lerp(to.Bend[0, j], HandShape.Loose(0, j, 0) + 6, lifts);
        }
        held.Cupped = 1 - open;
        held.Combed = angler.InArms || angler.Palmed ? 0 : inAir * (1 - open); // the hand over the back lays the dorsal fin down
        to.Wrist += level * (angler.StaysHeld ? new Vector3(-0.035f, 0.01f, -0.045f) : new Vector3(0, -0.012f, -0.04f)) * open;
        to.Thumb = Vector3.Slerp(to.Thumb, new Vector3(0.6f, -0.35f, 0.8f), open);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], HandShape.Loose(f, j, 0) + eased[f], open);
        for (int f = 1; f < 5; f++) to.Splay[f] = Mathf.Lerp(to.Splay[f], apart[f], open); // at ease, not spread like a star
        Slacken(to, side);
    }

    /// The skin of a right hand's palm: beside and before the wrist, the last in the web between thumb and forefinger and in the fold under the fingers, and how deep it lies there, millimetres:
    /// under a fish on the open palm, under the belly in one hand and in both, and round a tail, where the ball of the thumb stands out. How thick the flesh lies on the bones of each finger. All from the model as it holds them.
    static readonly Vector2[] palm =
    {
        new(-22, 30), new(2, 30), new(26, 30), new(-22, 45), new(2, 45), new(26, 45), new(-22, 60), new(2, 60), new(26, 60), new(2, 75), new(26, 75), new(-10, 88), new(14, 88), new(36, 88), new(-26, 75), new(-19, 78), new(-14, 77), new(13, 71)
    };
    static readonly float[][] deep =
    {
        new[] { 38, 34, 27, 37, 31, 23, 27, 19, 17, 15, 20, 18, 17, 17, 17, 17, 17, 17f }, new[] { 30, 22, 18, 32, 20, 22, 22, 14, 20, 17, 19, 18, 17, 17, 17, 17, 16, 29f },
        new[] { 38, 28, 24, 37, 27, 20, 20, 17, 16, 17, 19, 18, 17, 17, 18, 20, 18, 19f }, new[] { 37, 24, 18, 47, 21, 17, 48, 16, 17, 17, 19, 18, 17, 17, 15, 20, 19, 17f }
    };
    static readonly float[] flesh = { 0.0108f, 0.0092f, 0.0102f, 0.0084f, 0.0071f };

    /// Lays a hand that is nearly right on the fish as it is: the palm goes to its skin, then thumb and fingers close from the knuckle on until they touch.
    /// `reach`: how much further than now the fingers may close. `flat`: it turns a little under the weight, until the palm bears it from the web to the little finger and to the heel.
    /// Reckoned anew only when the fish has moved in the hand by a millimetre or its tail by three; `on` keeps the last one, in the fish's own space.
    void LayOn(Hold on, HandPose hand, int side, Fish fish, float all = 1, bool flat = false, float reach = 1)
    {
        if (all <= 0 || fish.round.Length == 0) return; // not measured yet: the hand as the tables have it
        var body = fish.transform;
        var back = Quaternion.Inverse(body.rotation);
        Vector3 wrist = back * (hand.Wrist - body.position), bent = fish.Tip;
        var turn = back * hand.Rotation;
        // One fitting takes about a millisecond, and a fish that kicks asks for one with each hand every frame: one hand a frame, and the same one not twice running.
        bool may = !Application.isPlaying || Time.frameCount > fitted && Time.frameCount > on.fitted + 1;
        bool other = on.fish != fish || on.length != fish.Length;
        if (other || may && ((wrist - on.wrist).sqrMagnitude > 1e-6f || (bent - on.bent).sqrMagnitude > 9e-6f || Quaternion.Angle(turn, on.turn) > 0.7f))
        {
            fitted = on.fitted = Time.frameCount;
            (on.fish, on.length, on.wrist, on.turn, on.bent) = (fish, fish.Length, wrist, turn, bent);
            Press(hand, side, fish, flat, reach);
            on.laid.Set(laid);
            (on.laid.Wrist, on.laid.Rotation) = (back * (laid.Wrist - body.position), back * laid.Rotation);
        }
        laid.Set(on.laid);
        // Fitted anew a finger may find another place on the fish, and jumped there from one frame to the next: it goes as fast as a finger does.
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) laid.Bend[f, j] = on.bends[f, j] = other ? laid.Bend[f, j] : Mathf.MoveTowards(on.bends[f, j], laid.Bend[f, j], (angler.Near && angler.Borne > 0 ? 130 : 220) * step); // in no hurry round one that turns in the water
        (laid.Wrist, laid.Rotation) = (body.position + body.rotation * on.laid.Wrist, body.rotation * on.laid.Rotation);
        Mix(hand, laid, all);
    }
    class Hold { public readonly HandPose laid = new(); public Fish fish; public float length; public Vector3 wrist, bent; public Quaternion turn; public int fitted; public readonly float[,] bends = new float[5, 3]; }
    int fitted; // the frame of the last one, by whichever hand
    readonly Hold tailHold = new(), bellyHold = new(), palmHold = new(), borneHold = new();

    void Press(HandPose hand, int side, Fish fish, bool flat, float reach)
    {
        const float press = 0.001f;
        fish.Felt();
        laid.Set(hand);
        var down = hand.Rotation * Vector3.down;
        var skin = deep[!flat ? 3 : reach < 1 ? 0 : angler.InArms ? 2 : 1];
        bool ball = skin == deep[2] || skin == deep[3]; // the ball of the thumb goes with the thumb (Close): measured for one pose of it, it kept the palm a centimetre off in another
        float gone = 0, rolled = 0, tipped = 0;
        for (int again = 0; again < (flat ? 8 : 3); again++)
        {
            float web = 1, beyond = 1, heel = 1, roots = 1; // on the thumb's side, on the little finger's, near the wrist, and at the roots of the fingers
            for (int k = 0; k < palm.Length; k++)
            {
                if (ball && k is 0 or 3 or 6) continue;
                float x = palm[k].x, z = palm[k].y, off = fish.Off(laid.Wrist + laid.Rotation * new Vector3(x * side, -skin[k], z) * 0.001f);
                if (z > 70 && x > -12) roots = Mathf.Min(roots, off);
                if (z < 50) heel = Mathf.Min(heel, off); else if (x < 10) web = Mathf.Min(web, off); else beyond = Mathf.Min(beyond, off);
            }
            float front = Mathf.Min(web, beyond), go = Mathf.Clamp(gone + Mathf.Min(front, heel) + (reach < 1 ? -0.003f : flat ? press : -press), -0.03f, 0.03f) - gone;
            gone += go;
            laid.Wrist += down * go;
            if (!flat || again > 6) continue;
            // About the web.
            var root = new Vector3(-0.019f * side, -0.0228f, 0.078f);
            var pivot = laid.Wrist + laid.Rotation * root;
            float roll = Mathf.Clamp(rolled + 0.6f * Mathf.Rad2Deg * Mathf.Atan((beyond - web) / 0.045f), reach < 1 ? -MostRoll : 0, MostRoll) - rolled;
            float tip = Mathf.Clamp(tipped + 0.6f * Mathf.Rad2Deg * Mathf.Atan((heel - roots) / 0.04f), 0, MostTip) - tipped;
            (rolled, tipped) = (rolled + roll, tipped + tip);
            laid.Rotation *= Quaternion.Euler(-tip, 0, -side * roll);
            laid.Wrist = pivot - laid.Rotation * root;
        }
        if (skin == deep[3])
        {
            // Under the tail, along its flank, or between: wherever the thumb comes nearest to lying on it.
            // Chosen once a fish and once more as it comes out of the net, or it would jump to and fro as the tail beats.
            (Vector3 under, Vector3 flank, float nearest) = (hand.Thumb, new(0.26f, -0.62f, 0.74f), 9);
            if (thumbOn != fish || Mathf.Abs(angler.OutOfNet - thumbSince) > 0.1f || angler.OutOfNet == 1 && thumbSince < 1)
            {
                (thumbOn, thumbSince) = (fish, angler.OutOfNet);
                for (int k = 0; k < 4; k++)
                {
                    hand.Thumb = Vector3.Slerp(under, flank, k / 3f);
                    Close(hand, side, 0, fish, press, reach, ball);
                    HandShape.Finger(laid, side, 0, joints, turns);
                    float off = Mathf.Abs(fish.Off(Vector3.Lerp(joints[2], joints[3], 0.6f)) - flesh[0]) + 0.001f * k;
                    if (off < nearest) (nearest, thumbAside) = (off, k / 3f);
                }
            }
            hand.Thumb = Vector3.Slerp(under, flank, thumbAside);
        }
        // A finger whose root is in the flesh however far it opens moves the whole hand out.
        float gives = 5; // degrees: further round, the fingers were no longer seen from the eye
        for (int again = 0; again < 4; again++)
        {
            float stuck = 0, bears = 0;
            foreach (int f in fromMiddle) if (Close(hand, side, f, fish, press, reach, ball) is var deep && (f > 0 || ball)) if (f == 0 && flat) bears = deep; else stuck = Mathf.Min(stuck, deep);
            if (stuck > -0.0015f && (bears > -0.0015f || gives <= 0)) break;
            // Where only the ball of the thumb is too deep under a belly the hand rolls off it: moved out, the hollow of the palm hung a centimetre below the fish.
            if (bears < 0 && gives > 0)
            {
                float by = Mathf.Min(gives, Mathf.Rad2Deg * -bears / 0.05f);
                gives -= by;
                Vector3 hollow = new(0.015f * side, -0.0185f, 0.07f), stays = laid.Wrist + laid.Rotation * hollow;
                laid.Rotation *= Quaternion.Euler(0, 0, -side * by);
                laid.Wrist = stays - laid.Rotation * hollow;
            }
            laid.Wrist += down * stuck;
        }
        // In one hand the belly bears on the fingers: hung from the web, two of them hooked round nothing beside it.
        if (flat && reach == 1 && Vector3.Dot(down, fish.transform.up) < 0.85f) for (int again = 0; again < 3; again++)
        {
            float hangs = 0.012f;
            for (int f = 1; f < 4; f++)
            {
                HandShape.Finger(laid, side, f, joints, turns);
                for (int k = 0; k < 3; k++) hangs = Mathf.Min(hangs, fish.Off(Vector3.Lerp(joints[1], joints[2], 0.4f * k)) - flesh[f]);
            }
            if (hangs < 0.002f) break;
            laid.Wrist += fish.transform.up * (0.8f * hangs);
            foreach (int f in fromMiddle) Close(hand, side, f, fish, press, reach, ball);
        }
        if (flat && reach == 1 && angler.Borne < 0.5f) foreach (int f in fromMiddle) if (f > 0) Pad(side, f, fish);
        // Round a tail the root of the fin gives way to the last fingers: they close as the one before them.
        if (!flat) for (int f = 3; f < 5; f++) if (laid.Bend[f, 0] < laid.Bend[f - 1, 0] - 30) for (int j = 0; j < 3; j++) laid.Bend[f, j] = laid.Bend[f - 1, j] + 4;
        // On its way down in one hand a small one touches a finger here and there: those that missed it stood out straight, like a fan.
        if (flat && reach == 1 && angler.Near && angler.Borne > 0) for (int f = 3; f < 6; f++) for (int j = 0; j < 3; j++) laid.Bend[f == 5 ? 1 : f, j] = Mathf.Clamp(laid.Bend[f == 5 ? 1 : f, j], laid.Bend[f == 5 ? 2 : f - 1, j] - 10, laid.Bend[f == 5 ? 2 : f - 1, j] + 8);
        // And as it turns across them they give way, but never as straight as a board.
        if (flat && reach == 1 && angler.Near && angler.Borne > 0) for (int f = 1; f < 5; f++) for (int j = 1; j < 3; j++) laid.Bend[f, j] = Mathf.Max(laid.Bend[f, j], j == 1 ? 16 : 9);
        // Under one that lies on the open palm, or across it, no finger stands up by itself.
        if (reach < 1 || flat && angler.InArms) for (int f = 3; f < 6; f++) for (int j = 0; j < 3; j++) laid.Bend[f == 5 ? 1 : f, j] = Mathf.Min(laid.Bend[f == 5 ? 1 : f, j], laid.Bend[f == 5 ? 2 : f - 1, j] + 5);
    }
    static readonly int[] fromMiddle = { 0, 2, 3, 4, 1 };

    /// One finger of `laid`, as in `hand` first, opened or closed until it touches. Returns how deep it still is.
    float Close(HandPose hand, int side, int f, Fish fish, float press, float reach, bool ball)
    {
        float a = hand.Bend[f, 0], b = hand.Bend[f, 1], c = hand.Bend[f, 2];
        float Least(float a, float b, float c)
        {
            (laid.Bend[f, 0], laid.Bend[f, 1], laid.Bend[f, 2]) = (a, b, c);
            HandShape.Finger(laid, side, f, joints, turns);
            float least = 1;
            if (f == 0 && ball) for (int k = 1; k < 4; k++) least = Mathf.Min(least, fish.Off(Vector3.Lerp(joints[0], joints[1], 0.3f * k)) - 0.022f + 0.003f * k); // some of it gives
            for (int j = f == 0 ? 1 : 0; j < 3; j++) for (int k = 1; k < 4; k++) least = Mathf.Min(least, fish.Off(Vector3.Lerp(joints[j], joints[j + 1], k / 3.3f)) - flesh[f] - (j == 0 && k == 1 ? 0.004f : 0)); // thicker at the root
            return least + press;
        }
        // How much of these further bends it takes, 0 to 1, before it is in the flesh.
        float Until(float a, float b, float c, float da, float db, float dc)
        {
            if (Least(a + da, b + db, c + dc) > 0) return 1;
            float s = 0;
            for (float step = 0.5f; step > 0.01f; step /= 2) if (Least(a + da * (s + step), b + db * (s + step), c + dc * (s + step)) > 0) s += step;
            return s;
        }
        // The thumb lies along the flank rather than in it, and under a belly flat beside the palm.
        if (f == 0) for (int k = 0; k < (ball ? 10 : 6); k++)
        {
            laid.Thumb = k < 6 ? Vector3.Slerp(hand.Thumb, new Vector3(0.75f, -0.6f, 0.25f), k / 5f) : Vector3.Slerp(new Vector3(0.75f, -0.6f, 0.25f), new Vector3(0.92f, 0.25f, 0.3f), (k - 5) / 4f);
            if (Least(-12, 0.2f * b, 0.2f * c) > 0) break;
        }
        if (Least(a, b, c) < 0)
        {
            float s = Until(-12, 0.2f * b, 0.2f * c, a + 12, 0.8f * b, 0.8f * c);
            (a, b, c) = (Mathf.Lerp(-12, a, s), b * Mathf.Lerp(0.2f, 1, s), c * Mathf.Lerp(0.2f, 1, s));
        }
        float most0 = (f == 0 ? 15 : 40) * reach, most = most0;
        a += most * Until(a, b, c, most, 0, 0);
        b += 50 * reach * Until(a, b, c, 0, 50 * reach, 0);
        most = Mathf.Max(0, 0.7f * b + 15 - c) * reach;
        c += most * Until(a, b, c, 0, 0, most);
        float left = Least(a, b, c);
        if (left > 0.004f && reach == 1)
        {
            // Closed as far as it goes it has passed by: where on the way was it nearest?
            float least = left;
            for (int k = 0; k < 6; k++) for (int m = 0; m < 6; m++)
            {
                float bent = hand.Bend[f, 1] + 10 * m, now = Least(hand.Bend[f, 0] + most0 * k / 5, bent, 0.65f * bent);
                if (now > 0 && now < least) (least, a, b, c) = (now, hand.Bend[f, 0] + most0 * k / 5, bent, 0.65f * bent);
            }
            left = Least(a, b, c);
        }
        // Straight at the knuckle because its root is against the back, and curled over nothing: the hand goes out a little.
        if (f > 0 && reach == 1 && a < -5 && fish.Off(joints[3]) > 0.012f) return -0.003f;
        // Nothing there to close on: it lies beside the finger next to it, a little more bent.
        if (left > 0.006f)
        {
            var (like, next, more) = f is 0 or 2 || reach < 1 ? (hand, f, 0) : (laid, f == 4 ? 3 : 2, 4);
            for (int j = 0; j < 3; j++) laid.Bend[f, j] = like.Bend[next, j] + more;
        }
        return Mathf.Min(0, left);
    }
    /// Its pad on the scales, not only some part of the finger: one that touched with its middle hung its tip in the air beside the belly.
    void Pad(int side, int f, Fish fish)
    {
        int next = f == 1 ? 2 : f - 1;
        float Off()
        {
            HandShape.Finger(laid, side, f, joints, turns);
            float off = Mathf.Abs(fish.Off(Vector3.Lerp(joints[2], joints[3], 0.6f)) - flesh[f]);
            for (int j = 0; j < 3; j++) for (int k = j == 0 ? 2 : 1; k < 4; k++) off += 3 * Mathf.Max(0, flesh[f] - 0.001f - fish.Off(Vector3.Lerp(joints[j], joints[j + 1], k / 3.3f)));
            return f == 2 ? off : off + 5e-5f * (Mathf.Abs(laid.Bend[f, 0] - laid.Bend[next, 0]) + Mathf.Abs(laid.Bend[f, 1] - laid.Bend[next, 1])); // like the one beside it
        }
        float least = Off();
        for (float step = 16; step > 1; step /= 2) for (int again = 0; again < 3; again++)
        {
            bool nearer = false;
            for (int j = 0; j < 3; j++) for (int way = -1; way < 2; way += 2)
            {
                float was = laid.Bend[f, j];
                laid.Bend[f, j] = Mathf.Clamp(was + way * step, j == 0 ? -15 : 5, j == 0 ? 75 : j == 1 ? 100 : 65);
                if (Off() is var off && off < least - 1e-5f) (least, nearer) = (off, true); else laid.Bend[f, j] = was;
            }
            if (!nearer) break;
        }
    }
    readonly HandPose laid = new();
    Fish thumbOn;
    float thumbSince, thumbAside;
    const float Aslant = 16, Square = 70, Fold = 0.074f;
    const float MostRoll = 12, MostTip = 18;

    const float Arms = (HandShape.UpperArm + HandShape.Forearm) * 0.965f, Lean = 0.15f, Bends = 37, Gives = 20;
    /// As far from the shoulder as a fist can hold something: the wrist lies up to 9 cm behind it.
    public const float Grasp = Arms + Lean - 0.095f;

    /// The rod's root drawn in along the line of sight until the right arm holds it with a bent elbow, so that it stays where it is in the picture. Held out where it had been put, the
    /// arm was always all but straight, and with a fish on the shoulder had to come out before the eyes for it.
    public Vector3 Within(Vector3 root, Quaternion turned)
    {
        if (!rod || gripped != angler.Way) return root;
        var body = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * chest.Shoulder(Quaternion.Inverse(Quaternion.Euler(0, eye.eulerAngles.y, 0)) * (Shoulder(eye, 1) - eye.position), 1);
        Vector3 wrist = root + turned * onRod.Wrist, sight = wrist - eye.position, from = eye.position - body;
        float far = Vector3.Distance(wrist, body), over = far - Held;
        if (over <= 0) return root;
        float most = Held + Slack * (1 - Mathf.Exp(-over / Slack)), a = sight.sqrMagnitude, b = Vector3.Dot(sight, from), c = from.sqrMagnitude - most * most;
        if (c >= 0) return root;
        return root + sight * (Mathf.Min(1, (-b + Mathf.Sqrt(b * b - a * c)) / a) - 1);
    }
    const float Held = 0.42f, Slack = 0.1f;

    /// Where a shoulder is while nothing pulls at the arm. `follow` is how much of the head's nodding it takes part in.
    public static Vector3 Shoulder(Transform eye, int side, float follow = 0.35f)
    {
        var off = new Vector3(side * 0.21f, -0.31f, -0.07f);
        return eye.position + Vector3.Lerp(Quaternion.Euler(0, eye.eulerAngles.y, 0) * off, eye.rotation * off, follow);
    }

    /// Shoulder and elbow. The elbow goes first to where the wrist is easy, `along` from it or straight back from the hand, and the shoulder comes along as far as a
    /// body gives. The shoulders stay with the body when the head looks down, and lean after a hand that goes too far. `bow`: how far the body bends down with it.
    void Reach(HandPose pose, int side, bool rising = true, float bow = 0, Vector3? along = null, bool wrist = false, bool placed = false, bool tucked = false)
    {
        var ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var low = rising ? Vector3.down * ((1 - raised) * 0.45f) : Vector3.zero; // a rod that comes out brings its hand along
        pose.Wrist += low;
        int i = side < 0 ? 0 : 1;
        var body = eye.position + ahead * chest.Shoulder(Quaternion.Inverse(ahead) * (Shoulder(eye, side) - eye.position), side) + low + Vector3.down * bow;
        bool camps = camper && (camper.Held[0] != null || camper.Held[1] != null || since[i] is > 0 and < 1); // and while it lets go: the forearm sank into the bank, and the hand was cut off again
        works[i] = !camps; // bent over an axe or a log the eye itself goes down and ahead (Chopper): the chest leaning out besides brought the cut end of the sleeve into the view
        float brace = Mathf.SmoothStep(0, 1, fought);
        // The heavier the pull, the lower and closer the elbow; it gives and is set again, never twice the same.
        float load = side > 0 ? brace * hauled : 0;
        float Works(float seed) => (Mathf.PerlinNoise(1.3f * alive, seed) - 0.5f) * load;
        var usual = (HandShape.Middle(body, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, Pole(body, pose.Wrist, side)) - pose.Wrist).normalized;
        var easy = pose.Wrist + Vector3.RotateTowards(usual, along ?? pose.Rotation * Vector3.back, placed ? Mathf.PI : side > 0 && angler.Casting && !angler.Loading ? 0.4f : 1, 0) * HandShape.Forearm;
        // Nobody holds a wrist dead straight: with the forearm in line with every hand two hands at a hook stood up out of the picture like puppets. It gives a little towards where the elbow hangs, or `towards`.
        // Not at the hook of a fish in the other hand: with the elbow down, the wrist stood up between them as a hump.
        if (along == null && !wrist && !(side > 0 && angler.Near && angler.Unhooking > 0))
        {
            var behind = pose.Rotation * Vector3.back;
            if (Vector3.Angle(behind, easy - pose.Wrist) < Gives) easy = pose.Wrist + Vector3.RotateTowards(behind, usual, Gives * Mathf.Deg2Rad, 0) * HandShape.Forearm;
        }
        if (wrist)
        {
            // Round a rod the wrist gives only so much, to the back of the hand and to the little finger: past that the elbow goes with the hand. It hangs as low as that lets it.
            // In a strike the butt lies along under the forearm, for which the hand bends further to the little finger.
            float struck = Mathf.Max(angler.StruckUp, brace);
            var fore = Quaternion.Inverse(pose.Rotation) * Vector3.Slerp(-usual, rod.forward, Mathf.Max(0.8f * angler.StruckUp, 0.3f * brace));
            var bent = Vector2.ClampMagnitude(new(Mathf.Clamp(Mathf.Atan2(-fore.y, new Vector2(fore.x, fore.z).magnitude) * Mathf.Rad2Deg, 0, 12), Mathf.Clamp(Mathf.Atan2(-fore.x, fore.z) * Mathf.Rad2Deg, 0, 20 + 12 * struck)), 24 + 10 * struck);
            easy = pose.Wrist - pose.Rotation * (Quaternion.Euler(bent.x, -bent.y, 0) * Vector3.forward) * HandShape.Forearm;
            // In a throw and a quick turn, with nothing on the line, the wrist gives all it can and the elbow stays under the hand: level with it the sleeve lay across the view.
            float hang = angler.Loading ? 0 : Mathf.Max(angler.Casting ? 1 : 0, Mathf.InverseLerp(8, 40, Mathf.Abs(angler.Trailing)));
            var down = (easy - pose.Wrist) / HandShape.Forearm;
            float over = Mathf.InverseLerp(0.22f, 0.02f, (Quaternion.Inverse(ahead) * (pose.Wrist - eye.position)).x); // the hand led across to the left: the elbow comes in under it, or the sleeve lay over half the view
            float drop = angler.Loading ? down.y : Mathf.Min(down.y, Mathf.Lerp(angler.Way == Tackle.Fly ? -0.35f : Mathf.Lerp(0.05f, Mathf.Lerp(-0.35f - 0.3f * load, -0.88f, over), brace), -0.6f, hang)); // at rest too: the fly rod lies so low that the sleeve lay level. With a reel an elbow under the hand only bends the wrist
            easy = pose.Wrist + (new Vector3(down.x, 0, down.z).normalized * Mathf.Sqrt(1 - drop * drop) + Vector3.up * drop) * HandShape.Forearm;
            // With a fish on, from the lower right as filmed (TSUUmWgg2oA, xbeaWxipvXg): the elbow out beside the ribs, not under the hand.
            if (angler.Way != Tackle.Fly) easy = pose.Wrist + Vector3.Slerp((easy - pose.Wrist).normalized, ahead * new Vector3(0.62f, -0.55f, -0.56f), brace * (1 - over)) * HandShape.Forearm;
        }
        if (load > 0) easy = pose.Wrist + (easy - pose.Wrist + ahead * new Vector3(-0.05f * load + 0.09f * Works(51), 0.07f * Works(52), 0)).normalized * HandShape.Forearm;
        // A throw cocks the wrist instead of lifting the elbow over the eyes. It has weight: it comes after the hand and swings a little past.
        var to = Quaternion.Inverse(ahead) * (easy - eye.position);
        // Going down on the knees the hand sinks fast, and the elbow, left behind over it, stood up in the view like a knee (Logs/hands/375).
        var at = Quaternion.Inverse(ahead) * (pose.Wrist - eye.position);
        // In a strike too the forearm goes with the hand, and in a pull at the fly line.
        if (angler.Kneeling || side > 0 && angler.StruckUp > 0 || side < 0 && job == Job.Strip) elbows[i] += (at - wrists[i]) * 0.8f;
        wrists[i] = at;
        if ((to - elbows[i]).sqrMagnitude > 0.16f) (elbows[i], elbowSpeeds[i], rolled[i], wasFar[i]) = (to, default, default, true);
        for (float left = step; left > 0; left -= 1 / 60f)
        {
            float h = Mathf.Min(left, 1 / 60f);
            elbowSpeeds[i] += ((to - elbows[i]) * 150 - elbowSpeeds[i] * 16) * h;
            elbows[i] += elbowSpeeds[i] * h;
        }
        easy = eye.position + ahead * elbows[i];
        easy = pose.Wrist + (easy - pose.Wrist).normalized * HandShape.Forearm;
        var give = easy + (body - easy).normalized * HandShape.UpperArm - body;
        // The arm with the rod comes from further round, so that it is not the wrist that bends when the rod goes back over the shoulder.
        float far = placed ? 0.3f : wrist ? 0.2f : 0.12f; // bent over a thing on the ground the shoulder goes with the elbow, unseen
        var shoulder = body + Vector3.ClampMagnitude(give, far);
        const float most = Arms;
        var arm = pose.Wrist - shoulder;
        bool reached = give.magnitude <= far; // the elbow can lie just where it is easy
        if (!reached && arm.magnitude > most + Lean) arm = pose.Wrist - (shoulder = body);
        if (!reached && arm.magnitude > most)
        {
            shoulder += arm.normalized * Mathf.Min(arm.magnitude - most, Lean);
            pose.Wrist = shoulder + Vector3.ClampMagnitude(pose.Wrist - shoulder, most); // out of reach: stretch towards it
        }
        pose.Shoulder = shoulder;
        pose.Elbow = reached ? easy : HandShape.Middle(shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, easy - shoulder);
        if (angler.Kneeling) pose.Elbow = HandShape.Above(angler.SeenBed(pose.Elbow) + 0.09f, shoulder, pose.Wrist, pose.Elbow); // low over a bank of stones: not in them
        else if (camps) pose.Elbow = HandShape.Above(camper.ground.SampleHeight(pose.Elbow) + camper.ground.transform.position.y + 0.08f, shoulder, pose.Wrist, pose.Elbow); // picking things up: the sleeve was cut in two by the ground
        // However the arm had to come, no wrist bends further than this: the elbow gives, and the shoulder, which nobody sees, goes with it.
        Vector3 straight = pose.Rotation * Vector3.back, lower = pose.Elbow - pose.Wrist;
        float bends = side > 0 && (brace > 0 || angler.Way == Tackle.Fly && (wrist || placed && angler.FlyRest > 0.5f)) ? (angler.Way == Tackle.Fly ? 34 : Mathf.Lerp(Bends, 32, brace)) + 6 * Works(53) : side > 0 && placed ? 47 : Bends; // the rod pointed down in the resting hand: nothing pulls at the wrist
        if (side > 0) asked = Vector3.Angle(straight, lower);
        if (Vector3.Angle(straight, lower) > bends)
        {
            var upper = pose.Shoulder - pose.Elbow;
            pose.Elbow = pose.Wrist + Vector3.RotateTowards(straight, lower.normalized, bends * Mathf.Deg2Rad, 0) * HandShape.Forearm;
            upper = Vector3.Slerp(upper.normalized, (body - pose.Elbow).normalized, brace) * HandShape.UpperArm; // in a fight the upper arm still hangs from the body: it went up with the elbow, the shoulder at the height of the eyes
            pose.Shoulder = pose.Elbow + upper;
        }
        // Where the elbow had no other way the shoulder went with it: softly, for it is flesh. In one frame, it leapt 6 cm as a hand reached for a fish.
        var gives = Quaternion.Inverse(ahead) * (pose.Shoulder - body);
        if (wasFar[i]) (drawnOut[i], drawnSpeed[i], wasFar[i]) = (gives, default, false);
        Trunk.Spring(ref drawnOut[i], ref drawnSpeed[i], Vector3.ClampMagnitude(gives, camps ? 0.3f : 0.04f), 18, Mathf.Max(step, 1e-4f));
        var hint = pose.Elbow - pose.Shoulder;
        pose.Shoulder = body + ahead * drawnOut[i];
        var reach = pose.Wrist - pose.Shoulder;
        if (reach.magnitude > Arms) pose.Shoulder = pose.Wrist - reach.normalized * Arms;
        if (tucked)
        {
            const float round = 0.075f; // the sleeve's end and a little
            var p = eye.InverseTransformPoint(pose.Shoulder);
            float ty = Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2), tx = ty * Mathf.Max(1.78f, view.aspect);
            p.z = Mathf.Min(p.z, Mathf.Max((-p.y - round * Mathf.Sqrt(1 + ty * ty)) / ty, (Mathf.Abs(p.x) - round * Mathf.Sqrt(1 + tx * tx)) / tx));
            pose.Shoulder = eye.TransformPoint(p);
            pose.Wrist = pose.Shoulder + Vector3.ClampMagnitude(pose.Wrist - pose.Shoulder, Arms);
        }
        if (angler.Overboard)
        {
            // Bent out over the water one looks straight down past the shoulders: lowered with the body (`bow`) they lay in the view, the cut ends of the sleeves like balloons.
            // So they go out of it over its lower edge, as near to there as the arm still reaches the hand.
            const float round = 0.1f;
            float half = view.fieldOfView * Mathf.Deg2Rad / 2;
            var out_ = eye.rotation * new Vector3(0, -Mathf.Cos(half), -Mathf.Sin(half));
            // The elbows down too: on the way round over the rail one stood up before the eye like a ball. Not the left one to starboard, which comes over the oarlock last, its hand low under the belly.
            if (angler.Kneeling) hint += out_ * (lowered * (side > 0 ? 1 : Mathf.Clamp01(-3 * Vector3.Dot(Rower.Under.transform.right, eye.forward))));
            float inside = round - Vector3.Dot(pose.Shoulder - eye.position, out_), far_ = Mathf.Min(round - Vector3.Dot(pose.Wrist - eye.position, out_), Arms); // at most at arm's length: left where it was for lack of 2 cm, the sleeve's end was a ball again
            if (inside > 0)
            {
                var foot = pose.Wrist + out_ * far_;
                pose.Shoulder = foot + Vector3.ClampMagnitude(pose.Shoulder + out_ * inside - foot, Mathf.Sqrt(Arms * Arms - far_ * far_));
            }
        }
        pose.Elbow = HandShape.Middle(pose.Shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, hint);
        // No elbow goes round faster than a person's: held off the lake bed it changed sides in one frame, 12 cm (Logs/hands/374).
        var line = (pose.Wrist - pose.Shoulder).normalized;
        var centre = pose.Shoulder + Vector3.Project(pose.Elbow - pose.Shoulder, line);
        var off = pose.Elbow - centre;
        if (rolled[i] != default) off = Vector3.RotateTowards(Vector3.ProjectOnPlane(ahead * rolled[i], line).normalized, off.normalized, 600 * Mathf.Deg2Rad * step, 0) * off.magnitude;
        pose.Elbow = centre + off;
        rolled[i] = Quaternion.Inverse(ahead) * off.normalized;
    }

    /// The rod hand on its rod. Round the cork the palm turns under as the rod comes down level, the forearm then from the right along the butt, and back behind the rod
    /// as it goes up: with the palm always at the side a level rod wanted the elbow over the hand or the wrist bent 45 degrees.
    void Grip(Transform on, HandPose to)
    {
        Place(onRod, on, to);
        var over = Quaternion.AngleAxis(-under, on.forward);
        (to.Wrist, to.Rotation) = (on.position + over * (to.Wrist - on.position), over * to.Rotation);
    }

    static void Place(HandPose pose, Transform on, HandPose to)
    {
        to.Set(pose);
        to.Wrist = on.TransformPoint(pose.Wrist);
        to.Rotation = on.rotation * pose.Rotation;
    }

    /// Works out once how the fingers lie on each thing. All in the space of that thing.
    void Lay()
    {
        rod = angler.Rod;

        bool fly = angler.Way == Tackle.Fly;
        onRod.Set(fly ? Grips.Fly : Grips.Spin);
        // Round the grip, the foot of the reel still between the same fingers: with the palm quite at the side the elbow had to lie right behind the rod, and the wrist was bent 34 degrees to the little finger.
        if (!fly) { var round = Quaternion.Euler(0, 0, -15); (onRod.Wrist, onRod.Rotation) = (round * onRod.Wrist, round * onRod.Rotation); }
        onButt.Set(Grips.Butt, -1);
        onButt.Wrist += new Vector3(0, 0, angler.Way == Tackle.Lure ? -0.08f : -0.12f);
        Round(onNet, Grips.Net, -1, Vector3.zero, Vector3.forward, new Vector3(-0.9f, -0.44f, 0));
        // The thumb behind the knob, towards the elbow, the fingers in front of it. The line lies so that the wrist is nearly straight with the elbow below the hand.
        var knob = fly ? Grips.FlyKnob : Grips.Crank;
        onCrank.Set(knob, -1);
        (onCrank.Rotation, onCrank.Wrist) = HandHold.Pinched(-1, new Vector3(1, fly ? -0.15f : 0, fly ? 0.26f : 0), new Vector3(0, 0.5f, -0.87f), knob); // on the fly reel tilted 17 degrees: the forefinger's arch ran into the little finger of the other hand
        if (fly) onCrank.Bend[1, 0] += 2;
        onCrank.Wrist += Vector3.left * (fly ? 0.004f : 0.007f); // on the outer half of the knob: the fingertips reach past the pads and came within 14 mm of the other hand at the top of the turn
        onLine.Set(Grips.Line, -1);
        (onLine.Rotation, onLine.Wrist) = HandHold.Pinched(-1, new Vector3(0.17f, 0.7f, 0.7f), new Vector3(-0.36f, 0.69f, -0.62f), Grips.Line); // as in the photograph it was taken from, turned with the forearm: thumb up, the line up to the rod
        gripped = angler.Way;
        if (now.Wrist != default) return;
        now.Set(onCrank);
        crossed = 1;
        (from.Wrist, from.Rotation) = (now.Wrist, now.Rotation);
    }

    /// A whole hand round a bar at `point`: `index` is its direction on the index finger's side, `back` where the back of the hand looks.
    public static void Fist(HandPose pose, int side, Vector3 point, Vector3 index, Vector3 back, float radius, float half = 1)
    {
        Grips.Fist(pose, side, radius);
        // A short bar lies under the index and middle fingers.
        Round(pose, pose, 1, point - index.normalized * (half < 0.1f ? 0.016f : 0), index, back);
    }

    static void Round(HandPose pose, HandPose grip, int side, Vector3 point, Vector3 index, Vector3 back)
    {
        var on = Quaternion.LookRotation(index, back);
        pose.Set(grip, side);
        (pose.Wrist, pose.Rotation) = (point + on * pose.Wrist, on * pose.Rotation);
    }
}
