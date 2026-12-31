using UnityEngine;

/// Tying the spare lure on after the line has parted (Rods begins it): the left hand holds the lure up, the right one puts the end of the line through its ring,
/// winds it a few times round the line, back to the ring, and draws the knot down. A clinch knot, as anglers tie it.
public class Knotting : Chore
{
    const float Reached = 1.05f, Through = 1.35f, Wound = 3.4f, Back = 3.75f, Tight = 4.25f, Long = 4.75f; // seconds
    const int Turns = 4, Coil = 48, Up = 10; // turns round the line; points along them, and up the line
    const float Wide = 0.02f, Above = 0.012f; // how far from the line the fingers go round it, and from the turns, metres

    // In the view. The lure lies across the fingertips with its nose up and towards the eye, so that the hooks hang free beyond them.
    static readonly Vector3 Nose = new Vector3(0.35f, 0.75f, -0.55f).normalized, Rise = new Vector3(0.2f, 0.93f, 0.3f).normalized; // the lure's, and the line's way up to the rod
    static readonly Vector3 Side = Vector3.Cross(Rise, Vector3.forward).normalized, Off = Vector3.Cross(Side, Rise); // round the line, from its right

    Angler angler;
    Transform lure, fingers;
    LineRenderer line;
    Grip grip;
    HandHold onLure, onEnd;
    Quaternion lies;
    float t = -1;

    public override bool Busy => t >= 0;
    public override bool Fine => t >= 0 && t < Tight;
    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }

    public void Begin()
    {
        t = 0;
        angler = GetComponent<Angler>();
        lure = new GameObject("Spare lure in hand").transform;
        lure.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        angler.LureCopy(lure);
        Bounce.On(lure); // in the light of the hands
        // The spoon is held by its faces, the minnow by its flanks.
        var thumb = HandHold.ThumbSide(-1).normalized;
        lies = Quaternion.LookRotation(Nose, angler.Wooden ? Vector3.Cross(Nose, thumb) : -thumb);
        grip = new Grip(lure, eye, 0.8f);
        onLure = HandHold.Pinch(lure, new Vector3(0, 0, -0.008f), Quaternion.Inverse(lies) * HandHold.Ahead(-1), Quaternion.Inverse(lies) * thumb);
        fingers = new GameObject("End of the line in the fingers").transform;
        onEnd = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        line = new GameObject("Line in hand").AddComponent<LineRenderer>();
        line.sharedMaterial = angler.lineSkin;
        (line.positionCount, line.widthMultiplier) = (1 + Coil + Up, 0.0006f);
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        float gone = Ease(Tight, Long, t), drawn = Ease(Back, Tight, t), round = Mathf.InverseLerp(Through, Wound, t);
        // As the knot is drawn down the two hands pull apart a little.
        grip.Hold(dt, new Vector3(-0.02f, -0.055f - 0.008f * drawn - 0.4f * gone, 0.34f), lies);
        var view = eye.rotation;
        Vector3 ring = lure.TransformPoint(angler.LureRing), rod = eye.position + view * new Vector3(0.12f, 0.6f, 0.6f);
        Vector3 At(float along) { float u = along / 0.6f; return ring + view * Rise * along + (rod - ring - view * Rise * 0.6f) * (u * u); } // up the line from the ring
        Vector3 Out(float turn) => view * (Side * Mathf.Cos(turn) + Off * Mathf.Sin(turn));
        float high = Mathf.Lerp(0.028f, 0.007f, drawn), loose = Mathf.Lerp(0.0024f, 0.0008f, drawn), turned = Turns * 2 * Mathf.PI;

        Vector3 pocket = eye.TransformPoint(0.26f, -0.42f, 0.28f), first = At(Above) + Out(0) * Wide, last = At(Above + high * round) + Out(turned * round) * Wide, below = ring + Out(0) * 0.012f, pull = At(0.05f + 0.012f * drawn);
        fingers.SetPositionAndRotation(
            t < Reached ? Vector3.Lerp(pocket, ring, Ease(0.1f, Reached, t)) : t < Through ? Vector3.Lerp(ring, first, Ease(Reached, Through, t)) : t < Wound ? last
            : t < Back ? Vector3.Lerp(last, below, Ease(Wound, Back, t)) : Vector3.Lerp(below, pull, Ease(Back, Back + 0.2f, t)), view);

        // From the end in the fingers down the turns to the ring, and up the line.
        line.SetPosition(0, t < Back ? fingers.position : Vector3.Lerp(below, At(0.002f + high) + Out(turned) * 0.004f, drawn)); // a short end sticks out of the knot
        for (int i = 0; i < Coil; i++)
        {
            float u = (1 - i / (Coil - 1f)) * round;
            line.SetPosition(1 + i, t < Reached ? fingers.position : At(0.002f + high * u) + Out(turned * u) * (loose * Mathf.Min(1, u * 12)));
        }
        for (int i = 0; i < Up; i++) line.SetPosition(1 + Coil + i, Vector3.Lerp(t < Reached ? fingers.position : ring, At(0.6f * (i + 1) / Up), t < Reached ? (i + 1f) / Up : 1));

        onEnd.Closed = 1 - Mathf.InverseLerp(Tight, Tight + 0.2f, t);
        camper.Held[0] = onLure;
        if (t < Tight + 0.2f) camper.Held[1] = onEnd;
        if (t < Long) return;
        t = -1;
        foreach (var thing in new[] { lure.gameObject, fingers.gameObject, line.gameObject }) Pot.Discard(thing);
        angler.TieSpare();
    }
}
