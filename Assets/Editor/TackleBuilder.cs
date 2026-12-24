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
        var pouch = player.GetComponent<Pouch>();
        pouch.shapes = pouch.shapes.Take(4).Concat(new[] { null, Caddis(), Worm(), Hopper(), Scrap(), Feather(), Hair() }).ToArray();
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
        var heart = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/rotten_heart.mat") ?? throw new System.IO.FileNotFoundException("rotten_heart.mat");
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
            var l = glow.GetComponent<Light>();
            (l.lightUnit, l.intensity, l.useColorTemperature, l.colorTemperature, l.shadows, l.enabled) = (UnityEngine.Rendering.LightUnit.Candela, 14, true, 2000, LightShadows.None, false);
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

    /// The landing net's cord: the Wet shader with _TWIGS reads each cord's radius from the second UV (make_tackle.py) and keeps it a pixel wide,
    /// so it does not break into dashes two metres off. A material of the scene, so that the build keeps this variant of the shader.
    static Material Cord()
    {
        var m = Skin("net_cord", new Color(0.5f, 0.47f, 0.36f), 0.15f);
        m.shader = Shader.Find("WildCamping/Wet");
        m.EnableKeyword("_TWIGS");
        EditorUtility.SetDirty(m);
        return m;
    }

    /// The one skin of both lures from the pictures of Tools/make_tackle.py, or with `clear` the minnow's plastic lip, whose edge is in the picture's alpha.
    /// The lip is drawn with the transparents and so not through the water, where clear plastic is hardly seen either.
    public static Material Lure(bool clear)
    {
        Texture2D Picture(string end, TextureImporterType type, bool srgb)
        {
            string path = $"Assets/Art/Tackle/lures_{end}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            (importer.textureType, importer.sRGBTexture, importer.maxTextureSize, importer.wrapMode, importer.anisoLevel) = (type, srgb, 512, TextureWrapMode.Clamp, 4);
            if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var m = Skin(clear ? "lure_lip" : "lure", Color.white, 1);
        m.SetTexture("_BaseColorMap", Picture("d", TextureImporterType.Default, true));
        m.SetTexture("_NormalMap", Picture("n", TextureImporterType.NormalMap, false));
        m.SetTexture("_MaskMap", Picture("m", TextureImporterType.Default, false));
        // Metal mirrors only the plain sky here, and the spoon was flat mustard: a dent that looks aside of the blade's own normal is darkened instead, and changes as it turns.
        m.SetTexture("_BentNormalMap", Picture("b", TextureImporterType.NormalMap, false));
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
    static GameObject Models()
    {
        const string path = "Assets/Art/Tackle/tackle.fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path); // readable: the worm is bent round the hook and the fly grows as it is tied
        (importer.importAnimation, importer.importCameras, importer.importLights, importer.isReadable) = (false, false, false, true);
        if (EditorUtility.IsDirty(importer)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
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
            "anchor_stone" => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/rock_3_look.prefab").GetComponentInChildren<Renderer>().sharedMaterial, "anchor_rope" => AssetDatabase.LoadAssetAtPath<Material>("Assets/World/rope.mat"),
            "wood" => Skin("seat_wood", new Color(0.24f, 0.13f, 0.06f), 0.75f), "cork" => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Hands/rod_cork.mat"),
            "worm" => Skin("worm", new Color(0.36f, 0.15f, 0.13f), 0.8f), "worm_belly" => Skin("worm_belly", new Color(0.55f, 0.3f, 0.27f), 0.8f),
            "worm_saddle" => Skin("worm_saddle", new Color(0.6f, 0.36f, 0.3f), 0.78f),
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
    static GameObject Keep(Transform root)
    {
        string meshes = Art + root.name + ".asset";
        AssetDatabase.DeleteAsset(meshes);
        for (int i = 0; i < made.Count; i++) if (i == 0) AssetDatabase.CreateAsset(made[i], meshes); else AssetDatabase.AddObjectToAsset(made[i], meshes);
        made.Clear();
        var group = root.gameObject.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(0.004f, root.GetComponentsInChildren<Renderer>()) });
        group.RecalculateBounds();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, Art + root.name + ".prefab");
        Object.DestroyImmediate(root.gameObject);
        return prefab;
    }

    static Transform New(string name) => new GameObject(name).transform;
    static Vector3[] Path(int n, Func<float, Vector3> at) => Enumerable.Range(0, n).Select(i => at(i / (n - 1f))).ToArray();

    static GameObject Worm()
    {
        var root = New("worm");
        if (Models())
        {
            Model("worm", root); // Tools/make_tackle.py
            return Keep(root);
        }
        // Ringed, with the paler saddle a third of the way along.
        var path = Path(60, t => new Vector3(Mathf.Sin(t * 7) * 0.008f, 0.0024f, (t - 0.5f) * 0.068f));
        Put(root, "body", Tube.Along(path, t => 0.0023f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.02f, 0.98f)), 0.35f) * (1 + 0.05f * Mathf.Sin(t * 190)), 10), Skin("worm", new Color(0.42f, 0.2f, 0.17f), 0.78f));
        var saddle = Path(10, t => path[16 + (int)(t * 8)]);
        Put(root, "saddle", Tube.Along(saddle, t => 0.0022f + 0.0006f * Mathf.Sin(Mathf.PI * t), 10), Skin("worm_saddle", new Color(0.55f, 0.32f, 0.27f), 0.78f));
        return Keep(root);
    }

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

    /// A grey-brown body feather from a duck, the barbs a little apart at the tip; lying flat.
    static GameObject Feather()
    {
        var root = New("feather");
        Put(root, "quill", Tube.Along(Path(12, t => new Vector3(0, 0.002f + 0.0015f * t * t, -0.03f + t * 0.06f)), t => 0.0007f * (1.1f - t), 5), Skin("quill", new Color(0.78f, 0.74f, 0.66f), 0.4f));
        foreach (int side in new[] { -1, 1 })
            Put(root, "vane", Tube.Along(Path(14, t => new Vector3(side * 0.006f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.05f)), 0.0018f + 0.0015f * t * t, -0.026f + t * 0.055f)), t => 0.0062f * Mathf.Sin(Mathf.PI * (0.08f + t * 0.88f)), 6, 0.12f),
                Skin("feather_vane", new Color(0.42f, 0.37f, 0.31f), 0.25f));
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

    static GameObject Hopper()
    {
        var root = New("hopper");
        Material green = Skin("hopper", new Color(0.25f, 0.36f, 0.09f), 0.5f), wing = Skin("hopper_wing", new Color(0.34f, 0.28f, 0.14f), 0.45f), eye = Skin("caddis_head", new Color(0.12f, 0.07f, 0.03f), 0.75f);
        Put(root, "body", Tube.Along(Path(24, t => new Vector3(0, 0.006f + 0.0012f * t, -0.014f + t * 0.023f)), t => t < 0.62f ? 0.0011f + 0.0026f * t * (1 + 0.05f * Mathf.Sin(t * 70)) : 0.0031f, 10, 1.15f), green);
        Put(root, "head", Tube.Along(Path(9, t => new Vector3(0, 0.0075f - 0.0035f * t * t, 0.0085f + t * 0.0042f)), t => 0.0031f * Mathf.Sqrt(Mathf.Max(0.02f, 1 - t * t * 0.95f)), 10, 1.2f), green);
        void Limb(Material skin, float thick, params Vector3[] p) => Put(root, "limb", Tube.Along(p, t => thick * (1.25f - t), 5), skin);
        foreach (int s in new[] { -1, 1 })
        {
            Put(root, "wing", Tube.Along(Path(8, t => new Vector3(s * 0.0012f, 0.0098f - 0.001f * t, 0.004f - t * 0.022f)), t => 0.0022f * Mathf.Sin(0.4f + t * 2.5f), 6, 0.35f), wing);
            Put(root, "eye", Tube.Along(Path(5, t => new Vector3(s * (0.0018f + 0.0014f * t), 0.0085f, 0.0102f)), t => 0.0011f * Mathf.Sin(0.5f + t * 2.2f), 7), eye);
            Limb(green, 0.0011f, new(s * 0.003f, 0.006f, -0.001f), new(s * 0.0052f, 0.0105f, -0.0075f), new(s * 0.0058f, 0.0142f, -0.0135f));
            Limb(green, 0.0005f, new(s * 0.0058f, 0.0142f, -0.0135f), new(s * 0.0062f, 0.007f, -0.0155f), new(s * 0.0066f, 0.0003f, -0.0165f));
            for (int i = 0; i < 2; i++) Limb(green, 0.0004f, new(s * 0.0026f, 0.005f, 0.003f + i * 0.003f), new(s * 0.0062f, 0.0062f, 0.004f + i * 0.005f), new(s * 0.0072f, 0.0003f, 0.005f + i * 0.0065f));
            Limb(wing, 0.0002f, new(s * 0.001f, 0.0095f, 0.011f), new(s * 0.003f, 0.013f, 0.016f), new(s * 0.0055f, 0.0135f, 0.021f));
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

    static void Rest(GameObject player, Terrain ground)
    {
        var camp = GameObject.Find("Camp").transform;
        if (camp.Find("Rod rest") is { } old) Object.DestroyImmediate(old.gameObject);
        var rest = New("Rod rest");
        float Ground(Vector3 p) => ground.SampleHeight(p) + ground.transform.position.y;
        // Within sight of the fire, where nothing else stands.
        Physics.SyncTransforms();
        var places = from away in new[] { 3.4f, 3.9f, 4.4f, 2.9f } from turn in Enumerable.Range(0, 24) select camp.position + Quaternion.Euler(0, turn * 15, 0) * Vector3.right * away;
        var at = places.First(p => Ground(p) > 0.7f && !Physics.CheckBox(new Vector3(p.x, Ground(p) + 1, p.z), new Vector3(1, 0.85f, 1)));
        at.y = Ground(at);
        var look = at - camp.position;
        look.y = 0;
        rest.SetPositionAndRotation(at, Quaternion.LookRotation(look));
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
        rods.resting[0].SetActive(false); // in the hand
        Debug.Log($"ROD REST {at} from the fire {at - camp.position}");
    }
    const float Bar = 1.02f;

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
