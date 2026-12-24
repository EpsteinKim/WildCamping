using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The chalk of earlier climbers on the holds of the practice cliff: from the ground to the ledge and from the ledge to the top it shows a beginner which edge comes next, also without the guide.
/// One mesh on the rock's own triangles, one material; it goes with the cliff's first LOD, some 20 m.
static class ChalkBuilder
{
    const string Picture = "Assets/Art/Climb/chalk.png" /* Tools/make_chalk.py */, Look = "Assets/Art/Climb/chalk.mat", Shape = "Assets/World/chalk.asset";

    public static void Add(GameObject cliff)
    {
        Physics.SyncTransforms();
        var holds = new List<Hold>();
        // The rows of ClimbCheck: the ground up to the ledge, the ledge up to the top.
        foreach (var (up, from, low, high) in new[] { (0f, -0.6f, 1.2f, 4.75f), (5f, -1.5f, 6f, 10.3f) })
            for (float right = from; right < 2.2f; right += 0.15f)
            {
                if (!ClimbRoute.Start(cliff.transform, right, up, out var first)) continue;
                var way = ClimbRoute.Find(cliff.transform, first[0].Point, first[1].Point, low, high);
                if (way.Count == 0) continue;
                holds.AddRange(first);
                holds.AddRange(way.Select(w => w.hold));
                break;
            }
        var rng = new System.Random(3);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        List<Vector3> points = new(), normals = new();
        List<Vector2> uvs = new();
        List<int> triangles = new();
        // The rock's own triangles, a little off it, with the picture laid on them: a grid of its own cut through every bump between its points.
        var rock = cliff.GetComponentInChildren<MeshCollider>();
        var corners = System.Array.ConvertAll(rock.sharedMesh.vertices, rock.transform.TransformPoint);
        var facing = System.Array.ConvertAll(rock.sharedMesh.normals, rock.transform.TransformDirection);
        var rocks = rock.sharedMesh.triangles;
        for (int i = 0; i < holds.Count; i++)
        {
            var h = holds[i];
            if (holds.Take(i).Any(o => Vector3.Distance(o.Point, h.Point) < 0.05f)) continue; // both hands took it
            // From above and in front, as eyes see an edge: its top where the fingers lie, and the face below it, seen from the ground.
            var view = (h.Out + Vector3.up * 0.6f).normalized;
            var turn = Quaternion.AngleAxis(R(-18, 18), view);
            Vector3 right = Vector3.Cross(Vector3.up, h.Out).normalized, up = turn * Vector3.Cross(view, right).normalized / R(0.44f, 0.6f);
            right = turn * right / R(0.54f, 0.76f) * (i % 2 * 2 - 1);
            Vector3 On(int corner) { var p = corners[corner] - h.Point; return new(Vector3.Dot(p, right) + 0.5f, Vector3.Dot(p, up) + 0.62f, Vector3.Dot(p, view)); }
            int kind = (i * 3 + i / 4) % 4; // which of the four marks
            var taken = new Dictionary<int, int>();
            for (int t = 0; t < rocks.Length; t += 3)
            {
                Vector3 a = On(rocks[t]), b = On(rocks[t + 1]), c = On(rocks[t + 2]), least = Vector3.Min(a, Vector3.Min(b, c)), most = Vector3.Max(a, Vector3.Max(b, c));
                if (most.x < 0 || most.y < 0 || least.x > 1 || least.y > 1 || most.z < -0.2f || least.z > 0.2f) continue;
                if (Vector3.Dot(Vector3.Cross(corners[rocks[t + 1]] - corners[rocks[t]], corners[rocks[t + 2]] - corners[rocks[t]]).normalized, view) < 0.1f) continue; // turned away
                for (int k = 0; k < 3; k++)
                {
                    int corner = rocks[t + k];
                    if (!taken.TryGetValue(corner, out int n))
                    {
                        taken[corner] = n = points.Count;
                        points.Add(cliff.transform.InverseTransformPoint(corners[corner] + facing[corner] * 0.003f));
                        normals.Add(cliff.transform.InverseTransformDirection(facing[corner]));
                        // What stands out before the hold or lies back behind it gets the thin rim of the picture: on a lip above the hold one speck of it was drawn out over whole triangles.
                        Vector3 on = On(corner);
                        var hand = new Vector2(0.5f, 0.55f);
                        var uv = hand + ((Vector2)on - hand) * (1 + on.z * on.z * 60);
                        uvs.Add((new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y)) + new Vector2(kind % 2, kind / 2)) * 0.5f); // beyond the mark its empty rim goes on
                    }
                    triangles.Add(n);
                }
            }
        }
        // Filled in place: overwritten with CopySerialized, the pictures of a run still showed the mesh of the run before.
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Shape);
        if (mesh) mesh.Clear(); else AssetDatabase.CreateAsset(mesh = new Mesh { name = "chalk" }, Shape);
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        if (cliff.transform.Find("Chalk") is { } old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("Chalk", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(cliff.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var skin = go.GetComponent<MeshRenderer>();
        (skin.sharedMaterial, skin.shadowCastingMode) = (Skin(), ShadowCastingMode.Off);
        var group = cliff.GetComponent<LODGroup>();
        var lods = group.GetLODs();
        lods[0].renderers = lods[0].renderers.Where(r => r).Append(skin).ToArray();
        group.SetLODs(lods);
        Debug.Log($"CHALK on {holds.Count} holds, {triangles.Count / 3} triangles, from {holds.Min(h => h.Point.y) - cliff.transform.position.y:0.0} to {holds.Max(h => h.Point.y) - cliff.transform.position.y:0.0} m");
    }

    static Material Skin()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Picture);
        (importer.alphaIsTransparency, importer.wrapMode, importer.maxTextureSize) = (true, TextureWrapMode.Clamp, 1024);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var m = AssetDatabase.LoadAssetAtPath<Material>(Look);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), Look);
        m.shader = Shader.Find("HDRP/Lit"); // HDRP sets up its own shader only: made with Wet it came out opaque
        m.SetFloat("_Thickness", -1); // lit as the rock under it (Wet.hlsl)
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Picture));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.04f);
        m.SetFloat("_SurfaceType", 1);
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Wet");
        EditorUtility.SetDirty(m);
        return m;
    }
}
