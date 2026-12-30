using UnityEngine;

/// A fish cut into the cork of the float rod (Gear.Thing.Sign): its butt in the left hand from beneath, the thumb on top behind the cut; the knife as a pencil in the right, each line one slow pull, the blade off the cork only between two; then the right thumb rubs charcoal in.
/// From a film of lines cut into a spoon's handle (Tools/handoff/making-hands.md 5).
public class Engraving : Handwork
{
    const float Left = -0.1f; // m along the rod from the fish to the left hand, whose thumb ends 3 cm behind the tail
    const float Cuts = 0.7f, Pull = 0.02f, Slow = 2.5f, Rolls = -30; // share of the work with the knife; m a pull, and how much longer it takes than the way to the next line; degrees the rod is rolled towards the lap, where the thumb can lie on the mark
    const int Sides = Angler.LineSides;
    static readonly Vector3 Before = new(-0.06f, 0.02f, 0.33f), Point = new(0, 0.005f, 0.132f), Fingers = new(0, 0, 0.045f); // the mark from the eye, so far to the left that the fingers end where the words below begin; on the knife (make_carved.py)
    static readonly Quaternion Across = Quaternion.LookRotation(new Vector3(0.77f, 0.64f, 0), new Vector3(0, 0.35f, -0.94f)); // in the view's own axes: the rod up to the right, or the left wrist cannot come from beneath; the mark to the eye

    class Line { public Mesh mesh; public Vector3[] at; public bool back; public float from, to; public int pulls, faces; }

    readonly Transform frame, knife, rub;
    readonly Grip grip;
    readonly HandHold onRod, onKnife, onCork;
    readonly Line[] lines;
    readonly Material black;
    readonly Color cut;

    public static bool Can(Making making) => making.GetComponent<Angler>() is { carvedModels: not null } a && a.FloatRod;

    public Engraving(Making making, Camper camper) : base(making, camper)
    {
        frame = new GameObject("Rod across the hands").transform;
        frame.SetParent(root, false);
        frame.SetPositionAndRotation(View(-0.1f, -0.55f, 0.3f), Quaternion.Euler(0, eye.eulerAngles.y, 0) * Across);
        var rod = Object.Instantiate(angler.FloatRod, frame);
        rod.gameObject.SetActive(true);
        rod.transform.SetLocalPositionAndRotation(new Vector3(0, 0, -Angler.SignAt), Quaternion.identity);
        rod.Lay(z => new Vector3(0, 0, z));
        Bounce.On(rod);
        var strokes = angler.SignLines();
        black = new Material(angler.Fresh);
        cut = black.GetColor("_BaseColor");
        lines = new Line[strokes.Length];
        float all = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            var mesh = strokes[i];
            Part("Cut line", mesh, black).SetParent(frame, false);
            var verts = mesh.vertices;
            int rings = (verts.Length - 2 * (Sides + 1)) / Sides;
            var line = lines[i] = new Line { mesh = mesh, at = new Vector3[rings], faces = (rings - 1) * Sides * 6 };
            for (int r = 0; r < rings; r++) for (int s = 0; s < Sides; s++) line.at[r] += verts[r * Sides + s] / Sides;
            float far = 0;
            for (int r = 1; r < rings; r++) far += Vector3.Distance(line.at[r - 1], line.at[r]);
            line.back = line.at[^1].z < line.at[0].z; // always pulled towards the right hand
            line.pulls = Mathf.Max(1, Mathf.RoundToInt(far / Pull));
            line.from = all;
            line.to = all += 1 + line.pulls * Slow;
            Show(line, 0);
        }
        foreach (var line in lines) (line.from, line.to) = (line.from / all, line.to / all);

        knife = new GameObject("Knife").transform;
        knife.SetParent(frame, false);
        angler.CarvedPart("knife", knife, angler.carvedSkin);
        Bounce.On(knife);
        rub = new GameObject("Thumb with charcoal").transform;
        rub.SetParent(frame, false);
        grip = new Grip(frame, eye, 0.7f);
        Vector3 Local(Vector3 view) => Quaternion.Inverse(Across) * view;
        onRod = HandHold.Pinch(frame, new Vector3(0, 0, Left), Vector3.forward, new Vector3(-0.87f, 0.5f, 0), Grips.Cork); // the wrist bent by 45 degrees, 51 with the rod rolled
        // From where the wrist hardly bends (Tools/hands/twig_hold.py with Grips.Pencil): 9 to 21 degrees.
        onKnife = HandHold.Pinch(knife, Fingers, Vector3.forward, Quaternion.Inverse(Held) * Local(new Vector3(-0.09f, -0.76f, -0.64f)), Grips.Pencil);
        onCork = HandHold.Pinch(rub, Vector3.zero, Vector3.forward, Vector3.up, Grips.Pencil); // the cork between thumb and two fingers as the knife was, the thumb on the mark
        (onRod.Elbow, onKnife.Elbow, onCork.Elbow) = (Turned(-0.8f, -0.5f, -0.3f), Turned(0.55f, -0.6f, -0.6f), Turned(0.55f, -0.65f, -0.55f));
    }

    Vector3 Turned(float x, float y, float z) => Quaternion.Euler(0, eye.eulerAngles.y, 0) * new Vector3(x, y, z);

    /// The knife in the frame: down and to the left into the cork, its edge first on the way to the right.
    static readonly Quaternion Held = Quaternion.Inverse(Across) * Quaternion.LookRotation(new Vector3(-0.55f, -0.5f, 0.67f), new Vector3(-0.75f, 0.2f, -0.45f));
    static readonly Vector3 Home = Quaternion.Inverse(Across) * new Vector3(0.16f, -0.32f, -0.12f); // below the view, from the mark

    static Quaternion Rolled(float share) => Across * Quaternion.Euler(0, 0, Rolls * share);

    static void Show(Line line, float share)
    {
        int faces = Mathf.RoundToInt(share * (line.at.Length - 1)) * Sides * 6;
        var part = line.mesh.GetSubMesh(0);
        (part.indexStart, part.indexCount) = (line.back ? line.faces - faces : 0, faces);
        line.mesh.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    static Vector3 On(Line line, float share)
    {
        float r = (line.back ? 1 - share : share) * (line.at.Length - 1);
        int i = Mathf.Min((int)r, line.at.Length - 2);
        return Vector3.Lerp(line.at[i], line.at[i + 1], r - i);
    }

    public override void Show(float dt, float t, float length)
    {
        float cuts = Cuts * length, begins = 0.75f, k = Mathf.Clamp01((t - begins) / (cuts - begins));
        grip.Hold(dt, Before, Rolled(Ease(cuts + 0.1f, cuts + 0.8f, t)));
        int n = 0;
        while (n < lines.Length - 1 && k >= lines[n].to) n++;
        var line = lines[n];
        float pulled = Mathf.InverseLerp(line.from, line.to, k) * (1 + line.pulls * Slow) - 1, share = 0, clear = 0;
        if (pulled > 0)
        {
            // Each pull starts slowly, slips on and stops; the point stays in the cork between two.
            pulled /= Slow;
            float whole = Mathf.Min(Mathf.Floor(pulled), line.pulls - 1);
            share = (whole + Ease(0.12f, 0.85f, pulled - whole)) / line.pulls;
        }
        else clear = 0.007f * Mathf.Sin(Mathf.PI * -pulled);
        var at = pulled > 0 ? On(line, share) : Vector3.Lerp(n > 0 ? On(lines[n - 1], 1) : On(line, 0), On(line, 0), Ease(0, 1, 1 + pulled));
        for (int i = 0; i < lines.Length; i++) if (i == n || i == n - 1) Show(lines[i], i < n ? 1 : share);

        float comes = Ease(0, begins, t), goes = Ease(cuts, cuts + 0.45f, t);
        bool cutting = t < cuts + 0.45f;
        if (knife.gameObject.activeSelf != cutting) knife.gameObject.SetActive(cutting);
        if (cutting)
        {
            var turn = Held * Quaternion.Euler(3 * Mathf.Sin(n * 2.4f), 4 * Mathf.Sin(n * 1.7f + 1), 0); // no two lines from quite the same side
            // Lies over the cork a hair's breadth while it is moved, half a millimetre in it while it cuts.
            var point = at + new Vector3(at.x, at.y, 0).normalized * (clear - 0.0005f);
            point = Vector3.Lerp(point, Home, 1 - comes * (1 - goes));
            knife.SetLocalPositionAndRotation(point - turn * Point, turn);
        }
        // The whole hand goes to and fro over the fish, its thumb a little round the cork as well.
        float s = t - cuts - 0.45f, rubbed = Mathf.Clamp01((s - 0.45f) / (length - 0.4f - cuts - 0.9f)), there = Ease(0, 0.45f, s) * (1 - Ease(length - 0.35f, length, t));
        float along = 0.016f * Mathf.Cos(s * 2 * Mathf.PI / 0.62f), round = 16 * Mathf.Sin(s * 2 * Mathf.PI / 1.45f);
        rub.SetLocalPositionAndRotation(Vector3.Lerp(Home, new Vector3(0, 0, along), there), Quaternion.AngleAxis(round, Vector3.forward) * Quaternion.LookRotation(Vector3.back, Vector3.up));
        black.SetColor("_BaseColor", Color.Lerp(cut, angler.Coal.GetColor("_BaseColor"), Mathf.SmoothStep(0, 1, rubbed)));
        (camper.Held[0], camper.Held[1]) = (onRod, cutting ? onKnife : onCork);
    }

    /// Held a little nearer to be looked at, then put away.
    public override bool After(float dt, float t)
    {
        const float seen = 1.9f, end = 2.4f;
        grip.Hold(dt, Before + new Vector3(0.03f, 0.035f, -0.05f) * Ease(0, 0.6f, t) + new Vector3(-0.1f, -0.5f, 0) * Ease(seen, end, t), Rolled(1 - Ease(0, 0.6f, t) + 0.25f * Mathf.Sin(t * 2.2f)));
        camper.Held[0] = onRod;
        return t < end;
    }

    public override void Clear()
    {
        Pot.Discard(black);
        base.Clear();
    }
}
