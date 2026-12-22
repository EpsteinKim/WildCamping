using UnityEngine;

/// Putting bait on the hook: the left hand holds the hook by its shank, the right one brings the bait from the pouch and threads it on.
public class Baiting : Chore
{
    const float Long = 3.1f, Arrive = 0.9f, Through = 2.2f;

    // In the view: the hook sticks out of the left fingertips to the right, the bait out of the right ones to the left, and they meet in the middle.
    const float Size = 0.026f;
    static readonly Vector3 Right = new Vector3(0.93f, 0.33f, 0.12f), Left = new Vector3(-0.95f, 0.26f, 0.12f), ToEye = new Vector3(0, -0.35f, -1);
    static readonly Quaternion Upright = Quaternion.LookRotation(-Right, Vector3.up), Brought = Quaternion.LookRotation(Left, Vector3.up);

    Angler angler;
    Pouch pouch;
    Transform hook, morsel;
    LineRenderer leader;
    HandHold onHook, onMorsel;
    Grip grip;
    Food food;
    float half; // of the bait's length
    float t = -1;

    public static bool Is(Food food) => food is > Food.Fish and <= Food.Scrap;

    /// The float hangs at the rod and can be baited.
    public bool Ready => angler.HookAtHand;
    /// Why the hook cannot be baited now, in a word to the player; null when it can or when nothing could be said.
    public string Why => Ready || !angler.isActiveAndEnabled ? null : angler.Way != Tackle.Float ? "찌낚싯대에만 꿸 수 있습니다" : angler.Sim.Fish != FishState.None ? null : "찌를 감아 들이면 꿸 수 있습니다";
    public override bool Busy => t >= 0;
    /// Out of the pouch and not on the hook yet; a save writes it back.
    public Food[] Holds => Busy ? new[] { food } : new Food[0];
    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }

    void Awake() => (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>()); // Start asks it, and may come before Begin

    void Start() => Save.Part("bait", () => (int)angler.Bait, bait => angler.PutOn(bait > 0 && bait < pouch.shapes.Length ? (Food)bait : Angler.None));

    public void Begin(Food what)
    {
        (food, t) = (what, 0);
        hook = new GameObject("Hook in hand").transform;
        var steel = new Material(angler.rodSkin);
        steel.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.52f));
        steel.SetFloat("_Metallic", 1);
        if (angler.tackle) angler.Piece("baithook", hook, new() { ["steel"] = steel }).localScale = Vector3.one * (Size / 0.012f); // the float rig's hook, as large as Tube.Hook(Size)
        else Angler.Part("Hook", Tube.Hook(Size), steel, hook);
        leader = new GameObject("Leader in hand").AddComponent<LineRenderer>();
        leader.sharedMaterial = angler.lineSkin;
        leader.positionCount = 12;
        leader.widthMultiplier = 0.0007f;
        leader.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        leader.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        hook.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        grip = new Grip(hook, eye, 0.7f);
        onHook = HandHold.Pinch(hook, new Vector3(0, 0, -0.003f), Vector3.back, Quaternion.Inverse(Upright) * ToEye);
        morsel = Instantiate(pouch.shapes[(int)food]).transform;
        half = 0.01f;
        foreach (var shape in morsel.GetComponentsInChildren<MeshFilter>()) half = Mathf.Max(half, shape.sharedMesh.bounds.extents.z);
        onMorsel = HandHold.Pinch(morsel, new Vector3(0, 0.002f, 0.004f - half), Vector3.forward, Quaternion.Inverse(Brought) * ToEye);
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        float gone = Ease(Long - 0.45f, Long, t), on = Ease(Arrive, Through, t);
        grip.Hold(dt, new Vector3(-0.025f, -0.055f - 0.4f * gone, 0.33f), Upright);
        // Onto the point, then further on in small pushes, as it is worked on with the fingertips.
        float push = Mathf.Clamp01(on + 0.03f * Mathf.Sin(t * 13) * Mathf.Sin(on * Mathf.PI));
        var pierced = Vector3.Lerp(new(0, 0.56f * Size, -0.72f * Size), new(0, 0.46f * Size, -1.15f * Size), push); // of the hook, from the point to the bend
        float come = Ease(0.05f, Arrive, t);
        morsel.rotation = eye.rotation * Brought * Quaternion.Euler(9 * Mathf.Sin(t * 5) * (1 - on) * come, 0, 14 * Mathf.Sin(t * 6.5f) * (1 - on));
        // The hook goes into the end of the bait and comes as far as halfway to its middle.
        morsel.position = Vector3.Lerp(eye.TransformPoint(0.26f, -0.42f, 0.28f), hook.TransformPoint(pierced) - morsel.forward * (half * (1 - 0.55f * push)), come) + eye.up * (0.02f * Mathf.Sin(come * Mathf.PI));
        Vector3 eyelet = hook.position, up = eye.TransformPoint(-0.2f, 0.65f, 0.75f);
        for (int i = 0; i < 12; i++) { float u = i / 11f; leader.SetPosition(i, Vector3.Lerp(eyelet, up, u) + Vector3.down * (0.12f * 4 * u * (1 - u))); }

        onMorsel.Closed = 1 - Mathf.InverseLerp(Through + 0.05f, Through + 0.4f, t);
        camper.Held[0] = onHook;
        if (t < Through + 0.4f) camper.Held[1] = onMorsel;
        if (t < Long) return;
        t = -1;
        foreach (var thing in new[] { hook.gameObject, leader.gameObject, morsel.gameObject }) Pot.Discard(thing);
        angler.PutOn(food);
    }
}
