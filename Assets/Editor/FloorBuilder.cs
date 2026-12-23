using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The floor of the wood: needles painted under every fir, and what GroundCover lays on them, made by Tools/make_floor.py. MeadowBuilder calls it once the trees stand.
public static class FloorBuilder
{
    const int Grass = 0, Litter = 1;
    const string Moss = "Assets/Art/Ground/moss.png";

    public static void Add(Terrain ground, GroundCover cover)
    {
        Paint(ground.terrainData);
        var bed = (TextureImporter)AssetImporter.GetAtPath(Moss);
        (bed.sRGBTexture, bed.anisoLevel, bed.maxTextureSize, bed.textureCompression) = (false, 4, 1024, TextureImporterCompression.CompressedHQ); // four measures, no colour
        if (EditorUtility.IsDirty(bed)) bed.SaveAndReimport();
        ground.materialTemplate.SetTexture("_GroundMoss", AssetDatabase.LoadAssetAtPath<Texture2D>(Moss));
        EditorUtility.SetDirty(ground.materialTemplate);
        var floor = Forest.Soft("floor");
        floor.shader = Shader.Find("HDRP/Lit");
        floor.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.74f));
        Lie(floor);
        var moss = Forest.Surface("moss", "moss_d.jpg", "moss_n.jpg", false, "Assets/Art/Ground/"); // the ground's own moss
        Lie(moss);
        var needles = Forest.Soft("seedling", "Assets/Art/Trees/spruce");
        cover.plants = cover.plants.Take(GroundCover.Floor).Concat(new[] { "foot_0", "litter_0", "litter_1", "litter_2" }.Select(n => Forest.Plant(n, new[] { floor })))
            .Append(Mound(0, moss)).Append(Mound(1, moss)).Concat(new[] { "branch_0", "branch_1" }.Select(n => Forest.Plant(n, new[] { floor })))
            .Append(Forest.Plant("seedling_0", new[] { needles })).ToArray();
        EditorUtility.SetDirty(cover);
    }

    static void Lie(Material m)
    {
        m.shader = Shader.Find("HDRP/Lit");
        m.SetFloat("_MaterialID", 4); // it lies on the ground: no light comes through
        m.SetColor("_SpecularColor", new Color(0.19f, 0.19f, 0.19f)); // 0.03, about what the ground has: with none it lay there as dark green discs, with more its rims mirrored the sky
        m.SetFloat("_Thickness", 0.85f); // no wind moves it, and it is no bark (Wind.hlsl)
        m.SetFloat("_Smoothness", 0);
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Foliage");
        m.EnableKeyword("_SOFT_PLANT");
    }

    /// A mound of moss, a metre wide and a hand high before it is scaled, whose rim lies under the ground: nothing to cut out, and no edge to see.
    static GroundCover.Plant Mound(int seed, Material skin)
    {
        var plant = new GroundCover.Plant { lods = new Mesh[3] };
        for (int lod = 0; lod < 3; lod++)
        {
            int rings = 5 - 2 * lod + lod / 2, spokes = 14 - 4 * lod;
            var at = new Vector3[rings * spokes + 1];
            var faces = new System.Collections.Generic.List<int>();
            for (int k = 0; k < at.Length; k++)
            {
                float r = k == 0 ? 0 : ((k - 1) / spokes + 1f) / rings, a = (k - 1) % spokes * 2 * Mathf.PI / spokes;
                float wide = 0.5f * (1 + 0.2f * Mathf.Sin(2 * a + seed * 2) + 0.12f * Mathf.Sin(3 * a + 1 + seed));
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * wide;
                at[k] = new Vector3(p.x, 0.17f * Mathf.Pow(1 - r * r, 1.3f) * (0.55f + 0.9f * Mathf.PerlinNoise(p.x * 5 + 9 + seed * 7, p.y * 5 + 9)) - 0.03f * r, p.y);
                if (k == 0) continue;
                int next = k % spokes == 0 ? k - spokes + 1 : k + 1;
                if (k <= spokes) faces.AddRange(new[] { 0, next, k });
                else faces.AddRange(new[] { k - spokes, next - spokes, next, k - spokes, next, k });
            }
            string path = $"Assets/World/mound_{seed}_{lod}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) AssetDatabase.CreateAsset(mesh = new Mesh(), path);
            mesh.Clear();
            (mesh.name, mesh.vertices, mesh.triangles, mesh.uv) = ($"mound_{seed}_LOD{lod}", at, faces.ToArray(), at.Select(p => new Vector2(p.x, p.z) / 1.6f).ToArray());
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            plant.lods[lod] = mesh;
            plant.surfaces.Add(new GroundCover.Surfaces { lod = lod, list = new[] { skin } });
        }
        return plant;
    }

    /// Lays the floor in the built scene, saves it, and counts what GroundCover then draws round a place in the wood. Take the pictures in a run of their own: far trees lose their crowns in a scene opened twice.
    public static void Lay()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var cover = Object.FindAnyObjectByType<GroundCover>();
        const System.Reflection.BindingFlags hidden = (System.Reflection.BindingFlags)36;
        if (cover.plants.Length <= GroundCover.Floor) // a world built without this floor
        {
            var reach = GroundCover.Boughs.ToArray();
            for (int i = 0; i < 3; i++) GroundCover.Boughs[i] = 0;
            Count("OLD");
            reach.CopyTo(GroundCover.Boughs, 0);
        }
        Add(cover.ground, cover);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        typeof(GroundCover).GetMethod("Start", hidden).Invoke(cover, null);
        Count("NEW");
        Debug.Log("FLOOR LAID");

        void Count(string name)
        {
            var from = new Vector2(1110, 130);
            var number = new int[cover.plants.Length, 3];
            for (int z = -8; z <= 8; z++)
                for (int x = -8; x <= 8; x++)
                {
                    var patch = typeof(GroundCover).GetMethod("Grow", hidden).Invoke(cover, new object[] { new Vector2Int((int)from.x / 8 + x, (int)from.y / 8 + z) });
                    if (patch == null) continue;
                    var at = (Matrix4x4[][])patch.GetType().GetField("at").GetValue(patch);
                    for (int k = 0; k < at.Length; k++)
                        foreach (var m in at[k])
                        {
                            float away = Vector2.Distance(from, new Vector2(m.m03, m.m23));
                            if (away < GroundCover.Reach) number[k, away < 10 ? 0 : away < 20 ? 1 : 2]++;
                        }
                }
            long all = 0;
            for (int k = 0; k < cover.plants.Length; k++)
            {
                var faces = cover.plants[k].lods.Select(m => (int)(m.triangles.Length / 3)).ToArray();
                long sum = Enumerable.Range(0, 3).Sum(l => (long)number[k, l] * faces[l]);
                all += sum;
                Debug.Log($"FLOOR {name} {cover.plants[k].lods[0].name}: {number[k, 0]} {number[k, 1]} {number[k, 2]} of {string.Join("/", faces)} = {sum}");
            }
            Debug.Log($"FLOOR {name} TRIANGLES {all}");
        }
    }

    /// Turf gives way to needles as far as the boughs of a fir reach. Paths, stones and rock keep their share.
    static void Paint(TerrainData data)
    {
        int res = data.alphamapResolution;
        float cell = data.size.x / res;
        var shade = new float[res, res];
        foreach (var t in data.treeInstances)
        {
            if (t.prototypeIndex >= 3) continue;
            float reach = GroundCover.Boughs[t.prototypeIndex] * t.widthScale, x = t.position.x * res, z = t.position.z * res;
            int far = Mathf.CeilToInt(reach / cell);
            for (int j = Mathf.Max(0, (int)z - far); j <= Mathf.Min(res - 1, (int)z + far); j++)
                for (int i = Mathf.Max(0, (int)x - far); i <= Mathf.Min(res - 1, (int)x + far); i++)
                    shade[j, i] = Mathf.Max(shade[j, i], GroundCover.Shade(new Vector2(i + 0.5f - x, j + 0.5f - z).magnitude * cell, reach));
        }
        var paint = data.GetAlphamaps(0, 0, res, res);
        Parallel.For(0, res, j =>
        {
            for (int i = 0; i < res; i++)
            {
                float soil = paint[j, i, Grass] + paint[j, i, Litter];
                paint[j, i, Litter] = Mathf.Max(paint[j, i, Litter], shade[j, i] * soil);
                paint[j, i, Grass] = soil - paint[j, i, Litter];
            }
        });
        data.SetAlphamaps(0, 0, paint);
    }
}
