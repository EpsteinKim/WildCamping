using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Imports the fir models made by Tools/make_trees.py and plants them on the terrain.
public static class Forest
{
    const int Rocks = 13;
    const string Art = "Assets/Art/Trees/", CoverArt = "Assets/Art/Cover/", World = "Assets/World/";

    public static DiffusionProfileSettings Leaves => AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(
        "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");

    public static void Plant(Terrain ground, Vector3 camp)
    {
        var bark = Surface("bark", "bark_d.jpg", "bark_n.jpg", false);
        var twig = Surface("twig", "twig_d.png", "twig_n.jpg", true);
        twig.SetColor("_BaseColor", new Color(0.72f, 0.74f, 0.72f)); // the scan is too lime in backlight
        var kinds = new List<TreePrototype>();
        foreach (var name in new[] { "fir_a", "fir_b", "fir_c" })
            kinds.Add(new TreePrototype { prefab = Tree(name, bark, twig, Surface(name + "_card", name + "_card.png", null, true)) });

        foreach (var name in new[] { "dead_tree_trunk", "tree_stump_01" }) kinds.Add(new TreePrototype { prefab = Rock(name, name) });
        for (int i = 0; i < Rocks; i++) kinds.Add(new TreePrototype { prefab = Rock("rock_" + i, i < 6 ? "rock_moss_set_01" : "rock_moss_set_02") });

        var data = ground.terrainData;
        data.treePrototypes = kinds.ToArray();
        var rng = new System.Random(3);
        var trees = new List<TreeInstance>();
        const float step = 5.5f;
        for (float z = 4; z < Landscape.Size - 4; z += step)
            for (float x = 4; x < Landscape.Size - 4; x += step)
            {
                float R() => (float)rng.NextDouble();
                float px = x + (R() - 0.5f) * step, pz = z + (R() - 0.5f) * step, u = px / Landscape.Size, v = pz / Landscape.Size;
                float y = data.GetInterpolatedHeight(u, v) + Landscape.Bottom, roll = R();
                float wood = Mathf.PerlinNoise(px / 190 + 40, pz / 190 + 40) * 0.7f + Mathf.PerlinNoise(px / 45 + 90, pz / 45 + 90) * 0.3f;
                float treeLine = Mathf.Clamp01((430 + wood * 120 - y) / 160);
                float density = Mathf.Clamp01((wood - 0.4f) / 0.18f) * 0.8f * treeLine + 0.012f * treeLine;
                float steep = data.GetSteepness(u, v), fromCamp = new Vector2(px - Landscape.Size / 2 - camp.x, pz - Landscape.Size / 2 - camp.z).magnitude;
                if (y < 2.6f || roll > density || steep > 34 || fromCamp < 45)
                {
                    // Rocks gather along the shore and under steep ground; dead wood lies among the trees.
                    float rocky = y < -1.5f ? 0 : y < 2.6f ? 0.05f : steep > 24 && steep < 44 ? 0.035f : 0.006f, pick = R();
                    bool deadwood = y > 2.6f && steep < 20 && wood > 0.45f && pick > rocky && pick < rocky + 0.012f;
                    if (!(pick < rocky || deadwood) || fromCamp < 7) continue;
                    float big = deadwood ? 0.9f + R() * 0.6f : 0.25f + Mathf.Pow(R(), 3) * 1.6f;
                    Add(deadwood ? 3 + rng.Next(2) : 5 + rng.Next(Rocks), big, big * (0.8f + R() * 0.4f));
                    continue;
                }
                // Shorter towards the tree line and at the edge of a wood.
                float size = Mathf.Lerp(0.55f, 1.25f, R() * 0.5f + Mathf.Clamp01((wood - 0.42f) * 3) * 0.5f) * Mathf.Lerp(0.5f, 1, treeLine);
                Add(rng.Next(3), size * (0.9f + R() * 0.2f), size);

                void Add(int kind, float wide, float high) => trees.Add(new TreeInstance
                {
                    position = new Vector3(u, 0, v), prototypeIndex = kind, rotation = R() * Mathf.PI * 2,
                    heightScale = high, widthScale = wide, color = Color.white, lightmapColor = Color.white,
                });
            }
        data.SetTreeInstances(trees.ToArray(), true);
        ground.drawTreesAndFoliage = false;
        var forest = new GameObject("Forest").AddComponent<Trees>();
        forest.ground = ground;
        forest.looks = kinds.ConvertAll(k => AssetDatabase.LoadAssetAtPath<GameObject>(World + k.prefab.name + "_look.prefab")).ToArray();
        var firs = new[] { "fir_a", "fir_b", "fir_c" };
        forest.cards = System.Array.ConvertAll(firs, f =>
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Art + f + ".fbx");
            if (!importer.isReadable) { importer.isReadable = true; importer.SaveAndReimport(); }
            return System.Array.Find(AssetDatabase.LoadAssetAtPath<GameObject>(Art + f + ".fbx").GetComponentsInChildren<MeshFilter>(), m => m.name.EndsWith("LOD3")).sharedMesh;
        });
        // Merged cells have no root per tree for the wind to bend around; at 300 m the sway is not visible.
        forest.farSkins = System.Array.ConvertAll(firs, f => Surface(f + "_far", f + "_card.png", null, true, Art, "HDRP/Lit"));
        Debug.Log("TREES " + trees.Count);

        var cover = new GameObject("Ground cover").AddComponent<GroundCover>();
        cover.ground = ground;
        var blades = new[] { Soft("grass_medium_01"), Soft("grass_medium_02") };
        var fern = new[] { Soft("fern_02") };
        cover.plants = new[] { Plant("grass_0", blades), Plant("grass_1", blades), Plant("grass_2", blades), Plant("fern_0", fern), Plant("fern_1", fern) };
    }

    static Material Soft(string name)
    {
        var m = Surface(name, name + "_d.png", name + "_n.jpg", true, CoverArt);
        m.EnableKeyword("_SOFT_PLANT");
        return m;
    }

    static GroundCover.Plant Plant(string name, Material[] surfaces)
    {
        var plant = new GroundCover.Plant { lods = new Mesh[3] };
        foreach (var f in AssetDatabase.LoadAssetAtPath<GameObject>(CoverArt + name + ".fbx").GetComponentsInChildren<MeshFilter>())
        {
            plant.lods[f.name[^1] - '0'] = f.sharedMesh;
            // Every LOD of a patch may use fewer materials, so match each one by name.
            plant.surfaces.Add(new GroundCover.Surfaces { lod = f.name[^1] - '0', list = System.Array.ConvertAll(f.GetComponent<MeshRenderer>().sharedMaterials,
                m => System.Array.Find(surfaces, s => m.name.StartsWith(s.name))) });
        }
        plant.surfaces.Sort((a, b) => a.lod - b.lod);
        return plant;
    }

    static GameObject Rock(string name, string skin)
    {
        var stone = Surface(skin, skin + "_d.jpg", skin + "_n.jpg", false, CoverArt, "HDRP/Lit");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CoverArt + name + ".fbx"));
        var lods = new LOD[3];
        float[] until = { 0.35f, 0.1f, 0.012f };
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial = stone;
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
            if (level == 1) model.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        }
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + "_look.prefab");
        // The terrain only needs a stand-in for placement.
        Object.DestroyImmediate(model.GetComponent<MeshCollider>());
        prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }

    public static Material Surface(string name, string colour, string normal, bool leaf, string art = Art, string shader = "WildCamping/Foliage")
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        if (colour != null) m.SetTexture("_BaseColorMap", Picture(art + colour, false, leaf));
        if (normal != null) m.SetTexture("_NormalMap", Picture(art + normal, true, false));
        m.SetFloat("_Smoothness", normal == null ? 0 : 0.2f);
        m.enableInstancing = true;
        if (leaf)
        {
            m.SetFloat("_AlphaCutoffEnable", 1);
            m.SetFloat("_AlphaCutoff", 0.4f);
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetFloat("_DoubleSidedNormalMode", normal == null ? 2 : 1);
            m.SetFloat("_MaterialID", normal == null ? 1 : 5); // near needles are translucent: the low sun glows through
            m.SetFloat("_Thickness", 0.6f);
            HDMaterial.SetDiffusionProfile(m, Leaves);
        }
        // HDRP only derives keywords for its own shaders, so set up as Lit and then swap.
        // The card pictures hold the bare scan colour, the near needles are toned down: match them, or far woods glow lime at noon.
        if (name.EndsWith("_card") || name.EndsWith("_far")) m.SetColor("_BaseColor", new Color(0.6f, 0.64f, 0.62f));
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find(shader);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Picture(string file, bool normal, bool cutout)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(file);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.alphaIsTransparency = cutout;
        importer.mipMapsPreserveCoverage = cutout;
        importer.alphaTestReferenceValue = 0.4f;
        importer.wrapMode = cutout || file.Contains("_card") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
    }

    static GameObject Tree(string name, Material bark, Material twig, Material card)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        var lods = new LOD[4];
        float[] until = { 1.1f, 0.42f, 0.17f, 0.002f };
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = mats[i].name.Contains("card") ? card : mats[i].name.Contains("twig") ? twig : bark;
            r.sharedMaterials = mats;
            int level = r.name[^1] - '0';
            lods[level] = new LOD(until[level], new Renderer[] { r });
        }
        if (!model.TryGetComponent<LODGroup>(out var group)) group = model.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.fadeMode = LODFadeMode.CrossFade;
        group.RecalculateBounds();
        PrefabUtility.SaveAsPrefabAsset(model, World + name + "_look.prefab");
        var trunk = model.AddComponent<CapsuleCollider>();
        trunk.radius = 0.22f;
        trunk.height = 12;
        trunk.center = Vector3.up * 6;
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, World + name + ".prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }
}
