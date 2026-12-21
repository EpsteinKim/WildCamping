using UnityEngine;

/// The player's two arms. On the wall they follow Climber.Hands; with the rod out, the right hand holds it and the left one
/// turns the reel, helps with the cast, holds the line over a landed fish, or lies under one that is let go.
/// A big fish takes both: the right one leaves the rod to the crook of the arm and grips the stem of the tail.
/// In camp they hold what Camper.Held says. Otherwise they are out of sight.
[DefaultExecutionOrder(61)]
public class Hands : MonoBehaviour
{
    public Arm left, right;

    enum Job { Crank, Butt, Line, Water, Strip }
    const float Crossing = 0.32f; // seconds for the left hand to go from one thing to the next

    readonly HandPose onRod = new(), onCrank = new(), onButt = new(), onLine = new(), onTail = new(), now = new(), from = new(), holding = new();
    Arm[] arms;
    Angler angler;
    Climber climber;
    Camper camper;
    Transform eye, rod, knob;
    Job job;
    float crossed = 1, tailThick, raised, raisedSpeed;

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
        bool climbing = climber && climber.Climbing, fishing = !climbing && angler && angler.enabled && angler.Rod && !angler.Laid;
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
        raisedSpeed += ((1 - raised) * 90 - raisedSpeed * 17) * Mathf.Min(dt, 0.033f);
        raised += raisedSpeed * Mathf.Min(dt, 0.033f);

        var want = angler.Kneeling || angler.Big && angler.Lifted > 0.6f ? Job.Water : angler.Sim.Fish == FishState.Landed && angler.Lifted > 0.7f ? Job.Line : angler.Casting ? Job.Butt : angler.Way == Tackle.Fly ? Job.Strip : Job.Crank;
        if (want != job && crossed >= 1) { Copy(now, from); job = want; crossed = 0; }
        crossed = Mathf.Min(1, crossed + dt / Crossing);

        Place(onRod, rod, holding);
        // A heavier pull closes the fist.
        float squeeze = Mathf.Clamp01(angler.Sim.Tension / 12) * 3;
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) holding.Bend[f, j] = onRod.Bend[f, j] + (j == 2 ? squeeze : 0);
        if (angler.Carried > 0) Tail(holding, Mathf.SmoothStep(0, 1, angler.Carried));
        Reach(holding, 1);
        arms[1].Pose(holding);

        var target = job switch { Job.Crank => onCrank, Job.Butt => onButt, _ => onLine };
        var made = new HandPose();
        if (job == Job.Crank) { Place(target, rod, made); made.Wrist = knob.position + rod.rotation * target.Wrist; }
        else if (job == Job.Butt) Place(target, rod, made);
        else if (job == Job.Water) Under(made);
        else if (job == Job.Strip)
        {
            // The line runs through thumb and fingers towards the reel; they open on the way back up.
            made.Rotation = eye.rotation * target.Rotation;
            made.Thumb = target.Thumb;
            Copy(target.Bend, made.Bend);
            for (int f = 0; f < 5; f++) for (int j = 0; j < 2; j++) made.Bend[f, j] -= 16 * angler.LineOpen;
            made.Wrist = angler.LineHand + eye.rotation * target.Wrist;
        }
        else { Place(target, eye, made); made.Wrist = angler.Mouth + Vector3.up * 0.05f + eye.rotation * target.Wrist; }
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
        Reach(made, -1);
        arms[0].Pose(made);
    }

    /// From the rod, `t` of the way to a fist round the thin part before the tail fin, thumb and index finger towards the head.
    void Tail(HandPose to, float t)
    {
        if (tailThick != angler.StemThick)
        {
            tailThick = angler.StemThick;
            Hold(onTail, 1, Vector3.zero, Vector3.forward, new Vector3(-0.55f, 0.8f, 0), tailThick, 1, 0.1f, 0.002f, 0.088f, 0, 1);
        }
        var stem = angler.Stem;
        float open = Mathf.Sin(t * Mathf.PI) + angler.Opened;
        to.Wrist = Vector3.Lerp(to.Wrist, stem.position + stem.rotation * onTail.Wrist, t) + eye.rotation * new Vector3(0.05f, 0.03f, 0) * open;
        to.Rotation = Quaternion.Slerp(to.Rotation, stem.rotation * onTail.Rotation, t);
        to.Thumb = Vector3.Slerp(to.Thumb, onTail.Thumb, t);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) to.Bend[f, j] = Mathf.Lerp(to.Bend[f, j], onTail.Bend[f, j], t) - open * (j == 0 ? 12 : 22);
    }

    /// The open palm under the belly, fingers ahead and a little up the far side. Letting go, it draws back a little and flattens.
    void Under(HandPose to)
    {
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        float open = angler.Opened;
        to.Rotation = Quaternion.LookRotation(level * new Vector3(0.45f, 0.1f, 0.9f), level * new Vector3(-0.35f, -1, -0.25f));
        to.Wrist = angler.Cradle + level * new Vector3(0, 0, -0.04f * open) - to.Rotation * new Vector3(0, -0.012f - angler.Girth, 0.085f);
        to.Thumb = new Vector3(0.75f, -0.35f, 0.75f);
        float curl = Mathf.Lerp(1, 0.25f, open);
        for (int f = 0; f < 5; f++) (to.Bend[f, 0], to.Bend[f, 1], to.Bend[f, 2]) = f == 0 ? (4 * curl, 14 * curl, 10 * curl) : ((10 + 3 * f) * curl, 20 * curl, 12 * curl);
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
    void Reach(HandPose pose, int side)
    {
        var ahead = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var low = Vector3.down * ((1 - raised) * 0.45f);
        pose.Wrist += low;
        var shoulder = Shoulder(eye, side, angler && angler.Kneeling && Rower.Under ? 0.9f : 0.35f) + low;
        var arm = pose.Wrist - shoulder;
        const float most = Arms;
        if (arm.magnitude > most)
        {
            shoulder += arm.normalized * Mathf.Min(arm.magnitude - most, Lean);
            pose.Wrist = shoulder + Vector3.ClampMagnitude(pose.Wrist - shoulder, most); // out of reach: stretch towards it
        }
        pose.Shoulder = shoulder;
        pose.Elbow = HandShape.Middle(shoulder, pose.Wrist, HandShape.UpperArm, HandShape.Forearm, ahead * new Vector3(side * 1.3f, -1, -0.1f));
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
        foreach (var t in rod.GetComponentsInChildren<Transform>()) if (t.name == "knob") knob = t;

        // Right: the rod runs across the palm from the index finger to the heel of the hand, the thumb along the top.
        Hold(onRod, 1, new Vector3(0, 0, 0.152f), Vector3.forward, new Vector3(0.9f, 0.42f, 0), 0.0125f, 1, 0.75f, 0.002f, 0.084f, 0, 1);
        // Left, for a two-handed cast: the same on the cork behind.
        Hold(onButt, -1, new Vector3(0, 0, 0.05f), Vector3.forward, new Vector3(-0.8f, 0.6f, 0), 0.0135f, 1, 0.75f, 0.002f, 0.084f, 0, 1);
        // Left on the crank: over the knob from behind, held by thumb, index and middle finger.
        Hold(onCrank, -1, Vector3.zero, Vector3.right, new Vector3(0, 0.85f, -0.2f), 0.0092f, 0.013f, 0.1f, 0.015f, 0.105f, -0.13f, 1);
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
