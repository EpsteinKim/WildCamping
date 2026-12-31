using UnityEngine;

/// A ring of waxed thread wound on the blank (Gear.Thing.Rings): the left hand turns the blank between its fingertips, a turn at a stroke, the right keeps the thread taut and leads it turn beside turn; the end is tucked under, the knife cuts it from the spool, then a fingertip smooths resin over it.
/// From films of a guide wrapped by hand (Tools/handoff/making-hands.md 9).
public class Winding : Handwork
{
    const float Pitch = 0.00167f, Thin = 0.0005f, Begun = 1.3f; // m from turn to turn, a little coarser than real; the taut thread's radius; turns that hold its end are there already
    const float Starts = 0.6f, Winds = 0.6f, Turning = 0.66f; // s; share of the work with the thread; of a turn in which the blank moves, then the fingers go back
    const float Tucks = 0.4f, Goes = 0.3f, Cuts = 0.75f, Comes_ = 1f; // s: the end tucked in; the hand down, and after the knife again; the knife there and through; back with the resin
    const float Left = -0.072f, Far = 0.07f, Roll = 9, Slides = 4, Hangs = 0.033f; // m along the blank to the left fingertips; m of taut thread; degrees the left hand rolls to either side, and its thumb and fingers against each other; m from the fingers to the spool
    const int Steps = 18, Sides = 6; // of the wound thread, a turn and round it

    static readonly Vector3 Before = new(-0.02f, 0.03f, 0.3f); // the ring from the eye: the hands above the words, the left one whole in the picture
    static readonly Vector3 Blank = new Vector3(0.93f, 0.3f, 0.2f).normalized, Pull = Vector3.ProjectOnPlane(new Vector3(0.15f, -0.83f, 0.54f), Blank).normalized; // in the view's own axes, where both wrists hardly bend (Tools/hands/twig_hold.py): the blank; the thread from it to the right hand
    static readonly Quaternion Across = Quaternion.LookRotation(Blank, new Vector3(0, 0.35f, -0.94f)), Back = Quaternion.Inverse(Across);
    static readonly Vector3 Home = Back * new Vector3(0.14f, -0.3f, -0.1f); // below the view, from the ring

    readonly Transform frame, blank, left, right, thread, tail, spool, knife, rub, dab;
    readonly Grip grip;
    readonly HandHold onBlank, onThread, onKnife, onRing;
    readonly Mesh wound;
    readonly Vector3[] filled;
    bool coated;
    readonly Material skin;
    readonly Color dry;
    float swing, speed, falls, spun; // of the spool: rad, rad/s; m it has fallen; degrees it has turned
    readonly float half, turns, away, sense; // the ring's half width, m; its turns; m from the axis to the taut thread; the way the blank turns
    readonly int faces;
    readonly Transform[] stuff; // the spool and its thread
    readonly Vector3 leaves; // where on the blank the thread leaves it, a direction

    public Winding(Making making, Camper camper) : base(making, camper)
    {
        frame = Child("Blank across the hands", root);
        frame.SetPositionAndRotation(View(-0.1f, -0.55f, 0.3f), Quaternion.Euler(0, eye.eulerAngles.y, 0) * Across);
        blank = Object.Instantiate(angler.RingLook.GetChild(0), frame);
        // The ring to be made is the first of those on it: only its place, its size and its skin are taken, the thread is laid here.
        Transform ring = null;
        foreach (Transform part in blank)
        {
            if (part.name == "Blank") part.localScale = new Vector3(1, 1, 1.5f); // so that its end comes out behind the fingers
            else if (!ring) ring = part;
        }
        var size = ring.GetComponent<MeshFilter>().sharedMesh.bounds;
        half = size.extents.z;
        skin = new Material(ring.GetComponent<Renderer>().sharedMaterial);
        dry = skin.GetColor("_BaseColor");
        ring.gameObject.SetActive(false);
        var pivot = Child("Turning", frame);
        blank.SetParent(pivot, false);
        blank.SetLocalPositionAndRotation(new Vector3(0, 0, -size.center.z), Quaternion.identity);
        blank = pivot;
        const float bare = 0.0046f; // Mended.RingLook
        float high = size.extents.x - bare;
        turns = 2 * half / Pitch;

        Vector3 pull = Back * Pull;
        leaves = Vector3.Cross(Vector3.forward, pull);
        if ((Across * leaves).z > 0) leaves = -leaves; // on the side of the eye
        sense = Mathf.Sign(Vector3.Dot(Vector3.Cross(Vector3.forward, leaves), -pull));
        away = bare + Thin;
        int rings = Mathf.CeilToInt(turns * Steps);
        var path = new Vector3[rings + 1];
        float thick = Pitch / 2;
        for (int i = 0; i <= rings; i++)
        {
            float k = i / (float)rings;
            path[i] = Quaternion.AngleAxis(-sense * 360 * turns * k, Vector3.forward) * leaves * (bare + thick) + Vector3.forward * Mathf.Lerp(-half + thick, half - thick, k);
        }
        wound = Tube.Along(path, _ => thick, Sides);
        // Pulled tight it lies flat: no higher than the ring that will be on the rods.
        var at = wound.vertices;
        for (int i = 0; i < at.Length; i++)
        {
            var flat = new Vector2(at[i].x, at[i].y);
            flat *= (bare + (flat.magnitude - bare) * high / Pitch) / flat.magnitude;
            at[i] = new Vector3(flat.x, flat.y, at[i].z);
        }
        wound.vertices = at;
        wound.RecalculateNormals();
        wound.RecalculateBounds();
        // Resin fills the grooves: its light runs along the ring, where every turn of dry thread had its own.
        filled = wound.normals;
        for (int i = 0; i < at.Length; i++) filled[i] = Vector3.Slerp(filled[i], new Vector3(at[i].x, at[i].y, 0).normalized, 0.4f);
        faces = rings * Sides * 6;
        Part("Wound thread", wound, skin).SetParent(blank, false);

        var line = Tube.Along(new[] { Vector3.zero, Vector3.forward }, _ => Thin, 5);
        thread = Part("Taut thread", line, skin);
        tail = Angler.Small("Thread to the spool", line, skin, frame).transform;
        (left, right, rub) = (Child("Left fingertips", frame), Child("Thread in the fingers", frame), Child("Fingertip on the ring", frame));
        // A turned spool, its axis along z: two rims and what is left of the thread between them.
        spool = Part("Spool", Tube.Along(Along(-0.0105f, -0.0098f, -0.0078f, -0.007f, 0.007f, 0.0078f, 0.0098f, 0.0105f), Profile(0.0072f, 0.0085f, 0.0085f, 0.0045f, 0.0045f, 0.0085f, 0.0085f, 0.0072f), 16), Skin(new Color(0.46f, 0.31f, 0.17f), 0.25f));
        Part("Thread on the spool", Tube.Along(Along(-0.0074f, -0.006f, 0.006f, 0.0074f), Profile(0.0056f, 0.0068f, 0.0068f, 0.0056f), 14), skin).SetParent(spool, false);
        knife = Child("Knife", frame);
        angler.CarvedPart("knife", knife, angler.carvedSkin);
        // A drop hanging along -y from the fingertip.
        dab = Part("Resin", Tube.Along(new[] { Vector3.zero, Vector3.down * 0.0012f, Vector3.down * 0.0026f, Vector3.down * 0.004f, Vector3.down * 0.005f, Vector3.down * 0.0056f }, Profile(0.0011f, 0.0015f, 0.0023f, 0.0026f, 0.0019f, 0.0003f), 10), Skin(new Color(0.62f, 0.27f, 0.03f), 0.9f));
        dab.SetParent(rub, false);
        foreach (var part in new[] { thread, spool }) part.SetParent(frame, false);
        stuff = new[] { spool, tail };
        Bounce.On(frame); // in the light of the hands, the knife and the spool too: at dusk the birch handle stood white beside them
        left.localPosition = new Vector3(0, 0, Left - size.center.z);
        grip = new Grip(frame, eye, 0.7f);
        HandHold Rolled(float by) => HandHold.Pinch(left, Vector3.zero, Vector3.forward, Back * new Vector3(0.35f, -0.88f, -0.33f), Slid(by)); // wrist bent 22 degrees
        onBlank = Rolled(sense * Slides);
        onBlank.Regrip = (Rolled(-sense * Slides), 0); // the left hand is the right one's mirror
        onThread = HandHold.Pinch(right, Vector3.zero, -pull, Back * new Vector3(0.57f, -0.38f, -0.73f), Grips.Line); // 23; the thread runs through between thumb and forefinger. With Grips.Take the back of the hand hid the fingers and the thread in them
        onKnife = HandHold.Pinch(knife, Handle, Vector3.forward, Quaternion.Inverse(Blade) * new Vector3(-0.09f, -0.76f, -0.64f), Grips.Pencil); // as in Engraving
        onRing = HandHold.Pinch(rub, Vector3.zero, Vector3.back, Back * new Vector3(0.36f, -0.75f, -0.55f), Grips.Twirl); // 31; the forefinger lies 24 mm to the left of its middle
        (onBlank.Elbow, onThread.Elbow, onKnife.Elbow, onRing.Elbow) = (Turned(-0.6f, -0.7f, -0.4f), Turned(0.55f, -0.65f, -0.55f), Turned(0.55f, -0.6f, -0.6f), Turned(0.55f, -0.65f, -0.55f));
    }

    static readonly Quaternion Blade = Quaternion.LookRotation(new Vector3(-0.55f, -0.5f, 0.67f), new Vector3(-0.75f, 0.2f, -0.45f)); // in the view's axes: down to the left, its edge to the right
    static readonly Vector3 Point = new(0, 0.005f, 0.132f), Handle = new(0, 0, 0.045f); // on the knife (make_carved.py)
    const float Tip = 0.024f; // m from the middle of Grips.Twirl to the pad of the forefinger

    static Vector3[] Along(params float[] z) => System.Array.ConvertAll(z, k => new Vector3(0, 0, k));
    static System.Func<float, float> Profile(params float[] radii) => k => radii[Mathf.RoundToInt(k * (radii.Length - 1))];

    /// Grips.Twirl with the thumb slid round the bar one way and the two fingers the other way, by so many degrees at the knuckle: a few millimetres at the tips.
    static HandPose Slid(float by)
    {
        var pose = new HandPose();
        pose.Set(Grips.Twirl);
        var inside = Quaternion.Inverse(pose.Rotation);
        Vector3 thumb = new(-pose.Thumb.x, pose.Thumb.y, pose.Thumb.z), out_ = inside * Vector3.up, round = inside * Vector3.left; // Thumb counts x away from the fingers
        thumb = Quaternion.AngleAxis(by * Mathf.Sign(Vector3.Dot(Vector3.Cross(out_, thumb), round)), out_) * thumb;
        pose.Thumb = new Vector3(-thumb.x, thumb.y, thumb.z);
        for (int f = 1; f < 3; f++) pose.Splay[f] -= by * Mathf.Sign(round.x);
        return pose;
    }

    static Transform Child(string name, Transform on) { var t = new GameObject(name).transform; t.SetParent(on, false); return t; }
    Vector3 Turned(float x, float y, float z) => Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(x, y, z);

    public override void Show(float dt, float t, float length)
    {
        grip.Hold(dt, Before, Across);
        // A turn at a stroke: thumb and fingers roll it on, then go back over it with a looser hold.
        float winds = Winds * length, strokes = Mathf.Clamp01((t - Starts) / (winds - Starts)) * Mathf.Ceil(turns - Begun);
        float n = Mathf.Floor(strokes), f = strokes - n, on = Ease(0, Turning, f);
        float laid = Mathf.Min(turns, Begun + (n + on) * (turns - Begun) / Mathf.Ceil(turns - Begun));
        float gone = winds + Tucks + Goes, cut = gone + Cuts, comes = cut + Goes; // the hand has let go; the knife is through; the resin comes
        bool cutting = t > gone && t <= comes, smooths = t > comes;
        float s = t - comes, rubbed = Mathf.Clamp01((s - Comes_) / (length - 0.35f - comes - Comes_));
        float slow = Mathf.Max(0, s - Comes_) * 75; // degrees: turned on under the resin
        blank.localRotation = Quaternion.AngleAxis(sense * (360 * laid + slow), Vector3.forward);
        float back = f < Turning ? on : 1 - Ease(Turning, 1, f);
        if (t > winds) back = smooths ? 0.5f - 0.5f * Mathf.Cos(slow * Mathf.Deg2Rad * 2.4f) : 0;
        left.localRotation = Quaternion.AngleAxis(sense * Roll * (2 * back - 1), Vector3.forward);
        onBlank.Regrip.t = back;
        onBlank.Closed = f > Turning && t < winds ? 1 - 0.1f * Mathf.Sin(Mathf.PI * (f - Turning) / (1 - Turning)) : 1;

        var part = wound.GetSubMesh(0);
        part.indexCount = Mathf.Min(faces, Mathf.RoundToInt(laid / turns * faces / 3) * 3);
        if (t > winds) part.indexCount = faces;
        wound.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);

        // The thread follows the turns; the hand gives a little to each pull. At the end it goes in to the blank, tucks the thread under and lets go of it.
        float tuck = Ease(winds, winds + Tucks, t), goes = Ease(winds + Tucks, gone, t);
        Vector3 pull = Back * Pull, from = leaves * away + Vector3.forward * Mathf.Lerp(-half + Pitch / 2, half - Pitch / 2, laid / turns);
        float far = Mathf.Lerp(Far - 0.004f * Mathf.Sin(Mathf.PI * on) + 0.002f * Mathf.Sin(t * 1.9f), 0.012f, tuck);
        Vector3 pinched = from + pull * far, down = Back * Vector3.down;
        right.localPosition = Vector3.Lerp(pinched, Home, goes);

        // The spool hangs from the fingers, then from the ring itself, until the knife is through.
        float tick = Mathf.Min(dt, 0.02f);
        speed += (-160 * (swing - 0.1f * Mathf.Sin(Mathf.PI * f) * (1 - tuck)) - 1.6f * speed + (t > winds + Tucks && t < winds + Tucks + 0.06f ? 25 : 0)) * tick;
        swing += speed * tick;
        spun += (f < Turning && t < winds ? 340 * dt : 0) + (t > cut ? 500 * dt : 0);
        if (t > cut) falls = 4.9f * (t - cut) * (t - cut);
        bool hangs = falls < 0.4f;
        foreach (var hung in stuff) if (hung.gameObject.activeSelf != hangs) hung.gameObject.SetActive(hangs);
        Vector3 at = Vector3.Lerp(pinched, from + down * 0.01f, Ease(winds + Tucks, winds + Tucks + 0.2f, t)), way = Back * new Vector3(Mathf.Sin(swing), -Mathf.Cos(swing), 0);
        Stretch(thread, from, at);
        if (thread.gameObject.activeSelf != rubbed < 0.3f) thread.gameObject.SetActive(rubbed < 0.3f); // its stub goes under the resin
        Vector3 begins = at + down * falls;
        Stretch(tail, begins, begins + way * Hangs);
        spool.SetLocalPositionAndRotation(begins + way * (Hangs + 0.0068f), Quaternion.LookRotation(Back * new Vector3(0.75f, 0.1f, -0.65f), -way) * Quaternion.Euler(0, 0, spun));

        // The knife comes from the right, passes under the blank through the thread and goes on.
        if (knife.gameObject.activeSelf != cutting) knife.gameObject.SetActive(cutting);
        if (cutting)
        {
            var turn = Back * Blade;
            float there = Ease(gone, gone + 0.42f, t) * (1 - Ease(cut + 0.05f, comes, t)), through = Ease(gone + 0.45f, cut + 0.12f, t);
            var point = from + down * 0.011f + Back * new Vector3(Mathf.Lerp(-0.012f, 0.012f, through), 0, 0) + turn * Vector3.forward * 0.009f; // the edge meets it a little behind the point
            knife.SetLocalPositionAndRotation(Vector3.Lerp(Home, point, there) - turn * Point, turn);
        }

        // The drop is seen on the fingertip on its way, is set down from above, and then goes to and fro over the ring while it spreads.
        float near = Ease(0, 0.55f, s) * (1 - Ease(length - 0.3f, length, t)), sets = Ease(0.7f, Comes_, s), wet = Ease(0, 0.25f, rubbed);
        rub.SetLocalPositionAndRotation(Vector3.Lerp(Home, Vector3.forward * (Tip + 0.005f * Mathf.Sin(rubbed * 5 * Mathf.PI)) + Back * new Vector3(0.012f, 0.024f, -0.004f) * (1 - sets), near), Quaternion.AngleAxis(14 * Mathf.Sin(rubbed * 4 * Mathf.PI), Vector3.forward));
        if (dab.gameObject.activeSelf != (smooths && wet < 1)) dab.gameObject.SetActive(smooths && wet < 1);
        dab.localPosition = Quaternion.LookRotation(Vector3.back, Back * new Vector3(0.36f, -0.75f, -0.55f)) * new Vector3(Mathf.Cos(PadAt) * 0.0046f, Mathf.Sin(PadAt) * 0.0046f, Tip);
        dab.rotation = Quaternion.Euler(0, 0, 60 * swing);
        dab.localScale = Vector3.Lerp(new Vector3(1, 1 + 0.15f * Mathf.Sin(s * 11), 1), new Vector3(1.7f, 0.3f, 1.7f), Mathf.Max(sets * sets, wet)) * (1.5f - 1.45f * wet); // larger than life, or it is not seen from the eye
        // Wet thread is much darker: on the pale dry colour no gleam is seen.
        if (!coated && rubbed > 0.2f) { coated = true; wound.SetNormals(filled); }
        skin.SetFloat("_Smoothness", Mathf.Lerp(0.12f, 0.68f, rubbed));
        skin.SetColor("_BaseColor", Color.Lerp(dry, dry * 0.5f, rubbed));
        (camper.Held[0], camper.Held[1]) = (onBlank, smooths ? onRing : cutting ? onKnife : onThread);
    }

    const float PadAt = -72 * Mathf.Deg2Rad; // where round the bar the pad of the forefinger lies

    static void Stretch(Transform line, Vector3 from, Vector3 to)
    {
        line.SetLocalPositionAndRotation(from, Quaternion.LookRotation(to - from));
        line.localScale = new Vector3(1, 1, Vector3.Distance(from, to));
    }

    /// Held a little nearer and turned to the light, then put away.
    public override bool After(float dt, float t)
    {
        const float seen = 1.7f, end = 2.2f;
        grip.Hold(dt, Before + new Vector3(0.03f, 0.01f, -0.06f) * Ease(0, 0.6f, t) + new Vector3(-0.1f, -0.5f, 0) * Ease(seen, end, t), Quaternion.Euler(9 * Mathf.Sin(t * 2.6f), 0, 0) * Across); // tipped in the light
        left.localRotation = Quaternion.AngleAxis(sense * Roll * Mathf.Sin(t * 1.8f), Vector3.forward);
        onBlank.Regrip.t = 0.5f + 0.5f * Mathf.Sin(t * 1.8f);
        blank.localRotation *= Quaternion.AngleAxis(sense * 40 * dt, Vector3.forward);
        camper.Held[0] = onBlank;
        return t < end;
    }

    public override void Clear()
    {
        Pot.Discard(skin);
        base.Clear();
    }
}
