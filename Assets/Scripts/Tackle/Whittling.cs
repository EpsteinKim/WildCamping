using UnityEngine;
using static Carving;

/// Whittling a wooden lure by the camp fire (Pouch begins it with twigs and a feather or deer hair in it): the stick in the left fist, its end worked with the knife in the right, then the pebble,
/// the paint, the cut that takes it off the stick, hooks and tail. The wheel changes what is asked, E lets the hands do it (Carving.Work), Tab puts the wood back in the pouch.
/// Then it is on the line, or in the box when the line is out.
public class Whittling : Chore
{
    const float Stroke = 1.1f, Begun = 0.4f, Nose = 0.0385f, Tail = -0.037f; // seconds; how much is cut when the form is asked, so that one sees it; ends of the worked wood, m
    const int Rings = 23; // of the stick's bark that lie over the lure (Tools/make_carved.py)
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), Inside = Quaternion.Inverse(Upright);
    // In the eye's axes: the stick points away and a little to the right, the blade lies across it from the right and is pushed away along its upper side. Across the view, the fist with the knife hid the wood.
    static readonly Quaternion Away = Quaternion.LookRotation(new Vector3(0.62f, 0.3f, 0.72f), Vector3.up);
    static readonly Vector3 Blade = new Vector3(-0.75f, 0.6f, 0.3f).normalized;

    Angler angler;
    Pouch pouch;
    Shavings shavings;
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
    Food tail;
    int strokes, peeled;
    float roll;
    Cut painted;
    /// For sound: a stroke, of the knife or of the fingers with the paint; and it is made (true) or put down.
    public event System.Action<bool> Stroked;
    public event System.Action<bool> Ended;

    public override bool Busy => work != null;
    public override string Down => work is { Made: false } ? "Tab으로" : null;
    public override bool Fine => work != null;
    /// Out of the pouch until it is made; a save writes them back into it.
    public Food[] Holds => work is { Made: false } ? new[] { Food.Twigs, tail } : new Food[0];
    public Work Now => work;

    void Awake()
    {
        (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());
        if (!TryGetComponent(out shavings)) shavings = gameObject.AddComponent<Shavings>();
    }

    public override string Offer(CampSpot spot) => work?.Says ?? "";
    public override void Use(CampSpot spot) => work?.Next();

    public void Begin(Food with)
    {
        if (!pouch) Awake();
        (work, tail, strokes, peeled, roll, painted) = (new Work(with == Food.Hair ? Cut.Hair : 0), with, -1, -1, 0, 0);
        Hint.Past(); // of what was made before
        wood = new GameObject("Stick in the fist").transform;
        wood.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        turned = new GameObject("Wood").transform;
        turned.SetParent(wood, false);
        skin = new Material(angler.carvedSkin);
        for (int i = 0; i < 2; i++)
        {
            (bodies[i], fits[i]) = (angler.CarvedPart(i == 0 ? "slim" : "stout", turned, skin), angler.CarvedPart(i == 0 ? "slim_fit" : "stout_fit", turned, skin));
            tails[i] = with == Food.Feather ? angler.Tail(i == 1, turned, skin) : angler.HairTail(i == 1, turned);
        }
        var bare = angler.CarvedPart("stick", turned, skin);
        stick = bare.gameObject;
        var filter = bare.GetComponent<MeshFilter>();
        filter.sharedMesh = bark = Instantiate(filter.sharedMesh);
        sides = bark.triangles;
        shoulder = angler.CarvedPart("shoulder", turned, skin);
        grip = new Grip(wood, eye, 0.7f);
        // The fist from the left and above, thumb towards the worked end; without the stick the lure is between the fingertips.
        onStick = new HandHold(wood, new Vector3(0, 0, -0.095f), Vector3.forward, Quaternion.Inverse(Away) * new Vector3(-0.6f, 0.75f, -0.3f), 0.0105f) { Turns = 40 };
        onLure = HandHold.Pinch(wood, new Vector3(0, 0, -0.008f), Vector3.forward, Inside * HandHold.ThumbSide(-1));
        fingers = new GameObject("Stuff in the fingers").transform;
        onStuff = HandHold.Pinch(fingers, Vector3.zero, Inside * HandHold.Ahead(1), Inside * HandHold.ThumbSide(1));
        pebble = angler.CarvedPart("pebble", fingers, skin);
        knife = new GameObject("Knife").transform;
        angler.CarvedPart("knife", knife, skin);
        onKnife = new HandHold(knife, Vector3.zero, Vector3.forward, new Vector3(0.9f, 0.45f, 0), 0.0125f) { Turns = 40 };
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
            angler.Keep(work.Cut);
            Hint.Say(Name(work.Cut) + "를 깎았다. " + (angler.Carved == All.Count - 1 ? "루어 낚싯대에 달았다. 물가에서 휠로 바꿔 답니다" : "물가에서 휠로 바꿔 답니다"));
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
            float done = step < Step.Paint ? 0 : step == Step.Paint ? Mathf.Min(1, (strokes + 1) / 3f) : 1;
            var now = (work.Cut & (Cut.Weighted | Cut.Dark)) | (Cut)(32 * (1 + Mathf.RoundToInt(done * 3)));
            if (now != painted && (step != Step.Load || work.T > 1.2f)) { painted = now; angler.Paint(skin, work.Cut, 0, done); }
        }

        float dressed = step == Step.Dress ? work.T : step >= Step.Seen ? 9 : 0;
        for (int i = 0; i < 2; i++)
        {
            bodies[i].gameObject.SetActive(i == form);
            fits[i].gameObject.SetActive(i == form && dressed > 1.2f);
            tails[i].gameObject.SetActive(i == form && dressed > 2.1f);
        }
        float share = step == Step.Shape ? Begun * Ease(0.5f, 1.4f, work.T) : step == Step.Carve ? Mathf.Lerp(Begun, 1, work.Share) : 1, cut = Mathf.Lerp(Nose, Tail, share);
        Peel(cut);
        stick.SetActive(dressed < 0.45f);
        shoulder.gameObject.SetActive(dressed < 0.45f);

        // Rolled a little after each stroke so that it is cut all round; the belly to the eye for the pebble; at the end turned to be looked at.
        float want = step == Step.Carve ? 50 * Mathf.Sin(n * 2.4f) : step is Step.Weight or Step.Load ? -115 : step == Step.Paint ? 40 * Mathf.Sin(n * 2.4f) : step == Step.Seen ? 25 * Mathf.Sin(work.T * 2) : 0;
        roll = Mathf.Lerp(roll, want, 1 - Mathf.Exp(-7 * dt));
        turned.localRotation = Quaternion.Euler(0, 0, roll);
        float up = Ease(0.15f, 0.8f, dressed);
        grip.Hold(dt, Vector3.Lerp(new Vector3(0.01f, -0.065f, 0.46f), new Vector3(0.015f, -0.045f, step == Step.Seen ? 0.3f : 0.36f), up), Quaternion.Slerp(Away, Upright, up));

        onLure.Regrip = default;
        onStick.Regrip = (onLure, Ease(0.15f, 0.6f, dressed));
        camper.Held[0] = dressed < 0.6f ? onStick : onLure;

        // The knife pushed along the wood to its end, its edge laid a little into it, then back clear of it.
        knife.gameObject.SetActive(cutting || step == Step.Dress && dressed < 0.75f);
        fingers.gameObject.SetActive(!knife.gameObject.activeSelf && working);
        Vector3 along = wood.forward, blade = eye.TransformDirection(Blade), off = Vector3.Cross(blade, along).normalized;
        if (Vector3.Dot(off, eye.up) < 0) off = -off;
        if (knife.gameObject.activeSelf)
        {
            float f = work.T / Stroke - n, push = step == Step.Carve ? f < 0.6f ? Ease(0.08f, 0.6f, f) : 1 - Ease(0.62f, 1, f) : 0, clear = step == Step.Carve ? 0.004f + 0.02f * Mathf.Sin(Mathf.PI * Ease(0.6f, 1, f)) * (f > 0.6f ? 1 : 0) : 0.03f;
            float at = step == Step.Dress ? Tail - 0.004f : Mathf.Lerp(cut - 0.004f, Nose, push), leave = step == Step.Dress ? Ease(0.45f, 0.75f, dressed) : 0;
            if (step == Step.Dress) clear = 0.004f + 0.05f * leave;
            var turn = Quaternion.LookRotation(blade, -(along * 0.93f - off * 0.37f));
            var edge = wood.position + along * at + off * (0.006f + clear) - eye.up * (0.25f * leave);
            if (step == Step.Carve) shavings.Cut(edge, along, off, f);
            knife.SetPositionAndRotation(edge - turn * new Vector3(0, -0.0096f, 0.082f), turn);
            camper.Held[1] = onKnife;
        }
        else if (working)
        {
            var pocket = eye.TransformPoint(0.15f, -0.3f, 0.33f);
            Vector3 By(float z) => wood.position + along * z + (off * 0.5f + eye.right).normalized * 0.011f;
            float s = work.T, rub = Mathf.Sin(s * 2 * Mathf.PI / Stroke * 2);
            fingers.SetPositionAndRotation(step == Step.Load ? Vector3.Lerp(pocket, By(0.004f), Ease(0, 1, s) * (1 - Ease(1.7f, 2.2f, s)))
                : step == Step.Paint ? By(Mathf.Lerp(-0.025f, 0.03f, Mathf.Clamp01(work.Share + 0.12f * rub)))
                : s < 1.5f ? Vector3.Lerp(pocket, By(-0.03f), Ease(0.75f, 1.2f, s)) : Vector3.Lerp(By(-0.03f), By(-0.045f), Ease(1.5f, 2.1f, s)), eye.rotation * Upright);
            pebble.gameObject.SetActive(step == Step.Load && s < 1.2f);
            camper.Held[1] = onStuff;
        }
    }

    void End(bool made)
    {
        work = null;
        Ended?.Invoke(made);
        foreach (var thing in new[] { wood.gameObject, fingers.gameObject, knife.gameObject }) Pot.Discard(thing);
        Pot.Discard(bark);
        if (skin.GetTexture("_BaseColorMap") is var own && own != angler.carvedSkin.GetTexture("_BaseColorMap")) Pot.Discard(own);
        Pot.Discard(skin);
        if (!made) { pouch.Put(Food.Twigs); pouch.Put(tail); }
    }
}
