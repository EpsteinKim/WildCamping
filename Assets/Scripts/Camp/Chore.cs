using UnityEngine;

/// One thing the hands can do. Camper asks each in turn; the one that is busy has the hands to itself.
public abstract class Chore : MonoBehaviour
{
    public struct Press
    {
        public CampSpot spot; // what is looked at within reach
        public bool hold, leave, pouch, flask;
        public float push, roll; // roll: -1 over to the left, 1 to the right
    }

    protected Camper camper;
    protected Walker walker;
    protected Transform eye;

    public virtual void Begin(Camper owner)
    {
        camper = owner;
        walker = GetComponent<Walker>();
        eye = GetComponentInChildren<Camera>().transform;
    }

    /// Something is in the hands.
    public virtual bool Busy => false;
    /// The key that puts down what is in the hands, as words name it: "E로", "Tab으로"; null while the work ends by itself or in its own way.
    public virtual string Down => null;
    /// Work so small that the head bends closer to it (Camper.Bend).
    public virtual bool Fine => false;
    /// The left button means something here, so the rod must be away.
    public virtual bool Wants(CampSpot spot) => Busy;
    /// What E would do, or "" for nothing.
    public abstract string Offer(CampSpot spot);
    public abstract void Use(CampSpot spot);
    public abstract void Tick(float dt, Press press);

    protected static bool Is(CampSpot spot, CampSpot.Kind kind) => spot && spot.kind == kind;
    protected static float Ease(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

    static readonly RaycastHit[] hits = new RaycastHit[8];

    /// The nearest thing in the way that is not the player's own body, which the eyes sit at the edge of.
    bool Cast(Vector3 from, Vector3 way, float far, out RaycastHit nearest)
    {
        nearest = default;
        float least = float.MaxValue;
        for (int i = Physics.RaycastNonAlloc(from, way, hits, far, ~0, QueryTriggerInteraction.Ignore) - 1; i >= 0; i--)
            if (hits[i].distance < least && hits[i].transform != transform) (nearest, least) = (hits[i], hits[i].distance);
        return least < float.MaxValue;
    }

    /// Flat, and not the boat: it would row off from under what was put down there and leave it in the air.
    static bool Firm(RaycastHit hit) => hit.normal.y > 0.8f && !hit.collider.GetComponentInParent<Boat>();

    /// Where a thing can be put down: the ground looked at within reach, or else right before the feet.
    protected bool Floor(out Vector3 at, out Vector3 up)
    {
        bool hit = Cast(eye.position, eye.forward, 2.3f, out var spot) && Firm(spot)
            || Cast(eye.position + transform.forward * 0.8f, Vector3.down, 2.6f, out spot) && Firm(spot);
        (at, up) = (spot.point, spot.normal);
        return hit && at.y > 0.02f && (at - camper.fire.transform.position).sqrMagnitude > 0.65f * 0.65f;
    }
}

/// Holds a thing before the eyes. It comes there from where it lay, and shivers a little in cold hands.
public class Grip
{
    public readonly Transform thing;
    readonly Transform eye;
    readonly float seconds;
    Vector3 from;
    Quaternion turned;
    float t;

    public Grip(Transform thing, Transform eye, float seconds = 0.5f)
    {
        (this.thing, this.eye, this.seconds) = (thing, eye, seconds);
        Again();
    }

    /// Starts the way over from where it is now.
    public void Again() => (from, turned, t) = (thing.position, thing.rotation, 0);

    /// The body has moved by so much, and what it takes up with it.
    public void Along(Vector3 by) => from += by;

    public bool There => t >= 1;

    /// Undoes what is left of the view's pitch in Hold at this `upright`: what hangs is plumb however far down one looks.
    public Quaternion Plumb(float upright = 0) => Quaternion.Euler(-Mathf.DeltaAngle(0, eye.eulerAngles.x) * (1 - upright), 0, 0);

    /// `upright` 0 turns with the view, 1 stays level as a full cup does.
    public void Hold(float dt, Vector3 at, Quaternion turn, float upright = 0)
    {
        t = Mathf.Min(1, t + dt / seconds);
        var view = eye.eulerAngles;
        var frame = Quaternion.Euler(Mathf.DeltaAngle(0, view.x) * (1 - upright), view.y, 0);
        float now = Time.time * 14, shiver = 0.0035f * Warmth.Shiver;
        at += new Vector3(Mathf.PerlinNoise(now, 3) - 0.5f, Mathf.PerlinNoise(now, 17) - 0.5f, Mathf.PerlinNoise(now, 31) - 0.5f) * shiver + Vector3.up * (0.003f * Mathf.Sin(Time.time * 1.7f));
        float k = Mathf.SmoothStep(0, 1, t);
        thing.SetPositionAndRotation(Vector3.Lerp(from, eye.position + frame * at, k), Quaternion.Slerp(turned, frame * turn, k));
    }
}
