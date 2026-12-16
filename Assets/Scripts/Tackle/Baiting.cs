using UnityEngine;

/// Putting bait on the hook: the left hand holds the hook by its shank, the right one brings the bait from the pouch and threads it on.
public class Baiting : Chore
{
    const float Long = 3.1f, Arrive = 0.9f, Through = 2.2f;

    static readonly Vector3 Up = new Vector3(0, 0.88f, 0.47f), Away = new Vector3(0, -0.47f, 0.88f);
    static readonly Quaternion Upright = Quaternion.LookRotation(Up, Vector3.right); // the point of the hook to the right

    Angler angler;
    Pouch pouch;
    Transform hook, morsel;
    LineRenderer leader;
    HandHold onHook, onMorsel;
    Grip grip;
    Food food;
    float t = -1;

    public static bool Is(Food food) => food > Food.Fish;

    /// The float hangs at the rod and can be baited.
    public bool Ready => angler.HookAtHand;
    public override bool Busy => t >= 0;
    public override string Offer(CampSpot spot) => "";
    public override void Use(CampSpot spot) { }

    public override void Begin(Camper owner)
    {
        base.Begin(owner);
        angler = GetComponent<Angler>();
        pouch = GetComponent<Pouch>();
    }

    void Start() => Save.Part("bait", () => (int)angler.Bait, bait => angler.PutOn(bait > 0 && bait < pouch.shapes.Length ? (Food)bait : Angler.None));

    public void Begin(Food what)
    {
        (food, t) = (what, 0);
        hook = new GameObject("Hook in hand").transform;
        var steel = new Material(angler.rodSkin);
        steel.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.52f));
        steel.SetFloat("_Metallic", 1);
        Angler.Part("Hook", Tube.Hook(0.021f), steel, hook);
        leader = new GameObject("Leader in hand").AddComponent<LineRenderer>();
        leader.sharedMaterial = angler.lineSkin;
        leader.positionCount = 12;
        leader.widthMultiplier = 0.0007f;
        leader.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hook.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        grip = new Grip(hook, eye, 0.7f);
        // The hook stands upright in the fingertips of the left hand, held by its eye, so that bend and point stay free and to be seen. The palms look up at the player.
        Vector3 Turned(Vector3 inView) => Quaternion.Inverse(Upright) * inView;
        onHook = new HandHold(hook, new Vector3(0, 0, 0.005f), Turned(Up), Turned(Away), 0.002f, 0.012f);
        morsel = Instantiate(pouch.shapes[(int)food]).transform;
        onMorsel = new HandHold(morsel, new Vector3(0, 0, -0.014f), Turned(Up), Turned(Away), 0.0028f, 0.012f);
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        float gone = Ease(Long - 0.45f, Long, t), on = Ease(Arrive, Through, t);
        grip.Hold(dt, new Vector3(-0.01f, -0.05f - 0.4f * gone, 0.27f), Upright);
        // To the point, then round the bend in small pushes, as it is worked on with the fingertips.
        float push = Mathf.Clamp01(on + 0.03f * Mathf.Sin(t * 13) * Mathf.Sin(on * Mathf.PI));
        Vector3 point = new(0, 0.0118f, -0.026f), bend = new(0, 0.006f, -0.03f), shank = new(0, 0.001f, -0.021f);
        var way = push < 0.5f ? Vector3.Lerp(point, bend, push * 2) : Vector3.Lerp(bend, shank, push * 2 - 1);
        var from = eye.TransformPoint(0.26f, -0.42f, 0.28f);
        float come = Ease(0.05f, Arrive, t);
        morsel.position = Vector3.Lerp(from, hook.TransformPoint(way), come) + eye.up * (0.02f * Mathf.Sin(come * Mathf.PI));
        morsel.rotation = hook.rotation * Quaternion.Euler(0, 0, 14 * Mathf.Sin(t * 6.5f) * (1 - on));
        Vector3 eyelet = hook.position, up = eye.TransformPoint(0.12f, 0.35f, 0.75f);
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
