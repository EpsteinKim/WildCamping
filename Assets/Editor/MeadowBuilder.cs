using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/// What makes a meadow of the grass between wood and lake: flowers and half-sunk stones for GroundCover to grow, and stony, worn places in the paint.
/// GroundBuilder calls it after Forest has made the ground cover.
public static class MeadowBuilder
{
    const string World = "Assets/World/", Cover = "Assets/Art/Cover/";
    const int Grass = 0, Pebble = 3;

    public static void Add(Terrain ground)
    {
        Wear(ground.terrainData);
        var cover = Object.FindAnyObjectByType<GroundCover>();
        var plants = cover.plants.Take(GroundCover.Flowers).ToList();
        plants.AddRange(Flowers());
        foreach (int k in new[] { 7, 10 }) plants.Add(Stone("rock_" + k));
        cover.plants = plants.ToArray();
        FloorBuilder.Add(ground, cover);
    }

    /// Soil over stone is thin in places: there pebbles come through the grass.
    static void Wear(TerrainData data)
    {
        int res = data.alphamapResolution, layers = data.alphamapLayers;
        float cell = data.size.x / res;
        var paint = data.GetAlphamaps(0, 0, res, res);
        var heights = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);
        int per = (data.heightmapResolution - 1) / res;
        Parallel.For(0, res, j =>
        {
            for (int i = 0; i < res; i++)
            {
                float y = heights[j * per, i * per] * Landscape.Height + Landscape.Bottom, grass = paint[j, i, Grass];
                if (grass < 0.6f || y < 2 || y > 260) continue;
                float x = i * cell, z = j * cell;
                float thin = Mathf.PerlinNoise(x / 34 + 500, z / 34 + 500) * 0.55f + Mathf.PerlinNoise(x / 7 + 520, z / 7 + 520) * 0.45f;
                float share = 0.5f * Mathf.SmoothStep(0, 1, (thin - 0.6f) / 0.16f) * grass;
                for (int l = 0; l < layers; l++) paint[j, i, l] *= 1 - share;
                paint[j, i, Pebble] += share;
            }
        });
        data.SetAlphamaps(0, 0, paint);
    }

    static GroundCover.Plant Stone(string name)
    {
        var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Cover + name + ".fbx").GetComponentsInChildren<MeshFilter>();
        Mesh Level(int l) => parts.First(p => p.name.EndsWith("LOD" + l)).sharedMesh;
        var skin = AssetDatabase.LoadAssetAtPath<GameObject>(World + name + "_look.prefab").GetComponentInChildren<MeshRenderer>().sharedMaterials;
        var far = AssetDatabase.LoadAssetAtPath<GameObject>(Cover + "rocks_far.fbx").GetComponentsInChildren<MeshFilter>().First(p => p.name == name + "_LOD3").sharedMesh; // Tools/make_far_stones.py
        return Plant(new[] { Level(1), Level(2), far }, skin);
    }

    static GroundCover.Plant Plant(Mesh[] lods, Material[] skin)
    {
        var plant = new GroundCover.Plant { lods = lods };
        for (int l = 0; l < 3; l++) plant.surfaces.Add(new GroundCover.Surfaces { lod = l, list = skin });
        return plant;
    }

    /// The grass's own material with another picture, so it bends in the same wind.
    static Material Skin()
    {
        const string path = World + "flowers.mat", picture = World + "flowers.asset";
        Picture(picture);
        var turf = AssetDatabase.LoadAssetAtPath<Material>(World + "turf.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(turf), path);
        m.CopyPropertiesFromMaterial(turf);
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
        m.SetTexture("_NormalMap", null);
        m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Four fields: daisy, hawkbit, bellflower, and a green strip for stems and leaves.
    static void Picture(string path)
    {
        const int n = 128;
        // Filled in place: a picture made anew over the old one was not there for a material that itself stayed the same (daisies as grey discs).
        var made = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!made) AssetDatabase.CreateAsset(made = new Texture2D(n * 4, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4, mipMapBias = -0.5f }, path);
        var pixels = new Color[n * 4 * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n * 4; x++)
            {
                int kind = x / n;
                float u = (x % n + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, r = Mathf.Sqrt(u * u + v * v), turn = Mathf.Atan2(v, u);
                float fibre = Mathf.PerlinNoise(turn * 14 + 60, r * 2 + kind * 9), speck = Mathf.PerlinNoise(u * 22 + 70, v * 22 + 70);
                int petals = kind switch { 0 => 17, 1 => 24, _ => 5 };
                float petal = Mathf.Abs(Mathf.Cos(turn * petals / 2)), uneven = Mathf.PerlinNoise(Mathf.Round(turn * petals / 6.2832f) * 3.7f + 40, kind + 0.5f);
                Color c; float a;
                if (kind == 3) (c, a) = (Color.Lerp(new Color(0.16f, 0.27f, 0.07f), new Color(0.3f, 0.42f, 0.13f), v * 0.5f + 0.5f) * (0.85f + 0.3f * speck), 1);
                else
                {
                    float end = kind == 2 ? 0.5f + 0.42f * petal : (0.78f + 0.17f * uneven) * Mathf.Lerp(1, kind == 0 ? 0.36f : 0.6f, Mathf.Pow(1 - petal, 2.5f));
                    a = r < end ? 1 : 0;
                    c = kind switch
                    {
                        0 => r < 0.27f ? new Color(0.85f, 0.6f, 0.08f) * (0.7f + 0.5f * speck) : Color.Lerp(new Color(0.66f, 0.67f, 0.62f), new Color(0.86f, 0.86f, 0.83f), fibre) * Mathf.Lerp(0.7f, 1, petal),
                        1 => Color.Lerp(new Color(0.8f, 0.5f, 0.03f), new Color(0.95f, 0.76f, 0.08f), fibre * 0.6f + r * 0.4f),
                        _ => Color.Lerp(new Color(0.62f, 0.6f, 0.85f), new Color(0.3f, 0.25f, 0.62f), r * 0.8f + fibre * 0.3f),
                    };
                }
                c.a = a;
                pixels[y * n * 4 + x] = c;
            }
        made.SetPixels(pixels);
        made.Apply();
        EditorUtility.SetDirty(made);
    }

    public static GroundCover.Plant[] Flowers()
    {
        var skin = Skin();
        return Enumerable.Range(0, 3).Select(kind => Flower(kind, skin)).ToArray();
    }

    /// A few stems from one root, each with a head that looks up and a little aside, and two leaves at the ground. Further off only fewer, larger heads.
    static GroundCover.Plant Flower(int kind, Material skin)
    {
        var lods = new Mesh[3];
        for (int level = 0; level < 3; level++)
        {
            var rng = new System.Random(60 + kind);
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var faces = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, int field)
            {
                int k = points.Count;
                points.AddRange(new[] { a, b, c, d });
                for (int i = 0; i < 4; i++) normals.Add(normal);
                float u0 = field / 4f + 0.004f, u1 = (field + 1) / 4f - 0.004f;
                uvs.AddRange(new[] { new Vector2(u0, 0.01f), new Vector2(u1, 0.01f), new Vector2(u1, 0.99f), new Vector2(u0, 0.99f) });
                faces.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            Vector3 group = default;
            for (int i = 0; i < 10; i++)
            {
                // Three groups, close within and apart from each other: evenly strewn they looked pinned on.
                if (i % 4 == 0) group = new Vector3(R(-0.26f, 0.26f), -0.01f, R(-0.26f, 0.26f));
                var foot = group + Quaternion.Euler(0, R(0, 360), 0) * Vector3.forward * R(0.01f, 0.09f);
                var top = foot + new Vector3(R(-0.05f, 0.05f), kind == 0 ? R(0.16f, 0.3f) : kind == 1 ? R(0.12f, 0.24f) : R(0.2f, 0.36f), R(-0.05f, 0.05f));
                float head = (kind == 2 ? R(0.015f, 0.021f) : R(0.018f, 0.026f)) * (level == 2 ? 1.5f : 1), spin = R(0, 360);
                var look = Quaternion.Euler(R(15, kind == 2 ? 75 : 45), spin, 0) * Vector3.up;
                var turn = Quaternion.FromToRotation(Vector3.forward, look) * Quaternion.Euler(0, 0, R(0, 360));
                if (level == 2 && i > 4) continue;
                Vector3 Corner(float x, float y) => top + turn * new Vector3(x, y, 0) * head;
                if (level > 0) Quad(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1), look, kind);
                else
                {
                    // Near by the petals bend: a daisy's hang by their age, a bellflower is a cup. As flat squares they were discs of paper.
                    int k = points.Count;
                    float droop = kind == 0 ? R(0.05f, 0.5f) : kind == 1 ? R(-0.2f, 0.1f) : -0.9f;
                    points.Add(top); normals.Add(look); uvs.Add(new Vector2((kind + 0.5f) / 4, 0.5f));
                    for (int p = 0; p < 8; p++)
                    {
                        float at = p * Mathf.PI / 4, down = droop + (kind == 2 ? 0 : R(-0.12f, 0.18f)), wide = 1 / Mathf.Sqrt(1 + down * down);
                        var out_ = new Vector3(Mathf.Cos(at), Mathf.Sin(at), 0);
                        points.Add(top + turn * (out_ * wide - Vector3.forward * (down * wide)) * head);
                        normals.Add(turn * (Vector3.forward + out_ * down).normalized);
                        uvs.Add(new Vector2((kind + 0.5f + out_.x * 0.49f) / 4, 0.5f + out_.y * 0.49f));
                        faces.AddRange(new[] { k, k + 1 + (p + 1) % 8, k + 1 + p });
                    }
                }
                var side = Quaternion.Euler(0, spin, 0) * Vector3.right * 0.0016f * (level + 1);
                Quad(foot - side, foot + side, top + side, top - side, Vector3.up, 3);
                if (level > 0) continue;
                var leaf = Quaternion.Euler(0, spin + 70, 0) * new Vector3(0, R(0.025f, 0.05f), R(0.05f, 0.08f));
                var broad = Vector3.Cross(Vector3.up, leaf).normalized * 0.007f;
                Quad(foot - broad * 0.4f, foot + broad * 0.4f, foot + leaf + broad, foot + leaf - broad, Vector3.up, 3);
            }
            var mesh = new Mesh { name = $"flower_{kind}_LOD{level}" };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(faces, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, World + mesh.name + ".asset");
            lods[level] = mesh;
        }
        return Plant(lods, new[] { skin });
    }
}
