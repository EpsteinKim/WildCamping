using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// Imports the animals made by Tools/make_wildlife.py and puts their keeper into the scene. Call it after the forest, camp and cliff.
public static class WildlifeBuilder
{
    /// 3 cm a texel over the 60 m patch: at 512 (12 cm) a sip's ripples, some 15 cm apart, fell between the texels and no ring showed beyond a few metres (Logs/reading).
    public const WaterSurface.WaterDecalRegionResolution LakeRings = WaterSurface.WaterDecalRegionResolution.Resolution2048;

    const string Art = "Assets/Art/Wildlife/", World = "Assets/World/wild_";

    [Serializable] class PoseFile { public string[] bones; public PoseLine[] poses; }
    [Serializable] class PoseLine { public string name; public float[] turn, move; }

    public static void Add(GameObject player, Terrain ground)
    {
        var w = new GameObject("Wildlife").AddComponent<Wildlife>();
        w.ground = ground;
        w.water = GameObject.Find("Lake").GetComponent<WaterSurface>();
        // Rings are ripples in the water itself, in a patch that follows the camera.
        w.water.deformation = true;
        w.water.deformationRes = LakeRings;
        w.water.decalRegionSize = new Vector2(60, 60); // as far as Rings.Drop and Appetite.Rises reach
        // The pond shows the rings of its char too. It is small and only drawn from near.
        if (GameObject.Find("Mirror pond") is { } mirror)
        {
            var pond = mirror.GetComponent<WaterSurface>();
            (pond.deformation, pond.deformationRes, pond.decalRegionSize) = (true, WaterSurface.WaterDecalRegionResolution.Resolution256, new Vector2(60, 60));
        }

        var eye = Skin("eye", "eye_d.png", false, 0.93f, Color.white); // black at the corner, where all eyes but the hare's look; an amber iris in the middle
        var coat = Skin("deer", "deer_d.jpg", false, 0.16f, new Color(0.55f, 0.57f, 0.62f), "deer_n.jpg");
        w.stag = Model("deer", coat, eye, 2, 0.075f, 0.024f, 0.003f);
        w.hind = Model("hind", coat, eye, 2, 0.075f, 0.024f, 0.003f);
        w.hare = Model("hare", Skin("hare", "hare_d.jpg", false, 0.18f, new Color(0.56f, 0.56f, 0.56f), "hare_n.jpg"), eye, 1, 0.035f, 0.003f);
        w.songbird = Model("songbird", Skin("songbird", "songbird_d.png", true, 0.25f, new Color(0.86f, 0.84f, 0.8f)), eye, 1, 0.03f, 0.0025f);
        w.loon = Model("loon", Skin("loon", "loon_d.png", true, 0.45f, new Color(0.9f, 0.9f, 0.9f)), eye, 1, 0.04f, 0.0015f);
        w.crow = Model("crow", Skin("crow", "crow_d.png", true, 0.34f, new Color(0.36f, 0.37f, 0.42f)), eye, 0, 0.05f, 0.001f);
        w.raptor = Model("raptor", Skin("raptor", "raptor_d.jpg", false, 0.2f, new Color(0.7f, 0.7f, 0.72f)), eye, 0, 0.03f, 0.0012f);
        // Tools/make_shoal.py. A little of a mirror, so that a flank turned up takes the sky.
        Rig Little(string name) { var skin = Skin(name, name + "_d.jpg", false, 0.55f, Color.white); skin.SetFloat("_Metallic", 0.2f); return Model(name, skin, eye, 2, 0.012f, 0.0022f); }
        (w.minnow, w.smelt) = (Little("minnow"), Little("smelt"));
        w.damselfly = Model("damselfly", Skin("damselfly", "damselfly_d.png", true, 0.65f, Color.white), eye, 0, 0.03f, 0.0025f);
        w.moth = Model("moth", Skin("moth", "moth_d.jpg", false, 0.1f, MothTint, thin: true), eye, 0, 0.002f);
        w.midge = Midge();
        w.blot = CampBuilder.Asset("blot", "WildCamping/Blot");
        w.ring = Ring();
        Spray(w.transform);

        w.lamps = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Where(l => l.name == "Lantern light").ToArray();
        var cliff = GameObject.Find("Practice cliff");
        if (cliff) w.cliff = cliff.transform;
        w.perches = Array.ConvertAll(ground.terrainData.treePrototypes, p => Perches(p.prefab.name));
        w.posts = UnityEngine.Object.FindObjectsByType<Transform>().Where(t => t.name == "cairn" && t.GetComponentInChildren<MeshFilter>()).Select(t => t.GetComponentsInChildren<MeshFilter>().SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint)).OrderByDescending(v => v.y).First()).ToArray();
        Debug.Log($"WILDLIFE posts {w.posts.Length}");
        Debug.Log("WILDLIFE ADDED perches " + string.Join(" ", w.perches.Select(p => p.at.Length)) + " lamps " + w.lamps.Length);
    }

    /// The specks of a swarm; everything about them is in the shader and set by Midges.
    public static Material Midge()
    {
        const string path = World + "midge.mat";
        var (m, shader) = (AssetDatabase.LoadAssetAtPath<Material>(path), AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/Swarm.shader"));
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), path);
        if (m.shader != shader) EditorUtility.CopySerialized(new Material(shader) { name = m.name }, m); // it was a lit one, with textures and keywords of its own
        return m;
    }

    /// A hand from the flame a white one burnt out to a yellow scrap.
    internal static readonly Color MothTint = new(0.3f, 0.29f, 0.28f);

    static Material Skin(string name, string colour, bool feathers, float smooth, Color tint, string normal = null, bool thin = false)
    {
        string path = World + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        if (colour != null) m.SetTexture("_BaseColorMap", Picture(colour, false, feathers));
        if (normal != null) m.SetTexture("_NormalMap", Picture(normal, true, false));
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", smooth);
        m.enableInstancing = true;
        if (feathers) { m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_AlphaCutoff", 0.35f); }
        if (feathers || thin) { m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 1); }
        if (thin) { m.SetFloat("_MaterialID", 5); m.SetFloat("_Thickness", 0.2f); HDMaterial.SetDiffusionProfile(m, Forest.Leaves); }
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Picture(string file, bool normal, bool cutout)
    {
        var i = (TextureImporter)AssetImporter.GetAtPath(Art + file);
        i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        i.alphaIsTransparency = cutout;
        i.mipMapsPreserveCoverage = cutout;
        i.alphaTestReferenceValue = 0.35f;
        if (EditorUtility.IsDirty(i)) i.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + file);
    }

    /// `shadows`: how many of the nearest LODs cast one.
    static Rig Model(string name, Material skin, Material eye, int shadows, params float[] until)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(Art + name + ".fbx");
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();

        // The model hangs under a clean root, so that root has no turn or scale of the file format in it.
        var go = new GameObject(name);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".fbx"));
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.transform.SetParent(go.transform, false);
        if (model.TryGetComponent<Animator>(out var animator)) UnityEngine.Object.DestroyImmediate(animator);
        var lods = new LOD[until.Length];
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            int level = r.name[^1] - '0';
            r.sharedMaterials = r.sharedMesh.subMeshCount > 1 ? new[] { skin, eye } : new[] { skin };
            r.shadowCastingMode = level < shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var b = r.localBounds; b.Expand(b.size.magnitude * 0.35f); r.localBounds = b;
            lods[level] = new LOD(until[level], new Renderer[] { r });
        }
        foreach (var old in go.GetComponentsInChildren<LODGroup>()) UnityEngine.Object.DestroyImmediate(old);
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.RecalculateBounds();

        var file = JsonUtility.FromJson<PoseFile>(File.ReadAllText(Art + name + ".json"));
        var rig = go.AddComponent<Rig>();
        var found = model.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
        rig.bones = Array.ConvertAll(file.bones, b => found[b]);
        rig.parents = Array.ConvertAll(rig.bones, b => Array.IndexOf(rig.bones, b.parent));
        rig.at = Array.ConvertAll(rig.bones, b => b.position);
        rig.rest = Array.ConvertAll(rig.bones, b => b.rotation);
        rig.poses = Array.ConvertAll(file.poses, p => new Rig.Pose
        {
            name = p.name, move = new Vector3(p.move[0], p.move[1], p.move[2]),
            turn = Enumerable.Range(0, file.bones.Length).Select(i => new Quaternion(p.turn[i * 4], p.turn[i * 4 + 1], p.turn[i * 4 + 2], p.turn[i * 4 + 3])).ToArray(),
        });
        var box = lods[0].renderers[0].bounds;
        Debug.Log($"ANIMAL {name} bounds {box.min} {box.max} bone parent scale {rig.bones[0].parent.lossyScale}");
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, World + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<Rig>();
    }

    static Material Ring()
    {
        // Three ripples, the outermost highest, and nothing at the rim of the picture.
        const int n = 256;
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(World + "ring.asset");
        if (!t) AssetDatabase.CreateAsset(t = new Texture2D(n, n, TextureFormat.RHalf, false, true) { wrapMode = TextureWrapMode.Clamp }, World + "ring.asset");
        var h = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x + 0.5f - n / 2, y + 0.5f - n / 2).magnitude / (n / 2);
                float rim = Mathf.Clamp01(r / 0.75f), hull = rim * rim * Mathf.SmoothStep(0, 1, (0.98f - r) / 0.16f);
                h[y * n + x].r = Mathf.Sin((r - 0.1f) * Mathf.PI * 2 * 3.6f) * hull;
            }
        t.SetPixels(h); t.Apply(false);
        EditorUtility.SetDirty(t);
        var m = AssetDatabase.LoadAssetAtPath<Material>(World + "ring.mat");
        var shader = AssetDatabase.LoadAssetAtPath<Shader>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/ShaderGraph/Water Decal Sample.shadergraph");
        if (!m) AssetDatabase.CreateAsset(m = new Material(shader), World + "ring.mat");
        m.shader = shader;
        MaterialEditor.ApplyMaterialPropertyDrawers(m);
        m.SetFloat("_TYPE", 4);
        foreach (var k in new[] { "SPHERE", "BOX", "BOW_WAVE", "SHORE_WAVE", "TEXTURE" }) m.DisableKeyword("_TYPE_" + k);
        m.EnableKeyword("_TYPE_TEXTURE");
        m.SetTexture("_Deformation_Texture", t);
        m.SetFloat("_Remap_Min", 0);
        m.SetFloat("_Remap_Max", 1);
        m.SetFloat("_AffectDeformation", 1);
        m.SetFloat("_AffectFoam", 0); m.SetFloat("_AffectsFoam", 0);
        HDMaterial.ValidateMaterial(m);
        m.DisableKeyword("_AFFECTS_FOAM");
        EditorUtility.SetDirty(m);
        Debug.Log("RING keywords " + string.Join(" ", m.shaderKeywords) + " | " + string.Join(" ", Enumerable.Range(0, shader.GetPropertyCount()).Select(shader.GetPropertyName)));
        return m;
    }

    /// Drops stretched along their flight, ended where they fall back through the surface, and white water where a fish breaks the surface: a child "Foam", lace that lies flat on it, and "Sheets", torn water thrown up for a moment. Both share one material.
    internal static void Spray(Transform parent)
    {
        var go = new GameObject("Spray");
        go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var p = go.AddComponent<ParticleSystem>();
        var main = p.main;
        main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 240; main.gravityModifier = 1;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f); // long enough to come down again: the surface ends them
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 2.3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.009f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, 0.7f), Color.white);
        var emit = p.emission; emit.enabled = true; emit.rateOverTime = 0;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 42; shape.radius = 0.06f;
        // The water surface, level with where the spray was thrown from.
        var surface = new GameObject("Surface").transform;
        surface.SetParent(go.transform, false);
        surface.rotation = Quaternion.identity;
        var hit = p.collision; hit.enabled = true; hit.type = ParticleSystemCollisionType.Planes; hit.SetPlane(0, surface); hit.lifetimeLoss = 1; hit.bounce = 0; hit.sendCollisionMessages = false;
        var look = go.GetComponent<ParticleSystemRenderer>();
        look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = 0.022f; look.lengthScale = 1.2f;
        look.sharedMaterial = CampBuilder.Asset("spray", "WildCamping/Spray");
        look.sharedMaterial.SetFloat("_Foam", 0);
        look.shadowCastingMode = ShadowCastingMode.Off;

        // Colours, places and sizes come from Rings: the particle's colour tells the shader what it is, alpha its age.
        foreach (var (name, most) in new[] { ("Foam", 36), ("Sheets", 24) })
        {
            bool flat = name == "Foam";
            var fgo = new GameObject(name);
            fgo.transform.SetParent(go.transform, false);
            var f = fgo.AddComponent<ParticleSystem>();
            var fm = f.main;
            fm.playOnAwake = false; fm.loop = false; fm.simulationSpace = ParticleSystemSimulationSpace.World; fm.maxParticles = most; fm.gravityModifier = flat ? 0 : 1;
            fm.startRotation = flat ? new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2) : 0;
            var fe = f.emission; fe.enabled = true; fe.rateOverTime = 0;
            var fs = f.shape; fs.enabled = false;
            var grow = f.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1, flat ? new AnimationCurve(new Keyframe(0, 0.6f, 0, 2), new Keyframe(0.2f, 0.9f, 0.7f, 0.7f), new Keyframe(1, 1.2f)) : AnimationCurve.Linear(0, 0.6f, 1, 1.3f));
            var fade = f.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            fade.color = g;
            var flook = fgo.GetComponent<ParticleSystemRenderer>();
            flook.renderMode = flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Stretch;
            flook.velocityScale = 0.06f; flook.lengthScale = 1;
            flook.sharedMaterial = CampBuilder.Asset("foam", "WildCamping/Spray");
            flook.sharedMaterial.SetFloat("_Foam", 1);
            flook.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    /// Up to 60 spots on the upper side of branches, or on the top of a rock or trunk.
    static Wildlife.Perches Perches(string kind)
    {
        var look = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/" + kind + "_look.prefab");
        var r = look.GetComponentsInChildren<MeshRenderer>().First(m => m.name.EndsWith("LOD0"));
        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
        var points = mesh.vertices; var normals = mesh.normals;
        bool tree = kind.StartsWith("fir");
        IEnumerable<int> pick = Enumerable.Range(0, points.Length);
        if (tree) pick = Enumerable.Range(0, mesh.subMeshCount).Where(s => r.sharedMaterials[s].name.EndsWith("bark")).SelectMany(s => mesh.GetIndices(s)).Distinct();
        float top = points.Max(p => p.y);
        var good = pick.Where(i => normals[i].y > 0.8f && (tree ? points[i].y is > 1.4f and < 8 && new Vector2(points[i].x, points[i].z).magnitude is > 0.5f and < 2 : points[i].y > top * 0.8f)).Select(i => points[i]).ToList();
        var rng = new System.Random(5);
        while (good.Count > 60) good.RemoveAt(rng.Next(good.Count));
        return new Wildlife.Perches { at = good.ToArray() };
    }
}
