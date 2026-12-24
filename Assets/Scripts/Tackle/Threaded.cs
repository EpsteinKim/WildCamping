using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// A bait bent along a line: threaded round a hook, its free ends hanging. Its meshes are copies, to be cleared away with it.
public class Threaded
{
    const int Points = BaitLine.Points;
    public readonly float Long;
    readonly Transform shape;
    readonly List<(Mesh mesh, Matrix4x4 back, Vector3[] rest, Vector3[] normals, Vector3[] at, Vector3[] out_)> parts = new();
    readonly Vector2[] middle = new Vector2[Points]; // of its rings, which are not in a straight line
    readonly float from;

    /// `stiff`: keeps its own form, and is only ever laid along a straight line.
    public Threaded(Transform shape, bool stiff = false)
    {
        this.shape = shape;
        float low = float.MaxValue, high = float.MinValue;
        foreach (var filter in shape.GetComponentsInChildren<MeshFilter>())
        {
            var mesh = Object.Instantiate(filter.sharedMesh);
            mesh.MarkDynamic();
            filter.sharedMesh = mesh;
            var to = shape.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Vector3[] rest = mesh.vertices, normals = mesh.normals;
            for (int i = 0; i < rest.Length; i++)
            {
                (rest[i], normals[i]) = (to.MultiplyPoint3x4(rest[i]), to.MultiplyVector(normals[i]).normalized);
                (low, high) = (Mathf.Min(low, rest[i].z), Mathf.Max(high, rest[i].z));
            }
            parts.Add((mesh, to.inverse, rest, normals, new Vector3[rest.Length], new Vector3[rest.Length]));
        }
        (from, Long) = (low, Mathf.Max(0.001f, high - low));
        var counts = new int[Points];
        foreach (var part in parts) foreach (var v in part.rest) { int k = Mathf.RoundToInt((v.z - from) / Long * (Points - 1)); middle[k] += (Vector2)v; counts[k]++; }
        for (int k = 0; k < Points; k++) middle[k] = counts[k] > 0 ? middle[k] / counts[k] : k > 0 ? middle[k - 1] : Vector2.zero;
        if (!stiff) return;
        var centre = Vector2.zero;
        int all = 0;
        foreach (var part in parts) foreach (var v in part.rest) { centre += (Vector2)v; all++; }
        System.Array.Fill(middle, centre / Mathf.Max(1, all));
    }

    /// `line` has Points places in the shape's own space, evenly along the bait; `up`: where its back is.
    public void Lay(Vector3[] line, Vector3? up = null)
    {
        var turns = new Quaternion[Points];
        var turn = Quaternion.LookRotation(line[1] - line[0], up ?? Vector3.up);
        for (int k = 0; k < Points; k++) turns[k] = turn = Quaternion.FromToRotation(turn * Vector3.forward, line[Mathf.Min(k + 1, Points - 1)] - line[Mathf.Max(k - 1, 0)]) * turn;
        foreach (var (mesh, back, rest, normals, at, out_) in parts)
        {
            for (int i = 0; i < rest.Length; i++)
            {
                float u = (rest[i].z - from) / Long * (Points - 1);
                int k = Mathf.Clamp((int)u, 0, Points - 2);
                var bent = Quaternion.Slerp(turns[k], turns[k + 1], u - k);
                at[i] = back.MultiplyPoint3x4(Vector3.LerpUnclamped(line[k], line[k + 1], u - k) + bent * ((Vector2)rest[i] - Vector2.Lerp(middle[k], middle[k + 1], u - k)));
                out_[i] = back.MultiplyVector(bent * normals[i]);
            }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertices(at, 0, at.Length, quiet);
            mesh.SetNormals(out_, 0, out_.Length, quiet);
            mesh.RecalculateBounds(quiet);
        }
    }

    public void Clear()
    {
        foreach (var part in parts) if (Application.isPlaying) Object.Destroy(part.mesh); else Object.DestroyImmediate(part.mesh);
        if (shape) Pot.Discard(shape.gameObject);
    }
}
