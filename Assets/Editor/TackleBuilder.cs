using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

/// Bait, what it hides under, and the rest with the other rods at the camp. Call it last, after CampLifeBuilder, StreamBuilder and BoatBuilder.
public static class TackleBuilder
{
    const string Art = "Assets/World/tackle_"; // all of it is made here, like the rest of that folder
    static readonly List<Mesh> made = new();

    public static void Add(GameObject player, Terrain ground)
    {
        made.Clear();
        player.GetComponent<Angler>().tackle = Models();
        // The three rods of Tools/make_rods.py (RodBuilder), as the angler holds them: float, lure, fly. Missing, the old drawn blank stays.
        player.GetComponent<Angler>().rods = RodBuilder.Ways.Select(w => AssetDatabase.LoadAssetAtPath<RodModel>($"Assets/Art/Rods/rod_{w}.prefab")).ToArray();
        player.GetComponent<Angler>().cordSkin = Cord();
        (player.GetComponent<Angler>().lureSkin, player.GetComponent<Angler>().lipSkin) = (Lure(false), Lure(true));
        player.GetComponent<Angler>().flySkin = Fly();
        Carved(player.GetComponent<Angler>());
        var pouch = player.GetComponent<Pouch>();
        pouch.shapes = pouch.shapes.Take(4).Concat(new[] { null, Caddis(), Bait("worm", true), Bait("hopper", false), Scrap(), Feather(), Hair(), RackBuilder.Dried(player.GetComponent<Angler>()) }).ToArray();
        var forage = player.GetComponent<Forage>();
        forage.stone = Scaled("Assets/World/rock_3_look.prefab", "stone", 0.3f);
        // The stones of the stream itself, wet and grey; the forest's are yellow with lichen.
        foreach (var r in forage.stone.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => StreamStone()).ToArray();
        forage.stone.transform.localScale = Vector3.Scale(forage.stone.transform.localScale, new(1.3f, 0.4f, 1.3f)); // case-bearers sit under flat ones; this stood on its edge like a shard
        EditorUtility.SetDirty(forage.stone);
        // It broke, nobody sawed it: both ends are the crumbled end of a scanned trunk (Tools/make_rotten.py).
        Forest.Rock("rotten", "dead_tree_trunk");
        forage.wood = Scaled("Assets/World/rotten_look.prefab", "wood", 0.42f);
        // Torn open on one side; the pale heartwood is that of the pieces that lie about it (PlacesBuilder).
        var heart = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/rotten_heart.mat") ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/World/camp_split.mat") // the checks put the tackle into worlds built before that wood was made
            ?? throw new System.IO.FileNotFoundException("rotten_heart.mat");
        foreach (var r in forage.wood.GetComponentsInChildren<Renderer>()) r.sharedMaterials = new[] { r.sharedMaterials[0], heart };
        EditorUtility.SetDirty(forage.wood);
        forage.blade = Blade();
        player.AddComponent<Baiting>();
        if (!player.GetComponent<Tying>()) player.AddComponent<Tying>();
        Rest(player, ground);
        var anchor = player.GetComponent<Anchoring>(); if (!anchor) anchor = player.AddComponent<Anchoring>();
        var sling = New("anchor_stone");
        Model("anchorstone", sling); // Tools/make_tackle.py: a stone in a rope sling
        (anchor.stone, anchor.rope) = (Keep(sling), AssetDatabase.LoadAssetAtPath<Material>("Assets/World/rope.mat"));
        if (!player.GetComponent<LampOnWater>())
        {
            var glow = new GameObject("Lantern on the water");
            var light = glow.AddHDLight(LightType.Point);
            light.SetRange(9);
            light.affectsVolumetric = false; // the air round it glowed like a lamp that nobody had set there
            var l = glow.GetComponent<Light>();
            (l.lightUnit, l.intensity, l.useColorTemperature, l.colorTemperature, l.shadows, l.enabled) = (UnityEngine.Rendering.LightUnit.Candela, 11, true, Lantern.Kelvin, LightShadows.None, false);
            player.AddComponent<LampOnWater>().glow = l;
        }
        Halo();
        LiesBuilder.Add(player, ground);
        AssetDatabase.SaveAssets();
        Debug.Log("TACKLE ADDED");
    }

    /// The picture of the stream's stones, soaked. Their own material reads the colours of its meshes, which this stone has none of: it was cut away and nobody saw it.
    internal static Material StreamStone()
    {
        const string path = Art + "bait_stone.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.shader = Shader.Find("HDRP/Lit");
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cover/rock_moss_set_02_d.jpg"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Cover/rock_moss_set_02_n.jpg"));
        m.SetColor("_BaseColor", new Color(0.7f, 0.71f, 0.71f));
        m.SetFloat("_Smoothness", 0.6f);
        m.SetFloat("_NormalScale", 0.45f); // the scans were boulders: at a tenth of their size their pits would stand too deep
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// The ring round the moon before rain: one soft lens-flare ring on the moon's light, driven by MoonHalo.
    static void Halo()
    {
        var day = Object.FindAnyObjectByType<Day>();
        if (!day || !day.moon || day.moon.GetComponent<MoonHalo>()) return;
        string path = Art + "moon_halo.asset";
        var data = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.LensFlareDataSRP>(path);
        if (!data) AssetDatabase.CreateAsset(data = ScriptableObject.CreateInstance<UnityEngine.Rendering.LensFlareDataSRP>(), path);
        data.elements = new[]
        {
            new UnityEngine.Rendering.LensFlareDataElementSRP
            {
                flareType = UnityEngine.Rendering.SRPLensFlareType.Ring, position = 0, uniformScale = 9, ringThickness = 0.12f,
                tint = new Color(0.75f, 0.8f, 0.9f), localIntensity = 1, fallOff = 0.6f, sdfRoundness = 0, edgeOffset = 0.25f,
            },
        };
        EditorUtility.SetDirty(data);
        var flare = day.moon.gameObject.AddComponent<UnityEngine.Rendering.LensFlareComponentSRP>();
        (flare.lensFlareData, flare.intensity, flare.useOcclusion, flare.enabled) = (data, 0, true, false);
        day.moon.gameObject.AddComponent<MoonHalo>();
    }

    /// The landing net: its holes are cut out by the picture of Tools/make_tackle.py; the smaller pictures keep their share of cord, so that the net thins out to a veil and does not vanish.
    static Material Cord()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Tackle/net_d.png");
        (importer.mipMapsPreserveCoverage, importer.alphaTestReferenceValue, importer.wrapModeU, importer.wrapModeV, importer.anisoLevel) = (true, 0.4f, TextureWrapMode.Repeat, TextureWrapMode.Clamp, 8);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var m = Skin("net_cord", new Color(0.42f, 0.42f, 0.32f), 0.15f);
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Tackle/net_d.png"));
        return Cut(m);
    }

    /// Cut out by the alpha of its picture and seen from both sides.
    static Material Cut(Material m)
    {
        m.shader = Shader.Find("HDRP/Lit");
        m.DisableKeyword("_TWIGS");
        m.SetFloat("_AlphaCutoffEnable", 1);
        m.SetFloat("_AlphaCutoff", 0.4f);
        m.SetFloat("_DoubleSidedEnable", 1);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Texture2D Picture(string name, TextureImporterType type, bool srgb, bool readable = false)
    {
        string path = $"Assets/Art/Tackle/{name}.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (readable) importer.isReadable = true;
        (importer.textureType, importer.sRGBTexture, importer.maxTextureSize, importer.wrapMode, importer.anisoLevel) = (type, srgb, 2048, TextureWrapMode.Clamp, 4);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// The lure whittled by the fire, the stick, the knife (Tools/make_carved.py). Readable: its paint and tooth marks are laid together in the game.
    public static void Carved(Angler angler)
    {
        var m = Skin("carved", Color.white, 1);
        m.SetTexture("_BaseColorMap", Picture("carved_d", TextureImporterType.Default, true, true));
        m.SetTexture("_NormalMap", Picture("carved_n", TextureImporterType.NormalMap, false));
        m.SetTexture("_MaskMap", Picture("carved_m", TextureImporterType.Default, false));
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        (angler.carvedModels, angler.carvedSkin, angler.carvedPaint) = (Read("carved"), m, Picture("carved_p", TextureImporterType.Default, false, true));
    }

    /// The one skin of both lures from the pictures of Tools/make_tackle.py, or with `clear` the minnow's plastic lip, whose edge is in the picture's alpha.
    /// The lip is drawn with the transparents and so not through the water, where clear plastic is hardly seen either.
    public static Material Lure(bool clear)
    {
        var m = Skin(clear ? "lure_lip" : "lure", Color.white, 1);
        m.SetTexture("_BaseColorMap", Picture("lures_d", TextureImporterType.Default, true));
        m.SetTexture("_NormalMap", Picture("lures_n", TextureImporterType.NormalMap, false));
        m.SetTexture("_MaskMap", Picture("lures_m", TextureImporterType.Default, false));
        // Metal mirrors only the plain sky here, and the spoon was flat mustard: a dent that looks aside of the blade's own normal is darkened instead, and changes as it turns.
        m.SetTexture("_BentNormalMap", Picture("lures_b", TextureImporterType.NormalMap, false));
        m.SetFloat("_SpecularOcclusionMode", 2);
        if (clear)
        {
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1);
            m.SetFloat("_DoubleSidedEnable", 0);
        }
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Skin(string name, Color colour, float smooth, float metal = 0)
    {
        string path = Art + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("HDRP/Lit")), path);
        m.SetColor("_BaseColor", colour);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        HDMaterial.ValidateMaterial(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Tools/make_tackle.py: the spoon, minnow, fly, float and fly reel, each about the point the code holds it by.
    static GameObject Models() => Read("tackle");

    static GameObject Read(string name)
    {
        string path = $"Assets/Art/Tackle/{name}.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path); // readable: the baits are bent round the hook and the fly grows as it is tied
        (importer.importAnimation, importer.importCameras, importer.importLights, importer.isReadable) = (false, false, false, true);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    /// Tools/make_baits.py: the scanned grasshopper and the worm, near, a step off and far.
    static GameObject Bait(string name, bool flesh)
    {
        var skin = Skin(name, Color.white, 1);
        skin.SetTexture("_BaseColorMap", Picture(name + "_d", TextureImporterType.Default, true));
        skin.SetTexture("_NormalMap", Picture(name + "_n", TextureImporterType.NormalMap, false));
        skin.SetTexture("_MaskMap", Picture(name + "_m", TextureImporterType.Default, false));
        if (flesh)
        {
            skin.SetFloat("_MaterialID", 0); // light goes through it as through a finger
            skin.SetFloat("_TransmissionEnable", 1);
            skin.SetFloat("_Thickness", 0.3f);
            skin.SetFloat("_SubsurfaceMask", 0.3f); // all of it blurred the rings of so thin a thing into pink sugar
            HDMaterial.SetDiffusionProfile(skin, AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/SkinDiffusionProfile.asset"));
        }
        HDMaterial.ValidateMaterial(skin);
        var root = New(name);
        var lods = Read(name).GetComponentsInChildren<MeshFilter>().OrderBy(f => f.name).Select((from, i) =>
        {
            var go = Object.Instantiate(from.gameObject, root, false);
            go.name = from.name;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = skin;
            return new LOD(new[] { 0.03f, 0.012f, 0.004f }[i], new Renderer[] { r });
        }).ToArray();
        return Keep(root, lods);
    }

    /// A piece of the model at the camp, in paints kept as assets (in the hand Angler paints them itself).
    static Transform Model(string name, Transform parent, Vector3 at = default)
    {
        var go = Object.Instantiate(Models().transform.Find(name).gameObject, parent, false);
        go.name = name;
        go.transform.localPosition = at;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterials = r.sharedMaterials.Select(m => m.name switch
        {
            "steel" => Skin("steel", new Color(0.55f, 0.55f, 0.56f), 0.8f, 1), "lure" => Lure(false), "lip" => Lure(true),
            "frame" => Skin("reel_frame", new Color(0.17f, 0.17f, 0.18f), 0.6f, 0.8f), "line" => Skin("reel_line", new Color(0.85f, 0.75f, 0.1f), 0.2f),
            "grip" => Skin("reel_grip", new Color(0.32f, 0.2f, 0.11f), 0.5f),
            "insert" => Skin("guide_insert", new Color(0.07f, 0.07f, 0.08f), 0.92f, 0.3f), "snake" => Skin("guide_snake", new Color(0.14f, 0.14f, 0.15f), 0.82f, 1),
            "wrap" => Skin("wrap_spin", Angler.SpinThread, 0.75f),
            "anchor_stone" => StreamStone(), "anchor_rope" => AssetDatabase.LoadAssetAtPath<Material>("Assets/World/camp_cord.mat"),
            "wood" => Skin("seat_wood", new Color(0.24f, 0.13f, 0.06f), 0.75f), "cork" => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Hands/rod_cork.mat"),
            _ => throw new Exception("no paint for " + m.name),
        }).ToArray();
        return go.transform;
    }

    static void Put(Transform root, string name, Mesh mesh, Material skin, Vector3 at = default, Quaternion turn = default)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root, false);
        go.transform.SetLocalPositionAndRotation(at, turn == default ? Quaternion.identity : turn);
        mesh.name = $"{root.name} {name} {root.childCount}";
        made.Add(mesh);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = skin;
    }

    /// The meshes lie in one file beside the prefab.
    static GameObject Keep(Transform root, LOD[] lods = null)
    {
        string meshes = Art + root.name + ".asset";
        AssetDatabase.DeleteAsset(meshes);
        for (int i = 0; i < made.Count; i++) if (i == 0) AssetDatabase.CreateAsset(made[i], meshes); else AssetDatabase.AddObjectToAsset(made[i], meshes);
        made.Clear();
        var group = root.gameObject.AddComponent<LODGroup>();
        group.SetLODs(lods ?? new[] { new LOD(0.004f, root.GetComponentsInChildren<Renderer>()) });
        group.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Art + root.name + ".prefab");
        Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    static Transform New(string name) => new GameObject(name).transform;
    static Vector3[] Path(int n, Func<float, Vector3> at) => Enumerable.Range(0, n).Select(i => at(i / (n - 1f))).ToArray();

    /// Half out of its case of sand grains.
    static GameObject Caddis()
    {
        var root = New("caddis");
        var rng = new System.Random(3);
        Put(root, "case", Tube.Along(Path(18, t => new Vector3(0, 0.003f, -0.017f + t * 0.019f)), t => (0.0021f + 0.0011f * t) * (0.88f + 0.24f * (float)rng.NextDouble()), 9), Skin("caddis_case", new Color(0.24f, 0.2f, 0.15f), 0.35f));
        for (int i = 0; i < 26; i++)
        {
            float a = i * 2.4f, z = -0.016f + i * 0.0007f, r = 0.0024f + 0.0009f * i / 26;
            Put(root, "grain", Tube.Along(new[] { new Vector3(0, 0, -0.0007f), Vector3.zero, new Vector3(0, 0, 0.0007f) }, t => 0.0011f * Mathf.Sin(0.3f + t * 2.5f), 5), Skin(i % 3 == 0 ? "grain_light" : "grain_dark", i % 3 == 0 ? new Color(0.45f, 0.4f, 0.32f) : new Color(0.2f, 0.17f, 0.14f), 0.4f), new Vector3(Mathf.Cos(a) * r, 0.003f + Mathf.Sin(a) * r, z), Quaternion.Euler(i * 47, i * 31, 0));
        }
        Put(root, "body", Tube.Along(Path(26, t => new Vector3(0, 0.003f + 0.001f * t * t, t * 0.0105f)), t => 0.0017f * (1 + 0.1f * Mathf.Sin(t * 50)) * (t > 0.95f ? 0.5f : 1), 9), Skin("caddis", new Color(0.62f, 0.6f, 0.34f), 0.7f));
        Put(root, "head", Tube.Along(Path(7, t => new Vector3(0, 0.004f, 0.01f + t * 0.0025f)), t => 0.0014f * Mathf.Sin(0.5f + t * 2.5f), 9), Skin("caddis_head", new Color(0.12f, 0.07f, 0.03f), 0.75f));
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 3; i++)
                Put(root, "leg", Tube.Along(new[] { new Vector3(side * 0.001f, 0.0028f, 0.005f + i * 0.0018f), new Vector3(side * 0.0035f, 0.003f, 0.007f + i * 0.002f), new Vector3(side * 0.004f, 0.0006f, 0.0085f + i * 0.0022f) }, t => 0.0003f * (1.3f - t), 4), Skin("caddis_head", new Color(0.12f, 0.07f, 0.03f), 0.75f));
        return Keep(root);
    }

    /// A duck's, cut out of the photograph of a real one (Tools/make_feather.py); the end of its quill lies at -z.
    /// What every fly is painted from (Tools/make_flyskin.py): wings, barbs and hairs of real feathers, tinted by Angler. Light shines through a wing.
    public static Material Fly()
    {
        var picture = Picture("fly_d", TextureImporterType.Default, true);
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Tackle/fly_d.png");
        (importer.mipMapsPreserveCoverage, importer.alphaTestReferenceValue) = (true, 0.4f);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var m = Skin("fly", Color.white, 0.25f);
        m.SetTexture("_BaseColorMap", picture);
        m.SetFloat("_MaterialID", 5);
        m.SetFloat("_Thickness", 0.2f);
        HDMaterial.SetDiffusionProfile(m, Forest.Leaves);
        return Cut(m);
    }

    internal static GameObject Feather()
    {
        var picture = Picture("feather_d", TextureImporterType.Default, true);
        var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/Tackle/feather_d.png");
        (importer.mipMapsPreserveCoverage, importer.alphaTestReferenceValue) = (true, 0.4f);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        var skin = Skin("feather_vane", new Color(0.62f, 0.6f, 0.54f), 0.2f);
        skin.SetTexture("_BaseColorMap", picture);
        skin.SetTexture("_NormalMap", Picture("feather_n", TextureImporterType.NormalMap, false));
        Cut(skin);
        var root = New("feather");
        Put(root, "vane", Object.Instantiate(Read("feather").GetComponentInChildren<MeshFilter>().sharedMesh), skin);
        return Keep(root);
    }

    /// A tuft of deer hair: hollow, stiff, pale at the tips.
    static GameObject Hair()
    {
        var root = New("hair");
        var rng = new System.Random(7);
        for (int i = 0; i < 26; i++)
        {
            float a = (float)rng.NextDouble() * 6.28f, lean = (float)rng.NextDouble() * 0.5f;
            var dir = new Vector3(Mathf.Cos(a) * 0.25f, 0.1f + lean * 0.2f, 1).normalized;
            var from = new Vector3(Mathf.Cos(a) * 0.002f, 0.0025f + Mathf.Sin(a) * 0.0015f, -0.012f);
            Put(root, "hair", Tube.Along(Path(4, t => from + dir * (0.03f * t)), t => 0.00045f * (1.2f - t), 3), Skin(i % 3 == 0 ? "hair_tip" : "hair", i % 3 == 0 ? new Color(0.72f, 0.64f, 0.5f) : new Color(0.45f, 0.33f, 0.22f), 0.3f));
        }
        return Keep(root);
    }

    /// A strip from the belly, silver skin below and pale flesh above.
    static GameObject Scrap()
    {
        var root = New("scrap");
        Vector3 At(float t) => new(0.002f * Mathf.Sin(t * 4), 0.0035f + 0.0012f * Mathf.Sin(t * 5), (t - 0.5f) * 0.036f);
        Put(root, "flesh", Tube.Along(Path(18, At), t => 0.0062f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.03f, 0.97f)), 0.4f), 12, 0.36f), Skin("flesh", new Color(0.72f, 0.5f, 0.42f), 0.72f));
        Put(root, "skin", Tube.Along(Path(18, t => At(t) + Vector3.down * 0.0014f), t => 0.0064f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.03f, 0.97f)), 0.4f), 12, 0.2f), Skin("silver", new Color(0.6f, 0.62f, 0.62f), 0.8f, 0.5f));
        return Keep(root);
    }

    static GameObject Blade()
    {
        var root = New("blade");
        for (int i = 0; i < 3; i++)
        {
            var lean = Quaternion.Euler(0, i * 130, 0) * Vector3.forward * (0.03f + 0.02f * i);
            Put(root, "blade", Tube.Along(Path(7, t => lean * t * t + Vector3.up * (0.2f + 0.03f * i) * t), t => 0.0022f * (1.04f - t), 4, 0.3f), Skin("blade", new Color(0.2f, 0.27f, 0.07f), 0.3f));
        }
        return Keep(root);
    }

    /// A copy of something that lies about, without its collider, with `wide` metres to its longer side.
    static GameObject Scaled(string from, string name, float wide)
    {
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(from));
        PrefabUtility.UnpackPrefabInstance(copy, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (var c in copy.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        var box = copy.GetComponentInChildren<Renderer>().bounds;
        var root = New("bait_" + name);
        root.position = new Vector3(box.center.x, box.min.y, box.center.z);
        copy.transform.SetParent(root, true);
        root.localScale = Vector3.one * (wide / Mathf.Max(box.size.x, box.size.z));
        root.position = Vector3.zero;
        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, $"Assets/World/{root.name}.prefab");
        Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    // --- the rods at the camp

    /// Within sight of the fire, where nothing else stands.
    internal static void PlaceRest(Transform rest, Transform camp, Terrain ground)
    {
        float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        Physics.SyncTransforms();
        var places = from away in new[] { 3.4f, 3.9f, 4.4f, 2.9f } from turn in Enumerable.Range(0, 24) select camp.position + Quaternion.Euler(0, turn * 15, 0) * Vector3.right * away;
        var at = places.First(p => Ground(p) > 0.7f && !Physics.CheckBox(new Vector3(p.x, Ground(p) + 1, p.z), new Vector3(1, 0.85f, 1)));
        at.y = Ground(at);
        var look = at - camp.position;
        look.y = 0;
        rest.SetPositionAndRotation(at, Quaternion.LookRotation(look));
    }

    static void Rest(GameObject player, Terrain ground)
    {
        var camp = GameObject.Find("Camp").transform;
        if (camp.Find("Rod rest") is { } old) Object.DestroyImmediate(old.gameObject);
        var rest = New("Rod rest");
        float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        PlaceRest(rest, camp, ground);
        rest.SetParent(camp, true);

        var rods = player.AddComponent<Rods>();
        var angler = player.GetComponent<Angler>();
        Material blank = Skin("rest_float", new Color(0.035f, 0.045f, 0.04f), 0.75f), fly = Skin("rest_fly", new Color(0.2f, 0.1f, 0.03f), 0.8f), spin = Skin("rest_lure", new Color(0.12f, 0.025f, 0.02f), 0.75f), steel = Skin("steel", new Color(0.55f, 0.55f, 0.56f), 0.8f, 1);
        rods.resting = new[] { Rod("Float rod", -0.28f, 2.6f, blank), Rod("Fly rod", 0, 2.75f, fly), Rod("Lure rod", 0.28f, 2.2f, spin) };

        GameObject Rod(string name, float x, float length, Material skin)
        {
            var rod = New(name);
            rod.SetParent(rest, false);
            // The butt on the ground, leaning on the bar.
            var foot = rest.TransformPoint(x, 0, -0.28f);
            foot.y = Ground(foot);
            var onBar = rest.TransformPoint(x, 0, 0);
            onBar.y = rest.position.y + Bar + 0.02f;
            rod.SetPositionAndRotation(foot, Quaternion.LookRotation(onBar - foot, -rest.forward));
            var mesh = Tube.Along(Path(16, t => Vector3.forward * (length * t)), t => Mathf.Lerp(0.0075f, 0.0012f, Mathf.Sqrt(t)), 8);
            Put(rod, "blank", mesh, skin);
            var grip = (GameObject)PrefabUtility.InstantiatePrefab(angler.handle);
            grip.transform.SetParent(rod, false);
            if (name == "Fly rod")
            {
                foreach (var r in grip.GetComponentsInChildren<Renderer>()) r.enabled = false;
                Model("flygrip", rod);
                foreach (string part in new[] { "flyreel", "flyspool" }) Model(part, rod, new Vector3(0, -0.052f, 0.02f)).localRotation = Quaternion.Euler(0, 180, 90);
            }
            // The guides as on the rods in the hand, on the straight blank.
            bool flyRod = name == "Fly rod";
            foreach (var (piece, t, size) in flyRod ? Angler.FlyRings : Angler.SpinRings)
            {
                float thick = Angler.Thick(t);
                Model(piece, rod, new Vector3(0, -thick, length * t)).localScale = Vector3.one * size;
                if (piece == "tiptop") continue;
                foreach (int side in new[] { -1, 1 })
                {
                    var wrap = Model("wrap", rod, new Vector3(0, 0, length * t + side * 0.0108f * size));
                    wrap.localScale = new Vector3(thick + 0.0004f, thick + 0.0004f, 0.0075f * size);
                    if (flyRod) wrap.GetComponent<Renderer>().sharedMaterial = Skin("wrap_fly", Angler.FlyThread, 0.7f);
                }
            }
            // It stands on its end, whatever grip it has: they hung a hand above the ground.
            rod.position -= rod.forward * rod.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).Select(r => r.GetComponent<MeshFilter>()).Min(m => m.sharedMesh.vertices.Min(v => rod.InverseTransformPoint(m.transform.TransformPoint(v)).z));
            var body = rod.gameObject.AddComponent<CapsuleCollider>();
            (body.direction, body.radius, body.height, body.center) = (2, 0.09f, 1.5f, Vector3.forward * 0.7f);
            body.isTrigger = false;
            rod.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Rod;
            return rod.gameObject;
        }

        // Two forked sticks and a bar, cut in the wood (Tools/make_firewood.py).
        var frame = ((GameObject)PrefabUtility.InstantiatePrefab(CampBuilder.Model("rodrest", false))).transform;
        frame.name = "Frame";
        frame.SetParent(rest, false);
        (CampBuilder.land, CampBuilder.camp) = (ground, camp);
        CampBuilder.Footed(rest, "rest_stones");
        // The lures on two nails at the end of the bar.
        GameObject Lure(string name, float x)
        {
            var lure = New(name);
            lure.SetParent(rest, false);
            lure.SetLocalPositionAndRotation(new Vector3(x, Bar - 0.06f, -0.02f), Quaternion.Euler(0, x > 0 ? 0 : 90, 0) * Quaternion.Euler(-90, 0, 0)); // the flank of the minnow to the player
            Put(lure, "thread", Tube.Along(new[] { new Vector3(0, 0, 0.03f), new Vector3(0, 0, 0.065f) }, _ => 0.0006f, 4), steel);
            Model(x > 0 ? "spoon" : "minnow", lure);
            var body_ = lure.gameObject.AddComponent<SphereCollider>();
            body_.radius = 0.1f;
            lure.gameObject.AddComponent<CampSpot>().kind = CampSpot.Kind.Lure;
            return lure.gameObject;
        }
        rods.lures = new[] { Lure("Spoon", 0.4f), Lure("Wooden minnow", -0.4f) };
        rods.lures[0].SetActive(false); // on the line
        string meshes = Art + "rest.asset";
        AssetDatabase.DeleteAsset(meshes);
        for (int i = 0; i < made.Count; i++) if (i == 0) AssetDatabase.CreateAsset(made[i], meshes); else AssetDatabase.AddObjectToAsset(made[i], meshes);
        made.Clear();
        Corks(rest);
        rods.resting[0].SetActive(false); // in the hand
        Debug.Log($"ROD REST {rest.position} from the fire {rest.position - camp.position}");
    }
    const float Bar = 1.02f;

    /// The cork of the rods on the rest lies out in dusk and rain like the thermos (Wet.hlsl). That of the rod in the hand is given its light by Bounce: in the same skin these glowed orange after sunset.
    internal static void Corks(Transform rest)
    {
        foreach (var r in rest.GetComponentsInChildren<MeshRenderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name.EndsWith("cork") && m.shader.name == "HDRP/Lit" ? Out(m) : m).ToArray();

        static Material Out(Material held)
        {
            string path = Art + "rest_" + held.name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(held), path);
            m.shader = held.shader; // ValidateMaterial knows only HDRP's own
            m.CopyPropertiesFromMaterial(held);
            HDMaterial.SetSurfaceType(m, false); // in the hand it is drawn after the water (MirrorBuilder.AfterWater), as something one sees through
            HDMaterial.ValidateMaterial(m);
            m.SetColor("_BaseColor", held.GetColor("_BaseColor") * new Color(0.68f, 0.7f, 0.76f)); // as much paler than its surroundings as Bounce lets the one in the hand be
            m.shader = Shader.Find("WildCamping/Wet");
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    /// World, tackle and a player.
    public static void All()
    {
        WorldBuilder.Build();
        Again();
    }

    /// Into the saved scene, and a player for Tools/check_tackle.sh.
    public static void Again()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        foreach (var old in new Component[] { player.GetComponent<Baiting>(), player.GetComponent<Rods>() }) if (old) Object.DestroyImmediate(old);
        Add(player, GameObject.Find("Ground").GetComponent<Terrain>());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        BuildCheck();
    }

    /// A player for Tools/check_tackle.sh from the saved scene.
    public static void BuildCheck()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/Lake.unity" }, "Builds/TackleCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        Debug.Log(result.result == BuildResult.Succeeded ? "TACKLE PLAYER BUILT" : "PLAYER FAILED");
    }
}
