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

    public override void Tick(float dt, Press press)
    {
        if (Sinking is not { } p) return;
        sinks = Mathf.Min(1, sinks + dt / Sinks);
        p.position = stands + Vector3.up * (0.22f * (1 - sinks) * (1 - sinks));
    }
}
