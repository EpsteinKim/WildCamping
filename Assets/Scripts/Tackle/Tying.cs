using UnityEngine;

/// Tying a fly by the camp fire from a feather and a tuft of deer hair (Pouch begins it): the hook held up in the left hand, the thread
/// wound round it with the right as the fly grows. The wheel chooses which insect it is to be, of those that are known (FlyBox), E ends it and ties it on;
/// Tab puts the hook down and the feather and hair back in the pouch.
public class Tying : Chore
{
    const float Wound = 2.6f, Shown = 3.2f; // seconds of winding before it can be finished; how much larger than life it is held up
    // The body of thread up to here, then the wings, then the feather comes from the pouch and is wound into the hackle, and last the thread again.
    // The moth's wing goes on last: the hand fetches it once more, lays it on and holds it a moment.
    const float Again = 2.6f, Laid = 2.95f, Pressed = 3.1f, Late = 3.4f;
    const float Body = 0.95f, Fetched = 1.25f, Brought = 1.6f, Hackled = 2.3f, Plume = 0.055f;
    // In the view: held by the bend, the eye out of the left fingertips to the right, wings up and point down.
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), InHook = Quaternion.Inverse(Upright);

    Angler angler;
    Pouch pouch;
    Transform hook, look, bobbin, fingers, plume;
    Dressed dressed;
    LineRenderer thread;
    Grip grip;
    HandHold onHook, onBobbin;
    Material feather, wood;
    System.Collections.Generic.List<Dressing> known = new() { Hatches.Patterns[0] };
    readonly System.Collections.Generic.List<FlyBook.Note> after = new(); // beside `known`: the fish of the last day it is tied after
    int choice;
    Dressing shown;
    float t = -1;

    public override bool Busy => t >= 0;
    public override string Down => "Tab으로";
    public override bool Fine => t >= 0;
    /// Out of the pouch until the fly is done; a save writes them back into it.
    public Food[] Holds => Busy ? new[] { Food.Feather, Food.Hair } : new Food[0];
    /// By the fire, where there is light and somewhere to sit.
    public bool Here => camper && camper.fire && (camper.fire.transform.position - transform.position).sqrMagnitude < 16;
    Dressing Now => known[choice % known.Count];
    FlyBook.Note After => after[choice % after.Count];
    float Done => Dressed.Laid(Now.shade) ? Late : Wound;

    void Awake() => (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());

    public override string Offer(CampSpot spot) => t < 0 ? "" : (After is { } n ? FlyBook.Eaten(n) : Hatches.Choice(Now)) + (known.Count > 1 ? "   휠  다른 벌레" : "") + (t > Done ? "   E  다 매기" : "") + "   Tab  그만두기";

    public override void Use(CampSpot spot) { if (t > Done) End(true); }

    /// For sound: the thread is being wound round the shank; and the fly finished (true) or put down (false).
    public bool Winding => t >= 0 && t < Done;
    public event System.Action<bool> Ended;

    public void Begin()
    {
        t = 0;
        Hint.Past(); // of the fly tied before
        var last = Now;
        known = FlyBox.Known(Angler.Catches);
        // The one tied last; else what is over the water now, when that is known.
        int same = known.FindIndex(d => d.shade == last.shade && d.size == last.size), like = known.FindIndex(d => Hatches.Matches(d, Hatches.Now(Save.Clock(), Weather.Now.Rain)));
        choice = same > 0 ? same : Mathf.Max(0, like);
        // What the fish of this day were eating comes before both.
        after.Clear();
        foreach (var d in known) after.Add(System.Array.Find(FlyBox.All, f => f.dress.shade == d.shade && f.dress.size == d.size).key is { } key ? FlyBook.Fresh(key, Angler.Catches, Save.Clock()) : null);
        if (FlyBook.Fresh(Angler.Catches, Save.Clock()) is { } fresh) choice = Mathf.Max(0, after.FindIndex(n => n?.key == fresh.key));
        hook = new GameObject("Fly in the vice").transform;
        hook.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        grip = new Grip(hook, eye, 0.7f);
        onHook = HandHold.Pinch(hook, Vector3.zero, Vector3.forward, InHook * HandHold.ThumbSide(-1));
        if (!feather) feather = new Material(angler.FlyFeather);
        feather.SetColor("_BaseColor", new Color(0.12f, 0.1f, 0.08f)); // the thread
        if (angler.tackle) // a turned wooden bobbin wound with the thread (Tools/make_tackle.py)
        {
            if (!wood) wood = new Material(angler.whiteSkin);
            wood.SetColor("_BaseColor", new Color(0.55f, 0.4f, 0.24f));
            bobbin = angler.Piece("bobbin", new GameObject("Bobbin").transform, new() { ["spool_wood"] = wood, ["thread"] = feather }).parent;
        }
        else
        {
            bobbin = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            Destroy(bobbin.GetComponent<Collider>());
            bobbin.localScale = new Vector3(0.012f, 0.008f, 0.012f);
            bobbin.GetComponent<Renderer>().sharedMaterial = feather;
        }
        Bounce.On(bobbin);
        thread = new GameObject("Tying thread").AddComponent<LineRenderer>();
        thread.sharedMaterial = feather;
        (thread.positionCount, thread.widthMultiplier) = (2, 0.0006f);
        thread.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        thread.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        fingers = new GameObject("Tying fingers").transform;
        onBobbin = HandHold.Pinch(fingers, Vector3.zero, InHook * HandHold.Ahead(1), InHook * HandHold.ThumbSide(1));
        Hint.Once("tying", "물 위의 날벌레를 닮게 매면 물고기가 잘 뭅니다. 아직 모르는 벌레는 수첩의 파리 상자에 언제 어디서 나는지 적혀 있습니다");
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        if (press.pouch) { End(false); return; }
        if (Mathf.Abs(press.push) > 0.5f) choice = (choice + (press.push > 0 ? 1 : known.Count - 1)) % known.Count;

        grip.Hold(dt, new Vector3(-0.045f, -0.035f, 0.36f), Upright); // a little to the left, so that the right hand winding does not hide it
        float k = Shown * Now.size;
        if (!look || shown.shade != Now.shade || shown.size != Now.size)
        {
            Undress();
            shown = Now;
            look = angler.FlyCopy(shown, hook, After is { } n ? FlyBook.Paint(n) : null);
            look.localScale = Vector3.one * k;
            Bounce.On(look); // as the hands that hold it: by the raised sky of dusk its pale hackle glared
            look.localPosition = Vector3.forward * (0.0125f * k); // the bend between the fingertips
            if (angler.tackle) dressed = new Dressed(look, angler.tackle, shown.shade);
        }
        bool late = Dressed.Laid(shown.shade);
        float hackle = Mathf.InverseLerp(Brought, Hackled, t);
        float wound = t < Body ? Mathf.Lerp(Dressed.Bend, Dressed.Wing, Mathf.InverseLerp(0.15f, Body, t)) : Mathf.Lerp(Dressed.Wing, 0, Mathf.InverseLerp(late ? Pressed : Hackled, Done, t));
        dressed?.Show(wound, late ? (t < Laid ? 0 : 1) : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Body - 0.1f, Fetched, t)), hackle);

        // The right hand: round the shank with the bobbin, down for the feather and up with it, round with that, and back to the bobbin, which hangs by its thread meanwhile.
        Vector3 On(float z) => look.TransformPoint(0, dressed?.Middle(z) ?? 0, z);
        Vector3 Round(float turn, float wide) => hook.rotation * new Vector3(Mathf.Cos(turn) * wide, Mathf.Sin(turn) * wide, 0.014f);
        Vector3 tied = On(wound), root = On(late ? Mathf.Lerp(Dressed.Bend, Dressed.Wing, hackle) : Dressed.Wing), hanging = tied + Vector3.down * 0.055f + hook.forward * (0.004f * Mathf.Sin(t * 5));
        Vector3 winding = tied + Round(t * 11, 0.035f), pocket = eye.TransformPoint(0.15f, -0.3f, 0.33f);
        Vector3 first = root + Round(0.6f, 0.05f), feathering = root + Round(0.6f + hackle * 6 * Mathf.PI, Mathf.Lerp(0.05f, 0.022f, hackle));
        var laying = On(Dressed.Wing) + look.rotation * new Vector3(0, 0.62f, -0.78f) * (0.0125f * k); // the tips of the wing between the fingers, its butts at the tie
        fingers.SetPositionAndRotation(
            t < Body ? winding : t < Fetched ? Vector3.Lerp(tied + Round(Body * 11, 0.035f), pocket, Ease(Body, Fetched, t)) : t < Brought ? Vector3.Lerp(pocket, first, Ease(Fetched, Brought, t))
            : t < Hackled ? feathering : !late ? Vector3.Lerp(feathering, hanging, Ease(Hackled, Wound, t))
            : t < Again ? Vector3.Lerp(feathering, pocket, Ease(Hackled, Again, t)) : t < Pressed ? Vector3.Lerp(pocket, laying, Ease(Again, Laid, t)) : Vector3.Lerp(laying, hanging, Ease(Pressed, Late, t)), hook.rotation);
        bobbin.position = t < Body ? fingers.position : Vector3.Lerp(tied + Round(Body * 11, 0.035f), hanging, Ease(Body, Body + 0.25f, t));
        thread.SetPosition(0, tied);
        thread.SetPosition(1, bobbin.position);
        if ((t is > Fetched and < Hackled || late && t is > Again and < Laid) && dressed != null)
        {
            if (!plume)
            {
                plume = new GameObject("Hackle feather").transform;
                var vane = Instantiate(pouch.shapes[(int)Food.Feather], plume).transform; // the one out of the pouch, the end of its quill at the hook
                vane.localScale = Vector3.one * (Plume / 0.07f);
                vane.SetLocalPositionAndRotation(Vector3.forward * (Plume * 0.034f / 0.07f), Quaternion.Euler(0, 0, 90)); // its flat side to the eye
                Bounce.On(plume);
            }
            // The tip between the fingers, the quill towards the hook; what has been wound on is gone from it.
            var way = root - fingers.position;
            float left = Mathf.Min(Plume, way.magnitude);
            plume.SetPositionAndRotation(fingers.position + way.normalized * left, Quaternion.LookRotation(-way, hook.forward));
            plume.localScale = new Vector3(1, 1, left / Plume);
        }
        else if (plume) { Pot.Discard(plume.gameObject); plume = null; }
        bobbin.rotation = hook.rotation;
        camper.Held[0] = onHook;
        camper.Held[1] = onBobbin;
    }

    void Undress()
    {
        dressed?.Clear();
        if (look) Pot.Discard(look.gameObject);
        (dressed, look) = (null, null);
    }

    void End(bool made)
    {
        Undress();
        if (plume) Pot.Discard(plume.gameObject);
        t = -1;
        Ended?.Invoke(made);
        foreach (var thing in new[] { hook.gameObject, bobbin.gameObject, thread.gameObject, fingers.gameObject }) Pot.Discard(thing);
        if (!made) { pouch.Put(Food.Feather); pouch.Put(Food.Hair); return; }
        angler.Keep(Now, After);
        Hint.Say(angler.FlyName + "를 맸다. 플라이 낚싯대에 달았다");
    }
}
