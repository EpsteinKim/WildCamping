using UnityEngine;

/// Plain arms, hands and legs until the real ones exist. It only reads Climber.Hands and the sim, so deleting it breaks nothing.
[DefaultExecutionOrder(61)]
[RequireComponent(typeof(Climber))]
public class StandInBody : MonoBehaviour
{
    public Material skin, sleeve, shoe;

    Climber climber;
    GameObject root;
    readonly Transform[,,] fingers = new Transform[2, 5, 3];
    readonly Transform[] palms = new Transform[2], upper = new Transform[2], fore = new Transform[2], wrists = new Transform[2], thigh = new Transform[2], shin = new Transform[2], shoes = new Transform[2];
    static readonly Vector3[] joints = new Vector3[4];
    static readonly Quaternion[] turns = new Quaternion[3];

    void Start() => Setup();
    void LateUpdate() => Draw();

    public void Setup()
    {
        climber = GetComponent<Climber>();
        root = new GameObject("Stand-in body");
        for (int h = 0; h < 2; h++)
        {
            for (int f = 0; f < 5; f++)
                for (int j = 0; j < 3; j++)
                {
                    float r = HandShape.Radius[f], thick = r * (1.08f - j * 0.06f), thin = r * (1.02f - j * 0.08f);
                    fingers[h, f, j] = Part(Tube(thick, thin, HandShape.Lengths[f, j], 1), skin);
                }
            palms[h] = Part(Palm(), skin);
            wrists[h] = Part(Tube(0.026f, 0.029f, 0.05f, 0.72f), skin);
            fore[h] = Part(Tube(0.046f, 0.034f, HandShape.Forearm - 0.03f, 0.9f), sleeve);
            upper[h] = Part(Tube(0.056f, 0.047f, HandShape.UpperArm, 1), sleeve);
            thigh[h] = Part(Tube(0.085f, 0.06f, 0.44f, 1), sleeve);
            shin[h] = Part(Tube(0.058f, 0.042f, 0.43f, 1), sleeve);
            shoes[h] = Part(Tube(0.046f, 0.036f, 0.19f, 0.8f), shoe);
        }
        root.SetActive(false);
    }

    Transform Part(Mesh mesh, Material look)
    {
        var go = new GameObject("part", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = look;
        return go.transform;
    }

    public void Draw()
    {
        root.SetActive(climber.Climbing);
        if (!climber.Climbing) return;
        for (int h = 0; h < 2; h++)
        {
            var pose = climber.Hands[h];
            int side = h == 0 ? -1 : 1;
            palms[h].SetPositionAndRotation(pose.Wrist, pose.Rotation);
            for (int f = 0; f < 5; f++)
            {
                HandShape.Finger(pose, side, f, joints, turns);
                for (int j = 0; j < 3; j++) fingers[h, f, j].SetPositionAndRotation(joints[j], turns[j]);
            }
            var back = pose.Rotation * Vector3.up;
            Span(upper[h], pose.Shoulder, pose.Elbow, back);
            Span(fore[h], pose.Elbow, pose.Wrist, back);
            var arm = (pose.Elbow - pose.Wrist).normalized;
            wrists[h].SetPositionAndRotation(pose.Wrist + arm * 0.045f, Quaternion.LookRotation(-arm, back));

            var sim = climber.Sim;
            Vector3 hip = sim.Hip(2 + h, sim.Hips), sole = sim.LimbAt(2 + h);
            var normal = sim.Limbs[2 + h].On ? sim.Limbs[2 + h].Hold.Normal : Vector3.up;
            var toe = Vector3.ProjectOnPlane(-sim.Out + sim.Right * (side * 0.35f) + Vector3.up * 0.1f, normal).normalized;
            // The ball of the foot is on the hold, the heel hangs behind it.
            var heel = sole - toe * 0.13f + normal * 0.038f;
            shoes[h].SetPositionAndRotation(heel, Quaternion.LookRotation(toe, normal));
            var ankle = heel + toe * 0.02f + normal * 0.05f;
            var knee = HandShape.Middle(hip, ankle, 0.45f, 0.44f, sim.Out * 0.5f + sim.Right * side + Vector3.up * 0.3f);
            Span(thigh[h], hip, knee, sim.Out);
            Span(shin[h], knee, ankle, sim.Out);
        }
    }

    static void Span(Transform bone, Vector3 from, Vector3 to, Vector3 up) => bone.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, up));

    /// A round tapering bone along z with rounded ends; `flat` squeezes it along y.
    static Mesh Tube(float start, float end, float length, float flat)
    {
        const int rings = 14, sides = 14;
        return Skin(rings, sides, (t, a) =>
        {
            // The first and last quarter of the rings make the round caps.
            float cap = t < 0.3f ? 1 - t / 0.3f : t > 0.7f ? (t - 0.7f) / 0.3f : 0, along = Mathf.InverseLerp(0.3f, 0.7f, t);
            float r = Mathf.Lerp(start, end, along), angle = cap * Mathf.PI / 2, z = along * length + (t < 0.5f ? -1 : 1) * Mathf.Sin(angle) * r;
            r *= Mathf.Cos(angle);
            return new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * flat, z);
        });
    }

    /// A soft box, wider at the knuckles than at the wrist.
    static Mesh Palm() => Skin(20, 24, (t, a) =>
    {
        float z = Mathf.Lerp(-0.012f, 0.098f, t), end = Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(t * 2 - 1), 6), 1 / 3f);
        float wide = Mathf.Lerp(0.028f, 0.042f, Mathf.SmoothStep(0, 1, t * 1.6f)) * end, thick = Mathf.Lerp(0.016f, HandShape.PalmThick, t) * end;
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.7f) * wide, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.8f) * thick, z);
    });

    static Mesh Skin(int rings, int sides, System.Func<float, float, Vector3> at)
    {
        var v = new Vector3[rings * sides];
        var tris = new int[(rings - 1) * sides * 6];
        for (int r = 0, n = 0; r < rings; r++)
            for (int s = 0; s < sides; s++)
            {
                v[r * sides + s] = at(r / (rings - 1f), s * Mathf.PI * 2 / sides);
                if (r == rings - 1) continue;
                int a = r * sides + s, b = r * sides + (s + 1) % sides;
                tris[n++] = a; tris[n++] = b; tris[n++] = a + sides; tris[n++] = b; tris[n++] = b + sides; tris[n++] = a + sides;
            }
        var mesh = new Mesh { vertices = v, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
