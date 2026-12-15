using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Imports the fir models made by Tools/make_trees.py and plants them on the terrain.
public static class Forest
{
    const string Art = "Assets/Art/Trees/", World = "Assets/World/";

    public static DiffusionProfileSettings Leaves => AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(
        "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");

    public static void Plant(Terrain ground, Vector3 camp)
    {
        var bark = Surface("bark", "bark_d.jpg", "bark_n.jpg", false);
        var twig = Surface("twig", "twig_d.png", "twig_n.jpg", true);
        var kinds = new List<TreePrototype>();
        foreach (var name in new[] { "fir_a", "fir_b", "fir_c" })
            kinds.Add(new TreePrototype { prefab = Tree(name, bark, twig, Surface(name + "_card", name + "_card.png", null, true)) });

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
                if (y < 2.6f || roll > density || data.GetSteepness(u, v) > 34) continue;
                if (new Vector2(px - Landscape.Size / 2 - camp.x, pz - Landscape.Size / 2 - camp.z).sqrMagnitude < 45 * 45) continue;
                // Shorter towards the tree line and at the edge of a wood.
                float size = Mathf.Lerp(0.55f, 1.25f, R() * 0.5f + Mathf.Clamp01((wood - 0.42f) * 3) * 0.5f) * Mathf.Lerp(0.5f, 1, treeLine);
                trees.Add(new TreeInstance
                {
                    position = new Vector3(u, 0, v), prototypeIndex = rng.Next(3), rotation = R() * Mathf.PI * 2,
                    heightScale = size, widthScale = size * (0.9f + R() * 0.2f), color = Color.white, lightmapColor = Color.white,
                });
            }
        data.SetTreeInstances(trees.ToArray(), true);
        ground.drawTreesAndFoliage = false;
        var forest = new GameObject("Forest").AddComponent<Trees>();
        forest.ground = ground;
        forest.looks = kinds.ConvertAll(k => AssetDatabase.LoadAssetAtPath<GameObject>(World + k.prefab.name + "_look.prefab")).ToArray();
        Debug.Log("TREES " + trees.Count);
    }

    static Material Surface(string name, string colour, string normal, bool leaf)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        m.SetTexture("_BaseColorMap", Picture(colour, false, leaf));
        if (normal != null) m.SetTexture("_NormalMap", Picture(normal, true, false));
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
        HDMaterial.ValidateMaterial(m);
        m.shader = Shader.Find("WildCamping/Foliage");
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Picture(string file, bool normal, bool cutout)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.alphaIsTransparency = cutout;
        importer.mipMapsPreserveCoverage = cutout;
        importer.alphaTestReferenceValue = 0.4f;
        importer.wrapMode = file.StartsWith("bark") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }

    static GameObject Tree(string name, Material bark, Material twig, Material card)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        var lods = new LOD[4];
        float[] until = { 0.6f, 0.21f, 0.09f, 0.002f };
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
