using UnityEngine;

/// Cord twisted of two strands before the breast (Tools/handoff/making-hands.md 1): the right hand rolls the upper strand away, turns and catches the lower one, lays the first over it towards the body; the left goes on a centimetre and pinches there.
public class Twisting : Handwork
{
    public const float Thin = 0.0009f, Laid = 0.0062f; // a strand's radius; m in which two go once round each other: the finished hank too (Making.Cord)
    const float Wrap = 1.6f, Grows = 0.011f, Apart = 0.03f; // s a wrap; m of cord a wrap; between the fingertips
    const float Rolls = 0.44f, Catches = 0.63f, Over = 0.82f; // shares of a wrap
    const int Steps = 22, Sides = 5;

    /// One loose strand, its shape new every frame in the same arrays.
    class Strand
    {
        public Mesh mesh = new() { name = "Strand" };
        public readonly Vector3[] path = new Vector3[Steps + 1], at = new Vector3[(Steps + 1) * Sides], normals = new Vector3[(Steps + 1) * Sides];
        public Vector3 held; // where the right hand has it, or where it hangs by itself
        public float swing, speed;
    }

    readonly Transform frame, left, right;
    readonly Grip grip;
    readonly HandHold onLeft, onRight;
    readonly Strand[] strands = { new(), new() };
    readonly Mesh cord;
    readonly int[] cordSides;
    readonly Transform look;
    int shown;

    public Twisting(Making making, Camper camper) : base(making, camper)
    {
        frame = new GameObject("Cord in the making").transform;
        frame.SetParent(root, false);
        frame.position = View(0, -0.5f, 0.25f);
        Transform Finger(string name) { var t = new GameObject(name).transform; t.SetParent(frame, false); return t; }
        (left, right) = (Finger("Left fingertips"), Finger("Right fingertips"));
        grip = new Grip(frame, eye, 0.7f);
        onLeft = HandHold.Pinch(left, Vector3.zero, HandHold.Ahead(-1), HandHold.ThumbSide(-1));
        onRight = HandHold.Pinch(right, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        Material light = Skin(new Color(0.56f, 0.45f, 0.32f), 0.05f), dark = Skin(new Color(0.36f, 0.27f, 0.18f), 0.05f);
        for (int s = 0; s < 2; s++)
        {
            var strand = strands[s];
            var sides = new int[Steps * Sides * 6];
            for (int i = 0, n = 0; i < Steps; i++) for (int k = 0; k < Sides; k++)
            {
                int p = i * Sides + k, q = i * Sides + (k + 1) % Sides;
                (sides[n++], sides[n++], sides[n++], sides[n++], sides[n++], sides[n++]) = (p, q, p + Sides, q, q + Sides, p + Sides);
            }
            strand.mesh.MarkDynamic();
            strand.mesh.vertices = strand.at;
            strand.mesh.triangles = sides;
            strand.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 0.6f);
            Part("Strand", strand.mesh, s == 0 ? light : dark).SetParent(frame, false);
        }
        // What is done already: from the left fingertips back over the forefinger and down, let out a wrap at a time.
        const int along = 150;
        var both = new CombineInstance[2];
        for (int ply = 0; ply < 2; ply++)
        {
            var path = new Vector3[along + 1];
            for (int i = 0; i <= along; i++)
            {
                float m = i / (float)along * 0.13f, a = m / Laid * 2 * Mathf.PI + ply * Mathf.PI;
                path[i] = Done(m) + new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)) * (Thin * 0.95f);
            }
            both[ply] = new CombineInstance { mesh = Tube.Along(path, _ => Thin, Sides), transform = Matrix4x4.identity };
        }
        cord = new Mesh { name = "Cord" };
        cord.CombineMeshes(both, false, false);
        foreach (var b in both) Pot.Discard(b.mesh);
        cordSides = new[] { cord.GetTriangles(0).Length, cord.GetTriangles(1).Length };
        look = Part("Twisted cord", cord, light);
        look.GetComponent<MeshRenderer>().sharedMaterials = new[] { light, dark };
        look.SetParent(left, false);
        Reveal(0.012f);
    }

    static Vector3 Done(float m)
    {
        float over = Mathf.Min(m, 0.022f), hangs = Mathf.Max(0, m - 0.022f), bend = 0.012f * (1 - Mathf.Exp(-hangs / 0.012f));
        return new Vector3(-over - bend, 0.004f * Mathf.Sin(over / 0.022f * Mathf.PI) - (hangs - bend * 0.6f), 0.006f * over / 0.022f + 0.3f * bend); // behind the thumb, before the palm
    }

    void Reveal(float metres)
    {
        int rings = Mathf.Clamp(Mathf.RoundToInt(metres / 0.13f * 150), 1, 150);
        if (rings == shown) return;
        shown = rings;
        for (int k = 0; k < 2; k++) { var part = cord.GetSubMesh(k); part.indexCount = Mathf.Min(rings * Sides * 6, cordSides[k]); cord.SetSubMesh(k, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds); }
    }

    static readonly Vector3 Before = new(-0.01f, -0.015f, 0.31f); // from the eye, clear of the words below: 24 degrees down it was under the edge of the picture, which is narrower while one makes something

    public override void Show(float dt, float t, float length)
    {
        // At both ends of the work the hands are on their way up or down.
        grip.Hold(dt, Before + Vector3.down * (0.34f * Ease(length - 0.4f, length, t)), Quaternion.identity);
        float wraps = t / Wrap, p = wraps % 1;
        int n = (int)wraps;
        float roll = Ease(0, Rolls, p), caught = Ease(Rolls, Catches, p), over = Ease(Catches, Over, p), moves = Ease(Over, 1, p);
        // Rolled away between thumb and finger two and a half times, a little back each time; then the hand turns right over and back past where it was.
        float each = p < Rolls ? p / Rolls * 2.5f % 1 : 0, rolled = p < Rolls ? 20 * (each < 0.7f ? Mathf.SmoothStep(-0.5f, 0.5f, each / 0.7f) : Mathf.SmoothStep(0.5f, -0.5f, (each - 0.7f) / 0.3f)) * Mathf.Min(1, (Rolls - p) * 12) * Mathf.Min(1, p * 25) : 0;
        float turned = rolled + 48 * caught - 88 * over + 40 * moves;
        float x = Mathf.Lerp(Grows, 0, roll) + Grows * moves; // the left hand's way on, and the work drawn back while the strand is rolled
        float gap = p < Catches ? Mathf.Lerp(0.024f, Apart, roll) : 0, reach = p < Catches ? x + gap : Mathf.Lerp(Apart, Mathf.Lerp(0.022f, Grows + 0.024f, moves), over);
        left.localPosition = new Vector3(x, 0.0015f * Mathf.Sin(t * 2.1f), 0);
        right.localPosition = new Vector3(reach, 0.004f * Mathf.Sin(Mathf.PI * over) + 0.002f * caught * (1 - moves), -0.004f * over * (1 - moves));
        right.localRotation = Quaternion.AngleAxis(turned, Vector3.right);
        onLeft.Closed = 1 - 0.2f * Mathf.Sin(Mathf.PI * moves);
        onRight.Closed = 1 - 0.12f * Mathf.Sin(Mathf.PI * moves);
        (camper.Held[0], camper.Held[1]) = (onLeft, onRight);

        // Upper and lower change places with every wrap.
        Strand upper = strands[n % 2], lower = strands[1 - n % 2];
        Vector3 pinched = right.localPosition, hook = pinched + right.localRotation * new Vector3(0.01f, -0.02f, 0.008f), hangs = left.localPosition + new Vector3(0.011f, -0.013f, -0.001f);
        upper.held = Vector3.Lerp(pinched, hangs, moves);
        lower.held = Vector3.Lerp(Vector3.Lerp(hangs, hook, caught), pinched, moves);
        Swing(upper, turned, dt);
        Swing(lower, turned * caught, dt);
        Lay(upper, 0.17f, Mathf.Lerp(1, 0.25f, moves));
        Lay(lower, 0.2f, Mathf.Lerp(0.25f, 1, Mathf.Max(caught, moves)));
        Reveal(0.012f + Grows * (n + moves));
    }

    /// The free end comes after the hand that turns, and swings on a little.
    static void Swing(Strand s, float turned, float dt)
    {
        float to = turned * 0.0011f;
        s.speed += ((to - s.swing) * 60 - s.speed * 5) * dt;
        s.swing += s.speed * dt;
    }

    /// Taut from the left fingertips to where it is held, then `out` over the fingers and hanging down.
    void Lay(Strand s, float free, float outward)
    {
        Vector3 start = left.localPosition, way = (s.held - start).normalized;
        const int taut = 4;
        for (int i = 0; i <= Steps; i++)
        {
            if (i <= taut) { s.path[i] = Vector3.Lerp(start, s.held, i / (float)taut); continue; }
            float m = (i - taut) / (float)(Steps - taut), d = m * m * free, bend = Mathf.Lerp(0.017f, 0.02f, outward), ahead = bend * (1 - Mathf.Exp(-d / bend));
            m *= m; // closest together where it goes over the finger: as a curve, not a kink
            s.path[i] = s.held + way * ahead + Vector3.down * (d - ahead) + new Vector3(0.006f * Mathf.Sin(m * 5 + 1), 0, s.swing * m * m + 0.004f * Mathf.Sin(m * 7));
        }
        for (int i = 0; i <= Steps; i++)
        {
            var along = (s.path[Mathf.Min(Steps, i + 1)] - s.path[Mathf.Max(0, i - 1)]).normalized;
            var side = Vector3.Cross(along, Vector3.forward).normalized;
            var other = Vector3.Cross(along, side);
            for (int k = 0; k < Sides; k++)
            {
                float a = k * 2 * Mathf.PI / Sides;
                var normal = side * Mathf.Cos(a) + other * Mathf.Sin(a);
                (s.normals[i * Sides + k], s.at[i * Sides + k]) = (normal, s.path[i] + normal * (Thin * (i == Steps ? 0.3f : 1 + 0.15f * Mathf.Sin(i * 2.3f))));
            }
        }
        s.mesh.SetVertices(s.at);
        s.mesh.SetNormals(s.normals);
    }

    /// Making shows the hank itself.
    public override bool After(float dt, float t) => false;
}
