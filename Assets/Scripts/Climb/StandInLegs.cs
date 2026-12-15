using UnityEngine;

/// Plain legs and shoes on the wall until real ones exist. It only reads the sim, so deleting it breaks nothing. The arms are in Hands.
[DefaultExecutionOrder(61)]
[RequireComponent(typeof(Climber))]
public class StandInLegs : MonoBehaviour
{
    public Material sleeve, shoe;

    Climber climber;
    GameObject root;
    readonly Transform[] thigh = new Transform[2], shin = new Transform[2], shoes = new Transform[2];

    void Start() => Setup();
    void LateUpdate() => Draw();

    public void Setup()
    {
        climber = GetComponent<Climber>();
        root = new GameObject("Stand-in legs");
        for (int h = 0; h < 2; h++)
        {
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
            int side = h == 0 ? -1 : 1;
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
