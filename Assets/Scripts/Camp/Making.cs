using System.Collections.Generic;
using UnityEngine;

/// Some ten seconds of work by the camp fire on a piece of gear (Gear; Pouch begins it): held up in the left hand and rubbed with what is in the right, a stroke at a time.
/// The hands are those of tying a fly. Tab puts it down and the stuff back in the pouch.
public class Making : Chore
{
    const float Stroke = 1.1f, Long = 9 * Stroke, Seen = 2; // then it is held up a moment as it is now
    static readonly Quaternion Upright = Quaternion.LookRotation(HandHold.Ahead(-1), Vector3.up), Inside = Quaternion.Inverse(Upright);

    Angler angler;
    Pouch pouch;
    Transform thing, fingers;
    Grip grip;
    HandHold onThing, onStuff;
    Gear.Step step;
    float t = -1, wide, high; // the thing's half sizes
    bool hung, done;

    public override bool Busy => t >= 0;
    public override bool Fine => t >= 0;
    /// Out of the pouch until it is done; a save writes them back into it.
    public Food[] Holds => Busy && !done ? step.needs : new Food[0];
    void Awake() => (angler, pouch) = (GetComponent<Angler>(), GetComponent<Pouch>());

    public override string Offer(CampSpot spot) => t < 0 ? "" : done ? "" : step.does + "   Tab  그만두기";
    public override void Use(CampSpot spot) { }

    public void Begin(Gear.Step what)
    {
        if (!pouch) Awake();
        (step, t, done) = (what, 0, false);
        var lantern = GetComponent<Lantern>();
        thing = new GameObject("Gear in the hand").transform;
        thing.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        var look = new GameObject("Look").transform;
        look.SetParent(thing, false);
        hung = what.thing == Gear.Thing.Lantern;
        var size = Copy(hung ? lantern.lantern : what.thing == Gear.Thing.Float ? angler.FloatLook : angler.SpoolLook, look);
        // The spool is turned to show its front and the line wound on it; the float is seen as it will be.
        bool spool = what.thing is Gear.Thing.Line or Gear.Thing.Reel;
        var turn = Quaternion.Euler(0, spool ? 125 : 0, 0);
        if (spool)
        {
            Vector3 x = turn * Vector3.right, z = turn * Vector3.forward, e = size.extents;
            size = new Bounds(turn * size.center, 2 * new Vector3(Mathf.Abs(x.x) * e.x + Mathf.Abs(z.x) * e.z, e.y, Mathf.Abs(x.z) * e.x + Mathf.Abs(z.z) * e.z));
        }
        if (what.thing == Gear.Thing.Float) { look.localScale = Angler.Quill; size = new Bounds(Vector3.Scale(size.center, Angler.Quill), Vector3.Scale(size.size, Angler.Quill)); }
        (wide, high) = (size.extents.x, size.extents.y);
        // By its near edge between the fingertips, or hanging from them by its handle.
        look.localRotation = Inside * turn;
        look.localPosition = Inside * (hung ? new Vector3(0, -size.max.y, 0) : -size.center + new Vector3(size.extents.x, 0, 0));
        grip = new Grip(thing, eye, 0.7f);
        onThing = HandHold.Pinch(thing, Vector3.zero, Vector3.forward, Inside * HandHold.ThumbSide(-1));
        fingers = new GameObject("Stuff in the fingers").transform;
        var stuff = Instantiate(pouch.shapes[(int)step.needs[^1]], fingers).transform;
        stuff.SetLocalPositionAndRotation(Vector3.zero, Inside * Quaternion.Euler(0, -90, 0));
        stuff.localScale *= step.needs[^1] == Food.Twigs ? 0.35f : 0.8f;
        onStuff = HandHold.Pinch(fingers, Vector3.zero, Inside * HandHold.Ahead(1), Inside * HandHold.ThumbSide(1));
    }

    /// Only what is seen of it, in its own size and upright; returns how large it is.
    static Bounds Copy(Transform of, Transform into)
    {
        var all = new Bounds();
        bool any = false;
        var back = Matrix4x4.TRS(of.position, of.rotation, Vector3.one).inverse;
        // The light copies for far off lie in the same place and would flicker through.
        var group = of.GetComponentInParent<LODGroup>(true);
        if (!group) group = of.GetComponentInChildren<LODGroup>(true);
        var far = new HashSet<Renderer>();
        if (group) { var lods = group.GetLODs(); for (int i = 1; i < lods.Length; i++) far.UnionWith(lods[i].renderers); }
        foreach (var r in of.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || far.Contains(r) || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || !r.TryGetComponent<MeshFilter>(out var from) || !from.sharedMesh || r.TryGetComponent<LODGroup>(out _)) continue;
            var go = new GameObject(r.name);
            go.transform.SetParent(into, false);
            var at = back * r.transform.localToWorldMatrix;
            go.transform.localPosition = at.GetColumn(3);
            go.transform.localRotation = at.rotation;
            go.transform.localScale = at.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = from.sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
            foreach (var corner in new[] { from.sharedMesh.bounds.min, from.sharedMesh.bounds.max })
            {
                var p = at.MultiplyPoint3x4(corner);
                if (!any) (all, any) = (new Bounds(p, Vector3.zero), true); else all.Encapsulate(p);
            }
        }
        return all;
    }

    public override void Tick(float dt, Press press)
    {
        if (t < 0) return;
        t += dt;
        if (press.pouch) { End(); return; }
        // Turned a little after each stroke, so that it is rubbed all round.
        grip.Hold(dt, hung ? new Vector3(-0.06f, 0.15f, 0.48f) : new Vector3(-0.05f, -0.035f, 0.36f), Upright);
        if (t >= Long && !done) { done = true; Gear.Made(step.thing); Hint.Say(step.done); }
        int n = (int)(Mathf.Min(t, Long - 0.01f) / Stroke);
        float f = Mathf.Min(t, Long - 0.01f) / Stroke - n, down = Ease(0.1f, 0.6f, f), off = Mathf.Sin(Mathf.PI * Ease(0.6f, 1, f)); // down along it, then back up clear of it
        var view = Quaternion.Euler(0, eye.eulerAngles.y, 0);
        var middle = thing.position + (hung ? Vector3.down * (1.35f * high) : eye.right * wide);
        float side = 0.35f * Mathf.Sin(n * 2.4f), reach = Mathf.Max(0.004f, wide * (hung ? 0.8f : 1));
        float along = Mathf.Lerp(1, -1, f < 0.6f ? down : 1 - Ease(0.6f, 1, f)) * Mathf.Max(0.008f, Mathf.Min(high * 0.6f, 0.035f));
        fingers.SetPositionAndRotation(middle + view * new Vector3(reach + 0.008f + 0.02f * off, along, -0.3f * reach + side * 0.01f), thing.rotation);
        camper.Held[0] = onThing;
        fingers.gameObject.SetActive(!done);
        if (!done) camper.Held[1] = onStuff;
        if (t > Long + Seen) End();
    }

    void End()
    {
        t = -1;
        Pot.Discard(thing.gameObject);
        Pot.Discard(fingers.gameObject);
        if (!done) foreach (var f in step.needs) pouch.Put(f);
    }
}
