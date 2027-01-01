using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// The forked sticks peeled at the fire (Gear.Thing.Rest), up to three: carried until F pushes one into the bank under a waiting rod (Angler.Lay), then it stands there for good. E at an empty one pulls it out to be used elsewhere.
/// The sticks that others left at the trodden places (PlacesBuilder, "Forked stick") take a rod just as well; they are not counted and stay.
public class Rests : Chore
{
    /// The peeled stick, the bark round it before it is peeled, and a strip of that in the fingers (Tools/make_rodfork.py). The stick's origin is its crotch.
    public GameObject fork, bark, strip;
    /// Weathered wood, for the stake of the trap's cord (Trap).
    public Material grey;

    const float Sinks = 0.35f, Reach = 1.8f, Seen = 8; // s to push it in; m from the feet to where the rod's butt would lie; m within which one is told to go there
    /// The rod's butt lies so far behind the crotch, and the crotch at most so high above the ground: the stick is 78 cm long.
    public const float Behind = 0.9f, Tall = 0.66f;

    readonly List<Transform> planted = new();
    Transform[] others;
    Transform[] Others => others ??= FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Forked stick").Select(r => r.transform).ToArray();
    float sinks = 1;
    Vector3 stands;
    /// The one a rod lies in.
    public Transform Used { get; set; }
    public int Carried => Mathf.Max(0, Gear.Level(Gear.Thing.Rest) - planted.Count);

    void Start()
    {
        _ = Others; // looked for once, while the world comes up
        Save.Part("rod rests", () => planted.ConvertAll(p => { var at = p == Sinking ? stands : p.position; return new Vector4(at.x, at.y, at.z, p.eulerAngles.y); }), list =>
        {
            foreach (var p in planted) Pot.Discard(p.gameObject);
            planted.Clear();
            if (list != null) foreach (var v in list) if (planted.Count < 3 && float.IsFinite(v.x + v.y + v.z + v.w)) Plant(v, v.w);
            sinks = 1;
        }, _ => new()); // on another land they are back in the hand
    }

    Transform Sinking => sinks < 1 && planted.Count > 0 ? planted[^1] : null;

    /// The standing one whose rod, pointing `way`, would have its butt within reach of the feet. `far`: there is one a few steps off.
    public Transform Near(Vector3 feet, Vector3 way, out bool far)
    {
        Transform best = null;
        float least = Reach;
        far = false;
        for (int i = planted.Count + Others.Length - 1; i >= 0; i--)
        {
            var p = i < planted.Count ? planted[i] : others[i - planted.Count];
            var off = p.position - way * Behind - feet;
            off.y = 0;
            far |= off.sqrMagnitude < Seen * Seen;
            if (off.magnitude < least) (best, least) = (p, off.magnitude);
        }
        return best;
    }

    /// The nearest that others left, within so many metres.
    public Vector3? Left(Vector3 from, float within)
    {
        Vector3? best = null;
        within *= within;
        foreach (var o in Others) if (o && (o.position - from).sqrMagnitude is var far && far < within) (within, best) = (far, o.position);
        return best;
    }

    public Transform Plant(Vector3 crotch, float yaw)
    {
        var p = Instantiate(fork).transform;
        p.name = "Rod rest of one's own";
        p.SetPositionAndRotation(crotch, Quaternion.Euler(3, yaw, -3)); // nobody pushes one in quite upright
        var body = p.gameObject.AddComponent<CapsuleCollider>();
        (body.radius, body.height, body.center) = (0.035f, 0.55f, new Vector3(0, -0.18f, 0));
        if (TryGetComponent<CharacterController>(out var walks)) Physics.IgnoreCollision(walks, body);
        p.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Rest;
        planted.Add(p);
        (stands, sinks) = (crotch, 0);
        return p;
    }

    /// An empty one was looked at, and the waiting rod could lie in it (Angler.Laying sets the one and clears the other).
    public bool Looked { get; set; }
    public bool Free { get; set; }
    public override string Offer(CampSpot spot) => (Looked = Is(spot, CampSpot.Kind.Rest) && spot.transform != Used) ? (Free ? "F  받침에 낚싯대 걸치기        " : "") + "E  받침 뽑기" : "";

    public override void Use(CampSpot spot)
    {
        if (!planted.Remove(spot.transform)) return;
        sinks = 1;
        Pot.Discard(spot.gameObject);
        Hint.Say("받침을 뽑았다. 줄을 던져 놓고 F를 누르면 그 자리에 다시 꽂습니다");
    }

    /// Set by the angler: 0 still, 1 at the first knocks, 2 while a fish has the bait. The bell swings with it.
    public float Rings { get; set; }
    readonly List<(Transform rest, Transform bell)> bells = new();
    float swing, since;
    Material brass, wood, cord;

    /// On each rest of one's own a short twig bound across below the crotch, with a small brass bell under its end.
    void Hang(float dt)
    {
        if (Gear.Level(Gear.Thing.Bell) == 0) return;
        bells.RemoveAll(b => !b.bell);
        foreach (var p in planted)
        {
            if (bells.Exists(b => b.rest == p)) continue;
            bells.Add((p, Bell(p)));
        }
        swing = Mathf.MoveTowards(swing, Rings > 1 ? 32 : Rings > 0 ? 12 : 0, dt * 40);
        since += dt;
        foreach (var (rest, bell) in bells) bell.rotation = Quaternion.Euler(0, rest.eulerAngles.y, rest == Used ? swing * Mathf.Sin(since * 17) : 0); // it hangs plumb from a stick that leans
    }

    /// The twig with its bell, as it is bound to a rest; also in the hands that make it (Making). Returns the bell.
    public Transform Bell(Transform on)
    {
        var arm = new GameObject("Bell twig").transform;
        arm.SetParent(on, false);
        arm.localPosition = new Vector3(0, -0.1f, 0);
        var angler = GetComponent<Angler>();
        if (!brass) { (brass, wood, cord) = (angler.Stained(new Color(0.78f, 0.57f, 0.24f), 0.72f), angler.Stained(new Color(0.36f, 0.26f, 0.17f), 0.15f), angler.Stained(new Color(0.55f, 0.46f, 0.33f), 0.1f)); brass.SetFloat("_Metallic", 1); }
        Angler.Small("Twig", Tube.Along(System.Array.ConvertAll(new[] { 0, 0.12f, 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 1 }, k => new Vector3(Mathf.Lerp(0.012f, 0.085f, k), -0.012f + 0.034f * Mathf.Sin(k * 1.5f), 0.003f * Mathf.Sin(k * 5))), k => 0.0046f - 0.0014f * k + 0.0005f * Mathf.Sin(k * 19), 8), wood, arm);
        var bound = new Vector3[33]; // four turns of cord over the twig, from which the bell hangs
        for (int i = 0; i < bound.Length; i++) { float a = i * Mathf.PI / 4; bound[i] = new Vector3(0.0785f + 0.0002f * i, 0.0215f + 0.0042f * Mathf.Cos(a), 0.0042f * Mathf.Sin(a)); }
        Angler.Small("Binding", Tube.Along(bound, _ => 0.0008f, 5), cord, arm);
        Angler.Small("Cord", Tube.Along(new[] { new Vector3(0, -0.012f, 0), new Vector3(0, -0.002f, 0), new Vector3(0, 0.008f, 0) }, k => k is > 0.4f and < 0.6f ? 0.0145f : 0.0135f, 10), cord, arm);
        var bell = new GameObject("Bell").transform;
        bell.SetParent(arm, false);
        bell.localPosition = new Vector3(0.082f, 0.018f, 0);
        Angler.Small("Loop", Tube.Along(new[] { Vector3.zero, new Vector3(0, -0.012f, 0) }, _ => 0.0008f, 5), brass, bell);
        float[] at = { 0, 0.05f, 0.25f, 0.55f, 0.8f, 1 }, wide = { 0.003f, 0.0065f, 0.0082f, 0.009f, 0.0108f, 0.0135f }; // the outline of a small cast bell, from its crown down
        Angler.Small("Brass", Tube.Along(System.Array.ConvertAll(at, a => new Vector3(0, -0.012f - 0.022f * a, 0)), k => { int i = Mathf.Min((int)(k * 5), 4); return Mathf.Lerp(wide[i], wide[i + 1], k * 5 - i); }, 14), brass, bell);
        Angler.Small("Clapper", Tube.Along(new[] { new Vector3(0, -0.033f, 0), new Vector3(0, -0.039f, 0) }, _ => 0.003f, 7), brass, bell);
        return bell;
    }
    /// The nearest one of one's own that stands, for the guide to lead to its bell.
    public Vector3? Standing(Vector3 from) => planted.Count == 0 ? null : planted.OrderBy(p => (p.position - from).sqrMagnitude).First().position;

    public override void Tick(float dt, Press press)
    {
        Hang(dt);
        if (Sinking is not { } p) return;
        sinks = Mathf.Min(1, sinks + dt / Sinks);
        p.position = stands + Vector3.up * (0.22f * (1 - sinks) * (1 - sinks));
    }
}
