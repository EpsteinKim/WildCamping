using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

/// Gives the player real fish and hands. Call after CampBuilder and ClimbBuilder: it replaces what stood in for them.
public static class BodyBuilder
{
    const string FishArt = "Assets/Art/Fish/", HandArt = "Assets/Art/Hands/";

    public static void Add(GameObject player, Terrain ground)
    {
        var trout = FishPrefab("trout", 0.44f);
        var angler = player.GetComponent<Angler>();
        var catfish = FishPrefab("catfish", 0.51f);
        (angler.trout, angler.minnow, angler.char_, angler.catfish) = (trout, FishPrefab("minnow", 0.48f), FishPrefab("char", 0.46f), catfish);
        angler.handle = Handle();
        var hands = player.AddComponent<Hands>();
        (hands.left, hands.right) = (ArmPrefab("arm_L", -1), ArmPrefab("arm_R", 1));
        var bounce = player.AddComponent<Bounce>();
        bounce.sun = GameObject.Find("Sun").GetComponent<Light>();
        // Only what stands still: things that are lit, burnt or picked up change their looks by themselves.
        string[] moving = { "Campfire", "Woodpile", "pot", "thermos", "lantern", "cup", "kettle" };
        var camp = GameObject.Find("Camp");
        bounce.props = camp ? camp.GetComponentsInChildren<MeshRenderer>().Where(r => !r.GetComponentsInParent<Transform>().Any(t => moving.Any(m => t.name.IndexOf(m, System.StringComparison.OrdinalIgnoreCase) >= 0))).ToArray() : new Renderer[0];
        if (player.TryGetComponent<Camper>(out var camper))
        {
            foreach (var (k, name, model) in new[] { (0, "trout", trout), (1, "catfish", catfish) })
            {
                ref var roast = ref camper.roasts[k];
                (roast.shape, roast.lengthAtKg) = (Still(model, name), model.lengthAtKg);
                var skin = roast.skin;
                skin.SetTexture("_BaseColorMap", Picture(FishArt + name + "_d.jpg", false, true));
                skin.SetTexture("_NormalMap", Picture(FishArt + name + "_n.jpg", true));
                skin.SetTexture("_MaskMap", Picture(FishArt + name + "_m.png", false));
                HDMaterial.ValidateMaterial(skin);
                EditorUtility.SetDirty(skin);
            }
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

    static Arm ArmPrefab(string name, int side)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(HandArt + name + ".fbx");
        (importer.materialImportMode, importer.importAnimation, importer.animationType) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.Generic);
        (importer.avatarSetup, importer.skinWeights, importer.maxBonesPerVertex) = (ModelImporterAvatarSetup.NoAvatar, ModelImporterSkinWeights.Custom, 4);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();

        var skin = Lit(HandArt + "skin.mat");
        skin.SetTexture("_BaseColorMap", Picture(HandArt + "skin_d.jpg", false, true));
        skin.SetTexture("_NormalMap", Picture(HandArt + "skin_n.jpg", true));
        skin.SetTexture("_MaskMap", Picture(HandArt + "skin_m.png", false));
        skin.SetFloat("_MaterialID", 0); // light goes a little way into skin
        HDMaterial.SetDiffusionProfile(skin, SkinLight());
        Done(skin);
        var coat = Lit(HandArt + "sleeve.mat");
        coat.SetTexture("_BaseColorMap", Picture(HandArt + "cloth_d.jpg", false, true));
        coat.SetTexture("_NormalMap", Picture(HandArt + "cloth_n.jpg", true));
        coat.SetColor("_BaseColor", new Color(0.3f, 0.42f, 0.42f));
        coat.SetFloat("_Smoothness", 0.22f);
        coat.SetFloat("_DoubleSidedEnable", 1);
        Done(coat);

        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HandArt + name + ".fbx"));
        model.transform.SetParent(root.transform, false);
        foreach (var old in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(old);
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.sharedMaterial = r.name == "skin" ? skin : coat;
            r.updateWhenOffscreen = true; // the bones move far from where the model was made
        }
        root.AddComponent<Arm>().side = side;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, HandArt + name + ".prefab").GetComponent<Arm>();
        Object.DestroyImmediate(root);
        return prefab;
    }

    static DiffusionProfileSettings SkinLight()
    {
        var profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/SkinDiffusionProfile.asset");
        // A profile works only when the scene's volume lists it.
        foreach (var volume in Object.FindObjectsByType<UnityEngine.Rendering.Volume>())
            if (volume.sharedProfile && volume.sharedProfile.TryGet<DiffusionProfileList>(out var list) && !list.diffusionProfiles.value.Contains(profile))
            {
                list.diffusionProfiles.Override(list.diffusionProfiles.value.Append(profile).ToArray());
                EditorUtility.SetDirty(list);
            }
        return profile;
    }

    static GameObject Handle()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(HandArt + "rod.fbx");
        (importer.importAnimation, importer.bakeAxisConversion) = (false, false);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        Material Plain(string name, Color colour, float smoothness, float metal)
        {
            var m = Lit(HandArt + "rod_" + name + ".mat");
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metal);
            Done(m);
            return m;
        }
        var looks = new System.Collections.Generic.Dictionary<string, Material>
        {
            ["cork"] = Plain("cork", Color.white, 0.18f, 0), ["dark"] = Plain("dark", new Color(0.03f, 0.033f, 0.038f), 0.68f, 0.3f), ["metal"] = Plain("metal", new Color(0.62f, 0.63f, 0.65f), 0.72f, 1),
            ["rubber"] = Plain("rubber", new Color(0.025f, 0.025f, 0.025f), 0.35f, 0), ["line"] = Plain("line", new Color(0.62f, 0.68f, 0.6f), 0.55f, 0),
        };
        looks["cork"].SetTexture("_BaseColorMap", Picture(HandArt + "cork_d.jpg", false, true));
        looks["cork"].SetTexture("_NormalMap", Picture(HandArt + "cork_n.jpg", true));
        Done(looks["cork"]);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HandArt + "rod.fbx"));
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => looks[m.name]).ToArray();
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, HandArt + "rod.prefab");
        Object.DestroyImmediate(model);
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
