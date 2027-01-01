using System.Collections.Generic;
using UnityEngine;

/// The willow trap growing in the hands, of the trap's own mesh (Tools/make_trap.py): the rods go into the plaited rim a third at a time and stand apart, then five pairs of withies are laid round them from the mouth to the tail and draw them in, last the tail is tied.
/// The faces are put in the order of the work once, so that what is there already is only a longer or shorter part of them.
public class Weaving : Handwork
{
    public static readonly Vector3 Before = new(-0.33f, -0.42f, 0.66f); // from the eye, as Trap.Present shows it when it is done
    public static readonly Quaternion Across = Quaternion.Euler(0, 90, 0);
    const float Long = 0.7f, Full = 0.12f; // m: of the trap, as in make_trap.py
    const float Rods = 0.33f, Bands = 0.9f; // shares of the work: the rods are in; the last withy is round
    const int Kinds = 5;

    readonly Transform frame, fingers, withy;
    readonly Grip grip;
    readonly HandHold onRim, onTail, onStuff;
    readonly Mesh mesh;
    readonly Vector3[] whole, now;
    readonly Vector2[] outward; // of a point of a rod, from the trap's axis
    readonly float[] order; // of a point of a rod, 0 to 1 as its rod comes; below 0 for all else
    readonly int first, rods, cord; // indices: what is there from the start, the rods, the cord of the tail
    readonly int[] band;
    readonly float[] at; // where the bands lie
    readonly Trap trap;
    readonly float axis; // its middle over the ground
    float drawn = -1, came = -1;

    static GameObject Shape => Resources.Load<GameObject>("trap");
    public static bool Can => Shape && Near(Shape) is { sharedMesh: { isReadable: true } };
    static MeshFilter Near(GameObject shape) => System.Array.Find(shape.GetComponentsInChildren<MeshFilter>(true), f => f.name.Contains("LOD0"));

    /// What is the same each time it is woven: the faces in the order of the work, and which point belongs to what. Worked out while the world comes up (Trap), or its first frame took a tenth of a second.
    class Order
    {
        public readonly Mesh mesh;
        public readonly Vector3[] whole;
        public readonly Vector2[] outward; // of a point of a rod, from the trap's axis
        public readonly float[] order; // of a point of a rod, 0 to 1 as its rod comes; below 0 for all else
        public readonly int first, rods, cord; // indices: what is there from the start, the rods, the cord of the tail
        public readonly int[] band = new int[Kinds];
        public readonly float[] at = new float[Kinds]; // where the bands lie
        public readonly float axis; // its middle over the ground

        public Order()
        {
            var near = Near(Shape);
            var upright = near.transform == Shape.transform ? Matrix4x4.Scale(near.transform.lossyScale) : Shape.transform.worldToLocalMatrix * near.transform.localToWorldMatrix;
            mesh = Object.Instantiate(near.sharedMesh);
            mesh.name = "Trap in the making";
            mesh.MarkDynamic();
            whole = System.Array.ConvertAll(mesh.vertices, v => upright.MultiplyPoint3x4(v));
            var all = new Bounds(whole[0], Vector3.zero);
            foreach (var v in whole) all.Encapsulate(v);
            axis = all.center.y; // what stands furthest out is the rim and the withies, alike on all sides
            (outward, order) = (new Vector2[whole.Length], new float[whole.Length]);
            System.Array.Fill(order, -1);
            var faces = mesh.triangles;

            var (Root, size) = Parts(whole, faces);

            bool Rod(Bounds b) => b.size.z > 0.5f && b.size.x < 0.15f && b.size.y < 0.15f;
            bool Ring(Bounds b) => b.size.z < 0.03f && b.min.z > 0.02f;
            for (int k = 0; k < Kinds; k++) at[k] = 0.06f + (Long * 0.86f - 0.06f) * k / (Kinds - 1);
            // From over the top down behind, under, and up before the eye, which looks along -x.
            var starts = new Dictionary<int, (float z, float turn)>();
            for (int i = 0; i < whole.Length; i++)
            {
                int r = Root(i);
                outward[i] = new Vector2(whole[i].x, whole[i].y - axis).normalized;
                if (Rod(size[r]) && (!starts.TryGetValue(r, out var s) || whole[i].z < s.z)) starts[r] = (whole[i].z, Mathf.Repeat(Mathf.Atan2(outward[i].y, outward[i].x) * Mathf.Rad2Deg - 60, 360) / 360);
            }
            // A rod moves as a whole where it is round: each of its points by itself, it swelled at the thin end.
            var rings = new Dictionary<(int, int), Vector2>();
            (int, int) Ringed(int i) { int r = Root(i); return (r, Mathf.RoundToInt(whole[i].z / size[r].max.z * 10)); } // ten steps to a rod
            for (int i = 0; i < whole.Length; i++)
                if (starts.TryGetValue(Root(i), out var s))
                {
                    order[i] = s.turn;
                    rings.TryGetValue(Ringed(i), out var sum);
                    rings[Ringed(i)] = sum + new Vector2(whole[i].x, whole[i].y - axis);
                }
            for (int i = 0; i < whole.Length; i++) if (order[i] >= 0) outward[i] = rings[Ringed(i)].normalized;

            var body = new List<(float key, int face)>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                var b = size[Root(faces[i])];
                var middle = (whole[faces[i]] + whole[faces[i + 1]] + whole[faces[i + 2]]) / 3;
                float round = Mathf.Repeat(Mathf.Atan2(middle.y - axis, middle.x) * Mathf.Rad2Deg + 70, 360) / 360;
                if (Rod(b)) { body.Add((1 + order[faces[i]], i)); rods++; }
                else if (b.size.z > 0.5f) continue; // the dark lining that stands for the gaps from afar: so near one looks through between the rods, by night at the fire
                else if (!Ring(b)) { body.Add((0, i)); first++; }
                else if (b.min.z > 0.64f) { body.Add((20 + middle.z * 10 + round * 0.01f, i)); cord++; }
                else { int k = Mathf.Clamp(Mathf.RoundToInt((b.center.z - at[0]) / (at[1] - at[0])), 0, Kinds - 1); body.Add((3 + 2 * k + round, i)); band[k]++; }
            }
            body.Sort();
            (first, rods, cord) = (first * 3, rods * 3, cord * 3);
            for (int k = 0; k < Kinds; k++) band[k] *= 3;
            var sides = new int[body.Count * 3];
            for (int i = 0; i < body.Count; i++) for (int k = 0; k < 3; k++) sides[i * 3 + k] = faces[body[i].face + k];
            mesh.subMeshCount = 1;
            mesh.SetTriangles(sides, 0);
            mesh.normals = System.Array.ConvertAll(mesh.normals, n => upright.MultiplyVector(n).normalized);
            mesh.vertices = whole;
            mesh.bounds = new Bounds(new Vector3(0, axis, 0.45f), new Vector3(0.7f, 0.7f, 1.3f));
        }
    }
    static Order known;
    static Order Known => known != null && known.mesh ? known : known = new Order();
    public static void Ready() { if (Can) _ = Known; }

    /// Which corners hang together, those in one place being one, and how large each such part is.
    internal static (System.Func<int, int> root, Dictionary<int, Bounds> size) Parts(Vector3[] whole, int[] faces)
    {
        var (same, parent) = (new Dictionary<Vector3Int, int>(), new int[whole.Length]);
        int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        for (int i = 0; i < whole.Length; i++)
        {
            var key = Vector3Int.RoundToInt(whole[i] * 20000);
            parent[i] = same.TryGetValue(key, out int had) ? had : same[key] = i;
        }
        for (int i = 0; i < faces.Length; i += 3) { parent[Root(faces[i])] = Root(faces[i + 1]); parent[Root(faces[i + 2])] = Root(faces[i + 1]); }
        var size = new Dictionary<int, Bounds>();
        for (int i = 0; i < whole.Length; i++) { int r = Root(i); if (size.TryGetValue(r, out var b)) { b.Encapsulate(whole[i]); size[r] = b; } else size[r] = new Bounds(whole[i], Vector3.zero); }
        return (Root, size);
    }

    public Weaving(Making making, Camper camper) : base(making, camper)
    {
        var o = Known;
        mesh = Object.Instantiate(o.mesh);
        mesh.MarkDynamic();
        (whole, outward, order, band, at, axis, first, rods, cord) = (o.whole, o.outward, o.order, o.band, o.at, o.axis, o.first, o.rods, o.cord);
        now = (Vector3[])whole.Clone();
        trap = making.GetComponent<Trap>();
        var willow = trap.Willow;
        frame = Part("Trap in the making", mesh, willow);
        frame.position = eye.TransformPoint(-0.2f, -0.8f, 0.4f);
        withy = Part("Withy", Tube.Along(new[] { Vector3.back * 0.02f, Vector3.forward * 0.09f, new Vector3(0.012f, 0, 0.2f) }, k => 0.0027f - 0.0012f * k, 5), willow);
        fingers = new GameObject("Withy in the fingers").transform;
        fingers.SetParent(root, false);
        Bounce.On(root);
        grip = new Grip(frame, eye, 0.7f);
        // The left fist round the rim where it is nearest, its fingers in the mouth; at the end the right palm comes under the body before the tail.
        (onRim, onTail) = (new HandHold(frame, new Vector3(axis, axis, 0.006f), Vector3.up, new Vector3(0.3f, 0, -1), 0.009f) { Tucked = true }, new HandHold(frame, new Vector3(0, 0.008f, 0.46f), Vector3.left, true) { Tucked = true });
        onStuff = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        Reveal(0, 0, 0, 0);
    }

    static float Radius(float z)
    {
        float k = Mathf.Clamp01(z / Long);
        return Full * (0.94f + 0.08f * Mathf.Sin(Mathf.PI * Mathf.Min(1, k / 0.6f))) * (1 - 0.86f * Mathf.Pow(Mathf.Max(0, (k - 0.62f) / 0.38f), 1.3f));
    }
    /// Past the last withy, which lies at `bound`, the rods stand as they will: straight on and apart.
    static float Out(float z, float bound) => Mathf.SmoothStep(0, 1, (z - bound) / 0.12f) * (Radius(bound) + 0.13f * (z - bound) - Radius(z));

    /// So many of the rods, bands and turns of cord, and the rods drawn in up to `bound`.
    void Reveal(float rod, float bands, float tied, float bound)
    {
        int count = first + Whole(rods * Mathf.Clamp01(rod));
        for (int k = 0; k < Kinds; k++) count += Whole(band[k] * Mathf.Clamp01(bands - k));
        count += Whole(cord * tied);
        var part = mesh.GetSubMesh(0);
        if (part.indexCount != count) { part.indexCount = count; mesh.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds); }
        if (bound == drawn && rod == came) return;
        (drawn, came) = (bound, rod);
        for (int i = 0; i < whole.Length; i++)
        {
            if (order[i] < 0) continue;
            var p = whole[i];
            float slid = 0.2f * (1 - Mathf.SmoothStep(0, 1, (rod - order[i]) / 0.12f)), z = p.z + slid, off = Out(z, bound) + (slid > 0 ? Radius(z) - Radius(p.z) : 0);
            now[i] = new Vector3(p.x + outward[i].x * off, p.y + outward[i].y * off, z);
        }
        mesh.SetVertices(now, 0, now.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);

        static int Whole(float n) => (int)(n / 3) * 3;
    }

    /// On the outside of the trap so far along, `turn` degrees up from before the eye, `off` clear of it.
    Vector3 On(float z, float turn, float off)
    {
        float r = Radius(z) + Out(z, drawn) + off, a = turn * Mathf.Deg2Rad;
        return frame.TransformPoint(Mathf.Cos(a) * r, axis + Mathf.Sin(a) * r, z);
    }

    public override void Show(float dt, float t, float length)
    {
        grip.Hold(dt, Before, Across, 0.5f);
        float u = t / length;
        Vector3 place, ahead;
        if (u < Rods)
        {
            // Three handfuls: behind, below, before; each pushed into the rim from the far end.
            float n = Mathf.Min(u / Rods * 3, 2.999f), f = n % 1, k = (int)n;
            Reveal((k + Ease(0.15f, 0.75f, f)) / 3 * 1.13f, 0, 0, 0);
            float push = Ease(0.1f, 0.75f, f), back = Ease(0.78f, 1, f);
            place = On(Mathf.Lerp(0.62f, 0.5f, push) + 0.12f * back, Mathf.Lerp(k == 0 ? 70 : k == 1 ? -50 : -35, k == 0 ? 95 : k == 1 ? -75 : 30, push), 0.008f + 0.05f * back);
            ahead = -frame.forward;
        }
        else if (u < Bands)
        {
            float n = (u - Rods) / (Bands - Rods) * Kinds, f = n % 1;
            int k = Mathf.Min((int)n, Kinds - 1);
            float round = Ease(0.15f, 0.72f, f), over = Ease(0.72f, 1, f);
            Reveal(2, k + 0.45f * round + 0.55f * Ease(0.7f, 0.9f, f), 0, Mathf.Lerp(k == 0 ? 0 : at[k - 1], at[k], Ease(0, 0.3f, f)));
            float turn = Mathf.Lerp(-65, 85, round); // up before the eye; behind it is laid while the hand comes back for the next
            place = On(Mathf.Lerp(at[k], at[Mathf.Min(k + 1, Kinds - 1)], over), Mathf.Lerp(turn, -65, over), 0.006f + 0.06f * Mathf.Sin(Mathf.PI * over));
            float a = turn * Mathf.Deg2Rad;
            ahead = frame.TransformDirection(-Mathf.Sin(a), Mathf.Cos(a), 0);
        }
        else
        {
            float f = Mathf.InverseLerp(Bands, 1, u);
            Reveal(2, Kinds, Ease(0.25f, 0.9f, f), Mathf.Lerp(at[Kinds - 1], Long + 0.1f, Ease(0, 0.4f, f)));
            float a = 40 * Mathf.Sin(f * 15);
            place = On(Long - 0.014f, a, 0.006f);
            ahead = frame.TransformDirection(0, 1, 0);
        }
        // The withy lies on the trap where it is held, and its loose end stands off towards the eye.
        fingers.SetPositionAndRotation(place, Quaternion.Euler(0, eye.eulerAngles.y, 0));
        withy.SetPositionAndRotation(place, Quaternion.LookRotation(ahead - eye.forward * 0.35f, eye.right));
        (camper.Held[0], camper.Held[1]) = (onRim, onStuff);
    }

    /// Held up in both hands for a moment, still without its lining; then the real one lies by the fire (Trap.Present).
    public override bool After(float dt, float t)
    {
        if (fingers.gameObject.activeSelf)
        {
            fingers.gameObject.SetActive(false); withy.gameObject.SetActive(false);
            trap.Aside(true);
            Reveal(2, Kinds, 1, Long + 0.1f);
        }
        grip.Hold(dt, Before + Vector3.down * (0.5f * Ease(Trap.Woven, Trap.Woven + 0.4f, t)), Across, 0.5f);
        (camper.Held[0], camper.Held[1]) = (onRim, onTail);
        return t <= Trap.Woven + 0.4f;
    }

    public override void Clear() { trap.Aside(false); base.Clear(); }
}
