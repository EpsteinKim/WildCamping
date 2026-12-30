using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// Draws the terrain's tree list: real objects near the camera, one merged mesh of cards per cell further away.
/// The GPU drawer walks its whole list whenever any renderer in the game changes, so that list has to stay short.
public class Trees : MonoBehaviour
{
    public Terrain ground;
    public GameObject[] looks;
    /// For each look that is a tree: its card, and the same card without wind for the merged cells.
    public Mesh[] cards;
    public Material[] farSkins;

    /// In a TreeInstance's lightmap colour, which nothing draws: a block at the foot of a fan, seen from across the meadow.
    public const byte Block = 4;

    const float Cell = 64, Near = 330, Keep = 370;
    const int PerFrame = 40;

    class Patch
    {
        public readonly List<int> trees = new();
        public GameObject far, near;
        public int made;
        public Vector2 mid;
    }

    readonly Dictionary<Vector2Int, Patch> patches = new();
    TreeInstance[] trees;
    Vector3 origin, size;

    void Awake() => Build();

    void Update() => Follow(Camera.main.transform.position, PerFrame);

    /// For pictures in the editor: everything around the camera at once.
    public void Spawn()
    {
        if (patches.Count == 0) Build();
        Follow(Camera.main.transform.position, int.MaxValue);
    }

    void Build()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var data = ground.terrainData;
        origin = ground.transform.position;
        size = data.size;
        trees = data.treeInstances;
        for (int i = 0; i < trees.Length; i++)
        {
            var key = new Vector2Int((int)(trees[i].position.x * size.x / Cell), (int)(trees[i].position.z * size.z / Cell));
            if (!patches.TryGetValue(key, out var patch))
                patches[key] = patch = new Patch { mid = new Vector2(origin.x + (key.x + 0.5f) * Cell, origin.z + (key.y + 0.5f) * Cell) };
            patch.trees.Add(i);
        }

        var shapes = System.Array.ConvertAll(cards, c => (points: c.vertices, normals: c.normals, uvs: c.uv, faces: c.triangles));
        foreach (var patch in patches.Values) patch.far = Merge(patch, shapes);
        Debug.Log($"{trees.Length} trees in {patches.Count} cells, {watch.ElapsedMilliseconds} ms");
    }

    GameObject Merge(Patch patch, (Vector3[] points, Vector3[] normals, Vector2[] uvs, int[] faces)[] shapes)
    {
        var middle = new Vector3(patch.mid.x, 0, patch.mid.y);
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var faces = new List<int>[shapes.Length];
        for (int k = 0; k < shapes.Length; k++)
        {
            faces[k] = new List<int>();
            foreach (int i in patch.trees)
            {
                var t = trees[i];
                if (t.prototypeIndex != k) continue;
                Place(t, out var at, out var turn, out var scale);
                int first = points.Count;
                foreach (var p in shapes[k].points) points.Add(at - middle + turn * Vector3.Scale(p, scale));
                foreach (var n in shapes[k].normals) normals.Add(turn * n);
                uvs.AddRange(shapes[k].uvs);
                foreach (int f in shapes[k].faces) faces[k].Add(first + f);
            }
        }
        if (points.Count == 0) return null;

        var mesh = new Mesh { name = "Far trees", subMeshCount = shapes.Length };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        for (int k = 0; k < shapes.Length; k++) mesh.SetTriangles(faces[k], k);
        mesh.UploadMeshData(true);
        var go = new GameObject("Far trees", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.transform.position = middle;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterials = farSkins;
        r.shadowCastingMode = ShadowCastingMode.Off; // whole cells in the shadow maps cost 6 ms
        return go;
    }

    const float Core = 0.35f; // of its width

    /// Where one of the terrain's trees or stones is. Trees stand nearly upright; stones and fallen wood lean with the slope and are sunk into it.
    public static Pose Stand(TerrainData data, Vector3 origin, TreeInstance t)
    {
        var at = origin + Vector3.Scale(t.position, data.size);
        var turn = Quaternion.Euler(0, t.rotation * Mathf.Rad2Deg, 0);
        if (t.prototypeIndex < 3)
        {
            float far = Mathf.Repeat(t.rotation * 37, 1); // none stands plumb: most lean a degree or two, a few four, one at the wood's edge towards the light
            return new Pose(at, turn * Quaternion.AngleAxis(0.6f + 3.8f * far * far * far, Vector3.forward));
        }
        var up = data.GetInterpolatedNormal(t.position.x, t.position.z);
        float rise = Mathf.Sqrt(Mathf.Max(0, 1 - up.y * up.y)) / up.y;
        var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 0.8f);
        float sunk = t.widthScale * 0.4f * rise;
        if (t.prototypeIndex == 4) // a stump. As deep as a stone it lost its roots, and by its own middle alone one hung in the air where the ground falls away: down to the lowest ground they reach
        {
            sunk = 0;
            for (int i = 0; i < 8; i++)
            {
                var root = Quaternion.Euler(0, 45 * i, 0) * new Vector3(0, 0, 0.75f * t.widthScale);
                sunk = Mathf.Max(sunk, (tilt * root).y + t.position.y * data.size.y - data.GetInterpolatedHeight(t.position.x + root.x / data.size.x, t.position.z + root.z / data.size.z));
            }
            sunk = Mathf.Min(sunk + 0.04f, 0.18f * t.widthScale);
        }
        return new Pose(at + Vector3.down * sunk, tilt * turn);
    }

    void Place(TreeInstance t, out Vector3 at, out Quaternion turn, out Vector3 scale)
    {
        var stand = Stand(ground.terrainData, origin, t);
        (at, turn) = (stand.position, stand.rotation);
        scale = new Vector3(t.widthScale, t.heightScale, t.widthScale);
    }

    void Follow(Vector3 eye, int budget)
    {
        foreach (var patch in patches.Values)
        {
            float away = Vector2.Distance(patch.mid, new Vector2(eye.x, eye.z));
            if (away > Keep && patch.near)
            {
                if (patch.far) patch.far.SetActive(true);
                if (Application.isPlaying) Destroy(patch.near); else DestroyImmediate(patch.near);
                patch.near = null;
                patch.made = 0;
            }
            if (away > Near || patch.made == patch.trees.Count) continue;

            // Grown out of sight a few at a time, then swapped with the merged cell in one go.
            if (!patch.near)
            {
                patch.near = new GameObject("Near trees");
                patch.near.transform.SetParent(transform, false);
                patch.near.SetActive(false);
            }
            for (; budget > 0 && patch.made < patch.trees.Count; budget--, patch.made++)
            {
                var t = trees[patch.trees[patch.made]];
                Place(t, out var at, out var turn, out var scale);
                var made = Instantiate(looks[t.prototypeIndex], at, turn, patch.near.transform);
                made.transform.localScale = scale;
                // A small fir in the open lay wholly in its own shadow, whichever of its models cast it, and stood there black: only what is near its stem casts one, and the sun reaches the outer boughs.
                if (t.prototypeIndex == 2 && t.heightScale < 0.6f)
                    foreach (Transform part in made.transform) if (part.name.EndsWith("_shadow")) part.localScale = Vector3.Scale(part.localScale, new Vector3(Core, 1, Core));
                if (t.lightmapColor.a == Block && made.TryGetComponent<LODGroup>(out var seen))
                {
                    var levels = seen.GetLODs();
                    levels[^1].screenRelativeTransitionHeight = 0.004f; // the wood's stones go at 0.012: the fans were bare from the path
                    seen.SetLODs(levels);
                }
                // A stone no larger than a loaf casts a shadow only while one stands at it, a block under two metres likewise.
                if (t.widthScale < (t.lightmapColor.a == Block ? 0.7f : 0.3f) && made.TryGetComponent<LODGroup>(out var group)) foreach (var r in group.GetLODs()[^1].renderers) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (patch.made < patch.trees.Count) continue;
            patch.near.SetActive(true);
            if (patch.far) patch.far.SetActive(false);
        }
    }
}
