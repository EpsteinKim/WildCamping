using UnityEngine;
using UnityEngine.Rendering;

/// A fly on its hook while it is tied: the thread builds the body from the bend towards the eye, the wings stand up, the hackle opens fibre by fibre.
/// Works on a copy of the finished fly's mesh (Tools/make_tackle.py), in that model's measures: eye at the origin, shank 11 mm along -z.
public class Dressed
{
    public const float Bend = -0.0104f, Wing = -0.0034f;
    readonly Mesh mesh;
    readonly Matrix4x4 back;
    readonly Vector3[] rest, now;
    readonly byte[] part; // 0 hook, 1 body, 2 wing, 3 hackle
    /// The wing of the moth and of the caddis lies back and is tied in last, over a hackle wound along the whole body; the larva is humped and has no hackle but the down under its belly.
    readonly bool laid, humped;

    public Dressed(Transform look, GameObject models, float shade)
    {
        (laid, humped) = (Laid(shade), shade == Hatches.Larva);
        var filter = look.GetComponentInChildren<MeshFilter>();
        mesh = Object.Instantiate(filter.sharedMesh);
        mesh.MarkDynamic();
        filter.sharedMesh = mesh;
        var to = look.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        back = to.inverse;
        rest = mesh.vertices;
        now = new Vector3[rest.Length];
        part = new byte[rest.Length];
        for (int i = 0; i < rest.Length; i++) rest[i] = to.MultiplyPoint3x4(rest[i]);
        var names = models.transform.Find(filter.name.Split('(')[0]).GetComponent<MeshRenderer>().sharedMaterials;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            string name = names[sub].name;
            foreach (int i in mesh.GetIndices(sub))
                part[i] = name switch { "steel" => 0, "wing" or "hair" => 2, "feather" when (laid ? Around(rest[i]) > 0.0018f : humped ? rest[i].y < Middle(rest[i].z) - 0.0014f : rest[i].z > -0.0045f && Around(rest[i]) > 0.0011f) => 3, _ => 1 };
        }
    }

    public static bool Laid(float shade) => shade is Hatches.Moth or Hatches.Caddis;
    /// How high the shank runs, so far from the eye (make_tackle.py).
    public float Middle(float z) => humped ? 0.0019f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(-z / 0.011f)) : 0;
    static float Around(Vector3 v) => new Vector2(v.x, v.y - 0.0004f).magnitude;

    /// `wound`: how far along the shank the thread has come (z). `wing` and `hackle` 0 to 1.
    public void Show(float wound, float wing, float hackle)
    {
        var root = new Vector3(0, 0.001f, Wing);
        var lying = Quaternion.Euler(laid ? 0 : -80 * (1 - wing), 0, 0); // tied in along the shank, then stood up
        for (int i = 0; i < rest.Length; i++)
        {
            var v = rest[i];
            if (part[i] == 1 && v.z > wound) v = new Vector3(0, Middle(wound), wound); // inside the wire
            else if (part[i] == 2) v = wing > 0 ? root + lying * (v - root) : new Vector3(0, 0, Wing);
            else if (part[i] == 3)
            {
                float order = laid || humped ? Mathf.InverseLerp(Bend, Wing, v.z) : 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(v.y - 0.0004f, v.x) * 3);
                v = Vector3.Lerp(new Vector3(0, Middle(v.z), laid || humped ? v.z : Wing), v, Mathf.Clamp01(hackle * 2 - order));
            }
            now[i] = back.MultiplyPoint3x4(v);
        }
        const MeshUpdateFlags quiet = MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontValidateIndices;
        mesh.SetVertices(now, 0, now.Length, quiet);
    }

    public void Clear() { if (Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh); }
}
