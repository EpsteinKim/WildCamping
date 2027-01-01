using System.Collections.Generic;
using UnityEngine;

/// The disgorger cut from a twig with the bench knife: two long slices off each half, turned over between them, twice as deep the second time; then the edge is set on the end and pressed in, and the wood parts.
/// The hands, the knife and the curls are those of Whittling: the blade comes across from the right and is pushed away from the left hand.
public class Paring : Handwork
{
    static readonly Quaternion Away = Quaternion.LookRotation(new Vector3(0.3f, 0.72f, 0.62f), Vector3.up); // as in Whittling, in the eye's axes
    static readonly Vector3 Blade = new Vector3(-0.85f, 0.45f, 0.1f).normalized, Work = new(0.005f, -0.02f, 0.49f);
    static readonly Vector3 Edge = new(0, -0.01f, 0.097f); // on the knife
    static readonly Vector3 Near = new(0, 0.015f, -0.09f); // the end is brought up to the eyes to be split
    const float Hand = 0.242f, Long = 0.335f, Cut = 0.142f, Half = Cut / 2, Soft = 0.006f, Bark = 0.0006f; // m from the end: the left hand, the twig, how far it is cut; a slice; over which it bites; the bark
    const int Strokes = 8, Around = 20, Rings = 110;
    const float Comes_ = 0.5f, Cuts = 0.72f; // s until the knife is there; share of the work before the split

    readonly Transform frame, turned, knife;
    readonly Grip grip;
    readonly HandHold onTwig, onKnife;
    readonly Shavings shavings;
    readonly Mesh wood, bark;
    readonly Vector3[] green, greenOut, at, out_, barkAt;
    readonly int[] barkSides;
    readonly List<int> left = new();
    readonly Vector3 parts; // the blade at the split, in the eye's axes: turned away from the eye as far as the hand still lies beside the wood, so that one sees the gap open
    readonly float faces, splits, shows; // degrees the twig is rolled so that its first side meets the knife, and so that its flat stands along the blade, and so that it is turned to the eye
    float roll, drawn = -1, parted = -1;
    int gone = -1;

    public Paring(Making making, Camper camper) : base(making, camper)
    {
        shavings = making.GetComponent<Shavings>();
        frame = new GameObject("Twig in the fist").transform;
        frame.SetParent(root, false);
        frame.position = eye.TransformPoint(-0.2f, -0.5f, 0.3f);
        turned = new GameObject("Turned").transform;
        turned.SetParent(frame, false);
        wood = Angler.Split(Angler.Green);
        (green, greenOut) = (wood.vertices, wood.normals);
        (at, out_) = ((Vector3[])green.Clone(), (Vector3[])greenOut.Clone());
        Part("Wood", wood, angler.StickWood).SetParent(turned, false);
        bark = Rind();
        (barkAt, barkSides) = (bark.vertices, bark.triangles);
        Part("Bark", bark, making.GetComponent<Rests>().strip.GetComponentInChildren<MeshRenderer>(true).sharedMaterials[0]).SetParent(turned, false);
        Part("Butt", Tube.Along(new[] { new Vector3(0, 0, 0.002f - Long), new Vector3(0, 0, -Long) }, _ => 0.0102f, Around), angler.StickWood).SetParent(turned, false);
        knife = new GameObject("Knife").transform;
        knife.SetParent(root, false);
        angler.CarvedPart("knife", knife, angler.carvedSkin);
        Bounce.On(root);
        Vector3 along = Away * Vector3.forward, up = Away * Vector3.up;
        parts = Vector3.Slerp(Vector3.ProjectOnPlane(Blade, along).normalized, Vector3.ProjectOnPlane(Vector3.forward, along).normalized, 0.6f);
        (faces, splits) = (Vector3.SignedAngle(up, Vector3.Cross(Blade, along), along), Vector3.SignedAngle(up, parts, along));
        shows = Vector3.SignedAngle(up, Vector3.ProjectOnPlane(Vector3.forward, along), along);
        roll = faces;
        grip = new Grip(frame, eye, 0.7f);
        onTwig = HandHold.Pinch(frame, new Vector3(0, 0, -Hand), Vector3.forward, Quaternion.Inverse(Away) * new Vector3(0, 0.3f, -1), Grips.Wood);
        onKnife = HandHold.Pinch(knife, new Vector3(0, 0, -0.008f), Vector3.forward, Vector3.up, Grips.Knife);
        var right = onKnife.Pose(1);
        (right.Thumb, right.Bend[0, 1], right.Bend[0, 2]) = (new Vector3(0.469f, -0.255f, 0.846f), 4, 12); // along the back of the blade (Whittling)
    }

    /// As thick as the stick needs it, and thicker where the hand holds it.
    static float Thick(float far) => Mathf.Lerp(Angler.Green + Bark, 0.0101f, Ease(Cut + 0.004f, Cut + 0.06f, far)) * (1 + 0.03f * Mathf.Sin(far * 60));

    static Mesh Rind()
    {
        var (verts, uv, sides) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
        for (int i = 0; i <= Rings; i++)
            for (int k = 0; k <= Around; k++)
            {
                float far = Long * i / Rings, a = k % Around * 2 * Mathf.PI / Around, r = Thick(far);
                verts.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -far));
                uv.Add(new Vector2(0.6f * k / Around, 1.65f * far)); // as large as on the strip of bark
                if (i == Rings || k == Around) continue;
                int p = i * (Around + 1) + k, q = p + Around + 1;
                sides.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q });
            }
        var mesh = new Mesh { name = "Bark" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetTriangles(sides, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        return mesh;
    }

    // A stroke: which side, which half of the length, whether the first or the second time over it.
    static float From(int m) => m % 4 < 2 ? Half : Cut;
    static float Bites(float x) => Mathf.SmoothStep(0, 1, x / Soft);
    /// How much is off a side so far from the end, 0 to 1: of the strokes before `m` all, of `m` itself what lies behind the blade.
    static float Off(int side, float far, int m, float blade)
    {
        float off = 0;
        for (int i = side; i <= m && i < Strokes; i += 2)
        {
            float to = Mathf.Max(From(i) - Half, i == m ? blade : 0);
            off += 0.5f * Bites(From(i) - far) * (to <= 0 ? 1 : Bites(far - to + Soft));
        }
        return Mathf.Min(1, off);
    }
    /// From the middle to the cut face.
    static float High(float far, float off) => Mathf.Lerp(Angler.Green + Bark, Mathf.Lerp(0.0007f, 0.0017f, Mathf.Sqrt(Mathf.Clamp01(far / Angler.ForkDeep))), off);

    void Shape(int m, float blade, float split)
    {
        if (m == gone && Mathf.Abs(blade - drawn) < 0.0005f && Mathf.Abs(split - parted) < 0.005f) return;
        (gone, drawn, parted) = (m, blade, split);
        float far = -1, top = 0, low = 0, open = 0;
        for (int i = 0; i < green.Length; i++)
        {
            var p = green[i];
            if (-p.z != far)
            {
                far = -p.z;
                (top, low) = (High(far, Off(0, far, m, blade)), High(far, Off(1, far, m, blade)));
                open = split > 0 ? Angler.ForkHalf * split * Mathf.Pow(Mathf.Max(0, 1 - far / (Angler.ForkDeep * split)), 0.8f) : 0;
            }
            bool flat = p.y > top || p.y < -low;
            float side = i < green.Length / 2 ? -1 : 1, seam = green[i - i % Angler.StickRing].x; // the two halves (Angler.Split), and where they meet: the twig is not quite straight
            at[i] = new Vector3(seam + side * Mathf.Max(side * (p.x - seam), open), Mathf.Clamp(p.y, -low, top), p.z);
            out_[i] = flat ? new Vector3(0, Mathf.Sign(p.y), 0) : greenOut[i];
        }
        wood.SetVertices(at);
        wood.SetNormals(out_);
        left.Clear();
        for (int i = 0; i < barkSides.Length; i += 3)
        {
            bool on = true;
            for (int k = 0; k < 3 && on; k++)
            {
                var p = barkAt[barkSides[i + k]];
                float off = -p.z < Cut ? Off(p.y > 0 ? 0 : 1, -p.z, m, blade) : 0;
                on = off < 0.02f || Mathf.Abs(p.y) < High(-p.z, off);
            }
            if (on) for (int k = 0; k < 3; k++) left.Add(barkSides[i + k]);
        }
        bark.SetTriangles(left, 0, false);
    }

    public override void Show(float dt, float t, float length)
    {
        float stroke = (Cuts * length - Comes_) / Strokes, s = (t - Comes_) / stroke;
        int m = Mathf.Clamp((int)s, 0, Strokes);
        bool slices = s < Strokes;
        float f = slices ? Mathf.Max(0, s - m) : 0, u = Mathf.Clamp01((t - Cuts * length) / ((1 - Cuts) * length - 0.1f));
        // It bites slowly, gathers way and slips out; then back over the wood to where the next one begins.
        float push = Mathf.Pow(Mathf.InverseLerp(0.1f, 0.58f, f), 1.6f), back = Ease(0.66f, 1, f);
        float begins = From(m), ends = begins - Half, blade = Mathf.Lerp(begins, ends - (ends > 0 ? 0 : 0.006f), push);
        float press = Ease(0.34f, 0.72f, u);
        Shape(m, slices ? f < 0.6f ? blade : ends - (ends > 0 ? 0 : 0.006f) : 0, press);

        int next = m + (f > 0.64f ? 1 : 0);
        float want = next >= Strokes ? splits : faces + 180 * (next % 2);
        roll += Mathf.DeltaAngle(roll, want) * (1 - Mathf.Exp(-11 * dt));
        turned.localRotation = Quaternion.Euler(0, 0, roll);
        float loose = Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(roll, want)) / 40);
        var hand = onTwig.Pose(-1);
        for (int i = 0; i < 5; i++) hand.Bend[i, 0] = Grips.Wood.Bend[i, 0] - (i == 0 ? 5 : 8) * loose;
        onTwig.Elbow = eye.TransformDirection(new Vector3(-0.45f, -0.85f, -0.45f));
        onKnife.Elbow = eye.TransformDirection(new Vector3(0.55f, -0.75f, -0.4f));
        grip.Hold(dt, Work + Away * Vector3.forward * (slices ? 0.7f * (begins - Half / 2) : 0.01f) + Near * Ease(0, 0.3f, u), Away);

        Vector3 along = frame.forward, across = eye.TransformDirection(Blade), off = Vector3.Cross(across, along).normalized, edge;
        Quaternion turn;
        float leave = 1 - Ease(0, Comes_, t);
        if (slices)
        {
            float there = Mathf.Lerp(blade, From(Mathf.Min(m + 1, Strokes - 1)), back);
            float deep = High(there, f < 0.62f ? Off(m % 2, there + Soft * 0.5f, m, there) : Off(m % 2, there, m, 0));
            float clear = f < 0.1f ? 0.004f * (1 - f / 0.1f) : 0.004f * back + 0.016f * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.58f, 1, f));
            turn = Quaternion.LookRotation(Quaternion.AngleAxis(6 * Mathf.Sin(m * 2.4f) + 7 * push * (1 - back), off) * across, -(along * 0.93f - off * 0.37f));
            edge = frame.position - along * there + off * (deep + clear);
            if (s > 0 && shavings) shavings.Cut(edge, turn * Vector3.up, turn * Vector3.right * Mathf.Sign(Vector3.Dot(turn * Vector3.right, off)), f);
        }
        else
        {
            // Across the end, its edge towards the hand, which is a good way down; rocked a little as the wood gives.
            var flat = Vector3.ProjectOnPlane(eye.TransformDirection(parts), along).normalized;
            turn = Quaternion.AngleAxis(3 * Mathf.Sin(press * 9) * press * (1 - Ease(0.72f, 0.8f, u)), flat) * Quaternion.LookRotation(flat, along);
            edge = frame.position + along * (0.03f * (1 - Ease(0, 0.3f, u)) - Angler.ForkDeep * press + 0.04f * Ease(0.76f, 0.94f, u));
            leave = Mathf.Max(leave, Ease(0.86f, 1, u));
        }
        edge += (eye.right * 0.12f - eye.up * 0.25f) * leave;
        // From the last slice to the end of the twig the wrist turns over, clear of the wood.
        float over = slices ? 1 : Ease(0, 0.28f, u);
        if (slices) last = (turn, eye.InverseTransformPoint(edge));
        else if (over < 1) (turn, edge) = (Quaternion.Slerp(last.turn, turn, over), Vector3.Lerp(eye.TransformPoint(last.edge), edge, over) + (off + eye.right).normalized * 0.05f * Mathf.Sin(Mathf.PI * over));
        knife.SetPositionAndRotation(edge - turn * Edge, turn);
        (camper.Held[0], camper.Held[1]) = (onTwig, onKnife);
    }
    (Quaternion turn, Vector3 edge) last;

    /// Put down, and the stick comes up by itself (Making).
    public override bool After(float dt, float t)
    {
        if (knife.gameObject.activeSelf) knife.gameObject.SetActive(false);
        // First a look at the fork, close by and its flat to the eye.
        roll += Mathf.DeltaAngle(roll, shows) * (1 - Mathf.Exp(-9 * dt));
        turned.localRotation = Quaternion.Euler(0, 0, roll);
        grip.Hold(dt, Work + Near + new Vector3(-0.035f, 0.035f, -0.11f) * Ease(0, 0.4f, t) + new Vector3(-0.1f, -0.5f, 0) * Ease(1.1f, 1.55f, t), Away);
        camper.Held[0] = onTwig;
        return t < 1.55f;
    }
}
