using UnityEngine;

/// Tying a fly by the camp fire from a feather and a tuft of deer hair (Pouch begins it): the hook held up in the left hand, the thread
/// wound round it with the right as the fly grows. The wheel chooses the shade, the left button the size, E ends it and ties it on;
/// Tab puts the hook down and the feather and hair back in the pouch.
public class Tying : Chore
{
    const float Wound = 2.6f, Shown = 3.2f; // seconds of winding before it can be finished; how much larger than life it is held up
    // In the view as Baiting holds its hook: sticking out of the left fingertips to the right.
    static readonly Vector3 Right = new(0.93f, 0.33f, 0.12f), ToEye = new(0, -0.35f, -1);
    static readonly Quaternion Upright = Quaternion.LookRotation(-Right, Vector3.up);

    Angler angler;
    Pouch pouch;
    Transform hook, look, bobbin;
    Grip grip;
    HandHold onHook, onBobbin;
    Material feather;
    int shade = 1, size = 1;
    Dressing shown;
    float t = -1;
    bool held;

    public override bool Busy => t >= 0;
    /// Out of the pouch until the fly is done; a save writes them back into it.
    public Food[] Holds => Busy ? new[] { Food.Feather, Food.Hair } : new Food[0];
    /// By the fire, where there is light and somewhere to sit.
    public bool Here => camper && camper.fire && (camper.fire.transform.position - transform.position).sqrMagnitude < 16;
    Dressing Now => new(Hatches.Shades[shade], Hatches.Sizes[size]);

    void Awake() => (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());

    public override string Offer(CampSpot spot) => t < 0 ? "" : $"{Hatches.ShadeWords[shade]} {Hatches.SizeWords[size]} 파리   휠  색   왼쪽 버튼  크기" + (t > Wound ? "   E  다 매기" : "") + "   Tab  그만두기";

    public override void Use(CampSpot spot) { if (t > Wound) End(true); }

    /// For sound: the thread is being wound round the shank; and the fly finished (true) or put down (false).
    public bool Winding => t >= 0 && t < Wound;
    public event System.Action<bool> Ended;

    public void Begin()
    {
        t = 0;
        hook = new GameObject("Fly in the vice").transform;
        hook.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        grip = new Grip(hook, eye, 0.7f);
        // Held by the eye, as Baiting holds its hook: the body, hackle and wings stand out of the fingers.
        onHook = HandHold.Pinch(hook, new Vector3(0, 0, -0.003f), Vector3.back, Quaternion.Inverse(Upright) * ToEye);
        feather = new Material(angler.FlyFeather);
        feather.SetColor("_BaseColor", new Color(0.12f, 0.1f, 0.08f)); // the thread
        if (angler.tackle) // a turned wooden bobbin wound with the thread (Tools/make_tackle.py)
        {
            var wood = new Material(angler.whiteSkin);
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
        onBobbin = HandHold.Pinch(bobbin, Vector3.zero, Vector3.up, Vector3.forward);
        Hint.Once("tying", "휠로 색을, 왼쪽 버튼으로 크기를 고릅니다. 물 위의 날벌레를 닮게 매면 물고기가 잘 뭅니다");
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        if (press.pouch) { End(false); return; }
        if (Mathf.Abs(press.push) > 0.5f) shade = (shade + (press.push > 0 ? 1 : 2)) % 3;
        if (press.hold && !held) size = (size + 1) % 3;
        held = press.hold;

        grip.Hold(dt, new Vector3(-0.07f, -0.01f, 0.34f), Upright); // up and to the left, so that the right hand winding does not hide it
        float grown = Mathf.SmoothStep(0.15f, 1, t / Wound);
        if (!look || shown.shade != Now.shade || shown.size != Now.size)
        {
            if (look) Pot.Discard(look.gameObject);
            shown = Now;
            look = angler.FlyCopy(shown, hook);
            look.localRotation = Quaternion.Euler(0, 0, 180);
        }
        look.localScale = Vector3.one * (Shown * Now.size * grown);
        // The bobbin goes round the shank while it is wound, then hangs beside it.
        float a = t * 9, round = t < Wound ? 1 : 0.3f;
        bobbin.position = hook.position + hook.rotation * new Vector3(Mathf.Cos(a) * 0.035f * round, Mathf.Sin(a) * 0.035f * round - 0.03f * (1 - round), -0.012f);
        bobbin.rotation = hook.rotation;
        camper.Held[0] = onHook;
        camper.Held[1] = onBobbin;
    }

    void End(bool made)
    {
        t = -1;
        Ended?.Invoke(made);
        foreach (var thing in new[] { hook.gameObject, bobbin.gameObject }) Pot.Discard(thing);
        if (!made) { pouch.Put(Food.Feather); pouch.Put(Food.Hair); return; }
        angler.Keep(Now);
        Hint.Say(angler.FlyName + "를 맸다. 플라이 낚싯대에 달았다");
    }
}
