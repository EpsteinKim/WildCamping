using UnityEngine;

/// A ring of waxed thread wound on the blank (Gear.Thing.Rings): the left hand turns the blank between its fingertips, a turn at a stroke, the right keeps the thread taut and leads it turn beside turn; the end is tucked in, then the right fingertips smooth resin over it.
/// From films of a guide wrapped by hand (Tools/handoff/making-hands.md 9).
public class Winding : Handwork
{
    const float Pitch = 0.00167f, Thin = 0.0005f, Begun = 1.3f; // m from turn to turn, a little coarser than real; the taut thread's radius; turns that hold its end are there already
    const float Starts = 0.6f, Winds = 0.68f, Turning = 0.66f, Tucks = 0.45f, Goes = 0.35f, Comes_ = 0.5f; // s; share of the work with the thread; of a turn in which the blank moves, then the fingers go back; s for the end tucked in, the hand down for the resin and back
    const float Left = -0.072f, Far = 0.07f, Roll = 20; // m along the blank to the left fingertips; m of taut thread; degrees the left hand rolls to either side
    const int Steps = 18, Sides = 6; // of the wound thread, a turn and round it

    static readonly Vector3 Before = new(-0.02f, 0.03f, 0.3f); // the ring from the eye: the hands above the words, the left one whole in the picture
    static readonly Vector3 Blank = new Vector3(0.93f, 0.3f, 0.2f).normalized, Pull = Vector3.ProjectOnPlane(new Vector3(0.15f, -0.83f, 0.54f), Blank).normalized; // in the view's own axes, where both wrists hardly bend (Tools/hands/twig_hold.py): the blank; the thread from it to the right hand
    static readonly Quaternion Across = Quaternion.LookRotation(Blank, new Vector3(0, 0.35f, -0.94f)), Back = Quaternion.Inverse(Across);
    static readonly Vector3 Home = Back * new Vector3(0.14f, -0.3f, -0.1f); // below the view, from the ring

    readonly Transform frame, blank, left, right, thread, rub, dab;
    readonly Grip grip;
    readonly HandHold onBlank, onThread, onRing;
    readonly Mesh wound;
    readonly Material skin;
    readonly float half, turns, away, sense; // the ring's half width, m; its turns; m from the axis to the taut thread; the way the blank turns
    readonly int faces;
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
        faces = rings * Sides * 6;
        Part("Wound thread", wound, skin).SetParent(blank, false);

        thread = Part("Taut thread", Tube.Along(new[] { Vector3.zero, Vector3.forward }, _ => Thin, 5), skin);
        thread.SetParent(frame, false);
        (left, right, rub) = (Child("Left fingertips", frame), Child("Thread in the fingers", frame), Child("Fingertips on the ring", frame));
        dab = Part("Resin", Tube.Along(new[] { Vector3.zero, Vector3.up * 0.0008f, Vector3.up * 0.0018f, Vector3.up * 0.0025f }, k => 0.0026f * Mathf.Sqrt(1 - k * k * 0.97f), 8), Skin(new Color(0.5f, 0.24f, 0.05f), 0.85f));
        dab.SetParent(rub, false);
        Bounce.On(frame); // in the light of the hands, as all that is made at the bench
        left.localPosition = new Vector3(0, 0, Left - size.center.z);
        Bounce.On(frame); // in the light of the hands
        grip = new Grip(frame, eye, 0.7f);
        onBlank = HandHold.Pinch(left, Vector3.zero, Vector3.forward, Back * new Vector3(0.35f, -0.88f, -0.33f), Grips.Twirl); // wrist bent 22 degrees, 9 to 37 as it rolls
        onThread = HandHold.Pinch(right, Vector3.zero, -pull, Back * new Vector3(0.57f, -0.38f, -0.73f), Grips.Line); // 23; the thread runs through between thumb and forefinger. With Grips.Take the back of the hand hid the fingers and the thread in them
        onRing = HandHold.Pinch(rub, Vector3.zero, Vector3.back, Back * new Vector3(0.36f, -0.75f, -0.55f), Grips.Twirl); // 31; its thumb lies 15 mm to the right of its middle
        (onBlank.Elbow, onThread.Elbow, onRing.Elbow) = (Turned(-0.6f, -0.7f, -0.4f), Turned(0.55f, -0.65f, -0.55f), Turned(0.55f, -0.65f, -0.55f));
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
        bool smooths = t > winds + Tucks + Goes;
        float s = t - winds - Tucks - Goes, there = Ease(0, Comes_, s) * (1 - Ease(length - 0.35f, length, t)), rubbed = Mathf.Clamp01((s - Comes_) / (length - 0.4f - winds - Tucks - Goes - Comes_));
        float slow = Mathf.Max(0, s - Comes_ * 0.6f) * 75; // degrees: turned on under the resin
        blank.localRotation = Quaternion.AngleAxis(sense * (360 * laid + slow), Vector3.forward);
        float back = f < Turning ? on : 1 - Ease(Turning, 1, f);
        if (t > winds) back = smooths ? 0.5f - 0.5f * Mathf.Cos(slow * Mathf.Deg2Rad * 2.4f) : 0;
        left.localRotation = Quaternion.AngleAxis(sense * Roll * (2 * back - 1), Vector3.forward);
        onBlank.Closed = f > Turning && t < winds ? 1 - 0.1f * Mathf.Sin(Mathf.PI * (f - Turning) / (1 - Turning)) : 1;

        var part = wound.GetSubMesh(0);
        part.indexCount = Mathf.Min(faces, Mathf.RoundToInt(laid / turns * faces / 3) * 3);
        if (t > winds) part.indexCount = faces;
        wound.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);

        // The thread follows the turns; the hand gives a little to each pull. At the end it goes in to the blank and tucks it under.
        float tuck = Ease(winds, winds + Tucks, t), goes = Ease(winds + Tucks, winds + Tucks + Goes, t);
        Vector3 pull = Back * Pull, from = leaves * away + Vector3.forward * Mathf.Lerp(-half + Pitch / 2, half - Pitch / 2, laid / turns);
        float far = Mathf.Lerp(Far - 0.004f * Mathf.Sin(Mathf.PI * on) + 0.002f * Mathf.Sin(t * 1.9f), 0.012f, tuck);
        right.localPosition = Vector3.Lerp(from + pull * far, Home, goes);
        bool taut = goes <= 0;
        if (thread.gameObject.activeSelf != taut) thread.gameObject.SetActive(taut);
        thread.SetLocalPositionAndRotation(from, Quaternion.LookRotation(pull));
        thread.localScale = new Vector3(1, 1, far + 0.003f);

        // To and fro over the ring and a little round it, while the resin spreads and begins to shine.
        rub.SetLocalPositionAndRotation(Vector3.Lerp(Home, new Vector3(0, 0, -0.012f + 0.007f * Mathf.Cos(rubbed * 5 * Mathf.PI)), there), Quaternion.AngleAxis(14 * Mathf.Sin(rubbed * 4 * Mathf.PI), Vector3.forward));
        if (dab.gameObject.activeSelf != smooths) dab.gameObject.SetActive(smooths);
        dab.localPosition = leaves * 0.0055f + Vector3.forward * 0.002f;
        dab.localRotation = Quaternion.FromToRotation(Vector3.up, leaves);
        dab.localScale = Vector3.one * Mathf.Max(0.01f, 1 - Mathf.Clamp01(rubbed * 2.5f));
        skin.SetFloat("_Smoothness", Mathf.Lerp(0.12f, 0.62f, rubbed));
        (camper.Held[0], camper.Held[1]) = (onBlank, smooths ? onRing : onThread);
    }

    /// Held a little nearer and turned to the light, then put away.
    public override bool After(float dt, float t)
    {
        const float seen = 1.7f, end = 2.2f;
        grip.Hold(dt, Before + new Vector3(0.03f, 0.01f, -0.06f) * Ease(0, 0.6f, t) + new Vector3(-0.1f, -0.5f, 0) * Ease(seen, end, t), Across);
        left.localRotation = Quaternion.AngleAxis(sense * Roll * Mathf.Sin(t * 1.8f), Vector3.forward);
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
