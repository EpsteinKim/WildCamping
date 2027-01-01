using UnityEngine;

/// Putting bait on the hook: the left hand holds the hook by its shank, the right one brings the bait from the pouch and threads it on.
public class Baiting : Chore
{
    const float Long = 3.1f, Arrive = 0.9f, Through = 2.2f;

    // In the view: the hook slants down out of the left fingertips with its point up, and the right hand draws the bait down over the point and round the bend.
    const float Size = 0.026f;
    static readonly Vector3 Shank = new(0.65f, -0.52f, 0.56f);
    /// The hands come to each other from the sides, the sleeves seen: upright they were two bare wrists without arms, and one looked into the hollow of the left.
    static Quaternion Leans(int side) => Quaternion.AngleAxis(38 * side, Vector3.forward);
    /// And the thumb more towards the eye than in HandHold.ThumbSide: it covers the hollow of the hand, into which one looked between thumb and forefinger.
    static Vector3 Thumb(int side) => new(0.1f * side, -1, -1.15f);
    static readonly Quaternion Upright = Quaternion.LookRotation(-Shank, new Vector3(0.6f, 1, 0));
    static readonly Vector3 Over = new Vector3(0.42f, 0.95f, 0.1f).normalized; // from the point to the right fingertips

    Angler angler;
    Pouch pouch;
    Transform hook, morsel, fingers;
    Threaded bait;
    readonly Vector3[] line = new Vector3[BaitLine.Points], free = new Vector3[BaitLine.Points];
    LineRenderer leader;
    HandHold onHook, onMorsel;
    Grip grip;
    Food food;
    float t = -1;
    Quaternion rolled; // how far the right hand has turned about the bait
    Material steel;

    public static bool Is(Food food) => food is > Food.Fish and <= Food.Scrap;
    /// Goes on the hook in one piece, through the neck, and is not threaded.
    public static bool Stiff(Food food) => food == Food.Hopper;

    /// The float hangs at the rod and can be baited.
    public bool Ready => angler.HookAtHand;
    /// Why the hook cannot be baited now, in a word to the player; null when it can or when nothing could be said.
    public string Why => Ready ? null : angler.Way != Tackle.Float ? "찌낚싯대에만 꿸 수 있습니다" : angler.Sim.Fish != FishState.None ? null : "찌를 감아 들이면 꿸 수 있습니다";
    public override bool Busy => t >= 0;
    public override bool Fine => t >= 0 && t < Long - 0.5f;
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
        if (!steel) steel = new Material(angler.rodSkin); // one for every baiting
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
        onHook = HandHold.Pinch(hook, new Vector3(0, 0, -0.003f), Quaternion.Inverse(Upright) * Leans(-1) * HandHold.Ahead(-1), Quaternion.Inverse(Upright) * Leans(-1) * Thumb(-1));
        morsel = Instantiate(pouch.shapes[(int)food]).transform;
        bait = new Threaded(morsel, Stiff(food));
        Bounce.On(hook); Bounce.On(morsel); // in the light of the hands
        fingers = new GameObject("Bait in the fingers").transform;
        onMorsel = HandHold.Pinch(fingers, Vector3.zero, Leans(1) * HandHold.Ahead(1), Leans(1) * Thumb(1));
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt * Gear.Loose;
        float gone = Ease(Long - 0.45f, Long, t), on = Ease(Arrive, Through, t), come = Ease(0.05f, Arrive, t);
        // Both hands do it: with each of the three pulls the hook is tipped up into the bait, and the other hand rolls against it. Done, it is lifted for a look. Held dead still, the left hand was a stand for the hook.
        float pull = 0.5f - 0.5f * Mathf.Cos(on * 6 * Mathf.PI), look = Ease(Through + 0.15f, Through + 0.45f, t) * (1 - gone), busy = come * (1 - gone);
        float Stray(float seed) => (Mathf.PerlinNoise(t * 1.3f, seed) - 0.5f) * busy;
        grip.Hold(dt, new Vector3(-0.03f + 0.005f * pull + 0.014f * Stray(3), -0.045f - 0.4f * gone + 0.006f * pull + 0.018f * look + 0.014f * Stray(17), 0.36f - 0.02f * look),
            Quaternion.Euler(10 * Stray(31), 14 * look, 9 * pull + 12 * Stray(47) - 10 * look) * Upright);
        rolled = Quaternion.Euler(5 * pull, 0, -8 * pull + 10 * Stray(61));
        float length = bait.Long, step = length / (BaitLine.Points - 1), limp = food == Food.Worm ? 1 : 0.3f;
        if (Stiff(food)) Pierce(come, on);
        else Thread(come, on, length, step, limp);
        Vector3 eyelet = hook.position, up = eye.TransformPoint(-0.2f, 0.65f, 0.75f);
        for (int i = 0; i < 12; i++) { float u = i / 11f; leader.SetPosition(i, Vector3.Lerp(eyelet, up, u) + Vector3.down * (0.12f * 4 * u * (1 - u))); }

        // Between two pulls the fingertips ease and take hold anew.
        onMorsel.Closed = t < Through ? 1 - 0.3f * (1 - pull) * Mathf.Sin(on * Mathf.PI) : 1 - Mathf.InverseLerp(Through + 0.05f, Through + 0.4f, t);
        var level = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        (onHook.Elbow, onMorsel.Elbow) = (level * new Vector3(-0.66f, -0.75f, -0.45f), level * new Vector3(0.58f, -0.78f, -0.5f));
        camper.Held[0] = onHook;
        if (t < Through + 0.4f) camper.Held[1] = onMorsel;
        if (t < Long) return;
        t = -1;
        bait.Clear();
        foreach (var thing in new[] { hook.gameObject, leader.gameObject, fingers.gameObject }) Pot.Discard(thing);
        angler.PutOn(food);
        Gear.Used(Gear.Thing.Loops);
    }

    void Thread(float come, float on, float length, float step, float limp)
    {
        // Drawn on in three pulls.
        float drawn = BaitLine.Room(Size, length) * Mathf.Clamp01(on - 0.12f * Mathf.Sin(on * 6 * Mathf.PI) / Mathf.PI);
        Vector3 Out(Vector3 at) => hook.TransformPoint(at);
        var point = Out(BaitLine.Wire(Size, 0).at);
        float loose = BaitLine.Held * length - BaitLine.In * length - drawn; // between the point and the fingers
        fingers.SetPositionAndRotation(Vector3.Lerp(eye.TransformPoint(0.26f, -0.42f, 0.28f), point + eye.rotation * Over * Mathf.Max(0.008f, loose * 0.86f + 0.004f), come) + eye.up * (0.02f * Mathf.Sin(come * Mathf.PI)), eye.rotation * rolled);

        // In the fingers alone: the end that will be pierced hangs out in front of them.
        int held = Mathf.RoundToInt(BaitLine.Held * (BaitLine.Points - 1));
        var ahead = eye.rotation * HandHold.Ahead(1);
        BaitLine.Hang(free, held, 0, fingers.position, ahead, Vector3.down, step, limp * 0.6f, t * 1.6f);
        BaitLine.Hang(free, held + 1, BaitLine.Points - 1, fingers.position - ahead * step, -ahead, Vector3.down, step, limp, t * 1.6f + 2);
        // On the hook; what is past the point goes up to the fingers until they let go, then falls and curls.
        BaitLine.OnHook(line, Size, length, drawn, hook.InverseTransformDirection(Vector3.down), limp, t * 1.6f);
        float pierced = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Arrive - 0.2f, Arrive + 0.1f, t)), dropped = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Through + 0.08f, Through + 0.4f, t));
        float end = (BaitLine.In * length + drawn) / step;
        // A short bait is pushed on out of the fingers.
        dropped = Mathf.Max(dropped, Mathf.InverseLerp(held - 6, held, end));
        Vector3 set = hook.forward * (loose * 1.2f), take = -ahead * (loose * 1.2f);
        for (int k = 0; k < BaitLine.Points; k++)
        {
            var at = Out(line[k]);
            if (k > held) at = Vector3.Lerp(free[k], at, dropped);
            else if (k > end && end < held)
            {
                float u = (k - end) / (held - end), v = 1 - u;
                var bridge = point * (v * v * (1 + 2 * u)) + set * (u * v * v) + fingers.position * (u * u * (1 + 2 * v)) - take * (u * u * v);
                at = Vector3.Lerp(bridge, at, dropped);
            }
            line[k] = Vector3.Lerp(free[k], at, pierced) - fingers.position;
        }
        morsel.SetPositionAndRotation(fingers.position, Quaternion.identity);
        bait.Lay(line);
    }

    /// Held by belly and wings, its neck is set on the point and pushed over it round into the bend; the hand turns with it.
    void Pierce(float come, float on)
    {
        var back = hook.TransformDirection(BaitLine.Skewer(line, Size, bait.Long, BaitLine.Seat(Size) * on));
        for (int k = 0; k < BaitLine.Points; k++) line[k] = hook.TransformPoint(line[k]);
        var ahead = eye.rotation * HandHold.Ahead(1).normalized;
        var way = (line[^1] - line[0]).normalized;
        var turned = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(ahead, way), come);
        var grasp = Vector3.Lerp(line[0], line[^1], BaitLine.Grasp);
        if (t < Through + 0.05f) fingers.SetPositionAndRotation(Vector3.Lerp(eye.TransformPoint(0.26f, -0.42f, 0.28f), grasp, come) + eye.up * (0.02f * Mathf.Sin(come * Mathf.PI)), turned * eye.rotation);
        // Until it is at the hook it lies as the fingers hold it; from then on both are the same.
        for (int k = 0; k < BaitLine.Points; k++) line[k] = Vector3.Lerp(fingers.position + turned * ahead * (bait.Long * (k / (BaitLine.Points - 1f) - BaitLine.Grasp)), line[k], come) - fingers.position;
        morsel.SetPositionAndRotation(fingers.position, Quaternion.identity);
        bait.Lay(line, Vector3.Slerp(eye.up, back, come));
    }
}
