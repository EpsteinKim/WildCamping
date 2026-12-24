using UnityEngine;

/// The climber's own body on the wall, below the arms: a jacket gathered under a belt, trousers from Tools/make_trousers.py, whose folds follow the bend of the knee, over plain shoes. It only reads the sim, so deleting it breaks nothing. The arms are in Hands.
[DefaultExecutionOrder(61)]
[RequireComponent(typeof(Climber))]
public class StandInLegs : MonoBehaviour
{
    public GameObject left, right, trunk;
    public Material trousers, shoe, jacket, belt;

    const float Thigh = 0.45f, Shin = 0.44f;
    static readonly float[] Bent = { 0, 45, 90, 118 }; // the shapes of the cloth, bend_45 and on

    Climber climber;
    GameObject root;
    Transform body;
    readonly SkinnedMeshRenderer[] cloth = new SkinnedMeshRenderer[2];
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], shoes = new Transform[2];
    Quaternion thighRest, shinRest;

    void Start() => Setup();
    void LateUpdate() => Draw();

    public void Setup()
    {
        climber = GetComponent<Climber>();
        if (!left) return; // a world saved before there were trousers
        root = new GameObject("Stand-in legs");
        for (int h = 0; h < 2; h++)
        {
            var leg = Instantiate(h == 0 ? left : right, root.transform, false);
            cloth[h] = leg.GetComponentInChildren<SkinnedMeshRenderer>();
            cloth[h].sharedMaterial = trousers;
            cloth[h].updateWhenOffscreen = true; // its box is that of the straight leg
            foreach (var t in leg.GetComponentsInChildren<Transform>())
                if (t.name == "thigh") (thigh[h], thighRest) = (t, t.rotation);
                else if (t.name == "shin") (shin[h], shinRest) = (t, t.rotation);
            shoes[h] = Part(Tube(0.046f, 0.036f, 0.19f, 0.8f), shoe);
        }
        body = Instantiate(trunk, root.transform, false).transform;
        foreach (var r in body.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = r.name == "belt" ? belt : jacket;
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
        if (!root) return;
        root.SetActive(climber.Climbing);
        if (!climber.Climbing) return;
        // The chest keeps behind the eye, or it would hide the feet.
        var spine = Vector3.up * 0.38f + climber.Sim.Out * Mathf.Max(-0.1f, Vector3.Dot(climber.Sim.Eye - climber.Sim.Hips, climber.Sim.Out) + 0.05f);
        body.SetPositionAndRotation(climber.Sim.Hips, Quaternion.LookRotation(Vector3.ProjectOnPlane(-climber.Sim.Out, spine), spine));
        for (int h = 0; h < 2; h++)
        {
            int side = h == 0 ? -1 : 1;
            var sim = climber.Sim;
            Vector3 hip = sim.Hip(2 + h, sim.Hips), sole = sim.LimbAt(2 + h);
            var normal = sim.Limbs[2 + h].On ? sim.Limbs[2 + h].Hold.Normal : Vector3.up;
            var toe = Vector3.ProjectOnPlane(-sim.Out + sim.Right * (side * 0.35f) + Vector3.up * 0.1f, normal).normalized;
            // The ball of the foot is on the hold, the heel hangs behind it.
            var heel = sole - toe * 0.13f + normal * 0.038f;
            shoes[h].SetPositionAndRotation(heel, Quaternion.LookRotation(toe, normal));
            var ankle = heel + toe * 0.02f + normal * 0.05f;
            var hint = sim.Out * 0.5f + sim.Right * side + Vector3.up * 0.3f;
            var knee = HandShape.Middle(hip, ankle, Thigh, Shin, hint);
            var front = Vector3.ProjectOnPlane(hint, ankle - hip); // where the kneecap looks
            Hang(thigh[h], thighRest, hip, knee, front);
            Hang(shin[h], shinRest, knee, ankle, front);
            float bend = Vector3.Angle(knee - hip, ankle - knee);
            for (int i = 1; i < Bent.Length; i++)
                cloth[h].SetBlendShapeWeight(i - 1, 100 * (bend < Bent[i] || i == Bent.Length - 1 ? Mathf.InverseLerp(Bent[i - 1], Bent[i], bend) : Mathf.InverseLerp(Bent[i + 1], Bent[i], bend)));
        }
    }

    /// The model hangs down with its kneecap forward.
    static void Hang(Transform bone, Quaternion rest, Vector3 from, Vector3 to, Vector3 front)
    {
        Vector3 up = (from - to).normalized;
        bone.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(front, up), up) * rest);
    }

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
