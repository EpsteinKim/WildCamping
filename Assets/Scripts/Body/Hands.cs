using UnityEngine;

/// The player's two arms. On the wall they follow Climber.Hands; with the rod out, the right hand holds it and the left one
/// turns the reel, helps with the cast, holds the line over a landed fish, or lies under one that is let go.
/// A big fish takes both: the right one leaves the rod to the crook of the arm and grips the stem of the tail.
/// In camp they hold what Camper.Held says. Otherwise they are out of sight.
[DefaultExecutionOrder(61)]
public class Hands : MonoBehaviour
{
    public Arm left, right;

    enum Job { Crank, Butt, Water, Strip, Unhook, Free, Fit, Neck, Net, Tail }
    const float Crossing = 0.32f; // seconds for the left hand to go from one thing to the next

    readonly HandPose onRod = new(), onCrank = new(), onButt = new(), onLine = new(), onTail = new(), onTailLeft = new(), belly = new(), onNeck = new(), onNet = new(), now = new(), from = new(), holding = new();
    Arm[] arms;
    Angler angler;
    Climber climber;
    Camper camper;
    Transform eye, rod;
    Job job;
    float crossed = 1, tailThick, neckThick, turnedOver, bow, raised, raisedSpeed, finger;
    HandHold onHook, onEnd; // only for how the fingers bend, and in the view's axes
    Vector3 leftAt;     // where the right hand let go of the rod it laid down, in the view
    Quaternion leftTurn;

    void Start() => Setup();
    void LateUpdate() => Draw(Mathf.Min(Time.deltaTime, 0.1f));

    public void Setup()
    {
        arms = new[] { Instantiate(left), Instantiate(right) };
        foreach (var a in arms) { Bounce.On(a); a.gameObject.SetActive(false); }
        angler = GetComponent<Angler>();
        climber = GetComponent<Climber>();
        camper = GetComponent<Camper>();
        eye = GetComponentInChildren<Camera>().transform;
    }

    public void Draw(float dt)
    {
        bool climbing = climber && climber.Climbing, fishing = !climbing && angler && angler.enabled && angler.Rod
            && (!angler.Laid || raised > 0.03f && !(camper && (camper.Held[0] != null || camper.Held[1] != null))); // the rod laid down, they draw back out of sight
        if (!fishing) raised = raisedSpeed = 0;
        bool camping = !climbing && !fishing && camper;
        for (int i = 0; i < 2; i++) arms[i].gameObject.SetActive(climbing || fishing || camping && camper.Held[i] != null);
        if (camping)
            for (int i = 0; i < 2; i++)
                if (camper.Held[i] is { } held && held.on)
                {
                    raised = 1; // the thing itself comes up from below, and the hand with it
                    int side = i == 0 ? -1 : 1;
                    held.Place(side, holding);
                    // A hand that reaches for something comes from beside the hip.
                    if (held.Closed < 1) holding.Wrist = Vector3.Lerp(eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(side * 0.22f, -0.55f, 0.12f), holding.Wrist, Mathf.SmoothStep(0, 1, held.Closed / 0.55f));
                    Reach(holding, side);
                    arms[i].Pose(holding);
                }
        if (climbing) for (int i = 0; i < 2; i++) arms[i].Pose(climber.Hands[i]);
        if (fishing) Fish(dt);
    }

    void Fish(float dt)
    {
        if (!rod) Grips();
        // Up into view when the rod comes out.
        raisedSpeed += (((angler.Laid ? 0 : 1) - raised) * 90 - raisedSpeed * 17) * Mathf.Min(dt, 0.033f);
        raised += raisedSpeed * Mathf.Min(dt, 0.033f);

        var want = angler.Lowered > 0 ? Job.Free : angler.Fitting ? Job.Fit : angler.OnNet ? Job.Net : angler.Eel && (angler.Kneeling || angler.Keeping || angler.Sim.Fish == FishState.Landed && angler.Lifted > 0.6f) ? Job.Neck : angler.Changed ? Job.Tail : angler.InArms && angler.Unhooking > 0 ? Job.Unhook : angler.Kneeling || angler.Keeping || angler.Sim.Fish == FishState.Landed && angler.Lifted > 0.6f ? Job.Water : angler.Casting ? Job.Butt : angler.Way == Tackle.Fly && angler.Sim.Fish != FishState.Hooked ? Job.Strip : Job.Crank;
        if (want != job && crossed >= 1) { Copy(now, from); job = want; crossed = 0; }
        crossed = Mathf.Min(1, crossed + dt / Crossing);

        Place(onRod, rod, holding);
        // A heavier pull closes the fist.
        float squeeze = Mathf.Clamp01(angler.Sim.Tension / 12) * 3;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = onRod.Bend[f, j] + (j == 2 ? squeeze : 0);
        // The index finger reaches down for the line, holds it while the cast is loaded and straightens to let it go.
        finger = Mathf.MoveTowards(finger, angler.Way == Tackle.Fly || !angler.Casting ? 0 : angler.Loading ? 1 : -1, dt / 0.09f);
        for (int j = 0; j < 3; j++) holding.Bend[1, j] = Mathf.Lerp(holding.Bend[1, j], finger > 0 ? onLineFinger[j] : 6, Mathf.Abs(finger));
        turnedOver = angler.Carried <= 0 ? 0 : Mathf.MoveTowards(turnedOver, angler.Changed ? 1 : 0, dt / 0.5f);
        if (angler.Carried > 0)
        {
            float held = Mathf.SmoothStep(0, 1, angler.Carried);
            if (turnedOver < 1) Tail(holding, 1, held);
            if (turnedOver > 0)
            {
                Under(belly, 1);
                Unhook(belly, 1, angler.Unhooking);
                Mix(holding, belly, turnedOver < 1 ? Mathf.SmoothStep(0, 1, turnedOver) : held);
            }
        }
        else if (!angler.InArms && angler.Unhooking > 0) Unhook(holding, 1, angler.Unhooking);
        if (angler.Lowered > 0)
        {
            // Lets go as the butt touches the ground.
            float let = Mathf.InverseLerp(0.3f, 0.5f, angler.Lowered);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = Mathf.Lerp(holding.Bend[f, j], HandShape.Loose(f, j, 0.6f), let);
            if (angler.Laid) (holding.Wrist, holding.Rotation) = (eye.TransformPoint(leftAt), eye.rotation * leftTurn);
            else (leftAt, leftTurn) = (eye.InverseTransformPoint(holding.Wrist), Quaternion.Inverse(eye.rotation) * holding.Rotation);
        }
        Reach(holding, 1, angler.Laid);
        arms[1].Pose(holding);

        var target = job switch { Job.Crank => onCrank, Job.Butt => onButt, _ => onLine };
        var made = new HandPose();
        if (job == Job.Crank)
        {
            // The wrist gives a little as the knob goes round, up in front and down behind.
            var knob = angler.Knob;
            var round = rod.InverseTransformVector(knob.position - knob.parent.position) * (1 - angler.LetRun);
            var give = rod.rotation * Quaternion.Euler(-180 * round.y, 120 * round.z, 0);
            Place(target, rod, made);
            // Off the handle of a fly reel that runs backwards, the fingers open beside it.
            var on = Vector3.Lerp(knob.position, knob.parent.position - rod.right * 0.075f, angler.LetRun);
            (made.Wrist, made.Rotation) = (on + give * target.Wrist, give * target.Rotation);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 2; j++) made.Bend[f, j] -= 14 * angler.LetRun;
        }
        else if (job == Job.Butt) Place(target, rod, made);
        else if (job == Job.Water) Under(made, -1);
        else if (job == Job.Tail) Tail(made, -1, 1);
        else if (job == Job.Neck) Neck(made);
        else if (job == Job.Unhook) Unhook(made, -1, 1);
        else if (job == Job.Net)
        {
            var pole = angler.NetHold;
            (made.Wrist, made.Rotation, made.Thumb) = (pole.position + pole.rotation * onNet.Wrist, pole.rotation * onNet.Rotation, onNet.Thumb);
            Copy(onNet.Bend, made.Bend);
        }
        else if (job == Job.Fit)
        {
            // Lure, fly or float hangs from the fingertips.
            Place((onEnd ??= HandHold.Pinch(null, Vector3.zero, HandHold.Ahead(-1), HandHold.ThumbSide(-1))).Pose(-1), eye, made);
            made.Wrist += angler.FitAt - eye.position;
        }
        else if (job == Job.Free)
        {
            made.Wrist = eye.position + Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(-0.24f, -0.6f, 0.16f);
            made.Rotation = Quaternion.Euler(0, eye.eulerAngles.y, 0) * Quaternion.Euler(35, 8, 70);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) made.Bend[f, j] = HandShape.Loose(f, j, 0);
        }
        else if (job == Job.Strip)
        {
            // The line runs through thumb and fingers towards the reel; they open on the way back up.
            made.Rotation = eye.rotation * target.Rotation;
            made.Thumb = target.Thumb;
            Copy(target.Bend, made.Bend);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 2; j++) made.Bend[f, j] -= 16 * angler.LineOpen;
            made.Wrist = angler.LineHand + eye.rotation * target.Wrist;
        }
        // Blend in the view's own space: turning the head must not drag the hand behind.
        float t = Mathf.SmoothStep(0, 1, crossed), open = Mathf.Sin(t * Mathf.PI);
        now.Wrist = Vector3.Lerp(from.Wrist, eye.InverseTransformPoint(made.Wrist), t) + new Vector3(-0.03f, -0.04f, 0) * open;
        now.Rotation = Quaternion.Slerp(from.Rotation, Quaternion.Inverse(eye.rotation) * made.Rotation, t);
        now.Thumb = Vector3.Slerp(from.Thumb, made.Thumb, t);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) now.Bend[f, j] = Mathf.Lerp(from.Bend[f, j], made.Bend[f, j], t) - open * (j == 0 ? 12 : 22);
        made.Wrist = eye.TransformPoint(now.Wrist);
        made.Rotation = eye.rotation * now.Rotation;
        made.Thumb = now.Thumb;
        Copy(now.Bend, made.Bend);
        bow = Mathf.MoveTowards(bow, job == Job.Net ? angler.Stoop * 0.75f : 0, dt * 1.2f);
        Reach(made, -1, true, bow);
        arms[0].Pose(made);
    }

    /// From the rod, `t` of the way to a fist round the thin part before the tail fin, thumb and index finger towards the head.
    void Tail(HandPose to, int side, float t)
    {
        if (tailThick != angler.StemThick)
        {
            tailThick = angler.StemThick;
            Hold(onTail, 1, Vector3.zero, Vector3.forward, new Vector3(-0.55f, 0.8f, 0), tailThick, 1, 0.1f, 0.002f, 0.088f, 0, 1);
            Hold(onTailLeft, -1, Vector3.zero, Vector3.forward, new Vector3(0.55f, 0.8f, 0), tailThick, 1, 0.1f, 0.002f, 0.088f, 0, 1);
        }
        var stem = angler.Stem;
        float open = Mathf.Sin(t * Mathf.PI) + angler.Opened;
        var tail = side > 0 ? onTail : onTailLeft;
        to.Wrist = Vector3.Lerp(to.Wrist, stem.position + stem.rotation * tail.Wrist, t) + eye.rotation * new Vector3(0.05f * side, 0.03f, 0) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, stem.rotation * tail.Rotation, t);
        to.Thumb = Vector3.Slerp(to.Thumb, tail.Thumb, t);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], tail.Bend[f, j], t) - open * (j == 0 ? 12 : 22);
    }

    static void Mix(HandPose to, HandPose other, float t)
    {
        to.Wrist = Vector3.Lerp(to.Wrist, other.Wrist, t);
        to.Rotation = Quaternion.Slerp(to.Rotation, other.Rotation, t);
        to.Thumb = Vector3.Slerp(to.Thumb, other.Thumb, t);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], other.Bend[f, j], t);
    }

    static readonly float[] onLineFinger = { 42, 50, 25 };

    /// From where the hand is, `t` of the way to the hook in the corner of the mouth, between thumb and index finger. It turns the hook back, then draws it.
    void Unhook(HandPose to, int side, float t)
    {
        var pinch = (onHook ??= HandHold.Pinch(null, Vector3.zero, Vector3.back, Vector3.up)).Pose(side);
        var fish = angler.Caught;
        // The thumb on the side the arm comes from.
        var back = Shoulder(eye, side) - fish.position;
        var (easy, wrist) = HandHold.Pinched(side, -angler.Out, Vector3.ProjectOnPlane(back, angler.Out));
        float drawn = angler.Drawing, twist = Mathf.Sin(Mathf.PI * drawn);
        var turned = fish.rotation * Quaternion.Euler(-28 * twist, 0, 24 * side * twist) * Quaternion.Inverse(fish.rotation);
        var turn = turned * easy;
        var at = fish.position + angler.Out * (0.012f + 0.07f * drawn) + turned * wrist;
        float open = Mathf.Sin(t * Mathf.PI);
        to.Wrist = Vector3.Lerp(to.Wrist, at, t) + eye.rotation * new Vector3(0.04f * side, 0.05f, 0) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, turn, t);
        to.Thumb = Vector3.Slerp(to.Thumb, pinch.Thumb, t);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], pinch.Bend[f, j], t) - open * (j == 0 ? 12 : 22);
    }

    /// The fist round an eel behind its head, thumb and index finger towards it. It opens to let go.
    void Neck(HandPose to)
    {
        if (neckThick != angler.NeckThick)
        {
            neckThick = angler.NeckThick;
            Hold(onNeck, -1, Vector3.zero, Vector3.up, new Vector3(-0.75f, 0, 0.65f), neckThick, 1, 0.45f, 0.002f, 0.08f, 0, 1);
        }
        var neck = angler.Neck;
        var turn = Quaternion.FromToRotation(eye.up, neck.rotation * Vector3.forward) * eye.rotation;
        float open = angler.Opened;
        to.Rotation = turn * onNeck.Rotation;
        to.Wrist = neck.position + turn * onNeck.Wrist + to.Rotation * new Vector3(0, 0.03f, -0.03f) * open;
        to.Thumb = onNeck.Thumb;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(onNeck.Bend[f, j], HandShape.Loose(f, j, 1), open);
    }

    /// Under the belly, the fingers up one flank and the thumb up the other. Letting go, they open and the hand draws back a little.
    void Under(HandPose to, int side)
    {
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var head = Vector3.ProjectOnPlane(angler.Heading, Vector3.up).normalized;
        float open = angler.Opened, thick = angler.Girth * 0.62f;
        // The fingers go on as the forearm comes, from the hip ahead: across the body, so that the tail stays clear of the sleeve.
        var fingers = level * new Vector3(-0.4f * side, 0, 0.92f);
        if (Vector3.Dot(Vector3.Cross(head, Vector3.down) * -side, fingers) < 0) head = -head;
        float along = Vector3.Dot(head, fingers), slant = Mathf.Clamp(along / Mathf.Sqrt(Mathf.Max(0.1f, 1 - along * along)), -0.9f, 0.9f);
        Hold(to, side, angler.Cradle + Vector3.down * (angler.Girth - thick), head, Vector3.down, thick, 1, slant, 0.004f, 0.08f, 0, 1);
        to.Wrist += level * new Vector3(0, -0.012f, -0.04f) * open;
        to.Thumb = Vector3.Lerp(new Vector3(0.8f, -0.75f, 0.6f), new Vector3(0.75f, -0.35f, 0.75f), open);
        (to.Bend[0, 0], to.Bend[0, 1], to.Bend[0, 2]) = (4, 16, 12);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] *= Mathf.Lerp(f == 0 ? 1 : 0.92f, 0.2f, open);
    }

    const float Arms = (HandShape.UpperArm + HandShape.Forearm) * 0.965f, Lean = 0.15f;
    /// As far from the shoulder as a fist can hold something: the wrist lies up to 9 cm behind it.
    public const float Grasp = Arms + Lean - 0.095f;

    /// Where a shoulder is while nothing pulls at the arm. `follow` is how much of the head's nodding it takes part in.
    public static Vector3 Shoulder(Transform eye, int side, float follow = 0.35f)
    {
        var off = new Vector3(side * 0.22f, -0.3f, -0.04f);
        return eye.position + Vector3.Lerp(Quaternion.Euler(0, eye.eulerAngles.y, 0) * off, eye.rotation * off, follow);
    }

    /// Shoulder and elbow. The shoulders stay with the body when the head looks down, and lean after a hand that goes too far.
    /// `bow`: how far the body bends down with it.
    void Reach(HandPose pose, int side, bool rising = true, float bow = 0)
    {
        var ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var low = rising ? Vector3.down * ((1 - raised) * 0.45f) : Vector3.zero; // a rod that comes out brings its hand along
        pose.Wrist += low;
        var shoulder = Shoulder(eye, side) + low + Vector3.down * bow;
        var arm = pose.Wrist - shoulder;
        const float most = Arms;
        if (arm.magnitude > most)
        {
            shoulder += arm.normalized * Mathf.Min(arm.magnitude - most, Lean);
            pose.Wrist = shoulder + Vector3.ClampMagnitude(pose.Wrist - shoulder, most); // out of reach: stretch towards it
        }
        pose.Shoulder = shoulder;
        // Out and down, and as far as it goes to where the forearm would run straight on from the hand: that takes most of the bend out of the wrist.
        var reach = pose.Wrist - shoulder;
        var loose = Vector3.ProjectOnPlane(ahead * new Vector3(side * 1.3f, -1, -0.1f), reach).normalized;
        pose.Elbow = HandShape.Middle(shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, loose + Vector3.ProjectOnPlane(pose.Rotation * Vector3.back, reach.normalized));
        if (angler.Kneeling) pose.Elbow = HandShape.Above(angler.SeenBed(pose.Elbow) + 0.09f, shoulder, pose.Wrist, pose.Elbow); // low over a bank of stones: not in them
    }

    static void Place(HandPose pose, Transform on, HandPose to)
    {
        to.Wrist = on.TransformPoint(pose.Wrist);
        to.Rotation = on.rotation * pose.Rotation;
        to.Thumb = pose.Thumb;
        Copy(pose.Bend, to.Bend);
    }

    static void Copy(HandPose a, HandPose b) { (b.Wrist, b.Rotation, b.Thumb) = (a.Wrist, a.Rotation, a.Thumb); Copy(a.Bend, b.Bend); }
    static void Copy(float[,] a, float[,] b) => System.Array.Copy(a, b, a.Length);

    /// Works out once how the fingers lie on each thing. All in the space of that thing.
    void Grips()
    {
        rod = angler.Rod;

        // Right: the rod runs across the palm from the index finger to the heel of the hand, the thumb along the top.
        Hold(onRod, 1, new Vector3(0, 0, 0.152f), Vector3.forward, new Vector3(0.985f, -0.17f, 0), 0.0125f, 1, 0.9f, 0.002f, 0.064f, 0, 1);
        // Left, for a two-handed cast: the same on the cork behind.
        Hold(onButt, -1, new Vector3(0, 0, 0.05f), Vector3.forward, new Vector3(-0.62f, -0.78f, 0), 0.0135f, 1, 0.75f, 0.002f, 0.084f, 0, 1);
        // Left round the pole of the landing net, the thumb along it, the palm partly under it.
        Hold(onNet, -1, Vector3.zero, Vector3.forward, new Vector3(-0.9f, -0.44f, 0), 0.0165f, 1, 0.8f, 0.002f, 0.07f, 0, 1);
        // Left on the crank: the knob between thumb, index and middle finger, a knob's width further open than for a hook.
        (onCrank.Rotation, onCrank.Wrist) = HandHold.Pinched(-1, new Vector3(0.93f, 0, -0.37f), new Vector3(0, 0.4f, -1));
        onCrank.Thumb = new Vector3(0.09f, -0.05f, 1);
        float[,] round = { { 8, 18, 24 }, { 38, 50, 12 }, { 46, 57, 18 }, { 62, 78, 40 }, { 72, 86, 45 } };
        Copy(round, onCrank.Bend);
        // Left round the line, thumb up, the fingers' side towards the player.
        Hold(onLine, -1, Vector3.zero, Vector3.up, new Vector3(-0.75f, 0, 0.65f), 0.003f, 1, 0.2f, 0.004f, 0.095f, -0.13f, 0.4f);
        Copy(onCrank, now);
        crossed = 1;
        (from.Wrist, from.Rotation) = (now.Wrist, now.Rotation);
    }

    /// A fist round a bar of the given radius and half length. `index` is the bar's direction on the index finger's side, `back` where the back of the
    /// hand looks, `slope` how far the bar runs down the palm, `depth` and `reach` where it lies below and beyond the wrist. The thumb is set by hand.
    public static void Hold(HandPose pose, int side, Vector3 point, Vector3 index, Vector3 back, float radius, float half, float slope, float depth, float reach, float thumb, float press)
    {
        var across = new Vector3(-side, 0.18f, slope).normalized; // the knuckles stand lower towards the little finger
        pose.Rotation = Quaternion.LookRotation(index, back) * Quaternion.Inverse(Quaternion.LookRotation(across, Vector3.up));
        // A short bar lies under the index and middle fingers.
        var inPalm = new Vector3(0, -depth - radius, reach) + across * (half < 0.1f ? 0.016f : 0);
        pose.Wrist = point - pose.Rotation * inPalm;
        for (int f = 1; f < 5; f++) HandShape.Wrap(pose, side, f, new HandShape.Bar { At = point, Along = index.normalized, Radius = radius, Half = half });
        pose.Thumb = new Vector3(thumb, 0, 1);
        (pose.Bend[0, 0], pose.Bend[0, 1], pose.Bend[0, 2]) = (5 * press, 25 * press, 15 * press);
    }
}
