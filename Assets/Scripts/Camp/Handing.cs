using System;
using UnityEngine;

/// The free hand takes a small thing between its fingers and lets it fall somewhere, or brings it to the mouth. The body leans over with it; what is still too far is tossed there.
public class Handing
{
    const float Takes = 0.28f, Over = 0.82f, Back = 1.2f;

    Transform fingers, source, thing;
    HandHold hold;
    GameObject shape;
    Vector3 from, speed; // `from`: in the view
    Vector3? to;
    Action then;
    float t = -1, size, leaned = 1, gone = 1; // the last two: how far body and hand had come when it was given up

    public bool Busy => t >= 0;
    /// It goes somewhere, not to the mouth.
    public bool Away => to != null;

    /// `source` is the one that lies there to be taken, or null for one that comes up from below. `to` is null for the mouth. `then` comes when it is there.
    public void Begin(Transform eye, GameObject shape, float size, Transform source, Vector3? to, Action then)
    {
        if (!fingers)
        {
            fingers = new GameObject("Handed").transform;
            hold = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        }
        (this.shape, this.size, this.source, this.to, this.then) = (shape, size, source, to, then);
        leaned = gone = 1;
        (from, t) = source ? (eye.InverseTransformPoint(source.position), 0) : (new Vector3(0.3f, -0.6f, 0.25f), Takes);
        if (!source) Take(eye.rotation);
    }

    void Take(Quaternion turn)
    {
        thing = UnityEngine.Object.Instantiate(shape, fingers).transform;
        thing.localPosition = Vector3.zero;
        thing.rotation = source ? source.rotation : turn * Quaternion.Euler(0, 40, 0);
        thing.localScale = Vector3.one * size;
        Bounce.On(thing);
        if (source) source.gameObject.SetActive(false);
    }

    static float Ease(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
    static float Leans(float t) => Ease(Takes / 2, Over - 0.1f, t);
    static float Goes(float t) => Ease(Takes, Over - 0.06f, t);

    /// Given up before it has left the fingers: it lies where it lay, and body and hand go back from where they are. Left as they were, the view stayed bent over the pot.
    public void Cancel()
    {
        if (t < 0 || t >= Over) return;
        if (thing) Pot.Discard(thing.gameObject);
        if (source) source.gameObject.SetActive(true);
        (leaned, gone) = (Leans(t), Goes(t));
        (thing, t) = (null, Over);
    }

    public void Tick(float dt, Camper camper, Transform eye)
    {
        if (t < 0) return;
        float before = t;
        t += dt;
        var over = eye.TransformPoint(0.02f, -0.115f, 0.24f);
        if (to is { } there)
        {
            // A hand's breadth and a half above it, or as near as body and arm go.
            const float most = Hands.Grasp - 0.05f;
            over = there + Vector3.up * 0.16f;
            if (!camper.Seated)
            {
                var stands = camper.transform.position + Vector3.up * Camper.Standing;
                var way = over - (Hands.Shoulder(eye, 1) - eye.position + stands);
                var lean = Vector3.ClampMagnitude(way.normalized * Mathf.Max(0, way.magnitude - most), 0.75f) * (leaned * Leans(t) * (1 - Ease(Over + 0.05f, Back, t)));
                eye.position = stands + lean;
            }
            var shoulder = Hands.Shoulder(eye, 1);
            over = shoulder + Vector3.ClampMagnitude(over - shoulder, most);
        }
        float go = gone * Goes(t);
        fingers.SetPositionAndRotation(Vector3.Lerp(eye.TransformPoint(from), over, go) + Vector3.up * (0.05f * Mathf.Sin(Mathf.PI * go)), eye.rotation * Quaternion.Euler(to == null ? 0 : 40 * go, 0, 0));
        hold.Closed = (source ? Ease(0, Takes, t) : 1) * (1 - Ease(Over, Back, t));
        if (t < Back) camper.Held[1] = hold;
        if (before < Takes && t >= Takes) Take(eye.rotation);
        if (thing && t >= Over)
        {
            if (before < Over)
            {
                thing.SetParent(null, true);
                if (to is { } goal)
                {
                    var way = goal - thing.position;
                    float time = 0.2f + 0.35f * new Vector2(way.x, way.z).magnitude;
                    speed = way / time - 0.5f * time * Physics.gravity;
                }
            }
            thing.position += speed * dt + 0.5f * dt * dt * Physics.gravity;
            speed += Physics.gravity * dt;
            if (to == null || thing.position.y <= to.Value.y)
            {
                Pot.Discard(thing.gameObject);
                thing = null;
                then();
            }
        }
        if (t >= Back && !thing) t = -1;
    }
}
