using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// The floor of the wood: needles painted under every fir, and what GroundCover lays on them, made by Tools/make_floor.py. MeadowBuilder calls it once the trees stand.
public static class FloorBuilder
{
    const string Art = "Assets/Art/Cover/";
    const int Grass = 0, Litter = 1;

    public static void Add(Terrain ground, GroundCover cover)
    {
        Paint(ground.terrainData);
        var floor = Skin("floor", Art + "floor");
        floor.shader = Shader.Find("HDRP/Lit");
        floor.SetFloat("_MaterialID", 1); // it lies on the ground: no light comes through
        floor.SetFloat("_Smoothness", 0);
        floor.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.74f));
        HDMaterial.ValidateMaterial(floor);
        floor.shader = Shader.Find("WildCamping/Foliage");
        floor.EnableKeyword("_SOFT_PLANT");
        var needles = Skin("seedling", "Assets/Art/Trees/spruce");
        cover.plants = cover.plants.Take(GroundCover.Floor).Concat(new[] { "foot_0", "litter_0", "litter_1", "litter_2", "moss_0", "moss_1", "branch_0", "branch_1" }.Select(n => Plant(n, floor)))
            .Append(Plant("seedling_0", needles)).ToArray();
        EditorUtility.SetDirty(cover);
    }

    // shortcut: Forest.Soft and Forest.Plant once more for one material; use those when Forest.cs is free to change
    static Material Skin(string name, string picture)
    {
        var m = Forest.Surface(name, picture + "_d.png", picture + "_n.jpg", true, "");
        m.EnableKeyword("_SOFT_PLANT");
        return m;
    }

    static GroundCover.Plant Plant(string name, Material skin)
    {
        var plant = new GroundCover.Plant { lods = new Mesh[3] };
        foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx").GetComponentsInChildren<MeshFilter>()) plant.lods[f.name[^1] - '0'] = f.sharedMesh;
        for (int i = 0; i < 3; i++) plant.surfaces.Add(new GroundCover.Surfaces { lod = i, list = new[] { skin } });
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
