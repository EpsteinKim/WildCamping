using System.Collections.Generic;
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
        var angler = player.GetComponent<Angler>();
        angler.fishes = Fishes();
        angler.handle = Handle();
        var hands = player.AddComponent<Hands>();
        (hands.left, hands.right) = (ArmPrefab("arm_L", -1), ArmPrefab("arm_R", 1));
        var bounce = player.AddComponent<Bounce>();
        bounce.sun = GameObject.Find("Sun").GetComponent<Light>();
        // Only what stands still: things that are lit, burnt or picked up change their looks by themselves.
        string[] moving = { "Campfire", "Woodpile", "pot", "thermos", "lantern", "cup", "kettle" };
        var camp = GameObject.Find("Camp");
        bounce.props = camp ? camp.GetComponentsInChildren<MeshRenderer>().Where(r => !r.GetComponentsInParent<Transform>().Any(t => moving.Any(m => t.name.IndexOf(m, System.StringComparison.OrdinalIgnoreCase) >= 0))).ToArray() : new Renderer[0];
        if (player.TryGetComponent<Camper>(out var camper)) Roasts(camper, angler);
        AssetDatabase.SaveAssets();
        Debug.Log("BODY ADDED");
    }

    /// The meshes, bones and pictures of each look on the stick.
    internal static void Roasts(Camper camper, Angler angler)
    {
        for (int k = 0; k < camper.roasts.Length; k++)
        {
            var kind = k == 0 ? Species.All[0] : Species.Of(camper.roasts[k].kind); // the first stands for every kind without a look of its own
            var (name, model) = (kind.model, angler.fishes[System.Array.IndexOf(Species.Models, kind.model)]);
            ref var roast = ref camper.roasts[k];
            (roast.shape, roast.lengthAtKg) = (Still(model, name), model.lengthAtKg);
            (roast.bones, roast.spine) = Skeleton(roast.shape, name);
            roast.spine.z = kind.white ? 1 : 0;
            var skin = roast.skin;
            skin.SetTexture("_BaseColorMap", Picture(FishArt + name + "_d.jpg", false, true));
            skin.SetTexture("_NormalMap", Picture(FishArt + name + "_n.jpg", true));
            skin.SetTexture("_MaskMap", Picture(FishArt + name + "_m.png", false));
            // Bites are cut out of it, and the flesh is drawn on the inside of the far skin.
            skin.SetFloat("_AlphaCutoffEnable", 1);
            skin.SetFloat("_AlphaCutoff", 0.01f);
            skin.SetFloat("_DoubleSidedEnable", 1);
            // HDRP sets the keywords of its own shaders only.
            var heat = skin.shader;
            skin.shader = Shader.Find("HDRP/Lit");
            HDMaterial.ValidateMaterial(skin);
            skin.shader = heat;
            skin.EnableKeyword("_ROASTED");
            EditorUtility.SetDirty(skin);
        }
    }

    internal static Fish[] Fishes() => Species.Models.Select(m => FishPrefab(m, Species.All.First(s => s.model == m).lengthAtKg)).ToArray();

    static Fish FishPrefab(string name, float lengthAtKg)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(FishArt + name + ".fbx");
        (importer.materialImportMode, importer.importAnimation, importer.animationType) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.Generic); // None would drop the skin weights
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();

        var skins = new[] { Lit(FishArt + name + ".mat"), Lit(FishArt + name + "_fins.mat") };
        foreach (var skin in skins)
        {
            skin.shader = Shader.Find("HDRP/Lit"); // Done knows no other
            skin.SetTexture("_BaseColorMap", Picture(FishArt + name + "_d.jpg", false, true));
            skin.SetTexture("_NormalMap", Picture(FishArt + name + "_n.jpg", true));
            skin.SetTexture("_MaskMap", Picture(FishArt + name + "_m.png", false));
            skin.SetFloat("_NormalScale", 1.3f);
            // Water on the skin: a thin clear layer over the scales.
            skin.SetFloat("_CoatMask", 0.5f);
            if (name == "eel") skin.SetFloat("_CoatMask", 1); // all slime
            // An eel's slime is no mirror: with the sun behind it, it carries a broad rim of light.
            if (name == "eel") skin.SetFloat("_SmoothnessRemapMax", 0.72f);
            if (name == "catfish") skin.SetFloat("_CoatMask", 0);
            if (name == "minnow") { skin.SetColor("_BaseColor", new Color(1.10f, 1.12f, 1.14f)); skin.SetFloat("_SmoothnessRemapMin", 0.40f); skin.SetFloat("_CoatMask", 1); }
            if (name == "smelt") { skin.SetColor("_BaseColor", new Color(1.12f, 1.15f, 1.18f)); skin.SetFloat("_SmoothnessRemapMin", 0.45f); skin.SetFloat("_CoatMask", 1); }
        }
        // The silver of the scales shifts in colour with the angle, as mother-of-pearl does; an eel and a catfish have only slime.
        float pearl = name switch { "smelt" => 0.6f, "minnow" or "trout" or "masu" => 0.45f, "taimen" => 0.35f, "crucian" or "carp" or "lenok" => 0.28f, "char" => 0.2f, _ => 0 };
        skins[0].SetFloat("_MaterialID", pearl > 0 ? 3 : 1);
        if (name == "eel") { skins[0].SetFloat("_MaterialID", 4); skins[0].SetColor("_SpecularColor", new Color(0.30f, 0.28f, 0.23f)); } // twice the mirror of bare skin: at dusk only the sky on its slime shows it, warmer than that sky, which made it a blue hose at noon
        skins[0].SetFloat("_MetallicRemapMax", 1); // the red of the mask is the silver of the scales; trout, char and minnow kept a 0 from an older builder and were matt
        skins[0].SetFloat("_DoubleSidedEnable", 1); // the seams between skin and fins have small gaps: at a catfish's tail the lake shone through them
        skins[0].SetFloat("_DoubleSidedNormalMode", 1);
        skins[0].SetFloat("_ReceivesSSR", 0); // of what is on the picture the silver mirrored the stones beside it: let go, a masu was a fish of glass
        skins[0].EnableKeyword("_DISABLE_SSR");
        skins[0].SetFloat("_IridescenceMask", pearl);
        skins[0].SetFloat("_IridescenceThickness", 0.42f);
        skins[1].SetFloat("_MaterialID", 5); // the sun shines through fins
        skins[1].SetFloat("_Thickness", 0.2f);
        skins[1].SetFloat("_TransmissionMask", 0.3f); // at 1 they shone by themselves beside a dark flank
        skins[1].SetTexture("_TransmissionMaskMap", skins[1].GetTexture("_MaskMap")); // its red says on fins where light passes: breast and belly fins lie on the body, and shone in the evening
        skins[1].SetFloat("_MetallicRemapMax", 0);
        skins[1].SetFloat("_CoatMask", 0.1f);
        skins[1].SetFloat("_DoubleSidedEnable", 1); // one thin sheet
        skins[1].SetFloat("_DoubleSidedNormalMode", 1);
        HDMaterial.SetDiffusionProfile(skins[1], Forest.Leaves);
        // What is behind a fin shows between its rays. Under water Fish.Aired gives them the solid material below.
        skins[1].SetTexture("_BaseColorMap", Picture(FishArt + name + "_f.png", false, true));
        HDMaterial.SetSurfaceType(skins[1], true);
        HDMaterial.SetRenderingPass(skins[1], HDMaterial.RenderingPass.Default);
        skins[1].SetFloat("_TransparentWritingMotionVec", 1);
        skins[1].SetFloat("_TransparentDepthPrepassEnable", 0); // it hid the water behind a fin: a black rim beside the tail
        foreach (var skin in skins)
        {
            Done(skin);
            int queue = skin.renderQueue;
            skin.shader = Shader.Find("WildCamping/FishSkin"); // what a wet skin mirrors, and where; Fish.Wet takes it back as it dries
            skin.renderQueue = queue;
            if (skin == skins[0] && name is not ("eel" or "catfish")) // in the sun the back glints scale by scale: smooth, it was one white field behind the head
            {
                skin.SetFloat("_Ripple", 0.9f); skin.SetFloat("_SmoothnessRemapMax", 1.06f);
                skin.SetFloat("_NormalScale", name == "crucian" ? 2.8f : name == "carp" ? 2.5f : 2.4f); // the light has to follow the edges of large scales; waves of the film wider than a scale made lumps of it
            }
            if (skin == skins[0]) { bool large = name is "carp" or "crucian", scaled = name is not ("eel" or "catfish"); skin.SetFloat("_Waves", large ? 0.3f : scaled ? 0.4f : 1); skin.SetFloat("_WaveSize", large ? 0.5f : scaled ? 1.6f : 1); /* on small scales the wet gleam gathers in pools, on large ones it follows their edges; finer and higher it was grit */ skin.SetFloat("_Sheen", 0.05f); skin.SetFloat("_Glints", name == "eel" ? 0.25f : name is "crucian" or "carp" ? 0.07f : 0.12f); skin.SetFloat("_Shut", name == "eel" ? 0.45f : 1); } // an eel hangs upright, all of it flank: shut, it was a dull strap
            if (skin == skins[0] && name == "catfish") // bare skin, dark and slimy, with a few small hard lights: a broad gleam was chrome, higher waves were scales
            {
                skin.SetFloat("_Waves", 0.5f); skin.SetFloat("_Ripple", 1); skin.SetFloat("_Sheen", 0.02f); skin.SetFloat("_Glints", 0); skin.SetFloat("_SmoothnessRemapMax", 1.1f);
            }
        }
        var sunk = Lit(FishArt + name + "_sunk.mat");
        sunk.CopyPropertiesFromMaterial(skins[1]);
        HDMaterial.SetSurfaceType(sunk, false);
        HDMaterial.SetAlphaClipping(sunk, true);
        HDMaterial.SetAlphaCutoff(sunk, 0.3f);
        sunk.SetFloat("_ReceivesSSR", 0);
        Done(sunk);

        var root = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FishArt + name + ".fbx"));
        model.transform.SetParent(root.transform, false);
        foreach (var old in model.GetComponentsInChildren<LODGroup>()) Object.DestroyImmediate(old);
        foreach (var old in model.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(old);
        var lods = model.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).ToArray();
        float[] until = { 0.2f, 0.06f, 0.006f };
        foreach (var r in lods) { r.sharedMaterials = Flesh(r.sharedMesh) == 0 ? skins : new[] { skins[1], skins[0] }; r.quality = r == lods[0] ? SkinQuality.Bone4 : SkinQuality.Bone2; // near: two of the spine and the fin's own
            r.localBounds = new Bounds(r.localBounds.center, r.localBounds.size * 1.6f); }
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(lods.Select((r, k) => new LOD(until[k], new Renderer[] { r })).ToArray());
        group.RecalculateBounds();
        var made = root.AddComponent<Fish>();
        (made.lengthAtKg, made.kind, made.sunk) = (lengthAtKg, name, sunk);
        (made.belly, made.tail, made.loin, made.scales) = Girths(made, lods[0]);
        made.round = Skin(made, lods[0]);
        made.lip = Lip(made, lods[0]);
        if (System.IO.File.Exists(FishArt + name + "_dress_d.jpg")) made.dress = Picture(FishArt + name + "_dress_d.jpg", false, true);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, FishArt + name + ".prefab").GetComponent<Fish>();
        Object.DestroyImmediate(root);
        return prefab;
    }

    internal static Arm ArmPrefab(string name, int side)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(HandArt + name + ".fbx");
        (importer.materialImportMode, importer.importAnimation, importer.animationType) = (ModelImporterMaterialImportMode.None, false, ModelImporterAnimationType.Generic);
        (importer.avatarSetup, importer.skinWeights, importer.maxBonesPerVertex) = (ModelImporterAvatarSetup.NoAvatar, ModelImporterSkinWeights.Custom, 4);
        (importer.importBlendShapes, importer.importBlendShapeNormals) = (true, ModelImporterNormals.Calculate);
        importer.normalSmoothingAngle = 180; // skin has no hard edges
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();

        var skin = Lit(HandArt + "skin.mat");
        skin.shader = Shader.Find("HDRP/Lit"); // Done knows no other
        skin.SetTexture("_BaseColorMap", Picture(HandArt + "skin_d.jpg", false, true));
        skin.SetTexture("_NormalMap", Picture(HandArt + "skin_n.jpg", true));
        skin.SetTexture("_MaskMap", Picture(HandArt + "skin_m.png", false));
        Water(skin, "skin_w.png", 9.5f);
        skin.SetTexture("_ThicknessMap", null);
        skin.SetFloat("_MaterialID", 0); // light goes a little way into skin
        // Red light through fingers and webs, as thick as the fire's shadow map says they are. Bounce turns it up before the hearth only: the sun goes through thick things without shadow, and fingers glowed red behind rock.
        skin.SetFloat("_TransmissionEnable", 1);
        skin.SetFloat("_TransmissionMask", 0);
        skin.SetFloat("_CoatMask", 0.01f); // above 0 for the shader to know it: Bounce
        skin.SetFloat("_Thickness", 0.6f); // of 8 mm, the least there is; Bounce.Facing goes by it and by `Through`
        HDMaterial.SetDiffusionProfile(skin, SkinLight());
        Done(skin);
        skin.shader = Shader.Find("WildCamping/HandSkin"); // the shade of a hold
        var shade = Lit(HandArt + "held_shade.mat");
        shade.shader = Shader.Find("WildCamping/HeldShade");
        shade.renderQueue = -1;
        EditorUtility.SetDirty(shade);
        var coat = Lit(HandArt + "sleeve.mat");
        coat.SetTexture("_BaseColorMap", Picture(HandArt + "sleeve_d.jpg", false, true));
        coat.SetTexture("_NormalMap", Picture(HandArt + "sleeve_n.jpg", true));
        coat.SetTexture("_MaskMap", Picture(HandArt + "sleeve_m.png", false));
        coat.SetFloat("_AORemapMin", 0.7f); // folds half a centimetre deep still see much of the sky: with all of the picture's shade the crook of the elbow was a black smudge
        Water(coat, "sleeve_w.png", 1); // its meta repeats it round the sleeve only
        // The world's floors are dark (needles 0.06 of the light), the eye opens for them, and cloth of 0.12 was cream in a sun fleck: dark olive, 0.07, and tanned skin.
        coat.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f));
        skin.SetColor("_BaseColor", new Color(0.94f, 0.94f, 0.94f));
        coat.SetFloat("_NormalScale", 0.5f); // at 1 the gathers behind the cuff looked like crumpled foil
        coat.SetFloat("_DoubleSidedEnable", 1);
        // Cloth is dull. With the shine of paint it mirrored the sky at every edge: grey instead of olive, with white rims, and most among trees, where there is no sky to mirror.
        coat.SetFloat("_MaterialID", 4);
        coat.SetColor("_SpecularColor", Color.black); // the least above it still gives half a mirror at the edges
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
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows) = (shade, UnityEngine.Rendering.ShadowCastingMode.Off, false);
        root.AddComponent<Arm>().side = side;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, HandArt + name + ".prefab").GetComponent<Arm>();
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// What water does to a material, as its detail map; Arm.cs turns it up from nothing.
    static void Water(Material m, string picture, float tiles)
    {
        m.SetTexture("_DetailMap", Picture(HandArt + picture, false));
        m.SetTextureScale("_DetailMap", Vector2.one * tiles);
        foreach (var scale in new[] { "_DetailAlbedoScale", "_DetailNormalScale", "_DetailSmoothnessScale" }) m.SetFloat(scale, 0);
    }

    /// Worlds built before the skin had its own light do not list it, and there the hands are magenta: every check that opens the scene has it listed.
    [InitializeOnLoadMethod] static void Listed() => UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, _) => { if (AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(HandArt + "skin_light.asset")) SkinLight(); };

    static readonly Color Through = new(4.8f, 0.9f, 0.3f);
    static DiffusionProfileSettings SkinLight()
    {
        // HDRP's own for skin, but more red comes through.
        const string path = HandArt + "skin_light.asset";
        var profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(path);
        if (!profile)
        {
            AssetDatabase.CopyAsset("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/SkinDiffusionProfile.asset", path);
            profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(path);
        }
        if (profile.transmissionTint != Through)
        {
            profile.transmissionTint = Through;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }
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
            // Anodised aluminium, dark: a metal that shows the sky only dimly. The spool is anodised too, in gold, so that it does not read as white plastic.
            ["cork"] = Plain("cork", Color.white, 0.18f, 0), ["dark"] = Plain("dark", new Color(0.045f, 0.048f, 0.055f), 0.62f, 1), ["metal"] = Plain("metal", new Color(0.7f, 0.7f, 0.72f), 0.88f, 1),
            ["rubber"] = Plain("rubber", new Color(0.025f, 0.025f, 0.025f), 0.35f, 0), ["line"] = Plain("line", new Color(0.36f, 0.44f, 0.36f), 0.8f, 0),
            ["spool"] = Plain("spool", new Color(0.55f, 0.42f, 0.24f), 0.62f, 1),
        };
        looks["cork"].SetTexture("_BaseColorMap", Picture(HandArt + "cork_d.jpg", false, true));
        looks["cork"].SetTexture("_NormalMap", Picture(HandArt + "cork_n.jpg", true));
        Done(looks["cork"]);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HandArt + "rod.fbx"));
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => looks[r.name == "spool" && m.name == "metal" ? "spool" : m.name]).ToArray();
        var prefab = PrefabUtility.SaveAsPrefabAsset(model, HandArt + "rod.prefab");
        Object.DestroyImmediate(model);
        return prefab;
    }

    /// Unity numbers the materials by the first face that wears them, and in the masu that is a fin: its body wore the fins' see-through material. The body has the most faces.
    internal static int Flesh(Mesh mesh) => mesh.subMeshCount > 1 && mesh.GetSubMesh(1).indexCount > mesh.GetSubMesh(0).indexCount ? 1 : 0;

    /// Measures the fish as they are anew, without building them.
    public static void Girths()
    {
        foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { FishArt.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root.TryGetComponent<Fish>(out var fish))
            {
                var near = root.GetComponentsInChildren<SkinnedMeshRenderer>().OrderBy(r => r.name).First();
                (fish.belly, fish.tail, fish.loin, fish.scales) = Girths(fish, near);
                fish.lip = Lip(fish, near);
                fish.round = Skin(fish, near);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"GIRTHS {fish.kind}: lip {fish.lip * 1000}, tail {fish.tail * 1000}, loin {fish.loin * 1000}, scales {fish.scales:0.00}");
            }
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// Fish.lip: where jaw and skull share the skin, high and wide; further down they share the throat, further in the lining of the mouth.
    static Vector3 Lip(Fish fish, SkinnedMeshRenderer skin)
    {
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var to = fish.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        var all = mesh.vertices;
        Object.DestroyImmediate(mesh);
        int jaw = System.Array.FindIndex(skin.bones, b => b.name == "jaw");
        var weights = skin.sharedMesh.boneWeights;
        float Jaw(BoneWeight w) => (w.boneIndex0 == jaw ? w.weight0 : 0) + (w.boneIndex1 == jaw ? w.weight1 : 0) + (w.boneIndex2 == jaw ? w.weight2 : 0) + (w.boneIndex3 == jaw ? w.weight3 : 0);
        var best = Enumerable.Range(0, all.Length).Where(i => Jaw(weights[i]) is > 0.25f and < 0.75f).Select(i => to.MultiplyPoint3x4(all[i])).OrderByDescending(p => p.y + 0.6f * Mathf.Abs(p.x)).First();
        return new Vector3(Mathf.Abs(best.x), best.y, best.z);
    }

    /// Fish.round. Seen from outside, so that nothing in its mouth counts.
    static float[] Skin(Fish fish, SkinnedMeshRenderer skin)
    {
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var to = fish.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        var all = mesh.vertices.Select(to.MultiplyPoint3x4).ToArray();
        var faces = mesh.GetTriangles(Flesh(mesh));
        Object.DestroyImmediate(mesh);
        var made = new float[210];
        for (int cut = 0; cut <= 20; cut++)
        {
            float z = -Mathf.Clamp(cut / 20f, 0.004f, 0.996f);
            // Where the slice cuts the faces, as short lines.
            var lines = new List<(Vector2 a, Vector2 b)>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                var on = new List<Vector2>();
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = all[faces[i + e]], b = all[faces[i + (e + 1) % 3]];
                    if (a.z < z != b.z < z) on.Add(Vector2.Lerp(a, b, (z - a.z) / (b.z - a.z)));
                }
                if (on.Count == 2) lines.Add((on[0], on[1]));
            }
            // The farthest skin from a point in one direction, 0 if there is none.
            float Far(Vector2 at, Vector2 way) => lines.Select(l =>
            {
                Vector2 u = l.b - l.a, v = l.a - at;
                float d = way.x * u.y - way.y * u.x;
                if (Mathf.Abs(d) < 1e-12f) return 0;
                float s = (way.y * v.x - way.x * v.y) / d;
                return s is >= 0 and <= 1 ? Mathf.Max(0, (v.x * u.y - v.y * u.x) / d) : 0;
            }).DefaultIfEmpty(0).Max();
            float middle = (Far(new Vector2(0, -1), Vector2.up) - Far(new Vector2(0, 1), Vector2.down)) / 2;
            made[cut * 10] = middle;
            for (int a = 0; a < 9; a++) made[cut * 10 + 1 + a] = Far(new Vector2(0, middle), new Vector2(Mathf.Sin(a * Mathf.PI / 8), Mathf.Cos(a * Mathf.PI / 8)));
        }
        return made;
    }

    /// Fish.belly, tail, loin and scales, for the hands that hold it.
    static (Vector3, Vector3, Vector3, float) Girths(Fish fish, SkinnedMeshRenderer skin)
    {
        var mesh = new Mesh();
        skin.BakeMesh(mesh, true);
        var to = fish.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
        var all = mesh.vertices;
        var points = mesh.GetIndices(Flesh(mesh)).Distinct().Select(i => to.MultiplyPoint3x4(all[i])).ToArray(); // without the fins
        Object.DestroyImmediate(mesh);
        Vector3 Slice(float at)
        {
            var ring = points.Where(p => Mathf.Abs(-p.z - at) < 0.012f).ToArray();
            if (ring.Length == 0) return default;
            var across = ring.Select(p => Mathf.Abs(p.x)).OrderBy(x => x).ToArray();
            float wide = across[across.Length * 9 / 10];
            var flesh = ring.Where(p => Mathf.Abs(p.x) >= wide * 0.35f && Mathf.Abs(p.x) <= wide).Select(p => p.y).OrderBy(y => y).ToArray();
            return new Vector3(wide, flesh[flesh.Length / 50], flesh[flesh.Length * 49 / 50]);
        }
        var cuts = new[] { 0.33f, 0.4f, 0.45f }.Select(Slice).ToArray();
        float Median(System.Func<Vector3, float> of) => cuts.Select(of).OrderBy(x => x).ElementAt(1);
        var belly = new Vector3(Median(c => c.x), Median(c => c.y), Median(c => c.z));
        belly.y = Mathf.Max(belly.y, -2.35f * belly.x); // some older models have the belly fins in the skin's mesh
        float joint = -fish.transform.InverseTransformPoint(fish.GetComponentsInChildren<Transform>().First(t => t.name == "tail_1").position).z;
        // From the loins back a fish only grows thinner: what goes deeper there is a fin in the skin's mesh.
        Vector3 Root(float at)
        {
            var cut = Slice(at);
            for (float a = 0.6f; a < at; a += 0.02f)
                if (Slice(a) is { x: > 0 } s) (cut.y, cut.z) = (Mathf.Max(cut.y, s.y), Mathf.Min(cut.z, s.z));
            cut.y = Mathf.Max(cut.y, -1.3f * cut.z);
            return cut;
        }
        float end = joint;
        while (end < 0.95f && Slice(end + 0.01f).x > 0.008f) end += 0.01f; // the fin is a sheet
        return (belly, Root(joint), Root(joint - 0.1f), end - joint);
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
        return Keep(mesh, name + "_still");
    }

    static Mesh Keep(Mesh mesh, string name)
    {
        string path = FishArt + name + ".asset";
        mesh.name = name;
        var asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (asset) { EditorUtility.CopySerialized(mesh, asset); asset.name = name; asset.UploadMeshData(false); EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); return asset; } // without the upload the old triangles stay on the card for the rest of the run: a roasting catfish burst into sheets
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// Backbone, ribs and spines that fit inside a fish lying along z with its snout at the front. Also the backbone's height at the tail and at the snout, in lengths above the lowest point.
    static (Mesh, Vector3) Skeleton(Mesh body, string name)
    {
        var points = body.vertices;
        var box = body.bounds;
        float size = box.size.z, tail = box.min.z;
        // Half width, belly and back at a place along the fish, without the fins, which are thin.
        (float wide, float low, float high) Slice(float at)
        {
            var ring = points.Where(p => Mathf.Abs((p.z - tail) / size - at) < 0.012f).ToArray();
            var across = ring.Select(p => Mathf.Abs(p.x)).OrderBy(x => x).ToArray();
            float wide = across[across.Length * 9 / 10];
            var flesh = ring.Where(p => Mathf.Abs(p.x) > wide * 0.35f && Mathf.Abs(p.x) <= wide).Select(p => p.y).OrderBy(y => y).ToArray();
            return (wide, flesh[flesh.Length / 50], flesh[flesh.Length * 49 / 50]);
        }
        float Middle(float at) { var (_, low, high) = Slice(at); return Mathf.Lerp(low, high, 0.6f); }
        float back = Middle(0.2f), front = Middle(0.7f), rise = (front - back) / 0.5f;
        float Height(float at) => back + (at - 0.2f) * rise;

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        void Rod(Vector3[] path, System.Func<int, float> radius, int sides)
        {
            int first = verts.Count;
            for (int i = 0; i < path.Length; i++)
            {
                var way = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                var turn = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
                for (int s = 0; s < sides; s++)
                {
                    verts.Add(path[i] + turn * Quaternion.Euler(0, 0, s * 360f / sides) * Vector3.up * (radius(i) * size));
                    if (i == path.Length - 1) continue;
                    int a = first + i * sides + s, b = first + i * sides + (s + 1) % sides;
                    tris.AddRange(new[] { a, b, a + sides, b, b + sides, a + sides });
                }
            }
        }
        Vector3 On(float at) => new(0, Height(at), tail + at * size);
        const float From = 0.08f, To = 0.86f, Step = 0.019f;
        int joints = (int)((To - From) / Step);
        // Each vertebra is waisted.
        Rod(Enumerable.Range(0, joints * 4 + 1).Select(i => On(From + i * Step / 4)).ToArray(), i => Mathf.Lerp(0.0055f, 0.0105f, i / (joints * 4f)) * (i % 4 == 2 ? 0.65f : i % 4 == 0 ? 1.1f : 0.85f), 8);
        for (int j = 1; j < joints; j++)
        {
            float at = From + j * Step;
            var (wide, low, high) = Slice(at);
            var root = On(at);
            // Thin and few, as they show once the flesh is off: every other spine above and below, ribs only in the front half, a dozen a side
            // (one on every joint read as a comb and a plate of teeth).
            if (j % 2 == 1) continue;
            Vector3[] Blade(float far) => Enumerable.Range(0, 4).Select(i => root + new Vector3(0, far * i / 3, -Mathf.Abs(far) * 0.6f * i / 3)).ToArray();
            float Thin(int i) => Mathf.Lerp(0.0016f, 0.0006f, i / 3f);
            Rod(Blade((high - root.y) * 0.55f), Thin, 4);
            if (at < 0.5f) { Rod(Blade((low - root.y) * 0.55f), Thin, 4); continue; }
            foreach (int side in new[] { -1, 1 })
                Rod(Enumerable.Range(0, 7).Select(i =>
                {
                    float a = i / 6f * 1.9f;
                    return root + new Vector3(side * wide * 0.78f * Mathf.Sin(a), (low - root.y) * 0.8f * (1 - Mathf.Cos(a)) / 1.32f, -0.018f * size * i / 6f);
                }).ToArray(), i => Mathf.Lerp(0.0017f, 0.0007f, i / 6f), 4);
        }
        var mesh = new Mesh { vertices = verts.ToArray(), triangles = tris.ToArray() };
        mesh.uv = new Vector2[verts.Count];
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return (Keep(mesh, name + "_bones"), new Vector3((Height(0) - box.min.y) / size, (Height(1) - box.min.y) / size, 0));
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
