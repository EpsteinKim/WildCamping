using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// The chalk of earlier climbers on the holds of the practice cliff: from the ground to the ledge and from the ledge to the top it shows a beginner which edge comes next, also without the guide.
/// One mesh on the rock's own triangles, one material; it goes with the cliff's first LOD, some 20 m.
static class ChalkBuilder
{
    const string Picture = "Assets/Art/Climb/chalk.png", Look = "Assets/Art/Climb/chalk.mat", Shape = "Assets/World/chalk.asset";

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
            var turn = Quaternion.AngleAxis(R(-12, 12), view);
            Vector3 right = Vector3.Cross(Vector3.up, h.Out).normalized, up = turn * Vector3.Cross(view, right).normalized / R(0.2f, 0.27f);
            right = turn * right / R(0.26f, 0.34f) * (i % 2 * 2 - 1);
            Vector3 On(int corner) { var p = corners[corner] - h.Point; return new(Vector3.Dot(p, right) + 0.5f, Vector3.Dot(p, up) + 0.62f, Vector3.Dot(p, view)); }
            var taken = new Dictionary<int, int>();
            for (int t = 0; t < rocks.Length; t += 3)
            {
                Vector3 a = On(rocks[t]), b = On(rocks[t + 1]), c = On(rocks[t + 2]), least = Vector3.Min(a, Vector3.Min(b, c)), most = Vector3.Max(a, Vector3.Max(b, c));
                if (most.x < 0 || most.y < 0 || least.x > 1 || least.y > 1 || most.z < -0.12f || least.z > 0.12f) continue;
                if (Vector3.Dot(Vector3.Cross(corners[rocks[t + 1]] - corners[rocks[t]], corners[rocks[t + 2]] - corners[rocks[t]]).normalized, view) < 0.1f) continue; // turned away
                for (int k = 0; k < 3; k++)
                {
                    int corner = rocks[t + k];
                    if (!taken.TryGetValue(corner, out int n))
                    {
                        taken[corner] = n = points.Count;
                        points.Add(cliff.transform.InverseTransformPoint(corners[corner] + facing[corner] * 0.003f));
                        normals.Add(cliff.transform.InverseTransformDirection(facing[corner]));
                        uvs.Add(On(corner)); // beyond the picture its empty rim goes on
                    }
                    triangles.Add(n);
                }
            }
        }
        var mesh = new Mesh { name = "chalk" };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        var kept = AssetDatabase.LoadAssetAtPath<Mesh>(Shape);
        if (kept) EditorUtility.CopySerialized(mesh, kept); else AssetDatabase.CreateAsset(kept = mesh, Shape);
        if (cliff.transform.Find("Chalk") is { } old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("Chalk", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(cliff.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = kept;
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
        if (!File.Exists(Picture)) { File.WriteAllBytes(Picture, Smear().EncodeToPNG()); AssetDatabase.ImportAsset(Picture); }
        var importer = (TextureImporter)AssetImporter.GetAtPath(Picture);
        (importer.alphaIsTransparency, importer.wrapMode, importer.maxTextureSize) = (true, TextureWrapMode.Clamp, 512);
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

    /// A smear of dry powder, drawn out by the fingers: thick in the middle, only on the grain of the rock at the rim.
    static Texture2D Smear()
    {
        const int Size = 512;
        var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (Size - 1f) * 2 - 1, v = y / (Size - 1f) * 2 - 1;
                float Noise(float f, float g, float s) => Mathf.PerlinNoise(u * f + 37.3f + s, v * g + 37.3f + s * 2);
                float finger = 0.75f + 0.25f * Mathf.Cos((u + 0.12f * (Noise(2, 2, 5) - 0.5f)) * Mathf.PI * 4.2f); // four of them, side by side
                float edge = 1 - new Vector2(u / 0.86f, v / (0.5f + 0.4f * finger)).magnitude + 0.5f * (Noise(2.5f, 2.5f, 1) - 0.5f);
                float body = Mathf.SmoothStep(0, 1, edge * 1.4f), grain = 0.4f * Noise(9, 7, 13) + 0.35f * Noise(26, 20, 3) + 0.25f * Noise(60, 60, 7);
                float a = Mathf.Clamp01((body * 1.1f + grain * 1.3f - 0.95f) * 2) * (0.45f + 0.65f * Noise(34, 28, 23)), white = 0.85f + 0.1f * (Noise(9, 9, 11) - 0.5f);
                // Round it the rock is dark with the grease of hands: on pale stone the white alone was not seen from the ground.
                float grip = Mathf.SmoothStep(0, 1, (1 - new Vector2(u / 0.98f, v / 0.92f).magnitude + 0.5f * (Noise(3, 3, 17) - 0.5f)) * 2.2f) * (0.35f + 0.4f * Noise(14, 14, 19)), all = a + grip * (1 - a);
                var colour = Color.Lerp(new Color(0.13f, 0.11f, 0.095f), new Color(white, white * 0.98f, white * 0.93f), all > 0 ? a / all : 0);
                colour.a = all * Mathf.Clamp01((1 - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 12);
                t.SetPixel(x, y, colour);
            }
        t.Apply();
        return t;
    }
}
