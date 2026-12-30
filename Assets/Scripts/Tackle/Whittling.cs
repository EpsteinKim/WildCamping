using UnityEngine;
using static Carving;

/// Whittling a wooden lure by the camp fire (Pouch begins it with twigs and a feather or deer hair in it): the stick in the left hand, its end worked with the knife in the right, then the pebble,
/// the paint, the cut that takes it off the stick, hooks and tail. The wheel changes what is asked, E lets the hands do it (Carving.Work), Tab puts the wood back in the pouch.
/// Then it is on the line, or in the box when the line is out. The one on the line may later be given marks, with charcoal or with resin.
public class Whittling : Chore
{
    const float Stroke = 1.1f, Begun = 0.4f, Nose = 0.0385f, Tail = -0.037f; // seconds; how much is cut when the form is asked, so that one sees it; ends of the worked wood, m
    const int Rings = 23; // of the stick's bark that lie over the lure (Tools/make_carved.py)
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), Inside = Quaternion.Inverse(Upright);
    // In the eye's axes, as carvers film themselves: the wood stands up and away from the left hand, whose thumb lies on its near side; the blade comes across it from the right, its back
    // and the right thumb towards the eye, and is pushed away along the wood.
    static readonly Quaternion Away = Quaternion.LookRotation(new Vector3(0.3f, 0.72f, 0.62f), Vector3.up);
    static readonly Vector3 Blade = new Vector3(-0.85f, 0.45f, 0.1f).normalized;
    const float First = 0.7f, Reach = 0.092f, Bark = 0.0101f; // seconds of each of the two strokes that show the form; the hand's middle behind the cut; m
    const float Point = 0.014f; // how far the stub stands out of the fingertips, m
    const int Shows = 2, Cuts = 6; // strokes while the form is asked, and to its end

    Angler angler;
    Pouch pouch;
    Shavings shavings;
    readonly Blank[] blanks = new Blank[2]; // the two forms while they are cut
    float bitten; // how far along the wood this stroke has cut
    Transform wood, turned, fingers, knife, shoulder, pebble; // turned: what is rolled in the fist, all of the wood
    readonly Transform[] bodies = new Transform[2], fits = new Transform[2], tails = new Transform[2];
    GameObject stick;
    Mesh bark;
    int[] sides;
    readonly System.Collections.Generic.List<int> left = new();
    Material skin;
    Grip grip;
    HandHold onStick, onLure, onKnife, onStuff;
    Work work;
    Food[] uses;
    bool marking;
    Transform stub; // of charcoal, or a pointed splinter
    static Material splinter;
    int strokes, peeled;
    float roll, hold, rock; // hold: where along the wood the left hand is; rock: how far the push has moved the wood, 0 to 1
    (Cut, int) painted;
    Vector3 held; // the left wrist on the lure
    Vector3 lay; // the left wrist on the wood before it is moved along it
    /// For sound: a stroke, of the knife or of the fingers with the paint; and it is made (true) or put down.
    public event System.Action<bool> Stroked;
    public event System.Action<bool> Ended;

    public override bool Busy => work != null;
    public override string Down => work is { Made: false } ? "Tab으로" : null;
    public override bool Fine => work != null;
    /// Out of the pouch until it is made; a save writes them back into it.
    public Food[] Holds => work is { Made: false } ? uses : new Food[0];
    public Work Now => work;

    void Awake()
    {
        (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());
        if (!TryGetComponent(out shavings)) shavings = gameObject.AddComponent<Shavings>();
    }

    public override string Offer(CampSpot spot) => work?.Says ?? "";
    public override void Use(CampSpot spot) => work?.Next();

    public void Begin(Food with) => Begin(new Work(with == Food.Hair ? Cut.Hair : 0), Food.Twigs, with);
    public void Mark(Food with) => Begin(Work.On(All[angler.Carved]), with);

    void Begin(Work what, params Food[] of)
    {
        if (!pouch) Awake();
        (work, uses, marking, strokes, peeled, roll, painted) = (what, of, what.Step == Step.Mark, -1, -1, 0, default);
        Hint.Past(); // of what was made before
        wood = new GameObject("Stick in the fist").transform;
        wood.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        turned = new GameObject("Wood").transform;
        turned.SetParent(wood, false);
        skin = new Material(angler.carvedSkin);
        for (int i = 0; i < 2; i++)
        {
            (bodies[i], fits[i]) = (angler.CarvedPart(i == 0 ? "slim" : "stout", turned, skin), angler.CarvedPart(i == 0 ? "slim_fit" : "stout_fit", turned, skin));
            blanks[i] = marking ? null : new Blank(bodies[i], i == 1);
            tails[i] = !what.Cut.Has(Cut.Hair) ? angler.Tail(i == 1, turned, skin) : angler.HairTail(i == 1, turned);
        }
        var bare = angler.CarvedPart("stick", turned, skin);
        stick = bare.gameObject;
        var filter = bare.GetComponent<MeshFilter>();
        filter.sharedMesh = bark = Instantiate(filter.sharedMesh);
        sides = bark.triangles;
        shoulder = angler.CarvedPart("shoulder", turned, skin);
        grip = new Grip(wood, eye, 0.7f);
        // Without the stick the lure is between the fingertips.
        onStick = HandHold.Pinch(wood, new Vector3(0, 0, Tail - Reach), Vector3.forward, Quaternion.Inverse(Away) * new Vector3(0, 0.3f, -1), Grips.Wood);
        (hold, rock, lay) = (Nose - Reach, 0, onStick.Pose(-1).Wrist);
        onLure = HandHold.Pinch(wood, new Vector3(0, 0, -0.008f), Vector3.forward, Inside * HandHold.ThumbSide(-1));
        held = onLure.Pose(-1).Wrist;
        fingers = new GameObject("Stuff in the fingers").transform;
        onStuff = HandHold.Pinch(fingers, Vector3.zero, Inside * HandHold.Ahead(1), Inside * HandHold.ThumbSide(1));
        pebble = angler.CarvedPart("pebble", fingers, skin);
        if (marking)
        {
            bool scratch = Scratched(what.Cut);
            if (scratch && !splinter) splinter = angler.Stained(new Color(0.42f, 0.3f, 0.18f), 0.25f);
            var line = new Vector3[9];
            for (int i = 0; i < line.Length; i++) line[i] = new Vector3(0.0006f * Mathf.Sin(i * 1.9f), 0, 0.05f * i / 8 - Point);
            stub = Angler.Small("Stub", Tube.Along(line, k => (scratch ? 0.0018f : 0.0034f) * Mathf.Min(1, 0.3f + 4 * k), 7), scratch ? splinter : angler.Coal, fingers).transform;
        }
        knife = new GameObject("Knife").transform;
        angler.CarvedPart("knife", knife, skin);
        onKnife = HandHold.Pinch(knife, new Vector3(0, 0, -0.008f), Vector3.forward, Vector3.up, Grips.Knife);
        var right = onKnife.Pose(1);
        (right.Thumb, right.Bend[0, 1], right.Bend[0, 2]) = (new Vector3(0.469f, -0.255f, 0.846f), 4, 12); // stretched out along the back of the blade, its pad on it; with the bends alone it hung 6 mm over it and 7 to the side
        foreach (var thing in new[] { wood, fingers, knife }) Bounce.On(thing);
    }

    /// The bark still on is what lies behind here, m from the lure's middle; the bare neck begins where it ends.
    void Peel(float from)
    {
        shoulder.localPosition = new Vector3(0, 0, from);
        int gone = Mathf.CeilToInt((Nose - from) / (Nose - Tail) * (Rings - 1));
        if (gone == peeled) return;
        peeled = gone;
        left.Clear();
        var at = bark.vertices;
        for (int i = 0; i < sides.Length; i += 3) if (Mathf.Max(at[sides[i]].z, at[sides[i + 1]].z, at[sides[i + 2]].z) < from + 0.0005f) for (int k = 0; k < 3; k++) left.Add(sides[i + k]);
        bark.SetTriangles(left, 0);
    }

    public override void Tick(float dt, Press press)
    {
        if (work == null) return;
        if (press.pouch && !work.Made) { End(false); return; }
        if (Mathf.Abs(press.push) > 0.5f) work.Turn();
        bool made = work.Made;
        var was = work.Step;
        work.Tick(dt);
        if (work.Step != was) strokes = -1;
        if (work.Made && !made)
        {
            if (marking) angler.Mark(work.Cut); else angler.Keep(work.Cut);
            Hint.Say(marking ? "루어에 무늬를 넣었습니다" : Name(work.Cut) + "를 깎았다. " + (angler.Carved == All.Count - 1 ? "루어 낚싯대에 달았다. 물가에서 휠로 바꿔 답니다" : "물가에서 휠로 바꿔 답니다"));
        }
        if (work.Step == Step.Done) { End(true); return; }
        var step = work.Step;
        bool cutting = step is Step.Shape or Step.Carve, working = !work.Choosing && !work.Made;
        int form = work.Cut.Has(Cut.Stout) ? 1 : 0, n = (int)(work.T / Stroke);
        if (working && n != strokes)
        {
            strokes = n;
            Stroked?.Invoke(step == Step.Carve);
        }
        // Resin over the pebble as it is pressed in, the paint a third further at each stroke: the picture is laid anew only then.
        if (step >= Step.Load)
        {
            float done = step < Step.Paint || step == Step.Mark ? 0 : step is Step.Paint or Step.Draw ? Mathf.Min(1, (strokes + 1) / 3f) : 1;
            var now = (work.Cut, 1 + Mathf.RoundToInt(done * 3));
            if (now != painted && (step != Step.Load || work.T > 1.2f)) { painted = now; angler.Paint(skin, work.Cut, marking ? Of(angler.Carved, Angler.Catches).Count : 0, done); }
        }

        if (step == Step.Weight) for (int i = 0; i < 2; i++) { blanks[i]?.Scrape(1 - Mathf.Exp(-4 * dt)); blanks[i]?.Show(); }
        if (step > Step.Weight || step == Step.Weight && work.T > 1.2f) Smooth();

        float dressed = step == Step.Dress ? work.T : step >= Step.Seen ? 9 : 0;
        for (int i = 0; i < 2; i++)
        {
            bodies[i].gameObject.SetActive(i == form);
            fits[i].gameObject.SetActive(i == form && dressed > 1.2f);
            tails[i].gameObject.SetActive(i == form && dressed > 2.1f);
        }
        // Which stroke it is of all, and how far through it: two short ones when the form is asked, then the knife waits off the wood.
        bool stroking = step == Step.Carve || step == Step.Shape && work.T < Shows * First;
        int m = step == Step.Shape ? Mathf.Min(Shows, (int)(work.T / First)) : step == Step.Carve ? Shows + Mathf.Min(Cuts - 1, n) : Shows + Cuts;
        float f = !stroking ? 0 : step == Step.Shape ? work.T / First - m : work.T / Stroke - n;
        float cut = Mathf.Lerp(CutTo(m - 1), CutTo(m), stroking ? Ease(0.08f, 0.2f, f) : 0); // the bark goes where the blade bites
        Peel(cut);
        stick.SetActive(dressed < 0.8f);
        shoulder.gameObject.SetActive(dressed < 0.8f);

        // Turned on between two strokes, never by the same, so that it is cut all round; the belly to the eye for the pebble; at the end turned to be looked at.
        int faces = m + (f > 0.64f ? 1 : 0);
        float want = cutting ? 47 * faces + 16 * Mathf.Sin(faces * 2.4f) : step is Step.Weight or Step.Load ? -115 : step is Step.Paint or Step.Draw ? 40 * Mathf.Sin(n * 2.4f) : step is Step.Seen or Step.Mark ? 25 * Mathf.Sin(work.T * 2) : 0;
        float still = Mathf.DeltaAngle(roll, want);
        roll += still * (1 - Mathf.Exp(-9 * dt));
        turned.localRotation = Quaternion.Euler(0, 0, roll);
        // While the fingers turn it they are loose, and the hand goes after the cut.
        float loose = stroking && f < 0.62f ? 0 : Mathf.Clamp01(Mathf.Abs(still) / 30);
        if (!stroking || f > 0.62f) hold = Mathf.Lerp(hold, cut - Reach, 1 - Mathf.Exp(-9 * dt));
        var leftHand = onStick.Pose(-1);
        leftHand.Wrist = lay + Vector3.forward * (hold - (Tail - Reach));
        for (int i = 0; i < 5; i++) leftHand.Bend[i, 0] = Grips.Wood.Bend[i, 0] - (i == 0 ? 5 : 8) * loose;
        onStick.Elbow = eye.TransformDirection(new Vector3(-0.45f, -0.85f, -0.45f)); // from the lower corner: the sleeve lay level across the view
        onKnife.Elbow = eye.TransformDirection(new Vector3(0.55f, -0.75f, -0.4f));
        rock = Mathf.Lerp(rock, stroking && f > 0.08f && f < 0.6f ? 0.5f + Random01(m, 5) / 2 : 0, 1 - Mathf.Exp(-14 * dt));
        float up = Ease(0.5f, 1.1f, dressed);
        var there = new Vector3(0.005f, -0.02f, 0.49f) + Away * Vector3.forward * (0.0025f * rock - 0.5f * (hold + Reach));
        grip.Hold(dt, Vector3.Lerp(there, new Vector3(0.015f, -0.045f, step is Step.Seen or Step.Mark ? 0.3f : 0.36f), up), Quaternion.Slerp(Away * Quaternion.Euler(1.5f * rock, 0, 0), Upright, up));

        // What was drawn is looked at whole: the hand goes back to the tail, or the thumb lay over a third of it.
        if (marking) onLure.Pose(-1).Wrist = Vector3.Lerp(onLure.Pose(-1).Wrist, held - Vector3.forward * (step == Step.Seen ? 0.022f : 0), 1 - Mathf.Exp(-9 * dt));
        onLure.Regrip = default;
        onStick.Regrip = (onLure, Ease(0.5f, 0.95f, dressed)); // only when the knife has gone: the thumb lay over its edge
        camper.Held[0] = dressed < 0.95f ? onStick : onLure;

        knife.gameObject.SetActive(cutting || step == Step.Dress && dressed < 0.64f);
        fingers.gameObject.SetActive(!knife.gameObject.activeSelf && working);
        Vector3 along = wood.forward, blade = eye.TransformDirection(Blade), off = Vector3.Cross(blade, along).normalized;
        if (knife.gameObject.activeSelf)
        {
            // It bites slowly, gathers way and slips out at the end; then back over the wood to where the next one begins. The blade draws a little as it goes, each time at another slant.
            float push = stroking ? Mathf.Pow(Mathf.InverseLerp(0.08f, 0.6f, f), 1.9f) : 0, back = Ease(0.66f, 1, f), draw = push * (1 - back);
            float at = Mathf.Lerp(Bites(m) + (0.024f + 0.012f * Random01(m, 1)) * push + 0.007f * Ease(0.58f, 0.68f, f), Bites(m + 1), back), leave = 0;
            float clear = stroking ? (f < 0.6f ? (m == Shows ? 0.012f : 0.003f) * (1 - Ease(0, 0.08f, f)) : 0.003f * back + 0.013f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.6f, 1, f))) : 0.012f;
            if (step == Step.Dress) (at, leave) = (Tail - 0.004f, Mathf.Max(1 - Ease(0, 0.2f, dressed), Ease(0.38f, 0.62f, dressed)));
            if (step == Step.Dress) clear = 0.05f * leave;
            blade = Quaternion.AngleAxis(Mathf.Lerp(Slant(m), Slant(m + 1), back) + 7 * draw, off) * blade;
            var turn = Quaternion.LookRotation(blade, -(along * 0.93f - off * 0.37f));
            // The edge goes down through the bark into the wood, a millimetre or two under what stands before it, and comes up again where the shaving breaks off. Behind it the wood is flat.
            var way = turned.InverseTransformDirection(off);
            float deep = Bark;
            if (stroking)
            {
                float more = 0.0006f * (1 - m / (Shows + Cuts - 1f)) + 0.0016f * Mathf.Pow(Mathf.InverseLerp(0.8f, 1, push), 2);
                var block = blanks[form];
                deep = Mathf.Lerp(Bark, block.Reach(at, way) + more, Mathf.InverseLerp(Bites(m), Bites(m) + 0.006f, at));
                if (f < 0.08f) bitten = Bites(m);
                else if (f < 0.6f && at > bitten)
                {
                    // Both forms, for the other may still be asked for. And a rough one on the far side, all along, as if there had been more strokes than these few: a later one goes over it.
                    foreach (var b in blanks)
                    {
                        b.Lay(way, bitten - 0.0013f, at, b == block ? deep - block.Reach(at, way) : more);
                        if (bitten <= Bites(m)) b.Lay(Quaternion.Euler(0, 0, 188) * way, Bites(m), 1, 0.0013f);
                    }
                    block.Show();
                    bitten = at;
                }
                if (f > 0.62f) blanks[1 - form].Show();
            }
            var edge = wood.position + along * at + off * (deep + clear) + (eye.right * 0.12f - eye.up * 0.25f) * leave;
            if (stroking) shavings.Cut(edge, turn * Vector3.up, turn * Vector3.right * Mathf.Sign(Vector3.Dot(turn * Vector3.right, off)), f);
            knife.SetPositionAndRotation(edge - turn * new Vector3(0, -0.01f, 0.097f - 0.012f * draw), turn);
            camper.Held[1] = onKnife;
        }
        else if (working)
        {
            var pocket = eye.TransformPoint(0.15f, -0.3f, 0.33f);
            Vector3 By(float z) => wood.position + along * z + (off * 0.5f + eye.right).normalized * 0.011f;
            float s = work.T, rub = Mathf.Sin(s * 2 * Mathf.PI / Stroke * 2);
            fingers.SetPositionAndRotation(step == Step.Load ? Vector3.Lerp(pocket, By(0.004f), Ease(0, 1, s) * (1 - Ease(1.7f, 2.2f, s)))
                : step == Step.Draw ? By(Mathf.Lerp(-0.025f, 0.022f, Mathf.Clamp01(work.Share + 0.05f * rub))) + (off * 0.5f + eye.right).normalized * (Point - 0.005f)
                : step == Step.Paint ? By(Mathf.Lerp(-0.025f, 0.03f, Mathf.Clamp01(work.Share + 0.12f * rub)))
                : s < 1.5f ? Vector3.Lerp(pocket, By(-0.03f), Ease(0.75f, 1.2f, s)) : Vector3.Lerp(By(-0.03f), By(-0.045f), Ease(1.5f, 2.1f, s)), eye.rotation * Upright);
            if (stub) stub.rotation = Quaternion.LookRotation((off * 0.5f + eye.right).normalized);
            pebble.gameObject.SetActive(step == Step.Load && s < 1.2f);
            camper.Held[1] = onStuff;
        }
    }

    static float Random01(int stroke, int what) => Mathf.Repeat(Mathf.Sin(stroke * 12.99f + what * 78.23f) * 4375.85f, 1);
    /// Where the bark ends after a stroke, and where that stroke began.
    static float CutTo(int m) => Mathf.Lerp(Nose, Tail, m < Shows ? Begun * (m + 1) / Shows : Mathf.Lerp(Begun, 1, (m + 1f - Shows) / Cuts));
    static float Bites(int m) => CutTo(m) - 0.002f - 0.002f * Random01(m, 2);
    static float Slant(int m) => 14 * Random01(m, 3) - 9;

    void Smooth() { for (int i = 0; i < 2; i++) { blanks[i]?.Finish(); blanks[i] = null; } }

    void End(bool made)
    {
        Smooth();
        work = null;
        Ended?.Invoke(made);
        foreach (var thing in new[] { wood.gameObject, fingers.gameObject, knife.gameObject }) Pot.Discard(thing);
        Pot.Discard(bark);
        if (skin.GetTexture("_BaseColorMap") is var own && own != angler.carvedSkin.GetTexture("_BaseColorMap")) Pot.Discard(own);
        Pot.Discard(skin);
        if (!made) foreach (var f in uses) pouch.Put(f);
    }
}
