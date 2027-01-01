using UnityEngine;

/// The three green poles of the smoker, or two stakes of the wall of logs, tied together near their tips: the left hand has them in its fist, the right one winds the cord round and pulls each turn tight. Then they are spread a little, as they will stand.
public class Lashing : Handwork
{
    const int Turns = 9, Steps = 80, Sides = 4, Round = 14;
    const float Starts = 0.8f, Wide = 0.036f, Thin = 0.0027f, Pitch = 0.0062f, Lay = 0.021f; // s; m: of the poles together, of the cord, from turn to turn, in which its two strands go once round each other
    static readonly Vector3 Before = new(0.01f, 0.0f, 0.55f);

    readonly Transform frame, fingers, taut;
    readonly Transform[] poles;
    readonly Grip grip;
    readonly HandHold onPoles, onCord;
    readonly Mesh[] wound = new Mesh[2];

    public Lashing(Making making, Camper camper, int many = 3) : base(making, camper)
    {
        poles = new Transform[many];
        frame = new GameObject("Poles").transform;
        frame.SetParent(root, false);
        frame.position = eye.TransformPoint(-0.1f, -0.7f, 0.4f);
        var bark = making.GetComponent<Rests>().strip.GetComponentInChildren<MeshRenderer>(true).sharedMaterials[0];
        var (cord, dark) = (Skin(new Color(0.34f, 0.25f, 0.165f), 0.05f), Skin(new Color(0.2f, 0.145f, 0.095f), 0.05f)); // hair from two animals, and the soot of the hands: as pale as on the hank it was new string
        for (int i = 0; i < many; i++)
        {
            const int along = 30;
            var path = new Vector3[along + 1];
            for (int k = 0; k <= along; k++) { float y = Mathf.Lerp(-0.6f, 0.27f + 0.05f * i, k / (float)along); path[k] = new Vector3(0.0035f * Mathf.Sin(y * 13 + i * 2), y, 0.0035f * Mathf.Sin(y * 10 + i * 3)); }
            var mesh = Tube.Along(path, k => Mathf.Lerp(0.0185f, 0.0125f, k) * (1 + 0.03f * Mathf.Sin(k * 47 + i)), Round);
            var uv = new Vector2[mesh.vertexCount]; // there and back round it, without a seam
            for (int k = 0; k < (along + 1) * Round; k++) uv[k] = new Vector2(0.6f * Mathf.Abs(2 * (k % Round) / (float)Round - 1), 1.65f * 0.87f * (k / Round) / along);
            mesh.uv = uv;
            mesh.RecalculateTangents();
            poles[i] = Part("Pole", mesh, bark);
            poles[i].SetParent(frame, false);
        }
        var turns = new Vector3[Turns * Steps + 1];
        for (int ply = 0; ply < 2; ply++)
        {
            for (int i = 0; i < turns.Length; i++)
            {
                float n = i / (float)Steps, a = n * 2 * Mathf.PI * Wide / Lay * 2 * Mathf.PI + ply * Mathf.PI;
                Vector3 way = (At(n + 0.01f) - At(n - 0.01f)).normalized, side = Vector3.Cross(way, Vector3.up).normalized;
                turns[i] = At(n) + (side * Mathf.Cos(a) + Vector3.Cross(way, side) * Mathf.Sin(a)) * Thin * 0.5f;
            }
            float worn = ply * 2;
            wound[ply] = Tube.Along(turns, k => Thin * (0.58f + 0.09f * Mathf.Sin(k * 61 + worn)), Sides);
            Part("Lashing", wound[ply], ply == 0 ? cord : dark).SetParent(frame, false);
        }
        taut = Part("Taut cord", Tube.Along(new[] { Vector3.zero, Vector3.forward }, _ => Thin, Sides), cord);
        fingers = new GameObject("Cord in the fingers").transform;
        fingers.SetParent(root, false);
        var hangs = new Vector3[12];
        for (int i = 0; i < hangs.Length; i++) { float k = i / 11f; hangs[i] = new Vector3(0.022f * Mathf.Sin(k * 2.2f), 0.012f * Mathf.Sin(k * 5) - 0.2f * k * k, -0.01f * k); }
        Part("Loose cord", Tube.Along(hangs, _ => Thin, Sides), cord).SetParent(fingers, false);
        Bounce.On(root);
        grip = new Grip(frame, eye, 0.7f);
        onPoles = new HandHold(frame, new Vector3(0, -0.19f, 0), Vector3.up, new Vector3(-0.95f, 0.1f, -0.3f), 0.034f);
        onCord = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        Spread(0);
        Wind(0);
    }

    /// The cord after so many turns: away over the left, back before the eye from the right; over three poles it is no circle.
    Vector3 At(float turns)
    {
        bool two = poles.Length == 2;
        float a = -turns * 2 * Mathf.PI, r = Wide + Thin + (two ? 0 : 0.0025f * Mathf.Cos(3 * a + 1)) + 0.0009f * Mathf.Sin(turns * 2.9f);
        // No hand lays them evenly: some lie close, here and there one climbs onto its neighbour.
        return new Vector3(Mathf.Cos(a) * r, (turns - Turns / 2f) * Pitch + 0.0016f * Mathf.Sin(turns * 2.3f) + 0.0013f * Mathf.Sin(turns * 9), Mathf.Sin(a) * (two ? r - 0.0155f : r));
    }

    void Wind(float turns)
    {
        foreach (var ply in wound)
        {
            var part = ply.GetSubMesh(0);
            part.indexCount = Mathf.Clamp(Mathf.RoundToInt(turns * Steps), 1, Turns * Steps) * Sides * 6;
            ply.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }
    }

    /// They lie round each other where they cross, and lean apart from there.
    void Spread(float wide)
    {
        for (int i = 0; i < poles.Length; i++)
        {
            float a = (poles.Length == 2 ? 90 + 180 * i : 100 + 120 * i) * Mathf.Deg2Rad;
            Vector3 out_ = new(Mathf.Cos(a), 0, Mathf.Sin(a)), side = Vector3.Cross(Vector3.up, out_);
            poles[i].SetLocalPositionAndRotation(out_ * 0.007f + side * 0.0165f, Quaternion.AngleAxis(4 + 13 * wide, side));
        }
    }

    public override void Show(float dt, float t, float length)
    {
        grip.Hold(dt, Before, Quaternion.identity, 0.3f);
        float n = Mathf.Clamp01((t - Starts) / (length - Starts - 0.2f)) * Turns, f = n % 1;
        // Quickly across before the eye, low and clear of the lashing; slowly round behind it, where the cord is laid close; then a pull towards the right hand's side.
        float turns = Mathf.Min(Turns, (int)n + (f < 0.2f ? 0.5f * Mathf.Pow(f / 0.2f, 1.5f) : 1 - 0.5f * Mathf.Pow(1 - Mathf.InverseLerp(0.2f, 0.72f, f), 1.6f))), pull = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.7f, 1, f));
        Wind(turns);
        var from = At(turns);
        float a = -turns * 2 * Mathf.PI - 0.25f;
        float before = Mathf.Max(0, -Mathf.Sin(a));
        fingers.SetPositionAndRotation(frame.TransformPoint(Mathf.Cos(a) * (0.12f + 0.02f * pull), from.y + 0.015f - 0.02f * Mathf.Cos(a) - 0.085f * before, Mathf.Sin(a) * (0.085f + 0.035f * before)), frame.rotation);
        var start = frame.TransformPoint(from);
        taut.SetPositionAndRotation(start, Quaternion.LookRotation(fingers.position - start));
        taut.localScale = new Vector3(1, 1, (fingers.position - start).magnitude);
        (onPoles.Elbow, onCord.Elbow) = (eye.TransformDirection(-0.6f, -0.75f, -0.3f), eye.TransformDirection(0.65f, -0.65f, -0.4f));
        (camper.Held[0], camper.Held[1]) = (onPoles, onCord);
    }

    public override bool After(float dt, float t)
    {
        if (fingers.gameObject.activeSelf) { fingers.gameObject.SetActive(false); taut.gameObject.SetActive(false); Wind(Turns); }
        if (poles.Length == 3) Spread(Ease(0.1f, 0.9f, t));
        grip.Hold(dt, Before + Vector3.up * 0.03f * Ease(0, 0.5f, t) + Vector3.down * 0.6f * Ease(1.7f, 2.2f, t), Quaternion.identity, 0.3f);
        onPoles.Closed = 1;
        camper.Held[0] = onPoles;
        return t < 2.2f;
    }
}
