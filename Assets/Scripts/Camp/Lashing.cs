using UnityEngine;

/// The three green poles of the smoker tied together near their tips: the left hand has them in its fist, the right one winds the cord round and pulls each turn tight. Then they are spread a little, as they will stand.
public class Lashing : Handwork
{
    const int Turns = 9, Steps = 20, Sides = 6, Round = 14;
    const float Starts = 0.8f, Wide = 0.036f, Thin = 0.0027f, Pitch = 0.0062f; // s; m: of the poles together, of the cord, from turn to turn
    static readonly Vector3 Before = new(0.01f, 0.0f, 0.55f);

    readonly Transform frame, fingers, taut;
    readonly Transform[] poles = new Transform[3];
    readonly Grip grip;
    readonly HandHold onPoles, onCord;
    readonly Mesh wound;

    public Lashing(Making making, Camper camper) : base(making, camper)
    {
        frame = new GameObject("Poles").transform;
        frame.SetParent(root, false);
        frame.position = eye.TransformPoint(-0.1f, -0.7f, 0.4f);
        var bark = making.GetComponent<Rests>().strip.GetComponentInChildren<MeshRenderer>(true).sharedMaterials[0];
        var cord = Skin(new Color(0.56f, 0.45f, 0.32f), 0.05f);
        for (int i = 0; i < 3; i++)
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
        for (int i = 0; i < turns.Length; i++) turns[i] = At(i / (float)Steps);
        wound = Tube.Along(turns, _ => Thin, Sides);
        Part("Lashing", wound, cord).SetParent(frame, false);
        taut = Part("Taut cord", Tube.Along(new[] { Vector3.zero, Vector3.forward }, _ => Thin, Sides), cord);
        fingers = new GameObject("Cord in the fingers").transform;
        fingers.SetParent(root, false);
        var hangs = new Vector3[12];
        for (int i = 0; i < hangs.Length; i++) { float k = i / 11f; hangs[i] = new Vector3(0.022f * Mathf.Sin(k * 2.2f), 0.012f * Mathf.Sin(k * 5) - 0.2f * k * k, -0.01f * k); }
        Part("Loose cord", Tube.Along(hangs, _ => Thin, Sides), cord).SetParent(fingers, false);
        Bounce.On(root);
        grip = new Grip(frame, eye, 0.7f);
        onPoles = new HandHold(frame, new Vector3(0, -0.15f, 0), Vector3.up, new Vector3(-0.95f, 0.1f, -0.3f), 0.034f);
        onCord = HandHold.Pinch(fingers, Vector3.zero, HandHold.Ahead(1), HandHold.ThumbSide(1));
        Spread(0);
        Wind(0);
    }

    /// The cord after so many turns: away over the left, back before the eye from the right; over three poles it is no circle.
    static Vector3 At(float turns)
    {
        float a = -turns * 2 * Mathf.PI, r = Wide + Thin + 0.0025f * Mathf.Cos(3 * a + 1);
        return new Vector3(Mathf.Cos(a) * r, (turns - Turns / 2f) * Pitch + 0.001f * Mathf.Sin(turns * 9), Mathf.Sin(a) * r);
    }

    void Wind(float turns)
    {
        var part = wound.GetSubMesh(0);
        part.indexCount = Mathf.Clamp(Mathf.RoundToInt(turns * Steps), 1, Turns * Steps) * Sides * 6;
        wound.SetSubMesh(0, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    /// They lie round each other where they cross, and lean apart from there.
    void Spread(float wide)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = (100 + 120 * i) * Mathf.Deg2Rad;
            Vector3 out_ = new(Mathf.Cos(a), 0, Mathf.Sin(a)), side = Vector3.Cross(Vector3.up, out_);
            poles[i].SetLocalPositionAndRotation(out_ * 0.007f + side * 0.0165f, Quaternion.AngleAxis(4 + 13 * wide, side));
        }
    }

    public override void Show(float dt, float t, float length)
    {
        grip.Hold(dt, Before, Quaternion.identity, 0.3f);
        float n = Mathf.Clamp01((t - Starts) / (length - Starts - 0.2f)) * Turns, f = n % 1;
        // Quickly round behind, then a pull towards the right hand's side.
        float turns = Mathf.Min(Turns, (int)n + Ease(0, 0.68f, f)), pull = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.66f, 1, f));
        Wind(turns);
        var from = At(turns);
        float a = -turns * 2 * Mathf.PI - 0.25f;
        fingers.SetPositionAndRotation(frame.TransformPoint(Mathf.Cos(a) * (0.12f + 0.02f * pull), from.y + 0.015f - 0.02f * Mathf.Cos(a), Mathf.Sin(a) * 0.085f), frame.rotation);
        var start = frame.TransformPoint(from);
        taut.SetPositionAndRotation(start, Quaternion.LookRotation(fingers.position - start));
        taut.localScale = new Vector3(1, 1, (fingers.position - start).magnitude);
        (onPoles.Elbow, onCord.Elbow) = (eye.TransformDirection(-0.6f, -0.75f, -0.3f), eye.TransformDirection(0.65f, -0.65f, -0.4f));
        (camper.Held[0], camper.Held[1]) = (onPoles, onCord);
    }

    public override bool After(float dt, float t)
    {
        if (fingers.gameObject.activeSelf) { fingers.gameObject.SetActive(false); taut.gameObject.SetActive(false); Wind(Turns); }
        Spread(Ease(0.1f, 0.9f, t));
        grip.Hold(dt, Before + Vector3.up * 0.03f * Ease(0, 0.5f, t) + Vector3.down * 0.6f * Ease(1.7f, 2.2f, t), Quaternion.identity, 0.3f);
        onPoles.Closed = 1;
        camper.Held[0] = onPoles;
        return t < 2.2f;
    }
}
