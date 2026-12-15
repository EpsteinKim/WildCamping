using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Gives the player real fish and hands. Call after CampBuilder and ClimbBuilder: it replaces what stood in for them.
public static class BodyBuilder
{
    const string FishArt = "Assets/Art/Fish/";

    public static void Add(GameObject player, Terrain ground)
    {
        var trout = FishPrefab("trout", 0.44f);
        FishPrefab("minnow", 0.48f);
        FishPrefab("char", 0.46f);
        var angler = player.GetComponent<Angler>();
        angler.trout = trout;
        if (player.TryGetComponent<Camper>(out var camper))
        {
            camper.fishShape = Still(trout, "trout");
            var skin = camper.fishSkin;
            skin.SetTexture("_BaseColorMap", Picture(FishArt + "trout_d.jpg", false, true));
            skin.SetTexture("_NormalMap", Picture(FishArt + "trout_n.jpg", true));
            skin.SetTexture("_MaskMap", Picture(FishArt + "trout_m.png", false));
            HDMaterial.ValidateMaterial(skin);
            EditorUtility.SetDirty(skin);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("BODY ADDED");
    }

    static Fish FishPrefab(string name, float lengthAtKg)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(FishArt + name + ".fbx");
        (importer.materialImportMode, importer.importAnimation, importer.animationType) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.Generic); // None would drop the skin weights
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();

        var skins = new[] { Lit(FishArt + name + ".mat"), Lit(FishArt + name + "_fins.mat") };
        foreach (var skin in skins)
        {
            skin.SetTexture("_BaseColorMap", Picture(FishArt + name + "_d.jpg", false, true));
            skin.SetTexture("_NormalMap", Picture(FishArt + name + "_n.jpg", true));
            skin.SetTexture("_MaskMap", Picture(FishArt + name + "_m.png", false));
            skin.SetFloat("_NormalScale", 1.3f);
            // Water on the skin: a thin clear layer over the scales.
            skin.SetFloat("_CoatMask", 0.5f);
        }
        skins[1].SetFloat("_MaterialID", 5); // the sun shines through fins
        skins[1].SetFloat("_Thickness", 0.35f);
        HDMaterial.SetDiffusionProfile(skins[1], Forest.Leaves);
        foreach (var skin in skins) Done(skin);

        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FishArt + name + ".fbx"));
        model.transform.SetParent(root.transform, false);
        foreach (var old in model.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(old);
        foreach (var old in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(old);
        var lods = model.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
        float[] until = { 0.2f, 0.06f, 0.006f };
        foreach (var r in lods) { r.sharedMaterials = skins; r.quality = SkinQuality.Bone2; r.localBounds = new Bounds(r.localBounds.center, r.localBounds.size * 1.6f); }
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(lods.Select((r, k) => new LOD(until[k], new Renderer[] { r })).ToArray());
        group.RecalculateBounds();
        root.AddComponent<Fish>().lengthAtKg = lengthAtKg;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, FishArt + name + ".prefab").GetComponent<Fish>();
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// The fish as one stiff mesh, for roasting on a stick.
    static Mesh Still(Fish prefab, string name)
    {
        var copy = Object.Instantiate(prefab);
        var skin = copy.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).First();
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var to = copy.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        mesh.vertices = mesh.vertices.Select(to.MultiplyPoint3x4).ToArray();
        mesh.normals = mesh.normals.Select(n => to.MultiplyVector(n).normalized).ToArray();
        mesh.triangles = mesh.triangles; // one material
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        Object.DestroyImmediate(copy.gameObject);
        string path = FishArt + name + "_still.asset";
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (asset) { EditorUtility.CopySerialized(mesh, asset); asset.name = name + "_still"; return asset; }
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material Lit(string path)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        return m;
    }

    static void Done(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }

    static Texture2D Picture(string path, bool normal, bool colour = false)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        (importer.sRGBTexture, importer.maxTextureSize, importer.anisoLevel, importer.alphaIsTransparency) = (colour, 4096, 8, false);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
